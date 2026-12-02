using System.Text;
using Microsoft.Agents.AI.Workflows;
using Microsoft.Agents.AI.Workflows.Checkpointing;

namespace OperationsAgent.Api.Services;

/// <summary>
/// The logical shape of the remediation workflow: its seven steps and the edges between them,
/// whichever definition expresses it. The code-built graph yields it by reflection; the YAML file
/// yields it by reducing its steps and condition groups; a test holds the two equal.
/// </summary>
public sealed class RemediationTopology
{
    /// <summary>
    /// Initializes a new instance of the <see cref="RemediationTopology"/> class.
    /// </summary>
    /// <param name="start">The step the workflow starts at.</param>
    /// <param name="nodes">The steps, in remediation order.</param>
    /// <param name="edges">The edges between steps.</param>
    public RemediationTopology(string start, IReadOnlyList<string> nodes, IReadOnlyList<OperationsAgentWorkflowEdge> edges)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(start);
        Start = start;
        Nodes = nodes ?? throw new ArgumentNullException(nameof(nodes));
        Edges = edges ?? throw new ArgumentNullException(nameof(edges));
    }

    private static readonly string[] OrderedSteps = ["validate", "policy", "approval", "execute", "verify", "workitem", "complete"];

    /// <summary>
    /// Gets the seven logical step identifiers, in remediation order.
    /// </summary>
    public static IReadOnlyList<string> StepIds => OrderedSteps;

    /// <summary>Gets the step the workflow starts at.</summary>
    public string Start { get; }

    /// <summary>Gets the steps, in remediation order.</summary>
    public IReadOnlyList<string> Nodes { get; }

    /// <summary>Gets the edges between steps.</summary>
    public IReadOnlyList<OperationsAgentWorkflowEdge> Edges { get; }

    /// <summary>
    /// Reads the topology of a built workflow graph.
    /// </summary>
    /// <param name="workflow">The workflow to reflect over.</param>
    /// <returns>The workflow's topology.</returns>
    public static RemediationTopology FromWorkflow(Workflow workflow)
    {
        ArgumentNullException.ThrowIfNull(workflow);

        var edges = workflow.ReflectEdges()
            .SelectMany(entry => entry.Value)
            .OfType<DirectEdgeInfo>()
            .Select(edge => new OperationsAgentWorkflowEdge(
                string.Join(",", edge.Connection.SourceIds),
                string.Join(",", edge.Connection.SinkIds),
                edge.HasCondition))
            .ToList();

        return new RemediationTopology(workflow.StartExecutorId, InStepOrder(workflow.ReflectExecutors().Keys), edges);
    }

    /// <summary>
    /// Orders step identifiers the way the remediation runs; unknown identifiers sort last.
    /// </summary>
    /// <param name="stepIds">The identifiers to order.</param>
    /// <returns>The ordered identifiers.</returns>
    public static IReadOnlyList<string> InStepOrder(IEnumerable<string> stepIds) =>
        [.. stepIds.OrderBy(OrderOf).ThenBy(id => id, StringComparer.Ordinal)];

    /// <summary>
    /// Gets a step's position in the remediation order, or <see cref="int.MaxValue"/> for an unknown one.
    /// </summary>
    /// <param name="stepId">The step identifier.</param>
    /// <returns>The step's position.</returns>
    public static int OrderOf(string stepId)
    {
        var index = Array.IndexOf(OrderedSteps, stepId);
        return index < 0 ? int.MaxValue : index;
    }

    /// <summary>
    /// Renders the topology as a Mermaid flowchart in the same shape the workflow visualizer
    /// produces, so one diagram script highlights either definition.
    /// </summary>
    /// <returns>The Mermaid source.</returns>
    public string ToMermaid()
    {
        var builder = new StringBuilder("flowchart TD\n");

        foreach (var node in Nodes)
        {
            builder.Append("  ").Append(node).Append("[\"").Append(node).Append(node == Start ? " (Start)" : string.Empty).Append("\"];\n");
        }

        foreach (var edge in Edges)
        {
            builder.Append("  ").Append(edge.From).Append(edge.Conditional ? " -. conditional .-> " : " --> ").Append(edge.To).Append(";\n");
        }

        return builder.ToString();
    }

    /// <summary>
    /// Reconstructs the path a run took: each step after the first entered along the edge from
    /// the most recent earlier step that has one into it. Only edges the graph has are reported.
    /// </summary>
    /// <param name="steps">The run's steps, in execution order.</param>
    /// <returns>The traversed edges, in order.</returns>
    public IReadOnlyList<OperationsAgentWorkflowEdge> Traversed(IReadOnlyList<OperationsAgentWorkflowStep> steps)
    {
        ArgumentNullException.ThrowIfNull(steps);
        List<OperationsAgentWorkflowEdge> traversed = [];

        for (var index = 1; index < steps.Count; index++)
        {
            for (var earlier = index - 1; earlier >= 0; earlier--)
            {
                var edge = Edges.FirstOrDefault(candidate =>
                    candidate.From == steps[earlier].ExecutorId && candidate.To == steps[index].ExecutorId);

                if (edge is not null)
                {
                    traversed.Add(edge);
                    break;
                }
            }
        }

        return traversed;
    }
}

/// <summary>
/// The semantic statuses a remediation step reports, and the one rule that derives a step's
/// status from its result - shared by both definitions, so a refusal never paints green in either.
/// </summary>
public static class RemediationStepStatus
{
    /// <summary>The step is executing.</summary>
    public const string Running = "Running";

    /// <summary>The approval gate is parked with the operator.</summary>
    public const string Waiting = "Waiting";

    /// <summary>The step did its job.</summary>
    public const string Completed = "Completed";

    /// <summary>The operator refused the approval gate.</summary>
    public const string Declined = "Declined";

    /// <summary>The step ran and deliberately changed nothing.</summary>
    public const string Skipped = "Skipped";

    /// <summary>Verification found the anomaly still standing.</summary>
    public const string Unresolved = "Unresolved";

    /// <summary>The step failed.</summary>
    public const string Failed = "Failed";

    /// <summary>
    /// Derives a step's status and detail from the result the step library produced.
    /// </summary>
    /// <param name="stepId">The logical step.</param>
    /// <param name="result">The step's result.</param>
    /// <returns>The status and a short detail.</returns>
    public static (string Status, string? Detail) Describe(string stepId, object? result) => result switch
    {
        RemediationAssessment assessment => (Completed,
            $"{assessment.Twin.AssetId} is {(assessment.Twin.ReportedIsOn ? "on" : "off")}, effective target {(assessment.Twin.EffectiveTargetIsOn ? "on" : "off")}, manual override {(assessment.Twin.ManualOverride ? "active" : "clear")}."),
        RemediationPlan plan => (Completed, plan.Reason),
        RemediationApproval approval => approval.Approved
            ? (Completed, $"The operator approved, for state revision {approval.StateRevision}.")
            : (Declined, "The operator declined."),
        RemediationExecution execution => (execution.Result switch
        {
            RemediationExecutionResult.Restored => Completed,
            RemediationExecutionResult.CommandFailed => Failed,
            _ => Skipped
        }, execution.Summary),
        RemediationVerification verification when stepId == "workitem" => verification.WorkItemId is { } workItemId
            ? (Completed, $"Maintenance work item {workItemId} raised.")
            : (Skipped, "No maintenance work item: the correction was not attempted, or it held."),
        RemediationVerification verification => (verification.Resolved ? Completed : Unresolved, verification.Summary),
        RemediationOutcome outcome => (outcome.Status switch
        {
            "Succeeded" => Completed,
            "Failed" => Failed,
            _ => Unresolved
        }, outcome.Summary),
        _ => (Completed, null)
    };
}

/// <summary>
/// The run view's state machine: one row per logical step, in the order the steps first ran. A
/// row moves Running, optionally Waiting, then to its final status; an engine that reports a step
/// twice - a request port's request and response, a condition group completing twice - never
/// produces a second row, and a finished row never regresses.
/// </summary>
internal sealed class RemediationRunView(IEnumerable<OperationsAgentWorkflowStep>? steps = null)
{
    // A run restored from its durable record starts from the rows the operator last saw.
    private readonly List<OperationsAgentWorkflowStep> _steps = [.. steps ?? []];

    /// <summary>Marks a step as running, unless it already has a row.</summary>
    public void Start(string stepId, DateTimeOffset at)
    {
        if (IsStep(stepId) && _steps.FindIndex(step => step.ExecutorId == stepId) < 0)
        {
            _steps.Add(new OperationsAgentWorkflowStep(stepId, RemediationStepStatus.Running, at, null));
        }
    }

    /// <summary>Marks a step as waiting for the operator, unless it already finished.</summary>
    public void Wait(string stepId, string detail, DateTimeOffset at)
    {
        var index = _steps.FindIndex(step => step.ExecutorId == stepId);

        if (index < 0)
        {
            _steps.Add(new OperationsAgentWorkflowStep(stepId, RemediationStepStatus.Waiting, at, detail));
        }
        else if (_steps[index].Status == RemediationStepStatus.Running)
        {
            _steps[index] = new OperationsAgentWorkflowStep(stepId, RemediationStepStatus.Waiting, at, detail);
        }
    }

    /// <summary>Records a step's final status, replacing its row.</summary>
    public void Finish(string stepId, string status, string? detail, DateTimeOffset at)
    {
        if (!IsStep(stepId))
        {
            return;
        }

        var step = new OperationsAgentWorkflowStep(stepId, status, at, detail);
        var index = _steps.FindIndex(existing => existing.ExecutorId == stepId);

        if (index < 0)
        {
            _steps.Add(step);
        }
        else
        {
            _steps[index] = step;
        }
    }

    /// <summary>Closes every row still running or waiting with a final status, when the run ends.</summary>
    public void CloseOpen(string status, string detail, DateTimeOffset at)
    {
        for (var index = 0; index < _steps.Count; index++)
        {
            if (_steps[index].Status is RemediationStepStatus.Running or RemediationStepStatus.Waiting)
            {
                _steps[index] = new OperationsAgentWorkflowStep(_steps[index].ExecutorId, status, at, detail);
            }
        }
    }

    /// <summary>Gets a step's current status, or <see langword="null"/> when it has no row.</summary>
    public string? StatusOf(string stepId) => _steps.Find(step => step.ExecutorId == stepId)?.Status;

    /// <summary>Gets the rows, in the order the steps first ran.</summary>
    public IReadOnlyList<OperationsAgentWorkflowStep> Snapshot() => [.. _steps];

    private static bool IsStep(string stepId) => RemediationTopology.OrderOf(stepId) != int.MaxValue;
}
