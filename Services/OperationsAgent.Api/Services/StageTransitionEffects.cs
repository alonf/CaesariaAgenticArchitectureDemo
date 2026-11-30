namespace OperationsAgent.Api.Services;

/// <summary>
/// Applies the side effects of a demo stage transition. Going backward fully restores the earlier
/// composition: pending interactive-input requests composed at a higher stage are cancelled (they
/// can never be approved and executed at a lower one), the tool source returns to the local
/// function below the MCP stage, so re-entering MCP Tools starts from LOCAL as the lecture beat
/// expects, and the workflow definition and durability return to code-built and in memory below Workflow.
/// </summary>
public sealed partial class StageTransitionEffects(
    PendingApprovalStore pendingApprovals,
    ToolSourceSwitch toolSourceSwitch,
    AgentHabitatSwitch habitatSwitch,
    RemediationWorkflowService remediationWorkflow,
    WorkflowDefinitionSwitch workflowDefinition,
    WorkflowDurabilitySwitch workflowDurability,
    SecurityConsultSwitch securityConsult,
    SecurityAgentWarmup securityAgentWarmup,
    WorkforceAgentWarmup workforceAgentWarmup,
    ILogger<StageTransitionEffects> logger)
{
    /// <summary>
    /// Applies the transition effects of a stage change.
    /// </summary>
    /// <param name="previous">The stage before the transition.</param>
    /// <param name="current">The stage after the transition.</param>
    public void Apply(DemoStage previous, DemoStage current)
    {
        // The consulted agent runs in its own process and does not know the stage. Waking its
        // credential here buys the lead time between reaching the stage and the first consult.
        if (current >= DemoStage.MultiAgent)
        {
            securityAgentWarmup.EnsureStarted();
        }

        if (current >= DemoStage.A2ADelegation)
        {
            workforceAgentWarmup.EnsureStarted();
        }

        // Moving forward mostly adds capabilities, with one exception: the direct write lives in a
        // window that Workflow closes, because the governed operation replaces it. A confirmation
        // parked before the crossing would otherwise still be answerable afterwards and would
        // perform exactly the write this stage took away.
        if (previous < DemoStage.Workflow && current >= DemoStage.Workflow)
        {
            var refused = pendingApprovals.RefuseByControlPoint(OperationsAgentControlPoint.InteractiveInput);

            if (refused > 0)
            {
                StageTransitionLog.InteractiveInputWithdrawn(logger, refused, current);
            }
        }

        if (current >= previous)
        {
            return;
        }

        pendingApprovals.CancelAll();

        // A remediation run composed at the Workflow stage must not go on executing below it -
        // including a run on the automatic branch that never parked an approval.
        if (current < DemoStage.Workflow)
        {
            remediationWorkflow.CancelActiveRuns();
        }

        // Re-entering Workflow starts from the code-built graph, so the flip to YAML is always a
        // live beat rather than a leftover of an earlier rehearsal.
        if (current < DemoStage.Workflow && workflowDefinition.Current != OperationsAgentWorkflowDefinitionMode.Code)
        {
            workflowDefinition.Current = OperationsAgentWorkflowDefinitionMode.Code;
            StageTransitionLog.WorkflowDefinitionReset(logger, current);
        }

        // And from in memory, so the crash that loses the run is always shown before the one that
        // does not.
        if (current < DemoStage.Workflow && workflowDurability.Current != OperationsAgentWorkflowDurabilityMode.InMemory)
        {
            workflowDurability.Current = OperationsAgentWorkflowDurabilityMode.InMemory;
            StageTransitionLog.WorkflowDurabilityReset(logger, current);
        }

        // Re-entering MultiAgent starts with the consult off, so the contrast beat always begins
        // from the same place.
        if (current < DemoStage.MultiAgent && securityConsult.Enabled)
        {
            securityConsult.Enabled = false;
            StageTransitionLog.SecurityConsultDisabled(logger, current);
        }

        if (current < DemoStage.McpTools && toolSourceSwitch.Current != OperationsAgentToolSource.Local)
        {
            toolSourceSwitch.Current = OperationsAgentToolSource.Local;
            StageTransitionLog.ToolSourceReset(logger, current);
        }

        // Re-entering Hosting starts from LOCAL, so the habitat flip is always a live beat rather
        // than a leftover: a stale FOUNDRY HOSTED selection would make the first "Ask agent" of the
        // re-entered stage answer from the cloud with no one having flipped anything.
        if (current < DemoStage.Hosting && habitatSwitch.Current != OperationsAgentHabitat.Local)
        {
            habitatSwitch.Current = OperationsAgentHabitat.Local;
            StageTransitionLog.HabitatReset(logger, current);
        }
    }
}

internal static partial class StageTransitionLog
{
    [LoggerMessage(
        EventId = 2633,
        Level = LogLevel.Information,
        Message = "Tool source reset to Local by the stage downgrade to {Stage}.")]
    internal static partial void ToolSourceReset(ILogger logger, DemoStage stage);

    [LoggerMessage(
        EventId = 2634,
        Level = LogLevel.Information,
        Message = "Security consult disabled by the stage downgrade to {Stage}.")]
    internal static partial void SecurityConsultDisabled(ILogger logger, DemoStage stage);

    [LoggerMessage(
        EventId = 2636,
        Level = LogLevel.Warning,
        Message = "{RefusedCount} parked interactive-input confirmation(s) were refused: moving to {Stage} withdrew the direct write.")]
    internal static partial void InteractiveInputWithdrawn(ILogger logger, int refusedCount, DemoStage stage);

    [LoggerMessage(
        EventId = 2637,
        Level = LogLevel.Information,
        Message = "Agent habitat reset to Local by the stage downgrade to {Stage}.")]
    internal static partial void HabitatReset(ILogger logger, DemoStage stage);

    [LoggerMessage(
        EventId = 2638,
        Level = LogLevel.Information,
        Message = "Workflow definition reset to the code-built graph by the stage downgrade to {Stage}.")]
    internal static partial void WorkflowDefinitionReset(ILogger logger, DemoStage stage);

    [LoggerMessage(
        EventId = 2639,
        Level = LogLevel.Information,
        Message = "Workflow durability reset to in memory by the stage downgrade to {Stage}.")]
    internal static partial void WorkflowDurabilityReset(ILogger logger, DemoStage stage);
}
