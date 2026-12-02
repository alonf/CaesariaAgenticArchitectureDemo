namespace OperationsAgent.Contracts;

/// <summary>
/// Asks the general Caesarea Operations Agent a question.
/// </summary>
/// <param name="Question">The operator's natural-language question.</param>
/// <param name="SessionId">The conversational session to continue, or <see langword="null"/> to start a new one.</param>
public sealed record OperationsAgentRequest(string Question, string? SessionId = null);

/// <summary>
/// Describes one tool call the model requested during an agent run, and what became of it. Safe
/// execution metadata only: tool name, validated arguments and outcome, never hidden reasoning or
/// prompts. A request is not an execution - the whole point of the approval stages is that some
/// requested calls never run - so the outcome is part of the record rather than assumed.
/// </summary>
/// <param name="ToolName">The stable tool name the model requested.</param>
/// <param name="Arguments">The validated tool arguments as compact JSON.</param>
/// <param name="Status">What the pipeline actually did with the request.</param>
public sealed record OperationsAgentToolCall(
    string ToolName,
    string Arguments,
    OperationsAgentToolCallStatus Status = OperationsAgentToolCallStatus.Requested);

/// <summary>
/// What became of a tool call the model requested.
/// </summary>
public enum OperationsAgentToolCallStatus
{
    /// <summary>The model asked for the call; no outcome was observed for it.</summary>
    Requested,

    /// <summary>The call ran and returned its result to the model.</summary>
    Completed,

    /// <summary>The operator declined the protected capability, so it never ran.</summary>
    Denied,

    /// <summary>The call ran and threw.</summary>
    Failed
}

/// <summary>
/// One consultation of another domain's agent across a service boundary, delegated as a task
/// rather than called as a tool.
/// <para>
/// The card fields are here because they are the point: the operator sees which agent was
/// consulted, who runs it and which declared skill was used - a relationship with a named peer,
/// not an anonymous endpoint. The answer is that peer's own words, which is safe here precisely
/// because the peer never held anything it was not allowed to say.
/// </para>
/// </summary>
/// <param name="AgentName">The consulted agent's published name.</param>
/// <param name="Provider">The organization that runs it, from its card.</param>
/// <param name="SkillId">
/// The skill the peer advertised on its card. A2A does not report which skill actually served a
/// task, so this is what was declared, not what was observed - the UI says "advertised" for that
/// reason.
/// </param>
/// <param name="SkillDescription">
/// That skill as the peer describes it - including what it says it will not disclose. This is the
/// point of discovery: the caller learns the boundary from the card before asking, instead of
/// meeting it as a refusal at runtime.
/// </param>
/// <param name="Transport">The boundary the consultation crossed.</param>
/// <param name="Question">The task the Operations Agent delegated.</param>
/// <param name="Answer">The peer's answer, in its own words.</param>
/// <param name="Failure">Why the peer could not be consulted, when it could not.</param>
public sealed record OperationsAgentRemoteConsult(
    string AgentName,
    string Provider,
    string SkillId,
    string SkillDescription,
    string Transport,
    string Question,
    string Answer,
    string? Failure);

/// <summary>
/// One consultation of another domain's agent, as it may be shown to the operator. Only the
/// specialist's sanitized judgment crosses: its identity, its verdict and the advice it gave.
/// The restricted records behind that judgment never leave the domain that owns them, so this
/// carries the specialist's typed answer rather than arbitrary tool-result text.
/// </summary>
/// <param name="ToolName">The capability through which the specialist was consulted.</param>
/// <param name="AssessedBy">The consulted agent's name, so the delegation is visible in a trace.</param>
/// <param name="Area">The area the specialist was asked about.</param>
/// <param name="RequiresLighting">The specialist's verdict.</param>
/// <param name="UntilUtc">When the requirement ends, when the specialist stated a deadline.</param>
/// <param name="ReasonCode">The closed-set classification the specialist selected.</param>
/// <param name="Recommendation">What the specialist advised the asking domain to do.</param>
/// <param name="Reason">The specialist's public explanation.</param>
/// <param name="DetailsWithheld">Whether operational detail exists that was deliberately not disclosed.</param>
/// <param name="Status">
/// How the consultation ended. <see cref="OperationsAgentToolCallStatus.Completed"/> means the
/// fields above carry the specialist's judgment; any other value means the specialist was asked
/// and no judgment crossed the boundary, so the verdict fields are empty.
/// </param>
public sealed record OperationsAgentDelegation(
    string ToolName,
    string AssessedBy,
    string Area,
    bool RequiresLighting,
    DateTimeOffset? UntilUtc,
    string ReasonCode,
    string Recommendation,
    string Reason,
    bool DetailsWithheld,
    OperationsAgentToolCallStatus Status = OperationsAgentToolCallStatus.Completed);

/// <summary>
/// Well-known tool names the general agent exposes, shared so UI code never hard-codes them.
/// </summary>
public static class OperationsAgentToolNames
{
    /// <summary>The on-demand organizational work-knowledge search tool.</summary>
    public const string SearchWorkKnowledge = "search_work_knowledge";

    /// <summary>The skill-loading tool contributed by the agent skills provider.</summary>
    public const string LoadSkill = "load_skill";

    /// <summary>The MCP write tool that restores a streetlight to scheduled mode after approval.</summary>
    public const string RestoreScheduledMode = "restore_scheduled_mode";

    /// <summary>
    /// The tool that starts the governed remediation workflow. From the Workflow stage this
    /// replaces the agent's direct write: the agent requests the operation, the workflow owns it.
    /// </summary>
    public const string StartRestoreLightingOperation = "start_restore_lighting_operation";

    /// <summary>
    /// The sensitive administrative capability the model may select for itself: filing a
    /// maintenance work item. Wrapped so a supervisor approves before it runs.
    /// </summary>
    public const string CreateMaintenanceWorkItem = "create_maintenance_work_item";

    /// <summary>
    /// The read-only partner of the maintenance capability: an incident the Command Center already
    /// tracks, looked up so existing work is found before new work is filed.
    /// </summary>
    public const string GetIncident = "get_incident";

    /// <summary>
    /// The cross-domain consult: asks the Security Operations Agent whether an active operation
    /// requires an area to stay lit. The answer is a sanitized judgment, never the records.
    /// </summary>
    public const string AssessLightingRequirement = "assess_lighting_requirement";
}

/// <summary>
/// Reports whether the agent may consult the Security Operations Agent.
/// </summary>
/// <param name="Enabled">Whether the consult is available for subsequent runs.</param>
public sealed record OperationsAgentSecurityConsultStatus(bool Enabled);

/// <summary>
/// One decision awaiting the operator, from whichever control point raised it: a tool paused
/// mid-execution (MCP MRTR), an approval node inside the remediation workflow, or the framework
/// intercepting a protected capability the model selected. In every case nothing has happened yet
/// and nothing will until the operator answers.
/// </summary>
/// <param name="Id">The pending approval identifier.</param>
/// <param name="Message">The question the tool asked the operator.</param>
/// <param name="RequestedAt">When the tool paused for input.</param>
/// <param name="CorrelationId">The correlation identifier of the agent run that paused.</param>
/// <param name="ControlPoint">Which control point raised the request, so the operator is told what they are answering.</param>
/// <param name="ToolName">The capability awaiting a decision, when the control point names one.</param>
/// <param name="ToolArguments">The arguments that capability would run with, when they are known.</param>
public sealed record OperationsAgentPendingApproval(
    string Id,
    string Message,
    DateTimeOffset RequestedAt,
    string CorrelationId,
    OperationsAgentControlPoint ControlPoint = OperationsAgentControlPoint.InteractiveInput,
    string? ToolName = null,
    IReadOnlyList<OperationsAgentToolArgument>? ToolArguments = null);

/// <summary>
/// One argument of a capability awaiting approval, carried as a name and a value rather than a
/// flattened string. Values are model-controlled: a summary containing "fault, assetId: L-999"
/// reads exactly like a second argument once joined, which would let the display suggest a call
/// the operator is not actually approving.
/// </summary>
/// <param name="Name">The argument name as the capability declares it.</param>
/// <param name="Value">The value the model supplied, rendered as text.</param>
public sealed record OperationsAgentToolArgument(string Name, string Value);

/// <summary>
/// The control point that paused for the operator. Three different mechanisms raise the same
/// prompt, and which one it is carries the whole lesson of stages 7 to 9 - so it is stated in the
/// contract rather than inferred from whatever the UI happens to be doing at the time.
/// </summary>
public enum OperationsAgentControlPoint
{
    /// <summary>An MCP tool paused mid-call for input it needs (MRTR).</summary>
    InteractiveInput,

    /// <summary>An approval node inside the remediation workflow.</summary>
    WorkflowGate,

    /// <summary>The framework intercepted a protected capability the model selected.</summary>
    ToolApproval
}

/// <summary>
/// The operator's answer to a pending interactive-input request.
/// </summary>
/// <param name="Approved"><see langword="true"/> to let the paused tool proceed; <see langword="false"/> to cancel it.</param>
public sealed record OperationsAgentApprovalDecision(bool Approved);

/// <summary>
/// Requests one run of the explicit remediation workflow.
/// </summary>
/// <param name="AssetId">The streetlight asset to remediate.</param>
public sealed record OperationsAgentRemediationRequest(string AssetId);

/// <summary>
/// One logical step of a remediation workflow run - validate, policy, approval, execute, verify,
/// workitem, or complete - with the same meaning whichever definition ran it.
/// </summary>
/// <param name="ExecutorId">The logical step that ran (validate, policy, approval, execute, verify, workitem, complete).</param>
/// <param name="Status">The step's semantic outcome: Running, Waiting (the approval gate is
/// parked with the operator), Completed, Declined (the operator refused the gate), Skipped
/// (nothing executed), Unresolved (verification found the anomaly still standing), or Failed.</param>
/// <param name="At">When the step reached this status.</param>
/// <param name="Detail">A short human-readable note about what the step decided or did.</param>
public sealed record OperationsAgentWorkflowStep(
    string ExecutorId,
    string Status,
    DateTimeOffset At,
    string? Detail);

/// <summary>
/// Which definition of the remediation workflow runs: the graph built in C#, or the declarative
/// YAML file executed by the declarative workflow runtime. Both call the same step library through
/// the same host, so the choice changes the orchestration's expression, never its rules.
/// </summary>
public enum OperationsAgentWorkflowDefinitionMode
{
    /// <summary>The code-built <c>WorkflowBuilder</c> graph.</summary>
    Code,

    /// <summary>The declarative YAML workflow, loaded from disk on every run.</summary>
    Yaml
}

/// <summary>
/// Reports the presenter-selected remediation workflow definition.
/// </summary>
/// <param name="Mode">The definition used by subsequent remediation runs.</param>
public sealed record OperationsAgentWorkflowDefinitionModeStatus(OperationsAgentWorkflowDefinitionMode Mode);

/// <summary>
/// Where a remediation run keeps its state, and so whether it survives the Operations Agent
/// process. Durability is about where state is stored, not about the host: the same workflow, in
/// the same process, either lives only in memory or checkpoints every superstep to a file store.
/// </summary>
public enum OperationsAgentWorkflowDurabilityMode
{
    /// <summary>The run lives only in this process's memory; a restart loses it.</summary>
    InMemory,

    /// <summary>
    /// The run checkpoints every superstep to a file store, beside the host's own record of it, so
    /// a run waiting for approval is resumed at the same gate after a restart.
    /// </summary>
    Checkpointed
}

/// <summary>
/// Reports the presenter-selected remediation workflow durability.
/// </summary>
/// <param name="Mode">The durability used by subsequent remediation runs.</param>
public sealed record OperationsAgentWorkflowDurabilityModeStatus(OperationsAgentWorkflowDurabilityMode Mode);

/// <summary>
/// Marks a run that was resumed from its checkpoint after the Operations Agent restarted.
/// </summary>
/// <param name="CheckpointId">The checkpoint the run was resumed from: the one taken at its approval gate.</param>
/// <param name="ResumedAt">When the restarted service resumed the run.</param>
/// <param name="CurrentFileHash">For a YAML run, the content hash of the file on disk when the run was
/// resumed. The run keeps the snapshot it started with; a different hash here means the file changed
/// while the service was down.</param>
public sealed record OperationsAgentWorkflowResume(
    string CheckpointId,
    DateTimeOffset ResumedAt,
    string? CurrentFileHash = null);

/// <summary>
/// Identifies exactly which definition a run used or a diagram shows. For the YAML definition the
/// file, its last write time and a short content hash are part of the record, so an edit made on
/// disk without a rebuild is visible on screen.
/// </summary>
/// <param name="Mode">The definition mode.</param>
/// <param name="FilePath">The YAML file that was loaded, for the YAML mode.</param>
/// <param name="LastWriteTimeUtc">When that file was last written, for the YAML mode.</param>
/// <param name="ContentHash">A short SHA-256 prefix of the bytes that were loaded, for the YAML mode.</param>
/// <param name="LoadedAtUtc">When the host read the file, for the YAML mode.</param>
public sealed record OperationsAgentWorkflowDefinitionSource(
    OperationsAgentWorkflowDefinitionMode Mode,
    string? FilePath = null,
    DateTimeOffset? LastWriteTimeUtc = null,
    string? ContentHash = null,
    DateTimeOffset? LoadedAtUtc = null);

/// <summary>
/// One edge between two logical steps of the remediation workflow.
/// </summary>
/// <param name="From">The step the edge leaves.</param>
/// <param name="To">The step the edge enters.</param>
/// <param name="Conditional">Whether the edge is taken only when its condition holds.</param>
public sealed record OperationsAgentWorkflowEdge(string From, string To, bool Conditional);

/// <summary>
/// A maintenance work item raised by the remediation workflow's failure branch.
/// </summary>
/// <param name="WorkItemId">The stable work item identifier.</param>
/// <param name="AssetId">The asset needing maintenance.</param>
/// <param name="Summary">Why the automated correction did not resolve the anomaly.</param>
/// <param name="CreatedAt">When the work item was raised.</param>
/// <param name="CorrelationId">The correlation identifier of the workflow run that raised it.</param>
public sealed record MaintenanceWorkItem(
    string WorkItemId,
    string AssetId,
    string Summary,
    DateTimeOffset CreatedAt,
    string CorrelationId);

/// <summary>
/// The outcome of one remediation workflow run. "A command ran" and "the city is in the state it
/// should be" are separate facts: a correction can execute and still leave the asset wrong, and a
/// run can fail after a command already changed something.
/// </summary>
/// <param name="RunId">The run identifier.</param>
/// <param name="AssetId">The asset the run is remediating.</param>
/// <param name="CorrelationId">The correlation identifier of the request that started the run, so a caller can find its own run.</param>
/// <param name="Completed">Whether the run has finished (successfully or not).</param>
/// <param name="CommandExecuted">Whether a command actually changed the asset.</param>
/// <param name="Resolved">Whether the asset ended in its effective target state, as verified by a re-read.</param>
/// <param name="Status">The run status: Running, Succeeded, Unresolved, Failed, or Cancelled.</param>
/// <param name="Summary">The projector-friendly outcome summary.</param>
/// <param name="WorkItemId">The maintenance work item raised by the failure branch, if any.</param>
/// <param name="Steps">The steps of the run, in execution order, one row per logical step.</param>
/// <param name="Definition">The definition the run executed, fixed when it started.</param>
/// <param name="Transitions">The edges the run actually traversed so far, in order.</param>
/// <param name="Durability">Where the run keeps its state, fixed when it started.</param>
/// <param name="Resume">Set when the run was resumed from its checkpoint after a restart.</param>
public sealed record OperationsAgentWorkflowRunReport(
    string RunId,
    string AssetId,
    string CorrelationId,
    bool Completed,
    bool CommandExecuted,
    bool Resolved,
    string Status,
    string Summary,
    string? WorkItemId,
    IReadOnlyList<OperationsAgentWorkflowStep> Steps,
    OperationsAgentWorkflowDefinitionSource? Definition = null,
    IReadOnlyList<OperationsAgentWorkflowEdge>? Transitions = null,
    OperationsAgentWorkflowDurabilityMode Durability = OperationsAgentWorkflowDurabilityMode.InMemory,
    OperationsAgentWorkflowResume? Resume = null);

/// <summary>
/// The remediation workflow definition the next run would execute: its diagram, its logical
/// topology, and the declarative YAML file as it stands on disk now.
/// </summary>
/// <param name="Source">Which definition this is; for YAML, the file, write time and hash that were loaded.</param>
/// <param name="Mermaid">The logical diagram: generated by the workflow visualizer from the code-built graph,
/// or derived from the YAML file's steps and condition groups. Empty when the YAML was rejected.</param>
/// <param name="Edges">The logical edges the diagram draws, so a run's path can be projected onto it.</param>
/// <param name="Yaml">The declarative YAML file's content.</param>
/// <param name="EngineMermaid">The declarative runtime's own generated graph for the YAML file, every
/// synthetic node included, when the YAML definition is selected and valid.</param>
/// <param name="Error">Why the YAML definition was rejected, when it was; a rejected file never runs.</param>
/// <param name="Durability">The durability the next run would use.</param>
/// <param name="ServiceStartedAt">When this Operations Agent process started, so a caller following
/// a run can tell "the run is gone because the service restarted" from any other absence.</param>
public sealed record OperationsAgentWorkflowDefinition(
    OperationsAgentWorkflowDefinitionSource Source,
    string Mermaid,
    IReadOnlyList<OperationsAgentWorkflowEdge> Edges,
    string Yaml,
    string? EngineMermaid = null,
    string? Error = null,
    OperationsAgentWorkflowDurabilityMode Durability = OperationsAgentWorkflowDurabilityMode.InMemory,
    DateTimeOffset? ServiceStartedAt = null);

/// <summary>
/// Identifies where the agent's streetlight tool comes from for a run.
/// </summary>
public enum OperationsAgentToolSource
{
    /// <summary>The tool is a local function compiled into the agent service.</summary>
    Local,

    /// <summary>The tool is discovered at runtime from the Energy Hub's MCP server.</summary>
    Mcp
}

/// <summary>
/// Reports the presenter-selected tool source.
/// </summary>
/// <param name="Source">The tool source used for subsequent agent runs.</param>
public sealed record OperationsAgentToolSourceStatus(OperationsAgentToolSource Source);

/// <summary>
/// Identifies which habitat answers the Command Center's agent questions.
/// </summary>
public enum OperationsAgentHabitat
{
    /// <summary>The Aspire-composed Operations Agent running in this process on the laptop.</summary>
    Local,

    /// <summary>
    /// The same agent code deployed to Microsoft Foundry's hosted runtime: the platform owns the
    /// endpoint, the identity and the session, the Energy Hub it reads is the cloud one, and Work
    /// IQ reads the caller's own Microsoft 365.
    /// </summary>
    FoundryHosted
}

/// <summary>
/// Reports the presenter-selected agent habitat.
/// </summary>
/// <param name="Habitat">The habitat that answers subsequent Command Center questions.</param>
public sealed record OperationsAgentHabitatStatus(OperationsAgentHabitat Habitat);

/// <summary>
/// One skill the agent could discover during a run. Skills are documented procedures - versioned,
/// expert-authored, auditable text - that the agent loads on demand; the trace shows which were
/// advertised and which the model actually loaded.
/// </summary>
/// <param name="Name">The stable skill name, for example streetlight-investigation.</param>
/// <param name="Description">The advertised skill description.</param>
/// <param name="Loaded">Whether the model loaded the full skill body during the run.</param>
public sealed record OperationsAgentSkill(string Name, string Description, bool Loaded);

/// <summary>
/// One piece of work evidence the knowledge search returned during an agent run. This is a
/// retrieval trace: it records what the search found, which is not the same claim as what the
/// agent cited - the model may examine a result and discard it as irrelevant.
/// </summary>
/// <param name="Id">The stable, human-citable evidence identifier, for example a work-order number.</param>
/// <param name="SourceType">The evidence kind, for example "Work order" or "Technician note".</param>
/// <param name="Title">The evidence title.</param>
/// <param name="Summary">The evidence content relevant to operational reasoning.</param>
/// <param name="OccurredAt">When the evidence was produced.</param>
/// <param name="SourceLabel">The provenance label, for example "Simulated work knowledge".</param>
/// <param name="SourceUri">A link to the original item when the provider has one, otherwise <see langword="null"/>.</param>
public sealed record OperationsAgentEvidence(
    string Id,
    string SourceType,
    string Title,
    string Summary,
    DateTimeOffset OccurredAt,
    string SourceLabel,
    string? SourceUri);

/// <summary>
/// One closed case the agent's memory recalled during a run. Recall is a hypothesis trace: it
/// records what past experience the agent was reminded of, which is never evidence about the
/// current asset.
/// </summary>
/// <param name="CaseId">The stable case identifier, for example CASE-1.</param>
/// <param name="AssetId">The asset the recalled case concerned.</param>
/// <param name="Symptom">The observed symptom that opened the recalled case.</param>
/// <param name="Resolution">The conclusion the recalled case closed with.</param>
/// <param name="ClosedAt">When the recalled case was closed.</param>
public sealed record OperationsAgentRecalledCase(
    string CaseId,
    string AssetId,
    string Symptom,
    string Resolution,
    DateTimeOffset ClosedAt);

/// <summary>
/// Asks the agent service to record a closed case in its memory.
/// </summary>
/// <param name="AssetId">The asset the case concerned.</param>
/// <param name="Symptom">The observed symptom that opened the case.</param>
/// <param name="Resolution">The closing conclusion, typically assembled from the agent's answer.</param>
public sealed record OperationsAgentCloseCaseRequest(string AssetId, string Symptom, string Resolution);

/// <summary>
/// Reports the current state of the agent's case memory.
/// </summary>
/// <param name="Cases">The closed cases the memory holds, newest first.</param>
public sealed record OperationsAgentCaseMemoryStatus(IReadOnlyList<OperationsAgentRecalledCase> Cases);

/// <summary>
/// Returns the general agent's answer, safe execution metadata, and request correlation metadata.
/// </summary>
/// <param name="AgentName">The stable name of the general operations agent.</param>
/// <param name="Answer">The agent's natural-language answer.</param>
/// <param name="SessionId">The conversational session a follow-up question can continue.</param>
/// <param name="ToolCalls">The tool calls the model requested during the run, in order, each with what became of it.</param>
/// <param name="Evidence">The work evidence the knowledge search returned during the run, deduplicated by identifier.</param>
/// <param name="RecalledCases">The closed cases the agent's memory recalled during the run.</param>
/// <param name="Skills">The skills advertised to the agent during the run and whether each was loaded.</param>
/// <param name="ToolSource">Where the streetlight tool came from for this run.</param>
/// <param name="ModelRoundTrips">The number of model round trips the run required.</param>
/// <param name="CorrelationId">The correlation identifier spanning the request and tool call.</param>
/// <param name="Delegations">The other-domain agents consulted during the run, with the sanitized judgment each returned.</param>
/// <param name="RemoteConsult">The peer agent consulted across a service boundary for this request, when one was.</param>
public sealed record OperationsAgentResponse(
    string AgentName,
    string Answer,
    string SessionId,
    IReadOnlyList<OperationsAgentToolCall> ToolCalls,
    IReadOnlyList<OperationsAgentEvidence> Evidence,
    IReadOnlyList<OperationsAgentRecalledCase> RecalledCases,
    IReadOnlyList<OperationsAgentSkill> Skills,
    OperationsAgentToolSource ToolSource,
    int ModelRoundTrips,
    string CorrelationId,
    IReadOnlyList<OperationsAgentDelegation>? Delegations = null,
    OperationsAgentRemoteConsult? RemoteConsult = null);
