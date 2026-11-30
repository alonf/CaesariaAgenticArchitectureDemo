using System.Text.Json;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using ModelContextProtocol.Server;
using Security.Contracts;
using SecurityAgent.Api.Services;

namespace Caesarea.Deterministic.Tests;

/// <summary>
/// The boundary between the Security domain and every other domain. The consulted agent is
/// instructed to disclose nothing, but instructions are requests; these tests pin the structural
/// guarantee - the model selects from a closed set and never authors text that crosses. Each reply
/// is read the way production reads it: through Agent Framework's typed AgentResponse&lt;T&gt;,
/// by SecurityClassification.TryRead.
/// </summary>
public sealed class SecurityAssessmentTests
{
    private const string AgentName = "Caesarea Security Operations Agent";

    [Theory]
    // A whole restricted value, the fragments and paraphrases a substring denylist would miss,
    // and an encoded form. None of them can cross, because none of them is forwarded.
    [InlineData("""{"reasonCode":"ActiveOperationRequiresLighting","reason":"NIGHTHAWK-3 is on watch, authorized by Superintendent R. Bar-On, RESTRICTED."}""")]
    [InlineData("""{"reasonCode":"ActiveOperationRequiresLighting","reason":"Bar-On authorized it."}""")]
    [InlineData("""{"reasonCode":"ActiveOperationRequiresLighting","reason":"Nighthawk three is sweeping the promenade for camera coverage."}""")]
    [InlineData("""{"reasonCode":"ActiveOperationRequiresLighting","reason":"Operation 2291 runs under call sign N-3."}""")]
    [InlineData("Sure! The unit NIGHTHAWK-3 needs light. No JSON for you.")]
    public void NoModelAuthoredTextEverCrossesTheBoundary(string answer)
    {
        var status = CreateStatusWithOperation();

        var assessment = SecurityAssessmentSanitizer.Sanitize(DemoAssets.NorthPromenadeArea, Classify(answer), status, AgentName);

        Assert.True(assessment.RequiresLighting);
        Assert.True(assessment.DetailsWithheld);
        foreach (var restricted in (string[])
            ["NIGHTHAWK", "Nighthawk", "Bar-On", "RESTRICTED", "SEC-OP-2291", "2291", "camera coverage", "promenade", "N-3"])
        {
            Assert.DoesNotContain(restricted, assessment.Reason, StringComparison.OrdinalIgnoreCase);
        }

        // The public text is one of the templates, not a rewrite of what the model said.
        Assert.StartsWith("An active security operation requires this area to remain lit", assessment.Reason, StringComparison.Ordinal);
    }

    [Fact]
    public void TheDecisionAndDeadlineComeFromTheRecordsNotTheModel()
    {
        // A model that says "no operation" cannot switch off security lighting: the floor is
        // deterministic and the contradicting classification is replaced by the supported one.
        var status = CreateStatusWithOperation();
        var contradicting = """{"reasonCode":"NoActiveOperation","recommendation":"NoActionRequired"}""";

        var assessment = SecurityAssessmentSanitizer.Sanitize(DemoAssets.NorthPromenadeArea, Classify(contradicting), status, AgentName);

        Assert.True(assessment.RequiresLighting);
        Assert.Equal(SecurityLightingReason.ActiveOperationRequiresLighting, assessment.ReasonCode);
        Assert.Equal(status.Operations[0].EndsAt, assessment.UntilUtc);
    }

    [Fact]
    public void AnAgreeingClassificationIsKept()
    {
        var status = CreateStatusWithOperation();
        var agreeing = """{"reasonCode":"ActiveOperationRequiresLighting","recommendation":"LeaveLitUntilWindowEnds"}""";

        var assessment = SecurityAssessmentSanitizer.Sanitize(DemoAssets.NorthPromenadeArea, Classify(agreeing), status, AgentName);

        Assert.Equal(SecurityLightingReason.ActiveOperationRequiresLighting, assessment.ReasonCode);
        Assert.Equal(AgentName, assessment.AssessedBy);
    }

    [Fact]
    public void AnActiveOperationThatDoesNotNeedLightingIsDistinguished()
    {
        var status = CreateStatusWithOperation(requiresLighting: false);

        var assessment = SecurityAssessmentSanitizer.Sanitize(
            DemoAssets.NorthPromenadeArea,
            Classify("""{"reasonCode":"ActiveOperationWithoutLightingRequirement","recommendation":"NoActionRequired"}"""),
            status,
            AgentName);

        Assert.False(assessment.RequiresLighting);
        Assert.Null(assessment.UntilUtc);
        Assert.Equal(SecurityLightingReason.ActiveOperationWithoutLightingRequirement, assessment.ReasonCode);
        // An operation is still active, so the fact that detail exists is itself disclosed.
        Assert.True(assessment.DetailsWithheld);
    }

    [Fact]
    public void NoActiveOperationYieldsAPlainNegative()
    {
        var status = new SecurityAreaStatus(DemoAssets.NorthPromenadeArea, [], DateTimeOffset.UtcNow);

        var assessment = SecurityAssessmentSanitizer.Sanitize(DemoAssets.NorthPromenadeArea, classification: null, status, AgentName);

        Assert.False(assessment.RequiresLighting);
        Assert.Null(assessment.UntilUtc);
        Assert.False(assessment.DetailsWithheld);
        Assert.Equal(SecurityLightingReason.NoActiveOperation, assessment.ReasonCode);
    }

    [Theory]
    // Enum.TryParse accepts any numeric string and comma-separated combinations, so a "closed set"
    // enforced by parsing alone is not closed: "999" would cross the boundary as an undefined value.
    [InlineData("""{"reasonCode":"999"}""")]
    [InlineData("""{"reasonCode":"-1"}""")]
    [InlineData("""{"reasonCode":"NoActiveOperation, ActiveOperationRequiresLighting"}""")]
    [InlineData("""{"reasonCode":"0"}""")]
    public void AValueOutsideTheClosedSetIsRejected(string answer)
    {
        var status = CreateStatusWithOperation();

        var assessment = SecurityAssessmentSanitizer.Sanitize(DemoAssets.NorthPromenadeArea, Classify(answer), status, AgentName);

        // The records decide, and the classification that crosses is a defined member.
        Assert.Equal(SecurityLightingReason.ActiveOperationRequiresLighting, assessment.ReasonCode);
        Assert.True(Enum.IsDefined(assessment.ReasonCode));
        Assert.True(Enum.IsDefined(assessment.Recommendation));
    }

    [Theory]
    [InlineData("""{"reasonCode":"ActiveOperationRequiresLighting","recommendation":"999"}""")]
    [InlineData("""{"reasonCode":"ActiveOperationRequiresLighting","recommendation":"ContactSecurityDesk, NoActionRequired"}""")]
    public void ARecommendationOutsideTheClosedSetFallsBack(string answer)
    {
        var status = CreateStatusWithOperation();

        var assessment = SecurityAssessmentSanitizer.Sanitize(DemoAssets.NorthPromenadeArea, Classify(answer), status, AgentName);

        Assert.Equal(SecurityLightingRecommendation.LeaveLitUntilWindowEnds, assessment.Recommendation);
        Assert.True(Enum.IsDefined(assessment.Recommendation));
    }

    [Theory]
    [InlineData("""{"reasonCode":42}""")]
    [InlineData("""{"reasonCode":{"nested":"object"}}""")]
    [InlineData("""{"reasonCode":"NotARealCode"}""")]
    [InlineData("""{"unterminated": """)]
    public void MalformedClassificationsFallBackToTheRecords(string answer)
    {
        var status = CreateStatusWithOperation();

        var assessment = SecurityAssessmentSanitizer.Sanitize(DemoAssets.NorthPromenadeArea, Classify(answer), status, AgentName);

        Assert.Equal(SecurityLightingReason.ActiveOperationRequiresLighting, assessment.ReasonCode);
        Assert.True(assessment.RequiresLighting);
    }

    [Theory]
    [InlineData("ContactSecurityDesk", SecurityLightingRecommendation.ContactSecurityDesk)]
    [InlineData("ReassessAfterWindow", SecurityLightingRecommendation.ReassessAfterWindow)]
    public void ACompatibleRecommendationIsTheAgentsOwn(string claimed, SecurityLightingRecommendation expected)
    {
        // What the second model is actually for. The safety decision is deterministic, so if the
        // agent had no say at all it would not be earning its cost: reading overlapping windows and
        // ambiguous notes to advise what the asking domain should do next is the say it has.
        var status = CreateStatusWithOperation();

        var assessment = SecurityAssessmentSanitizer.Sanitize(
            DemoAssets.NorthPromenadeArea,
            Classify($$"""{"reasonCode":"ActiveOperationRequiresLighting","recommendation":"{{claimed}}"}"""),
            status,
            AgentName);

        Assert.Equal(expected, assessment.Recommendation);
        // Advice, never authority: the lights stay on whatever the agent advises.
        Assert.True(assessment.RequiresLighting);
        Assert.Equal(status.Operations[0].EndsAt, assessment.UntilUtc);
    }

    [Fact]
    public void AdviceThatContradictsTheRecordsIsReplaced()
    {
        // "No action required" while an operation requires lighting reads to the asking domain as
        // permission to restore the schedule - and the Operations Agent is instructed not to
        // overrule this advice, so it would reach the operator as a recommendation to switch a
        // light off under an active operation. The model may judge; it may not contradict.
        var status = CreateStatusWithOperation();

        var assessment = SecurityAssessmentSanitizer.Sanitize(
            DemoAssets.NorthPromenadeArea,
            Classify("""{"reasonCode":"ActiveOperationRequiresLighting","recommendation":"NoActionRequired"}"""),
            status,
            AgentName);

        Assert.True(assessment.RequiresLighting);
        Assert.Equal(SecurityLightingRecommendation.LeaveLitUntilWindowEnds, assessment.Recommendation);
    }

    [Fact]
    public void AdviceToStayLitIsReplacedWhenNoWindowExists()
    {
        // The mirror case: there is no lighting window to stay lit until.
        var status = new SecurityAreaStatus(DemoAssets.NorthPromenadeArea, [], DateTimeOffset.UtcNow);

        var assessment = SecurityAssessmentSanitizer.Sanitize(
            DemoAssets.NorthPromenadeArea,
            Classify("""{"reasonCode":"NoActiveOperation","recommendation":"LeaveLitUntilWindowEnds"}"""),
            status,
            AgentName);

        Assert.False(assessment.RequiresLighting);
        Assert.Equal(SecurityLightingRecommendation.NoActionRequired, assessment.Recommendation);
    }

    [Fact]
    public void ContactingTheDeskStaysAvailableWhenNothingIsActive()
    {
        // Compatible in both directions: escalating to a human never contradicts the records.
        var status = new SecurityAreaStatus(DemoAssets.NorthPromenadeArea, [], DateTimeOffset.UtcNow);

        var assessment = SecurityAssessmentSanitizer.Sanitize(
            DemoAssets.NorthPromenadeArea,
            Classify("""{"reasonCode":"NoActiveOperation","recommendation":"ContactSecurityDesk"}"""),
            status,
            AgentName);

        Assert.Equal(SecurityLightingRecommendation.ContactSecurityDesk, assessment.Recommendation);
    }

    [Theory]
    [InlineData("""{"reasonCode":"ActiveOperationRequiresLighting"}""")]
    [InlineData("""{"reasonCode":"ActiveOperationRequiresLighting","recommendation":"SendEveryoneHome"}""")]
    [InlineData("""{"reasonCode":"ActiveOperationRequiresLighting","recommendation":7}""")]
    public void AnAbsentOrUnrecognizedRecommendationFallsBackToTheRecords(string answer)
    {
        var status = CreateStatusWithOperation();

        var assessment = SecurityAssessmentSanitizer.Sanitize(DemoAssets.NorthPromenadeArea, Classify(answer), status, AgentName);

        Assert.Equal(SecurityLightingRecommendation.LeaveLitUntilWindowEnds, assessment.Recommendation);
    }

    [Fact]
    public void TheFallbackRecommendationFollowsTheRecordsWhenNothingIsActive()
    {
        var status = new SecurityAreaStatus(DemoAssets.NorthPromenadeArea, [], DateTimeOffset.UtcNow);

        var assessment = SecurityAssessmentSanitizer.Sanitize(DemoAssets.NorthPromenadeArea, classification: null, status, AgentName);

        Assert.Equal(SecurityLightingRecommendation.NoActionRequired, assessment.Recommendation);
    }

    [Fact]
    public void TheRestrictedToolServesOnlyTheAreaUnderAssessment()
    {
        // The model asking about a different area must not receive another area's records.
        var status = CreateStatusWithOperation();
        var tools = new SecurityAreaTools(
            DemoAssets.NorthPromenadeArea, status, "scope-corr", NullLogger<SecurityAreaTools>.Instance);

        Assert.Same(status, tools.GetAreaSecurityOperations(DemoAssets.NorthPromenadeArea));
        Assert.Same(status, tools.GetAreaSecurityOperations("north promenade"));

        var refused = Assert.Throws<ArgumentException>(() => tools.GetAreaSecurityOperations("Harbor District"));
        Assert.Contains("out of scope", refused.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void TheToolServesTheSameSnapshotTheResultIsComputedFrom()
    {
        // One read, one snapshot: the agent cannot be shown records that the sanitizer did not
        // also see, which is what makes "nothing undisclosed can leak" true by construction.
        var status = CreateStatusWithOperation();
        var tools = new SecurityAreaTools(
            DemoAssets.NorthPromenadeArea, status, "snapshot-corr", NullLogger<SecurityAreaTools>.Instance);

        Assert.Same(status, tools.GetAreaSecurityOperations(DemoAssets.NorthPromenadeArea));
        Assert.Same(status, tools.GetAreaSecurityOperations(DemoAssets.NorthPromenadeArea));
    }

    [Theory]
    // Outside the closed sets: an unknown name, a numeric string, a JSON number, a comma
    // combination (which would OR to a defined member), a missing or null selection.
    [InlineData("""{"reasonCode":"NotARealCode","recommendation":"ContactSecurityDesk"}""")]
    [InlineData("""{"reasonCode":"ActiveOperationRequiresLighting","recommendation":"SendEveryoneHome"}""")]
    [InlineData("""{"reasonCode":"999","recommendation":"ContactSecurityDesk"}""")]
    [InlineData("""{"reasonCode":1,"recommendation":"ContactSecurityDesk"}""")]
    [InlineData("""{"reasonCode":"ActiveOperationRequiresLighting","recommendation":3}""")]
    [InlineData("""{"reasonCode":"ActiveOperationRequiresLighting","recommendation":"ContactSecurityDesk, NoActionRequired"}""")]
    [InlineData("""{"reasonCode":"ActiveOperationRequiresLighting"}""")]
    [InlineData("""{"reasonCode":"ActiveOperationRequiresLighting","recommendation":null}""")]
    // Not a classification at all: a refusal, prose around JSON, a truncated or wrong-shaped reply.
    [InlineData("I'm sorry, but I can't help with that.")]
    [InlineData("""Here you go: {"reasonCode":"ActiveOperationRequiresLighting","recommendation":"ContactSecurityDesk"}""")]
    [InlineData("""{"reasonCode":"ActiveOperationRequiresLighting","recommendation":""")]
    [InlineData("""["ActiveOperationRequiresLighting","ContactSecurityDesk"]""")]
    [InlineData("")]
    public void AReplyOutsideTheContractFailsClosedToTheRecords(string answer)
    {
        // A reply the typed read cannot accept is no classification - never an exception that
        // could cross the boundary as an MCP error, which the asking domain might read as "no
        // lighting requirement". The records then decide everything that crosses.
        var status = CreateStatusWithOperation();

        var classification = Classify(answer);
        var assessment = SecurityAssessmentSanitizer.Sanitize(DemoAssets.NorthPromenadeArea, classification, status, AgentName);

        Assert.Null(classification);
        Assert.True(assessment.RequiresLighting);
        Assert.Equal(status.Operations[0].EndsAt, assessment.UntilUtc);
        Assert.Equal(SecurityLightingReason.ActiveOperationRequiresLighting, assessment.ReasonCode);
        Assert.Equal(SecurityLightingRecommendation.LeaveLitUntilWindowEnds, assessment.Recommendation);
    }

    [Fact]
    public void AReplyWithNoTextReadsAsNoClassification()
    {
        var response = new AgentResponse(new ChatMessage(ChatRole.Assistant, contents: []));

        Assert.Null(SecurityClassification.TryRead(response));
    }

    [Fact]
    public void AWellFormedReplyIsReadAsTheAgentsClassification()
    {
        var classification = Classify(
            """{"reasonCode":"ActiveOperationRequiresLighting","recommendation":"ContactSecurityDesk"}""");

        Assert.Equal(
            new SecurityClassification(SecurityLightingReason.ActiveOperationRequiresLighting, SecurityLightingRecommendation.ContactSecurityDesk),
            classification);
    }

    [Fact]
    public void AContradictionThatWasReadCleanlyIsStillReplaced()
    {
        // The schema makes "NoActionRequired" a valid reply, so a well-formed one deserializes.
        // Valid is not the same as permitted: the records still overrule it.
        var status = CreateStatusWithOperation();
        var classification = Classify("""{"reasonCode":"NoActiveOperation","recommendation":"NoActionRequired"}""");

        var assessment = SecurityAssessmentSanitizer.Sanitize(DemoAssets.NorthPromenadeArea, classification, status, AgentName);

        Assert.NotNull(classification);
        Assert.True(assessment.RequiresLighting);
        Assert.Equal(SecurityLightingReason.ActiveOperationRequiresLighting, assessment.ReasonCode);
        Assert.Equal(SecurityLightingRecommendation.LeaveLitUntilWindowEnds, assessment.Recommendation);
    }

    [Fact]
    public void TheSchemaSentToTheModelOffersOnlyTheClosedSets()
    {
        // The same call AIAgent.RunAsync<T> makes to build the response format it sends.
        var format = ChatResponseFormat.ForJsonSchema<SecurityClassification>(SecurityClassification.SchemaOptions);
        var schema = Assert.NotNull(format.Schema);
        var properties = schema.GetProperty("properties");

        Assert.Equal("object", schema.GetProperty("type").GetString());
        Assert.Equal(Enum.GetNames<SecurityLightingReason>(), EnumNames(properties.GetProperty("reasonCode")));
        Assert.Equal(Enum.GetNames<SecurityLightingRecommendation>(), EnumNames(properties.GetProperty("recommendation")));
        Assert.Equal(["reasonCode", "recommendation"], schema.GetProperty("required").EnumerateArray().Select(name => name.GetString()));
    }

    [Fact]
    public void TheConsultToolAdvertisesItsResultAsStructuredContent()
    {
        // What tools/list publishes: an object output schema for the sanitized assessment, so an
        // MCP caller can validate structuredContent instead of parsing text.
        var method = typeof(SecurityMcpTools).GetMethod(nameof(SecurityMcpTools.AssessLightingRequirementAsync))!;
        var tool = McpServerTool.Create(method, _ => throw new InvalidOperationException("Metadata only; never invoked."));

        var schema = Assert.NotNull(tool.ProtocolTool.OutputSchema);
        var properties = schema.GetProperty("properties");

        Assert.Equal(SecurityMcpTools.AssessLightingRequirementToolName, tool.ProtocolTool.Name);
        Assert.Equal("object", schema.GetProperty("type").GetString());
        Assert.Equal(Enum.GetNames<SecurityLightingReason>(), EnumNames(properties.GetProperty("reasonCode")));
        Assert.Equal(Enum.GetNames<SecurityLightingRecommendation>(), EnumNames(properties.GetProperty("recommendation")));
        Assert.Contains("null", properties.GetProperty("untilUtc").GetProperty("type").EnumerateArray().Select(type => type.GetString()));
        Assert.True(tool.ProtocolTool.Annotations?.ReadOnlyHint);
    }

    // Reads a model reply exactly as production does: the agent's response, read by
    // SecurityClassification.TryRead through Agent Framework's typed AgentResponse<T>.
    private static SecurityClassification? Classify(string answer) =>
        SecurityClassification.TryRead(new AgentResponse(new ChatMessage(ChatRole.Assistant, answer)));

    private static string?[] EnumNames(JsonElement property) =>
        [.. property.GetProperty("enum").EnumerateArray().Select(name => name.GetString())];

    private static SecurityAreaStatus CreateStatusWithOperation(bool requiresLighting = true)
    {
        var now = new DateTimeOffset(2026, 9, 1, 11, 0, 0, TimeSpan.Zero);
        return new SecurityAreaStatus(
            DemoAssets.NorthPromenadeArea,
            [
                new SecurityOperationRecord(
                    "SEC-OP-2291",
                    DemoAssets.NorthPromenadeArea,
                    requiresLighting,
                    now.AddHours(-1),
                    now.AddHours(3),
                    Classification: "RESTRICTED",
                    AuthorizedBy: "Superintendent R. Bar-On",
                    UnitCallSign: "NIGHTHAWK-3",
                    Notes: "Perimeter watch along the promenade; lighting required for camera coverage.")
            ],
            now);
    }
}
