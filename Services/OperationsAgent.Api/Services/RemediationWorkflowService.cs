using System.Collections.Concurrent;
using System.Diagnostics;
using System.Reflection;
using System.Text.Json;
using Microsoft.Agents.AI.Workflows;
using Microsoft.Agents.AI.Workflows.Checkpointing;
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
/// file - selected at runtime, and with either of two durabilities - in memory, or checkpointed to
/// a file store so a run waiting for approval survives a restart. The host owns everything the
/// definitions must not: the run record, the operator's approval, the live step view, and the outcome.
/// </summary>
public sealed partial class RemediationWorkflowService : IAsyncDisposable
{
    private const int MaxRetainedRuns = 20;
    private const int MaxConcurrentRuns = 8;
    private const string ApprovalStep = DeclarativeRemediationHost.ApprovalStep;

    // The code-built graph's checkpoints carry the plan and the twin as JSON; the declarative
    // runtime serializes its own state with its own contract.
    private static readonly JsonSerializerOptions CodeCheckpointJson = CaesareaJsonDefaults.CreateSerializerOptions();

    private readonly RemediationSteps _steps;
    private readonly PendingApprovalStore _pendingApprovals;
    private readonly DemoStageGate _stageGate;
    private readonly WorkflowDefinitionSwitch _definitionSwitch;
    private readonly WorkflowDurabilitySwitch _durabilitySwitch;
    private readonly RemediationWorkflowFile _workflowFile;
    private readonly RemediationRunStore _runStore;
    private readonly RemediationWorkflowOptions _options;
    private readonly TimeProvider _timeProvider;
    private readonly ILoggerFactory _loggerFactory;
    private readonly ILogger<RemediationWorkflowService> _logger;
    private readonly ConcurrentDictionary<string, RemediationRunState> _runs = new(StringComparer.Ordinal);
    private readonly ConcurrentQueue<RemediationRunState> _awaitingResume = new();
    private readonly ConcurrentQueue<string> _runOrder = new();
    private readonly Lock _startGate = new();
    private readonly string _codeMermaid;
    private readonly RemediationTopology _codeTopology;
    private readonly Lock _yamlGate = new();
    private CheckedYaml? _lastCheckedYaml;
    private volatile bool _stopping;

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
    /// <param name="durabilitySwitch">The presenter's choice of durability for new runs.</param>
    /// <param name="workflowFile">Where the declarative YAML definition lives.</param>
    /// <param name="runStore">The file store checkpointed runs live in.</param>
    /// <param name="options">The run budget.</param>
    /// <param name="timeProvider">The time source for step timestamps and deadlines.</param>
    /// <param name="loggerFactory">The factory used for step and runtime loggers.</param>
    /// <param name="logger">The service logger.</param>
    public RemediationWorkflowService(
        IEnergyReadGateway readGateway,
        IEnergyCommandGateway commandGateway,
        IWorkItemGateway workItems,
        PendingApprovalStore pendingApprovals,
        DemoStageGate stageGate,
        WorkflowDefinitionSwitch definitionSwitch,
        WorkflowDurabilitySwitch durabilitySwitch,
        RemediationWorkflowFile workflowFile,
        RemediationRunStore runStore,
        RemediationWorkflowOptions options,
        TimeProvider timeProvider,
        ILoggerFactory loggerFactory,
        ILogger<RemediationWorkflowService> logger)
    {
        ArgumentNullException.ThrowIfNull(readGateway);
        ArgumentNullException.ThrowIfNull(commandGateway);
        ArgumentNullException.ThrowIfNull(workItems);
        _stageGate = stageGate ?? throw new ArgumentNullException(nameof(stageGate));
        _pendingApprovals = pendingApprovals ?? throw new ArgumentNullException(nameof(pendingApprovals));
        _definitionSwitch = definitionSwitch ?? throw new ArgumentNullException(nameof(definitionSwitch));
        _durabilitySwitch = durabilitySwitch ?? throw new ArgumentNullException(nameof(durabilitySwitch));
        _workflowFile = workflowFile ?? throw new ArgumentNullException(nameof(workflowFile));
        _runStore = runStore ?? throw new ArgumentNullException(nameof(runStore));
        _options = options ?? throw new ArgumentNullException(nameof(options));
        _timeProvider = timeProvider ?? throw new ArgumentNullException(nameof(timeProvider));
        _loggerFactory = loggerFactory ?? throw new ArgumentNullException(nameof(loggerFactory));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _steps = new RemediationSteps(readGateway, commandGateway, workItems, stageGate, loggerFactory.CreateLogger<RemediationSteps>());

        var inspection = CreateRemediationWorkflow(new RemediationRunRecord(new RemediationRequest("inspection", "inspection")));
        _codeMermaid = WorkflowVisualizer.ToMermaidString(inspection);
        _codeTopology = RemediationTopology.FromWorkflow(inspection);
        ServiceStartedAt = timeProvider.GetUtcNow();

        // Checkpointed runs from an earlier process are known from the first request on, so a
        // Command Center still following one never sees it vanish while it waits to be resumed.
        LoadPersistedRuns();
    }

    /// <summary>
    /// Gets when this service instance started.
    /// </summary>
    public DateTimeOffset ServiceStartedAt { get; }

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
                ReadYamlForDisplay(),
                Durability: _durabilitySwitch.Current,
                ServiceStartedAt: ServiceStartedAt);
        }

        try
        {
            var yaml = LoadYaml();
            return new OperationsAgentWorkflowDefinition(
                yaml.Source, yaml.Topology.ToMermaid(), yaml.Topology.Edges, yaml.Content, yaml.EngineMermaid,
                Durability: _durabilitySwitch.Current, ServiceStartedAt: ServiceStartedAt);
        }
        catch (RemediationDefinitionException rejected)
        {
            return new OperationsAgentWorkflowDefinition(rejected.Definition, string.Empty, [], rejected.Content, Error: rejected.Message,
                Durability: _durabilitySwitch.Current, ServiceStartedAt: ServiceStartedAt);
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

        // Read once: the run keeps the definition and the durability it started with, whatever the
        // switches say later.
        var mode = _definitionSwitch.Current;
        var durability = _durabilitySwitch.Current;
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

            return new RemediationStartResult(RemediationStartOutcome.Started, StartRunCore(assetId, correlationId, yaml, durability));
        }
    }

    private OperationsAgentWorkflowRunReport StartRunCore(
        string assetId, string correlationId, RemediationYamlDefinition? yaml, OperationsAgentWorkflowDurabilityMode durability)
    {
        var runId = Guid.NewGuid().ToString("N");
        var startedAt = Now;
        var checkpointed = durability == OperationsAgentWorkflowDurabilityMode.Checkpointed;
        var state = new RemediationRunState(
            runId,
            new RemediationRunRecord(new RemediationRequest(assetId, correlationId)),
            yaml?.Source ?? new OperationsAgentWorkflowDefinitionSource(OperationsAgentWorkflowDefinitionMode.Code),
            yaml?.Topology ?? _codeTopology,
            yaml,
            durability,
            startedAt,
            // An absolute deadline, stored with the run, so a resumed run keeps the one it had.
            // With a debugger attached the presenter may be single-stepping the graph, so a run
            // started then has none.
            Debugger.IsAttached ? null : startedAt + _options.RunBudget,
            checkpointed ? _runStore : null);
        _runs[runId] = state;
        _runOrder.Enqueue(runId);
        PruneRuns();
        RemediationWorkflowLog.RunStarted(_logger, runId, assetId, state.Source.Mode, state.Source.ContentHash ?? "n/a", durability, correlationId);

        try
        {
            // The record comes first: every checkpoint the engine writes belongs to a run the
            // host already knows about.
            state.PersistStart();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            state.Fail("Failed", $"The run could not be recorded in the local checkpoint store: {Redact(exception.Message)} Nothing ran.", Now);
            RemediationWorkflowLog.RunFailed(_logger, runId, assetId, correlationId, exception);
            return state.ToReport();
        }

        Launch(state);
        return state.ToReport();
    }

    private void Launch(RemediationRunState state) =>
        state.Execution = Task.Run(async () =>
        {
            await RunCoreAsync(state);
            // The finished run becomes evictable; sweeping here keeps the tail bounded even when
            // no new run is started for a while.
            PruneRuns();
        }, CancellationToken.None);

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
        var cancelled = 0;

        lock (_startGate)
        {
            foreach (var state in _runs.Values.Where(state => state.Cancel()))
            {
                cancelled++;

                // A run restored from disk and not yet resumed has nothing running to observe the
                // cancellation; it is withdrawn here, exactly as a running one would be.
                if (state.Execution is null)
                {
                    state.Withdraw("Withdrawn: the demo stage moved back before the run was resumed; nothing was executed.", Now);
                }
            }
        }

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
        // A stopping service retires nothing: a run it abandoned must stay on disk to be resumed.
        if (_stopping)
        {
            return;
        }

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
                if (removed.Durability == OperationsAgentWorkflowDurabilityMode.Checkpointed)
                {
                    _runStore.Delete(removed.RunId);
                }

                removed.Dispose();
            }
        }
    }

    private async Task RunCoreAsync(RemediationRunState state)
    {
        // The budget is the run's absolute deadline, so a run resumed after a restart keeps the
        // time it had left rather than starting a fresh five minutes.
        using var deadlineSource = state.Deadline is { } deadline
            ? new CancellationTokenSource(Max(deadline - Now, TimeSpan.Zero), _timeProvider)
            : new CancellationTokenSource();
        using var timeoutSource = CancellationTokenSource.CreateLinkedTokenSource(state.CancellationToken, deadlineSource.Token);
        var token = timeoutSource.Token;
        FileSystemJsonCheckpointStore? checkpointStore = null;

        try
        {
            CheckpointManager? checkpoints = null;

            if (state.Durability == OperationsAgentWorkflowDurabilityMode.Checkpointed)
            {
                // One file store per run: the framework writes a checkpoint at every superstep.
                checkpointStore = OpenCheckpoints(state);
                checkpoints = CheckpointManager.CreateJson(checkpointStore, state.Yaml is null ? CodeCheckpointJson : null);
                state.ResumeFrom = state.AwaitingResumedGate ? await FindGateCheckpointAsync(state, checkpoints, token) : null;
            }

            #region WORKFLOW
            DemoBreakpoints.Pause(DemoSnippets.Workflow);

            if (state.Yaml is null)
            {
                // The remediation graph, exactly as the deck draws it: validate, decide by policy,
                // gate on a human when an override would be cleared, execute, verify against
                // reality, raise a maintenance work item when the correction did not hold, complete.
                var workflow = CreateRemediationWorkflow(state.Record);

                await using var run = await OpenRunAsync(workflow, state.Record.Request, state, checkpoints, token);
                await FollowCodeRunAsync(state, run, token);
            }
            else
            {
                // The same remediation declared in YAML, built from the very bytes that were
                // hashed and checked when the run started. Its steps call the same step library.
                var workflow = state.Yaml.Build(_loggerFactory);

                await using var run = await OpenRunAsync(workflow, state.AssetId, state, checkpoints, token);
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
        catch (RemediationResumeException refused)
        {
            // Fail closed: a run that cannot be resumed exactly where it parked is reported, never executed.
            state.Unresolve($"Not resumed after the restart: {refused.Message} Nothing was executed.", Now);
            RemediationWorkflowLog.RunNotResumed(_logger, state.RunId, state.AssetId, refused.Message, state.CorrelationId);
        }
        catch (OperationCanceledException)
        {
            state.Fail("Cancelled", "The workflow run was cancelled - the approval wait timed out, the approval was withdrawn, or the demo stage moved back.", Now);
            RemediationWorkflowLog.RunCancelled(_logger, state.RunId, state.AssetId, state.CorrelationId);
        }
        catch (Exception exception) when (state.AwaitingResumedGate)
        {
            // Whatever breaks before a resumed run has re-raised its gate is a checkpoint that
            // could not be restored - the engine may fail lazily, on the first read of the stream.
            var reason = $"its checkpoint could not be restored ({Redact(Unwrap(exception)?.Message)}).";
            state.Unresolve($"Not resumed after the restart: {reason} Nothing was executed.", Now);
            RemediationWorkflowLog.RunNotResumed(_logger, state.RunId, state.AssetId, reason, state.CorrelationId);
        }
        catch (Exception exception)
        {
            state.Fail("Failed", DescribeFailure(null, exception), Now);
            RemediationWorkflowLog.RunFailed(_logger, state.RunId, state.AssetId, state.CorrelationId, exception);
        }
        finally
        {
            checkpointStore?.Dispose();
        }
    }

    // In memory the run lives in this process only. Checkpointed, the framework writes every
    // superstep to the run's file store - and a run resumed after a restart continues from the
    // checkpoint its gate was parked at, with the same pending request.
    private async ValueTask<StreamingRun> OpenRunAsync<TInput>(
        Workflow workflow, TInput input, RemediationRunState state, CheckpointManager? checkpoints, CancellationToken cancellationToken)
        where TInput : notnull
    {
        if (checkpoints is null)
        {
            return await InProcessExecution.RunStreamingAsync(workflow, input, state.RunId, cancellationToken);
        }

        if (state.ResumeFrom is not { } checkpoint)
        {
            return await InProcessExecution.RunStreamingAsync(workflow, input, checkpoints, state.RunId, cancellationToken);
        }

        try
        {
            return await InProcessExecution.ResumeStreamingAsync(workflow, checkpoint, checkpoints, cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            throw new RemediationResumeException($"its checkpoint {ShortId(checkpoint.CheckpointId)} could not be restored ({Redact(exception.Message)}).", exception);
        }
    }

    // The engine re-raised exactly the gate the record names: only now is the run resumed, and
    // only now does it say so. A run that fails before this point never shows a resume marker.
    private void ReestablishResumedGate(RemediationRunState state)
    {
        state.AwaitingResumedGate = false;
        var checkpointId = state.ParkedGate!.CheckpointId;
        state.MarkResumed(new OperationsAgentWorkflowResume(checkpointId, Now, CurrentYamlHash(state)));
        RemediationWorkflowLog.RunResumed(_logger, state.RunId, state.AssetId, checkpointId, state.ParkedGate.RequestId, state.CorrelationId);
    }

    // The store's location is a path under the presenter's profile; it belongs in a debug log,
    // never in a summary the Command Center shows.
    private string Redact(string? message) =>
        (message ?? "no detail").Replace(_runStore.RootDirectory, "the local checkpoint store", StringComparison.OrdinalIgnoreCase);

    private FileSystemJsonCheckpointStore OpenCheckpoints(RemediationRunState state)
    {
        try
        {
            return _runStore.OpenCheckpoints(state.RunId);
        }
        catch (Exception exception) when (state.AwaitingResumedGate && exception is InvalidOperationException or IOException or UnauthorizedAccessException)
        {
            throw new RemediationResumeException($"its checkpoint store could not be read ({Redact(exception.Message)}).", exception);
        }
    }

    // A record that says "waiting" names the checkpoint its gate parked at; the latest checkpoint
    // on disk must be exactly that one. Anything else - none at all, or a later one - means the
    // engine's state and the host's record disagree, and a run is never continued on a guess.
    private async Task<CheckpointInfo> FindGateCheckpointAsync(
        RemediationRunState state, CheckpointManager checkpoints, CancellationToken cancellationToken)
    {
        var gate = state.ParkedGate ?? throw new RemediationResumeException("its record names no approval gate.");
        CheckpointInfo? latest;

        try
        {
            latest = await checkpoints.GetLatestCheckpointAsync(state.RunId, cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            throw new RemediationResumeException($"its checkpoint index could not be read ({Redact(exception.Message)}).", exception);
        }

        return latest switch
        {
            null => throw new RemediationResumeException("no checkpoint was found for it."),
            _ when latest.CheckpointId != gate.CheckpointId => throw new RemediationResumeException(
                $"its latest checkpoint {ShortId(latest.CheckpointId)} is not the one its gate parked at ({ShortId(gate.CheckpointId)})."),
            _ => latest
        };
    }

    // The code-built graph reports its own nodes as executors. The approval port reports its
    // request and its response as executor events too; the gate's row is driven by the request
    // (Waiting) and the operator's answer instead, so it appears once. The operator is asked once
    // the superstep that raised the request has completed - for a checkpointed run, that is when
    // the gate's checkpoint is on disk.
    private async Task FollowCodeRunAsync(RemediationRunState state, StreamingRun run, CancellationToken cancellationToken)
    {
        string? failure = null;
        ExternalRequest? raisedGate = null;

        await foreach (var workflowEvent in run.WatchStreamAsync(cancellationToken))
        {
            GuardResume(state, workflowEvent, request => request.PortInfo.PortId == ApprovalStep);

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
                case RequestInfoEvent request when request.Request.PortInfo.PortId == ApprovalStep && state.AwaitingResumedGate:
                    // The resumed gate: its checkpoint is the one the run was restored from.
                    ReestablishResumedGate(state);
                    await AnswerCodeGateAsync(state, run, request.Request, state.ParkedGate!.CheckpointId, cancellationToken);
                    break;
                case RequestInfoEvent request when request.Request.PortInfo.PortId == ApprovalStep:
                    raisedGate = request.Request;
                    break;
                case RequestInfoEvent unexpected:
                    throw new InvalidOperationException($"The workflow asked for input on port '{unexpected.Request.PortInfo.PortId}', which this host does not answer.");
                case SuperStepCompletedEvent completed:
                    var checkpointId = NoteCheckpoint(state, completed);

                    if (raisedGate is { } gate)
                    {
                        raisedGate = null;
                        await AnswerCodeGateAsync(state, run, gate, checkpointId, cancellationToken);
                    }

                    break;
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

    private async Task AnswerCodeGateAsync(
        RemediationRunState state, StreamingRun run, ExternalRequest request, string? checkpointId, CancellationToken cancellationToken)
    {
        var approved = await AskOperatorAsync(state, request.RequestId, checkpointId, cancellationToken);
        state.FinishStep(ApprovalStep, state.Record.Approval, Now);
        await run.SendResponseAsync(request.CreateResponse(approved));
    }

    // The YAML runtime reports its actions by id; only the seven logical steps become rows. Each
    // host function call is answered by running the bound step against the run record, and the
    // row takes its status from that captured result when the action completes.
    private async Task FollowYamlRunAsync(RemediationRunState state, StreamingRun run, CancellationToken cancellationToken)
    {
        string? failure = null;
        ExternalRequest? raisedGate = null;

        await foreach (var workflowEvent in run.WatchStreamAsync(cancellationToken))
        {
            GuardResume(state, workflowEvent, DeclarativeRemediationHost.IsApprovalRequest);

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
                case RequestInfoEvent request when DeclarativeRemediationHost.IsApprovalRequest(request.Request) && state.AwaitingResumedGate:
                    // The resumed gate: its checkpoint is the one the run was restored from.
                    ReestablishResumedGate(state);
                    await AnswerYamlGateAsync(state, run, request.Request, state.ParkedGate!.CheckpointId, cancellationToken);
                    break;
                case RequestInfoEvent request when DeclarativeRemediationHost.IsApprovalRequest(request.Request):
                    raisedGate = request.Request;
                    break;
                case RequestInfoEvent unexpected:
                    throw new InvalidOperationException($"The YAML workflow asked for input on port '{unexpected.Request.PortInfo.PortId}', which this host does not answer.");
                case SuperStepCompletedEvent completed:
                    var checkpointId = NoteCheckpoint(state, completed);

                    if (raisedGate is { } gate)
                    {
                        raisedGate = null;
                        await AnswerYamlGateAsync(state, run, gate, checkpointId, cancellationToken);
                    }

                    break;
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

    private async Task AnswerYamlGateAsync(
        RemediationRunState state, StreamingRun run, ExternalRequest request, string? checkpointId, CancellationToken cancellationToken)
    {
        var approved = await AskOperatorAsync(state, request.RequestId, checkpointId, cancellationToken);
        state.Capture(ApprovalStep, state.Record.Approval, note: null);
        await DeclarativeRemediationHost.AnswerApprovalAsync(run, request, approved);
    }

    // A resumed run must first re-raise the gate it parked at, with the request id its record
    // names. Anything else from the engine before that means the checkpoint was not the gate's,
    // and nothing may continue from it.
    private static void GuardResume(RemediationRunState state, WorkflowEvent workflowEvent, Func<ExternalRequest, bool> isGate)
    {
        if (!state.AwaitingResumedGate)
        {
            return;
        }

        var expected = state.ParkedGate?.RequestId ?? "none";
        var unexpected = workflowEvent switch
        {
            RequestInfoEvent request when isGate(request.Request) && request.Request.RequestId == expected => null,
            RequestInfoEvent request when isGate(request.Request) => $"its gate raised request {ShortId(request.Request.RequestId)}, not the recorded {ShortId(expected)}",
            RequestInfoEvent request => $"it asked for input on '{request.Request.PortInfo.PortId}' instead of re-raising its approval gate",
            ExecutorInvokedEvent invoked => $"it started '{invoked.ExecutorId}' instead of re-raising its approval gate",
            WorkflowOutputEvent => "it produced an output instead of re-raising its approval gate",
            _ => null
        };

        if (unexpected is not null)
        {
            throw new RemediationResumeException($"the checkpoint did not resume at the recorded gate: {unexpected}.");
        }
    }

    // Every superstep of a checkpointed run is written to its file store; the id is what the
    // record names when the run parks at its gate.
    private string? NoteCheckpoint(RemediationRunState state, SuperStepCompletedEvent completed)
    {
        if (completed.CompletionInfo?.Checkpoint is not { } checkpoint)
        {
            return null;
        }

        RemediationWorkflowLog.CheckpointWritten(_logger, state.RunId, checkpoint.CheckpointId, completed.StepNumber, state.CorrelationId);
        return checkpoint.CheckpointId;
    }

    // A step that throws - or that the host refuses to run because a predecessor's result is
    // missing - fails its own row and the run; it is never answered, so the YAML cannot continue.
    private async Task<(string? Json, string? Failure)> InvokeStepAsync(RemediationRunState state, string stepId, FunctionCallContent call, CancellationToken cancellationToken)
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
    // run resumes. Cancellation (a stage downgrade, the run budget) withdraws the question. A gate
    // resumed after a restart asks the same question again, under the same approval id.
    private async Task<bool> AskOperatorAsync(RemediationRunState state, string requestId, string? checkpointId, CancellationToken cancellationToken)
    {
        var plan = state.Record.Plan
            ?? throw new InvalidOperationException("The workflow asked for operator approval before policy decided; the host refuses to ask.");

        if (state.Durability == OperationsAgentWorkflowDurabilityMode.Checkpointed && checkpointId is null)
        {
            throw new InvalidOperationException("The approval gate was raised without a checkpoint; a checkpointed run does not ask a question it could not resume.");
        }

        var gate = state.ParkedGate is { } parked && parked.RequestId == requestId
            ? parked
            : CreateGate(plan, requestId, checkpointId);

        // The record trails the engine here: it is written after the checkpoint that holds the
        // pending request, and before the operator is asked.
        state.Park(gate, $"Waiting for the operator: restore {plan.Request.AssetId} at state revision {plan.ValidatedStateRevision}?", Now);

        if (state.Durability == OperationsAgentWorkflowDurabilityMode.Checkpointed)
        {
            RemediationWorkflowLog.RunParked(_logger, state.RunId, state.AssetId, gate.CheckpointId, requestId, state.CorrelationId);
        }

        var (_, decision) = _pendingApprovals.Create(
            gate.Message,
            state.CorrelationId,
            cancellationToken,
            OperationsAgentControlPoint.WorkflowGate,
            OperationsAgentToolNames.RestoreScheduledMode,
            gate.Arguments,
            gate.ApprovalId,
            gate.RequestedAt);
        var approved = await decision;

        state.Record.RecordApproval(requestId, plan.ValidatedStateRevision, approved);

        // The record leads here: the answer is on disk before the run hears it - or the run does
        // not hear it at all. A crash between the two leaves an answer with no run behind it,
        // which a restarted service reports and never executes.
        if (!state.RecordDecision())
        {
            throw new OperationCanceledException("The service is stopping; the operator's answer was not recorded, so it is not delivered.");
        }

        if (state.Durability == OperationsAgentWorkflowDurabilityMode.Checkpointed)
        {
            RemediationWorkflowLog.DecisionRecorded(_logger, state.RunId, approved, plan.ValidatedStateRevision, state.CorrelationId);
        }

        return approved;

        RemediationGateRecord CreateGate(RemediationPlan forPlan, string forRequest, string? atCheckpoint)
        {
            var (message, arguments) = RemediationSteps.DescribeApproval(forPlan);
            return new RemediationGateRecord(forRequest, Guid.NewGuid().ToString("N"), message, arguments, Now, atCheckpoint ?? string.Empty);
        }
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

    private static TimeSpan Max(TimeSpan left, TimeSpan right) => left > right ? left : right;

    private static string ShortId(string id) => id.Length > 8 ? id[..8] : id;

    // A resumed YAML run keeps its snapshot; the file's current hash says whether it changed.
    private string? CurrentYamlHash(RemediationRunState state)
    {
        if (state.Yaml is null || _workflowFile.Path is not { } path)
        {
            return null;
        }

        try
        {
            return RemediationWorkflowYaml.Read(path, _timeProvider).Source.ContentHash;
        }
        catch (RemediationDefinitionException)
        {
            return null;
        }
    }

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
}

// The checked form of one file content, kept so a definition poll does not rebuild unchanged bytes.
internal sealed record CheckedYaml(string Path, string? ContentHash, RemediationYamlDefinition? Definition, IReadOnlyList<string> Errors);

internal static partial class RemediationWorkflowLog
{
    [LoggerMessage(
        EventId = 2640,
        Level = LogLevel.Information,
        Message = "Remediation workflow run {RunId} started for asset {AssetId} with the {DefinitionMode} definition (sha {ContentHash}), durability {Durability}. CorrelationId: {CorrelationId}.")]
    internal static partial void RunStarted(ILogger logger, string runId, string assetId, OperationsAgentWorkflowDefinitionMode definitionMode, string contentHash, OperationsAgentWorkflowDurabilityMode durability, string correlationId);

    [LoggerMessage(
        EventId = 2680,
        Level = LogLevel.Debug,
        Message = "Remediation workflow run {RunId} wrote checkpoint {CheckpointId} at superstep {StepNumber}. CorrelationId: {CorrelationId}.")]
    internal static partial void CheckpointWritten(ILogger logger, string runId, string checkpointId, int stepNumber, string correlationId);

    [LoggerMessage(
        EventId = 2681,
        Level = LogLevel.Information,
        Message = "Remediation workflow run {RunId} for asset {AssetId} is parked at its approval gate: checkpoint {CheckpointId} holds request {RequestId}, and the run record is written. CorrelationId: {CorrelationId}.")]
    internal static partial void RunParked(ILogger logger, string runId, string assetId, string checkpointId, string requestId, string correlationId);

    [LoggerMessage(
        EventId = 2682,
        Level = LogLevel.Information,
        Message = "Remediation workflow run {RunId} recorded the operator's answer (approved {Approved}, state revision {StateRevision}) before the run continues. CorrelationId: {CorrelationId}.")]
    internal static partial void DecisionRecorded(ILogger logger, string runId, bool approved, long stateRevision, string correlationId);

    [LoggerMessage(
        EventId = 2683,
        Level = LogLevel.Information,
        Message = "Remediation workflow run {RunId} for asset {AssetId} resumed after a restart from checkpoint {CheckpointId}; request {RequestId} is waiting for the operator again. CorrelationId: {CorrelationId}.")]
    internal static partial void RunResumed(ILogger logger, string runId, string assetId, string checkpointId, string requestId, string correlationId);

    [LoggerMessage(
        EventId = 2684,
        Level = LogLevel.Warning,
        Message = "Remediation workflow run {RunId} for asset {AssetId} was not resumed: its approval window closed at {Deadline} while the service was down. It is withdrawn; nothing was executed. CorrelationId: {CorrelationId}.")]
    internal static partial void RunExpiredOnResume(ILogger logger, string runId, string assetId, DateTimeOffset deadline, string correlationId);

    [LoggerMessage(
        EventId = 2685,
        Level = LogLevel.Warning,
        Message = "Remediation workflow run {RunId} for asset {AssetId} was not resumed: {Reason} It is reported as Unresolved; nothing was executed. CorrelationId: {CorrelationId}.")]
    internal static partial void RunNotResumed(ILogger logger, string runId, string assetId, string reason, string correlationId);

    [LoggerMessage(
        EventId = 2686,
        Level = LogLevel.Information,
        Message = "Found {RunCount} checkpointed remediation run(s) in the local checkpoint store; {WaitingCount} waiting at their approval gate will be resumed.")]
    internal static partial void PersistedRunsFound(ILogger logger, int runCount, int waitingCount);

    [LoggerMessage(
        EventId = 2689,
        Level = LogLevel.Debug,
        Message = "The local checkpoint store is {Directory}.")]
    internal static partial void CheckpointStoreLocation(ILogger logger, string directory);

    [LoggerMessage(
        EventId = 2690,
        Level = LogLevel.Warning,
        Message = "The local checkpoint store is not available to this process: {Reason} Checkpointed runs from it are not loaded, and new checkpointed runs are refused.")]
    internal static partial void CheckpointStoreUnavailable(ILogger logger, string reason);

    [LoggerMessage(
        EventId = 2687,
        Level = LogLevel.Warning,
        Message = "Remediation workflow run {RunId} for asset {AssetId} was withdrawn instead of resumed: {Reason} CorrelationId: {CorrelationId}.")]
    internal static partial void RunWithdrawnOnResume(ILogger logger, string runId, string assetId, string reason, string correlationId);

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
