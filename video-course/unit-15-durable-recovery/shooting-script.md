# Lab 15 — preserve a pending process across worker loss

Real local Windows execution; baseline `4e5a6d3`. Synthetic review narration. Holds are labelled. Scene 01 opens on the title card and the durability table, not on a prepared stage. A scene is inserted after scene 01 through `teaching-edits.json` (2026-11-30): `lab15-durable-task` ("Why this lab uses Durable Task": the table with the Durable Task options marked, the Microsoft Learn hosting-model table, then the real `Program.cs` and `RecoveryOrchestration.cs` stills that scene 01 used to show). Its narration is in `teaching-edits.json`; the card and Learn views are built by `build-cards.py`.

## 01 — What must survive a crash
**Picture:** Title card, then the durability table (what must survive, how, where the state lives, works on), one row marked at a time; the Microsoft Learn checkpoints section for workflow checkpoints.

**Narration:** Welcome to Lab fifteen: durable recovery. In Lab nine, a workflow saved a checkpoint at its approval gate, and resumed after a restart. In Labs three, eight and ten, sessions and approval waits still lived in process memory, so a restart lost them. This lab takes the other path: Durable Task, for an agent's conversation and for a long repair process. First, a reminder. What makes an agent durable? Not its host. Durability depends on where the state is stored: somewhere that outlives the process. So ask what must survive a crash. If nothing must, in-memory sessions and waits are fine, on any host. If the conversation must survive, save the serialized session to your own store, let a Foundry hosted agent keep the history, or keep it in a durable entity. If the process and its pending approvals must survive, there are three ways again. A workflow can write checkpoints to storage, as in Lab nine. Microsoft Learn says a checkpoint includes pending requests and responses, and a run can resume from it. A Foundry hosted agent can opt in to resilient execution. After a crash, Foundry re-enters your handler from the start, and your code resumes from its own progress. Or a Durable Task orchestration keeps the whole execution history in its scheduler. Most of these work on more than one host. Checkpoints and hosted agents do not use Azure Functions at all. Durable Task is the engine behind Durable Functions, and it also runs without Functions, in your own worker process.

## 02 — Prepare, ask and wait for a real review
**Picture:** Director foundation and main application request.

**Narration:** In Director, select beat fifteen and Prepare foundation. This starts the owned worker and existing local emulators, restores the daylight anomaly and makes Workflow capability available. It does not call the model. In Command Center, expand the durable Walkthrough and ask the durable agent to recover L-417. The model reads the Hub and starts a supervised operation. Acceptance is not repair. Wait for Awaiting Approval and the real review: revision three, with its existing expiry. The lamp is still on. An operation identifier alone would not prove that the approval was pending.

## 03 — Interrupt only the worker
**Picture:** Director crash and restart, then continue in main UI.

**Narration:** Switch briefly to Director and select Crash worker and restart. The control confirms forced termination, then starts a new owned process. The scheduler and city services remain available. Return to Command Center. Continue the same conversation after restart sends the visible question without an operation identifier. The agent uses its remembered operation to query actual status. The reply says it is still awaiting supervisor approval. The controller confirms that the original review and deadline are unchanged. Remembering an identifier and preserving a pending process are related, but distinct, responsibilities.

## 04 — Approve and verify the effect
**Picture:** Approval click, terminal result, direct Hub JSON.

**Narration:** Now approve the original review. Watch the map change, but keep checking. The timeline first records queued approval and revalidation, then the terminal business result. Command executed is yes, and resolved is yes. The timestamped Hub evidence reports the light off, override off and revision four. Open the Energy Hub endpoint independently: reported on is false, manual override is false, and the succeeded receipt carries this operation correlation. These are the deterministic service observations that support the outcome. A completed orchestration by itself would not establish that the physical effect succeeded.

## 05 — Read the two durable components
**Picture:** Agent registration, orchestration event and revalidation.

**Narration:** In the Functions Program, Configure Durable Agents registers the agent and its retention settings. Its tool surface contains a state read, start recovery, and get recovery status. There is no approval or device-command tool. In Recovery Orchestration, authoritative reads run as activities with bounded retries. The review uses orchestration time and a deterministic challenge, then waits for an external supervisor event or durable timer. On approval, it rereads state and rejects a changed revision before dispatch. The activity checks the signed review, current stage, policy and expiry. Replayable orchestration code performs no direct external I O.

## 06 — A lost response is not proof of no effect
**Picture:** Receipt reconciliation and explicit retry policy.

**Narration:** The difficult case is losing the response after dispatch. Recovery Activities first looks for the matching Hub receipt. A pending receipt means reconcile without resending. If the revision changed but no matching receipt is available, the outcome is also uncertain; it does not become command executed false. The orchestrator polls with a bounded deadline and can report outcome unknown. Recovery Tools allows an explicit fresh attempt only for a failed operation with a trustworthy pre-dispatch phase, with fresh approval and a three-attempt limit. The recording demonstrates worker loss during approval, not these additional fault cases; their model-free tests provide separate evidence.

## 07 — Pause, reproduce and define the boundary
**Picture:** Exercise card, then the questions card with the three spoken questions.

**Narration:** Pause and repeat the worker restart. Check Awaiting Approval before the crash, then compare the original revision and expiry after continuing. Try declining a fresh request, and verify that no new command receipt appears. Never use the scheduler Terminate action as a worker restart. Then investigate three questions. Where does the conversation history live, and where does the approval wait? What proves the repair: the completed orchestration, or the Hub receipt? What would you inspect before retrying after an unknown outcome? This local rehearsal proves the demonstrated recovery boundary. Azure identity, scale and availability need their own deployment and verification.
