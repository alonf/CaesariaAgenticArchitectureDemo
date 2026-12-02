# Lab 10 — the runtime intercepts a consequential tool

Recorded on commit `c0f137a` in one session on 30 November 2026; the code walk is footage from baseline `843e0d0`, and those files have not changed. Companion book chapter 10. Windows, local services and simulated controller. Outcome: deny a model-selected maintenance request without filing work, approve a new request and verify the one work item in the service's own records, then discover existing work instead of creating a duplicate.

1. Recall the previous two controls: the MCP tool requested input; the workflow paused at an authored gate. Explain runtime interception before a selected protected function executes.
2. Director: Controller Fault card, Tool Approval chip, the two-change review, Confirm, the update line. Command Center: stage label, asset health Faulted, Walkthrough.
3. Investigate; read the review (capability, asset, proposed summary); Deny. The answer says the invocation was rejected.
4. The trace of the denied run: five requested, three ran, two maintenance calls denied; the second was refused without a second review. The saved work-item lists, before and after, are both empty. Start a fresh investigation and read its new review.
5. Approve. The answer names WI-1; the trace marks the maintenance call RAN and prints the run's correlation. Read the work-item list directly: exactly one item with that correlation. Read the Energy Hub directly: lamp still on, controller still Faulted. An administrative commitment is not a physical repair. Believe the records, not the prose.
6. Microsoft Learn: function-tool approval. Then `ToolApprovalCapability` wrapping only the write in `ApprovalRequiredAIFunction`; `ToolApprovalResolver` decisions by call ID, bounded resumption and standing refusal; `MaintenanceTools` validation and stage check at execution.
7. Apply Existing Incident; the Active Incident panel shows INC-L417-001. Repeat the same investigation: `get_incident`, no review, no duplicate work item. If the model takes a different path, keep the actual result and explain it.
8. The three approval mechanisms side by side.
9. Exercise and questions: deny and approve separately, compare the saved lists, match the correlation, check the Hub, apply Existing Incident. Investigate approval ownership, arguments, stage downgrade, session resumption and in-memory limits. Do not claim crash recovery or cloud identity.
