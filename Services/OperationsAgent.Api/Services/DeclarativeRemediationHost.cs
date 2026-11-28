using System.Text.Json;
using Microsoft.Agents.AI;
using Microsoft.Agents.AI.Workflows;
using Microsoft.Agents.AI.Workflows.Declarative;
using Microsoft.Agents.AI.Workflows.Declarative.Events;
using Microsoft.Extensions.AI;

namespace OperationsAgent.Api.Services;

/// <summary>
/// The host side of the declarative remediation workflow. The YAML runtime does not call host
/// functions itself: every <c>InvokeFunctionTool</c> step pauses on a request port and asks the
/// host to run the function. The host answers by running the bound step from the shared step
/// library against its own run record - never with the arguments the YAML wrote - and returns the
/// result as JSON, which the runtime exposes to the YAML's conditions as a record.
/// </summary>
internal static class DeclarativeRemediationHost
{
    /// <summary>The function the <c>validate</c> step calls.</summary>
    public const string ValidateFunction = "validate_state";

    /// <summary>The function the <c>policy</c> step calls.</summary>
    public const string PolicyFunction = "evaluate_policy";

    /// <summary>The function the <c>execute</c> step calls.</summary>
    public const string ExecuteFunction = "execute_restore";

    /// <summary>The function the <c>verify</c> step calls.</summary>
    public const string VerifyFunction = "verify_state";

    /// <summary>The function the <c>workitem</c> step calls.</summary>
    public const string WorkItemFunction = "raise_work_item";

    /// <summary>The function the <c>complete</c> step calls.</summary>
    public const string CompleteFunction = "complete_run";

    /// <summary>The step id of the operator gate, a <c>RequestExternalInput</c>.</summary>
    public const string ApprovalStep = "approval";

    /// <summary>The operator's approval as the approval gate receives it.</summary>
    public const string ApproveReply = "approve";

    /// <summary>The operator's refusal as the approval gate receives it.</summary>
    public const string DenyReply = "deny";

    private static readonly JsonSerializerOptions ResultJson = new(JsonSerializerDefaults.Web);

    /// <summary>
    /// Gets the step each host function belongs to. A function may be called only from its own
    /// step id, exactly once, so the YAML cannot run execute twice or under another name.
    /// </summary>
    public static IReadOnlyDictionary<string, string> StepForFunction { get; } = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        [ValidateFunction] = "validate",
        [PolicyFunction] = "policy",
        [ExecuteFunction] = "execute",
        [VerifyFunction] = "verify",
        [WorkItemFunction] = "workitem",
        [CompleteFunction] = "complete"
    };

    /// <summary>
    /// Gets the fields of the record each host function returns to the YAML, for validating the
    /// expressions that read them.
    /// </summary>
    /// <param name="functionName">The host function.</param>
    /// <returns>The camel-cased field names.</returns>
    public static IReadOnlySet<string> ResultFields(string functionName)
    {
        var type = functionName switch
        {
            ValidateFunction => typeof(ValidateResult),
            PolicyFunction => typeof(PolicyResult),
            ExecuteFunction => typeof(ExecuteResult),
            VerifyFunction => typeof(VerifyResult),
            WorkItemFunction => typeof(WorkItemResult),
            CompleteFunction => typeof(CompleteResult),
            _ => throw new ArgumentOutOfRangeException(nameof(functionName), functionName, "Not a host function.")
        };

        return type.GetProperties().Select(property => JsonNamingPolicy.CamelCase.ConvertName(property.Name)).ToHashSet(StringComparer.Ordinal);
    }

    /// <summary>
    /// Reads the function call a request carries, when it is a host function call. The request
    /// port must be the one the runtime creates for the step the function belongs to.
    /// </summary>
    /// <param name="request">The external request.</param>
    /// <param name="call">The function call.</param>
    /// <param name="stepId">The step the call belongs to.</param>
    /// <returns><see langword="true"/> when the request is a well-formed host function call.</returns>
    public static bool TryReadFunctionCall(ExternalRequest request, out FunctionCallContent call, out string stepId)
    {
        call = null!;
        stepId = string.Empty;

        if (!request.TryGetDataAs<ExternalInputRequest>(out var input))
        {
            return false;
        }

        var contents = input.AgentResponse.Messages.SelectMany(message => message.Contents).ToList();

        if (contents.OfType<FunctionCallContent>().SingleOrDefault() is not { } functionCall
            || contents.OfType<ToolApprovalRequestContent>().Any()
            || !StepForFunction.TryGetValue(functionCall.Name, out var boundStep)
            || request.PortInfo.PortId != boundStep + "_ExternalInput")
        {
            return false;
        }

        call = functionCall;
        stepId = boundStep;
        return true;
    }

    /// <summary>
    /// Determines whether a request is the operator gate asking for input.
    /// </summary>
    /// <param name="request">The external request.</param>
    /// <returns><see langword="true"/> for the approval gate's request.</returns>
    public static bool IsApprovalRequest(ExternalRequest request) =>
        request.PortInfo.PortId == ApprovalStep + "_Input"
        && request.TryGetDataAs<ExternalInputRequest>(out var input)
        && !input.AgentResponse.Messages.SelectMany(message => message.Contents).OfType<FunctionCallContent>().Any();

    /// <summary>
    /// Runs the step a host function is bound to and returns both the step's result and the JSON
    /// the YAML receives. The call's arguments are deliberately not read.
    /// </summary>
    /// <param name="steps">The shared step library.</param>
    /// <param name="functionName">The host function the YAML called.</param>
    /// <param name="run">The host's run record.</param>
    /// <param name="cancellationToken">The run's cancellation token.</param>
    /// <returns>The step's result and its JSON projection.</returns>
    public static async Task<(object Result, string Json)> InvokeAsync(
        RemediationSteps steps, string functionName, RemediationRunRecord run, CancellationToken cancellationToken)
    {
        switch (functionName)
        {
            case ValidateFunction:
                var assessment = await steps.ValidateAsync(run, cancellationToken);
                return (assessment, Serialize(new ValidateResult(
                    assessment.Twin.AssetId, assessment.Twin.StateRevision, assessment.Twin.ReportedIsOn,
                    assessment.Twin.EffectiveTargetIsOn, assessment.Twin.ManualOverride)));
            case PolicyFunction:
                var plan = steps.EvaluatePolicy(run);
                return (plan, Serialize(new PolicyResult(plan.ActionRequired, plan.RequiresApproval, plan.Reason)));
            case ExecuteFunction:
                var execution = await steps.ExecuteAsync(run, cancellationToken);
                return (execution, Serialize(new ExecuteResult(execution.Result.ToString(), execution.CommandExecuted, execution.Summary)));
            case VerifyFunction:
                var verification = await steps.VerifyAsync(run, cancellationToken);
                return (verification, Serialize(new VerifyResult(verification.Resolved, verification.RequiresWorkItem, verification.Summary)));
            case WorkItemFunction:
                var afterWorkItem = steps.RaiseWorkItem(run);
                return (afterWorkItem, Serialize(new WorkItemResult(afterWorkItem.WorkItemId ?? string.Empty, afterWorkItem.Summary)));
            case CompleteFunction:
                var outcome = steps.Complete(run);
                return (outcome, Serialize(new CompleteResult(
                    outcome.Status, outcome.CommandExecuted, outcome.Resolved, outcome.WorkItemId ?? string.Empty, outcome.Summary)));
            default:
                throw new InvalidOperationException($"'{functionName}' is not a host function.");
        }
    }

    /// <summary>
    /// Answers a host function call with the step's JSON result.
    /// </summary>
    /// <param name="run">The streaming run.</param>
    /// <param name="request">The function call's request.</param>
    /// <param name="call">The function call.</param>
    /// <param name="json">The step's JSON result.</param>
    /// <returns>A task that completes when the response is queued.</returns>
    public static ValueTask AnswerFunctionCallAsync(StreamingRun run, ExternalRequest request, FunctionCallContent call, string json)
    {
        request.TryGetDataAs<ExternalInputRequest>(out var input);
        var envelope = (IExternalRequestEnvelope)input!;
        var response = envelope.CreateResponse([new ChatMessage(ChatRole.Tool, [new FunctionResultContent(call.CallId, json)])]);
        return run.SendResponseAsync(request.CreateResponse(response));
    }

    /// <summary>
    /// Answers the approval gate with the operator's decision, as chat text.
    /// </summary>
    /// <param name="run">The streaming run.</param>
    /// <param name="request">The gate's request.</param>
    /// <param name="approved">The operator's decision.</param>
    /// <returns>A task that completes when the response is queued.</returns>
    public static ValueTask AnswerApprovalAsync(StreamingRun run, ExternalRequest request, bool approved) =>
        run.SendResponseAsync(request.CreateResponse(
            new ExternalInputResponse(new ChatMessage(ChatRole.User, approved ? ApproveReply : DenyReply))));

    // A JSON string result becomes a Power Fx record the YAML can read (Local.plan.requiresApproval);
    // CLR objects and JsonElement values do not.
    private static string Serialize<T>(T result) => JsonSerializer.Serialize(result, ResultJson);

    private sealed record ValidateResult(string AssetId, long StateRevision, bool ReportedIsOn, bool EffectiveTargetIsOn, bool ManualOverride);

    private sealed record PolicyResult(bool ActionRequired, bool RequiresApproval, string Reason);

    private sealed record ExecuteResult(string Result, bool CommandExecuted, string Summary);

    private sealed record VerifyResult(bool Resolved, bool RequiresWorkItem, string Summary);

    private sealed record WorkItemResult(string WorkItemId, string Summary);

    private sealed record CompleteResult(string Status, bool CommandExecuted, bool Resolved, string WorkItemId, string Summary);
}

/// <summary>
/// The declarative runtime's agent provider for a workflow with no agents. The runtime always opens
/// a conversation and appends the input to it, so those calls succeed in memory; any agent member
/// is refused, because the remediation YAML has no business invoking a model.
/// </summary>
internal sealed class RemediationStepsAgentProvider : ResponseAgentProvider
{
    /// <inheritdoc />
    public override Task<string> CreateConversationAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult("remediation-" + Guid.NewGuid().ToString("N"));

    /// <inheritdoc />
    public override Task<ChatMessage> CreateMessageAsync(string conversationId, ChatMessage conversationMessage, CancellationToken cancellationToken = default) =>
        Task.FromResult(conversationMessage);

    /// <inheritdoc />
    public override Task<ChatMessage> GetMessageAsync(string conversationId, string messageId, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException("The remediation workflow invokes no agents.");

    /// <inheritdoc />
    public override IAsyncEnumerable<AgentResponseUpdate> InvokeAgentAsync(
        string agentId,
        string? agentVersion,
        string? conversationId,
        IEnumerable<ChatMessage>? messages,
        IDictionary<string, object?>? inputArguments,
        CancellationToken cancellationToken = default) =>
        throw new NotSupportedException("The remediation workflow invokes no agents.");

    /// <inheritdoc />
    public override IAsyncEnumerable<ChatMessage> GetMessagesAsync(
        string conversationId,
        int? limit = null,
        string? after = null,
        string? before = null,
        bool newestFirst = false,
        CancellationToken cancellationToken = default) =>
        throw new NotSupportedException("The remediation workflow invokes no agents.");
}
