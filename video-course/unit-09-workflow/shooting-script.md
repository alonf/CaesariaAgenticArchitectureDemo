# Lab 09 — Workflow: a planned path, in code or in YAML

Real local Windows execution, recorded 30 November 2026 on commit `890d024` (branch `feature/workflow-durable-checkpoints`) in a clean browser, in one session. Synthetic review narration. Concept chapters use cards and Microsoft Learn captures; every demo chapter is a real recording. Two scenes are inserted before scene 13 through `teaching-edits.json` (2026-11-30), so the other scene ids stay stable: `lab09-durability` ("Crash a waiting run: in memory, then checkpointed": Director Apply again, a run left waiting, Kill and restart with IN MEMORY, the lost-run message; CHECKPOINTED, a run left waiting, Kill and restart, the resumed run with its marker, Approve, the green path, the independent Hub read) and `lab09-checkpoint-code` ("What the checkpoint holds, and what the host holds": code card `assets/code-durable.png`). Their narration is in `teaching-edits.json`.

## 01 — When and why a workflow
**Picture:** Lab title card; then the "why a workflow" card: an agent loop beside a planned path.

**Narration:** Lab nine. Workflows. In every lesson so far, the model chose the next step. It decided which tool to call, and when to stop. That freedom is what makes an agent useful, and it is also the risk. For a consequential operation we want something else: execution that is organised and open to inspection, with a structure that repeats on every run. That is a workflow. It is a graph of steps and edges, and every possible path is drawn before the run starts. A model can still work inside a step, and in some patterns it even chooses which edge to take. But it can only choose among the paths you drew.

## 02 — How much control: a spectrum
**Picture:** The control spectrum card, one column highlighted at a time.

**Narration:** How much control does the path need? Think of a spectrum. On one side, a model-driven agent. The model picks every step, so it can handle what you did not plan, but the path can differ on every run. In the middle, an agent inside a workflow. The graph fixes the order and the gates, and a model works inside one step. The structure repeats, but that step's answer can still vary, because a model produces it. On the other side, a deterministic graph. No model chooses the path. You gain runs that are predictable, auditable and testable. You give up flexibility, because only the planned paths exist. In our city, clearing a manual override on a streetlight is a consequential repair. It should follow a planned path. So this lab is the third column: a deterministic graph, with a human gate.

## 03 — Orchestration patterns, and when to use each
**Picture:** Microsoft Learn, Workflow orchestrations (the pattern table); then the patterns card, one row highlighted at a time.

**Narration:** Agent Framework ships several orchestration patterns for agents. This is the list on Microsoft Learn. In this lesson these five are concepts; we will not run them. Use sequential when each step builds on the previous one, like a pipeline. Use concurrent when you want independent perspectives on the same input, in parallel. Use handoff when delegation is dynamic: one agent passes the work to another, and the receiving agent takes ownership. Use group chat when several agents refine one result in a shared conversation. And use magentic for an open-ended task, where the path is not known in advance and a manager agent plans it. The card lists the C sharp builder for each one. The sixth row is different. A custom graph is one you design yourself, from executors and edges, with Workflow Builder. That is the one this demo implements, because our repair has known steps, and no model needs to choose among them.

## 04 — The custom graph in code
**Picture:** Code card: `CreateRemediationWorkflow` from `RemediationWorkflowService.cs`, lines 982 to 1004, highlighted line by line.

**Narration:** Here is our graph in C sharp. Each step is an executor object: validate, policy, execute, verify, work item, and complete. The approval step is not an executor. It is a request port, and we will come back to it. Workflow Builder starts at validate, and then adds edges. Validate always goes to policy. From policy there are two conditional edges: to approval when the plan requires approval, and straight to execute when it does not. After verify there are two more: to the work item step when the correction did not hold, and otherwise to complete. Nothing else is possible. A step is reached only through an edge.

## 05 — Declarative or code-built
**Picture:** Code card: `workflows/restore-remediation.yaml`, lines 13 to 48; then the two-definitions card with its trade-offs.

**Narration:** The same workflow exists a second time, as a YAML file. Declarative Workflow Builder loads this file and runs it. Each step is an Invoke Function Tool action, and it calls the same C sharp function that the executor calls. A branch is a Condition Group, and its condition is a line of Power F x text. The human gate is a Request External Input action. So which one should you use? Code gives you the compiler, the debugger and refactoring, and typed messages on every edge. The price is that every change is a build and a deploy. YAML gives you volatility. You can change the order, a branch, or whether to ask at all, without recompiling. The file can be reviewed as data, and it is portable to hosted runtimes. The price is weaker tooling. There is no compiler, and in the framework a typo can be silent, so this demo validates the file and refuses a bad edit. And the conditions are text. Keep one principle. The flow can be data. Step logic and safety rules stay in code.

## 06 — Human in the loop, the framework way
**Picture:** The human-in-the-loop card; Microsoft Learn, Workflows human-in-the-loop; code card with the request handling in `RemediationWorkflowService.cs`; Microsoft Learn, workflow checkpoints; the card again for durability.

**Narration:** Now the human gate. Agent Framework has a mechanism for it, and the demo uses that mechanism. The approval node is a request port. When the graph reaches it, the run emits a request event, and waits. No step is running; the run view shows the gate as Waiting. The application asks the operator, records the answer together with the state revision that was shown, and sends the response. Only then does the graph continue to execute. In the YAML definition, the same gate is the Request External Input action. Microsoft Learn documents this as request and response handling. And here is the host side in our repository. On the request info event for the approval port, the host notes the gate. When that superstep completes, it calls Ask Operator Async. That method parks the step as waiting, creates the pending approval that the panel shows, and awaits the decision. It records the approval with the validated state revision. Then Send Response Async resumes the run. Now durability. By default, this run lives in the memory of one process, so a pending approval does not survive a restart. But Agent Framework workflows can write a checkpoint at the end of every superstep, including pending requests, and resume from it. This demo can do both, and we will see it live. Lab fifteen shows another way: Durable Task.

## 07 — Three ways to ask a human
**Picture:** The shared comparison card of Labs 08, 09 and 10, one column at a time.

**Narration:** Put this beside the other two lessons. In Lab eight, a remote tool asked, in the middle of its own call. In Lab ten, the agent runtime will ask when the model selects a protected function. Here, the workflow graph asks at a planned step, and the decision is bound to the state revision that the operator reviewed. In this demo, the M C P wait and the tool-approval wait live in memory. The workflow can keep its wait in memory, or checkpoint it and survive a restart. Any wait can be made durable by persisting its state.

## 08 — Prepare the stage and the definition switch
**Picture:** Demo Director: stage line, Workflow chip, the two-change review, Confirm, the update line; then the new Workflow Definition and Workflow Durability switches.

**Narration:** Now the running application. In Demo Director, the stage line reads Interactive Input. On the first scenario card, select the Workflow chip. The review lists two changes: apply the scenario Lights On Reported by a Client, and set the stage to Workflow. Confirm. The update line reports the forgotten override applied, and the stage set to Workflow. Further down the page there are two new switches. Workflow Definition has two choices, Code-built and YAML, and it starts on Code-built. Whichever you choose, the same steps run, on the same host, under the same approval rules. Beside it, Workflow Durability starts on In memory. Later in this lesson we crash the service with each setting.

## 09 — The definition card
**Picture:** Command Center: amber marker; the workflow definition card with its two badges and generated diagram; the Declarative YAML tab.

**Narration:** In Command Center, the lamp marker is amber. L-417 is on against its schedule, under a manual override. The assistant panel on the right holds the workflow definition. Its badge reads Definition: Code-built, and a second badge reads Durability: In memory. The diagram is generated from the graph object that will run: validate, policy, the conditional branch through approval, execute, verify, and the work item branch before complete. The second tab shows the YAML file. In this mode it is there for comparison only. The graph built in code is what runs.

## 10 — Deny: a refusal is a decision
**Picture:** Run; the operator panel with capability, asset and revision 8; the Waiting step and the dashed amber node; Deny pressed; the step list; the coloured path.

**Narration:** Run the remediation workflow. Validate and policy complete, and the run stops at the gate. The operator panel names the capability, the asset, and the state revision under review: eight. The approval step reads Waiting, and in the diagram that node is drawn in dashed amber. Now deny. First the step list. Approval: declined. Execute: skipped. The operator declined, and L-417 was left unchanged. Verify and complete are unresolved, because the lamp is still on. Now the diagram, where the path is coloured edge by edge. Green into validate and policy. Red into approval. Dashed grey into execute, which never ran. Then red through verify to complete. And look at the work item node. The run never went there. A refusal is a decision, not a fault, so no maintenance work item is raised.

## 11 — An approval can become stale
**Picture:** Second run with the review left open (revision 8); Director, Apply again; card from the saved records (review 8, Hub 10); the open review; Approve pressed; execute skipped; the path.

**Narration:** Run again, and this time leave the review open. It names state revision eight. While it waits, switch to Demo Director and press Apply again on the same scenario. The applied time changes. The lamp looks the same, but the Energy Hub has advanced its revision. The saved records show it: the open review still says eight, and the Hub now says ten. Back in Command Center, the old review is still open. Approve it. The approval step records the decision, for revision eight. But execute is skipped. It read the Hub again, and found that the state changed after the operator approved, and that the new state still requires approval. The earlier approval does not carry over, so no command was issued. The run asks you to run the operation again. In the diagram, the path is green as far as approval, and execute is skipped.

## 12 — Approve, verify, and read the Hub
**Picture:** Third run; the fresh review (revision 10); Approve pressed; all steps completed; the green path; the green map marker; the Energy Hub response read directly.

**Narration:** Run once more. The fresh review names revision ten. Approve. Every step completes. Execute restored the scheduled mode through the Energy Hub, and verify read the state again: L-417 is off, and matches its effective target. The outcome is Succeeded. In the diagram the path is green from validate to complete, and the work item branch stays untouched. On the map, the marker is green. Verify is the workflow's own check. For an independent one, read the Energy Hub directly. Reported is on: false. Manual override: false. The last command is Restore scheduled mode, with status Succeeded. And the state revision is eleven.

## 13 — The same paths from the YAML definition
**Picture:** Director: Apply again, then YAML on the switch; Command Center badge changes to YAML with load time and fingerprint; derived graph; engine graph tab; run and approve (green); apply again, run and deny (red).

**Narration:** Now switch the definition. In Demo Director, apply the scenario again so that the lamp is on. Then select YAML on the Workflow Definition switch. Watch the card in Command Center. The badge changes to Definition: YAML, with the time the file was loaded and a fingerprint of its content. Durability stays Checkpointed. The graph is now derived from the file. A third tab shows the graph that the declarative engine built from it. Run the workflow. The gate asks, and we approve. The same steps, the same gate, the same green path, and the lamp is off. Apply the scenario again, run, and deny. Approval declined, execute skipped, unresolved, and no work item. The two definitions behave the same, because they sequence the same steps.

## 14 — Edit the YAML while the application runs
**Picture:** Editor with `workflows/restore-remediation.yaml`: the approval gate selected, deleted, saved; Command Center: new fingerprint, diagram without approval; run: no question, execute refuses.

**Narration:** Here is what the YAML buys you. The application keeps running, and nothing is rebuilt. Open the file restore remediation dot YAML in an editor. Select the approval gate: the whole Condition Group, with its Request External Input. Delete it, and save the file. In Command Center the fingerprint has changed, and the diagram has no approval node. Policy now leads straight to execute. Run. Nobody is asked. The flow reaches execute, and execute refuses. Clearing the manual override requires an operator approval for this revision, and this run holds none. No command was issued. We changed the flow as data. We could not change the rule.

## 15 — The rule lives in code
**Picture:** Code card: the approval guard in `RemediationSteps.cs`, lines 279 to 323, highlighted line by line.

**Narration:** Here is that rule, in the C sharp step that both definitions call. Execute reads the Energy Hub again, and decides again whether approval is required. If it is, the step looks for the host's own record of an approved answer. With no such record, it returns a refusal: approval missing. And a record counts only for exactly the revision now in force. Nothing written in the YAML file can change either answer.

## 16 — A malformed edit, and git restore
**Picture:** Editor: ConditionGroup changed to If and saved; Command Center: the definition is refused with its reason; Run: could not be run; terminal: git status --short, git restore, git status --short with no output; the card back on the first fingerprint; one normal run, approved, green.

**Narration:** One more edit, and this one is a mistake. Change the remaining Condition Group to kind If, and save. It looks reasonable. But the C sharp declarative runtime does not support it, and would silently skip the action. So the host refuses the file. The definition card shows the reason instead of a diagram. Press Run anyway. The workflow could not be run, and nothing executed. Now put the file back. In the terminal, git status shows the file as modified. Git restore, with the path of the file, brings back the committed version. Ask git status again: no output, so the file matches the commit. The card is back on the first fingerprint. One normal run proves it. The gate asks, you approve, and the path is green.

## 17 — Pause, reproduce, investigate
**Picture:** Exercise card with the six steps; then the Investigate card with the three spoken questions.

**Narration:** Pause and reproduce every path. With the code-built definition: deny, a stale approval, and a fresh approval. Then crash a waiting run with each durability setting: in memory it is lost, checkpointed it resumes. Switch to YAML, then approve and deny. Then edit the file: delete the gate, write kind If, and restore it with git. As an extension, apply Security Operation and run: required lighting is not an anomaly, so nothing is executed. Then investigate. Which line of code refuses a restore without an approval? Why does a refusal not create a work item? And why is a checkpoint alone not enough to resume an approval safely? The path is now explicit, and its rules are in code. Next, policy follows a tool that the model selects.
