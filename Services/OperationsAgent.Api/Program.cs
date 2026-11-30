using Azure;
using Azure.AI.Projects;
using Azure.Core;
using Azure.Identity;
using Microsoft.Extensions.Http.Resilience;
using Microsoft.Extensions.Options;
using OperationsAgent.Api.Configuration;
using OperationsAgent.Api.Services;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.Services.AddOpenApi();
builder.Services.AddOptions<OperationsAgentApiOptions>()
    .BindConfiguration(OperationsAgentApiOptions.SectionName)
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services.AddHttpClient<IEnergyReadGateway, HttpEnergyReadGateway>((serviceProvider, client) =>
{
    var options = serviceProvider.GetRequiredService<IOptions<OperationsAgentApiOptions>>().Value;
    client.BaseAddress = new Uri(options.EnergyHubBaseUri, UriKind.Absolute);
});
builder.Services.AddHttpClient<IEnergyCommandGateway, HttpEnergyCommandGateway>((serviceProvider, client) =>
{
    var options = serviceProvider.GetRequiredService<IOptions<OperationsAgentApiOptions>>().Value;
    client.BaseAddress = new Uri(options.EnergyHubBaseUri, UriKind.Absolute);
});
builder.Services.AddHttpClient<ICommandCenterStageReader, CommandCenterStageReader>((serviceProvider, client) =>
{
    var options = serviceProvider.GetRequiredService<IOptions<OperationsAgentApiOptions>>().Value;
    client.BaseAddress = new Uri(options.CommandCenterBaseUri, UriKind.Absolute);
});
// Read-only: the agent may discover the incident the city already tracks, never raise one.
builder.Services.AddHttpClient<IIncidentGateway, CommandCenterIncidentGateway>((serviceProvider, client) =>
{
    var options = serviceProvider.GetRequiredService<IOptions<OperationsAgentApiOptions>>().Value;
    client.BaseAddress = new Uri(options.CommandCenterBaseUri, UriKind.Absolute);
});

// AIProjectClient and DefaultAzureCredential construction is lazy: neither performs network or authentication
// calls until a token is requested, so the service still starts cleanly in Deterministic mode even when no
// Azure credential is available. The credential is a shared singleton because its chain-selection cache is
// per instance; the background warmup below runs the expensive discovery off the request path.
builder.Services.AddSingleton<TokenCredential>(new DefaultAzureCredential());
builder.Services.AddSingleton(serviceProvider =>
{
    var options = serviceProvider.GetRequiredService<IOptions<OperationsAgentApiOptions>>().Value;
    return new AIProjectClient(
        new Uri(options.FoundryProjectEndpoint, UriKind.Absolute),
        serviceProvider.GetRequiredService<TokenCredential>());
});
builder.Services.AddSingleton<FoundryCredentialWarmup>();
builder.Services.AddHostedService<DemoStageSynchronizer>();
builder.Services.AddSingleton(_ =>
{
    var initialStage = Enum.TryParse<DemoStage>(builder.Configuration["DemoStage"], out var configuredStage)
        ? configuredStage
        : DemoStage.Deterministic;
    return new DemoStageGate(initialStage);
});
builder.Services.AddSingleton<AgentSessionStore>();
builder.Services.AddSingleton<SimulatedWorkKnowledgeSearch>();
builder.Services.AddSingleton<IWorkKnowledgeSearch>(serviceProvider => serviceProvider.GetRequiredService<SimulatedWorkKnowledgeSearch>());
builder.Services.AddSingleton<ICaseMemoryStore, InMemoryCaseMemoryStore>();
builder.Services.AddSingleton<ToolSourceSwitch>();
builder.Services.AddSingleton<AgentHabitatSwitch>();
builder.Services.AddSingleton<PendingApprovalStore>();
builder.Services.AddSingleton<StageTransitionEffects>();
builder.Services.AddSingleton<IWorkItemGateway, SimulatedWorkItemGateway>();
builder.Services.AddSingleton<SecurityConsultSwitch>();
builder.Services.AddSingleton<SecurityAgentWarmup>();
builder.Services.AddHttpClient(SecurityAgentWarmup.HttpClientName, (serviceProvider, client) =>
{
    var options = serviceProvider.GetRequiredService<IOptions<OperationsAgentApiOptions>>().Value;
    client.BaseAddress = new Uri(options.SecurityAgentBaseUri, UriKind.Absolute);
});
// The HTTP client the Security Agent's MCP transport rides on. Note what is absent: this service
// has no client for the Security Hub itself.
#pragma warning disable EXTEXP0001 // Replace the default short-request pipeline for a whole specialist run.
builder.Services.AddHttpClient("securityagent-mcp", (serviceProvider, client) =>
    {
        var options = serviceProvider.GetRequiredService<IOptions<OperationsAgentApiOptions>>().Value;
        client.BaseAddress = new Uri(options.SecurityAgentBaseUri, UriKind.Absolute);
    })
    // The specialist has a 45-second execution budget. The default 10-second attempt timeout
    // cancels its model call before it can answer. Keep transport bounded just outside that
    // budget, and never retry a POST that would start the specialist's investigation again.
    .RemoveAllResilienceHandlers()
    .AddStandardResilienceHandler(resilience =>
    {
        resilience.Retry.DisableForUnsafeHttpMethods();
        resilience.AttemptTimeout.Timeout = TimeSpan.FromSeconds(50);
        resilience.TotalRequestTimeout.Timeout = TimeSpan.FromSeconds(55);
        resilience.CircuitBreaker.SamplingDuration = TimeSpan.FromSeconds(100);
    });
#pragma warning restore EXTEXP0001
builder.Services.AddSingleton<WorkforceAgentWarmup>();
builder.Services.AddHttpClient(WorkforceAgentWarmup.HttpClientName, (serviceProvider, client) =>
{
    var options = serviceProvider.GetRequiredService<IOptions<OperationsAgentApiOptions>>().Value;
    client.BaseAddress = new Uri(options.WorkforceAgentBaseUri, UriKind.Absolute);
});
builder.Services.AddSingleton<WorkforceDelegation>();
#pragma warning disable EXTEXP0001 // RemoveAllResilienceHandlers: replacing the default pipeline per client is this API's purpose.
builder.Services.AddHttpClient(WorkforceDelegation.HttpClientName, (serviceProvider, client) =>
    {
        var options = serviceProvider.GetRequiredService<IOptions<OperationsAgentApiOptions>>().Value;
        client.BaseAddress = new Uri(options.WorkforceAgentBaseUri, UriKind.Absolute);
    })
    // A delegated task is a whole agent run on the other side - search, choose, read, compose - not
    // an ordinary request, and the default 10 second attempt timeout aborts it every time. Retrying
    // would be worse than the abort: it would run the peer's entire investigation a second time. The
    // budget sits just above the delegation's own, so a slow peer is reported by this service in its
    // own words rather than surfacing as a transport exception.
    .RemoveAllResilienceHandlers()
    .AddStandardResilienceHandler(resilience =>
    {
        resilience.Retry.DisableForUnsafeHttpMethods();
        resilience.AttemptTimeout.Timeout = TimeSpan.FromSeconds(70);
        resilience.TotalRequestTimeout.Timeout = TimeSpan.FromSeconds(75);
        resilience.CircuitBreaker.SamplingDuration = TimeSpan.FromSeconds(150);
    });
#pragma warning restore EXTEXP0001
// The remediation workflow runs under the presenter-selected definition: the code-built graph, or
// the declarative YAML read from the repository on every run.
builder.Services.AddSingleton<WorkflowDefinitionSwitch>();
builder.Services.AddSingleton(new RemediationWorkflowFile(RemediationWorkflowYaml.LocateRepositoryFile()));
// ...and with the presenter-selected durability: in memory, or checkpointed to a file store
// (outside the repository unless configured) so a run waiting for approval survives a restart.
builder.Services.AddSingleton<WorkflowDurabilitySwitch>();
builder.Services.AddSingleton(serviceProvider =>
{
    var options = serviceProvider.GetRequiredService<IOptions<OperationsAgentApiOptions>>().Value;
    return new RemediationRunStore(string.IsNullOrWhiteSpace(options.WorkflowCheckpointDirectory)
        ? RemediationRunStore.DefaultRootDirectory
        : options.WorkflowCheckpointDirectory);
});
builder.Services.AddSingleton(serviceProvider => new RemediationWorkflowOptions(TimeSpan.FromSeconds(
    serviceProvider.GetRequiredService<IOptions<OperationsAgentApiOptions>>().Value.WorkflowRunBudgetSeconds)));
builder.Services.AddSingleton<RemediationWorkflowService>();
builder.Services.AddHostedService<RemediationRunRecovery>();
// The HTTP client the MCP transport rides on; service discovery and the standard resilience
// pipeline apply like any other outbound client.
builder.Services.AddHttpClient("energyhub-mcp", (serviceProvider, client) =>
{
    var options = serviceProvider.GetRequiredService<IOptions<OperationsAgentApiOptions>>().Value;
    client.BaseAddress = new Uri(options.EnergyHubBaseUri, UriKind.Absolute);
});
builder.Services.AddSingleton<IOperationsAgent>(serviceProvider =>
{
    var options = serviceProvider.GetRequiredService<IOptions<OperationsAgentApiOptions>>().Value;
    var skillsDirectory = SkillCatalog.ResolveDirectory(options.SkillsDirectory);

    if (skillsDirectory is null)
    {
        OperationsAgentEndpointLog.SkillsDirectoryMissing(
            serviceProvider.GetRequiredService<ILogger<FoundryOperationsAgent>>(),
            options.SkillsDirectory);
    }

    return new FoundryOperationsAgent(
        serviceProvider.GetRequiredService<AIProjectClient>(),
        serviceProvider.GetRequiredService<IEnergyReadGateway>(),
        serviceProvider.GetRequiredService<AgentSessionStore>(),
        serviceProvider.GetRequiredService<IWorkKnowledgeSearch>(),
        serviceProvider.GetRequiredService<ICaseMemoryStore>(),
        serviceProvider.GetRequiredService<DemoStageGate>(),
        serviceProvider.GetRequiredService<ToolSourceSwitch>(),
        serviceProvider.GetRequiredService<PendingApprovalStore>(),
        serviceProvider.GetRequiredService<RemediationWorkflowService>(),
        serviceProvider.GetRequiredService<IWorkItemGateway>(),
        serviceProvider.GetRequiredService<IIncidentGateway>(),
        serviceProvider.GetRequiredService<SecurityConsultSwitch>(),
        serviceProvider.GetRequiredService<WorkforceDelegation>(),
        serviceProvider.GetRequiredService<IHttpClientFactory>(),
        McpEndpoint.Create(options.EnergyHubBaseUri),
        McpEndpoint.Create(options.SecurityAgentBaseUri),
        skillsDirectory,
        options.ModelDeploymentName,
        options.AgentName,
        options.MaxFunctionIterations,
        TimeSpan.FromSeconds(options.RequestTimeoutSeconds),
        serviceProvider.GetRequiredService<ILoggerFactory>(),
        serviceProvider.GetRequiredService<ILogger<FoundryOperationsAgent>>());
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseHttpsRedirection();
app.MapDefaultEndpoints();
app.MapDemoBreakpoints(DemoSnippets.AgentCreation, DemoSnippets.FunctionTool, DemoSnippets.Session, DemoSnippets.Knowledge, DemoSnippets.CaseMemory, DemoSnippets.Skills, DemoSnippets.McpClient, DemoSnippets.Workflow, DemoSnippets.ToolApproval, DemoSnippets.A2ADelegation);

// Instantiate the workflow service at startup: the code-built graph's diagram renders once here,
// so a wiring or graph error fails the service start instead of the first panel load.
_ = app.Services.GetRequiredService<RemediationWorkflowService>();

var operationsAgent = app.MapGroup("/api/operations-agent")
    .WithTags("Operations Agent");

operationsAgent.MapPost("/ask", AskAsync);

// The delegated consult. It is a route of its own precisely because it is not a tool the model may
// pick: this service decides to give another domain's agent a task. It is still an agent endpoint,
// so it validates its input and reports failure exactly as /ask does - the two share both.
operationsAgent.MapPost("/workforce-consult", ConsultWorkforceAsync);

// Stage propagation from the presenter switchboard; the gate blocks agent invocation whenever the
// authoritative stage it holds (pushed or reconciled) is Deterministic.
var demoStage = app.MapGroup("/api/operations-agent/demo-stage")
    .WithTags("Demo Stage");

demoStage.MapGet("/", (DemoStageGate stageGate) => TypedResults.Ok(stageGate.GetCurrent()));

// Presenter control over the simulated work-knowledge fixture: withholding the evidence shows the
// agent reporting missing evidence instead of inventing a work order.
var workKnowledge = app.MapGroup("/api/operations-agent/work-knowledge")
    .WithTags("Work Knowledge");

workKnowledge.MapGet("/", (SimulatedWorkKnowledgeSearch search) =>
    TypedResults.Ok(new WorkKnowledgeStatus(search.EvidencePresent)));
workKnowledge.MapPost("/", (WorkKnowledgeStatus status, SimulatedWorkKnowledgeSearch search) =>
{
    search.EvidencePresent = status.EvidencePresent;
    return TypedResults.Ok(new WorkKnowledgeStatus(search.EvidencePresent));
});

// The agent's case memory: closed investigations recorded by the operator, recalled later as
// hypotheses. Closing a case requires the Memory stage; clearing is a presenter reset.
var cases = app.MapGroup("/api/operations-agent/cases")
    .WithTags("Case Memory");

cases.MapGet("/", (ICaseMemoryStore store) => TypedResults.Ok(CreateCaseMemoryStatus(store)));
cases.MapPost("/", (HttpContext context, OperationsAgentCloseCaseRequest request, ICaseMemoryStore store, DemoStageGate stageGate) =>
{
    if (stageGate.GetCurrent().Id < DemoStage.Memory)
    {
        return Results.Problem(ProblemDetailsFactory.Create(
            StatusCodes.Status409Conflict,
            "Case memory disabled in the current demo stage",
            $"Closing a case requires the Memory stage; the current stage is {stageGate.GetCurrent().Name}.",
            context.GetCorrelationId()));
    }

    if (CloseCaseValidation.Validate(request) is { } validationError)
    {
        return Results.BadRequest(ProblemDetailsFactory.Create(
            StatusCodes.Status400BadRequest,
            "Invalid request",
            validationError,
            context.GetCorrelationId()));
    }

    try
    {
        var closedCase = store.Record(request.AssetId, request.Symptom, request.Resolution);
        return Results.Ok(new OperationsAgentRecalledCase(
            closedCase.CaseId, closedCase.AssetId, closedCase.Symptom, closedCase.Resolution, closedCase.ClosedAt));
    }
    catch (ArgumentException exception)
    {
        return Results.BadRequest(ProblemDetailsFactory.Create(
            StatusCodes.Status400BadRequest,
            "Invalid request",
            exception.Message,
            context.GetCorrelationId()));
    }
});
cases.MapPost("/clear", (ICaseMemoryStore store) =>
{
    store.Clear();
    return TypedResults.Ok(CreateCaseMemoryStatus(store));
});

// Operator-approval bridge, shared by all three control points: a paused MCP tool (MRTR), the
// remediation workflow's approval node, and the framework intercepting a protected capability the
// model selected. The Command Center lists them and posts the decision, which releases the paused
// work. Each entry carries its own control point, so the surface is not named after one of them.
var approvals = app.MapGroup("/api/operations-agent/approvals")
    .WithTags("Operator Approvals");

approvals.MapGet("/", (PendingApprovalStore store) => TypedResults.Ok(store.GetAll()));
approvals.MapPost("/{id}", (HttpContext context, string id, OperationsAgentApprovalDecision decision, PendingApprovalStore store, DemoStageGate stageGate) =>
{
    if (stageGate.GetCurrent().Id < DemoStage.InteractiveInput)
    {
        return Results.Problem(ProblemDetailsFactory.Create(
            StatusCodes.Status409Conflict,
            "Operator approvals disabled in the current demo stage",
            $"Answering an approval requires the Interactive Input stage or later; the current stage is {stageGate.GetCurrent().Name}.",
            context.GetCorrelationId()));
    }

    return store.TryRespond(id, decision.Approved)
        ? Results.Ok()
        : Results.NotFound(ProblemDetailsFactory.Create(
            StatusCodes.Status404NotFound,
            "Pending approval not found",
            $"No approval request with id {id} is awaiting a decision.",
            context.GetCorrelationId()));
});

// The explicit remediation workflow: a code-built orchestration graph run on demand, with
// live steps and a self-rendered definition. Available only at the Workflow stage.
var remediation = app.MapGroup("/api/operations-agent/remediation")
    .WithTags("Remediation Workflow");

remediation.MapPost("/", (HttpContext context, OperationsAgentRemediationRequest request, RemediationWorkflowService workflowService, DemoStageGate stageGate) =>
{
    if (CreateWorkflowStageProblem(context, stageGate) is { } stageProblem)
    {
        return stageProblem;
    }

    if (string.IsNullOrWhiteSpace(request.AssetId) || request.AssetId.Length > 64)
    {
        return Results.BadRequest(ProblemDetailsFactory.Create(
            StatusCodes.Status400BadRequest,
            "Invalid request",
            "A remediation run requires an asset identifier of at most 64 characters.",
            context.GetCorrelationId()));
    }

    var assetId = request.AssetId.Trim();
    var started = workflowService.TryStartRun(assetId, context.GetCorrelationId());

    return started.Outcome switch
    {
        RemediationStartOutcome.Started => Results.Ok(started.Report),
        RemediationStartOutcome.AssetAlreadyRunning => Results.Problem(ProblemDetailsFactory.Create(
            StatusCodes.Status409Conflict,
            "Remediation already in progress",
            $"A remediation workflow run is already in flight for {assetId}; wait for it to finish before starting another.",
            context.GetCorrelationId())),
        // A refused definition is the presenter's file, not the city: 422 with the reasons, so the
        // panel shows exactly what to fix and nothing ran.
        RemediationStartOutcome.DefinitionRejected => Results.Problem(ProblemDetailsFactory.Create(
            StatusCodes.Status422UnprocessableEntity,
            "Workflow definition rejected",
            started.Problem ?? "The YAML workflow definition was rejected.",
            context.GetCorrelationId())),
        _ => Results.Problem(ProblemDetailsFactory.Create(
            StatusCodes.Status429TooManyRequests,
            "Remediation capacity reached",
            "As many remediation workflow runs are in flight as this service admits; wait for one to finish.",
            context.GetCorrelationId()))
    };
});
// A caller that asked the agent to remediate holds its own correlation, not a run id; this lets
// it find, watch, and approve the run the agent started on its behalf.
remediation.MapGet("/runs", (HttpContext context, string correlationId, RemediationWorkflowService workflowService, DemoStageGate stageGate) =>
{
    if (CreateWorkflowStageProblem(context, stageGate) is { } stageProblem)
    {
        return stageProblem;
    }

    if (string.IsNullOrWhiteSpace(correlationId))
    {
        return Results.BadRequest(ProblemDetailsFactory.Create(
            StatusCodes.Status400BadRequest,
            "Invalid request",
            "A correlation identifier is required to look up a workflow run.",
            context.GetCorrelationId()));
    }

    // Most asks start no workflow, so "no run for this correlation" is the ordinary answer, not an
    // error. It is reported as No Content rather than an empty 200 body, which a JSON client cannot
    // deserialize - and which surfaced as a raw serializer error in the Command Center.
    return workflowService.FindRunByCorrelation(correlationId) is { } run
        ? Results.Ok(run)
        : Results.NoContent();
});
remediation.MapGet("/work-items", (HttpContext context, IWorkItemGateway workItems, DemoStageGate stageGate) =>
    CreateWorkflowStageProblem(context, stageGate) is { } stageProblem
        ? stageProblem
        : Results.Ok(workItems.GetAll()));
remediation.MapGet("/definition", (HttpContext context, RemediationWorkflowService workflowService, DemoStageGate stageGate) =>
    CreateWorkflowStageProblem(context, stageGate) is { } stageProblem
        ? stageProblem
        : Results.Ok(workflowService.GetDefinition()));
remediation.MapGet("/runs/{runId}", (HttpContext context, string runId, RemediationWorkflowService workflowService, DemoStageGate stageGate) =>
{
    if (CreateWorkflowStageProblem(context, stageGate) is { } stageProblem)
    {
        return stageProblem;
    }

    return workflowService.GetRun(runId) is { } report
        ? Results.Ok(report)
        : Results.NotFound(ProblemDetailsFactory.Create(
            StatusCodes.Status404NotFound,
            "Workflow run not found",
            $"No remediation workflow run with id {runId} exists.",
            context.GetCorrelationId()));
});

// Presenter toggle: which definition the remediation workflow runs - the code-built graph or the
// declarative YAML. Available only at the Workflow stage, where the workflow exists; the GET is
// ungated so the Command Center can badge its panel at any stage. A run reads the switch once, so
// a flip never changes a run already in flight.
var workflowDefinition = app.MapGroup("/api/operations-agent/workflow-definition")
    .WithTags("Workflow Definition");

workflowDefinition.MapGet("/", (WorkflowDefinitionSwitch definitionSwitch) =>
    TypedResults.Ok(new OperationsAgentWorkflowDefinitionModeStatus(definitionSwitch.Current)));
workflowDefinition.MapPost("/", (HttpContext context, OperationsAgentWorkflowDefinitionModeStatus status, WorkflowDefinitionSwitch definitionSwitch, DemoStageGate stageGate, ILoggerFactory loggerFactory) =>
{
    if (!Enum.IsDefined(status.Mode))
    {
        return Results.Problem(ProblemDetailsFactory.Create(
            StatusCodes.Status400BadRequest,
            "Unknown workflow definition",
            $"'{status.Mode}' is not a defined workflow definition mode.",
            context.GetCorrelationId()));
    }

    if (stageGate.GetCurrent().Id < DemoStage.Workflow)
    {
        return CreateSwitchStageProblem(context, stageGate, DemoStage.Workflow, "Workflow definition toggle disabled in the current demo stage", "Selecting the workflow definition");
    }

    definitionSwitch.Current = status.Mode;
    var logger = loggerFactory.CreateLogger("OperationsAgent.Api.WorkflowDefinitionEndpoint");
    var correlationId = context.GetCorrelationId();
    OperationsAgentEndpointLog.WorkflowDefinitionSelected(logger, status.Mode, correlationId);
    return Results.Ok(new OperationsAgentWorkflowDefinitionModeStatus(definitionSwitch.Current));
});

// Presenter toggle: where new remediation runs keep their state - only in memory, or checkpointed
// to a file store so a run waiting for approval survives a restart. Built like the definition
// switch: the POST is gated to the Workflow stage, the GET is ungated for the Command Center's
// badge, and a run reads it once, so a flip never changes a run already in flight.
var workflowDurability = app.MapGroup("/api/operations-agent/workflow-durability")
    .WithTags("Workflow Durability");

workflowDurability.MapGet("/", (WorkflowDurabilitySwitch durabilitySwitch) =>
    TypedResults.Ok(new OperationsAgentWorkflowDurabilityModeStatus(durabilitySwitch.Current)));
workflowDurability.MapPost("/", (HttpContext context, OperationsAgentWorkflowDurabilityModeStatus status, WorkflowDurabilitySwitch durabilitySwitch, DemoStageGate stageGate, ILoggerFactory loggerFactory) =>
{
    if (!Enum.IsDefined(status.Mode))
    {
        return Results.Problem(ProblemDetailsFactory.Create(
            StatusCodes.Status400BadRequest,
            "Unknown workflow durability",
            $"'{status.Mode}' is not a defined workflow durability mode.",
            context.GetCorrelationId()));
    }

    if (stageGate.GetCurrent().Id < DemoStage.Workflow)
    {
        return CreateSwitchStageProblem(context, stageGate, DemoStage.Workflow, "Workflow durability toggle disabled in the current demo stage", "Selecting the workflow durability");
    }

    durabilitySwitch.Current = status.Mode;
    var logger = loggerFactory.CreateLogger("OperationsAgent.Api.WorkflowDurabilityEndpoint");
    var correlationId = context.GetCorrelationId();
    OperationsAgentEndpointLog.WorkflowDurabilitySelected(logger, status.Mode, correlationId);
    return Results.Ok(new OperationsAgentWorkflowDurabilityModeStatus(durabilitySwitch.Current));
});

// Presenter toggle: whether the agent may consult the Security Operations Agent. The same
// question answered with it off and on is what shows the second agent earning its cost.
var securityConsult = app.MapGroup("/api/operations-agent/security-consult")
    .WithTags("Security Consult");

securityConsult.MapGet("/", (SecurityConsultSwitch consult) =>
    TypedResults.Ok(new OperationsAgentSecurityConsultStatus(consult.Enabled)));
securityConsult.MapPost("/", (HttpContext context, OperationsAgentSecurityConsultStatus status, SecurityConsultSwitch consult, DemoStageGate stageGate) =>
{
    if (stageGate.GetCurrent().Id < DemoStage.MultiAgent)
    {
        return Results.Problem(ProblemDetailsFactory.Create(
            StatusCodes.Status409Conflict,
            "Security consult disabled in the current demo stage",
            $"Consulting the Security Operations Agent requires the MultiAgent stage; the current stage is {stageGate.GetCurrent().Name}.",
            context.GetCorrelationId()));
    }

    consult.Enabled = status.Enabled;
    return Results.Ok(new OperationsAgentSecurityConsultStatus(consult.Enabled));
});

// Presenter toggle: where the streetlight tool comes from. Available only once the McpTools
// stage introduces the mechanism; the flip itself is the lecture beat.
var toolSource = app.MapGroup("/api/operations-agent/tool-source")
    .WithTags("Tool Source");

toolSource.MapGet("/", (ToolSourceSwitch toolSourceSwitch) =>
    TypedResults.Ok(new OperationsAgentToolSourceStatus(toolSourceSwitch.Current)));
toolSource.MapPost("/", (HttpContext context, OperationsAgentToolSourceStatus status, ToolSourceSwitch toolSourceSwitch, DemoStageGate stageGate) =>
{
    if (stageGate.GetCurrent().Id < DemoStage.McpTools)
    {
        return CreateSwitchStageProblem(context, stageGate, DemoStage.McpTools, "Tool source toggle disabled in the current demo stage", "Selecting the tool source");
    }

    toolSourceSwitch.Current = status.Source;
    return Results.Ok(new OperationsAgentToolSourceStatus(toolSourceSwitch.Current));
});

// Presenter toggle: which habitat answers the Command Center's questions. Available only once the
// Hosting stage introduces the second habitat; the flip itself is the lecture beat. The GET is
// ungated on purpose - the Command Center polls it to badge the panel, and reading a switch is
// harmless at any stage.
var habitat = app.MapGroup("/api/operations-agent/habitat")
    .WithTags("Agent Habitat");

habitat.MapGet("/", (AgentHabitatSwitch habitatSwitch) =>
    TypedResults.Ok(new OperationsAgentHabitatStatus(habitatSwitch.Current)));
habitat.MapPost("/", (HttpContext context, OperationsAgentHabitatStatus status, AgentHabitatSwitch habitatSwitch, DemoStageGate stageGate) =>
{
    // Enum model binding accepts any integer, and a switch stuck on an undefined value would
    // route nothing while displaying something.
    if (!Enum.IsDefined(status.Habitat))
    {
        return Results.Problem(ProblemDetailsFactory.Create(
            StatusCodes.Status400BadRequest,
            "Unknown agent habitat",
            $"'{status.Habitat}' is not a defined agent habitat.",
            context.GetCorrelationId()));
    }

    if (stageGate.GetCurrent().Id < DemoStage.Hosting)
    {
        return CreateSwitchStageProblem(context, stageGate, DemoStage.Hosting, "Agent habitat toggle disabled in the current demo stage", "Selecting the agent habitat");
    }

    habitatSwitch.Current = status.Habitat;
    return Results.Ok(new OperationsAgentHabitatStatus(habitatSwitch.Current));
});
demoStage.MapPost("/", (DemoStageStatus stage, DemoStageGate stageGate, FoundryCredentialWarmup credentialWarmup, StageTransitionEffects transitionEffects) =>
{
    var previous = stageGate.GetCurrent();
    var applied = stageGate.SetCurrent(stage);
    transitionEffects.Apply(previous.Id, applied.Id);

    // Entering an agent-enabled stage triggers the one-time credential warmup, so the Deterministic
    // stage keeps its promise that no AI credential is used.
    if (stageGate.IsAgentEnabled)
    {
        credentialWarmup.EnsureStarted();
    }

    return TypedResults.Ok(applied);
});

await app.RunAsync();

// A presenter switch the stage refuses names the stage that would allow it, as data beside the
// sentence, so the switchboard can offer to move there instead of leaving a status code on screen.
static IResult CreateSwitchStageProblem(HttpContext context, DemoStageGate stageGate, DemoStage required, string title, string action)
{
    var problem = ProblemDetailsFactory.Create(
        StatusCodes.Status409Conflict,
        title,
        $"{action} requires the {required} stage; the current stage is {stageGate.GetCurrent().Name}.",
        context.GetCorrelationId());
    problem.Extensions[DemoStageProblemExtensions.RequiredStage] = required.ToString();

    return Results.Problem(problem);
}

static IResult? CreateWorkflowStageProblem(HttpContext context, DemoStageGate stageGate) =>
    stageGate.GetCurrent().Id < DemoStage.Workflow
        ? Results.Problem(ProblemDetailsFactory.Create(
            StatusCodes.Status409Conflict,
            "Remediation workflow disabled in the current demo stage",
            $"The remediation workflow requires the Workflow stage; the current stage is {stageGate.GetCurrent().Name}.",
            context.GetCorrelationId()))
        : null;

static OperationsAgentCaseMemoryStatus CreateCaseMemoryStatus(ICaseMemoryStore store) =>
    new([.. store.GetAll().Select(closedCase => new OperationsAgentRecalledCase(
        closedCase.CaseId, closedCase.AssetId, closedCase.Symptom, closedCase.Resolution, closedCase.ClosedAt))]);

static async Task<IResult> AskAsync(
    HttpContext context,
    OperationsAgentRequest request,
    IOperationsAgent agent,
    DemoStageGate stageGate,
    FoundryCredentialWarmup credentialWarmup,
    IOptions<OperationsAgentApiOptions> options,
    ILoggerFactory loggerFactory,
    CancellationToken cancellationToken)
{
    var logger = loggerFactory.CreateLogger("OperationsAgent.Api.AskEndpoint");

    if (!stageGate.IsAgentEnabled)
    {
        return TypedResults.Problem(ProblemDetailsFactory.Create(
            StatusCodes.Status409Conflict,
            "Operations Agent disabled in the current demo stage",
            $"The Operations Agent requires an agent-enabled stage; the current stage is {stageGate.GetCurrent().Name}.",
            context.GetCorrelationId()));
    }

    // Safety net in case no stage propagation started the warmup; a no-op after the first call.
    credentialWarmup.EnsureStarted();
    try
    {
        if (RejectInvalidQuestion(request.Question, context) is { } invalid)
        {
            return invalid;
        }

        var correlationId = context.GetCorrelationId();

        // Conversational follow-ups become available at the Session stage; earlier stages run
        // every question as an independent request even when a client sends a session identifier.
        var sessionId = stageGate.GetCurrent().Id >= DemoStage.Session ? request.SessionId : null;
        var reply = await agent.AskAsync(request.Question, sessionId, correlationId, cancellationToken);

        if (string.IsNullOrWhiteSpace(reply.Answer))
        {
            return TypedResults.Problem(ProblemDetailsFactory.Create(
                StatusCodes.Status502BadGateway,
                "Operations Agent returned no answer",
                "The model returned an empty answer.",
                correlationId));
        }

        return TypedResults.Ok(new OperationsAgentResponse(
            options.Value.AgentName,
            reply.Answer,
            reply.SessionId,
            reply.ToolCalls,
            reply.Evidence,
            reply.RecalledCases,
            reply.Skills,
            reply.ToolSource,
            reply.ModelRoundTrips,
            correlationId,
            reply.Delegations,
            reply.RemoteConsult));
    }
    catch (Exception exception) when (MapAgentFailure(exception, context, logger) is { } failure)
    {
        return failure;
    }
}

// The two agent endpoints fail in the same ways, because behind both is the same model, the same
// credential and the same execution budget. One mapping keeps them from drifting into two different
// stories about the same failure - a divergence a caller can only discover in production.
static IResult? MapAgentFailure(Exception exception, HttpContext context, ILogger logger) => exception switch
{
    ArgumentException => TypedResults.BadRequest(ProblemDetailsFactory.Create(
        StatusCodes.Status400BadRequest,
        "Invalid request",
        exception.Message,
        context.GetCorrelationId())),
    OperationsAgentSessionExpiredException => TypedResults.Problem(ProblemDetailsFactory.Create(
        StatusCodes.Status410Gone,
        "Conversational session expired",
        $"{exception.Message} Ask the question again to start a new session.",
        context.GetCorrelationId())),
    HttpRequestException => TypedResults.Problem(ProblemDetailsFactory.Create(
        StatusCodes.Status502BadGateway,
        "Operations Agent tool unavailable",
        $"The authoritative Energy Hub could not be reached: {exception.Message}",
        context.GetCorrelationId())),
    OperationsAgentApprovalLoopException => TypedResults.Problem(ProblemDetailsFactory.Create(
        StatusCodes.Status409Conflict,
        "Tool approval was not resolved",
        $"{exception.Message} Nothing is left pending; start a new request.",
        context.GetCorrelationId())),
    OperationsAgentToolUnavailableException => TypedResults.Problem(ProblemDetailsFactory.Create(
        StatusCodes.Status502BadGateway,
        "Operations Agent tool unavailable",
        exception.Message,
        context.GetCorrelationId())),
    OperationsAgentTimedOutException => TimedOut(exception, context, logger),
    CredentialUnavailableException => AuthenticationProblem(
        exception, context, logger, StatusCodes.Status503ServiceUnavailable,
        "Operations Agent authentication unavailable",
        "No supported Azure credential is available to invoke Microsoft Foundry."),
    AuthenticationFailedException => AuthenticationProblem(
        exception, context, logger, StatusCodes.Status502BadGateway,
        "Operations Agent authentication failed",
        "Microsoft Foundry authentication failed for the Operations Agent."),
    RequestFailedException failed => TypedResults.Problem(ProblemDetailsFactory.Create(
        failed.Status is >= 400 and < 600 ? failed.Status : StatusCodes.Status502BadGateway,
        "Operations Agent invocation failed",
        $"Microsoft Foundry rejected the Operations Agent request: {failed.Message}",
        context.GetCorrelationId())),
    // Anything else is unrecognized, and swallowing it here would turn a real defect into a tidy
    // status code. Returning null leaves it to escape unchanged.
    _ => null
};

static IResult TimedOut(Exception exception, HttpContext context, ILogger logger)
{
    OperationsAgentEndpointLog.ExecutionTimedOut(logger, context.GetCorrelationId(), exception);
    return TypedResults.Problem(ProblemDetailsFactory.Create(
        StatusCodes.Status504GatewayTimeout,
        "Operations Agent request timed out",
        exception.Message,
        context.GetCorrelationId()));
}

static IResult AuthenticationProblem(
    Exception exception, HttpContext context, ILogger logger, int statusCode, string title, string detail)
{
    OperationsAgentEndpointLog.AuthenticationFailed(logger, context.GetCorrelationId(), exception);
    return TypedResults.Problem(ProblemDetailsFactory.Create(statusCode, title, detail, context.GetCorrelationId()));
}

// The delegated consult, validated and failure-mapped like /ask. What it does not share is the
// agent-enabled gate: this beat has a stage of its own, and a peer answering below it would show a
// capability the audience has not been given yet.
static async Task<IResult> ConsultWorkforceAsync(
    HttpContext context,
    OperationsAgentRequest request,
    IOperationsAgent agent,
    DemoStageGate stageGate,
    WorkforceAgentWarmup workforceWarmup,
    IOptions<OperationsAgentApiOptions> options,
    ILoggerFactory loggerFactory,
    CancellationToken cancellationToken)
{
    var logger = loggerFactory.CreateLogger("OperationsAgent.Api.WorkforceConsultEndpoint");
    var correlationId = context.GetCorrelationId();

    if (stageGate.GetCurrent().Id < DemoStage.A2ADelegation)
    {
        return TypedResults.Problem(ProblemDetailsFactory.Create(
            StatusCodes.Status409Conflict,
            "Workforce consult disabled in the current demo stage",
            $"Consulting the workforce domain requires the A2A Delegation stage; the current stage is {stageGate.GetCurrent().Name}.",
            correlationId));
    }

    // Safety net in case no stage propagation woke the peer; a no-op after the first call.
    workforceWarmup.EnsureStarted();

    try
    {
        if (RejectInvalidQuestion(request.Question, context) is { } invalid)
        {
            return invalid;
        }

        var reply = await agent.ConsultWorkforceAsync(request.Question, correlationId, cancellationToken);

        // A consult the peer contributed nothing to is not an answer to relay: the composed text
        // would be this agent's own guesswork wearing the peer's attribution.
        if (reply.RemoteConsult is { Failure: null } consulted && string.IsNullOrWhiteSpace(consulted.Answer))
        {
            return TypedResults.Problem(ProblemDetailsFactory.Create(
                StatusCodes.Status502BadGateway,
                "The workforce domain returned no answer",
                "The peer agent was reached but its reply was empty.",
                correlationId));
        }

        if (string.IsNullOrWhiteSpace(reply.Answer))
        {
            return TypedResults.Problem(ProblemDetailsFactory.Create(
                StatusCodes.Status502BadGateway,
                "Operations Agent returned no answer",
                "The model returned an empty answer.",
                correlationId));
        }

        return TypedResults.Ok(new OperationsAgentResponse(
            options.Value.AgentName, reply.Answer, reply.SessionId, reply.ToolCalls, reply.Evidence,
            reply.RecalledCases, reply.Skills, reply.ToolSource, reply.ModelRoundTrips, correlationId,
            reply.Delegations, reply.RemoteConsult));
    }
    catch (Exception exception) when (MapAgentFailure(exception, context, logger) is { } failure)
    {
        return failure;
    }
}

// Both endpoints bound the question the same way: an unbounded prompt is a cost and a
// context-window problem before it is anything else.
static IResult? RejectInvalidQuestion(string question, HttpContext context)
{
    const int maxQuestionLength = 1000;
    ArgumentException.ThrowIfNullOrWhiteSpace(question);

    return question.Length > maxQuestionLength
        ? TypedResults.BadRequest(ProblemDetailsFactory.Create(
            StatusCodes.Status400BadRequest,
            "Invalid request",
            $"The question must be at most {maxQuestionLength} characters.",
            context.GetCorrelationId()))
        : null;
}
