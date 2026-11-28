using System.Globalization;

namespace OperationsAgent.Api.Services;

/// <summary>
/// The host's record of one remediation run: what each step produced and what the operator
/// answered. Steps read their inputs from here and write their results back, so an orchestration
/// - code-built or declarative - can only sequence the steps; it can never hand one a value the
/// host did not produce itself.
/// </summary>
/// <param name="request">The run's request: its asset and correlation.</param>
public sealed class RemediationRunRecord(RemediationRequest request)
{
    /// <summary>Gets the run's request.</summary>
    public RemediationRequest Request { get; } = request ?? throw new ArgumentNullException(nameof(request));

    /// <summary>Gets the validate step's result.</summary>
    public RemediationAssessment? Assessment { get; internal set; }

    /// <summary>Gets the policy step's decision.</summary>
    public RemediationPlan? Plan { get; internal set; }

    /// <summary>Gets the operator's answer to this run's approval request, once given.</summary>
    public RemediationApproval? Approval { get; private set; }

    /// <summary>Gets the execute step's result.</summary>
    public RemediationExecution? Execution { get; internal set; }

    /// <summary>Gets the verify step's finding, updated by the work-item step.</summary>
    public RemediationVerification? Verification { get; internal set; }

    /// <summary>Gets the complete step's audited outcome.</summary>
    public RemediationOutcome? Outcome { get; internal set; }

    /// <summary>
    /// Records the operator's answer to this run's approval request, bound to the state revision
    /// the operator was shown. A run asks once; a second answer is refused.
    /// </summary>
    /// <param name="requestId">The approval request the operator answered.</param>
    /// <param name="stateRevision">The state revision the question was asked about.</param>
    /// <param name="approved">Whether the operator approved.</param>
    public void RecordApproval(string requestId, long stateRevision, bool approved)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(requestId);

        if (Approval is not null)
        {
            throw new InvalidOperationException("This run's approval has already been answered; a run asks the operator once.");
        }

        Approval = new RemediationApproval(requestId, stateRevision, approved);
    }
}

/// <summary>
/// The remediation step library: the one implementation of every step, called by both
/// orchestrations - the code-built graph's executors and the declarative YAML's function calls.
/// The rules that keep the city safe live here and only here: the command is bound to an
/// authoritative revision, the stage is rechecked before it, the state is re-validated once, an
/// approval never carries over to a state that still needs one, and every doubt fails closed.
/// </summary>
public sealed class RemediationSteps(
    IEnergyReadGateway readGateway,
    IEnergyCommandGateway commandGateway,
    IWorkItemGateway workItems,
    DemoStageGate stageGate,
    ILogger<RemediationSteps> logger)
{
    /// <summary>
    /// Validates the request against reality: reads the authoritative twin so every later step
    /// reasons over verified state, never over the agent's or the operator's cached picture.
    /// </summary>
    /// <param name="run">The run record.</param>
    /// <param name="cancellationToken">The run's cancellation token.</param>
    /// <returns>The assessment, also stored on the run record.</returns>
    public async Task<RemediationAssessment> ValidateAsync(RemediationRunRecord run, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(run);

        var twin = await readGateway.GetStateAsync(run.Request.AssetId, run.Request.CorrelationId, cancellationToken);
        return run.Assessment = new RemediationAssessment(run.Request, twin);
    }

    /// <summary>
    /// Applies the deterministic policy to the validated twin and carries its state revision
    /// forward - the revision the operator is shown if an approval is required.
    /// </summary>
    /// <param name="run">The run record.</param>
    /// <returns>The plan, also stored on the run record.</returns>
    public RemediationPlan EvaluatePolicy(RemediationRunRecord run)
    {
        ArgumentNullException.ThrowIfNull(run);

        var assessment = run.Assessment ?? throw MissingPredecessor("policy", "validate");
        var decision = RemediationPolicy.Evaluate(assessment.Twin);

        return run.Plan = new RemediationPlan(
            run.Request,
            assessment.Twin.StateRevision,
            decision.ActionRequired,
            decision.RequiresApproval,
            decision.Reason);
    }

    /// <summary>
    /// Describes the question the approval gate asks the operator about a plan, with the
    /// capability and the arguments it would run with.
    /// </summary>
    /// <param name="plan">The plan awaiting approval.</param>
    /// <returns>The prompt and the capability's arguments.</returns>
    public static (string Message, IReadOnlyList<OperationsAgentToolArgument> Arguments) DescribeApproval(RemediationPlan plan)
    {
        ArgumentNullException.ThrowIfNull(plan);

        return (
            $"Remediation workflow: restore {plan.Request.AssetId} to scheduled mode? The active manual override will be cleared.",
            [
                new OperationsAgentToolArgument("assetId", plan.Request.AssetId),
                new OperationsAgentToolArgument("stateRevision", plan.ValidatedStateRevision.ToString(CultureInfo.InvariantCulture))
            ]);
    }

    /// <summary>
    /// Executes the restore through the Energy Hub - or explains why it did not. Whether approval
    /// is required is re-derived from a fresh authoritative read, and an approval is accepted only
    /// from the host's record that this run's request was approved for exactly that revision.
    /// Nothing an orchestration passes in can change either answer.
    /// </summary>
    /// <param name="run">The run record.</param>
    /// <param name="cancellationToken">The run's cancellation token.</param>
    /// <returns>The execution, also stored on the run record.</returns>
    public async Task<RemediationExecution> ExecuteAsync(RemediationRunRecord run, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(run);

        var plan = run.Plan ?? throw MissingPredecessor("execute", "policy");
        return run.Execution = await ExecuteCoreAsync(run, plan, cancellationToken);
    }

    /// <summary>
    /// Closes the loop: re-reads the authoritative twin and reports whether the asset actually
    /// ended in its effective target state. A command that reported success but left the asset
    /// wrong is still unresolved, and a state that cannot be read is not resolved either.
    /// </summary>
    /// <param name="run">The run record.</param>
    /// <param name="cancellationToken">The run's cancellation token.</param>
    /// <returns>The verification, also stored on the run record.</returns>
    public async Task<RemediationVerification> VerifyAsync(RemediationRunRecord run, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(run);

        var execution = run.Execution ?? throw MissingPredecessor("verify", "execute");

        try
        {
            var twin = await readGateway.GetStateAsync(run.Request.AssetId, run.Request.CorrelationId, cancellationToken);
            var resolved = !twin.IsAnomalous;

            return run.Verification = new RemediationVerification(
                run.Request,
                execution.Result,
                execution.CommandExecuted,
                resolved,
                $"{execution.Summary} Verified: {twin.AssetId} is {(twin.ReportedIsOn ? "on" : "off")} and {(resolved ? "matches" : "still violates")} its effective target.");
        }
        catch (Exception exception) when (IsDownstreamFailure(exception, cancellationToken))
        {
            // Unverifiable is not resolved. If a command already changed the city and we cannot
            // confirm the result, that is exactly the case a maintenance work item exists for.
            return run.Verification = new RemediationVerification(
                run.Request,
                execution.Result,
                execution.CommandExecuted,
                Resolved: false,
                $"{execution.Summary} Verification failed: the authoritative state for {run.Request.AssetId} could not be read ({exception.Message}).");
        }
    }

    /// <summary>
    /// The failure branch: a correction that was attempted and did not resolve raises a
    /// maintenance work item, so an unfixable asset becomes someone's job instead of a silent red
    /// badge. When the verification does not call for one - an operator's refusal, a correction
    /// that held - nothing is raised, whichever orchestration asked.
    /// </summary>
    /// <param name="run">The run record.</param>
    /// <returns>The verification, carrying the work item when one was raised.</returns>
    public RemediationVerification RaiseWorkItem(RemediationRunRecord run)
    {
        ArgumentNullException.ThrowIfNull(run);

        var verification = run.Verification ?? throw MissingPredecessor("workitem", "verify");

        if (!verification.RequiresWorkItem || verification.WorkItemId is not null)
        {
            return verification;
        }

        var workItem = workItems.Create(
            run.Request.AssetId,
            $"Automated remediation did not restore {run.Request.AssetId} to its effective target. {verification.Summary}",
            run.Request.CorrelationId);

        return run.Verification = verification with
        {
            WorkItemId = workItem.WorkItemId,
            Summary = $"{verification.Summary} Maintenance work item {workItem.WorkItemId} raised."
        };
    }

    /// <summary>
    /// Publishes the audited completion: the terminal status separates "a command ran" from "the
    /// city is in the state it should be", because those are different facts and the second is
    /// the one that matters.
    /// </summary>
    /// <param name="run">The run record.</param>
    /// <returns>The outcome, also stored on the run record.</returns>
    public RemediationOutcome Complete(RemediationRunRecord run)
    {
        ArgumentNullException.ThrowIfNull(run);

        var verification = run.Verification ?? throw MissingPredecessor("complete", "verify");
        var status = (verification.Resolved, verification.RequiresWorkItem) switch
        {
            (true, _) => "Succeeded",
            (false, true) => "Failed",
            (false, false) => "Unresolved"
        };

        RemediationWorkflowLog.RunAudited(
            logger, run.Request.AssetId, status, verification.CommandExecuted, verification.WorkItemId ?? "none", run.Request.CorrelationId);

        return run.Outcome = new RemediationOutcome(
            verification.CommandExecuted, verification.Resolved, status, verification.Summary, verification.WorkItemId);
    }

    /// <summary>
    /// Determines whether an exception is an expected downstream failure the workflow should carry
    /// as data. Cancellation raised by the caller's own token stays an exception, because that is
    /// the run being withdrawn rather than the city failing to answer.
    /// </summary>
    /// <param name="exception">The exception to classify.</param>
    /// <param name="cancellationToken">The run's cancellation token.</param>
    /// <returns><see langword="true"/> for an expected downstream failure.</returns>
    internal static bool IsDownstreamFailure(Exception exception, CancellationToken cancellationToken) =>
        exception switch
        {
            OperationCanceledException => !cancellationToken.IsCancellationRequested,
            HttpRequestException or InvalidOperationException or TimeoutException => true,
            _ => false
        };

    private async Task<RemediationExecution> ExecuteCoreAsync(RemediationRunRecord run, RemediationPlan plan, CancellationToken cancellationToken)
    {
        var request = run.Request;

        // The operator's refusal is final for this run, whatever the state does next.
        if (run.Approval is { Approved: false })
        {
            return new RemediationExecution(request, RemediationExecutionResult.Declined,
                $"The operator declined; {request.AssetId} was left unchanged.");
        }

        try
        {
            // Time passes between policy and execution - an operator may think for minutes - so
            // the decision is re-derived from a fresh authoritative read rather than trusted.
            var twin = await readGateway.GetStateAsync(request.AssetId, request.CorrelationId, cancellationToken);
            var decision = RemediationPolicy.Evaluate(twin);
            var moved = twin.StateRevision != plan.ValidatedStateRevision;

            if (!decision.ActionRequired)
            {
                return moved
                    ? new RemediationExecution(request, RemediationExecutionResult.StateChanged,
                        $"State changed while the workflow was deciding: {decision.Reason} No command was issued.")
                    : new RemediationExecution(request, RemediationExecutionResult.NothingToDo, decision.Reason);
            }

            if (decision.RequiresApproval && RefuseWithoutApproval(run, twin, decision, moved) is { } refusal)
            {
                return refusal;
            }

            if (WithdrawnByStage(request) is { } withdrawn)
            {
                return withdrawn;
            }

            var result = await commandGateway.RestoreScheduledModeAsync(
                request.AssetId, request.CorrelationId, twin.StateRevision, cancellationToken);

            return result.PreconditionFailed
                ? await RevalidateOnceAsync(run, cancellationToken)
                : DescribeCommand(request, result);
        }
        catch (Exception exception) when (IsDownstreamFailure(exception, cancellationToken))
        {
            // A boundary that cannot be reached is a failed correction, not a crashed run: it
            // flows on as data so the verify and work-item steps still get to do their jobs.
            return new RemediationExecution(request, RemediationExecutionResult.CommandFailed,
                $"The Energy Hub could not be reached to restore {request.AssetId}: {exception.Message}");
        }
    }

    // The approval rule: only the host's record that this run's request was approved, for exactly
    // the revision now in force, authorizes clearing an override.
    private static RemediationExecution? RefuseWithoutApproval(
        RemediationRunRecord run, EnergyOperationalTwin twin, RemediationPolicyDecision decision, bool moved)
    {
        var request = run.Request;

        if (run.Approval is not { Approved: true } approval)
        {
            return moved
                ? StillRequiresApproval(run, decision)
                : new RemediationExecution(request, RemediationExecutionResult.ApprovalMissing,
                    $"Refused: clearing the manual override on {request.AssetId} requires an operator approval for revision {twin.StateRevision.ToString(CultureInfo.InvariantCulture)}, and this run holds none. No command was issued.");
        }

        // Fail closed: an approval was given for a picture that no longer exists. The twin cannot
        // tell "the same override the operator saw" from "a new override asserted since", so a
        // state that still needs approval needs a fresh one.
        return approval.StateRevision == twin.StateRevision ? null : StillRequiresApproval(run, decision);
    }

    private static RemediationExecution StillRequiresApproval(RemediationRunRecord run, RemediationPolicyDecision decision) =>
        new(run.Request, RemediationExecutionResult.StateChanged,
            run.Approval is { Approved: true }
                ? $"State changed after the operator approved, and the new state still requires approval: {decision.Reason} The earlier approval does not carry over, so no command was issued. Run the operation again."
                : $"State changed while the workflow was deciding and now requires operator approval: {decision.Reason} No command was issued.");

    // The state moved between the read and the command, and the Energy Hub refused it. Re-validate
    // once against the authoritative picture rather than retrying blindly, and never escalate.
    private async Task<RemediationExecution> RevalidateOnceAsync(RemediationRunRecord run, CancellationToken cancellationToken)
    {
        var request = run.Request;
        var twin = await readGateway.GetStateAsync(request.AssetId, request.CorrelationId, cancellationToken);
        var decision = RemediationPolicy.Evaluate(twin);

        if (!decision.ActionRequired)
        {
            return new RemediationExecution(request, RemediationExecutionResult.StateChanged,
                $"State changed while the workflow was deciding: {decision.Reason} No command was issued.");
        }

        if (decision.RequiresApproval)
        {
            return StillRequiresApproval(run, decision);
        }

        if (WithdrawnByStage(request) is { } withdrawn)
        {
            return withdrawn;
        }

        var retry = await commandGateway.RestoreScheduledModeAsync(
            request.AssetId, request.CorrelationId, twin.StateRevision, cancellationToken);

        return retry.PreconditionFailed
            ? new RemediationExecution(request, RemediationExecutionResult.StateChanged,
                $"State kept changing while the workflow was executing; {request.AssetId} was left unchanged.")
            : DescribeCommand(request, retry);
    }

    private RemediationExecution? WithdrawnByStage(RemediationRequest request) =>
        // The capability itself can be withdrawn while the run waits: a stage downgrade means the
        // write no longer exists, and a decision taken at a higher stage may not execute at a
        // lower one. Checked again before a retry, because time passes there too.
        stageGate.GetCurrent().Id < DemoStage.Workflow
            ? new RemediationExecution(request, RemediationExecutionResult.StageWithdrawn,
                $"The demo stage left Workflow before the command was issued; {request.AssetId} was left unchanged.")
            : null;

    private static RemediationExecution DescribeCommand(RemediationRequest request, EnergyCommandOutcome outcome) =>
        new(
            request,
            outcome.Status == CommandExecutionStatus.Succeeded
                ? RemediationExecutionResult.Restored
                : RemediationExecutionResult.CommandFailed,
            $"{outcome.Status}: {outcome.Summary}");

    private static InvalidOperationException MissingPredecessor(string step, string predecessor) =>
        new($"The '{step}' step ran before '{predecessor}' produced a result in this run; the host refuses to continue.");
}
