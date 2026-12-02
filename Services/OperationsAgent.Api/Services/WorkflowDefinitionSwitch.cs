namespace OperationsAgent.Api.Services;

/// <summary>
/// Presenter-controlled selection of which definition the remediation workflow runs: the
/// code-built graph or the declarative YAML file. Defaults to the code-built graph, so entering
/// the Workflow stage shows the builder first; the flip to YAML is its own beat. A run reads the
/// switch once, when it starts, so flipping it never changes a run already in flight.
/// </summary>
public sealed class WorkflowDefinitionSwitch
{
    private volatile OperationsAgentWorkflowDefinitionMode _current = OperationsAgentWorkflowDefinitionMode.Code;

    /// <summary>
    /// Gets or sets the definition used by subsequent remediation runs.
    /// </summary>
    public OperationsAgentWorkflowDefinitionMode Current
    {
        get => _current;
        set => _current = value;
    }
}

/// <summary>
/// Where the declarative remediation workflow lives on disk. The file is read on every run and
/// every definition request, so an edit takes effect without a rebuild.
/// </summary>
/// <param name="path">The YAML file's full path, or <see langword="null"/> when it cannot be located.</param>
public sealed class RemediationWorkflowFile(string? path)
{
    /// <summary>
    /// Gets the YAML file's full path, or <see langword="null"/> when it cannot be located.
    /// </summary>
    public string? Path { get; } = path;
}
