# Lab 11 — consult across a reasoning boundary

Real local Windows execution; OFF baseline `843e0d0`; ON baseline `59017d7`; the code walk of scenes 04 and 05 was re-recorded on `3ba506a` (`production-batch/assets/lab11-v2-editor.mp4`, VS Code for the Web in a clean browser). Synthetic review narration. Holds are labelled.

Scenes that are not numbered here are inserts in `teaching-edits.json` (text, pictures and highlights), played in this order:
01, **How do two agents connect?**, **Four ways for agents to work together**, **Pros and cons of each way**,
**This lab: delegation over MCP**, the prepare sequence, 02, the consult switch, 03, 04,
**Agent Framework can publish an agent as an MCP tool**, 05, 06. The rendered order and text are in `output/timed-shooting-script.md`.
The four concept scenes use cards built by `build-cards.py`; the comparison and pros-and-cons cards are shared with Lab 12. The export scene uses `card-export-options.png` and `code-tool.png`, built there too (Lab 11 only).

## 01 — When does a second agent earn its place?
**Picture:** Lab title card, then the plan card: same question with consultation off and on, and the Hub check.

**Narration:** Lab eleven. Consult across a reasoning boundary. A second service does not automatically need a second agent. Start with a tool or a deterministic projection when that is enough. A specialist becomes useful when it owns a separate reasoning responsibility, context and domain boundary. Here the Energy Hub knows that lighting is required, while Security owns the reasons. We will ask the same question with consultation off and then on, inspect exactly what crosses the boundary, and verify that no repair was attempted. This is delegation: Operations retains ownership of the answer.

## 02 — A correct answer can be deliberately incomplete
**Picture:** Walkthrough; fixture values; the question with consultation off; answer zoomed; trace summary with three calls.

**Narration:** Read the Walkthrough, then close it. The lamp is on in daylight, yet its effective target is also on. There is no anomaly. With consultation off, choose Why is L-417 on during daylight, new session. Operations answers from its own evidence: an external operational directive currently requires lighting in North Promenade, and this is not an anomaly. It does not claim to know the private reason. The trace shows three calls: the skill, the live read and the knowledge search. No specialist was consulted. That limited answer is useful. Do not confuse a missing explanation with a broken deterministic system, and do not restore the schedule just because daylight normally means off.

## 03 — Consult the specialist, inspect the returned verdict
**Picture:** New request with consultation on; answer zoomed; specialist block zoomed with each field marked as it is read.

**Narration:** Ask the same daylight question in a new session. The answer now says the lamp is on intentionally, because North Promenade has an active security lighting requirement. Now the trace. Assess lighting requirement ran. The consulted specialist is named: Caesarea Security Operations Agent. The verdict is lighting required. The classification is an active operation that requires lighting. The recommendation is to leave it lit until the window ends. Operational details are withheld, and the block says so. The outer trace counts four tools and four model round trips. It does not count the model calls inside the specialist.

## 04 — Two contexts, one narrow result
**Picture:** SecurityConsultCapability; SecurityAssessmentAgent construction; session, `RunAsync<SecurityClassification>`, `TryRead` and the `Sanitize` call (re-recorded on `3ba506a`).

**Narration:** In SecurityConsultCapability, the capability is available only at the Multi-Agent stage with the switch on. The Operations Agent propagates the correlation header, discovers the Security Agent's M C P tools, and adopts one named tool. The model may select it. On the other side, SecurityAssessmentAgent builds a tool that is bound to one authoritative snapshot, then creates its own Agent Framework agent with its own instructions. It runs its own session, its own context loop. The agent returns a typed classification, through the framework's structured output, and the service checks it before anything crosses. A remote tool can therefore contain a second agent, but M C P alone does not make every remote tool an agent.

## 05 — The safety rule belongs to code
**Picture:** Sanitizer implementation (re-recorded on `3ba506a`); saved Hub JSON after the consultation; card comparing the saved before and after snapshots.

**Narration:** Look at SecurityAssessmentSanitizer. Requires lighting and the deadline come from records, not from model prose. The agent's reason code is kept only when the records support it. And the comment states the rule for the recommendation: it may not contradict the records, so it cannot switch a light off under an active operation. Now inspect the Hub response saved after the consultation. Reported on: true. The operation context requires lighting. Effective target on, and anomalous false. The snapshot saved before the question has the same revision, three, and the same scenario receipt. Consultation explained the situation without changing it. One more caution from the lab notes: the Security Hub accepts a local caller header in this demo. That is a policy seam, not production authentication.

## 06 — Pause and test the boundary
**Picture:** Exercise card with the three steps and the three spoken questions.

**Narration:** Pause and compare consultation off and on. Save the Hub before and after. Identify which fact Operations already had, and which judgment came from Security. If the consultation fails, inspect the correlated logs and the specialist budget; do not invent a missing result, and do not repair the lamp. Three questions. Where is the area bound? Where is arbitrary model text discarded? And could a deterministic projection satisfy a simpler version of this requirement? Reapply the scenario to reset the fixture.
