# Lab 10 — policy follows the protected function

Real local Windows execution, recorded in one session on 30 November 2026 (commit `c0f137a`); the code walk is footage from baseline `843e0d0`, and those three files have not changed since. Synthetic review narration. Holds are labelled.

## 01 — Three owners of a human decision
**Picture:** Lab title card; the shared approval comparison card with each column marked as it is named.

**Narration:** Lab ten. Policy follows the protected function. We have seen a remote tool ask for input, and a workflow pause at a planned gate. This third control starts somewhere else: the model selects a consequential function, and the agent runtime intercepts the call before it executes. We will investigate a controller fault, deny the proposed maintenance write, then approve a new request and reconcile what really happened. Finally, we will see how a simple lookup can make the approval unnecessary. The model chooses its path; policy still controls the protected capability.

## 02 — Inspect and deny the selected call
**Picture:** Walkthrough closed; Investigate pressed; the operator question while the agent works; zoomed review with capability, asset and summary; Deny pressed and the review closing; the sentence in the answer that reports the rejected filing.

**Narration:** Close the Walkthrough and choose Investigate the reported controller fault. The request does not name a function. The agent reads the live state, consults its procedure and evidence, and selects create maintenance work item. Now read the review. It names the capability, the asset L-417, and the exact summary that the model proposes to file. Deny it. The review closes, and the run goes on without the write. The answer says so plainly: the work-item tool invocation was rejected, so no new work item was created.

## 03 — Check execution, not just trace presence
**Picture:** Capability trace of the denied run, then a closer zoom on the two maintenance calls and the summary line; card built from the saved work-item lists; a fresh investigation and its new review.

**Narration:** Now the capability trace. It records five requested calls. Three ran: the skill, the live read, and the knowledge search. Both maintenance calls carry the label denied, did not run. The second one is the model asking for the same capability again, with a shorter summary. No second review appeared: the resolver applied the standing refusal. The summary line agrees: three of five ran, and two were requested but not executed. This is why a tool-result message is not proof of execution; a rejected invocation also produces a result. The saved work-item list was empty before the run, and it is still empty after the denial. Now start a fresh investigation, and read its new review. Approval is specific to this call and its arguments. It is not permission for a later summary or a future investigation.

## 04 — Approve, then verify the one write
**Picture:** Approve pressed; the answer naming WI-1; the trace with the maintenance call marked RAN and the summary line with this run's correlation; the work-item list read directly from the service, raw then pretty-printed; the Energy Hub read the same way.

**Narration:** Approve. The call runs, and this time the answer names a work item: W I one. Do not stop at the prose. In the trace, the maintenance call now carries the label ran. The summary line reports four tool calls, all of them run, and the correlation of this request. Now read the records yourself, outside the agent. The work-item list holds exactly one item: W I one, for L-417, created under the same correlation. And the Energy Hub? The lamp is still reported on, and the controller health still reads Faulted. We created an administrative commitment; no technician has repaired the simulated controller. Believe the records, not the prose.

## 05 — Follow the policy in code
**Picture:** Approval wrapper and unwrapped lookup; bounded resolver; execution validation and stage recheck.

**Narration:** Open ToolApprovalCapability. ApprovalRequiredAIFunction wraps the ordinary maintenance function. The incident lookup below it stays read-only and unwrapped. In ToolApprovalResolver, each decision is keyed by the call identifier. The loop is bounded by a round limit, and the declined set makes a refusal stand for this request. In MaintenanceTools, the implementation validates the asset and the summary length. Then it checks the stage again, in the same critical section as the write. The wrapper controls whether a call may begin; deterministic code still owns validation and the actual effect.

## 06 — The best write may be no write
**Picture:** Same investigation on the Existing Incident fixture; the answer's first paragraph; the trace with get_incident and no protected call; the evidence line and recommendation that name the open incident.

**Narration:** Start the same investigation again. This time the agent calls get incident and discovers that work is already under way. Its answer says that it did not create a duplicate work item. Inspect the trace: four read or procedure calls ran, including the incident lookup. There is no protected-write request, so no approval panel appeared. This is not relaxed policy. The agent had enough knowledge to avoid an unnecessary commitment. Looking before writing saves both resources and operator attention.

## 07 — Pause, verify and investigate
**Picture:** Exercise card with the five steps, then the Investigate card with the three spoken questions.

**Narration:** Pause and run both decisions. Save the work-item list before and after: denial should add nothing, and approval should add exactly one item while the lamp stays faulted. Match the correlation on that item to the run you approved. Then apply Existing Incident, and verify that the lookup avoids duplicate work. Three questions. Where does the approval bind to a call? How are repeated requests refused? And how does the write recheck its stage?
