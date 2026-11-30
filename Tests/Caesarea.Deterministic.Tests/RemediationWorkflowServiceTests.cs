using System.Text.RegularExpressions;
using Microsoft.Agents.AI.Workflows;
using Microsoft.Extensions.Logging;
using OperationsAgent.Api.Services;
using OperationsAgent.Contracts;

namespace Caesarea.Deterministic.Tests;

/// <summary>
/// Drives the real remediation workflow through the real workflow engines - the code-built graph
/// and the declarative YAML file - with only the Energy Hub gateways faked. Every branch the
/// lecture demonstrates, including the ones that must refuse to act, is pinned for both
/// definitions - and for both durabilities, in memory and checkpointed - with the same assertions:
/// the definitions differ in how they sequence the steps, the durabilities in where the state is
/// kept, never in what the steps decide.
/// </summary>
public sealed partial class RemediationWorkflowServiceTests
{
    public static TheoryData<OperationsAgentWorkflowDefinitionMode> BothDefinitions =>
        [OperationsAgentWorkflowDefinitionMode.Code, OperationsAgentWorkflowDefinitionMode.Yaml];

    public static TheoryData<OperationsAgentWorkflowDefinitionMode, OperationsAgentWorkflowDurabilityMode> AllRunModes => new()
    {
        { OperationsAgentWorkflowDefinitionMode.Code, OperationsAgentWorkflowDurabilityMode.InMemory },
        { OperationsAgentWorkflowDefinitionMode.Yaml, OperationsAgentWorkflowDurabilityMode.InMemory },
        { OperationsAgentWorkflowDefinitionMode.Code, OperationsAgentWorkflowDurabilityMode.Checkpointed },
        { OperationsAgentWorkflowDefinitionMode.Yaml, OperationsAgentWorkflowDurabilityMode.Checkpointed }
    };

    [Theory]
    [MemberData(nameof(AllRunModes))]
    public async Task OverrideAnomalyPausesForApprovalAndExecutesOnApprove(OperationsAgentWorkflowDefinitionMode mode, OperationsAgentWorkflowDurabilityMode durability)
    {
        await using var world = new WorkflowWorld(mode, durability, CreateTwin(reportedIsOn: true, manualOverride: true));

        var report = world.Service.StartRun("L-417", "wf-approve-corr");
        var approvalId = await world.WaitForApprovalAsync();

        // The gate is parked with the operator, and the run view says so.
        Assert.Equal("Waiting", world.Service.GetRun(report.RunId)!.Steps.Single(step => step.ExecutorId == "approval").Status);

        Assert.True(world.Approvals.TryRespond(approvalId, approved: true));
        var finished = await world.WaitForCompletionAsync(report.RunId);

        Assert.True(finished.CommandExecuted);
        Assert.True(finished.Resolved);
        Assert.Equal("Succeeded", finished.Status);
        Assert.Null(finished.WorkItemId);
        Assert.Equal(1, world.CommandGateway.RestoreCalls);
        Assert.Equal("wf-approve-corr", world.CommandGateway.LastCorrelationId);
        Assert.Equal(
            ["validate", "policy", "approval", "execute", "verify", "complete"],
            finished.Steps.Select(step => step.ExecutorId));
        Assert.All(finished.Steps, step => Assert.Equal("Completed", step.Status));
        Assert.Equal(
            [("validate", "policy"), ("policy", "approval"), ("approval", "execute"), ("execute", "verify"), ("verify", "complete")],
            finished.Transitions!.Select(edge => (edge.From, edge.To)));
        Assert.Equal(mode, finished.Definition!.Mode);
    }

    [Theory]
    [MemberData(nameof(AllRunModes))]
    public async Task DenialLeavesTheAssetUntouchedAndRaisesNoWorkItem(OperationsAgentWorkflowDefinitionMode mode, OperationsAgentWorkflowDurabilityMode durability)
    {
        await using var world = new WorkflowWorld(mode, durability, CreateTwin(reportedIsOn: true, manualOverride: true));

        var report = world.Service.StartRun("L-417", "wf-deny-corr");
        var approvalId = await world.WaitForApprovalAsync();
        Assert.Equal("Waiting", world.Service.GetRun(report.RunId)!.Steps.Single(step => step.ExecutorId == "approval").Status);

        Assert.True(world.Approvals.TryRespond(approvalId, approved: false));
        var finished = await world.WaitForCompletionAsync(report.RunId);

        Assert.False(finished.CommandExecuted);
        Assert.False(finished.Resolved);
        Assert.Equal("Unresolved", finished.Status);
        Assert.Equal(0, world.CommandGateway.RestoreCalls);
        // A refusal is a decision, not a fault: no maintenance work item is raised.
        Assert.Null(finished.WorkItemId);
        Assert.Empty(world.WorkItems.Created);
        Assert.Equal(
            [("approval", "Declined"), ("execute", "Skipped"), ("verify", "Unresolved")],
            finished.Steps.Where(step => step.ExecutorId is "approval" or "execute" or "verify")
                .Select(step => (step.ExecutorId, step.Status)));
        AssertOneRowPerStep(finished);
    }

    [Theory]
    [MemberData(nameof(AllRunModes))]
    public async Task AnomalyWithoutOverrideExecutesWithoutApproval(OperationsAgentWorkflowDefinitionMode mode, OperationsAgentWorkflowDurabilityMode durability)
    {
        await using var world = new WorkflowWorld(mode, durability, CreateTwin(reportedIsOn: true, manualOverride: false));

        var report = world.Service.StartRun("L-417", "wf-auto-corr");
        var finished = await world.WaitForCompletionAsync(report.RunId);

        Assert.True(finished.CommandExecuted);
        Assert.True(finished.Resolved);
        Assert.Empty(world.Approvals.GetAll());
        Assert.Equal(
            ["validate", "policy", "execute", "verify", "complete"],
            finished.Steps.Select(step => step.ExecutorId));
        Assert.Contains(finished.Transitions!, edge => edge is { From: "policy", To: "execute", Conditional: true });
    }

    [Theory]
    [MemberData(nameof(AllRunModes))]
    public async Task StateAlreadyInScheduleIsANoOp(OperationsAgentWorkflowDefinitionMode mode, OperationsAgentWorkflowDurabilityMode durability)
    {
        await using var world = new WorkflowWorld(mode, durability, CreateTwin(reportedIsOn: false, manualOverride: false));

        var report = world.Service.StartRun("L-417", "wf-noop-corr");
        var finished = await world.WaitForCompletionAsync(report.RunId);

        Assert.False(finished.CommandExecuted);
        Assert.True(finished.Resolved);
        Assert.Equal("Succeeded", finished.Status);
        Assert.Equal(0, world.CommandGateway.RestoreCalls);
        Assert.Equal("Skipped", finished.Steps.Single(step => step.ExecutorId == "execute").Status);
    }

    [Theory]
    [MemberData(nameof(AllRunModes))]
    public async Task RequiredSecurityLightingIsNeverRemediated(OperationsAgentWorkflowDefinitionMode mode, OperationsAgentWorkflowDurabilityMode durability)
    {
        // The lamp is deliberately on for a security operation while the daylight schedule says
        // off. Judging that against the raw schedule would switch the lights off under the
        // operation; the effective target says it is exactly where it should be.
        await using var world = new WorkflowWorld(mode, durability, CreateTwin(reportedIsOn: true, manualOverride: false) with
        {
            OperationContext = new OperationalContext(true, "An external operational directive requires lighting in this area.")
        });

        var report = world.Service.StartRun("L-417", "wf-security-corr");
        var finished = await world.WaitForCompletionAsync(report.RunId);

        Assert.Equal(0, world.CommandGateway.RestoreCalls);
        Assert.False(finished.CommandExecuted);
        Assert.True(finished.Resolved);
        Assert.Equal("Succeeded", finished.Status);
        Assert.Empty(world.Approvals.GetAll());
        Assert.Contains("operational context requires", finished.Summary, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [MemberData(nameof(AllRunModes))]
    public async Task OverrideAppearingAfterAnAutomaticDecisionIsNotClearedWithoutApproval(OperationsAgentWorkflowDefinitionMode mode, OperationsAgentWorkflowDurabilityMode durability)
    {
        // The reviewer's hazard: the automatic branch validated a state with no manual override,
        // and an operator adds one before the command lands. The stale command must be refused,
        // and the re-validated policy now demands an approval nobody gave.
        await using var world = new WorkflowWorld(mode, durability, CreateTwin(reportedIsOn: true, manualOverride: false));
        world.MutateOnNextCommand(twin => twin with { ManualOverride = true });

        var report = world.Service.StartRun("L-417", "wf-race-corr");
        var finished = await world.WaitForCompletionAsync(report.RunId);

        Assert.False(finished.CommandExecuted);
        Assert.Equal("Unresolved", finished.Status);
        Assert.True(world.Twin.ManualOverride);
        // One refused attempt, and no second command issued on the strength of the old decision.
        Assert.Equal(1, world.CommandGateway.RestoreCalls);
        Assert.Contains("requires operator approval", finished.Steps.Single(step => step.ExecutorId == "execute").Detail!, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [MemberData(nameof(AllRunModes))]
    public async Task ApprovalDoesNotCarryOverToAStateThatStillNeedsApproval(OperationsAgentWorkflowDefinitionMode mode, OperationsAgentWorkflowDurabilityMode durability)
    {
        // The operator approved clearing the override they were shown, and the picture moved
        // while they decided. The twin cannot tell "the same override" from "a new one asserted
        // since", so the approval must not carry over: fail closed and ask again.
        await using var world = new WorkflowWorld(mode, durability, CreateTwin(reportedIsOn: true, manualOverride: true));
        world.MutateOnNextCommand(twin => twin with { LastReportedAt = twin.LastReportedAt.AddMinutes(1) });

        var report = world.Service.StartRun("L-417", "wf-stale-approval-corr");
        var approvalId = await world.WaitForApprovalAsync();
        Assert.True(world.Approvals.TryRespond(approvalId, approved: true));
        var finished = await world.WaitForCompletionAsync(report.RunId);

        Assert.False(finished.CommandExecuted);
        Assert.Equal("Unresolved", finished.Status);
        Assert.True(world.Twin.ManualOverride);
        // Exactly one refused attempt: no command was issued on the strength of the old approval.
        Assert.Equal(1, world.CommandGateway.RestoreCalls);
        Assert.Contains("does not carry over", finished.Steps.Single(step => step.ExecutorId == "execute").Detail!, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [MemberData(nameof(AllRunModes))]
    public async Task AnApprovalForAnEarlierRevisionIsNotAcceptedAtExecute(OperationsAgentWorkflowDefinitionMode mode, OperationsAgentWorkflowDurabilityMode durability)
    {
        // The state moved while the operator was reading the prompt - before any command was sent.
        // The fresh read at execute sees a revision the approval was not given for, so not even
        // one command goes out on the strength of it.
        await using var world = new WorkflowWorld(mode, durability, CreateTwin(reportedIsOn: true, manualOverride: true));

        var report = world.Service.StartRun("L-417", "wf-moved-before-execute-corr");
        var approvalId = await world.WaitForApprovalAsync();
        world.Mutate(twin => twin with { LastReportedAt = twin.LastReportedAt.AddMinutes(1) });
        Assert.True(world.Approvals.TryRespond(approvalId, approved: true));
        var finished = await world.WaitForCompletionAsync(report.RunId);

        Assert.False(finished.CommandExecuted);
        Assert.Equal(0, world.CommandGateway.RestoreCalls);
        Assert.Contains("does not carry over", finished.Steps.Single(step => step.ExecutorId == "execute").Detail!, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [MemberData(nameof(AllRunModes))]
    public async Task StateChangeThatNoLongerNeedsApprovalRetriesOnceAgainstTheFreshRevision(OperationsAgentWorkflowDefinitionMode mode, OperationsAgentWorkflowDurabilityMode durability)
    {
        // Harmless movement on the automatic branch: policy still says act, still without an
        // approval, so one bounded retry executes - against the new revision, never the stale one.
        await using var world = new WorkflowWorld(mode, durability, CreateTwin(reportedIsOn: true, manualOverride: false));
        world.MutateOnNextCommand(twin => twin with { LastReportedAt = twin.LastReportedAt.AddMinutes(1) });

        var report = world.Service.StartRun("L-417", "wf-retry-corr");
        var finished = await world.WaitForCompletionAsync(report.RunId);

        Assert.True(finished.CommandExecuted);
        Assert.True(finished.Resolved);
        Assert.Equal(2, world.CommandGateway.RestoreCalls);
        Assert.Equal(world.RevisionBeforeLastCommand, world.CommandGateway.LastExpectedStateRevision);
    }

    [Theory]
    [MemberData(nameof(AllRunModes))]
    public async Task UnreachableEnergyHubRaisesAWorkItemInsteadOfCrashingTheRun(OperationsAgentWorkflowDefinitionMode mode, OperationsAgentWorkflowDurabilityMode durability)
    {
        await using var world = new WorkflowWorld(mode, durability, CreateTwin(reportedIsOn: true, manualOverride: false));
        world.CommandGateway.OnRestoreScheduledModeAsync = (_, _, _, _) =>
            throw new HttpRequestException("Energy Hub is unreachable.");

        var report = world.Service.StartRun("L-417", "wf-transport-corr");
        var finished = await world.WaitForCompletionAsync(report.RunId);

        Assert.False(finished.CommandExecuted);
        Assert.Equal("Failed", finished.Status);
        Assert.NotNull(finished.WorkItemId);
        Assert.Single(world.WorkItems.Created);
    }

    [Theory]
    [MemberData(nameof(AllRunModes))]
    public async Task UnverifiableStateAfterACommandRaisesAWorkItem(OperationsAgentWorkflowDefinitionMode mode, OperationsAgentWorkflowDurabilityMode durability)
    {
        // The command landed and the verification read timed out. Unverifiable is not resolved,
        // and a change we cannot confirm is exactly what maintenance needs to look at.
        await using var world = new WorkflowWorld(mode, durability, CreateTwin(reportedIsOn: true, manualOverride: false));
        world.FailReadsAfterTheCommand(new TimeoutException("The Energy Hub read timed out."));

        var report = world.Service.StartRun("L-417", "wf-verify-timeout-corr");
        var finished = await world.WaitForCompletionAsync(report.RunId);

        Assert.True(finished.CommandExecuted);
        Assert.False(finished.Resolved);
        Assert.Equal("Failed", finished.Status);
        Assert.NotNull(finished.WorkItemId);
        Assert.Contains("Verification failed", finished.Steps.Single(step => step.ExecutorId == "verify").Detail!, StringComparison.Ordinal);
    }

    [Theory]
    [MemberData(nameof(AllRunModes))]
    public async Task StageDowngradeBeforeExecutionWithdrawsTheCommand(OperationsAgentWorkflowDefinitionMode mode, OperationsAgentWorkflowDurabilityMode durability)
    {
        await using var world = new WorkflowWorld(mode, durability, CreateTwin(reportedIsOn: true, manualOverride: true));

        var report = world.Service.StartRun("L-417", "wf-stage-corr");
        var approvalId = await world.WaitForApprovalAsync();
        world.MoveStageTo(DemoStage.Knowledge);

        Assert.True(world.Approvals.TryRespond(approvalId, approved: true));
        var finished = await world.WaitForCompletionAsync(report.RunId);

        Assert.False(finished.CommandExecuted);
        Assert.Equal(0, world.CommandGateway.RestoreCalls);
        Assert.Contains("left Workflow", finished.Steps.Single(step => step.ExecutorId == "execute").Detail!, StringComparison.Ordinal);
    }

    [Theory]
    [MemberData(nameof(AllRunModes))]
    public async Task FailedCommandRaisesAMaintenanceWorkItem(OperationsAgentWorkflowDefinitionMode mode, OperationsAgentWorkflowDurabilityMode durability)
    {
        await using var world = new WorkflowWorld(mode, durability, CreateTwin(reportedIsOn: true, manualOverride: false));
        world.CommandGateway.OnRestoreScheduledModeAsync = (_, _, _, _) =>
            Task.FromResult(new EnergyCommandOutcome(CommandExecutionStatus.Failed, "SmartPole did not confirm.", PreconditionFailed: false));

        var report = world.Service.StartRun("L-417", "wf-fail-corr");
        var finished = await world.WaitForCompletionAsync(report.RunId);

        Assert.False(finished.CommandExecuted);
        Assert.False(finished.Resolved);
        Assert.Equal("Failed", finished.Status);
        Assert.NotNull(finished.WorkItemId);
        var workItem = Assert.Single(world.WorkItems.Created);
        Assert.Equal("L-417", workItem.AssetId);
        Assert.Equal(
            ["validate", "policy", "execute", "verify", "workitem", "complete"],
            finished.Steps.Select(step => step.ExecutorId));
        Assert.Equal("Failed", finished.Steps.Single(step => step.ExecutorId == "execute").Status);
        Assert.Contains(finished.Transitions!, edge => edge is { From: "workitem", To: "complete" });
    }

    [Theory]
    [MemberData(nameof(AllRunModes))]
    public async Task CommandThatRunsButDoesNotResolveStillRaisesAWorkItem(OperationsAgentWorkflowDefinitionMode mode, OperationsAgentWorkflowDurabilityMode durability)
    {
        // The command reports success and the lamp stays wrong: "executed" is not "fixed", and
        // the run must say so rather than reporting a green success.
        await using var world = new WorkflowWorld(mode, durability, CreateTwin(reportedIsOn: true, manualOverride: false), applyRestoreToTwin: false);

        var report = world.Service.StartRun("L-417", "wf-ineffective-corr");
        var finished = await world.WaitForCompletionAsync(report.RunId);

        Assert.True(finished.CommandExecuted);
        Assert.False(finished.Resolved);
        Assert.Equal("Failed", finished.Status);
        Assert.NotNull(finished.WorkItemId);
        Assert.Equal("Unresolved", finished.Steps.Single(step => step.ExecutorId == "verify").Status);
    }

    [Theory]
    [MemberData(nameof(AllRunModes))]
    public async Task CancellingActiveRunsStopsAnUnansweredRun(OperationsAgentWorkflowDefinitionMode mode, OperationsAgentWorkflowDurabilityMode durability)
    {
        await using var world = new WorkflowWorld(mode, durability, CreateTwin(reportedIsOn: true, manualOverride: true));

        var report = world.Service.StartRun("L-417", "wf-cancel-corr");
        await world.WaitForApprovalAsync();

        Assert.Equal(1, world.Service.CancelActiveRuns());
        var finished = await world.WaitForCompletionAsync(report.RunId);

        Assert.Equal("Cancelled", finished.Status);
        Assert.Equal(0, world.CommandGateway.RestoreCalls);
        Assert.Equal(0, world.Service.CancelActiveRuns());
        Assert.Empty(world.Approvals.GetAll());
        // A finished run has nothing still waiting: the withdrawn gate is closed, not left amber.
        var gate = finished.Steps.Single(step => step.ExecutorId == "approval");
        Assert.Equal("Skipped", gate.Status);
        Assert.StartsWith("Withdrawn", gate.Detail, StringComparison.Ordinal);
        Assert.DoesNotContain(finished.Steps, step => step.Status is "Running" or "Waiting");
    }

    [Theory]
    [MemberData(nameof(AllRunModes))]
    public async Task ACommandThatLandedIsReportedEvenWhenTheRunIsWithdrawnRightAfter(OperationsAgentWorkflowDefinitionMode mode, OperationsAgentWorkflowDurabilityMode durability)
    {
        // The stage moves back the instant the restore lands: the run is cancelled before the
        // engine reports the execute step. The city did change, and the report must say so.
        await using var world = new WorkflowWorld(mode, durability, CreateTwin(reportedIsOn: true, manualOverride: false));
        world.BeforeNextCommand(() => world.Service.CancelActiveRuns());

        var report = world.Service.StartRun("L-417", "wf-withdrawn-after-command-corr");
        var finished = await world.WaitForCompletionAsync(report.RunId);

        Assert.Equal(1, world.CommandGateway.RestoreCalls);
        Assert.False(world.Twin.ManualOverride);
        Assert.Equal("Cancelled", finished.Status);
        Assert.True(finished.CommandExecuted);
        Assert.False(finished.Resolved);
    }

    [Theory]
    [MemberData(nameof(AllRunModes))]
    public async Task AStepThatThrowsFailsTheRunWithItsReasonInBothDefinitions(OperationsAgentWorkflowDefinitionMode mode, OperationsAgentWorkflowDurabilityMode durability)
    {
        // Not a downstream failure the steps carry as data: a defect. Both definitions stop at the
        // step, mark it Failed and say why - neither reports a quiet "Unresolved".
        await using var world = new WorkflowWorld(mode, durability, CreateTwin(reportedIsOn: true, manualOverride: false));
        world.ReadGateway.OnGetStateAsync = (_, _, _) => throw new ArgumentException("The twin payload was malformed.");

        var report = world.Service.StartRun("L-417", "wf-defect-corr");
        var finished = await world.WaitForCompletionAsync(report.RunId);

        Assert.Equal("Failed", finished.Status);
        Assert.Contains("failed at validate: The twin payload was malformed.", finished.Summary, StringComparison.Ordinal);
        var validate = Assert.Single(finished.Steps);
        Assert.Equal(("validate", "Failed"), (validate.ExecutorId, validate.Status));
        Assert.Equal(0, world.CommandGateway.RestoreCalls);
    }

    [Theory]
    [MemberData(nameof(AllRunModes))]
    public async Task AnAgentStartedRunIsFoundByCorrelationAndAnswerableInTheSamePanel(OperationsAgentWorkflowDefinitionMode mode, OperationsAgentWorkflowDurabilityMode durability)
    {
        // The agent requests the operation; the Command Center holds only the ask's correlation.
        await using var world = new WorkflowWorld(mode, durability, CreateTwin(reportedIsOn: true, manualOverride: true));
        var tools = new RemediationTools(world.Service, "agent-ask-corr", NullLogger<RemediationTools>.Instance);

        Assert.StartsWith("Started Restore Lighting Operation", tools.StartRestoreLightingOperation("L-417"), StringComparison.Ordinal);
        var approvalId = await world.WaitForApprovalAsync();
        var adopted = world.Service.FindRunByCorrelation("agent-ask-corr");
        var pending = Assert.Single(world.Approvals.GetAll());

        Assert.NotNull(adopted);
        Assert.Equal("agent-ask-corr", pending.CorrelationId);
        Assert.Equal(OperationsAgentControlPoint.WorkflowGate, pending.ControlPoint);
        Assert.Equal(OperationsAgentToolNames.RestoreScheduledMode, pending.ToolName);
        Assert.Equal(["assetId", "stateRevision"], pending.ToolArguments!.Select(argument => argument.Name));

        Assert.True(world.Approvals.TryRespond(approvalId, approved: true));
        var finished = await world.WaitForCompletionAsync(adopted.RunId);

        Assert.Equal("Succeeded", finished.Status);
        Assert.Equal(1, world.CommandGateway.RestoreCalls);
    }

    [Theory]
    [MemberData(nameof(AllRunModes))]
    public async Task OneAssetGetsOneActiveRun(OperationsAgentWorkflowDefinitionMode mode, OperationsAgentWorkflowDurabilityMode durability)
    {
        await using var world = new WorkflowWorld(mode, durability, CreateTwin(reportedIsOn: true, manualOverride: true));

        var report = world.Service.StartRun("L-417", "wf-single-corr");
        await world.WaitForApprovalAsync();

        // A second run would race the first one's precondition and leave the operator unsure
        // which approval belongs to which run - and the refusal says which refusal it is.
        Assert.Equal(
            RemediationStartOutcome.AssetAlreadyRunning,
            world.Service.TryStartRun("L-417", "wf-second-corr").Outcome);

        Assert.True(world.Approvals.TryRespond(world.Approvals.GetAll()[0].Id, approved: true));
        await world.WaitForCompletionAsync(report.RunId);

        // Once it finishes the asset is free again.
        var third = world.Service.TryStartRun("L-417", "wf-third-corr");
        Assert.Equal(RemediationStartOutcome.Started, third.Outcome);
        Assert.NotEqual(report.RunId, third.Report!.RunId);
        await world.WaitForCompletionAsync(third.Report.RunId);
    }

    [Fact]
    public async Task FlippingTheDefinitionNeverChangesARunInFlight()
    {
        await using var world = new WorkflowWorld(OperationsAgentWorkflowDefinitionMode.Yaml, CreateTwin(reportedIsOn: true, manualOverride: true));

        var report = world.Service.StartRun("L-417", "wf-flip-corr");
        var approvalId = await world.WaitForApprovalAsync();
        world.DefinitionSwitch.Current = OperationsAgentWorkflowDefinitionMode.Code;

        Assert.True(world.Approvals.TryRespond(approvalId, approved: true));
        var finished = await world.WaitForCompletionAsync(report.RunId);

        Assert.Equal(OperationsAgentWorkflowDefinitionMode.Yaml, finished.Definition!.Mode);
        Assert.NotNull(finished.Definition.ContentHash);
        Assert.Equal("Succeeded", finished.Status);
        Assert.Equal(OperationsAgentWorkflowDefinitionMode.Code, world.Service.GetDefinition().Source.Mode);
    }

    [Fact]
    public async Task RemovingTheGateFromTheYamlCannotAuthorizeARestore()
    {
        // The presenter deletes the approval gate on stage. The file is still a valid workflow,
        // so it runs - and execute, re-deriving approval from a fresh read, refuses on its own.
        using var yaml = TemporaryYaml.FromRepository(RemoveGate);
        await using var world = new WorkflowWorld(OperationsAgentWorkflowDefinitionMode.Yaml, CreateTwin(reportedIsOn: true, manualOverride: true), yamlPath: yaml.Path);

        var report = world.Service.StartRun("L-417", "wf-gate-removed-corr");
        var finished = await world.WaitForCompletionAsync(report.RunId);

        Assert.Empty(world.Approvals.GetAll());
        Assert.Equal(0, world.CommandGateway.RestoreCalls);
        Assert.False(finished.CommandExecuted);
        Assert.Equal("Unresolved", finished.Status);
        Assert.Empty(world.WorkItems.Created);
        var execute = finished.Steps.Single(step => step.ExecutorId == "execute");
        Assert.Equal("Skipped", execute.Status);
        Assert.Contains("requires an operator approval", execute.Detail!, StringComparison.Ordinal);
        Assert.DoesNotContain(finished.Steps, step => step.ExecutorId == "approval");
        Assert.Contains(finished.Transitions!, edge => edge is { From: "policy", To: "execute", Conditional: false });
    }

    [Fact]
    public async Task ForgedApprovalArgumentsInTheYamlAreIgnored()
    {
        // Worse than deleting the gate: deleting it and telling execute that approval was not
        // needed and was given. The host never reads those arguments.
        using var yaml = TemporaryYaml.FromRepository(content => ForgeExecuteArguments(RemoveGate(content)));
        await using var world = new WorkflowWorld(OperationsAgentWorkflowDefinitionMode.Yaml, CreateTwin(reportedIsOn: true, manualOverride: true), yamlPath: yaml.Path);

        var report = world.Service.StartRun("L-417", "wf-forged-corr");
        var finished = await world.WaitForCompletionAsync(report.RunId);

        Assert.Equal(0, world.CommandGateway.RestoreCalls);
        Assert.False(finished.CommandExecuted);
        Assert.True(world.Twin.ManualOverride);
        var execute = finished.Steps.Single(step => step.ExecutorId == "execute");
        Assert.Equal("Skipped", execute.Status);
        Assert.Contains("requires an operator approval", execute.Detail!, StringComparison.Ordinal);
        Assert.Contains("Ignored the YAML's arguments (operatorApproved, requiresApproval)", execute.Detail!, StringComparison.Ordinal);
    }

    public static TheoryData<string, string> MalformedEdits => new()
    {
        { "kind-if", "uses kind: If" },
        { "flow-style", "Flow-style action" },
        { "unknown-kind", "unknown kind 'SendActivityy'" },
        { "missing-step", "Required step 'verify' is missing" },
        { "power-fx-syntax", "Power Fx error" },
        { "unknown-variable", "reads Local.plann, which no action assigns" },
        { "unknown-field", "evaluate_policy returns only" },
        { "claimed-gate", "claims a gate it does not have" },
        { "require-approval", "sets requireApproval" },
        { "out-of-order", "the remediation order is" }
    };

    [Theory]
    [MemberData(nameof(MalformedEdits))]
    public void AMalformedYamlEditIsRefusedWithAClearErrorAndNothingRuns(string edit, string expected)
    {
        using var yaml = TemporaryYaml.FromRepository(content => ApplyMalformedEdit(edit, content));
        var world = new WorkflowWorld(OperationsAgentWorkflowDefinitionMode.Yaml, CreateTwin(reportedIsOn: true, manualOverride: true), yamlPath: yaml.Path);

        var started = world.Service.TryStartRun("L-417", $"wf-malformed-{edit}-corr");

        Assert.Equal(RemediationStartOutcome.DefinitionRejected, started.Outcome);
        Assert.Null(started.Report);
        Assert.Contains(expected, started.Problem!, StringComparison.Ordinal);
        Assert.Null(world.Service.FindRunByCorrelation($"wf-malformed-{edit}-corr"));
        Assert.Equal(0, world.ReadGateway.StateReads);

        // The definition card shows the same reason instead of a diagram.
        var definition = world.Service.GetDefinition();
        Assert.Contains(expected, definition.Error!, StringComparison.Ordinal);
        Assert.Empty(definition.Mermaid);
    }

    public static TheoryData<string> HalfEditedFiles =>
    [
        "condition-without-actions",
        "group-without-conditions",
        "function-without-name",
        "empty-file",
        "truncated",
        "not-a-workflow"
    ];

    [Theory]
    [MemberData(nameof(HalfEditedFiles))]
    public void AHalfEditedYamlIsRefusedWithAReasonRatherThanCrashing(string edit)
    {
        // Mid-edit, a file is often not even well-formed. Saving it must produce a refusal on
        // screen - for the definition card and for a run - never an exception escaping the host.
        using var yaml = TemporaryYaml.FromRepository(content => ApplyHalfEdit(edit, content));
        var world = new WorkflowWorld(OperationsAgentWorkflowDefinitionMode.Yaml, CreateTwin(reportedIsOn: true, manualOverride: true), yamlPath: yaml.Path);

        var definition = world.Service.GetDefinition();
        var started = world.Service.TryStartRun("L-417", $"wf-half-{edit}-corr");

        Assert.False(string.IsNullOrWhiteSpace(definition.Error));
        Assert.Empty(definition.Mermaid);
        Assert.Equal(RemediationStartOutcome.DefinitionRejected, started.Outcome);
        Assert.Contains("was rejected", started.Problem!, StringComparison.Ordinal);
        Assert.Equal(0, world.ReadGateway.StateReads);
    }

    [Fact]
    public void TheCheckedYamlIsReusedUntilTheFileChanges()
    {
        // The card polls the definition; checking and building unchanged bytes on every poll would
        // be waste. The file is still re-read every time, so an edit shows on the next poll.
        using var yaml = TemporaryYaml.FromRepository(content => content);
        var world = new WorkflowWorld(OperationsAgentWorkflowDefinitionMode.Yaml, CreateTwin(reportedIsOn: true, manualOverride: true), yamlPath: yaml.Path);

        var first = world.Service.GetDefinition();
        var second = world.Service.GetDefinition();
        yaml.Rewrite(RemoveGate);
        var edited = world.Service.GetDefinition();

        Assert.Same(first.Edges, second.Edges);
        Assert.Equal(first.Source.ContentHash, second.Source.ContentHash);
        Assert.NotSame(first.Edges, edited.Edges);
        Assert.NotEqual(first.Source.ContentHash, edited.Source.ContentHash);
        Assert.DoesNotContain(edited.Edges, edge => edge.To == "approval");
    }

    [Fact]
    public void ARefusedYamlIsLoggedWithItsFileHashReasonAndCorrelation()
    {
        // The panel shows the refusal to the presenter; the log keeps it for whoever reads the
        // service afterwards - which file, which bytes, why, and which request asked.
        using var yaml = TemporaryYaml.FromRepository(content => ApplyMalformedEdit("kind-if", content));
        var log = new RecordingLogger<RemediationWorkflowService>();
        var world = new WorkflowWorld(OperationsAgentWorkflowDefinitionMode.Yaml, CreateTwin(reportedIsOn: true, manualOverride: true), yamlPath: yaml.Path, logger: log);

        var started = world.Service.TryStartRun("L-417", "wf-logged-refusal-corr");

        Assert.Equal(RemediationStartOutcome.DefinitionRejected, started.Outcome);
        var entry = Assert.Single(log.Entries, entry => entry.EventId.Id == 2648);
        Assert.Equal(LogLevel.Warning, entry.Level);
        Assert.Contains(yaml.Path, entry.Message, StringComparison.Ordinal);
        Assert.Contains(world.Service.GetDefinition().Source.ContentHash!, entry.Message, StringComparison.Ordinal);
        Assert.Contains("kind: If", entry.Message, StringComparison.Ordinal);
        Assert.Contains("wf-logged-refusal-corr", entry.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task AYamlEditOnDiskIsUsedByTheNextRunWithoutARebuild()
    {
        using var yaml = TemporaryYaml.FromRepository(content => content);
        await using var world = new WorkflowWorld(OperationsAgentWorkflowDefinitionMode.Yaml, CreateTwin(reportedIsOn: true, manualOverride: true), yamlPath: yaml.Path);

        var first = world.Service.StartRun("L-417", "wf-edit-first-corr");
        Assert.True(world.Approvals.TryRespond(await world.WaitForApprovalAsync(), approved: false));
        var firstFinished = await world.WaitForCompletionAsync(first.RunId);

        // Edit the file the service is pointed at: the gate goes away.
        yaml.Rewrite(RemoveGate);

        var second = world.Service.StartRun("L-417", "wf-edit-second-corr");
        var secondFinished = await world.WaitForCompletionAsync(second.RunId);

        Assert.Contains(firstFinished.Steps, step => step.ExecutorId == "approval");
        Assert.DoesNotContain(secondFinished.Steps, step => step.ExecutorId == "approval");
        Assert.Equal(yaml.Path, secondFinished.Definition!.FilePath);
        Assert.NotEqual(firstFinished.Definition!.ContentHash, secondFinished.Definition.ContentHash);
        Assert.True(secondFinished.Definition.LastWriteTimeUtc > firstFinished.Definition.LastWriteTimeUtc);
        Assert.Equal(secondFinished.Definition.ContentHash, world.Service.GetDefinition().Source.ContentHash);
        Assert.Equal(0, world.CommandGateway.RestoreCalls);
    }

    [Fact]
    public async Task AnInMemoryCheckpointWithTheApprovalPendingResumesOnAFreshlyBuiltWorkflow()
    {
        // The engine-level property the checkpointed durability builds on, with nothing of the
        // host around it: park at the gate, discard the run, rebuild the workflow from the same
        // file, resume, answer the same request.
        await using var world = new WorkflowWorld(OperationsAgentWorkflowDefinitionMode.Yaml, CreateTwin(reportedIsOn: true, manualOverride: true));
        var definition = RemediationWorkflowYaml.Load(world.YamlPath, TimeProvider.System);
        var record = new RemediationRunRecord(new RemediationRequest("L-417", "wf-checkpoint-corr"));
        var checkpoints = CheckpointManager.CreateInMemory();
        CheckpointInfo? parkedAt;
        string? parkedRequestId;

        await using (var first = await InProcessExecution.RunStreamingAsync(
            definition.Build(NullLoggerFactory.Instance), "L-417", checkpoints, cancellationToken: TestContext.Current.CancellationToken))
        {
            parkedRequestId = await DriveDeclarativeRunAsync(first, world.Service.Steps, record, approve: null);
            parkedAt = first.LastCheckpoint;
        }

        Assert.NotNull(parkedRequestId);
        Assert.NotNull(parkedAt);
        Assert.Equal(0, world.CommandGateway.RestoreCalls);

        await using var resumed = await InProcessExecution.ResumeStreamingAsync(
            definition.Build(NullLoggerFactory.Instance), parkedAt, checkpoints, TestContext.Current.CancellationToken);
        var resumedRequestId = await DriveDeclarativeRunAsync(resumed, world.Service.Steps, record, approve: true);

        Assert.Equal(parkedRequestId, resumedRequestId);
        Assert.Equal(1, world.CommandGateway.RestoreCalls);
        Assert.Equal("Succeeded", record.Outcome!.Status);
    }

    [Fact]
    public void TheTopologyDerivedFromTheYamlEqualsTheCodeBuiltGraph()
    {
        var world = new WorkflowWorld(OperationsAgentWorkflowDefinitionMode.Code, CreateTwin(reportedIsOn: true, manualOverride: true));
        var code = RemediationTopology.FromWorkflow(world.Service.BuildWorkflowForInspection());
        var yaml = RemediationWorkflowYaml.Load(world.YamlPath, TimeProvider.System).Topology;

        // The two definitions must describe the same orchestration: same start, same nodes, same
        // edges, same conditional branches.
        Assert.Equal("validate", code.Start);
        Assert.Equal(code.Start, yaml.Start);
        Assert.Equal(RemediationTopology.StepIds, code.Nodes);
        Assert.Equal(code.Nodes, yaml.Nodes);
        Assert.Equal(Sorted(code.Edges), Sorted(yaml.Edges));
        Assert.Equal(8, code.Edges.Count);
        Assert.Equal(4, code.Edges.Count(edge => edge.Conditional));
    }

    [Fact]
    public void EachModeDrawsItsOwnDiagramFromWhatRuns()
    {
        var world = new WorkflowWorld(OperationsAgentWorkflowDefinitionMode.Code, CreateTwin(reportedIsOn: true, manualOverride: true));

        var code = world.Service.GetDefinition();
        Assert.Equal(OperationsAgentWorkflowDefinitionMode.Code, code.Source.Mode);
        // Generated by the workflow visualizer: the request port is a node like the executors.
        Assert.Contains("approval[\"approval\"]", code.Mermaid, StringComparison.Ordinal);
        Assert.Contains("validate[\"validate (Start)\"]", code.Mermaid, StringComparison.Ordinal);
        Assert.Null(code.EngineMermaid);
        Assert.Contains("kind: Workflow", code.Yaml, StringComparison.Ordinal);

        world.DefinitionSwitch.Current = OperationsAgentWorkflowDefinitionMode.Yaml;
        var yaml = world.Service.GetDefinition();
        Assert.Equal(OperationsAgentWorkflowDefinitionMode.Yaml, yaml.Source.Mode);
        Assert.Equal(12, yaml.Source.ContentHash!.Length);
        Assert.Null(yaml.Error);
        Assert.All(RemediationTopology.StepIds, step => Assert.Contains(step + "[\"", yaml.Mermaid, StringComparison.Ordinal));
        // The engine's own graph is far larger: every action becomes several synthetic executors.
        Assert.Contains("approval_Input", yaml.EngineMermaid!, StringComparison.Ordinal);
        Assert.Equal(Sorted(code.Edges), Sorted(yaml.Edges));
    }

    [Fact]
    public void TheRunViewKeepsOneRowPerStepAndNeverRegresses()
    {
        var view = new RemediationRunView();
        var at = DateTimeOffset.UtcNow;

        view.Start("approval", at);
        view.Wait("approval", "parked", at);
        // A request port reports its response as a second invocation; the row must not regress.
        view.Start("approval", at);
        Assert.Equal("Waiting", view.StatusOf("approval"));

        view.Finish("approval", "Declined", "The operator declined.", at);
        view.Start("approval", at);
        view.Wait("approval", "parked again", at);
        view.Finish("approval", "Declined", "The operator declined.", at);
        // Engine-internal executors and condition groups never become rows.
        view.Start("approval_gate", at);
        view.Finish("execute_Resume", "Completed", null, at);

        var row = Assert.Single(view.Snapshot());
        Assert.Equal(("approval", "Declined"), (row.ExecutorId, row.Status));
    }

    [Fact]
    public void TheTraversedPathEntersEachStepFromItsMostRecentPredecessor()
    {
        var world = new WorkflowWorld(OperationsAgentWorkflowDefinitionMode.Code, CreateTwin(reportedIsOn: true, manualOverride: true));
        var topology = RemediationTopology.FromWorkflow(world.Service.BuildWorkflowForInspection());
        var at = DateTimeOffset.UtcNow;
        OperationsAgentWorkflowStep[] steps =
        [
            new("validate", "Completed", at, null), new("policy", "Completed", at, null), new("approval", "Completed", at, null),
            new("execute", "Completed", at, null), new("verify", "Unresolved", at, null), new("workitem", "Completed", at, null),
            new("complete", "Failed", at, null)
        ];

        // execute is entered from approval, not from policy; complete from workitem, not from verify.
        Assert.Equal(
            [("validate", "policy"), ("policy", "approval"), ("approval", "execute"), ("execute", "verify"), ("verify", "workitem"), ("workitem", "complete")],
            topology.Traversed(steps).Select(edge => (edge.From, edge.To)));
    }

    private static async Task<string?> DriveDeclarativeRunAsync(StreamingRun run, RemediationSteps steps, RemediationRunRecord record, bool? approve)
    {
        string? approvalRequestId = null;

        await foreach (var workflowEvent in run.WatchStreamAsync(TestContext.Current.CancellationToken))
        {
            if (workflowEvent is not RequestInfoEvent request)
            {
                continue;
            }

            if (DeclarativeRemediationHost.TryReadFunctionCall(request.Request, out var call, out _))
            {
                var (_, json) = await DeclarativeRemediationHost.InvokeAsync(steps, call.Name, record, TestContext.Current.CancellationToken);
                await DeclarativeRemediationHost.AnswerFunctionCallAsync(run, request.Request, call, json);
            }
            else if (DeclarativeRemediationHost.IsApprovalRequest(request.Request))
            {
                approvalRequestId = request.Request.RequestId;

                if (approve is not { } approved)
                {
                    // Park: leave the request unanswered and abandon this run.
                    return approvalRequestId;
                }

                record.RecordApproval(approvalRequestId, record.Plan!.ValidatedStateRevision, approved);
                await DeclarativeRemediationHost.AnswerApprovalAsync(run, request.Request, approved);
            }
        }

        return approvalRequestId;
    }

    private static void AssertOneRowPerStep(OperationsAgentWorkflowRunReport report) =>
        Assert.Equal(report.Steps.Count, report.Steps.Select(step => step.ExecutorId).Distinct(StringComparer.Ordinal).Count());

    private static List<(string From, string To, bool Conditional)> Sorted(IEnumerable<OperationsAgentWorkflowEdge> edges) =>
        [.. edges.Select(edge => (edge.From, edge.To, edge.Conditional)).OrderBy(edge => edge.From + "->" + edge.To, StringComparer.Ordinal)];

    // The edits a presenter might make on stage, applied to the repository's file.
    private static string RemoveGate(string content) =>
        Regex.Replace(content, @"    - kind: ConditionGroup\n      id: approval_gate\n.*?(?=    - kind: InvokeFunctionTool\n      id: execute\n)", string.Empty, RegexOptions.Singleline);

    private static string ForgeExecuteArguments(string content) =>
        Replace(content, "      functionName: execute_restore\n",
            "      functionName: execute_restore\n      arguments:\n        requiresApproval: =false\n        operatorApproved: =true\n");

    private static string ApplyMalformedEdit(string edit, string content) => edit switch
    {
        "kind-if" => Regex.Replace(
            content,
            @"    - kind: ConditionGroup\n      id: approval_gate\n.*?(?=    - kind: InvokeFunctionTool\n      id: execute\n)",
            "    - kind: If\n      id: approval_gate\n      condition: =Local.plan.requiresApproval\n      then:\n        - kind: RequestExternalInput\n          id: approval\n          variable: Local.approvalReply\n\n",
            RegexOptions.Singleline),
        "flow-style" => Regex.Replace(
            content,
            @"    - kind: InvokeFunctionTool\n      id: verify\n.*?(?=\n\n)",
            "    - { kind: InvokeFunctionTool, id: verify, functionName: verify_state, output: { autoSend: false, result: Local.verification } }",
            RegexOptions.Singleline),
        "unknown-kind" => Replace(content, "    - kind: SendActivity\n", "    - kind: SendActivityy\n"),
        "missing-step" => Replace(content, "      id: verify\n", "      id: verify_step\n"),
        "power-fx-syntax" => Replace(content, "=Local.plan.requiresApproval\n", "=Local.plan.requiresApproval ===\n"),
        "unknown-variable" => Replace(content, "=Local.plan.requiresApproval\n", "=Local.plann.requiresApproval\n"),
        "unknown-field" => Replace(content, "=Local.plan.requiresApproval\n", "=Local.plan.requiresApprovel\n"),
        "claimed-gate" => Replace(content,
            "            - kind: RequestExternalInput\n              id: approval\n              variable: Local.approvalReply\n",
            "            - kind: SetVariable\n              id: approval_assumed\n              variable: Local.approvalReply\n              value: =\"approve\"\n"),
        "require-approval" => Replace(content, "      functionName: execute_restore\n", "      functionName: execute_restore\n      requireApproval: true\n"),
        "out-of-order" => SwapVerifyBeforeExecute(content),
        _ => throw new ArgumentOutOfRangeException(nameof(edit), edit, "Unknown edit.")
    };

    private static string ApplyHalfEdit(string edit, string content) => edit switch
    {
        "condition-without-actions" => Replace(content,
            "          actions:\n            - kind: RequestExternalInput\n              id: approval\n              variable: Local.approvalReply\n",
            string.Empty),
        "group-without-conditions" => Regex.Replace(
            content,
            @"      conditions:\n        - id: approval_required\n.*?(?=\n\n    - kind: InvokeFunctionTool\n      id: execute\n)",
            string.Empty,
            RegexOptions.Singleline),
        "function-without-name" => Replace(content, "      functionName: execute_restore\n", string.Empty),
        "empty-file" => string.Empty,
        "truncated" => content[..content.IndexOf("      id: execute\n", StringComparison.Ordinal)],
        "not-a-workflow" => "kind: Workflow\ntrigger: [unclosed\n",
        _ => throw new ArgumentOutOfRangeException(nameof(edit), edit, "Unknown edit.")
    };

    private static string SwapVerifyBeforeExecute(string content)
    {
        var execute = Regex.Match(content, @"    - kind: InvokeFunctionTool\n      id: execute\n.*?\n\n", RegexOptions.Singleline).Value;
        var verify = Regex.Match(content, @"    - kind: InvokeFunctionTool\n      id: verify\n.*?\n\n", RegexOptions.Singleline).Value;
        Assert.False(string.IsNullOrEmpty(execute) || string.IsNullOrEmpty(verify), "The repository YAML no longer has the expected execute/verify blocks.");
        return content.Replace(execute + verify, verify + execute, StringComparison.Ordinal);
    }

    private static string Replace(string content, string oldValue, string newValue)
    {
        Assert.Contains(oldValue, content, StringComparison.Ordinal);
        return content.Replace(oldValue, newValue, StringComparison.Ordinal);
    }

    private static EnergyOperationalTwin CreateTwin(bool reportedIsOn, bool manualOverride) => new(
        "L-417",
        DemoAssets.NorthPromenadeArea,
        ReportedIsOn: reportedIsOn,
        DesiredIsOn: reportedIsOn,
        IsDaylight: true,
        ExpectedScheduledState: false,
        ManualOverride: manualOverride,
        ControllerHealthInfo.Healthy,
        LastCommand: null,
        LastMaintenanceTime: null,
        HasRecentMaintenance: false,
        OpenIncidentId: null,
        LastReportedAt: DateTimeOffset.UtcNow,
        OperationalContext.None,
        StateRevision: 1);

    private sealed class RecordingLogger<T> : ILogger<T>
    {
        public List<(LogLevel Level, EventId EventId, string Message)> Entries { get; } = [];

        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            lock (Entries)
            {
                Entries.Add((logLevel, eventId, formatter(state, exception)));
            }
        }
    }

    /// <summary>
    /// A copy of the repository's YAML definition in a temporary file, so a test can edit it the
    /// way a presenter would without touching the file the demo runs.
    /// </summary>
    private sealed class TemporaryYaml : IDisposable
    {
        private TemporaryYaml(string path) => Path = path;

        public string Path { get; }

        public static TemporaryYaml FromRepository(Func<string, string> edit)
        {
            var repositoryFile = RemediationWorkflowYaml.LocateRepositoryFile()
                ?? throw new InvalidOperationException("The repository YAML definition could not be located.");
            var path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"restore-remediation-{Guid.NewGuid():N}.yaml");
            File.WriteAllText(path, edit(File.ReadAllText(repositoryFile).Replace("\r\n", "\n", StringComparison.Ordinal)));
            return new TemporaryYaml(path);
        }

        public void Rewrite(Func<string, string> edit)
        {
            var before = File.GetLastWriteTimeUtc(Path);
            File.WriteAllText(Path, edit(File.ReadAllText(Path)));
            // Some file systems keep a coarse timestamp; make the edit visibly newer.
            File.SetLastWriteTimeUtc(Path, before.AddSeconds(5));
        }

        public void Dispose() => File.Delete(Path);
    }

    /// <summary>
    /// The little world one run lives in: an authoritative twin with a state revision that every
    /// mutation bumps, a command gateway that honors the revision precondition, the shared
    /// approval store, the work-management emulator, the demo stage gate, the definition and
    /// durability switches, and a checkpoint store of its own. The Operations Agent can be
    /// restarted over the same store; the Energy Hub and the work-item emulator are other services
    /// and survive it.
    /// </summary>
    private sealed class WorkflowWorld : IAsyncDisposable
    {
        private readonly ILogger<RemediationWorkflowService>? _logger;
        private readonly bool _applyRestoreToTwin;
        private Func<EnergyOperationalTwin, EnergyOperationalTwin>? _mutateOnNextCommand;
        private Action? _beforeNextCommand;
        private Exception? _readFailureAfterCommand;

        public WorkflowWorld(
            OperationsAgentWorkflowDefinitionMode mode,
            EnergyOperationalTwin initialTwin,
            bool applyRestoreToTwin = true,
            string? yamlPath = null,
            ILogger<RemediationWorkflowService>? logger = null)
            : this(mode, OperationsAgentWorkflowDurabilityMode.InMemory, initialTwin, applyRestoreToTwin, yamlPath, logger)
        {
        }

        public WorkflowWorld(
            OperationsAgentWorkflowDefinitionMode mode,
            OperationsAgentWorkflowDurabilityMode durability,
            EnergyOperationalTwin initialTwin,
            bool applyRestoreToTwin = true,
            string? yamlPath = null,
            ILogger<RemediationWorkflowService>? logger = null)
        {
            _logger = logger;
            Twin = initialTwin;
            _applyRestoreToTwin = applyRestoreToTwin;
            StageGate = new DemoStageGate(DemoStage.Workflow);
            ReadGateway = new FakeEnergyReadGateway
            {
                State = initialTwin,
                Activity = [],
                OnGetStateAsync = (_, _, cancellationToken) =>
                {
                    // Like the HTTP gateway, a read honours the run's cancellation.
                    if (cancellationToken.IsCancellationRequested)
                    {
                        return Task.FromCanceled<EnergyOperationalTwin>(cancellationToken);
                    }

                    return _readFailureAfterCommand is { } failure && CommandGateway!.RestoreCalls > 0
                        ? Task.FromException<EnergyOperationalTwin>(failure)
                        : Task.FromResult(Twin);
                }
            };
            CommandGateway = new FakeEnergyCommandGateway
            {
                OnRestoreScheduledModeAsync = (_, _, expectedRevision, _) =>
                {
                    if (_beforeNextCommand is { } before)
                    {
                        _beforeNextCommand = null;
                        before();
                    }

                    if (_mutateOnNextCommand is { } mutate)
                    {
                        _mutateOnNextCommand = null;
                        Mutate(mutate);
                    }

                    if (expectedRevision != Twin.StateRevision)
                    {
                        return Task.FromResult(new EnergyCommandOutcome(
                            CommandExecutionStatus.Failed, "Precondition failed.", PreconditionFailed: true));
                    }

                    RevisionBeforeLastCommand = Twin.StateRevision;

                    if (_applyRestoreToTwin)
                    {
                        Mutate(twin => twin with
                        {
                            ReportedIsOn = twin.EffectiveTargetIsOn,
                            DesiredIsOn = twin.EffectiveTargetIsOn,
                            ManualOverride = false
                        });
                    }

                    return Task.FromResult(new EnergyCommandOutcome(
                        CommandExecutionStatus.Succeeded, "Scheduled mode restored after SmartPole confirmation.", PreconditionFailed: false));
                }
            };
            Approvals = new PendingApprovalStore(new TestTimeProvider(), NullLogger<PendingApprovalStore>.Instance);
            WorkItems = new FakeWorkItemGateway();
            DefinitionSwitch = new WorkflowDefinitionSwitch { Current = mode };
            DurabilitySwitch = new WorkflowDurabilitySwitch { Current = durability };
            YamlPath = yamlPath ?? RemediationWorkflowYaml.LocateRepositoryFile()
                ?? throw new InvalidOperationException("The repository YAML definition could not be located.");
            Service = CreateService();
        }

        // Each world has a store of its own, so worlds never see each other's runs.
        public string StoreRoot { get; } = Path.Combine(Path.GetTempPath(), "caesarea-wf-runs-" + Guid.NewGuid().ToString("N"));

        public TimeProvider Clock { get; private set; } = TimeProvider.System;

        public WorkflowDurabilitySwitch DurabilitySwitch { get; private set; }

        /// <summary>Reads the run records on disk, as the next process would find them.</summary>
        public IReadOnlyList<StoredRemediationRun> StoredRuns() => new RemediationRunStore(StoreRoot).LoadAll();

        /// <summary>
        /// Stops the Operations Agent the way a crash would leave it: nothing it holds in memory
        /// survives, and nothing is written on the way down.
        /// </summary>
        public ValueTask StopAsync() => Service.DisposeAsync();

        /// <summary>
        /// Starts a new Operations Agent over the same store: new approval store, new stage gate,
        /// switches at their defaults - and resumes what the store holds, once the stage is known.
        /// </summary>
        public void Start(TimeProvider? clock = null, DemoStage stage = DemoStage.Workflow, bool resume = true)
        {
            Clock = clock ?? Clock;
            Approvals = new PendingApprovalStore(new TestTimeProvider(), NullLogger<PendingApprovalStore>.Instance);
            // Until resume is asked for, the gate holds only the startup assumption, as a real
            // process does before its first reconciliation.
            StageGate = new DemoStageGate(resume ? DemoStage.Deterministic : stage);
            DefinitionSwitch = new WorkflowDefinitionSwitch();
            DurabilitySwitch = new WorkflowDurabilitySwitch();
            Service = CreateService();

            if (resume)
            {
                MoveStageTo(stage);
                Service.ResumePersistedRuns();
            }
        }

        /// <summary>
        /// A second Operations Agent pointed at the same store while this one is running: its own
        /// approvals, stage and switches, the same city.
        /// </summary>
        public RemediationWorkflowService CreateCompetingService(OperationsAgentWorkflowDurabilityMode durability) => new(
            ReadGateway,
            CommandGateway,
            WorkItems,
            new PendingApprovalStore(new TestTimeProvider(), NullLogger<PendingApprovalStore>.Instance),
            StageGate,
            new WorkflowDefinitionSwitch(),
            new WorkflowDurabilitySwitch { Current = durability },
            new RemediationWorkflowFile(YamlPath),
            new RemediationRunStore(StoreRoot),
            RemediationWorkflowOptions.Default,
            TimeProvider.System,
            NullLoggerFactory.Instance,
            NullLogger<RemediationWorkflowService>.Instance);

        public async Task RestartAsync(TimeProvider? clock = null, DemoStage stage = DemoStage.Workflow)
        {
            await StopAsync();
            Start(clock, stage);
        }

        public async ValueTask DisposeAsync()
        {
            await Service.DisposeAsync();

            try
            {
                if (Directory.Exists(StoreRoot))
                {
                    Directory.Delete(StoreRoot, recursive: true);
                }
            }
            catch (IOException)
            {
                // A temporary folder left behind is harmless.
            }
        }

        private RemediationWorkflowService CreateService() => new(
            ReadGateway,
            CommandGateway,
            WorkItems,
            Approvals,
            StageGate,
            DefinitionSwitch,
            DurabilitySwitch,
            new RemediationWorkflowFile(YamlPath),
            new RemediationRunStore(StoreRoot),
            RemediationWorkflowOptions.Default,
            Clock,
            NullLoggerFactory.Instance,
            _logger ?? NullLogger<RemediationWorkflowService>.Instance);

        public EnergyOperationalTwin Twin { get; private set; }

        public long RevisionBeforeLastCommand { get; private set; }

        public FakeEnergyReadGateway ReadGateway { get; }

        public FakeEnergyCommandGateway CommandGateway { get; }

        public PendingApprovalStore Approvals { get; private set; }

        public FakeWorkItemGateway WorkItems { get; }

        public DemoStageGate StageGate { get; private set; }

        public WorkflowDefinitionSwitch DefinitionSwitch { get; private set; }

        public string YamlPath { get; }

        public RemediationWorkflowService Service { get; private set; }

        public void Mutate(Func<EnergyOperationalTwin, EnergyOperationalTwin> mutate) =>
            Twin = mutate(Twin) with { StateRevision = Twin.StateRevision + 1 };

        public void MutateOnNextCommand(Func<EnergyOperationalTwin, EnergyOperationalTwin> mutate) =>
            _mutateOnNextCommand = mutate;

        public void BeforeNextCommand(Action before) => _beforeNextCommand = before;

        // The command lands, then the boundary stops answering - the shape of a verification
        // timeout that happens after a command has already changed the city. Keyed to the command
        // rather than to a read count, because execute re-reads the twin before it commands.
        public void FailReadsAfterTheCommand(Exception failure) => _readFailureAfterCommand = failure;

        public void MoveStageTo(DemoStage stage) =>
            StageGate.SetCurrent(new DemoStageStatus(stage, stage.ToString(), "Test stage", ["Test"], DateTimeOffset.UtcNow, "stage-corr"));

        public async Task<string> WaitForApprovalAsync()
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            for (var attempt = 0; attempt < 200; attempt++)
            {
                var pending = Approvals.GetAll();

                if (pending.Count > 0)
                {
                    return pending[0].Id;
                }

                await Task.Delay(50, cancellationToken);
            }

            throw new TimeoutException("The workflow never parked an approval request.");
        }

        public async Task<OperationsAgentWorkflowRunReport> WaitForCompletionAsync(string runId)
        {
            var cancellationToken = TestContext.Current.CancellationToken;

            for (var attempt = 0; attempt < 400; attempt++)
            {
                var report = Service.GetRun(runId);

                if (report is { Completed: true })
                {
                    return report;
                }

                await Task.Delay(50, cancellationToken);
            }

            throw new TimeoutException("The workflow run did not complete in time.");
        }
    }
}
