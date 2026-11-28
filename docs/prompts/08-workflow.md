# Stage 8 — Workflow

Deck anchor: `WORKFLOW` (explicit orchestration with Microsoft.Agents.AI.Workflows).

## Goal

Add `DemoStage.Workflow`: remediation becomes an **explicit workflow** — validate, policy, an
operator-approval gate when policy demands one, execute, verify, a maintenance work item when the
correction did not hold, complete. After seven stages of increasingly capable *emergent* model
behavior, this beat shows the other half of agentic systems: **deterministic orchestration with
visible steps and branching**, where the graph is data — it renders its own diagram and the path
each run took.

The same orchestration exists in two definitions, selected live: the **code-built graph**
(`WorkflowBuilder`) and a **declarative YAML file** executed by the C# declarative runtime
(`DeclarativeWorkflowBuilder`). Both run the same step library through the same host, so the
lesson can show that the expression of a workflow is replaceable while its rules are not.

From this stage the agent **no longer performs the write**. It requests the operation
(`start_restore_lighting_operation`) and the workflow owns validation, policy, approval,
execution, and verification. The direct `restore_scheduled_mode` MCP tool exists in exactly one
stage window — InteractiveInput up to Workflow — and is withdrawn here.

## Scope

- **One step library, two orchestrations** — `RemediationSteps` (OperationsAgent.Api) is the only
  implementation of validate, policy, execute, verify, work item and complete. Every step reads its
  inputs from, and writes its result to, the host's per-run `RemediationRunRecord`. The code-built
  executors and the YAML's `InvokeFunctionTool` calls are thin adapters over it: an orchestration
  can sequence the steps, never hand one a value the host did not produce.
- **`WORKFLOW`, the code-built graph** (`RemediationWorkflowService`) — the slide-verbatim builder,
  built fresh per run so the armed breakpoint pauses right before it. The gate is the framework's
  own request port:

  ```csharp
  var approval = RequestPort.Create<RemediationPlan, bool>("approval");

  new WorkflowBuilder(validate)
      .AddEdge(validate, policy)
      .AddEdge<RemediationPlan>(policy, approval, plan => plan is { RequiresApproval: true })
      .AddEdge<RemediationPlan>(policy, execute, plan => plan is not { RequiresApproval: true })
      .AddEdge(approval, execute)
      .AddEdge(execute, verify)
      .AddEdge<RemediationVerification>(verify, workItem, found => found is { RequiresWorkItem: true })
      .AddEdge<RemediationVerification>(verify, complete, found => found is not { RequiresWorkItem: true })
      .AddEdge(workItem, complete)
      .WithOutputFrom(complete)
      .Build();
  ```

  `execute` has two handlers — the plan from the automatic edge, the port's `bool` from the gate.
  It runs through `InProcessExecution.RunStreamingAsync`; the port raises a `RequestInfoEvent`, the
  host answers it with `SendResponseAsync`.
- **The human gate, owned by the host** — on the gate's `RequestInfoEvent` (code) or the
  `RequestExternalInput` request on `approval_Input` (YAML) the host raises the same pending
  approval as every control point: the prompt, the `WorkflowGate` control point, the
  `restore_scheduled_mode` capability and its `assetId` / `stateRevision` arguments. The operator
  answers in the existing approval panel; the host records the answer **bound to the revision it
  showed**, then resumes the run. A run the agent started is found by the ask's correlation and is
  answerable in the same panel. Cancellation, a stage downgrade and the five-minute run budget
  withdraw the question; the gate's row closes as withdrawn.
- **Approval cannot be forged by the definition** — `execute` re-derives whether approval is
  required from a **fresh authoritative read** (the same `RemediationPolicy`), and accepts an
  approval only from the host's record that *this run's* request was approved for *exactly* that
  revision. Arguments the YAML passes (`requiresApproval: =false`, `operatorApproved: =true`) are
  ignored and named in the step detail. Deleting the gate from the YAML leaves a valid workflow
  that runs — and `execute` refuses: "requires an operator approval for revision N, and this run
  holds none".
- **Effective target, not raw schedule** — policy and verification both ask
  `LightingTarget.Resolve(expectedScheduledState, operationContext)`, the same canonical rule the
  Energy Hub commands against. A lamp deliberately lit for a security operation is **not** an
  anomaly, so the workflow never "corrects" it.
- **The command is bound to the state it was decided on** — the restore carries the revision of the
  fresh read; the Hub refuses a stale command atomically with a 409 carrying a machine-readable
  `preconditionFailed` marker. The execute step then re-validates **once** and **fails closed**: if
  the fresh state still requires approval, the earlier answer does not carry over — the twin cannot
  tell "the override the operator saw" from "a new one asserted since". Only a state that no longer
  needs approval is retried, against the new revision. The stage is rechecked before each command.
- **Downstream failures stay data, not crashes** — an unreachable Energy Hub or an unverifiable read
  becomes a failed correction that flows on to the work-item branch. A step that throws (a defect)
  fails its row and the run with the reason, identically in both definitions. Run cancellation
  still propagates, and a command that landed is reported even when the run is withdrawn right
  after it.
- **Failure branch** — an attempted correction that does not resolve raises a maintenance work item
  in the work-management emulator (`IWorkItemGateway`). An operator's refusal is a decision, not a
  fault, and raises none — the work-item step refuses to raise one whichever definition asked.
- **Audited completion** — the terminal `RemediationOutcome` separates `CommandExecuted` ("something
  changed") from `Resolved` ("the city is correct"). In YAML mode it is the host's record of the
  `complete` step, never text the YAML produced.
- **The declarative definition** — `workflows/restore-remediation.yaml` is a real C# declarative
  workflow: `kind: Workflow`, `InvokeFunctionTool` steps `validate`, `policy`, `execute`, `verify`,
  `workitem`, `complete` bound to the host functions `validate_state`, `evaluate_policy`,
  `execute_restore`, `verify_state`, `raise_work_item`, `complete_run`, a `RequestExternalInput`
  gate `approval`, and `ConditionGroup` branches on the JSON records the host returns
  (`=Local.plan.requiresApproval`, `=Local.verification.requiresWorkItem`). The runtime does not call
  host functions itself: each step pauses on `<id>_ExternalInput` and the host answers with the
  step's result. A `ResponseAgentProvider` with no agents keeps conversations in memory.
- **Loaded from disk on every run, refused loudly** — the file is read and hashed per run; the run
  report and the panel carry the path, last-write time, content hash and load time, so an edit
  without a rebuild is visible. Before anything runs the host refuses a file the runtime would
  silently skip parts of, or fail mid-run on: `kind: If`, flow-style actions, unknown kinds,
  missing or misbound steps, `requireApproval` on a step, a condition on `requiresApproval` that
  holds no real gate, an `approval` that is not a `RequestExternalInput` inside a condition, steps
  out of order, Power Fx syntax errors, a `Local.x` nothing assigns or a result field the host
  function does not return, any builder warning, and a half-edited file. The run is refused (422)
  with the reasons in the panel and a log entry; the definition card shows them instead of a
  diagram. The gate itself is optional — deleting it is a legitimate edit that the host answers by
  refusing to clear an override.
- **Selectable at runtime** — Demo Director's **Workflow Definition: CODE-BUILT / YAML** switch,
  built like Tools and Habitat: `GET`/`POST /api/operations-agent/workflow-definition` (the `POST`
  gated to the Workflow stage, with the move-to-stage offer), reset to CODE-BUILT below Workflow,
  and a Workflow-beat prerequisite. A run reads the switch once, so a flip never changes a run in
  flight.
- **One run view for both definitions** — one row per logical step, statuses Running, Waiting (the
  gate is parked with the operator), Completed, Declined, Skipped, Failed, Unresolved. Code mode
  drives rows from executor events (the port's doubled request/response events collapse into one
  gate row); YAML mode from `DeclarativeActionInvoked/Completed` filtered to the seven ids, with the
  status taken from the result the host captured while dispatching. A refusal never paints green.
- **Definition endpoint and Command Center panel** — `GET /api/operations-agent/remediation/definition`
  returns the definition the next run would execute: in code mode the Mermaid generated by
  `WorkflowVisualizer.ToMermaidString` from the executing graph (the port renders as `approval`); in
  YAML mode a logical diagram **derived** from the file's steps and condition groups, plus the
  engine's own generated graph. The panel shows a badge — "Definition: Code-built" or "Definition:
  YAML (loaded HH:mm:ss, sha …)" — on the card and on every run. The diagram mirrors the run: node
  colors as before plus a dashed-amber Waiting gate, and the **path** colored edge by edge — green
  into a node that did its job, red into one that declined, failed or stayed unresolved, dashed grey
  into a skipped one — while untaken edges dim. Mermaid is vendored locally.

## Lecture beat

1. At the Workflow stage, open the definition card: "Definition: Code-built" — the diagram was
   generated *from the code that runs*. Point at the two policy branches and the work-item branch.
2. Arm `WORKFLOW` in Demo Director, click **Run remediation workflow**: the debugger lands where the
   run builds its definition; step the slide-shaped graph construction, then continue.
3. The timeline fills node by node and the path lights up with it. At `approval` the run pauses —
   the node turns dashed amber, the same operator prompt as the MRTR stage, now raised by a request
   port. **Deny** first: the gate turns red (Declined), execute grey-dashed (Skipped), verify red
   (Unresolved), and the path into them is red while the branches not taken dim. A refusal never
   paints green, and no work item is raised — nothing broke; a human said no.
4. Run again, **approve**: execute restores through the Energy Hub, verify confirms, the path is
   green end to end, the outcome reads SUCCEEDED, the map updates.
5. Flip **Workflow Definition** to YAML in Demo Director and re-apply the scenario. The badge reads
   "Definition: YAML (loaded …, sha …)", the graph is now derived from the file, and the engine
   graph shows what the runtime actually built. Run and approve: same steps, same gate, same
   outcome.
6. The strongest point: in `workflows/restore-remediation.yaml` delete the `approval_gate` block —
   or add `requiresApproval: =false` and `operatorApproved: =true` as `execute`'s arguments — save,
   re-apply the scenario and run. No rebuild: the badge shows the new hash. No prompt appears, and
   execute refuses: the host re-reads the Hub and accepts approval only from the operator's recorded
   answer. A `kind: If` edit is refused before it runs, with the reason on screen. Restore the file.
7. Ask the agent to restore instead: it calls `start_restore_lighting_operation`, not the write. The
   Command Center finds the run the agent started (by the ask's correlation) and follows it in the
   same panel, so its gate is answerable there.
8. Optional: apply **Security Operation** and run. Nothing happens — required lighting is not an
   anomaly. Contrast: MRTR was a *tool* pausing mid-call; the workflow is *structure* — the pause is
   a node you can see. Foundry hosting arrives in the Hosting stage.

## Verification

- Deterministic tests drive both definitions through the real engines with only the Energy Hub
  gateways faked, with identical assertions: approve resolves, deny leaves state untouched with no
  work item, no-override anomalies skip the gate, in-schedule state is a no-op, **required security
  lighting is never remediated**, an override appearing after an automatic decision is **not**
  cleared without approval, an approval does **not** carry over to a state that still needs one
  (whether the state moved before or during the command), harmless movement retries once against the
  fresh revision, a stage downgrade withdraws the command, a failed command, an ineffective command,
  an unreachable hub and an unverifiable read each raise a work item, a step that throws fails the
  run with its reason, a withdrawn run still reports a command that landed, cancellation closes the
  waiting gate, and an agent-started run is found by correlation and answerable.
- YAML-specific tests: the gate removed → execute refuses; the gate removed with forged arguments →
  still refuses, the arguments named as ignored; malformed and half-edited files (`kind: If`, flow
  style, unknown kind, missing or misbound step, `requireApproval`, a claimed gate without one, out
  of order, Power Fx syntax, unknown variable or field, an empty, truncated or non-workflow file) →
  refused with a clear error and nothing runs; a file edited on disk between runs → the next run
  uses it, with a new hash, without a rebuild; checked definitions are reused until the bytes
  change; an in-memory checkpoint taken with the approval pending resumes on a freshly built
  workflow and answers the same request.
- The topology derived from the YAML equals the code-built graph's — start, nodes, edges, and which
  edges are conditional — and each mode draws its own diagram. The run-view state machine keeps one
  row per step, shows Waiting, never regresses, and reconstructs the traversed path.
- The state-precondition contract is proven over real HTTP against the actual Energy Hub endpoint
  with the real `HttpEnergyCommandGateway`.
- The full flow is verified live under the AppHost in both definitions — deny, stale approval,
  approve, the gate-removed and forged-argument edits, and a refused `kind: If` edit — with
  screenshots of the colored path.

## Deferred (with trigger)

- **Checkpoint / restart durability** (requirement 9, "where practical"): runs are in-process and
  bounded by a five-minute budget, and the presenter restarts nothing mid-demo, so the service wires
  no `CheckpointManager` and the run record lives in memory. A test pins that the YAML definition and
  the host's steps resume from an **in-memory** checkpoint taken at the pending gate. Trigger: a
  lecture beat that survives a service restart mid-approval, or a run that must outlive the process
  — then persist checkpoints and the run record, and resume with
  `InProcessExecution.ResumeStreamingAsync`.
