using System.Collections.Concurrent;
using System.Diagnostics;
using System.Reflection;
using Microsoft.Agents.AI.Workflows;
using Microsoft.Agents.AI.Workflows.Declarative;
using Microsoft.Extensions.AI;

namespace OperationsAgent.Api.Services;

/// <summary>
/// Why a remediation run did or did not start. The refusals point at different problems, so they
/// are different answers.
/// </summary>
public enum RemediationStartOutcome
{
    /// <summary>The run was started.</summary>
    Started,

    /// <summary>This asset already has a run in flight.</summary>
    AssetAlreadyRunning,

    /// <summary>The service is already running as many remediations as it admits.</summary>
    CapacityReached,

    /// <summary>The selected YAML definition was refused when it was loaded; nothing ran.</summary>
    DefinitionRejected
}

/// <summary>
/// The answer to a request to start a remediation run.
/// </summary>
/// <param name="Outcome">Whether the run started, and if not, why.</param>
/// <param name="Report">The initial run report, when the run started.</param>
/// <param name="Problem">The presenter-facing reason, when the run was refused.</param>
public sealed record RemediationStartResult(
    RemediationStartOutcome Outcome,
    OperationsAgentWorkflowRunReport? Report = null,
    string? Problem = null);

/// <summary>
/// Hosts the remediation workflow: validate, policy, an operator-approval gate when policy demands
/// one, execute, verify, a maintenance work item when the correction did not hold, complete. The
/// same steps run under either of two definitions - the graph built in C#, or the declarative YAML
/// file - selected at runtime. The host owns everything the definitions must not: the run record,
/// the operator's approval, the live step view, and the outcome.
/// </summary>
public sealed partial class RemediationWorkflowService
{
    private static readonly TimeSpan RunBudget = TimeSpan.FromMinutes(5);
    private const int MaxRetainedRuns = 20;
    private const int MaxConcurrentRuns = 8;
    private const string ApprovalStep = DeclarativeRemediationHost.ApprovalStep;

    private readonly RemediationSteps _steps;
    private readonly PendingApprovalStore _pendingApprovals;
    private readonly WorkflowDefinitionSwitch _definitionSwitch;
    private readonly RemediationWorkflowFile _workflowFile;
    private readonly TimeProvider _timeProvider;
    private readonly ILoggerFactory _loggerFactory;
    private readonly ILogger<RemediationWorkflowService> _logger;
    private readonly ConcurrentDictionary<string, RunState> _runs = new(StringComparer.Ordinal);
    private readonly ConcurrentQueue<string> _runOrder = new();
    private readonly Lock _startGate = new();
    private readonly string _codeMermaid;
    private readonly RemediationTopology _codeTopology;
    private readonly Lock _yamlGate = new();
    private CheckedYaml? _lastCheckedYaml;

    /// <summary>
    /// Initializes a new instance of the <see cref="RemediationWorkflowService"/> class. The
    /// code-built graph's diagram and topology are rendered here, at startup, from the same
    /// builder the runs use - the diagram cannot drift from the executing graph.
    /// </summary>
    /// <param name="readGateway">The authoritative Energy Hub read gateway.</param>
    /// <param name="commandGateway">The Energy Hub command gateway used by the execute step.</param>
    /// <param name="workItems">The work-management emulator used by the failure branch.</param>
    /// <param name="pendingApprovals">The operator-approval bridge the Command Center answers.</param>
    /// <param name="stageGate">The demo stage gate rechecked immediately before any command.</param>
    /// <param name="definitionSwitch">The presenter's choice of definition for new runs.</param>
    /// <param name="workflowFile">Where the declarative YAML definition lives.</param>
    /// <param name="timeProvider">The time source for step timestamps.</param>
    /// <param name="loggerFactory">The factory used for step and runtime loggers.</param>
    /// <param name="logger">The service logger.</param>
    public RemediationWorkflowService(
        IEnergyReadGateway readGateway,
        IEnergyCommandGateway commandGateway,
        IWorkItemGateway workItems,
        PendingApprovalStore pendingApprovals,
        DemoStageGate stageGate,
        WorkflowDefinitionSwitch definitionSwitch,
        RemediationWorkflowFile workflowFile,
        TimeProvider timeProvider,
        ILoggerFactory loggerFactory,
        ILogger<RemediationWorkflowService> logger)
    {
        ArgumentNullException.ThrowIfNull(readGateway);
        ArgumentNullException.ThrowIfNull(commandGateway);
        ArgumentNullException.ThrowIfNull(workItems);
        ArgumentNullException.ThrowIfNull(stageGate);
        _pendingApprovals = pendingApprovals ?? throw new ArgumentNullException(nameof(pendingApprovals));
        _definitionSwitch = definitionSwitch ?? throw new ArgumentNullException(nameof(definitionSwitch));
        _workflowFile = workflowFile ?? throw new ArgumentNullException(nameof(workflowFile));
        _timeProvider = timeProvider ?? throw new ArgumentNullException(nameof(timeProvider));
        _loggerFactory = loggerFactory ?? throw new ArgumentNullException(nameof(loggerFactory));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _steps = new RemediationSteps(readGateway, commandGateway, workItems, stageGate, loggerFactory.CreateLogger<RemediationSteps>());

        var inspection = CreateRemediationWorkflow(new RemediationRunRecord(new RemediationRequest("inspection", "inspection")));
        _codeMermaid = WorkflowVisualizer.ToMermaidString(inspection);
        _codeTopology = RemediationTopology.FromWorkflow(inspection);
    }

    /// <summary>
    /// Gets the definition the next run would execute. For YAML the file is read from disk now,
    /// so the card shows the file as it stands - or why it would be refused.
    /// </summary>
    /// <returns>The current definition.</returns>
    public OperationsAgentWorkflowDefinition GetDefinition()
    {
        if (_definitionSwitch.Current == OperationsAgentWorkflowDefinitionMode.Code)
        {
            return new OperationsAgentWorkflowDefinition(
                new OperationsAgentWorkflowDefinitionSource(OperationsAgentWorkflowDefinitionMode.Code),
                _codeMermaid,
                _codeTopology.Edges,
                ReadYamlForDisplay());
        }

        try
        {
            var yaml = LoadYaml();
            return new OperationsAgentWorkflowDefinition(
                yaml.Source, yaml.Topology.ToMermaid(), yaml.Topology.Edges, yaml.Content, yaml.EngineMermaid);
        }
        catch (RemediationDefinitionException rejected)
        {
            return new OperationsAgentWorkflowDefinition(rejected.Definition, string.Empty, [], rejected.Content, Error: rejected.Message);
        }
    }

    /// <summary>
    /// Starts one remediation run in the background and returns its initial report immediately;
    /// the Command Center polls <see cref="GetRun"/> for live steps and the outcome.
    /// </summary>
    /// <param name="assetId">The streetlight asset to remediate.</param>
    /// <param name="correlationId">The correlation identifier spanning the run.</param>
    /// <returns>The initial run report carrying the run identifier.</returns>
    public OperationsAgentWorkflowRunReport StartRun(string assetId, string correlationId) =>
        TryStartRun(assetId, correlationId) is { Outcome: RemediationStartOutcome.Started, Report: { } report }
            ? report
            : throw new InvalidOperationException($"A remediation workflow run could not be started for {assetId}.");

    /// <summary>
    /// Starts one remediation run, unless the selected YAML definition is refused, the asset
    /// already has a run in flight, or the service is already running as many as it admits. The
    /// refusals are different facts and are reported as different outcomes: telling a caller its
    /// asset is busy when eight unrelated assets are the reason would send it looking in the
    /// wrong place.
    /// </summary>
    /// <param name="assetId">The streetlight asset to remediate.</param>
    /// <param name="correlationId">The correlation identifier spanning the run.</param>
    /// <returns>Whether the run started, with its report or the reason it did not.</returns>
    public RemediationStartResult TryStartRun(string assetId, string correlationId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(assetId);
        ArgumentException.ThrowIfNullOrWhiteSpace(correlationId);

        // Read once: the run keeps the definition it started with, whatever the switch says later.
        var mode = _definitionSwitch.Current;
        RemediationYamlDefinition? yaml = null;

        if (mode == OperationsAgentWorkflowDefinitionMode.Yaml)
        {
            try
            {
                yaml = LoadYaml();
            }
            catch (RemediationDefinitionException rejected)
            {
                RemediationWorkflowLog.DefinitionRejected(_logger, assetId, rejected.Definition.FilePath ?? RemediationWorkflowYaml.RelativePath, rejected.Definition.ContentHash ?? "none", rejected.Message, correlationId);
                return new RemediationStartResult(RemediationStartOutcome.DefinitionRejected, Problem: rejected.Message);
            }
        }

        lock (_startGate)
        {
            if (_runs.Values.Any(existing => !existing.IsFinished
                && string.Equals(existing.AssetId, assetId, StringComparison.OrdinalIgnoreCase)))
            {
                return new RemediationStartResult(RemediationStartOutcome.AssetAlreadyRunning);
            }

            // Admission is separate from retention: retention prunes finished runs, and cannot
            // evict one that is still executing, so the number of *active* runs needs its own
            // ceiling or many assets could hold the store above its limit indefinitely.
            if (_runs.Values.Count(existing => !existing.IsFinished) >= MaxConcurrentRuns)
            {
                RemediationWorkflowLog.AdmissionRefused(_logger, assetId, MaxConcurrentRuns);
                return new RemediationStartResult(RemediationStartOutcome.CapacityReached);
            }

            return new RemediationStartResult(RemediationStartOutcome.Started, StartRunCore(assetId, correlationId, yaml));
        }
    }

    private OperationsAgentWorkflowRunReport StartRunCore(string assetId, string correlationId, RemediationYamlDefinition? yaml)
    {
        var runId = Guid.NewGuid().ToString("N");
        var state = new RunState(
            runId,
            new RemediationRunRecord(new RemediationRequest(assetId, correlationId)),
            yaml?.Source ?? new OperationsAgentWorkflowDefinitionSource(OperationsAgentWorkflowDefinitionMode.Code),
            yaml?.Topology ?? _codeTopology,
            yaml);
        _runs[runId] = state;
        _runOrder.Enqueue(runId);
        PruneRuns();
        RemediationWorkflowLog.RunStarted(_logger, runId, assetId, state.Source.Mode, state.Source.ContentHash ?? "n/a", correlationId);

        _ = Task.Run(async () =>
        {
            await RunCoreAsync(state);
            // The finished run becomes evictable; sweeping here keeps the tail bounded even when
            // no new run is started for a while.
            PruneRuns();
        });

        return state.ToReport();
    }

    /// <summary>
    /// Gets the live report for one run.
    /// </summary>
    /// <param name="runId">The run identifier returned by <see cref="StartRun"/>.</param>
    /// <returns>The report, or <see langword="null"/> for an unknown run.</returns>
    public OperationsAgentWorkflowRunReport? GetRun(string runId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(runId);
        return _runs.TryGetValue(runId, out var state) ? state.ToReport() : null;
    }

    /// <summary>
    /// Finds the run started by a given request, so a caller that asked the agent to remediate can
    /// follow the run the agent started - and answer its approval - without owning the run id.
    /// </summary>
    /// <param name="correlationId">The correlation identifier of the request that started the run.</param>
    /// <returns>The most recent matching run, or <see langword="null"/> when there is none.</returns>
    public OperationsAgentWorkflowRunReport? FindRunByCorrelation(string correlationId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(correlationId);

        return _runs.Values
            .Where(state => string.Equals(state.CorrelationId, correlationId, StringComparison.Ordinal))
            .Select(state => state.ToReport())
            .OrderByDescending(report => report.Steps.Count)
            .FirstOrDefault();
    }

    /// <summary>
    /// Cancels every run still in flight - used when the demo stage moves below Workflow, so a
    /// run composed at a higher stage cannot go on executing at a lower one.
    /// </summary>
    /// <returns>The number of runs cancelled.</returns>
    public int CancelActiveRuns()
    {
        var cancelled = _runs.Values.Count(state => state.Cancel());

        if (cancelled > 0)
        {
            RemediationWorkflowLog.RunsCancelled(_logger, cancelled);
        }

        return cancelled;
    }

    /// <summary>
    /// Builds the code-built remediation graph for inspection. Tests compare the topology derived
    /// from the YAML definition against this - the very graph that runs - so the two definitions
    /// cannot drift: same start, nodes, edges, and which edges are conditional.
    /// </summary>
    /// <returns>The workflow.</returns>
    internal Workflow BuildWorkflowForInspection() =>
        CreateRemediationWorkflow(new RemediationRunRecord(new RemediationRequest("inspection", "inspection")));

    /// <summary>
    /// Gets the shared step library, for tests that drive the declarative definition directly.
    /// </summary>
    internal RemediationSteps Steps => _steps;

    // The file is read and hashed on every call, so an edit is picked up by the very next run; the
    // expensive part - checking and building it - is repeated only when those bytes changed.
    private RemediationYamlDefinition LoadYaml()
    {
        if (_workflowFile.Path is not { } path)
        {
            throw new RemediationDefinitionException(
                new OperationsAgentWorkflowDefinitionSource(OperationsAgentWorkflowDefinitionMode.Yaml),
                string.Empty,
                [$"{RemediationWorkflowYaml.RelativePath} could not be located; the YAML definition runs from the repository."]);
        }

        var file = RemediationWorkflowYaml.Read(path, _timeProvider);

        lock (_yamlGate)
        {
            if (_lastCheckedYaml is { } last && last.Path == path && last.ContentHash == file.Source.ContentHash)
            {
                return last.Definition is { } definition
                    ? definition with { Source = file.Source }
                    : throw new RemediationDefinitionException(file.Source, file.Content, last.Errors);
            }
        }

        try
        {
            var definition = RemediationWorkflowYaml.Check(file);
            Remember(new CheckedYaml(path, file.Source.ContentHash, definition, []));
            return definition;
        }
        catch (RemediationDefinitionException rejected)
        {
            Remember(new CheckedYaml(path, file.Source.ContentHash, null, rejected.Errors));
            throw;
        }

        void Remember(CheckedYaml checkedYaml)
        {
            lock (_yamlGate)
            {
                _lastCheckedYaml = checkedYaml;
            }
        }
    }

    private string ReadYamlForDisplay()
    {
        try
        {
            return _workflowFile.Path is { } path && File.Exists(path)
                ? File.ReadAllText(path)
                : $"# {RemediationWorkflowYaml.RelativePath} is available when running from the repository.";
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return $"# {RemediationWorkflowYaml.RelativePath} could not be read: {exception.Message}";
        }
    }

    private void PruneRuns()
    {
        // A presenter console needs the recent tail, not every run since startup. An entry still
        // executing is skipped rather than ending the sweep, so one long-running approval cannot
        // hold the whole history in memory; it is retired on the next sweep after it finishes.
        var examined = 0;
        var queued = _runOrder.Count;

        while (_runs.Count > MaxRetainedRuns && examined++ < queued && _runOrder.TryDequeue(out var oldestRunId))
        {
            if (_runs.TryGetValue(oldestRunId, out var oldest) && !oldest.IsFinished)
            {
                _runOrder.Enqueue(oldestRunId);
                continue;
            }

            if (_runs.TryRemove(oldestRunId, out var removed))
            {
                removed.Dispose();
            }
        }
    }

    private async Task RunCoreAsync(RunState state)
    {
        // The budget bounds an abandoned approval wait; with a debugger attached the presenter
        // may be single-stepping the graph, so the budget is suspended.
        using var timeoutSource = CancellationTokenSource.CreateLinkedTokenSource(state.CancellationToken);
        timeoutSource.CancelAfter(Debugger.IsAttached ? Timeout.InfiniteTimeSpan : RunBudget);
        var token = timeoutSource.Token;

        try
        {
            #region WORKFLOW
            DemoBreakpoints.Pause(DemoSnippets.Workflow);

            if (state.Yaml is null)
            {
                // The remediation graph, exactly as the deck draws it: validate, decide by policy,
                // gate on a human when an override would be cleared, execute, verify against
                // reality, raise a maintenance work item when the correction did not hold, complete.
                var workflow = CreateRemediationWorkflow(state.Record);

                await using var run = await InProcessExecution.RunStreamingAsync(workflow, state.Record.Request, state.RunId, token);
                await FollowCodeRunAsync(state, run, token);
            }
            else
            {
                // The same remediation declared in YAML, built from the very bytes that were
                // hashed and checked when the run started. Its steps call the same step library.
                var workflow = state.Yaml.Build(_loggerFactory);

                await using var run = await InProcessExecution.RunStreamingAsync(workflow, state.AssetId, state.RunId, token);
                await FollowYamlRunAsync(state, run, token);
            }
            #endregion

            if (!state.IsFinished)
            {
                token.ThrowIfCancellationRequested();
            }

            // A withdrawn run can end its stream without an exception, so the terminal status is
            // decided by whether the run itself was withdrawn.
            if (state.CancellationRequested)
            {
                state.CompleteIfRunning("Cancelled", "The workflow run was cancelled - the demo stage moved back before it finished.", Now);
                RemediationWorkflowLog.RunCancelled(_logger, state.RunId, state.AssetId, state.CorrelationId);
                return;
            }

            state.CompleteIfRunning("Unresolved", "The workflow ended without yielding an outcome.", Now);
            RemediationWorkflowLog.RunCompleted(_logger, state.RunId, state.AssetId, state.Status, state.CorrelationId);
        }
        catch (OperationCanceledException)
        {
            state.Fail("Cancelled", "The workflow run was cancelled - the approval wait timed out, the approval was withdrawn, or the demo stage moved back.", Now);
            RemediationWorkflowLog.RunCancelled(_logger, state.RunId, state.AssetId, state.CorrelationId);
        }
        catch (Exception exception)
        {
            state.Fail("Failed", DescribeFailure(null, exception), Now);
            RemediationWorkflowLog.RunFailed(_logger, state.RunId, state.AssetId, state.CorrelationId, exception);
        }
    }

    // The code-built graph reports its own nodes as executors. The approval port reports its
    // request and its response as executor events too; the gate's row is driven by the request
    // (Waiting) and the operator's answer instead, so it appears once.
    private async Task FollowCodeRunAsync(RunState state, StreamingRun run, CancellationToken cancellationToken)
    {
        string? failure = null;

        await foreach (var workflowEvent in run.WatchStreamAsync(cancellationToken))
        {
            switch (workflowEvent)
            {
                case ExecutorInvokedEvent invoked:
                    state.StartStep(invoked.ExecutorId, Now);
                    break;
                case ExecutorCompletedEvent { Data: ExternalRequest or ExternalResponse }:
                    break;
                case ExecutorCompletedEvent completed:
                    state.FinishStep(completed.ExecutorId, completed.Data, Now);
                    break;
                case ExecutorFailedEvent failed when IsWithdrawal(failed.Data, cancellationToken):
                    throw new OperationCanceledException("The workflow run was withdrawn while a step was running.", failed.Data, cancellationToken);
                case ExecutorFailedEvent failed:
                    failure = DescribeFailure(failed.ExecutorId, failed.Data);
                    state.FailStep(failed.ExecutorId, failure, Now);
                    break;
                case WorkflowErrorEvent error:
                    failure ??= DescribeFailure(null, error.Data as Exception);
                    break;
                case RequestInfoEvent request when request.Request.PortInfo.PortId == ApprovalStep:
                    var approved = await AskOperatorAsync(state, request.Request.RequestId, cancellationToken);
                    state.FinishStep(ApprovalStep, state.Record.Approval, Now);
                    await run.SendResponseAsync(request.Request.CreateResponse(approved));
                    break;
                case RequestInfoEvent unexpected:
                    throw new InvalidOperationException($"The workflow asked for input on port '{unexpected.Request.PortInfo.PortId}', which this host does not answer.");
                case WorkflowOutputEvent output when output.Is<RemediationOutcome>():
                    state.Complete(output.As<RemediationOutcome>()!);
                    break;
            }

            // A failed step ends the run: nothing after it may run on a half-finished record.
            if (failure is not null)
            {
                break;
            }
        }

        if (failure is not null)
        {
            state.Fail("Failed", failure, Now);
        }
    }

    // The YAML runtime reports its actions by id; only the seven logical steps become rows. Each
    // host function call is answered by running the bound step against the run record, and the
    // row takes its status from that captured result when the action completes.
    private async Task FollowYamlRunAsync(RunState state, StreamingRun run, CancellationToken cancellationToken)
    {
        string? failure = null;

        await foreach (var workflowEvent in run.WatchStreamAsync(cancellationToken))
        {
            switch (workflowEvent)
            {
                case DeclarativeActionInvokedEvent invoked:
                    state.StartStep(invoked.ActionId, Now);
                    break;
                case DeclarativeActionCompletedEvent completed:
                    state.FinishCapturedStep(completed.ActionId, Now);
                    break;
                case RequestInfoEvent request when DeclarativeRemediationHost.TryReadFunctionCall(request.Request, out var call, out var stepId):
                    var (json, stepFailure) = await InvokeStepAsync(state, stepId, call, cancellationToken);
                    failure = stepFailure;

                    if (json is not null)
                    {
                        await DeclarativeRemediationHost.AnswerFunctionCallAsync(run, request.Request, call, json);
                    }

                    break;
                case RequestInfoEvent request when DeclarativeRemediationHost.IsApprovalRequest(request.Request):
                    var approved = await AskOperatorAsync(state, request.Request.RequestId, cancellationToken);
                    state.Capture(ApprovalStep, state.Record.Approval, note: null);
                    await DeclarativeRemediationHost.AnswerApprovalAsync(run, request.Request, approved);
                    break;
                case RequestInfoEvent unexpected:
                    throw new InvalidOperationException($"The YAML workflow asked for input on port '{unexpected.Request.PortInfo.PortId}', which this host does not answer.");
                case ExecutorFailedEvent failed when IsWithdrawal(failed.Data, cancellationToken):
                    throw new OperationCanceledException("The workflow run was withdrawn while a step was running.", failed.Data, cancellationToken);
                case ExecutorFailedEvent failed:
                    failure = DescribeFailure(StepOfExecutor(failed.ExecutorId), failed.Data);
                    state.FailStep(StepOfExecutor(failed.ExecutorId), failure, Now);
                    break;
                case WorkflowErrorEvent error:
                    failure ??= DescribeFailure(null, error.Data as Exception);
                    break;
            }

            // A failed step ends the run: nothing after it may run on a half-finished record.
            if (failure is not null)
            {
                break;
            }
        }

        // The outcome is the host's record of the complete step, never text the YAML produced.
        if (failure is not null)
        {
            state.Fail("Failed", failure, Now);
        }
        else if (state.Record.Outcome is { } outcome)
        {
            state.Complete(outcome);
        }
    }

    // A step that throws - or that the host refuses to run because a predecessor's result is
    // missing - fails its own row and the run; it is never answered, so the YAML cannot continue.
    private async Task<(string? Json, string? Failure)> InvokeStepAsync(RunState state, string stepId, FunctionCallContent call, CancellationToken cancellationToken)
    {
        try
        {
            var (result, json) = await DeclarativeRemediationHost.InvokeAsync(_steps, call.Name, state.Record, cancellationToken);
            state.Capture(stepId, result, IgnoredArguments(call.Arguments));
            return (json, null);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            var failure = DescribeFailure(stepId, exception);
            state.FailStep(stepId, failure, Now);
            return (null, failure);
        }
    }

    // The engines wrap a step's exception in their own; the step's own exception is the one that
    // says what happened.
    private static Exception? Unwrap(Exception? exception)
    {
        while (exception is TargetInvocationException or DeclarativeActionException && exception.InnerException is { } inner)
        {
            exception = inner;
        }

        return exception;
    }

    private static bool IsWithdrawal(Exception? exception, CancellationToken cancellationToken) =>
        cancellationToken.IsCancellationRequested || Unwrap(exception) is OperationCanceledException;

    // One wording for a failed step in both definitions.
    private static string DescribeFailure(string? stepId, Exception? exception)
    {
        exception = Unwrap(exception);

        return stepId is null
            ? $"The workflow failed: {exception?.Message ?? "the engine reported an error."}"
            : $"The workflow failed at {stepId}: {exception?.Message ?? "the step reported an error."}";
    }

    // The operator surface is the existing approval panel: the gate's request becomes a pending
    // approval with the same prompt, control point, capability and arguments as before, and the
    // answer is recorded by the host - bound to the revision the operator was shown - before the
    // run resumes. Cancellation (a stage downgrade, the run budget) withdraws the question.
    private async Task<bool> AskOperatorAsync(RunState state, string requestId, CancellationToken cancellationToken)
    {
        var plan = state.Record.Plan
            ?? throw new InvalidOperationException("The workflow asked for operator approval before policy decided; the host refuses to ask.");
        var (message, arguments) = RemediationSteps.DescribeApproval(plan);

        state.WaitStep(ApprovalStep, $"Waiting for the operator: restore {plan.Request.AssetId} at state revision {plan.ValidatedStateRevision}?", Now);

        var (_, decision) = _pendingApprovals.Create(
            message,
            state.CorrelationId,
            cancellationToken,
            OperationsAgentControlPoint.WorkflowGate,
            OperationsAgentToolNames.RestoreScheduledMode,
            arguments);
        var approved = await decision;

        state.Record.RecordApproval(requestId, plan.ValidatedStateRevision, approved);
        return approved;
    }

    private static string? IgnoredArguments(IDictionary<string, object?>? arguments) =>
        arguments is { Count: > 0 }
            ? $"Ignored the YAML's arguments ({string.Join(", ", arguments.Keys.Order(StringComparer.Ordinal))}): the host binds every step to this run's own record, and approval only to the operator's recorded answer."
            : null;

    // The runtime's synthetic executors carry their action's id as a prefix (execute_Resume,
    // approval_Capture); a failure inside one belongs to that step's row.
    private static string StepOfExecutor(string executorId) =>
        RemediationTopology.StepIds.FirstOrDefault(step =>
            executorId == step || executorId.StartsWith(step + "_", StringComparison.Ordinal)) ?? executorId;

    private DateTimeOffset Now => _timeProvider.GetUtcNow();

    private Workflow CreateRemediationWorkflow(RemediationRunRecord run)
    {
        var validate = new ValidateRequestExecutor(_steps, run);
        var policy = new EvaluatePolicyExecutor(_steps, run);
        var approval = RequestPort.Create<RemediationPlan, bool>("approval");
        var execute = new ExecuteRestoreExecutor(_steps, run);
        var verify = new VerifyStateExecutor(_steps, run);
        var workItem = new CreateWorkItemExecutor(_steps, run);
        var complete = new CompleteRunExecutor(_steps, run);

        return new WorkflowBuilder(validate)
            .WithName("restore-remediation")
            .AddEdge(validate, policy)
            .AddEdge<RemediationPlan>(policy, approval, plan => plan is { RequiresApproval: true })
            .AddEdge<RemediationPlan>(policy, execute, plan => plan is not { RequiresApproval: true })
            .AddEdge(approval, execute)
            .AddEdge(execute, verify)
            .AddEdge<RemediationVerification>(verify, workItem, found => found is { RequiresWorkItem: true })
            .AddEdge<RemediationVerification>(verify, complete, found => found is not { RequiresWorkItem: true })
            .AddEdge(workItem, complete)
            .WithOutputFrom(complete)
            .Build();
    }

    private sealed class RunState(
        string runId,
        RemediationRunRecord record,
        OperationsAgentWorkflowDefinitionSource source,
        RemediationTopology topology,
        RemediationYamlDefinition? yaml) : IDisposable
    {
        private readonly Lock _gate = new();
        private readonly RemediationRunView _view = new();
        private readonly Dictionary<string, (object? Result, string? Note)> _captured = new(StringComparer.Ordinal);
        private readonly CancellationTokenSource _cancellation = new();
        private bool _finished;
        private bool _commandExecuted;
        private bool _resolved;
        private string _status = "Running";
        private string _summary = "The workflow is running.";
        private string? _workItemId;

        public string RunId { get; } = runId;

        public RemediationRunRecord Record { get; } = record;

        public OperationsAgentWorkflowDefinitionSource Source { get; } = source;

        public RemediationYamlDefinition? Yaml { get; } = yaml;

        public string AssetId => Record.Request.AssetId;

        public string CorrelationId => Record.Request.CorrelationId;

        public CancellationToken CancellationToken => _cancellation.Token;

        public bool CancellationRequested => _cancellation.IsCancellationRequested;

        public bool IsFinished
        {
            get
            {
                lock (_gate)
                {
                    return _finished;
                }
            }
        }

        public string Status
        {
            get
            {
                lock (_gate)
                {
                    return _status;
                }
            }
        }

        public bool Cancel()
        {
            if (IsFinished || _cancellation.IsCancellationRequested)
            {
                return false;
            }

            _cancellation.Cancel();
            return true;
        }

        public void StartStep(string stepId, DateTimeOffset at)
        {
            lock (_gate)
            {
                _view.Start(stepId, at);
            }
        }

        public void WaitStep(string stepId, string detail, DateTimeOffset at)
        {
            lock (_gate)
            {
                _view.Wait(stepId, detail, at);
            }
        }

        public void FinishStep(string stepId, object? result, DateTimeOffset at, string? note = null)
        {
            var (status, detail) = RemediationStepStatus.Describe(stepId, result);

            lock (_gate)
            {
                _view.Finish(stepId, status, note is null ? detail : $"{detail} {note}", at);

                // A command that ran is a fact the run keeps even if the run later fails.
                _commandExecuted |= result is RemediationExecution { CommandExecuted: true };
            }
        }

        public void FailStep(string stepId, string? detail, DateTimeOffset at)
        {
            lock (_gate)
            {
                _view.Finish(stepId, RemediationStepStatus.Failed, detail, at);
            }
        }

        public void Capture(string stepId, object? result, string? note)
        {
            lock (_gate)
            {
                _captured[stepId] = (result, note);
            }
        }

        // A declarative action completes after its host function returned or the operator
        // answered; the row takes the status of what the host captured for it.
        public void FinishCapturedStep(string stepId, DateTimeOffset at)
        {
            (object? Result, string? Note) captured;

            lock (_gate)
            {
                if (!_captured.TryGetValue(stepId, out captured) || _view.StatusOf(stepId) is null)
                {
                    return;
                }
            }

            FinishStep(stepId, captured.Result, at, captured.Note);
        }

        public void Complete(RemediationOutcome outcome)
        {
            lock (_gate)
            {
                _finished = true;
                _commandExecuted |= outcome.CommandExecuted;
                _resolved = outcome.Resolved;
                _status = outcome.Status;
                _summary = outcome.Summary;
                _workItemId = outcome.WorkItemId;
            }
        }

        public void CompleteIfRunning(string status, string summary, DateTimeOffset at)
        {
            lock (_gate)
            {
                if (!_finished)
                {
                    _finished = true;
                    _status = status;
                    _summary = summary;
                    CloseOpenSteps(status, summary, at);
                }
            }
        }

        public void Fail(string status, string summary, DateTimeOffset at)
        {
            lock (_gate)
            {
                if (!_finished)
                {
                    // _commandExecuted is deliberately preserved: a run that failed after the
                    // command landed must not report that nothing happened.
                    _finished = true;
                    _resolved = false;
                    _status = status;
                    _summary = summary;
                    CloseOpenSteps(status, summary, at);
                }
            }
        }

        // A finished run has no step still running or waiting: a withdrawn gate is closed as
        // withdrawn - nothing executed - and a step a failure interrupted as failed.
        private void CloseOpenSteps(string runStatus, string summary, DateTimeOffset at)
        {
            var (status, detail) = runStatus switch
            {
                "Failed" => (RemediationStepStatus.Failed, summary),
                "Cancelled" => (RemediationStepStatus.Skipped, "Withdrawn: the run was cancelled before this step finished; nothing was executed."),
                _ => (RemediationStepStatus.Skipped, "The workflow ended before this step finished.")
            };

            _view.CloseOpen(status, detail, at);
        }

        public OperationsAgentWorkflowRunReport ToReport()
        {
            lock (_gate)
            {
                var steps = _view.Snapshot();

                return new OperationsAgentWorkflowRunReport(
                    RunId,
                    AssetId,
                    CorrelationId,
                    _finished,
                    // The host's record says whether the command landed the moment the step
                    // returned - even when the run was withdrawn before the engine reported it.
                    _commandExecuted || Record.Execution is { CommandExecuted: true },
                    _resolved,
                    _status,
                    _summary,
                    _workItemId,
                    steps,
                    Source,
                    topology.Traversed(steps));
            }
        }

        public void Dispose() => _cancellation.Dispose();
    }
}

// The checked form of one file content, kept so a definition poll does not rebuild unchanged bytes.
internal sealed record CheckedYaml(string Path, string? ContentHash, RemediationYamlDefinition? Definition, IReadOnlyList<string> Errors);

internal static partial class RemediationWorkflowLog
{
    [LoggerMessage(
        EventId = 2640,
        Level = LogLevel.Information,
        Message = "Remediation workflow run {RunId} started for asset {AssetId} with the {DefinitionMode} definition (sha {ContentHash}). CorrelationId: {CorrelationId}.")]
    internal static partial void RunStarted(ILogger logger, string runId, string assetId, OperationsAgentWorkflowDefinitionMode definitionMode, string contentHash, string correlationId);

    [LoggerMessage(
        EventId = 2641,
        Level = LogLevel.Information,
        Message = "Remediation workflow run {RunId} for asset {AssetId} completed with status {Status}. CorrelationId: {CorrelationId}.")]
    internal static partial void RunCompleted(ILogger logger, string runId, string assetId, string status, string correlationId);

    [LoggerMessage(
        EventId = 2642,
        Level = LogLevel.Warning,
        Message = "Remediation workflow run {RunId} for asset {AssetId} was cancelled. CorrelationId: {CorrelationId}.")]
    internal static partial void RunCancelled(ILogger logger, string runId, string assetId, string correlationId);

    [LoggerMessage(
        EventId = 2643,
        Level = LogLevel.Error,
        Message = "Remediation workflow run {RunId} for asset {AssetId} failed. CorrelationId: {CorrelationId}.")]
    internal static partial void RunFailed(ILogger logger, string runId, string assetId, string correlationId, Exception exception);

    [LoggerMessage(
        EventId = 2647,
        Level = LogLevel.Warning,
        Message = "Remediation run for asset {AssetId} was refused: {MaxConcurrentRuns} runs are already in flight.")]
    internal static partial void AdmissionRefused(ILogger logger, string assetId, int maxConcurrentRuns);

    [LoggerMessage(
        EventId = 2648,
        Level = LogLevel.Warning,
        Message = "Remediation run for asset {AssetId} was refused: the YAML definition {FilePath} (sha {ContentHash}) was rejected. {Reason} CorrelationId: {CorrelationId}.")]
    internal static partial void DefinitionRejected(ILogger logger, string assetId, string filePath, string contentHash, string reason, string correlationId);

    [LoggerMessage(
        EventId = 2644,
        Level = LogLevel.Warning,
        Message = "{CancelledCount} in-flight remediation workflow run(s) cancelled by a stage downgrade.")]
    internal static partial void RunsCancelled(ILogger logger, int cancelledCount);

    [LoggerMessage(
        EventId = 2645,
        Level = LogLevel.Information,
        Message = "Remediation workflow audit for asset {AssetId}: status {Status}, command executed {CommandExecuted}, work item {WorkItemId}. CorrelationId: {CorrelationId}.")]
    internal static partial void RunAudited(ILogger logger, string assetId, string status, bool commandExecuted, string workItemId, string correlationId);
}
