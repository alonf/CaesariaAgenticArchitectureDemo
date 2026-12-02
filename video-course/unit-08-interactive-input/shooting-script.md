# Lab 08 — a tool requests input

Real local Windows execution; baseline `843e0d0`. Synthetic review narration. Holds are labelled.

## 01 — Three ways to ask a human; this one is MRTR
**Picture:** Lab title card; the comparison card for the three approval mechanisms (Labs 08, 09, 10); the MRTR definition card.

**Narration:** Lab eight. A tool requests input. Over three lessons we meet three ways to put a human decision in front of a consequential action. In this lesson, a remote M C P tool asks for input in the middle of its own call. In the next lesson, a workflow pauses at a planned gate. After that, the agent runtime intercepts a protected function that the model selected. Compare who asks, when, what the decision is bound to, and where the wait lives. In this demo, the M C P wait and the tool-approval wait live in memory, so a restart loses them. The workflow can checkpoint its wait, and Lab fifteen shows Durable Task. The mechanism here is the M C P multi round-trip request, written M R T R on screen. The server answers the tool call with input required, a schema, and a one-use request state. The client asks the human, then repeats the call with the answer. Our outcome is observable: decline a restore and prove that no command happened, then approve a fresh request and verify the repair.

## 02 — Request the restore and deny first
**Picture:** Command Center with the amber marker; the Restore request; the actual pending panel; Deny pressed; panel gone.

**Narration:** L-417 starts on in daylight under a manual override; its marker on the map is amber. Close the Walkthrough and choose Restore L-417 to scheduled mode, agent. Wait until Operator input required actually appears. The agent selected restore scheduled mode, and the remote tool is paused. The panel says so: nothing changes until you answer. Deny first. A refusal is a successful exercise of control, not a broken demo. We are looking for a cancellation answer and an unchanged Hub receipt, not simply a panel that disappears.

## 03 — Verify denial, then approve a new request
**Picture:** Denied answer and trace with the RAN badge; card built from the saved before/after Hub snapshots; new request, pending panel, Approve pressed; event stream and green map marker; final answer.

**Narration:** The answer reports that the restore was not applied: the operator declined, and L-417 remains unchanged. Now read the capability trace. Restore scheduled mode carries a green RAN badge. That is accurate. The M C P tool was invoked, and it returned a cancellation. What never ran is the Hub command. The saved Hub snapshots, before the request and after the denial, agree: revision six, override still on, and the last command is still the scenario application. Now request the restore again. This is a new confirmation, not reuse of the old decision. Review the asset and the effect, then approve. The deterministic path finishes. The event stream records the command and the SmartPole confirmation, and the marker on the map turns green. The model summarizes that outcome after the tool returns; its sentence is not what changed the lamp.

## 04 — Prove the result at the Hub
**Picture:** Actual saved GET response, zoomed; state, override, receipt and correlation highlighted as they are read.

**Narration:** Here is the saved response from a fresh Energy Hub GET, taken after approval. Reported is on: false. Manual override: false. The last command is Restore scheduled mode, with status Succeeded. Its correlation identifier starts five four B D, the same prefix the application trace showed. This is our verification checkpoint. The physical device here is a simulator, but the agent request, the protocol exchange, the Hub execution and the receipt are real application behavior. If the UI said success while these fields disagreed, we would investigate the discrepancy rather than accept the prose.

## 05 — Read the server control flow
**Picture:** EnergyRestoreMcpTool continuation checks, then InputRequiredException and schema.

**Narration:** Open EnergyMcpTools. First, a client that does not support M R T R gets a refusal. Next, a continuation must consume the one-time request state that the server issued for this asset. Then the code checks the decision. A decline returns without calling restore. An approval reaches the deterministic Hub method. With no answer yet, the method throws InputRequiredException. It carries the question, a Boolean schema, and a fresh request state. The M C P client handles that interaction and repeats the call with the response. From the agent's perspective this remains one tool invocation, although protocol round trips and a human decision happen inside it.

## 06 — Understand what this does not guarantee
**Picture:** Client elicitation handler, then the request-state store.

**Narration:** On the client side, the elicitation handler parks the question in a pending store and awaits the decision. Before it answers, it checks the stage again. If the stage no longer permits this capability, the answer becomes false. On the server, TryConsume removes the token first, so it is valid exactly once. Then it checks the asset binding and the expiry. These are useful controls, but they do not authenticate the operator. The demo trusts its client to ask the human. The restore is not bound to the state revision the operator saw. And both stores are in memory, so a restart does not preserve this approval wait. The workflow and durable lessons address different parts of those requirements.

## 07 — Pause and prove both decisions
**Picture:** Exercise card with the two branches and the three spoken questions.

**Narration:** Pause and reproduce both branches. Reset the daylight anomaly, deny, and compare the Hub receipt before and after. Then approve a fresh request and verify off, with the override cleared. If the wait expires, start a fresh request. Three questions to investigate. Where is the request state issued, and where is it consumed? Does the server know who approved? And what happens if the lamp changes state while a question is open? Next, we put the correction on an explicit workflow path.
