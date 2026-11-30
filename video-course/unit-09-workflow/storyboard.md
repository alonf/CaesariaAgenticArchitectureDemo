# Lab 09 — Workflow: a planned path, in code or in YAML

Recorded on commit `c0f137a` (branch `feature/workflow-declarative-requestport`). Book chapter 10. Order requested by the author: when and why a workflow, what it provides (partial to full control), the orchestration patterns, declarative versus code, human in the loop, then the demo with its different paths. Concept chapters are cards and Microsoft Learn captures; every demo chapter is a real recording in a clean browser.

| # | Chapter | Picture | Point to land |
|---|---|---|---|
| 01 | When and why a workflow | Title card; "Why a workflow?" card | Until now the model chose the next step. A workflow is organised, repeatable, inspectable execution. |
| 02 | How much control: a spectrum | Control spectrum card | Model-driven agent → agent inside a workflow → deterministic graph; what you gain and give up. A consequential repair follows a planned path. |
| 03 | Orchestration patterns | Learn "Workflow orchestrations"; patterns card | Sequential, concurrent, handoff, group chat, magentic: one "use it when" each, with the C# builder. Concepts only; the demo is the custom graph. |
| 04 | The custom graph in code | Code card, `RemediationWorkflowService.cs` 632–654 | Executors, a request port, edges and conditional edges. |
| 05 | Declarative or code-built | Code card, `restore-remediation.yaml` 13–48; trade-off card | `InvokeFunctionTool`, `ConditionGroup`, `RequestExternalInput`. The flow can be data; step logic and safety rules stay in code. |
| 06 | Human in the loop, the framework way | HIL card; Learn human-in-the-loop; code card (request handling) | Request port → request event → Waiting → the host asks, records with the revision, responds. In memory: not restart durable; Lab 15 is. |
| 07 | Three ways to ask a human | Shared comparison card (Labs 08, 09, 10) | Tool asks mid-call; graph asks at a planned step; runtime asks around a protected function. |
| 08 | Prepare and the definition switch | Director: chip, review, confirm, update line; Workflow Definition switch | New switch: Code-built / YAML. Same steps, host and approval rules. |
| 09 | The definition card | Command Center: badge, generated diagram, YAML tab | The diagram is generated from the graph that runs. |
| 10 | Deny | Run, Waiting gate, Deny, step list, coloured path | Approval red, execute skipped, no work item: a refusal is a decision. |
| 11 | A stale approval | Open review, Director Apply again, evidence card, Approve, refusal | The decision is bound to the reviewed revision; nothing is sent. |
| 12 | Approve, verify, read the Hub | Fresh review, Approve, green path, green marker, Hub JSON | Command executed and independently verified. |
| 13 | The same paths from YAML | Switch to YAML, badge with load time and fingerprint, approve, deny | Two definitions, one behaviour. |
| 14 | Edit the YAML while the app runs | Editor: delete the gate, save; new fingerprint; run | No question, and execute refuses: the rule lives in code. |
| 15 | The rule lives in code | Code card, `RemediationSteps.cs` 279–323 | Approval is the host's record, for exactly the revision in force. |
| 16 | A malformed edit, and git restore | `kind: If`, refusal on the card and on Run; terminal `git restore`, clean status; normal run | A bad file never runs; restore and prove it. |
| 17 | Pause, reproduce, investigate | Exercise and Investigate cards | Every path in both definitions; three questions. |

Not in the video (kept for the lab): the no-action path with Security Operation; attaching a debugger at the `WORKFLOW` breakpoint.
