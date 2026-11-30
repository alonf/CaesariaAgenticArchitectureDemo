using System.Text.Json;
using System.Text.Json.Nodes;
using OperationsAgent.Api.Services;
using OperationsAgent.Contracts;

namespace Caesarea.Deterministic.Tests;

/// <summary>
/// The remediation workflow outliving its process: a checkpointed run parked at its approval gate
/// is stopped the way a crash stops it, a new service is built over the same store, and the run
/// is resumed at the same gate - in both definitions. Every execute rule still holds after the
/// resume, an answer found on disk authorizes nothing, and anything that cannot be resumed exactly
/// where it parked is reported, never executed. In memory, nothing survives.
/// </summary>
public sealed partial class RemediationWorkflowServiceTests
{
    private static readonly JsonSerializerOptions RecordJson = new(JsonSerializerDefaults.Web) { WriteIndented = true };

    [Theory]
    [MemberData(nameof(BothDefinitions))]
    public async Task ACheckpointedRunWaitingForApprovalIsResumedAfterARestartAndExecutesOnApprove(OperationsAgentWorkflowDefinitionMode mode)
    {
        await using var world = new WorkflowWorld(mode, OperationsAgentWorkflowDurabilityMode.Checkpointed, CreateTwin(reportedIsOn: true, manualOverride: true));
        var report = world.Service.StartRun("L-417", "wf-durable-approve-corr");
        var approvalId = await world.WaitForApprovalAsync();
        var parked = ParkedRecord(world, report.RunId);
        var question = Assert.Single(world.Approvals.GetAll());

        await world.RestartAsync();

        // The same question, under the same approval id, asked by the new process.
        Assert.Equal(approvalId, await world.WaitForApprovalAsync());
        var asked = Assert.Single(world.Approvals.GetAll());
        Assert.Equal((question.Message, question.RequestedAt, question.CorrelationId), (asked.Message, asked.RequestedAt, asked.CorrelationId));
        Assert.Equal(question.ToolArguments!.Select(argument => (argument.Name, argument.Value)), asked.ToolArguments!.Select(argument => (argument.Name, argument.Value)));

        // The run view after the resume: what completed before the crash, the gate waiting, and
        // the marker naming the checkpoint the gate parked at.
        var resumed = world.Service.GetRun(report.RunId)!;
        Assert.False(resumed.Completed);
        Assert.Equal(OperationsAgentWorkflowDurabilityMode.Checkpointed, resumed.Durability);
        Assert.Equal(mode, resumed.Definition!.Mode);
        Assert.Equal(
            [("validate", "Completed"), ("policy", "Completed"), ("approval", "Waiting")],
            resumed.Steps.Select(step => (step.ExecutorId, step.Status)));
        Assert.Equal(parked.Gate!.CheckpointId, resumed.Resume!.CheckpointId);
        Assert.Equal([("validate", "policy"), ("policy", "approval")], resumed.Transitions!.Select(edge => (edge.From, edge.To)));
        // The engine re-raised exactly the request the record names.
        Assert.Equal(parked.Gate.RequestId, ParkedRecord(world, report.RunId).Gate!.RequestId);
        Assert.Equal(0, world.CommandGateway.RestoreCalls);

        Assert.True(world.Approvals.TryRespond(approvalId, approved: true));
        var finished = await world.WaitForCompletionAsync(report.RunId);

        Assert.Equal("Succeeded", finished.Status);
        Assert.True(finished.Resolved);
        Assert.Equal(1, world.CommandGateway.RestoreCalls);
        // Bound to the revision the operator was shown before the crash.
        Assert.Equal(parked.Plan!.ValidatedStateRevision, world.CommandGateway.LastExpectedStateRevision);
        Assert.Equal("wf-durable-approve-corr", world.CommandGateway.LastCorrelationId);
        Assert.Equal(["validate", "policy", "approval", "execute", "verify", "complete"], finished.Steps.Select(step => step.ExecutorId));
        Assert.All(finished.Steps, step => Assert.Equal("Completed", step.Status));
        Assert.NotNull(finished.Resume);
        AssertOneRowPerStep(finished);
    }

    [Theory]
    [MemberData(nameof(BothDefinitions))]
    public async Task ADenialAfterTheResumeLeavesTheAssetUntouched(OperationsAgentWorkflowDefinitionMode mode)
    {
        await using var world = new WorkflowWorld(mode, OperationsAgentWorkflowDurabilityMode.Checkpointed, CreateTwin(reportedIsOn: true, manualOverride: true));
        var report = world.Service.StartRun("L-417", "wf-durable-deny-corr");
        await world.WaitForApprovalAsync();

        await world.RestartAsync();
        Assert.True(world.Approvals.TryRespond(await world.WaitForApprovalAsync(), approved: false));
        var finished = await world.WaitForCompletionAsync(report.RunId);

        Assert.Equal("Unresolved", finished.Status);
        Assert.Equal(0, world.CommandGateway.RestoreCalls);
        Assert.Empty(world.WorkItems.Created);
        Assert.Equal(
            [("approval", "Declined"), ("execute", "Skipped"), ("verify", "Unresolved")],
            finished.Steps.Where(step => step.ExecutorId is "approval" or "execute" or "verify").Select(step => (step.ExecutorId, step.Status)));
    }

    [Theory]
    [MemberData(nameof(BothDefinitions))]
    public async Task AnApprovalAfterTheResumeIsNotHonouredForAStateThatMovedWhileTheServiceWasDown(OperationsAgentWorkflowDefinitionMode mode)
    {
        await using var world = new WorkflowWorld(mode, OperationsAgentWorkflowDurabilityMode.Checkpointed, CreateTwin(reportedIsOn: true, manualOverride: true));
        var report = world.Service.StartRun("L-417", "wf-durable-stale-corr");
        await world.WaitForApprovalAsync();

        await world.StopAsync();
        world.Mutate(twin => twin with { LastReportedAt = twin.LastReportedAt.AddMinutes(1) });
        world.Start();

        // The operator answers the question they were shown - for the revision before the move.
        Assert.True(world.Approvals.TryRespond(await world.WaitForApprovalAsync(), approved: true));
        var finished = await world.WaitForCompletionAsync(report.RunId);

        Assert.False(finished.CommandExecuted);
        Assert.Equal(0, world.CommandGateway.RestoreCalls);
        Assert.Contains("does not carry over", finished.Steps.Single(step => step.ExecutorId == "execute").Detail!, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [MemberData(nameof(BothDefinitions))]
    public async Task ARunWhoseApprovalWindowExpiredWhileTheServiceWasDownIsWithdrawnNotResumed(OperationsAgentWorkflowDefinitionMode mode)
    {
        await using var world = new WorkflowWorld(mode, OperationsAgentWorkflowDurabilityMode.Checkpointed, CreateTwin(reportedIsOn: true, manualOverride: true));
        var report = world.Service.StartRun("L-417", "wf-durable-expired-corr");
        await world.WaitForApprovalAsync();

        // The service comes back six minutes later: past the five-minute deadline stored with the run.
        await world.RestartAsync(new TestTimeProvider(DateTimeOffset.UtcNow.AddMinutes(6)));
        var finished = world.Service.GetRun(report.RunId)!;

        Assert.True(finished.Completed);
        Assert.Equal("Cancelled", finished.Status);
        Assert.Empty(world.Approvals.GetAll());
        Assert.Equal(0, world.CommandGateway.RestoreCalls);
        Assert.Empty(world.WorkItems.Created);
        var gate = finished.Steps.Single(step => step.ExecutorId == "approval");
        Assert.Equal("Skipped", gate.Status);
        Assert.StartsWith("Withdrawn: the approval window expired while the service was down", gate.Detail, StringComparison.Ordinal);
        Assert.DoesNotContain(finished.Steps, step => step.ExecutorId is "execute" or "workitem");
        Assert.Null(finished.Resume);
        Assert.Equal(RemediationRunPhase.Finished, ParkedRecord(world, report.RunId).Phase);
    }

    [Theory]
    [MemberData(nameof(BothDefinitions))]
    public async Task AStageChangeBeforeTheAnswerIsNotHonouredAfterTheResume(OperationsAgentWorkflowDefinitionMode mode)
    {
        await using var world = new WorkflowWorld(mode, OperationsAgentWorkflowDurabilityMode.Checkpointed, CreateTwin(reportedIsOn: true, manualOverride: true));
        var report = world.Service.StartRun("L-417", "wf-durable-stage-corr");
        await world.WaitForApprovalAsync();

        await world.RestartAsync();
        var approvalId = await world.WaitForApprovalAsync();
        world.MoveStageTo(DemoStage.Knowledge);
        Assert.True(world.Approvals.TryRespond(approvalId, approved: true));
        var finished = await world.WaitForCompletionAsync(report.RunId);

        Assert.False(finished.CommandExecuted);
        Assert.Equal(0, world.CommandGateway.RestoreCalls);
        Assert.Contains("left Workflow", finished.Steps.Single(step => step.ExecutorId == "execute").Detail!, StringComparison.Ordinal);
    }

    [Theory]
    [MemberData(nameof(BothDefinitions))]
    public async Task ARunIsWithdrawnWhenTheStageIsBelowWorkflowAfterTheRestart(OperationsAgentWorkflowDefinitionMode mode)
    {
        await using var world = new WorkflowWorld(mode, OperationsAgentWorkflowDurabilityMode.Checkpointed, CreateTwin(reportedIsOn: true, manualOverride: true));
        var report = world.Service.StartRun("L-417", "wf-durable-downgraded-corr");
        await world.WaitForApprovalAsync();

        await world.RestartAsync(stage: DemoStage.Knowledge);
        var finished = world.Service.GetRun(report.RunId)!;

        Assert.Equal("Cancelled", finished.Status);
        Assert.Empty(world.Approvals.GetAll());
        Assert.Equal(0, world.CommandGateway.RestoreCalls);
        Assert.StartsWith("Withdrawn: after the restart the demo stage is", finished.Steps.Single(step => step.ExecutorId == "approval").Detail, StringComparison.Ordinal);
    }

    [Fact]
    public async Task AResumedYamlRunKeepsItsSnapshotEvenWhenTheFileChangedWhileTheServiceWasDown()
    {
        using var yaml = TemporaryYaml.FromRepository(content => content);
        await using var world = new WorkflowWorld(
            OperationsAgentWorkflowDefinitionMode.Yaml, OperationsAgentWorkflowDurabilityMode.Checkpointed, CreateTwin(reportedIsOn: true, manualOverride: true), yamlPath: yaml.Path);
        var report = world.Service.StartRun("L-417", "wf-durable-snapshot-corr");
        await world.WaitForApprovalAsync();
        var startedWith = report.Definition!.ContentHash;

        await world.StopAsync();
        // The presenter deletes the gate while the service is down.
        yaml.Rewrite(RemoveGate);
        world.Start();

        // The resumed run still has its gate - it runs the text it started with.
        var approvalId = await world.WaitForApprovalAsync();
        var resumed = world.Service.GetRun(report.RunId)!;
        Assert.Equal(startedWith, resumed.Definition!.ContentHash);
        Assert.NotNull(resumed.Resume!.CurrentFileHash);
        Assert.NotEqual(startedWith, resumed.Resume.CurrentFileHash);

        Assert.True(world.Approvals.TryRespond(approvalId, approved: true));
        var finished = await world.WaitForCompletionAsync(report.RunId);
        Assert.Equal("Succeeded", finished.Status);
        Assert.Equal(1, world.CommandGateway.RestoreCalls);
        Assert.Equal(startedWith, finished.Definition!.ContentHash);

        // A new run reads the file as it now stands.
        world.Mutate(twin => twin with { ReportedIsOn = true, DesiredIsOn = true, ManualOverride = true });
        world.DefinitionSwitch.Current = OperationsAgentWorkflowDefinitionMode.Yaml;
        var next = await world.WaitForCompletionAsync(world.Service.StartRun("L-417", "wf-durable-after-edit-corr").RunId);
        Assert.Equal(resumed.Resume.CurrentFileHash, next.Definition!.ContentHash);
        Assert.DoesNotContain(next.Steps, step => step.ExecutorId == "approval");
        Assert.Equal(1, world.CommandGateway.RestoreCalls);
    }

    [Theory]
    [MemberData(nameof(BothDefinitions))]
    public async Task AnUnreadableCheckpointIsReportedAsUnresolvedAndNeverExecuted(OperationsAgentWorkflowDefinitionMode mode)
    {
        await using var world = new WorkflowWorld(mode, OperationsAgentWorkflowDurabilityMode.Checkpointed, CreateTwin(reportedIsOn: true, manualOverride: true));
        var report = world.Service.StartRun("L-417", "wf-durable-corrupt-corr");
        await world.WaitForApprovalAsync();

        await world.StopAsync();
        await File.WriteAllTextAsync(Path.Combine(world.StoreRoot, report.RunId, "checkpoints", "index.jsonl"), "{ this is not a checkpoint index", TestContext.Current.CancellationToken);
        world.Start();
        var finished = await world.WaitForCompletionAsync(report.RunId);

        Assert.Equal("Unresolved", finished.Status);
        Assert.StartsWith("Not resumed after the restart: its checkpoint store could not be read", finished.Summary, StringComparison.Ordinal);
        // Never resumed, so never marked as resumed; and the store's path is not shown.
        Assert.Null(finished.Resume);
        Assert.DoesNotContain(world.StoreRoot, finished.Summary, StringComparison.OrdinalIgnoreCase);
        Assert.Empty(world.Approvals.GetAll());
        Assert.Equal(0, world.CommandGateway.RestoreCalls);
        Assert.Equal("Unresolved", finished.Steps.Single(step => step.ExecutorId == "approval").Status);
    }

    [Theory]
    [MemberData(nameof(BothDefinitions))]
    public async Task AMissingGateCheckpointIsReportedAsUnresolvedAndNeverExecuted(OperationsAgentWorkflowDefinitionMode mode)
    {
        await using var world = new WorkflowWorld(mode, OperationsAgentWorkflowDurabilityMode.Checkpointed, CreateTwin(reportedIsOn: true, manualOverride: true));
        var report = world.Service.StartRun("L-417", "wf-durable-missing-corr");
        await world.WaitForApprovalAsync();
        var gate = ParkedRecord(world, report.RunId).Gate!;

        await world.StopAsync();
        // The index still names the gate's checkpoint, but its file is gone.
        foreach (var file in Directory.GetFiles(Path.Combine(world.StoreRoot, report.RunId, "checkpoints"), $"*{gate.CheckpointId}*"))
        {
            File.Delete(file);
        }

        world.Start();
        var finished = await world.WaitForCompletionAsync(report.RunId);

        Assert.Equal("Unresolved", finished.Status);
        Assert.Contains("could not be restored", finished.Summary, StringComparison.Ordinal);
        Assert.Null(finished.Resume);
        Assert.DoesNotContain(world.StoreRoot, finished.Summary, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(0, world.CommandGateway.RestoreCalls);
        Assert.Empty(world.Approvals.GetAll());
    }

    [Fact]
    public async Task AnUnreadableRunRecordIsReportedAsUnresolvedAndNeverExecuted()
    {
        await using var world = new WorkflowWorld(
            OperationsAgentWorkflowDefinitionMode.Code, OperationsAgentWorkflowDurabilityMode.Checkpointed, CreateTwin(reportedIsOn: true, manualOverride: true));
        var report = world.Service.StartRun("L-417", "wf-durable-record-corr");
        await world.WaitForApprovalAsync();

        await world.StopAsync();
        await File.WriteAllTextAsync(Path.Combine(world.StoreRoot, report.RunId, "run.json"), "{ \"runId\": ", TestContext.Current.CancellationToken);
        world.Start();
        var finished = world.Service.GetRun(report.RunId)!;

        Assert.True(finished.Completed);
        Assert.Equal("Unresolved", finished.Status);
        Assert.Contains("could not be read", finished.Summary, StringComparison.Ordinal);
        Assert.Empty(world.Approvals.GetAll());
        Assert.Equal(0, world.CommandGateway.RestoreCalls);
    }

    [Theory]
    [MemberData(nameof(BothDefinitions))]
    public async Task AForgedOrReplayedDecisionOnDiskAuthorizesNoRestore(OperationsAgentWorkflowDefinitionMode mode)
    {
        await using var world = new WorkflowWorld(mode, OperationsAgentWorkflowDurabilityMode.Checkpointed, CreateTwin(reportedIsOn: true, manualOverride: true));

        // A genuine approved decision from an earlier run, to replay.
        var earlier = world.Service.StartRun("L-417", "wf-durable-earlier-corr");
        Assert.True(world.Approvals.TryRespond(await world.WaitForApprovalAsync(), approved: true));
        await world.WaitForCompletionAsync(earlier.RunId);
        var replayed = ParkedRecord(world, earlier.RunId).Decision!;
        Assert.True(replayed.Approved);
        world.Mutate(twin => twin with { ReportedIsOn = true, DesiredIsOn = true, ManualOverride = true });

        var report = world.Service.StartRun("L-417", "wf-durable-forged-corr");
        await world.WaitForApprovalAsync();
        var parked = ParkedRecord(world, report.RunId);

        await world.StopAsync();
        // Forged: an approval for exactly this run's request and revision, with the run still
        // "waiting" so it resumes. Replayed: the earlier run's real approval, pasted in.
        EditRecord(world, report.RunId, record => record["decision"] = JsonSerializer.SerializeToNode(
            new RemediationApproval(parked.Gate!.RequestId, parked.Plan!.ValidatedStateRevision, Approved: true), RecordJson));
        world.Start();

        // Resumed and asking the operator again: the answer on disk is history, not authority.
        var approvalId = await world.WaitForApprovalAsync();
        await Task.Delay(200, TestContext.Current.CancellationToken);
        Assert.Equal(1, world.CommandGateway.RestoreCalls);
        Assert.Equal("Waiting", world.Service.GetRun(report.RunId)!.Steps.Single(step => step.ExecutorId == "approval").Status);

        await world.StopAsync();
        EditRecord(world, report.RunId, record => record["decision"] = JsonSerializer.SerializeToNode(replayed, RecordJson));
        world.Start();
        Assert.Equal(approvalId, await world.WaitForApprovalAsync());
        Assert.Equal(1, world.CommandGateway.RestoreCalls);

        // And a forged answer marked as already delivered is not resumed at all.
        await world.StopAsync();
        EditRecord(world, report.RunId, record => record["phase"] = nameof(RemediationRunPhase.Decided));
        world.Start();
        var finished = world.Service.GetRun(report.RunId)!;

        Assert.Equal("Unresolved", finished.Status);
        Assert.Contains("An answer is never carried into a new process", finished.Summary, StringComparison.Ordinal);
        // An approved answer may have reached execute before the crash: the panel says to look.
        Assert.Contains("whether its command reached the Energy Hub is not recorded", finished.Summary, StringComparison.Ordinal);
        Assert.DoesNotContain("Nothing more was executed", finished.Summary, StringComparison.Ordinal);
        Assert.Empty(world.Approvals.GetAll());
        Assert.Equal(1, world.CommandGateway.RestoreCalls);
    }

    [Fact]
    public async Task ARunInterruptedWhileExecuteWasRunningIsReportedAndNeverRunAgain()
    {
        await using var world = new WorkflowWorld(
            OperationsAgentWorkflowDefinitionMode.Code, OperationsAgentWorkflowDurabilityMode.Checkpointed, CreateTwin(reportedIsOn: true, manualOverride: false));
        var report = world.Service.StartRun("L-417", "wf-durable-mid-execute-corr");
        await world.WaitForCompletionAsync(report.RunId);

        await world.StopAsync();
        // What a crash during the execute step leaves: a running record whose execute row never closed.
        EditRecord(world, report.RunId, record =>
        {
            record["phase"] = nameof(RemediationRunPhase.Running);
            record["outcome"] = null;
            record["commandExecuted"] = false;
            var steps = record["steps"]!.AsArray();
            var execute = steps.Single(step => step!["executorId"]!.GetValue<string>() == "execute")!;
            execute["status"] = "Running";
            foreach (var later in steps.Where(step => step!["executorId"]!.GetValue<string>() is "verify" or "complete").ToList())
            {
                steps.Remove(later);
            }
        });
        world.Start();
        var finished = world.Service.GetRun(report.RunId)!;

        Assert.Equal("Unresolved", finished.Status);
        Assert.Contains("'execute' was running", finished.Summary, StringComparison.Ordinal);
        Assert.Contains("whether its command reached the Energy Hub is not recorded", finished.Summary, StringComparison.Ordinal);
        Assert.Equal("Unresolved", finished.Steps.Single(step => step.ExecutorId == "execute").Status);
        Assert.Equal(1, world.CommandGateway.RestoreCalls);
    }

    [Theory]
    [MemberData(nameof(BothDefinitions))]
    public async Task InMemoryNothingSurvivesARestart(OperationsAgentWorkflowDefinitionMode mode)
    {
        await using var world = new WorkflowWorld(mode, OperationsAgentWorkflowDurabilityMode.InMemory, CreateTwin(reportedIsOn: true, manualOverride: true));
        var report = world.Service.StartRun("L-417", "wf-memory-lost-corr");
        await world.WaitForApprovalAsync();
        Assert.Equal(OperationsAgentWorkflowDurabilityMode.InMemory, world.Service.GetRun(report.RunId)!.Durability);

        await world.RestartAsync();
        await Task.Delay(200, TestContext.Current.CancellationToken);

        Assert.Null(world.Service.GetRun(report.RunId));
        Assert.Null(world.Service.FindRunByCorrelation("wf-memory-lost-corr"));
        Assert.Empty(world.Approvals.GetAll());
        Assert.Empty(world.StoredRuns());
        Assert.False(Directory.Exists(world.StoreRoot));
        Assert.Equal(0, world.CommandGateway.RestoreCalls);
    }

    [Fact]
    public async Task ARunKeepsTheDurabilityItStartedWith()
    {
        await using var world = new WorkflowWorld(
            OperationsAgentWorkflowDefinitionMode.Code, OperationsAgentWorkflowDurabilityMode.Checkpointed, CreateTwin(reportedIsOn: true, manualOverride: true));
        var report = world.Service.StartRun("L-417", "wf-durable-flip-corr");
        var approvalId = await world.WaitForApprovalAsync();

        world.DurabilitySwitch.Current = OperationsAgentWorkflowDurabilityMode.InMemory;
        Assert.Equal(OperationsAgentWorkflowDurabilityMode.InMemory, world.Service.GetDefinition().Durability);
        Assert.True(world.Approvals.TryRespond(approvalId, approved: true));
        var finished = await world.WaitForCompletionAsync(report.RunId);

        Assert.Equal(OperationsAgentWorkflowDurabilityMode.Checkpointed, finished.Durability);
        Assert.Equal(RemediationRunPhase.Finished, ParkedRecord(world, report.RunId).Phase);
    }

    [Theory]
    [MemberData(nameof(BothDefinitions))]
    public async Task AResumedRunSurvivesASecondCrash(OperationsAgentWorkflowDefinitionMode mode)
    {
        await using var world = new WorkflowWorld(mode, OperationsAgentWorkflowDurabilityMode.Checkpointed, CreateTwin(reportedIsOn: true, manualOverride: true));
        var report = world.Service.StartRun("L-417", "wf-durable-twice-corr");
        var approvalId = await world.WaitForApprovalAsync();
        var gate = ParkedRecord(world, report.RunId).Gate!;

        await world.RestartAsync();
        Assert.Equal(approvalId, await world.WaitForApprovalAsync());
        await world.RestartAsync();
        Assert.Equal(approvalId, await world.WaitForApprovalAsync());

        // Still the gate's own checkpoint and request: a resume adds no checkpoint of its own.
        var again = ParkedRecord(world, report.RunId).Gate!;
        Assert.Equal((gate.RequestId, gate.CheckpointId), (again.RequestId, again.CheckpointId));
        Assert.True(world.Approvals.TryRespond(approvalId, approved: true));
        var finished = await world.WaitForCompletionAsync(report.RunId);

        Assert.Equal("Succeeded", finished.Status);
        Assert.Equal(1, world.CommandGateway.RestoreCalls);
    }

    public static TheoryData<OperationsAgentWorkflowDefinitionMode, string> TornFiles => new()
    {
        { OperationsAgentWorkflowDefinitionMode.Code, "checkpoint" },
        { OperationsAgentWorkflowDefinitionMode.Yaml, "checkpoint" },
        { OperationsAgentWorkflowDefinitionMode.Code, "index" },
        { OperationsAgentWorkflowDefinitionMode.Yaml, "index" }
    };

    [Theory]
    [MemberData(nameof(TornFiles))]
    public async Task ATornCheckpointOrIndexIsReportedAsUnresolvedAndNeverExecuted(OperationsAgentWorkflowDefinitionMode mode, string torn)
    {
        await using var world = new WorkflowWorld(mode, OperationsAgentWorkflowDurabilityMode.Checkpointed, CreateTwin(reportedIsOn: true, manualOverride: true));
        var report = world.Service.StartRun("L-417", $"wf-durable-torn-{torn}-corr");
        await world.WaitForApprovalAsync();
        var gate = ParkedRecord(world, report.RunId).Gate!;

        await world.StopAsync();
        // A write cut short: the file holds only its first half.
        var checkpoints = Path.Combine(world.StoreRoot, report.RunId, "checkpoints");
        var file = torn == "index"
            ? Path.Combine(checkpoints, "index.jsonl")
            : Directory.GetFiles(checkpoints, $"*{gate.CheckpointId}*").Single();
        var bytes = await File.ReadAllBytesAsync(file, TestContext.Current.CancellationToken);
        await File.WriteAllBytesAsync(file, bytes[..(bytes.Length / 2)], TestContext.Current.CancellationToken);
        world.Start();
        var finished = await world.WaitForCompletionAsync(report.RunId);

        Assert.Equal("Unresolved", finished.Status);
        Assert.StartsWith("Not resumed after the restart", finished.Summary, StringComparison.Ordinal);
        Assert.Null(finished.Resume);
        Assert.Empty(world.Approvals.GetAll());
        Assert.Equal(0, world.CommandGateway.RestoreCalls);
    }

    [Theory]
    [MemberData(nameof(BothDefinitions))]
    public async Task ADeadlineOnDiskIsNeverTrustedBeyondTheBudget(OperationsAgentWorkflowDefinitionMode mode)
    {
        await using var world = new WorkflowWorld(mode, OperationsAgentWorkflowDurabilityMode.Checkpointed, CreateTwin(reportedIsOn: true, manualOverride: true));
        var report = world.Service.StartRun("L-417", "wf-durable-unbounded-corr");
        await world.WaitForApprovalAsync();

        // No deadline (a run started under a debugger), then one a century away (an edited record):
        // six minutes after the start, both are past the five-minute budget.
        foreach (var deadline in new JsonNode?[] { null, JsonValue.Create(DateTimeOffset.UtcNow.AddYears(100)) })
        {
            await world.StopAsync();
            EditRecord(world, report.RunId, record => record["deadline"] = deadline?.DeepClone());
            world.Start(new TestTimeProvider(DateTimeOffset.UtcNow.AddMinutes(6)), resume: false);
            Assert.False(world.Service.GetRun(report.RunId)!.Completed);
            world.MoveStageTo(DemoStage.Workflow);
            world.Service.ResumePersistedRuns();
            var finished = world.Service.GetRun(report.RunId)!;

            Assert.Equal("Cancelled", finished.Status);
            Assert.StartsWith("Withdrawn: the approval window expired while the service was down", finished.Steps.Single(step => step.ExecutorId == "approval").Detail, StringComparison.Ordinal);
            Assert.Empty(world.Approvals.GetAll());

            // Put the run back to waiting for the second round.
            await world.StopAsync();
            EditRecord(world, report.RunId, record =>
            {
                record["phase"] = nameof(RemediationRunPhase.Waiting);
                record["outcome"] = null;
            });
            world.Start(resume: false);
        }

        Assert.Equal(0, world.CommandGateway.RestoreCalls);
    }

    public static TheoryData<string> IncompleteRecords =>
    [
        "definition-null",
        "definition-mode-missing",
        "asset-null",
        "steps-null",
        "finished-without-outcome",
        "waiting-without-gate",
        "decided-without-decision",
        "not-an-object"
    ];

    [Theory]
    [MemberData(nameof(IncompleteRecords))]
    public async Task AnIncompleteRecordIsReportedAndNeverStopsTheServiceFromStarting(string edit)
    {
        await using var world = new WorkflowWorld(
            OperationsAgentWorkflowDefinitionMode.Code, OperationsAgentWorkflowDurabilityMode.Checkpointed, CreateTwin(reportedIsOn: true, manualOverride: true));
        var broken = world.Service.StartRun("L-417", "wf-durable-incomplete-corr");
        await world.WaitForApprovalAsync();
        var healthy = world.Service.StartRun("L-418", "wf-durable-healthy-corr");
        await WaitForApprovalsAsync(world, 2);

        await world.StopAsync();
        var path = Path.Combine(world.StoreRoot, broken.RunId, "run.json");

        if (edit == "not-an-object")
        {
            await File.WriteAllTextAsync(path, "[1, 2, 3]", TestContext.Current.CancellationToken);
        }
        else
        {
            EditRecord(world, broken.RunId, record =>
            {
                switch (edit)
                {
                    case "definition-null": record["definition"] = null; break;
                    case "definition-mode-missing": record["definition"]!.AsObject().Remove("mode"); break;
                    case "asset-null": record["assetId"] = null; break;
                    case "steps-null": record["steps"] = null; break;
                    case "finished-without-outcome": record["phase"] = nameof(RemediationRunPhase.Finished); record["outcome"] = null; break;
                    case "waiting-without-gate": record["gate"] = null; break;
                    case "decided-without-decision": record["phase"] = nameof(RemediationRunPhase.Decided); record["decision"] = null; break;
                }
            });
        }

        // The service starts, reports the broken run, and resumes the healthy one.
        world.Start();
        var reported = world.Service.GetRun(broken.RunId)!;

        Assert.True(reported.Completed);
        Assert.Equal("Unresolved", reported.Status);
        Assert.StartsWith("Not resumed after the restart", reported.Summary, StringComparison.Ordinal);
        var pending = Assert.Single(await WaitForApprovalsAsync(world, 1));
        Assert.Equal("wf-durable-healthy-corr", pending.CorrelationId);
        Assert.False(world.Service.GetRun(healthy.RunId)!.Completed);
        Assert.Equal(0, world.CommandGateway.RestoreCalls);
    }

    [Fact]
    public async Task ASecondServiceOnTheSameStoreNeitherLoadsNorOverwritesTheFirstServicesRuns()
    {
        await using var world = new WorkflowWorld(
            OperationsAgentWorkflowDefinitionMode.Code, OperationsAgentWorkflowDurabilityMode.Checkpointed, CreateTwin(reportedIsOn: true, manualOverride: true));
        var report = world.Service.StartRun("L-417", "wf-durable-first-corr");
        var approvalId = await world.WaitForApprovalAsync();
        var before = await File.ReadAllTextAsync(Path.Combine(world.StoreRoot, report.RunId, "run.json"), TestContext.Current.CancellationToken);

        await using (var second = world.CreateCompetingService(OperationsAgentWorkflowDurabilityMode.Checkpointed))
        {
            // It does not take the first service's runs as its own...
            Assert.Null(second.GetRun(report.RunId));
            second.ResumePersistedRuns();

            // ...and its own checkpointed run is refused, plainly, without naming the folder.
            var refused = second.StartRun("L-418", "wf-durable-second-corr");
            Assert.True(refused.Completed);
            Assert.Equal("Failed", refused.Status);
            Assert.Contains("another Operations Agent process is using the same checkpoint store", refused.Summary, StringComparison.Ordinal);
            Assert.DoesNotContain(world.StoreRoot, refused.Summary, StringComparison.OrdinalIgnoreCase);
        }

        Assert.Equal(before, await File.ReadAllTextAsync(Path.Combine(world.StoreRoot, report.RunId, "run.json"), TestContext.Current.CancellationToken));
        Assert.True(Directory.Exists(Path.Combine(world.StoreRoot, report.RunId)));
        Assert.True(world.Approvals.TryRespond(approvalId, approved: true));
        Assert.Equal("Succeeded", (await world.WaitForCompletionAsync(report.RunId)).Status);
    }

    [Fact]
    public async Task RecoveryWaitsForAnAuthoritativeStageBeforeResuming()
    {
        await using var world = new WorkflowWorld(
            OperationsAgentWorkflowDefinitionMode.Code, OperationsAgentWorkflowDurabilityMode.Checkpointed, CreateTwin(reportedIsOn: true, manualOverride: true));
        var report = world.Service.StartRun("L-417", "wf-durable-recovery-corr");
        await world.WaitForApprovalAsync();

        await world.StopAsync();
        world.Start(resume: false);
        using var recovery = new RemediationRunRecovery(world.Service, world.StageGate);
        await recovery.StartAsync(TestContext.Current.CancellationToken);

        // The gate holds only the startup assumption: nothing is resumed or withdrawn yet.
        await Task.Delay(700, TestContext.Current.CancellationToken);
        Assert.Empty(world.Approvals.GetAll());
        Assert.False(world.Service.GetRun(report.RunId)!.Completed);

        world.MoveStageTo(DemoStage.Workflow);
        await world.WaitForApprovalAsync();
        Assert.NotNull(world.Service.GetRun(report.RunId)!.Resume);
        await recovery.StopAsync(TestContext.Current.CancellationToken);
    }

    private static async Task<IReadOnlyList<OperationsAgentPendingApproval>> WaitForApprovalsAsync(WorkflowWorld world, int count)
    {
        for (var attempt = 0; attempt < 200; attempt++)
        {
            if (world.Approvals.GetAll() is { } pending && pending.Count >= count)
            {
                return pending;
            }

            await Task.Delay(50, TestContext.Current.CancellationToken);
        }

        throw new TimeoutException($"Fewer than {count} approvals were raised.");
    }

    private static DurableRemediationRun ParkedRecord(WorkflowWorld world, string runId) =>
        world.StoredRuns().Single(stored => stored.RunId == runId).Run
            ?? throw new InvalidOperationException($"The record of run {runId} could not be read.");

    // Edits a run's record on disk the way someone with access to the folder could.
    private static void EditRecord(WorkflowWorld world, string runId, Action<JsonObject> edit)
    {
        var path = Path.Combine(world.StoreRoot, runId, "run.json");
        var record = JsonNode.Parse(File.ReadAllText(path))!.AsObject();
        edit(record);
        File.WriteAllText(path, record.ToJsonString(RecordJson));
    }
}
