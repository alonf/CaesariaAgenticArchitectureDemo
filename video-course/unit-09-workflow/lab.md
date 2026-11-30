# Lab 09 — Workflow: a planned path, in code or in YAML

Outcome: run the remediation workflow through every path — deny, a stale approval, a fresh approval — under both definitions, then change the YAML definition while the application runs and restore it with git. Allow 35 minutes. Recorded on commit `c0f137a` (branch `feature/workflow-declarative-requestport`); companion book chapter 10. Real local services; SmartPole is simulated. No model call is needed in this lab: the workflow is deterministic.

## Ideas to hold while you work

- **Workflow** = a graph of steps (executors) and edges. The path is planned before the run; a model may work inside a step, but it does not choose the next step.
- **Spectrum of control**: model-driven agent → agent inside a workflow → deterministic graph. More control buys predictable, auditable, testable runs and costs flexibility. This lab is the deterministic end, with a human gate.
- **Orchestration patterns in Agent Framework** (concepts only in this lesson — the demo implements the custom graph):

| Pattern | Use it when | C# builder |
|---|---|---|
| Sequential | each step builds on the previous one | `AgentWorkflowBuilder.BuildSequential` |
| Concurrent | you want independent perspectives, in parallel | `AgentWorkflowBuilder.BuildConcurrent` |
| Handoff | delegation is dynamic and the receiving agent takes ownership | `AgentWorkflowBuilder.CreateHandoffBuilderWith` |
| Group chat | agents refine one result in a shared conversation | `AgentWorkflowBuilder.CreateGroupChatBuilderWith` |
| Magentic | the task is open-ended and a manager plans the path | `MagenticWorkflowBuilder` |
| Custom graph (this lab) | you design the executors and edges yourself | `WorkflowBuilder` |

- **Two definitions of one workflow**: the graph built in C# (`WorkflowBuilder`) and `workflows/restore-remediation.yaml`, executed by `DeclarativeWorkflowBuilder`. The YAML steps are `InvokeFunctionTool` actions that call the same C# steps, branches are `ConditionGroup` actions with Power Fx conditions, and the gate is `RequestExternalInput`.
- **Trade-off**: code gives you the compiler, debugger, refactoring and typed messages, and every change is a build and a deploy. YAML can change the order, a branch or whether to ask without a rebuild, is reviewable as data and portable to hosted runtimes, but has no compiler (a typo can be silent in the framework; this demo validates the file and refuses bad edits) and its conditions are text. **The flow can be data; step logic and safety rules stay in code.**
- **Human in the loop, the framework way**: the approval node is a `RequestPort`. The run emits a `RequestInfoEvent` and waits (the step shows **Waiting**); the host asks the operator, records the answer with the state revision that was shown, and resumes the run with `SendResponseAsync`.
- **Not durable**: the run and its pending approval live in the memory of one process. A restart loses them. Lab 15 is the durable lesson.

## Prepare

1. Demo Director (`https://localhost:7076`) → first scenario card → **Workflow** chip → review the two changes → **Confirm Workflow**. Expect the update line "… Stage set to Workflow."
2. Further down, find the **Workflow Definition** switch. It must read **Code-built**.
3. Command Center (`https://localhost:7028`): the L-417 marker is amber. In the assistant panel find **Workflow definition**: badge `Definition: Code-built`, tab **Graph (generated)**, tab **Declarative YAML**. Tip: the panel is resizable — drag the handle in its bottom-right corner to widen it, as the video does.

## Path 1 — deny (code-built)

1. **Run remediation workflow for L-417**. Expect **Operator input required** with `CAPABILITY restore_scheduled_mode`, `ASSETID L-417`, and a `STATEREVISION`. The `approval` step reads **Waiting**; its node is dashed amber.
2. **Deny**. Expect: `approval` Declined (red), `execute` Skipped (dashed grey), `verify` and `complete` Unresolved (red), outcome **UNRESOLVED**, the `workitem` node untouched. No command, no work item: a refusal is a decision, not a fault.

## Path 2 — a stale approval (code-built)

1. Run again. Note the `STATEREVISION` in the open review. Do not answer yet.
2. Demo Director → first scenario card → **Apply again**. The applied time changes; the lamp looks the same, but the Hub revision advanced.
3. Back in Command Center, **Approve** the old review. Expect: `approval` Completed "for state revision N", `execute` **Skipped** with "State changed after the operator approved … The earlier approval does not carry over, so no command was issued. Run the operation again." Outcome UNRESOLVED.

```bash
curl --fail --silent --show-error --insecure https://localhost:7089/api/energy/assets/L-417 > hub-state.json
curl --fail --silent --show-error --insecure https://localhost:7311/api/operations-agent/approvals/ > pending-review.json
```

Compare `stateRevision` in the two files while a review is open. In the recording: review 33, Hub 35 after Apply again; the fresh approval is for 35 and the Hub ends on 36.

## Path 3 — a fresh approval (code-built)

1. Run again, read the new revision, **Approve**.
2. Expect every step Completed, a green path from `validate` to `complete`, outcome **SUCCEEDED**, the map marker green.
3. Read the Hub yourself (first `curl` above, or open the URL in a browser): `reportedIsOn=false`, `manualOverride=false`, `lastCommand.operation="Restore scheduled mode"`, `lastCommand.status="Succeeded"`, `isAnomalous=false`, and a `stateRevision` one higher than the one you approved.

## Paths 4 and 5 — the same from YAML

1. Demo Director → **Apply again** (lamp on) → Workflow Definition → **YAML**.
2. Command Center: the badge becomes `Definition: YAML (loaded HH:mm:ss, sha …)`. Tabs: **Graph (derived)**, **Declarative YAML**, **Engine graph**. The committed file's fingerprint is `dfd3198cb962`.
3. Run and **Approve**: same steps, same gate, green path, lamp off.
4. **Apply again**, run and **Deny**: same red path, no work item.

## Path 6 — change the flow without a rebuild

Keep the application running. Do not rebuild.

1. Open `workflows/restore-remediation.yaml` in an editor. Delete the whole `approval_gate` block (the `ConditionGroup` with the `RequestExternalInput`, lines 33–41) and save.
2. Command Center: a new fingerprint, and a diagram with no `approval` node.
3. Run. Nobody is asked. Expect `execute` **Skipped**: "Refused: clearing the manual override on L-417 requires an operator approval for revision N, and this run holds none. No command was issued." Outcome UNRESOLVED. The flow changed; the rule did not, because it lives in `RemediationSteps.RefuseWithoutApproval`.

## Path 7 — a malformed edit is refused

1. In the same file change the remaining `kind: ConditionGroup` (the `workitem_gate`) to `kind: If` and save.
2. Command Center: the definition card shows the reasons instead of a diagram. In the recording: "The YAML definition restore-remediation.yaml (sha b03e1dfe7189) was rejected: Action 'workitem_gate' uses kind: If, which the C# declarative runtime does not support - it would silently skip it. Use a ConditionGroup. Required step 'workitem' is missing: add an InvokeFunctionTool with id 'workitem' calling 'raise_work_item'." The second reason follows from the first: the `workitem` step sits inside the action the runtime would skip.
3. Press **Run** anyway: "The workflow could not be run: …". Nothing executes.

## Restore the file (required)

```powershell
git status --short workflows          # M workflows/restore-remediation.yaml
git restore workflows/restore-remediation.yaml
git status workflows                  # nothing to commit, working tree clean
```

The badge returns to the first fingerprint. Run once more and approve to prove the gate is back. If your editor still shows the edited text after the restore, reload the file from disk (in VS Code: **File: Revert File**); the recording's browser-hosted editor did not reload it by itself, which is why the video shows only the terminal for this step.

## Extension — the no-action path

Demo Director → **Security Operation** → Apply Scenario, then run the workflow. Expect `policy` to report that the lamp is on as the operational context requires, `execute` to do nothing, and no question: required lighting is not an anomaly.

## Code to read

- `Services/OperationsAgent.Api/Services/RemediationWorkflowService.cs`: `CreateRemediationWorkflow` (lines 632–654: executors, `RequestPort.Create<RemediationPlan, bool>("approval")`, edges), `FollowCodeRunAsync` (the `RequestInfoEvent` case and `SendResponseAsync`), `AskOperatorAsync` (wait, ask, `RecordApproval`), `FollowYamlRunAsync`.
- `Services/OperationsAgent.Api/Services/RemediationSteps.cs`: `ExecuteCoreAsync` and `RefuseWithoutApproval` (lines 305–324) — the rule no definition can remove.
- `Services/OperationsAgent.Api/Services/RemediationWorkflow.cs`: the executors as thin adapters; `RemediationPolicy`.
- `workflows/restore-remediation.yaml`; `RemediationWorkflowYaml.cs` (what is checked before a file may run); `DeclarativeRemediationHost.cs`.
- Optional debugger: Director → Advanced controls → arm `WORKFLOW`, attach, run; the breakpoint stops where the run builds its definition.

## Recovery and reset

- Lamp already off? **Apply again** on the first scenario card.
- A previous run card still on screen after a stage change: reload the page.
- The run budget is five minutes; an unanswered review is withdrawn (the gate closes as Skipped, "Withdrawn").
- When finished: `git status workflows` must be clean; Workflow Definition back to **Code-built**; **Reset to Normal Operation** if you are done with the scenario.

## Investigate

- Which line of code refuses a restore without an approval? What does it compare?
- Why does a refusal not create a maintenance work item, while a failed command does?
- Why does reapplying the same-looking scenario invalidate the open approval?
- What is the difference between "a command executed" and "the incident is resolved"?
- What would this run need in order to survive a process restart? Compare with Lab 15.
- Which edits should a production host refuse, and who should be allowed to change the file?

## Reference

- [Workflow orchestrations](https://learn.microsoft.com/en-us/agent-framework/workflows/orchestrations/)
- [Workflows: human-in-the-loop](https://learn.microsoft.com/en-us/agent-framework/workflows/human-in-the-loop)
- [Declarative workflows](https://learn.microsoft.com/en-us/agent-framework/workflows/declarative)
