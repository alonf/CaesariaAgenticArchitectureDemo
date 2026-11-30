using System.Net;
using System.Text.Json;
using Azure.Core;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using OperationsAgent.Api.Services;
using OperationsAgent.Contracts;

namespace Caesarea.Deterministic.Tests;

/// <summary>
/// Boots the real Operations Agent API in process - only the model, the Energy Hub gateways and
/// the Azure credential are faked - and pins what a client actually sees at the control-point
/// boundaries: an unresolvable approval loop reported as a conflict rather than a plausible-looking
/// answer, a capacity refusal that is not disguised as a same-asset conflict, and approval requests
/// that carry which control point raised them and which capability is waiting.
/// </summary>
public sealed class OperationsAgentApiTests
{
    private static readonly JsonSerializerOptions JsonOptions = CaesareaJsonDefaults.CreateSerializerOptions();

    [Fact]
    public async Task ASpecialistCallCanOutliveTheDefaultShortRequestTimeout()
    {
        using var handler = new SpecialistResponseHandler(TimeSpan.FromSeconds(11), HttpStatusCode.OK);
        await using var world = new ApiWorld(configureServices: services =>
            services.AddHttpClient("securityagent-mcp").ConfigurePrimaryHttpMessageHandler(() => handler));
        using var client = world.Services.GetRequiredService<IHttpClientFactory>().CreateClient("securityagent-mcp");

        using var response = await client.PostAsync(
            new Uri("http://localhost/mcp"), new StringContent("specialist request"), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(1, handler.Calls);
    }

    [Fact]
    public async Task AFailedSpecialistPostIsNotAutomaticallyRepeated()
    {
        using var handler = new SpecialistResponseHandler(TimeSpan.Zero, HttpStatusCode.ServiceUnavailable);
        await using var world = new ApiWorld(configureServices: services =>
            services.AddHttpClient("securityagent-mcp").ConfigurePrimaryHttpMessageHandler(() => handler));
        using var client = world.Services.GetRequiredService<IHttpClientFactory>().CreateClient("securityagent-mcp");

        using var response = await client.PostAsync(
            new Uri("http://localhost/mcp"), new StringContent("specialist request"), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.Equal(1, handler.Calls);
    }

    [Fact]
    public async Task AnUnresolvableApprovalLoopIsReportedAsAConflict()
    {
        // A model that keeps re-requesting a capability exhausts the bounded rounds. Returning its
        // last answer would show the operator a conclusion whose tool calls never ran.
        await using var world = new ApiWorld
        {
            Agent = { OnAskAsync = (_, _, _) => throw new OperationsAgentApprovalLoopException(3, "create_maintenance_work_item") }
        };
        using var client = world.CreateClient();

        using var response = await client.PostAsJsonAsync(
            "/api/operations-agent/ask",
            new OperationsAgentRequest("Why is L-417 lit?", null),
            JsonOptions,
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>(JsonOptions, TestContext.Current.CancellationToken);
        Assert.Contains(
            "create_maintenance_work_item",
            problem.GetProperty("detail").GetString(),
            StringComparison.Ordinal);
    }

    [Fact]
    public async Task AnApprovalRequestCarriesItsControlPointAndCapabilityOverTheWire()
    {
        // The three control points raise the same-looking prompt, and which one it is carries the
        // lesson. The UI must be able to read that from the contract instead of guessing from the
        // message text, so the typed fields have to survive the wire.
        await using var world = new ApiWorld();
        using var client = world.CreateClient();
        var approvals = world.Services.GetRequiredService<PendingApprovalStore>();

        var (id, decision) = approvals.Create(
            "The agent selected create_maintenance_work_item (assetId: L-417). Approve running it?",
            "metadata-corr",
            CancellationToken.None,
            OperationsAgentControlPoint.ToolApproval,
            "create_maintenance_work_item",
            [
                new OperationsAgentToolArgument("assetId", "L-417"),
                new OperationsAgentToolArgument("summary", "Controller unresponsive, assetId: L-999")
            ]);

        var pending = await client.GetFromJsonAsync<IReadOnlyList<OperationsAgentPendingApproval>>(
            "/api/operations-agent/approvals", JsonOptions, TestContext.Current.CancellationToken);

        var waiting = Assert.Single(pending!);
        Assert.Equal(id, waiting.Id);
        Assert.Equal(OperationsAgentControlPoint.ToolApproval, waiting.ControlPoint);
        Assert.Equal("create_maintenance_work_item", waiting.ToolName);
        // The arguments survive the wire as separate fields, so a value that reads like another
        // argument cannot merge into the display the operator approves against.
        Assert.Equal(
            [("assetId", "L-417"), ("summary", "Controller unresponsive, assetId: L-999")],
            waiting.ToolArguments!.Select(argument => (argument.Name, argument.Value)));

        using var answered = await client.PostAsJsonAsync(
            $"/api/operations-agent/approvals/{id}",
            new OperationsAgentApprovalDecision(true),
            JsonOptions,
            TestContext.Current.CancellationToken);

        answered.EnsureSuccessStatusCode();
        Assert.True(await decision);
    }

    [Fact]
    public async Task AnAskThatStartedNoWorkflowIsAnsweredAsNoContent()
    {
        // Most asks start no workflow, so this lookup misses far more often than it hits. An empty
        // 200 body is not JSON: the Command Center's client threw on it and printed the serializer
        // error on the projector. Absence has to be reported as absence.
        await using var world = new ApiWorld();
        using var client = world.CreateClient();

        using var response = await client.GetAsync(
            "/api/operations-agent/remediation/runs?correlationId=no-such-correlation",
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [Fact]
    public async Task AStartedRunIsStillFoundByItsCorrelation()
    {
        await using var world = new ApiWorld();
        using var client = world.CreateClient();

        using var started = await StartRemediationAsync(client, "L-417");
        started.EnsureSuccessStatusCode();
        var report = await started.Content.ReadFromJsonAsync<OperationsAgentWorkflowRunReport>(
            JsonOptions, TestContext.Current.CancellationToken);

        var found = await client.GetFromJsonAsync<OperationsAgentWorkflowRunReport>(
            $"/api/operations-agent/remediation/runs?correlationId={Uri.EscapeDataString(report!.CorrelationId)}",
            JsonOptions,
            TestContext.Current.CancellationToken);

        Assert.Equal(report.RunId, found!.RunId);

        await DenyEveryPendingApprovalAsync(client, waitFor: 1);
        await WaitForCompletionAsync(client, report.RunId);
    }

    [Fact]
    public async Task CapacityIsRefusedAsCapacityAndNotAsASameAssetConflict()
    {
        // Two different refusals: this asset is already being remediated, and this service is
        // already running as many remediations as it admits. A caller told "wait for that run to
        // finish" when the truth is "come back later" retries against the wrong condition.
        await using var world = new ApiWorld();
        using var client = world.CreateClient();
        string[] assets = ["L-401", "L-402", "L-403", "L-404", "L-405", "L-406", "L-407", "L-408"];
        List<string> runIds = [];

        foreach (var asset in assets)
        {
            using var started = await StartRemediationAsync(client, asset);
            started.EnsureSuccessStatusCode();
            var report = await started.Content.ReadFromJsonAsync<OperationsAgentWorkflowRunReport>(
                JsonOptions, TestContext.Current.CancellationToken);
            runIds.Add(report!.RunId);
        }

        await WaitForPendingApprovalsAsync(client, assets.Length);

        using var sameAsset = await StartRemediationAsync(client, "L-401");
        Assert.Equal(HttpStatusCode.Conflict, sameAsset.StatusCode);
        var conflict = await sameAsset.Content.ReadFromJsonAsync<JsonElement>(JsonOptions, TestContext.Current.CancellationToken);
        Assert.Contains("already in progress", conflict.GetProperty("title").GetString(), StringComparison.Ordinal);

        using var overCapacity = await StartRemediationAsync(client, "L-409");
        Assert.Equal(HttpStatusCode.TooManyRequests, overCapacity.StatusCode);
        var capacity = await overCapacity.Content.ReadFromJsonAsync<JsonElement>(JsonOptions, TestContext.Current.CancellationToken);
        Assert.Contains("capacity reached", capacity.GetProperty("title").GetString(), StringComparison.OrdinalIgnoreCase);

        // Capacity is a queue, not a wall: once the runs finish, the ninth is admitted.
        await DenyEveryPendingApprovalAsync(client);

        foreach (var runId in runIds)
        {
            await WaitForCompletionAsync(client, runId);
        }

        using var admitted = await StartRemediationAsync(client, "L-409");
        admitted.EnsureSuccessStatusCode();
        var ninth = await admitted.Content.ReadFromJsonAsync<OperationsAgentWorkflowRunReport>(
            JsonOptions, TestContext.Current.CancellationToken);

        // Answer and drain it too: a run still in flight when the host stops logs its cancellation
        // into a logger that is already gone.
        await DenyEveryPendingApprovalAsync(client, waitFor: 1);
        await WaitForCompletionAsync(client, ninth!.RunId);
    }

    private static Task<HttpResponseMessage> StartRemediationAsync(HttpClient client, string assetId) =>
        client.PostAsJsonAsync(
            "/api/operations-agent/remediation",
            new OperationsAgentRemediationRequest(assetId),
            JsonOptions,
            TestContext.Current.CancellationToken);

    private static async Task<IReadOnlyList<OperationsAgentPendingApproval>> WaitForPendingApprovalsAsync(HttpClient client, int count)
    {
        for (var attempt = 0; attempt < 200; attempt++)
        {
            var pending = await client.GetFromJsonAsync<IReadOnlyList<OperationsAgentPendingApproval>>(
                "/api/operations-agent/approvals", JsonOptions, TestContext.Current.CancellationToken) ?? [];

            if (pending.Count >= count)
            {
                return pending;
            }

            await Task.Delay(50, TestContext.Current.CancellationToken);
        }

        throw new TimeoutException($"Only fewer than {count} approvals were parked in time.");
    }

    private static async Task DenyEveryPendingApprovalAsync(HttpClient client, int waitFor = 0)
    {
        var pending = waitFor > 0
            ? await WaitForPendingApprovalsAsync(client, waitFor)
            : await client.GetFromJsonAsync<IReadOnlyList<OperationsAgentPendingApproval>>(
                "/api/operations-agent/approvals", JsonOptions, TestContext.Current.CancellationToken) ?? [];

        foreach (var approval in pending)
        {
            using var response = await client.PostAsJsonAsync(
                $"/api/operations-agent/approvals/{approval.Id}",
                new OperationsAgentApprovalDecision(false),
                JsonOptions,
                TestContext.Current.CancellationToken);
            response.EnsureSuccessStatusCode();
        }
    }

    private static async Task WaitForCompletionAsync(HttpClient client, string runId)
    {
        for (var attempt = 0; attempt < 200; attempt++)
        {
            var report = await client.GetFromJsonAsync<OperationsAgentWorkflowRunReport>(
                $"/api/operations-agent/remediation/runs/{runId}", JsonOptions, TestContext.Current.CancellationToken);

            if (report is { Completed: true })
            {
                return;
            }

            await Task.Delay(50, TestContext.Current.CancellationToken);
        }

        throw new TimeoutException($"Remediation run {runId} did not complete in time.");
    }

    /// <summary>
    /// The real service with its outside world replaced: no model, no Energy Hub, no Azure
    /// credential chain, and no stage synchronizer polling a Command Center that is not there.
    /// </summary>
    [Fact]
    public async Task ADelegationThatExceedsTheBudgetIsReportedAsATimeoutRatherThanAFailure()
    {
        // The consult owns a budget of its own, and when it expires the cancellation has to be
        // translated. Left unmapped it escapes as a bare 500, which tells the operator the service
        // is broken when what actually happened is that a peer was slow.
        await using var world = new ApiWorld(DemoStage.A2ADelegation)
        {
            Agent =
            {
                OnConsultWorkforceAsync = (_, _) => throw new OperationsAgentTimedOutException(
                    "The Operations Agent request exceeded its 150-second execution budget.",
                    new OperationCanceledException())
            }
        };
        using var client = world.CreateClient();

        using var response = await client.PostAsJsonAsync(
            "/api/operations-agent/workforce-consult",
            new OperationsAgentRequest("Anything on L-417?", null),
            JsonOptions,
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.GatewayTimeout, response.StatusCode);
    }

    [Fact]
    public async Task AConsultThatNeverReachedTheComposerReportsNoLocalRoundTrip()
    {
        // A failed consult skips composition entirely. Reporting a round trip anyway would put a
        // model call in the operator's trace that never happened - the exact dishonesty the
        // capability trace exists to prevent.
        var unreachable = new OperationsAgentRemoteConsult(
            "Caesarea Workforce Agent", "unreachable", "unstated", string.Empty, "A2A",
            "Anything on L-417?", Answer: string.Empty, Failure: "Connection refused.");

        await using var world = new ApiWorld(DemoStage.A2ADelegation)
        {
            Agent =
            {
                OnConsultWorkforceAsync = (_, _) => Task.FromResult(new OperationsAgentAnswer(
                    "The workforce domain could not be consulted, so this answer has no maintenance context.",
                    string.Empty, [], [], [], [], OperationsAgentToolSource.Local, 0, [], unreachable))
            }
        };
        using var client = world.CreateClient();

        using var response = await client.PostAsJsonAsync(
            "/api/operations-agent/workforce-consult",
            new OperationsAgentRequest("Anything on L-417?", null),
            JsonOptions,
            TestContext.Current.CancellationToken);

        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<OperationsAgentResponse>(
            JsonOptions, TestContext.Current.CancellationToken);

        Assert.Equal(0, body!.ModelRoundTrips);
        Assert.Equal("Connection refused.", body.RemoteConsult!.Failure);
    }

    [Fact]
    public async Task TheHabitatToggleIsRefusedBelowTheHostingStage()
    {
        // The switch only means something once the stage introduces the second habitat; flipped
        // earlier it would silently promise a routing the Command Center does not yet surface.
        await using var world = new ApiWorld(DemoStage.A2ADelegation);
        using var client = world.CreateClient();

        using var response = await client.PostAsJsonAsync(
            "/api/operations-agent/habitat/",
            new OperationsAgentHabitatStatus(OperationsAgentHabitat.FoundryHosted),
            JsonOptions,
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("Hosting", await ReadRequiredStageAsync(response));

        var status = await client.GetFromJsonAsync<OperationsAgentHabitatStatus>(
            "/api/operations-agent/habitat/", JsonOptions, TestContext.Current.CancellationToken);
        Assert.Equal(OperationsAgentHabitat.Local, status!.Habitat);
    }

    [Fact]
    public async Task TheToolSourceToggleIsRefusedBelowTheMcpToolsStage()
    {
        await using var world = new ApiWorld(DemoStage.Skills);
        using var client = world.CreateClient();

        using var response = await client.PostAsJsonAsync(
            "/api/operations-agent/tool-source/",
            new OperationsAgentToolSourceStatus(OperationsAgentToolSource.Mcp),
            JsonOptions,
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("McpTools", await ReadRequiredStageAsync(response));
    }

    [Fact]
    public async Task TheWorkflowDefinitionToggleIsRefusedBelowTheWorkflowStage()
    {
        await using var world = new ApiWorld(DemoStage.InteractiveInput);
        using var client = world.CreateClient();

        using var response = await client.PostAsJsonAsync(
            "/api/operations-agent/workflow-definition/",
            new OperationsAgentWorkflowDefinitionModeStatus(OperationsAgentWorkflowDefinitionMode.Yaml),
            JsonOptions,
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("Workflow", await ReadRequiredStageAsync(response));

        // Reading the switch is harmless at any stage: the Command Center badges its panel with it.
        var status = await client.GetFromJsonAsync<OperationsAgentWorkflowDefinitionModeStatus>(
            "/api/operations-agent/workflow-definition/", JsonOptions, TestContext.Current.CancellationToken);
        Assert.Equal(OperationsAgentWorkflowDefinitionMode.Code, status!.Mode);
    }

    [Fact]
    public async Task TheWorkflowDurabilityToggleIsRefusedBelowTheWorkflowStageAndReadableAtAnyStage()
    {
        await using var world = new ApiWorld(DemoStage.InteractiveInput);
        using var client = world.CreateClient();

        using var response = await client.PostAsJsonAsync(
            "/api/operations-agent/workflow-durability/",
            new OperationsAgentWorkflowDurabilityModeStatus(OperationsAgentWorkflowDurabilityMode.Checkpointed),
            JsonOptions,
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("Workflow", await ReadRequiredStageAsync(response));

        var status = await client.GetFromJsonAsync<OperationsAgentWorkflowDurabilityModeStatus>(
            "/api/operations-agent/workflow-durability/", JsonOptions, TestContext.Current.CancellationToken);
        Assert.Equal(OperationsAgentWorkflowDurabilityMode.InMemory, status!.Mode);
    }

    [Fact]
    public async Task TheWorkflowDurabilityToggleFlipsAndTheDefinitionCardFollows()
    {
        await using var world = new ApiWorld(DemoStage.Workflow);
        using var client = world.CreateClient();

        using var response = await client.PostAsJsonAsync(
            "/api/operations-agent/workflow-durability/",
            new OperationsAgentWorkflowDurabilityModeStatus(OperationsAgentWorkflowDurabilityMode.Checkpointed),
            JsonOptions,
            TestContext.Current.CancellationToken);
        response.EnsureSuccessStatusCode();

        var definition = await client.GetFromJsonAsync<OperationsAgentWorkflowDefinition>(
            "/api/operations-agent/remediation/definition", JsonOptions, TestContext.Current.CancellationToken);

        Assert.Equal(OperationsAgentWorkflowDurabilityMode.Checkpointed, definition!.Durability);
        Assert.NotNull(definition.ServiceStartedAt);
    }

    [Fact]
    public async Task TheWorkflowDefinitionToggleFlipsAndTheDefinitionFollows()
    {
        await using var world = new ApiWorld(DemoStage.Workflow);
        using var client = world.CreateClient();

        using var response = await client.PostAsJsonAsync(
            "/api/operations-agent/workflow-definition/",
            new OperationsAgentWorkflowDefinitionModeStatus(OperationsAgentWorkflowDefinitionMode.Yaml),
            JsonOptions,
            TestContext.Current.CancellationToken);
        response.EnsureSuccessStatusCode();

        var definition = await client.GetFromJsonAsync<OperationsAgentWorkflowDefinition>(
            "/api/operations-agent/remediation/definition", JsonOptions, TestContext.Current.CancellationToken);

        Assert.Equal(OperationsAgentWorkflowDefinitionMode.Yaml, definition!.Source.Mode);
        Assert.NotNull(definition.Source.ContentHash);
        Assert.Null(definition.Error);
        Assert.Contains("approval", definition.Mermaid, StringComparison.Ordinal);
    }

    [Fact]
    public async Task TheWorkflowDefinitionToggleRejectsAnUndefinedValue()
    {
        await using var world = new ApiWorld(DemoStage.Workflow);
        using var client = world.CreateClient();

        using var content = new StringContent("""{"mode":42}""", System.Text.Encoding.UTF8, "application/json");
        using var response = await client.PostAsync(
            new Uri("/api/operations-agent/workflow-definition/", UriKind.Relative), content, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task ARejectedYamlDefinitionRefusesTheRunWithItsReasons()
    {
        // A file the declarative runtime would partly skip never runs: the start is refused with
        // the reason, so the panel shows what to fix instead of a run that silently lost a step.
        var path = Path.Combine(Path.GetTempPath(), $"restore-remediation-{Guid.NewGuid():N}.yaml");
        await File.WriteAllTextAsync(
            path,
            """
            kind: Workflow
            trigger:
              kind: OnConversationStart
              id: broken
              actions:
                - kind: If
                  id: gate
                  condition: =true
            """,
            TestContext.Current.CancellationToken);

        try
        {
            await using var world = new ApiWorld(DemoStage.Workflow, services =>
            {
                services.RemoveAll<RemediationWorkflowFile>();
                services.AddSingleton(new RemediationWorkflowFile(path));
            });
            world.Services.GetRequiredService<WorkflowDefinitionSwitch>().Current = OperationsAgentWorkflowDefinitionMode.Yaml;
            using var client = world.CreateClient();

            using var response = await StartRemediationAsync(client, "L-417");

            Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
            var problem = await response.Content.ReadFromJsonAsync<JsonElement>(JsonOptions, TestContext.Current.CancellationToken);
            Assert.Contains("kind: If", problem.GetProperty("detail").GetString(), StringComparison.Ordinal);
        }
        finally
        {
            File.Delete(path);
        }
    }

    // The refusal names the stage that would allow the switch, so the switchboard can offer to go there.
    private static async Task<string?> ReadRequiredStageAsync(HttpResponseMessage response)
    {
        using var problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        return problem.RootElement.GetProperty("requiredStage").GetString();
    }

    [Fact]
    public async Task TheHabitatToggleRejectsAnUndefinedValue()
    {
        // Enum binding accepts any integer; a switch stuck on an undefined value would route
        // nothing while the badge displayed something. Whichever layer rejects it, the client
        // must see a 400 and the switch must not move.
        await using var world = new ApiWorld(DemoStage.Hosting);
        using var client = world.CreateClient();

        using var content = new StringContent("""{"habitat":42}""", System.Text.Encoding.UTF8, "application/json");
        using var response = await client.PostAsync(
            new Uri("/api/operations-agent/habitat/", UriKind.Relative), content, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var status = await client.GetFromJsonAsync<OperationsAgentHabitatStatus>(
            "/api/operations-agent/habitat/", JsonOptions, TestContext.Current.CancellationToken);
        Assert.Equal(OperationsAgentHabitat.Local, status!.Habitat);
    }

    [Fact]
    public async Task TheHabitatToggleFlipsAndReadsBackAtTheHostingStage()
    {
        await using var world = new ApiWorld(DemoStage.Hosting);
        using var client = world.CreateClient();

        using var response = await client.PostAsJsonAsync(
            "/api/operations-agent/habitat/",
            new OperationsAgentHabitatStatus(OperationsAgentHabitat.FoundryHosted),
            JsonOptions,
            TestContext.Current.CancellationToken);

        response.EnsureSuccessStatusCode();

        var status = await client.GetFromJsonAsync<OperationsAgentHabitatStatus>(
            "/api/operations-agent/habitat/", JsonOptions, TestContext.Current.CancellationToken);
        Assert.Equal(OperationsAgentHabitat.FoundryHosted, status!.Habitat);
    }

    private sealed class ApiWorld : IAsyncDisposable
    {
        private readonly WebApplicationFactory<FoundryOperationsAgent> _factory;

        public ApiWorld(DemoStage stage = DemoStage.ToolApproval, Action<IServiceCollection>? configureServices = null)
        {
            _factory = new WebApplicationFactory<FoundryOperationsAgent>().WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment("Development");
                // Never the presenter's own checkpoint store: each world gets an empty one.
                builder.UseSetting("OperationsAgentApi:WorkflowCheckpointDirectory", CheckpointDirectory);
                builder.ConfigureServices(services =>
                {
                    services.RemoveAll<IOperationsAgent>();
                    services.AddSingleton<IOperationsAgent>(Agent);
                    services.RemoveAll<DemoStageGate>();
                    services.AddSingleton(new DemoStageGate(stage));
                    services.RemoveAll<TokenCredential>();
                    services.AddSingleton<TokenCredential>(new StubTokenCredential());
                    services.RemoveAll<IEnergyReadGateway>();
                    services.AddSingleton<IEnergyReadGateway>(new FakeEnergyReadGateway
                    {
                        State = CreateOverriddenTwin("L-417"),
                        Activity = [],
                        OnGetStateAsync = (assetId, _, _) => Task.FromResult(CreateOverriddenTwin(assetId))
                    });
                    services.RemoveAll<IEnergyCommandGateway>();
                    services.AddSingleton<IEnergyCommandGateway>(new FakeEnergyCommandGateway());
                    var synchronizer = services.FirstOrDefault(descriptor =>
                        descriptor.ImplementationType == typeof(DemoStageSynchronizer));

                    if (synchronizer is not null)
                    {
                        services.Remove(synchronizer);
                    }

                    configureServices?.Invoke(services);
                });
            });
        }

        public FakeOperationsAgent Agent { get; } = new();

        public string CheckpointDirectory { get; } = Path.Combine(Path.GetTempPath(), "caesarea-api-runs-" + Guid.NewGuid().ToString("N"));

        public IServiceProvider Services => _factory.Services;

        public HttpClient CreateClient() => _factory.CreateClient();

        public async ValueTask DisposeAsync()
        {
            // Any run still parked on an unanswered approval is released before the host stops.
            Services.GetRequiredService<RemediationWorkflowService>().CancelActiveRuns();
            await _factory.DisposeAsync();
        }

        private static EnergyOperationalTwin CreateOverriddenTwin(string assetId) => new(
            assetId,
            DemoAssets.NorthPromenadeArea,
            ReportedIsOn: true,
            DesiredIsOn: true,
            IsDaylight: true,
            ExpectedScheduledState: false,
            ManualOverride: true,
            ControllerHealthInfo.Healthy,
            LastCommand: null,
            LastMaintenanceTime: null,
            HasRecentMaintenance: false,
            OpenIncidentId: null,
            LastReportedAt: DateTimeOffset.UtcNow,
            OperationalContext.None,
            StateRevision: 1);
    }

    private sealed class SpecialistResponseHandler(TimeSpan delay, HttpStatusCode status) : HttpMessageHandler
    {
        public int Calls { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Calls++;
            await Task.Delay(delay, cancellationToken);
            return new HttpResponseMessage(status) { Content = new StringContent("specialist result") };
        }
    }
}

internal sealed class FakeOperationsAgent : IOperationsAgent
{
    public Func<string, string?, string, Task<OperationsAgentAnswer>>? OnAskAsync { get; set; }

    public Func<string, string, Task<OperationsAgentAnswer>>? OnConsultWorkforceAsync { get; set; }

    public Task<OperationsAgentAnswer> ConsultWorkforceAsync(
        string question, string correlationId, CancellationToken cancellationToken) =>
        OnConsultWorkforceAsync is not null
            ? OnConsultWorkforceAsync(question, correlationId)
            : Task.FromResult(new OperationsAgentAnswer(
                "The workforce domain answered.", string.Empty, [], [], [], [],
                OperationsAgentToolSource.Local, 1, [],
                new OperationsAgentRemoteConsult(
                    "Caesarea Workforce Agent", "Caesarea Smart City - Workforce Management",
                    "asset-maintenance-situation", "Does not disclose labour cost.", "A2A (HTTP+JSON)",
                    question, "Answer.", Failure: null)));

    public Task<OperationsAgentAnswer> AskAsync(
        string question, string? sessionId, string correlationId, CancellationToken cancellationToken) =>
        OnAskAsync is not null
            ? OnAskAsync(question, sessionId, correlationId)
            : Task.FromResult(new OperationsAgentAnswer(
                "L-417 is lit under a manual override.",
                sessionId ?? "session-1",
                [],
                [],
                [],
                [],
                OperationsAgentToolSource.Local,
                1,
                [],
                null));
}

/// <summary>
/// Stands in for the Azure credential chain: the test must never spawn the CLI and PowerShell
/// probes DefaultAzureCredential performs, and no request under test reaches Foundry.
/// </summary>
internal sealed class StubTokenCredential : TokenCredential
{
    public override AccessToken GetToken(TokenRequestContext requestContext, CancellationToken cancellationToken) =>
        new("stub-token", DateTimeOffset.UtcNow.AddHours(1));

    public override ValueTask<AccessToken> GetTokenAsync(TokenRequestContext requestContext, CancellationToken cancellationToken) =>
        ValueTask.FromResult(GetToken(requestContext, cancellationToken));
}
