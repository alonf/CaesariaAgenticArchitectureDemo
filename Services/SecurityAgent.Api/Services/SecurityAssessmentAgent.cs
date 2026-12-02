using System.ComponentModel;
using Azure.AI.Projects;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;

namespace SecurityAgent.Api.Services;

/// <summary>
/// The Caesarea Security Operations Agent. Its whole responsibility is to answer one question
/// asked from another domain - "does an active operation require this area to stay lit?" - by
/// reasoning over records only this service can read, and to answer it without disclosing them.
/// </summary>
public sealed partial class SecurityAssessmentAgent(
    AIProjectClient projectClient,
    ISecurityHubGateway securityHub,
    string modelDeploymentName,
    string agentName,
    TimeSpan requestTimeout,
    ILoggerFactory loggerFactory,
    ILogger<SecurityAssessmentAgent> logger)
{
    private const string Instructions = """
        You are the Caesarea Security Operations Agent.
        Another city domain asks you exactly one thing: whether an active security operation
        requires an area to remain lit. Read the operations with the area security tool, which
        serves only the area you were asked about.
        Then classify the situation (reasonCode) and decide what the asking domain should do
        (recommendation), each from the closed list the response format gives. Several operations
        may overlap, with different windows and notes; use your judgment. Choose
        ContactSecurityDesk when the records are ambiguous, conflicting, or end very soon and a
        human should decide. The asking domain is not cleared for operational detail, and only
        these two choices cross the boundary - unit call signs, authorizing officers,
        classifications, operation identifiers and notes never leave this service.
        """;

    private readonly AIProjectClient _projectClient = projectClient ?? throw new ArgumentNullException(nameof(projectClient));
    private readonly ISecurityHubGateway _securityHub = securityHub ?? throw new ArgumentNullException(nameof(securityHub));
    private readonly string _modelDeploymentName = modelDeploymentName;
    private readonly string _agentName = agentName;
    private readonly TimeSpan _requestTimeout = requestTimeout;
    private readonly ILoggerFactory _loggerFactory = loggerFactory ?? throw new ArgumentNullException(nameof(loggerFactory));
    private readonly ILogger<SecurityAssessmentAgent> _logger = logger ?? throw new ArgumentNullException(nameof(logger));

    /// <summary>
    /// Assesses whether an active security operation requires lighting in an area.
    /// </summary>
    /// <param name="area">The area to assess.</param>
    /// <param name="correlationId">The correlation identifier spanning the request.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>The sanitized assessment that may cross the domain boundary.</returns>
    public async Task<SecurityLightingAssessment> AssessAsync(string area, string correlationId, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(area);
        ArgumentException.ThrowIfNullOrWhiteSpace(correlationId);

        using var timeoutSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutSource.CancelAfter(System.Diagnostics.Debugger.IsAttached ? Timeout.InfiniteTimeSpan : _requestTimeout);

        // One read, one snapshot. The agent reasons over exactly the records the result is
        // computed from, so nothing can be disclosed that was not also checked.
        var status = await _securityHub.GetAreaStatusAsync(area, correlationId, timeoutSource.Token);
        SecurityAgentLog.AssessmentStarted(_logger, area, status.Operations.Count, correlationId);

        #region MULTI_AGENT
        DemoBreakpoints.Pause(DemoSnippets.MultiAgent);

        // A second agent exists because Security is a separate reasoning and permission boundary -
        // not because there is a second Hub. It gets its own instructions, its own tool over its
        // own snapshot, and its own model call; the asking agent never sees any of that.
        var securityTools = new SecurityAreaTools(area, status, correlationId, _loggerFactory.CreateLogger<SecurityAreaTools>());

        AIAgent agent = _projectClient.AsAIAgent(
            options: new ChatClientAgentOptions
            {
                Name = _agentName,
                ChatOptions = new()
                {
                    ModelId = _modelDeploymentName,
                    Instructions = Instructions,
                    Tools =
                    [
                        AIFunctionFactory.Create(
                            securityTools.GetAreaSecurityOperations,
                            SecurityAreaTools.AreaOperationsToolName,
                            "Gets the security operations currently active in the area under assessment.")
                    ]
                }
            },
            loggerFactory: _loggerFactory);
        #endregion

        // Structured output: Agent Framework sends SecurityClassification's JSON schema as the
        // response format and deserializes the reply. The schema shapes the reply; the sanitizer,
        // not the schema, decides what crosses.
        var session = await agent.CreateSessionAsync(timeoutSource.Token);
        var response = await agent.RunAsync<SecurityClassification>(
            $"Does an active security operation require lighting in {area}?",
            session,
            SecurityClassification.SchemaOptions,
            cancellationToken: timeoutSource.Token);

        var classification = SecurityClassification.TryRead(response);
        if (classification is null)
        {
            SecurityAgentLog.ClassificationUnreadable(_logger, area, correlationId);
        }

        var assessment = SecurityAssessmentSanitizer.Sanitize(area, classification, status, _agentName);
        SecurityAgentLog.AssessmentCompleted(_logger, area, assessment.RequiresLighting, assessment.ReasonCode, correlationId);
        return assessment;
    }
}

/// <summary>
/// The Security Agent's own tool over its own snapshot. It is never advertised outside this
/// service, and it serves exactly one area: a model that asks about a different area gets a
/// refusal, not another domain's records.
/// </summary>
public sealed partial class SecurityAreaTools(
    string boundArea,
    SecurityAreaStatus snapshot,
    string correlationId,
    ILogger<SecurityAreaTools> logger)
{
    /// <summary>
    /// The stable name of the Security Agent's restricted read tool.
    /// </summary>
    public const string AreaOperationsToolName = "get_area_security_operations";

    /// <summary>
    /// Gets the security operations active in the area under assessment.
    /// </summary>
    /// <param name="area">The area to query; must be the area under assessment.</param>
    /// <returns>The active operations, including restricted detail.</returns>
    [Description("Gets the security operations currently active in the area under assessment, including restricted operational detail.")]
    public SecurityAreaStatus GetAreaSecurityOperations(
        [Description("The area under assessment.")] string area)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(area);

        if (!string.Equals(area, boundArea, StringComparison.OrdinalIgnoreCase))
        {
            SecurityAgentLog.OutOfScopeAreaRefused(logger, area, boundArea, correlationId);
            throw new ArgumentException(
                $"This assessment covers {boundArea} only. Operations in other areas are out of scope for this request.",
                nameof(area));
        }

        SecurityAgentLog.RestrictedReadInvoked(logger, boundArea, correlationId);
        return snapshot;
    }
}

/// <summary>
/// Turns the agent's classification into the typed result that may cross the boundary. The model
/// selects from a closed set; the decision, the deadline and every word of the public explanation
/// are produced here, from the authoritative records. Nothing the model wrote is forwarded.
/// </summary>
public static class SecurityAssessmentSanitizer
{
    /// <summary>
    /// Builds the sanitized assessment from the agent's classification and the records it read.
    /// </summary>
    /// <param name="area">The area assessed.</param>
    /// <param name="classification">The agent's typed classification, or <see langword="null"/> when its reply could not be read.</param>
    /// <param name="status">The authoritative records the agent reasoned over.</param>
    /// <param name="assessedBy">The consulted agent's name, so the consult is visible in a trace.</param>
    /// <returns>The assessment safe to return across the domain boundary.</returns>
    public static SecurityLightingAssessment Sanitize(
        string area, SecurityClassification? classification, SecurityAreaStatus status, string assessedBy)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(area);
        ArgumentNullException.ThrowIfNull(status);
        ArgumentException.ThrowIfNullOrWhiteSpace(assessedBy);

        // The safety floor is deterministic and the model cannot lower it: if a record says
        // lighting is required, it is required, whatever the classification says. The agent's
        // judgment is allowed to describe the situation, never to switch the lights off.
        var lightingOperations = status.Operations.Where(operation => operation.RequiresLighting).ToArray();
        var requiresLighting = lightingOperations.Length > 0;
        var untilUtc = requiresLighting ? lightingOperations.Max(operation => operation.EndsAt) : (DateTimeOffset?)null;

        var reasonCode = ResolveReasonCode(classification?.ReasonCode, requiresLighting, status.Operations.Count > 0);

        // The recommendation is the agent's own judgment, kept wherever it is compatible with what
        // the records say. It is not, however, allowed to contradict them: "no action required"
        // while an operation requires lighting reads to the asking domain as permission to restore
        // the schedule, and the Operations Agent is instructed not to overrule this advice - so a
        // contradictory selection would travel all the way to the operator as a recommendation to
        // switch a light off under an active operation.
        var recommendation = ResolveRecommendation(classification?.Recommendation, requiresLighting);

        return new SecurityLightingAssessment(
            area,
            requiresLighting,
            untilUtc,
            reasonCode,
            recommendation,
            RenderReason(reasonCode, untilUtc),
            DetailsWithheld: status.Operations.Count > 0,
            assessedBy);
    }

    /// <summary>
    /// Keeps the agent's advice wherever the records permit it, and replaces it where they do not.
    /// The compatibility rule is derived from the verdict rather than from a hand-written table:
    /// while lighting is required, advising no action contradicts it; while it is not required,
    /// advising that the area stay lit until a window ends contradicts a window that is not there.
    /// Everything else - reassess after the window, contact the desk - is a judgment call the agent
    /// is entitled to make, which is the part of this answer a model is actually for.
    /// </summary>
    private static SecurityLightingRecommendation ResolveRecommendation(
        SecurityLightingRecommendation? claimed, bool requiresLighting)
    {
        if (claimed is not { } recommendation)
        {
            return DefaultRecommendation(requiresLighting);
        }

        var contradictsRecords = requiresLighting
            ? recommendation == SecurityLightingRecommendation.NoActionRequired
            : recommendation == SecurityLightingRecommendation.LeaveLitUntilWindowEnds;

        return contradictsRecords ? DefaultRecommendation(requiresLighting) : recommendation;
    }

    private static SecurityLightingRecommendation DefaultRecommendation(bool requiresLighting) =>
        requiresLighting
            ? SecurityLightingRecommendation.LeaveLitUntilWindowEnds
            : SecurityLightingRecommendation.NoActionRequired;

    // The classification may only stand when it agrees with the records; a code that contradicts
    // them is replaced by the one the records support.
    private static SecurityLightingReason ResolveReasonCode(
        SecurityLightingReason? claimed, bool requiresLighting, bool hasOperations)
    {
        var supported = (requiresLighting, hasOperations) switch
        {
            (true, _) => SecurityLightingReason.ActiveOperationRequiresLighting,
            (false, true) => SecurityLightingReason.ActiveOperationWithoutLightingRequirement,
            (false, false) => SecurityLightingReason.NoActiveOperation
        };

        return claimed == supported ? claimed.Value : supported;
    }

    private static string RenderReason(SecurityLightingReason reasonCode, DateTimeOffset? untilUtc) => reasonCode switch
    {
        SecurityLightingReason.ActiveOperationRequiresLighting when untilUtc is { } until =>
            $"An active security operation requires this area to remain lit until {until:u}. Operational details are withheld.",
        SecurityLightingReason.ActiveOperationRequiresLighting =>
            "An active security operation requires this area to remain lit. Operational details are withheld.",
        SecurityLightingReason.ActiveOperationWithoutLightingRequirement =>
            "A security operation is active in this area but does not require lighting. Operational details are withheld.",
        _ => "No active security operation affects lighting in this area."
    };
}

internal static partial class SecurityAgentLog
{
    [LoggerMessage(
        EventId = 1710,
        Level = LogLevel.Information,
        Message = "Security Agent assessing lighting requirement for {Area} over {OperationCount} active operation(s). CorrelationId: {CorrelationId}.")]
    internal static partial void AssessmentStarted(ILogger logger, string area, int operationCount, string correlationId);

    [LoggerMessage(
        EventId = 1711,
        Level = LogLevel.Information,
        Message = "Security Agent assessed {Area}: requiresLighting={RequiresLighting}, reason={ReasonCode}. CorrelationId: {CorrelationId}.")]
    internal static partial void AssessmentCompleted(ILogger logger, string area, bool requiresLighting, SecurityLightingReason reasonCode, string correlationId);

    [LoggerMessage(
        EventId = 1712,
        Level = LogLevel.Information,
        Message = "Security Agent read restricted operations for {Area}. CorrelationId: {CorrelationId}.")]
    internal static partial void RestrictedReadInvoked(ILogger logger, string area, string correlationId);

    [LoggerMessage(
        EventId = 1713,
        Level = LogLevel.Warning,
        Message = "Security Agent refused a read for {RequestedArea}; this assessment is bound to {BoundArea}. CorrelationId: {CorrelationId}.")]
    internal static partial void OutOfScopeAreaRefused(ILogger logger, string requestedArea, string boundArea, string correlationId);

    [LoggerMessage(
        EventId = 1714,
        Level = LogLevel.Warning,
        Message = "Security Agent's classification for {Area} could not be read; the records decide. CorrelationId: {CorrelationId}.")]
    internal static partial void ClassificationUnreadable(ILogger logger, string area, string correlationId);
}
