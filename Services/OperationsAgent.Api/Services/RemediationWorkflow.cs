using Microsoft.Agents.AI.Workflows;

namespace OperationsAgent.Api.Services;

/// <summary>
/// Requests one run of the explicit remediation workflow for a single asset.
/// </summary>
/// <param name="AssetId">The streetlight asset to remediate.</param>
/// <param name="CorrelationId">The correlation identifier spanning the run.</param>
public sealed record RemediationRequest(string AssetId, string CorrelationId);

/// <summary>
/// The validate step's output: the request together with the authoritative operational twin.
/// </summary>
/// <param name="Request">The originating remediation request.</param>
/// <param name="Twin">The authoritative Energy Hub twin at validation time.</param>
public sealed record RemediationAssessment(RemediationRequest Request, EnergyOperationalTwin Twin);

/// <summary>
/// The deterministic policy decision for one observed state.
/// </summary>
/// <param name="ActionRequired">Whether the reported state disagrees with the effective target.</param>
/// <param name="RequiresApproval">Whether an operator must approve before the correction runs.</param>
/// <param name="Reason">A short human-readable statement of the decision.</param>
public sealed record RemediationPolicyDecision(bool ActionRequired, bool RequiresApproval, string Reason);

/// <summary>
/// The demo's remediation policy, written once and used by both the policy step and the
/// re-derivation the execute step performs from a fresh authoritative read. Only rules explicitly
/// defined for this demo appear here.
/// </summary>
public static class RemediationPolicy
{
    /// <summary>
    /// Evaluates the policy against an authoritative twin.
    /// </summary>
    /// <param name="twin">The authoritative operational twin.</param>
    /// <returns>The policy decision.</returns>
    public static RemediationPolicyDecision Evaluate(EnergyOperationalTwin twin)
    {
        ArgumentNullException.ThrowIfNull(twin);

        // The effective target already accounts for cross-domain context, so a lamp deliberately
        // lit for a security operation is not an anomaly - and is never "corrected".
        var actionRequired = twin.IsAnomalous;
        var requiresApproval = actionRequired && twin.ManualOverride;
        var state = twin.ReportedIsOn ? "on" : "off";
        var reason = (actionRequired, requiresApproval) switch
        {
            (false, _) when twin.OperationContext.RequiresLighting =>
                $"{twin.AssetId} is {state} as the active operational context requires; nothing to correct.",
            (false, _) => $"{twin.AssetId} already matches its schedule; nothing to execute.",
            (true, true) => $"{twin.AssetId} is {state} against its effective target under a manual override; operator approval is required to clear it.",
            (true, false) => $"{twin.AssetId} is {state} against its effective target with no manual override; restoring automatically."
        };

        return new RemediationPolicyDecision(actionRequired, requiresApproval, reason);
    }
}

/// <summary>
/// The policy step's decision, flowing (possibly through the approval gate) to the execute step.
/// The operator's answer is not part of it: approval lives in the host's run record, where no
/// orchestration can write it.
/// </summary>
/// <param name="Request">The originating remediation request.</param>
/// <param name="ValidatedStateRevision">The authoritative state revision this decision was made against.</param>
/// <param name="ActionRequired">Whether the reported state disagrees with the effective target.</param>
/// <param name="RequiresApproval">Whether policy demands an operator approval before executing.</param>
/// <param name="Reason">A short human-readable statement of the decision.</param>
public sealed record RemediationPlan(
    RemediationRequest Request,
    long ValidatedStateRevision,
    bool ActionRequired,
    bool RequiresApproval,
    string Reason);

/// <summary>
/// The host's record of the operator's answer to this run's approval request.
/// </summary>
/// <param name="RequestId">The identifier of the approval request the operator answered.</param>
/// <param name="StateRevision">The authoritative state revision the operator was shown.</param>
/// <param name="Approved">Whether the operator approved.</param>
public sealed record RemediationApproval(string RequestId, long StateRevision, bool Approved);

/// <summary>
/// How the execute step concluded - the distinction the run view colors by.
/// </summary>
public enum RemediationExecutionResult
{
    /// <summary>The restore command executed and the Energy Hub confirmed it.</summary>
    Restored,

    /// <summary>The asset already matched its effective target; no command was issued.</summary>
    NothingToDo,

    /// <summary>The operator declined; no command was issued.</summary>
    Declined,

    /// <summary>The restore command was attempted and the Energy Hub reported failure.</summary>
    CommandFailed,

    /// <summary>State moved while the workflow was deciding, so the validated decision was refused.</summary>
    StateChanged,

    /// <summary>The demo stage left Workflow before the command was issued.</summary>
    StageWithdrawn,

    /// <summary>Policy requires an operator approval and this run holds none; no command was issued.</summary>
    ApprovalMissing
}

/// <summary>
/// The execute step's outcome.
/// </summary>
/// <param name="Request">The originating remediation request.</param>
/// <param name="Result">How the step concluded.</param>
/// <param name="Summary">A short human-readable statement of what happened.</param>
public sealed record RemediationExecution(RemediationRequest Request, RemediationExecutionResult Result, string Summary)
{
    /// <summary>
    /// Gets a value indicating whether a command actually changed the asset.
    /// </summary>
    public bool CommandExecuted => Result == RemediationExecutionResult.Restored;

    /// <summary>
    /// Gets a value indicating whether a command was sent to the Energy Hub at all - true even
    /// when it failed, because a failed attempt is still an attempt that must be reported.
    /// </summary>
    public bool CommandAttempted => Result is RemediationExecutionResult.Restored or RemediationExecutionResult.CommandFailed;
}

/// <summary>
/// The verify step's finding: what the workflow did, and what the authoritative state says now.
/// </summary>
/// <param name="Request">The originating remediation request.</param>
/// <param name="ExecutionResult">How the execute step concluded.</param>
/// <param name="CommandExecuted">Whether a command actually changed the asset.</param>
/// <param name="Resolved">Whether the re-read twin now matches its effective target.</param>
/// <param name="Summary">The projector-friendly finding.</param>
/// <param name="WorkItemId">The maintenance work item raised for an unresolved correction, if any.</param>
public sealed record RemediationVerification(
    RemediationRequest Request,
    RemediationExecutionResult ExecutionResult,
    bool CommandExecuted,
    bool Resolved,
    string Summary,
    string? WorkItemId = null)
{
    /// <summary>
    /// Gets a value indicating whether the correction was attempted and did not leave the asset
    /// in its effective target state - the branch that raises a maintenance work item. An
    /// operator's refusal is a decision, not a fault, so it never raises one.
    /// </summary>
    public bool RequiresWorkItem =>
        ExecutionResult == RemediationExecutionResult.CommandFailed || (CommandExecuted && !Resolved);
}

/// <summary>
/// The workflow's final, audited outcome.
/// </summary>
/// <param name="CommandExecuted">Whether a command actually changed the asset.</param>
/// <param name="Resolved">Whether the asset ended in its effective target state.</param>
/// <param name="Status">The terminal run status: Succeeded, Unresolved, or Failed.</param>
/// <param name="Summary">The projector-friendly outcome summary.</param>
/// <param name="WorkItemId">The maintenance work item raised, if any.</param>
public sealed record RemediationOutcome(
    bool CommandExecuted,
    bool Resolved,
    string Status,
    string Summary,
    string? WorkItemId);

// The code-built graph's nodes. Each one is a thin adapter over the shared step library: the step
// reads its inputs from the host's run record and writes its result back, and the executor returns
// that result so it travels the edge and drives the edge predicates. The YAML definition calls the
// very same steps, so the two orchestrations cannot disagree about a rule.

/// <summary>
/// The validate node: reads the authoritative twin so every later step reasons over verified state.
/// </summary>
public sealed class ValidateRequestExecutor(RemediationSteps steps, RemediationRunRecord run)
    : Executor<RemediationRequest, RemediationAssessment>("validate")
{
    /// <inheritdoc />
    public override async ValueTask<RemediationAssessment> HandleAsync(
        RemediationRequest input, IWorkflowContext context, CancellationToken cancellationToken = default) =>
        await steps.ValidateAsync(run, cancellationToken);
}

/// <summary>
/// The policy node: decides whether to act and whether a human must approve first.
/// </summary>
public sealed class EvaluatePolicyExecutor(RemediationSteps steps, RemediationRunRecord run)
    : Executor<RemediationAssessment, RemediationPlan>("policy")
{
    /// <inheritdoc />
    public override ValueTask<RemediationPlan> HandleAsync(
        RemediationAssessment input, IWorkflowContext context, CancellationToken cancellationToken = default) =>
        ValueTask.FromResult(steps.EvaluatePolicy(run));
}

/// <summary>
/// The execute node. It has two ways in: the automatic edge delivers the plan, and the approval
/// port delivers the operator's answer. Either way the step itself decides from a fresh read and
/// the host's approval record - the answer on the edge only resumes the graph.
/// </summary>
public sealed class ExecuteRestoreExecutor(RemediationSteps steps, RemediationRunRecord run) : Executor("execute")
{
    /// <inheritdoc />
    protected override ProtocolBuilder ConfigureProtocol(ProtocolBuilder protocolBuilder) =>
        protocolBuilder
            .ConfigureRoutes(routes =>
            {
                routes.AddHandler<RemediationPlan, RemediationExecution>((_, _, cancellationToken) => ExecuteAsync(cancellationToken));
                routes.AddHandler<bool, RemediationExecution>((_, _, cancellationToken) => ExecuteAsync(cancellationToken));
            })
            .SendsMessage<RemediationExecution>();

    private async ValueTask<RemediationExecution> ExecuteAsync(CancellationToken cancellationToken) =>
        await steps.ExecuteAsync(run, cancellationToken);
}

/// <summary>
/// The verify node: re-reads the twin and reports whether the asset reached its effective target.
/// </summary>
public sealed class VerifyStateExecutor(RemediationSteps steps, RemediationRunRecord run)
    : Executor<RemediationExecution, RemediationVerification>("verify")
{
    /// <inheritdoc />
    public override async ValueTask<RemediationVerification> HandleAsync(
        RemediationExecution input, IWorkflowContext context, CancellationToken cancellationToken = default) =>
        await steps.VerifyAsync(run, cancellationToken);
}

/// <summary>
/// The failure branch: raises a maintenance work item for a correction that did not hold.
/// </summary>
public sealed class CreateWorkItemExecutor(RemediationSteps steps, RemediationRunRecord run)
    : Executor<RemediationVerification, RemediationVerification>("workitem")
{
    /// <inheritdoc />
    public override ValueTask<RemediationVerification> HandleAsync(
        RemediationVerification input, IWorkflowContext context, CancellationToken cancellationToken = default) =>
        ValueTask.FromResult(steps.RaiseWorkItem(run));
}

/// <summary>
/// The complete node: publishes the audited outcome, separating "a command ran" from "the city is correct".
/// </summary>
public sealed class CompleteRunExecutor(RemediationSteps steps, RemediationRunRecord run)
    : Executor<RemediationVerification, RemediationOutcome>("complete")
{
    /// <inheritdoc />
    public override ValueTask<RemediationOutcome> HandleAsync(
        RemediationVerification input, IWorkflowContext context, CancellationToken cancellationToken = default) =>
        ValueTask.FromResult(steps.Complete(run));
}
