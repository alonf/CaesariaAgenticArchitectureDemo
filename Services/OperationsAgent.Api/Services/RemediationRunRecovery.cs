namespace OperationsAgent.Api.Services;

/// <summary>
/// Resumes, once at startup, the checkpointed remediation runs an earlier process left waiting at
/// their approval gate. It waits until the demo stage is authoritative first: until then the gate
/// holds the startup assumption, and a run must be withdrawn - not resumed - if the presenter moved
/// below Workflow while the service was down.
/// </summary>
/// <param name="workflow">The remediation workflow host whose persisted runs are resumed.</param>
/// <param name="stageGate">The demo stage gate.</param>
public sealed class RemediationRunRecovery(RemediationWorkflowService workflow, DemoStageGate stageGate) : BackgroundService
{
    private static readonly TimeSpan StagePollInterval = TimeSpan.FromMilliseconds(250);

    /// <inheritdoc />
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            while (!stageGate.IsAuthoritative)
            {
                await Task.Delay(StagePollInterval, stoppingToken);
            }
        }
        catch (OperationCanceledException)
        {
            return;
        }

        workflow.ResumePersistedRuns();
    }
}
