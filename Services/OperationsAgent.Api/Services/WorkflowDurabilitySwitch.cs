namespace OperationsAgent.Api.Services;

/// <summary>
/// Presenter-controlled selection of where new remediation runs keep their state: only in this
/// process's memory, or checkpointed to a file store so a pending approval survives a restart.
/// Defaults to in memory, so every other lesson behaves exactly as before; the lesson shows the
/// same crash twice, once in each mode. A run reads the switch once, when it starts, and keeps
/// that durability for its whole life - including after a restart.
/// </summary>
public sealed class WorkflowDurabilitySwitch
{
    private volatile OperationsAgentWorkflowDurabilityMode _current = OperationsAgentWorkflowDurabilityMode.InMemory;

    /// <summary>
    /// Gets or sets the durability used by subsequent remediation runs.
    /// </summary>
    public OperationsAgentWorkflowDurabilityMode Current
    {
        get => _current;
        set => _current = value;
    }
}

/// <summary>
/// The remediation workflow's time budget. A run's deadline is its start plus this budget, stored
/// as an absolute time with the run, so a run resumed after a restart keeps the deadline it had.
/// </summary>
/// <param name="RunBudget">How long a run - including an approval left waiting - may take.</param>
public sealed record RemediationWorkflowOptions(TimeSpan RunBudget)
{
    /// <summary>
    /// Gets the default budget: five minutes.
    /// </summary>
    public static RemediationWorkflowOptions Default { get; } = new(TimeSpan.FromMinutes(5));
}
