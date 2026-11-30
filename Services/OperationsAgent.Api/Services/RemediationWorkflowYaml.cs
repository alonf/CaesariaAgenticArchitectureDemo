using System.Security.Cryptography;
using System.Text.RegularExpressions;
using Microsoft.Agents.AI.Workflows;
using Microsoft.Agents.AI.Workflows.Declarative;
using Microsoft.Agents.ObjectModel;
using Microsoft.Agents.ObjectModel.Yaml;

namespace OperationsAgent.Api.Services;

/// <summary>
/// The YAML file as it was read: its identity (path, last write time, content hash, load time) and
/// the text those bytes decode to.
/// </summary>
/// <param name="Source">The file's identity.</param>
/// <param name="Content">The file's text.</param>
public sealed record RemediationYamlFile(OperationsAgentWorkflowDefinitionSource Source, string Content);

/// <summary>
/// A YAML remediation definition that was loaded from disk and passed every check: the exact bytes
/// that were hashed are the bytes that will be built and run.
/// </summary>
/// <param name="Source">The file, its last write time and its content hash.</param>
/// <param name="Content">The file's text.</param>
/// <param name="Topology">The logical topology derived from the file's steps and condition groups.</param>
/// <param name="EngineMermaid">The declarative runtime's own generated graph for the file.</param>
public sealed record RemediationYamlDefinition(
    OperationsAgentWorkflowDefinitionSource Source,
    string Content,
    RemediationTopology Topology,
    string EngineMermaid)
{
    /// <summary>
    /// Builds a runnable workflow from the loaded content.
    /// </summary>
    /// <param name="loggerFactory">The logger factory the runtime logs through.</param>
    /// <returns>The declarative workflow.</returns>
    public Workflow Build(ILoggerFactory loggerFactory) =>
        RemediationWorkflowYaml.Build(Content, loggerFactory);
}

/// <summary>
/// A YAML remediation definition that was refused, with every reason. A refused file never runs.
/// </summary>
public sealed class RemediationDefinitionException : Exception
{
    /// <summary>
    /// Initializes a new instance of the <see cref="RemediationDefinitionException"/> class.
    /// </summary>
    /// <param name="source">The file that was refused.</param>
    /// <param name="content">The file's text, when it could be read.</param>
    /// <param name="errors">Why it was refused.</param>
    public RemediationDefinitionException(OperationsAgentWorkflowDefinitionSource source, string content, IReadOnlyList<string> errors)
        : base($"The YAML definition {Path.GetFileName(source.FilePath)}{(source.ContentHash is null ? string.Empty : $" (sha {source.ContentHash})")} was rejected: {string.Join(" ", errors)}")
    {
        Definition = source;
        Content = content;
        Errors = errors;
    }

    /// <summary>Gets the file that was refused.</summary>
    public OperationsAgentWorkflowDefinitionSource Definition { get; }

    /// <summary>Gets the file's text, when it could be read.</summary>
    public string Content { get; }

    /// <summary>Gets why the file was refused.</summary>
    public IReadOnlyList<string> Errors { get; }
}

/// <summary>
/// Loads and checks the declarative remediation workflow, <c>workflows/restore-remediation.yaml</c>.
/// The C# declarative runtime silently skips what it does not understand - a flow-style action, a
/// <c>kind: If</c>, a misspelled kind - and leaves Power Fx mistakes to fail mid-run. A remediation
/// that quietly lost a step is worse than one that does not start, so every such problem refuses
/// the file before it runs, with the reason on screen.
/// </summary>
public static partial class RemediationWorkflowYaml
{
    /// <summary>
    /// The repository-relative path of the declarative workflow file.
    /// </summary>
    public const string RelativePath = "workflows/restore-remediation.yaml";

    private static readonly HashSet<Type> SupportedActions =
    [
        typeof(InvokeFunctionTool), typeof(RequestExternalInput), typeof(ConditionGroup),
        typeof(SetVariable), typeof(SetMultipleVariables), typeof(SendActivity)
    ];

    /// <summary>
    /// Locates the declarative workflow file by walking up from the running service to the
    /// repository root.
    /// </summary>
    /// <returns>The file's full path, or <see langword="null"/> outside the repository.</returns>
    public static string? LocateRepositoryFile()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "Caesarea.slnx")))
            {
                return Path.GetFullPath(Path.Combine(directory.FullName, RelativePath));
            }

            directory = directory.Parent;
        }

        return null;
    }

    /// <summary>
    /// Reads, hashes, checks and builds the file in one go.
    /// </summary>
    /// <param name="path">The YAML file.</param>
    /// <param name="timeProvider">The clock that stamps when the file was loaded.</param>
    /// <returns>The loaded definition.</returns>
    /// <exception cref="RemediationDefinitionException">The file is missing, unreadable, or invalid.</exception>
    public static RemediationYamlDefinition Load(string path, TimeProvider timeProvider) =>
        Check(Read(path, timeProvider));

    /// <summary>
    /// Reads the file once and hashes those bytes; the same text is what gets checked and built.
    /// </summary>
    /// <param name="path">The YAML file.</param>
    /// <param name="timeProvider">The clock that stamps when the file was loaded.</param>
    /// <returns>The file's identity and text.</returns>
    /// <exception cref="RemediationDefinitionException">The file is missing or unreadable.</exception>
    public static RemediationYamlFile Read(string path, TimeProvider timeProvider)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        ArgumentNullException.ThrowIfNull(timeProvider);

        var loadedAtUtc = timeProvider.GetUtcNow();
        byte[] bytes;
        DateTime lastWriteTimeUtc;

        try
        {
            bytes = File.ReadAllBytes(path);
            lastWriteTimeUtc = File.GetLastWriteTimeUtc(path);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            throw new RemediationDefinitionException(
                new OperationsAgentWorkflowDefinitionSource(OperationsAgentWorkflowDefinitionMode.Yaml, path, LoadedAtUtc: loadedAtUtc),
                string.Empty,
                [$"The file could not be read: {exception.Message}"]);
        }

        using var reader = new StreamReader(new MemoryStream(bytes));

        return new RemediationYamlFile(
            new OperationsAgentWorkflowDefinitionSource(
                OperationsAgentWorkflowDefinitionMode.Yaml,
                path,
                new DateTimeOffset(lastWriteTimeUtc, TimeSpan.Zero),
                Convert.ToHexStringLower(SHA256.HashData(bytes))[..12],
                loadedAtUtc),
            reader.ReadToEnd());
    }

    /// <summary>
    /// Hashes YAML text the way a recorded snapshot is checked: a short SHA-256 prefix of its
    /// UTF-8 bytes.
    /// </summary>
    /// <param name="content">The YAML text.</param>
    /// <returns>The short content hash.</returns>
    public static string HashText(string content)
    {
        ArgumentNullException.ThrowIfNull(content);
        return Convert.ToHexStringLower(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(content)))[..12];
    }

    /// <summary>
    /// Checks a file's text and builds it with the declarative runtime, treating any warning the
    /// builder logs as a refusal. Whatever goes wrong while checking - including a half-edited
    /// file the object model cannot make sense of - is a refusal with its reason, never a crash.
    /// </summary>
    /// <param name="file">The file that was read.</param>
    /// <returns>The checked definition.</returns>
    /// <exception cref="RemediationDefinitionException">The file is invalid.</exception>
    public static RemediationYamlDefinition Check(RemediationYamlFile file)
    {
        ArgumentNullException.ThrowIfNull(file);

        var (source, content) = (file.Source, file.Content);
        List<string> errors = [];
        RemediationTopology topology;
        Workflow workflow;
        var warnings = new BuilderWarnings();

        try
        {
            if (Parse(content, errors) is not { } dialog)
            {
                throw new RemediationDefinitionException(source, content, errors);
            }

            ValidateActions(dialog, errors);
            ValidateExpressions(dialog, errors);
            topology = DeriveTopology(dialog, errors);

            if (errors.Count > 0)
            {
                throw new RemediationDefinitionException(source, content, errors);
            }

            workflow = Build(content, warnings);
        }
        catch (Exception exception) when (exception is not (RemediationDefinitionException or OutOfMemoryException))
        {
            throw new RemediationDefinitionException(source, content,
                [.. errors, $"The file could not be checked or built: {exception.Message}"]);
        }

        if (warnings.Messages.Count > 0)
        {
            throw new RemediationDefinitionException(source, content,
                [.. warnings.Messages.Select(message => $"The declarative runtime warned \"{message}\" - a skipped action is a refusal here.")]);
        }

        return new RemediationYamlDefinition(source, content, topology, WorkflowVisualizer.ToMermaidString(workflow));
    }

    /// <summary>
    /// Builds a declarative workflow from YAML text.
    /// </summary>
    /// <param name="content">The YAML text.</param>
    /// <param name="loggerFactory">The logger factory the runtime logs through.</param>
    /// <returns>The declarative workflow.</returns>
    internal static Workflow Build(string content, ILoggerFactory loggerFactory)
    {
        using var reader = new StringReader(content);
        return DeclarativeWorkflowBuilder.Build<string>(
            reader,
            new DeclarativeWorkflowOptions(new RemediationStepsAgentProvider()) { LoggerFactory = loggerFactory });
    }

    private static AdaptiveDialog? Parse(string content, List<string> errors)
    {
        try
        {
            using var reader = new StringReader(content);

            if (YamlSerializer.Deserialize<BotElement>(reader) is AdaptiveDialog dialog && dialog.BeginDialog is not null)
            {
                return dialog;
            }

            errors.Add("The file is not a declarative workflow: it needs 'kind: Workflow' with a trigger and its actions.");
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            errors.Add($"The file is not valid workflow YAML: {exception.Message}");
        }

        return null;
    }

    private static void ValidateActions(AdaptiveDialog dialog, List<string> errors)
    {
        var actions = dialog.Descendants().OfType<DialogAction>().Where(action => action is not ActionScope).ToList();

        foreach (var action in actions)
        {
            if (action is UnknownDialogAction unknown)
            {
                errors.Add(DescribeUnknown(unknown));
            }
            else if (!SupportedActions.Contains(action.GetType()))
            {
                errors.Add($"Action '{action.Id.Value}' is a {action.GetType().Name}, which this host does not run. Supported kinds: InvokeFunctionTool, RequestExternalInput, ConditionGroup, SetVariable, SetMultipleVariables, SendActivity.");
            }
        }

        foreach (var duplicate in actions
            .Where(action => action is not UnknownDialogAction && !string.IsNullOrEmpty(action.Id.Value))
            .GroupBy(action => action.Id.Value, StringComparer.Ordinal)
            .Where(group => group.Count() > 1))
        {
            errors.Add($"Action id '{duplicate.Key}' is used {duplicate.Count()} times; every action id must be unique.");
        }

        ValidateFunctionSteps(actions.OfType<InvokeFunctionTool>().ToList(), errors);
        ValidateApprovalGate(actions, errors);
    }

    private static void ValidateFunctionSteps(List<InvokeFunctionTool> functions, List<string> errors)
    {
        foreach (var function in functions)
        {
            var id = function.Id.Value;
            var name = function.FunctionName is { IsExpression: false } literal ? literal.LiteralValue : null;

            if (string.IsNullOrWhiteSpace(name))
            {
                errors.Add($"Step '{id}' must name its host function literally.");
            }
            else if (!DeclarativeRemediationHost.StepForFunction.TryGetValue(name, out var boundStep))
            {
                errors.Add($"Step '{id}' calls '{name}', which is not a host function. The host functions are {string.Join(", ", DeclarativeRemediationHost.StepForFunction.Keys)}.");
            }
            else if (boundStep != id)
            {
                errors.Add($"'{name}' belongs to step '{boundStep}', but step '{id}' calls it; each host function runs only from its own step.");
            }

            if (!function.RequireApprovalIsDefaultValue)
            {
                errors.Add($"Step '{id}' sets requireApproval. Approval is decided by the host's approval gate, never per function call - remove it.");
            }
        }

        foreach (var (functionName, step) in DeclarativeRemediationHost.StepForFunction)
        {
            if (!functions.Exists(function => function.Id.Value == step))
            {
                errors.Add($"Required step '{step}' is missing: add an InvokeFunctionTool with id '{step}' calling '{functionName}'.");
            }
        }
    }

    // The gate is optional - deleting it is a legitimate edit, and the host then refuses any restore
    // that needs approval - but a file that claims a gate must have a real one.
    private static void ValidateApprovalGate(List<DialogAction> actions, List<string> errors)
    {
        foreach (var action in actions.Where(action => action.Id.Value == DeclarativeRemediationHost.ApprovalStep))
        {
            if (action is not RequestExternalInput)
            {
                errors.Add($"'approval' is a {action.GetType().Name}; the approval gate must be a RequestExternalInput, the operator's question.");
            }
            else if (action.Parent?.Parent is not ConditionItem)
            {
                errors.Add("The approval gate must sit inside a ConditionGroup condition that runs it only when policy requires approval.");
            }
        }

        foreach (var input in actions.OfType<RequestExternalInput>().Where(input => input.Id.Value != DeclarativeRemediationHost.ApprovalStep))
        {
            errors.Add($"RequestExternalInput '{input.Id.Value}' is not the approval gate; the only operator input this host answers is 'approval'.");
        }

        var claimedGates = actions.OfType<ConditionGroup>()
            .SelectMany(group => group.Conditions)
            .Where(condition => condition.Condition?.ExpressionText?.Contains("requiresApproval", StringComparison.Ordinal) == true)
            .Where(condition => !(condition.Actions?.Descendants() ?? []).OfType<RequestExternalInput>()
                .Any(input => input.Id.Value == DeclarativeRemediationHost.ApprovalStep));

        foreach (var condition in claimedGates)
        {
            errors.Add($"Condition '{condition.Id}' branches on requiresApproval but holds no approval gate - the file claims a gate it does not have. Put the 'approval' RequestExternalInput in that branch, or remove the branch.");
        }
    }

    private static void ValidateExpressions(AdaptiveDialog dialog, List<string> errors)
    {
        // Every variable an action assigns, and which host function produced it, when one did.
        var assigned = new Dictionary<string, string?>(StringComparer.Ordinal);

        foreach (var action in dialog.Descendants().OfType<DialogAction>())
        {
            switch (action)
            {
                case InvokeFunctionTool { Output.Result: { } result } function:
                    assigned[result.ToString()] = function.FunctionName is { IsExpression: false } name ? name.LiteralValue : null;
                    break;
                case RequestExternalInput { Variable: { } variable }:
                    assigned[variable.ToString()] = null;
                    break;
                case SetVariable { Variable: { } variable }:
                    assigned[variable.ToString()] = null;
                    break;
                case SetMultipleVariables multiple:
                    foreach (var assignment in multiple.Assignments.Where(assignment => assignment.Variable is not null))
                    {
                        assigned[assignment.Variable!.ToString()] = null;
                    }

                    break;
            }
        }

        foreach (var expression in dialog.Descendants().OfType<ExpressionBase>()
            .Where(expression => expression.IsExpression && !string.IsNullOrWhiteSpace(expression.ExpressionText)))
        {
            var text = expression.ExpressionText!;
            var parse = Microsoft.PowerFx.Engine.Parse(text);

            if (!parse.IsSuccess)
            {
                errors.Add($"Power Fx error in '={text}': {string.Join(" ", parse.Errors.Select(error => error.Message))}");
                continue;
            }

            foreach (var (variable, field) in LocalReference().Matches(text).Select(match => (
                Variable: "Local." + match.Groups["variable"].Value,
                Field: match.Groups["field"].Success ? match.Groups["field"].Value : null)))
            {
                if (!assigned.TryGetValue(variable, out var producer))
                {
                    errors.Add($"'={text}' reads {variable}, which no action assigns.");
                }
                else if (producer is not null && field is not null
                    && DeclarativeRemediationHost.StepForFunction.ContainsKey(producer)
                    && !DeclarativeRemediationHost.ResultFields(producer).Contains(field))
                {
                    errors.Add($"'={text}' reads {variable}.{field}, but {producer} returns only {string.Join(", ", DeclarativeRemediationHost.ResultFields(producer))}.");
                }
            }
        }
    }

    // Reduces the file to the seven logical steps: sequential actions are unconditional edges, a
    // condition group's branches are conditional ones, and a branch without a step carries its
    // incoming edge on to the next step - the "else" path. Helper actions are transparent.
    private static RemediationTopology DeriveTopology(AdaptiveDialog dialog, List<string> errors)
    {
        List<OperationsAgentWorkflowEdge> edges = [];
        List<string> nodes = [];
        string? start = null;

        List<(string From, bool Conditional)> Walk(IEnumerable<DialogAction> actions, List<(string From, bool Conditional)> incoming)
        {
            foreach (var action in actions)
            {
                if (StepOf(action) is { } step)
                {
                    foreach (var (from, conditional) in incoming)
                    {
                        var edge = new OperationsAgentWorkflowEdge(from, step, conditional);

                        if (!edges.Contains(edge))
                        {
                            edges.Add(edge);
                        }
                    }

                    if (!nodes.Contains(step))
                    {
                        nodes.Add(step);
                    }

                    start ??= step;
                    incoming = [(step, false)];
                }
                else if (action is ConditionGroup group)
                {
                    List<(string From, bool Conditional)> branchIncoming = [.. incoming.Select(edge => (edge.From, true))];
                    List<(string From, bool Conditional)> outgoing = [];

                    foreach (var condition in group.Conditions)
                    {
                        outgoing.AddRange(Walk(condition.Actions?.Actions ?? [], branchIncoming));
                    }

                    outgoing.AddRange(Walk(group.ElseActions?.Actions ?? [], branchIncoming));
                    incoming = [.. outgoing.Distinct()];
                }
            }

            return incoming;
        }

        Walk(dialog.BeginDialog?.Actions?.Actions ?? [], []);

        if (start is not null && start != "validate")
        {
            errors.Add($"The workflow must start with 'validate'; it starts with '{start}'.");
        }

        foreach (var edge in edges.Where(edge => RemediationTopology.OrderOf(edge.From) >= RemediationTopology.OrderOf(edge.To)))
        {
            errors.Add($"Step '{edge.To}' runs after '{edge.From}', but the remediation order is {string.Join(", ", RemediationTopology.StepIds)}.");
        }

        return new RemediationTopology(start ?? "validate", RemediationTopology.InStepOrder(nodes), edges);
    }

    private static string? StepOf(DialogAction action) => action switch
    {
        InvokeFunctionTool function when DeclarativeRemediationHost.StepForFunction.Values.Contains(function.Id.Value) => function.Id.Value,
        RequestExternalInput input when input.Id.Value == DeclarativeRemediationHost.ApprovalStep => input.Id.Value,
        _ => null
    };

    private static string DescribeUnknown(UnknownDialogAction unknown)
    {
        var properties = (unknown.RawData as RecordDataValue)?.Properties;

        if (properties is not null && properties.TryGetValue("kind", out var kind))
        {
            var id = properties.TryGetValue("id", out var idValue) ? idValue.ToString() : "(no id)";

            return string.Equals(kind.ToString(), "If", StringComparison.Ordinal)
                ? $"Action '{id}' uses kind: If, which the C# declarative runtime does not support - it would silently skip it. Use a ConditionGroup."
                : $"Action '{id}' has an unknown kind '{kind}' - the runtime would silently skip it.";
        }

        if (properties is { Count: > 0 } && properties.First() is var first && first.Key.TrimStart().StartsWith('{'))
        {
            return $"Flow-style action '{Shorten($"{first.Key}: {first.Value}")}' is not supported by the C# declarative runtime - it would silently skip it. Write the action in block style, one property per line.";
        }

        return $"An action the runtime does not recognize ('{Shorten(unknown.RawData?.ToString())}') would be silently skipped.";
    }

    private static string Shorten(string? text)
    {
        if (text is null)
        {
            return string.Empty;
        }

        return text.Length <= 80 ? text : text[..77] + "...";
    }

    [GeneratedRegex(@"\bLocal\.(?<variable>[A-Za-z_][A-Za-z0-9_]*)(?:\.(?<field>[A-Za-z_][A-Za-z0-9_]*))?", RegexOptions.CultureInvariant)]
    private static partial Regex LocalReference();

    // Collects what the builder warns about while it builds; for this host a warning is a refusal,
    // because the builder's warnings are exactly the actions it is about to drop.
    private sealed class BuilderWarnings : ILoggerFactory
    {
        public List<string> Messages { get; } = [];

        public ILogger CreateLogger(string categoryName) => new WarningLogger(Messages);

        public void AddProvider(ILoggerProvider provider)
        {
            // Nothing to add: this factory only collects warnings.
        }

        public void Dispose()
        {
            // Nothing to release.
        }

        private sealed class WarningLogger(List<string> messages) : ILogger
        {
            public IDisposable? BeginScope<TState>(TState state)
                where TState : notnull => null;

            public bool IsEnabled(LogLevel logLevel) => logLevel >= LogLevel.Warning;

            public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
            {
                if (IsEnabled(logLevel))
                {
                    lock (messages)
                    {
                        messages.Add(formatter(state, exception));
                    }
                }
            }
        }
    }
}
