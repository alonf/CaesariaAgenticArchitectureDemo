namespace OperationsAgent.Api.Services;

/// <summary>
/// The restart half of the remediation workflow host: what a new process does with the
/// checkpointed runs an earlier one left behind, and how this process stops without deciding
/// anything about its own.
/// </summary>
public sealed partial class RemediationWorkflowService
{
    /// <summary>
    /// Resumes every checkpointed run an earlier process left waiting at its approval gate, from the
    /// checkpoint taken at that gate. A run whose deadline passed while the service was down is
    /// withdrawn instead, and so is every run when the demo stage is below Workflow. Called once the
    /// demo stage is authoritative, so the stage check reads the presenter's stage, not the startup
    /// default.
    /// </summary>
    /// <returns>The number of runs resumed.</returns>
    public int ResumePersistedRuns()
    {
        var resumed = 0;

        while (!_stopping && _awaitingResume.TryDequeue(out var state))
        {
            lock (_startGate)
            {
                if (state.IsFinished)
                {
                    continue;
                }

                if (state.Deadline is { } deadline && deadline <= Now && !state.CancellationRequested)
                {
                    state.Withdraw("Withdrawn: the approval window expired while the service was down; nothing was executed.", Now);
                    RemediationWorkflowLog.RunExpiredOnResume(_logger, state.RunId, state.AssetId, deadline, state.CorrelationId);
                    continue;
                }

                if (WithdrawalReason(state) is { } reason)
                {
                    state.Withdraw(reason, Now);
                    RemediationWorkflowLog.RunWithdrawnOnResume(_logger, state.RunId, state.AssetId, reason, state.CorrelationId);
                    continue;
                }

                state.AwaitingResumedGate = true;
                Launch(state);
                resumed++;
            }
        }

        return resumed;
    }

    /// <summary>
    /// Stops the service without deciding anything about a checkpointed run: the store is closed
    /// first, so nothing the cancellation below writes reaches disk, and each run is left exactly as
    /// a crash would leave it - for the next process to resume. An in-memory run simply ends.
    /// </summary>
    /// <returns>A task that completes when every run has stopped.</returns>
    public async ValueTask DisposeAsync()
    {
        if (_stopping)
        {
            return;
        }

        _stopping = true;
        _runStore.Close();

        List<Task> running = [];

        foreach (var state in _runs.Values)
        {
            state.Cancel();

            if (state.Execution is { } execution)
            {
                running.Add(execution);
            }
        }

        await Task.WhenAll(running);

        foreach (var state in _runs.Values)
        {
            state.Dispose();
        }
    }

    private string? WithdrawalReason(RemediationRunState state)
    {
        if (state.CancellationRequested)
        {
            return "Withdrawn: the run was cancelled before it was resumed; nothing was executed.";
        }

        var stage = _stageGate.GetCurrent();

        return stage.Id < DemoStage.Workflow
            ? $"Withdrawn: after the restart the demo stage is {stage.Name}, below Workflow; nothing was executed."
            : null;
    }

    // Every run folder becomes a run the Command Center can see: history for a finished one, a run
    // waiting to be resumed for one parked at its gate, and an unresolved report for anything else.
    private void LoadPersistedRuns()
    {
        var stored = _runStore.LoadAll();

        if (stored.Count == 0)
        {
            return;
        }

        var waiting = 0;

        foreach (var found in stored.OrderBy(run => run.Run?.StartedAt ?? DateTimeOffset.MinValue))
        {
            var state = Restore(found);
            _runs[state.RunId] = state;
            _runOrder.Enqueue(state.RunId);

            if (!state.IsFinished)
            {
                _awaitingResume.Enqueue(state);
                waiting++;
            }
        }

        RemediationWorkflowLog.PersistedRunsFound(_logger, stored.Count, _runStore.RootDirectory, waiting);
        PruneRuns();
    }

    private RemediationRunState Restore(StoredRemediationRun found)
    {
        if (found.Run is not { } durable)
        {
            var problem = found.Problem ?? "The run's record could not be read.";
            RemediationWorkflowLog.RunNotResumed(_logger, found.RunId, "(unreadable)", problem, "(unreadable)");
            return RemediationRunState.Unreadable(found.RunId, _codeTopology, problem);
        }

        if (durable.Phase == RemediationRunPhase.Finished)
        {
            // History: the logical topology is the same for both definitions, and nothing runs.
            return RemediationRunState.Restore(durable, _codeTopology, yaml: null, _runStore);
        }

        var (yaml, yamlProblem) = durable.Definition.Mode == OperationsAgentWorkflowDefinitionMode.Yaml
            ? RestoreYaml(durable)
            : (null, null);
        var state = RemediationRunState.Restore(durable, yaml?.Topology ?? _codeTopology, yaml, _runStore);
        var (phase, runningStep, commandExecuted, decision) = state.DescribeInterruption();

        var reason = (phase, yamlProblem) switch
        {
            (_, { } problem) => problem,
            (RemediationRunPhase.Waiting, _) when durable.Gate is not null => null,
            (RemediationRunPhase.Decided, _) =>
                $"the service stopped after the operator {(decision is { Approved: true } ? "approved" : "declined")} and before the run finished. An answer is never carried into a new process, so the run was not continued.",
            _ => $"the service stopped while {(runningStep is null ? "the run" : $"'{runningStep}'")} was running, before the run reached its approval gate or finished. A run is resumed only from its gate."
        };

        if (reason is not null)
        {
            var command = (commandExecuted, runningStep) switch
            {
                (true, _) => " A command had already changed the asset; check it at the Energy Hub.",
                (false, "execute") => " The execute step was interrupted, so whether its command reached the Energy Hub is not recorded; check the asset there.",
                _ => string.Empty
            };

            state.Unresolve($"Not resumed after the restart: {reason}{command} Nothing more was executed.", Now);
            RemediationWorkflowLog.RunNotResumed(_logger, state.RunId, state.AssetId, reason, state.CorrelationId);
        }

        return state;
    }

    // A resumed YAML run is rebuilt from the text it started with - never from the file on disk,
    // which may have changed while the service was down - and that text is checked again first.
    private static (RemediationYamlDefinition? Yaml, string? Problem) RestoreYaml(DurableRemediationRun durable)
    {
        if (durable.YamlSnapshot is not { } snapshot)
        {
            return (null, "its YAML snapshot is missing from the run's record.");
        }

        if (RemediationWorkflowYaml.HashText(snapshot) != durable.YamlSnapshotHash)
        {
            return (null, "its YAML snapshot does not match the hash recorded with it.");
        }

        try
        {
            return (RemediationWorkflowYaml.Check(new RemediationYamlFile(durable.Definition, snapshot)), null);
        }
        catch (RemediationDefinitionException rejected)
        {
            return (null, $"its YAML snapshot could not be rebuilt: {string.Join(" ", rejected.Errors)}");
        }
    }
}

/// <summary>
/// A checkpointed run that cannot be resumed exactly where it parked. It is reported as Unresolved
/// with this reason and never executed.
/// </summary>
public sealed class RemediationResumeException : Exception
{
    /// <summary>
    /// Initializes a new instance of the <see cref="RemediationResumeException"/> class.
    /// </summary>
    /// <param name="message">Why the run cannot be resumed, as the panel shows it.</param>
    /// <param name="innerException">The underlying failure, when one exists.</param>
    public RemediationResumeException(string message, Exception? innerException = null)
        : base(message, innerException)
    {
    }
}
