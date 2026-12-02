using Microsoft.Agents.AI.Workflows;

namespace OperationsAgent.Api.Services;

/// <summary>
/// The host's live state for one remediation run: the step record, the run view, the outcome, and
/// - for a checkpointed run - the durable record written beside the framework's checkpoints. Every
/// change the run view shows goes through here, so a checkpointed run's record is always the view
/// the operator last saw.
/// </summary>
internal sealed class RemediationRunState : IDisposable
{
    private readonly Lock _gate = new();
    private readonly RemediationRunView _view;
    private readonly Dictionary<string, (object? Result, string? Note)> _captured = new(StringComparer.Ordinal);
    private readonly CancellationTokenSource _cancellation = new();
    private readonly RemediationTopology _topology;
    private readonly RemediationRunStore? _store;
    private bool _finished;
    private bool _commandExecuted;
    private bool _resolved;
    private string _status = "Running";
    private string _summary = "The workflow is running.";
    private string? _workItemId;
    private RemediationRunPhase _phase = RemediationRunPhase.Running;
    private RemediationGateRecord? _parkedGate;
    private RemediationApproval? _recordedDecision;
    private OperationsAgentWorkflowResume? _resume;

    /// <summary>
    /// Initializes a new instance of the <see cref="RemediationRunState"/> class.
    /// </summary>
    /// <param name="runId">The run identifier, which is also the checkpoint session id.</param>
    /// <param name="record">The step record the steps read and write.</param>
    /// <param name="source">The definition the run executes.</param>
    /// <param name="topology">The definition's logical topology, for the traversed path.</param>
    /// <param name="yaml">The YAML definition, for a YAML run.</param>
    /// <param name="durability">Where the run keeps its state.</param>
    /// <param name="startedAt">When the run started.</param>
    /// <param name="deadline">The run's absolute deadline, if it has one.</param>
    /// <param name="store">The durable store, for a checkpointed run.</param>
    /// <param name="steps">The rows to start from, for a run restored from its record.</param>
    public RemediationRunState(
        string runId,
        RemediationRunRecord record,
        OperationsAgentWorkflowDefinitionSource source,
        RemediationTopology topology,
        RemediationYamlDefinition? yaml,
        OperationsAgentWorkflowDurabilityMode durability,
        DateTimeOffset startedAt,
        DateTimeOffset? deadline,
        RemediationRunStore? store,
        IEnumerable<OperationsAgentWorkflowStep>? steps = null)
    {
        RunId = runId;
        Record = record;
        Source = source;
        _topology = topology;
        Yaml = yaml;
        Durability = durability;
        StartedAt = startedAt;
        Deadline = deadline;
        _store = store;
        _view = new RemediationRunView(steps);
    }

    public string RunId { get; }

    public RemediationRunRecord Record { get; }

    public OperationsAgentWorkflowDefinitionSource Source { get; }

    public RemediationYamlDefinition? Yaml { get; }

    public OperationsAgentWorkflowDurabilityMode Durability { get; }

    public DateTimeOffset StartedAt { get; }

    public DateTimeOffset? Deadline { get; }

    public string AssetId => Record.Request.AssetId;

    public string CorrelationId => Record.Request.CorrelationId;

    public CancellationToken CancellationToken => _cancellation.Token;

    public bool CancellationRequested => _cancellation.IsCancellationRequested;

    /// <summary>Gets or sets the checkpoint a restarted service resumes this run from.</summary>
    public CheckpointInfo? ResumeFrom { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether a resumed run has not yet re-raised its recorded
    /// gate. Until it has, any other engine activity means the checkpoint was not the gate's.
    /// </summary>
    public bool AwaitingResumedGate { get; set; }

    /// <summary>Gets or sets the task executing the run, awaited when the service stops.</summary>
    public Task? Execution { get; set; }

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

    /// <summary>Gets the question the run parked at its gate, if it did.</summary>
    public RemediationGateRecord? ParkedGate
    {
        get
        {
            lock (_gate)
            {
                return _parkedGate;
            }
        }
    }

    /// <summary>
    /// Restores a run from its durable record, for display or for a resume. The operator's
    /// recorded answer is kept as history only: it is never loaded into the step record, so no
    /// answer on disk can authorize the execute step of a restarted run.
    /// </summary>
    /// <param name="durable">The record found on disk.</param>
    /// <param name="topology">The definition's logical topology.</param>
    /// <param name="yaml">The YAML definition rebuilt from the recorded snapshot, for a YAML run.</param>
    /// <param name="store">The durable store the record came from.</param>
    /// <returns>The restored run.</returns>
    public static RemediationRunState Restore(
        DurableRemediationRun durable, RemediationTopology topology, RemediationYamlDefinition? yaml, RemediationRunStore store)
    {
        var record = new RemediationRunRecord(new RemediationRequest(durable.AssetId, durable.CorrelationId))
        {
            Assessment = durable.Assessment,
            Plan = durable.Plan
        };
        var state = new RemediationRunState(
            durable.RunId, record, durable.Definition, topology, yaml, OperationsAgentWorkflowDurabilityMode.Checkpointed,
            durable.StartedAt, durable.Deadline, store, durable.Steps);

        state._phase = durable.Phase;
        state._parkedGate = durable.Gate;
        state._recordedDecision = durable.Decision;
        state._commandExecuted = durable.CommandExecuted;
        state._resume = durable.Resume;

        if (durable.Outcome is { } outcome)
        {
            state._finished = true;
            state._status = outcome.Status;
            state._summary = outcome.Summary;
            state._resolved = outcome.Resolved;
            state._workItemId = outcome.WorkItemId;
        }

        return state;
    }

    /// <summary>
    /// Creates the report for a run folder whose record could not be read: it is shown as
    /// Unresolved with the reason, and it is never executed.
    /// </summary>
    /// <param name="runId">The run identifier the folder is named after.</param>
    /// <param name="topology">A topology for the (empty) path.</param>
    /// <param name="problem">Why the record could not be read.</param>
    /// <returns>The finished, unresolved run.</returns>
    public static RemediationRunState Unreadable(string runId, RemediationTopology topology, string problem)
    {
        var state = new RemediationRunState(
            runId,
            new RemediationRunRecord(new RemediationRequest("(unreadable)", "(unreadable)")),
            new OperationsAgentWorkflowDefinitionSource(OperationsAgentWorkflowDefinitionMode.Code),
            topology,
            yaml: null,
            OperationsAgentWorkflowDurabilityMode.Checkpointed,
            DateTimeOffset.MinValue,
            deadline: null,
            store: null);

        state._finished = true;
        state._status = "Unresolved";
        state._summary = $"Not resumed after the restart: {problem} Nothing was executed.";
        return state;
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

    /// <summary>
    /// Writes the run's first record, before the engine starts: every checkpoint the engine later
    /// writes belongs to a run the host already knows. Throws when the record cannot be written.
    /// </summary>
    public void PersistStart()
    {
        lock (_gate)
        {
            PersistOrThrow();
        }
    }

    public void StartStep(string stepId, DateTimeOffset at)
    {
        lock (_gate)
        {
            _view.Start(stepId, at);
            TryPersist();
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
            TryPersist();
        }
    }

    public void FailStep(string stepId, string? detail, DateTimeOffset at)
    {
        lock (_gate)
        {
            _view.Finish(stepId, RemediationStepStatus.Failed, detail, at);
            TryPersist();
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

    /// <summary>
    /// Parks the run at its gate. For a checkpointed run the record is written now - after the
    /// checkpoint that holds the engine's pending request, before the operator is asked - so a
    /// record that says "waiting" always names a gate checkpoint that is already on disk.
    /// </summary>
    /// <param name="gate">The gate's question and checkpoint.</param>
    /// <param name="detail">The row detail the gate shows while it waits.</param>
    /// <param name="at">When the run parked.</param>
    public void Park(RemediationGateRecord gate, string detail, DateTimeOffset at)
    {
        lock (_gate)
        {
            _parkedGate = gate;
            _phase = RemediationRunPhase.Waiting;
            _view.Wait(DeclarativeRemediationHost.ApprovalStep, detail, at);
            PersistOrThrow();
        }
    }

    /// <summary>
    /// Records that the operator answered, before the answer enters the run: the run may pass its
    /// gate only once the record says it was answered, so a crash can never leave a run past the
    /// gate with no recorded answer.
    /// </summary>
    /// <returns><see langword="false"/> when the store was closed (the service is stopping); the answer must not be delivered.</returns>
    public bool RecordDecision()
    {
        lock (_gate)
        {
            _phase = RemediationRunPhase.Decided;
            _recordedDecision = Record.Approval;
            return PersistOrThrow();
        }
    }

    /// <summary>
    /// Marks the run as resumed after a restart and records the marker.
    /// </summary>
    /// <param name="resume">The resume marker.</param>
    public void MarkResumed(OperationsAgentWorkflowResume resume)
    {
        lock (_gate)
        {
            _resume = resume;
            PersistOrThrow();
        }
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
            TryPersist();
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
                TryPersist();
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
                TryPersist();
            }
        }
    }

    /// <summary>
    /// Ends the run as withdrawn - nothing executed - with one detail on every row still open.
    /// </summary>
    /// <param name="detail">Why the run was withdrawn, as the open rows show it.</param>
    /// <param name="at">When the run was withdrawn.</param>
    public void Withdraw(string detail, DateTimeOffset at)
    {
        lock (_gate)
        {
            if (!_finished)
            {
                _finished = true;
                _resolved = false;
                _status = "Cancelled";
                _summary = detail;
                _view.CloseOpen(RemediationStepStatus.Skipped, detail, at);
                TryPersist();
            }
        }
    }

    /// <summary>
    /// Ends the run as unresolved - it was not resumed and nothing more was executed - with the
    /// reason on every row still open.
    /// </summary>
    /// <param name="summary">Why the run could not be resumed.</param>
    /// <param name="at">When the run was ended.</param>
    public void Unresolve(string summary, DateTimeOffset at)
    {
        lock (_gate)
        {
            if (!_finished)
            {
                _finished = true;
                _resolved = false;
                _status = "Unresolved";
                _summary = summary;
                _view.CloseOpen(RemediationStepStatus.Unresolved, summary, at);
                TryPersist();
            }
        }
    }

    /// <summary>
    /// Describes the phase the record was in, for a run a restarted service will not resume.
    /// </summary>
    /// <returns>The phase, the step that was running if any, and whether a command had executed.</returns>
    public (RemediationRunPhase Phase, string? RunningStep, bool CommandExecuted, RemediationApproval? Decision) DescribeInterruption()
    {
        lock (_gate)
        {
            var running = _view.Snapshot().LastOrDefault(step => step.Status == RemediationStepStatus.Running)?.ExecutorId;
            return (_phase, running, _commandExecuted, _recordedDecision);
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
            "Unresolved" => (RemediationStepStatus.Unresolved, summary),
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
                _topology.Traversed(steps),
                Durability,
                _resume);
        }
    }

    public void Dispose() => _cancellation.Dispose();

    // Must be called under the lock. In memory there is nothing to write.
    private bool PersistOrThrow() => _store?.TrySave(ToDurable()) ?? true;

    // A record that only describes progress is written best-effort: losing it can only make a
    // restarted service more cautious (an older phase is resumed or reported, never executed).
    private void TryPersist()
    {
        try
        {
            PersistOrThrow();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // Deliberately swallowed; see above.
        }
    }

    private DurableRemediationRun ToDurable() => new()
    {
        RunId = RunId,
        AssetId = AssetId,
        CorrelationId = CorrelationId,
        Definition = Source,
        YamlSnapshot = Yaml?.Content,
        YamlSnapshotHash = Yaml is null ? null : RemediationWorkflowYaml.HashText(Yaml.Content),
        StartedAt = StartedAt,
        Deadline = Deadline,
        Phase = _finished ? RemediationRunPhase.Finished : _phase,
        Assessment = Record.Assessment,
        Plan = Record.Plan,
        Gate = _parkedGate,
        Decision = Record.Approval ?? _recordedDecision,
        CommandExecuted = _commandExecuted || Record.Execution is { CommandExecuted: true },
        Steps = _view.Snapshot(),
        Resume = _resume,
        Outcome = _finished ? new RemediationRunOutcomeRecord(_status, _summary, _resolved, _workItemId) : null
    };
}
