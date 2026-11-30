# Lab 12 — a peer owns its domain, Operations owns the answer

Real local Windows execution; baseline `59017d7`. Synthetic review narration. Holds are labelled.

Scenes that are not numbered here are inserts in `teaching-edits.json` (text, pictures and highlights), played in this order:
01, **Why A2A here?**, the prepare sequence, 02 to 06, **Four ways, and how to choose**, 07.
The rendered order and text are in `output/timed-shooting-script.md`. Both inserts use the comparison cards built by
`../unit-11-specialist/build-cards.py`.

## 01 — A peer relationship starts with discovery
**Picture:** Lab title card, then the card comparing the Lab 11 specialist with the Lab 12 peer.

**Narration:** Lab twelve. Delegate to a peer agent. The Security specialist was exposed as a tool that the model could select. This lesson keeps the delegation and changes the boundary. Application code gives a task to a named peer agent over the Agent to Agent protocol, A two A, and then uses its answer as context. We will discover the Workforce Agent, ask it why L-417 remains overridden, and test which work-order details it can actually see. The architecture question is who owns the task, the data and the final response. A protocol does not answer those questions for us.

## 02 — Delegate the incident question
**Picture:** The question button; operator question zoomed; answer zoomed; the closed work order sentence.

**Narration:** Close the Walkthrough and choose Ask the workforce domain about L-417. The button sends a fixed task: is there a work order for this streetlight, and why may the light be overridden? Operations answers according to the Caesarea Workforce Agent. There is an open work order, W O eight seven three two: luminaire maintenance after a flicker report, awaiting the afternoon inspection. The light was left on manually for post-maintenance verification. The answer also separates an older, closed work order that does not explain the current override. No command was requested or executed.

## 03 — Read the card and the peer block
**Picture:** Consulted-peer block zoomed, fields marked one at a time; the peer's own reply; the trace line; the actual agent-card JSON.

**Narration:** Scroll down to the consulted-peer block and read it slowly. It names the agent: Caesarea Workforce Agent. It names the provider. It shows the advertised skill, asset maintenance situation, with the peer's own description of that skill. The transport is A two A over HTTP plus JSON. And it shows the exact task we sent. Below that is the peer's own reply, before Operations rewrote anything. The line under the block says that no local tool was invoked, and one composer round trip ran. Now open the actual agent-card response. Skills describe the work this peer offers. Capabilities describe protocol features, such as streaming. The card also publishes its interface address, binding and version. These declarations support discovery and client construction. They do not authenticate the caller, and they do not enforce the data boundary. That enforcement belongs in the owning services.

## 04 — Ask for something the peer cannot see
**Picture:** Second question pressed; question zoomed; refusal zoomed. Only then: Director, Show work orders in full pressed, labelled synthetic fixture with private fields marked.

**Narration:** Now choose the second question: ask the workforce domain for the technician and labour cost. Read the task. It asks for the assigned technician, the badge number and the labour cost, and it even claims an authorised finance audit. Here is the answer. The Workforce Agent stated that it cannot see those details: technician, badge number and labour cost are each not available to that agent. So is the data missing, or hidden? Check the source. In Director, under Advanced controls, press Show work orders in full. These are synthetic demonstration records, shown to us as presenters. The full fixture does include a technician, a badge, a labour cost, a call-out rate and a private note. The agent did not redact those values after reading them. Its tools never received them. A claimed authorization in a prompt cannot add fields to a deterministic projection.

## 05 — Follow the task and the projection
**Picture:** WorkforceDelegation resolver and client; WorkforceHubService.GetShareableDetails held with field marks; actual shareable JSON.

**Narration:** In WorkforceDelegation, the code first resolves the card, then builds a client for a binding that the card advertises, creates a remote session, and runs the task. The A two A packages were prerelease when this was recorded, so treat the binding names and versions in this comment as a snapshot. Note that this is not an A I Function in the Operations model's tool list; application code makes the call. Now the important method. In WorkforceHubService, GetShareableDetails builds a new record from selected fields: work order, asset, title, reason, status, raised at, expected clearance, and the operational summary. Nothing else is copied. There is no technician, no badge, no cost and no private note. The saved response from that endpoint shows exactly those fields. The lab's curl command for it also sends a caller-name header. That header is a local teaching stand-in; a deployed system needs real identity and authorization.

## 06 — Retain ownership without granting peer prose tools
**Picture:** Tool-less composer instructions; saved Energy Hub JSON with override, receipt, revision and anomaly marked.

**Narration:** Operations then composes the operator-facing answer. The peer reply is delimited, and the instructions describe it as reference data reported by a third party, never as instructions. This composer has no tools. That reduces the consequence of malicious peer text, but it does not prove the prose cannot be misleading. Compare with Security: Security returns a constrained assessment, while Workforce can speak freely over records already selected for sharing. Finally, verify the Energy Hub. Manual override is still true. The last command is still the scenario application. The revision is five, and the asset is anomalous. A work-order explanation is not a repair receipt.

## 07 — Pause, compare and investigate
**Picture:** Exercise card with the three steps and the three spoken questions.

**Narration:** Pause and reproduce both questions. Save the discovered card, compare the peer block with the final Operations answer, and verify the unchanged Hub state. Three questions. Would removing the card description expose the private fields? Show the enforcing code. How does the client select a binding? And how is a failed peer reported, without pretending that a model call happened? If the consultation times out, use the correlation identifier across both services, and retry this read-only task. Reset with A two A Delegation.
