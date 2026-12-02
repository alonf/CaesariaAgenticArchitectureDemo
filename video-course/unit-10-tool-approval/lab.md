# Lab 10 — runtime interception before a protected write

**Video:** [Agentic C# · Lab 10](https://youtu.be/W0AlOOuVqis) · [all lessons (playlist)](https://www.youtube.com/playlist?list=PLZ_ujyH-n0JA)

Outcome: distinguish a requested call from an executed write, and verify the one approved write in the service's own records. Allow 25 minutes. Recorded on commit `c0f137a`; the three code files below are unchanged since baseline `843e0d0`. Book chapter 10. Local services, real model calls, simulated controller fault.

## Walkthrough

1. Director → **Controller Fault** card → **Tool Approval** chip → confirm. In Command Center the stage label reads **Tool Approval** and L-417 shows Health **Faulted**. Open **Walkthrough**. Save the work-item list with the first command below; it should be `[]`.
2. **Investigate the reported controller fault on L-417**. Wait for the review: the capability, the asset, and the summary the model proposes to file. **Deny**. Answer without delay: the request is held open while you read.
3. Wait for the answer and read **Capability trace**. A rejected tool result is not an execution. In the recorded run the model asked for the write twice; both calls are labelled `denied - did not run`, and the second one never reached the operator, because the resolver applied the standing refusal. Three of five calls ran, over six model round trips. Save the list again: still `[]`.
4. Start a new investigation and **Approve** its fresh review. The answer names a work item, and the trace shows the maintenance call as `ran`. Now read the records yourself: the work-item list holds exactly one item, and its `correlationId` starts with the CorrelationId printed under the trace. Read the Hub as well: the lamp is still on and the controller is still `Faulted`. A work item is an administrative commitment, not a repair.
5. Director → **Existing Incident** → **Apply Scenario**. Command Center shows incident `INC-L417-001` in the Active Incident panel. Run the same investigation. Expect `get_incident`, no review, and no additional work item. The model's wording varies between runs, so check the trace and the list, not a particular sentence.

```bash
curl --fail --silent --show-error https://localhost:7311/api/operations-agent/remediation/work-items > work-items.json
curl --fail --silent --show-error https://localhost:7089/api/energy/assets/L-417 > hub-state.json
```

## What the recorded session showed

One session on 30 November 2026, 00:01–00:07 local time. Your model will choose its own wording and may choose a different number of calls; the records are what you compare.

| Step | Calls requested / ran | Result |
|---|---|---|
| Before the first run | — | Work-item list `[]`. Hub: lamp on, controller `Faulted`, state revision 5. |
| Denied run, correlation `b05fc8544ad04240a153e5ea682211c8` | 5 / 3 (two `create_maintenance_work_item` calls, both `denied - did not run`); 6 model round trips | One review shown, denied. Work-item list still `[]`. |
| Approved run, correlation `ff894abe203c49c28b788693f2192cfa` | 4 / 4; 4 model round trips | **WI-1** for L-417, created 2026-11-29T22:04:20Z with that correlation. Hub unchanged: lamp on, controller `Faulted`, revision 5. |
| Existing-incident run, correlation `c61968d0c273…` | 4 / 4 (`load_skill`, `get_streetlight_state`, `search_work_knowledge`, `get_incident`); 5 model round trips | No review. Work-item list still holds only WI-1. |

The saved responses are in `../production-batch/evidence/10v2-*.json` (local, not published).

## Code and limits

- `Services/OperationsAgent.Api/Services/Capabilities/ToolApprovalCapability.cs`: `ApprovalRequiredAIFunction` around the maintenance function; the incident lookup stays unwrapped.
- `Services/OperationsAgent.Api/Services/ToolApprovalResolver.cs`: bounded rounds, a decision dictionary keyed by CallId, the standing refusal, `CreateResponse`, same-session resume.
- `Services/OperationsAgent.Api/Services/MaintenanceTools.cs`: canonical asset, maximum summary length, stage recheck in the same critical section as the write.

The pending operator store and the work-item list are in memory. This lesson does not demonstrate restart persistence, an authenticated supervisor identity, or general exactly-once execution. The book discusses additional framework versions; this lab teaches the checked-out behavior and actual traces.

## Recovery and reset

The work-item list is emptied only by restarting the services, so capture your own baseline instead of assuming `[]`. Reapply Controller Fault for a fresh fixture. Reload the main page if a card from an earlier stage remains after a stage change. If an answer does not arrive, do not press the button again: read the work-item list and the Hub first, then decide.

## Investigate

- Who asks for the decision in MCP input, workflow approval and protected-tool interception?
- Can a denied call still have a tool-result message?
- What prevents repeated model requests from repeatedly prompting the human?
- Why validate arguments after approval, and why not silently rewrite an approved summary?
- How would you design a persisted operation or status resource, so that a caller who lost the response can find the outcome without writing twice?
- Why can discovering an existing incident improve approval quality without weakening policy?

## Framework reference in the revised video

Read [Function-tool approval](https://learn.microsoft.com/en-us/agent-framework/agents/tools/tool-approval), then return to the repository. Find ApprovalRequiredAIFunction and the approval resolver. Explain why the runtime intercepts a model-selected call, and why approval still does not guarantee deterministic execution succeeds.
