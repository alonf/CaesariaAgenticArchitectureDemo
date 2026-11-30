# Optional Lab 17 — from finding to regression test

Re-cut 2026-11-27; code baseline `4e5a6d3`. The Foundry project has no Insights monitor, so no generated finding exists; none is shown or claimed. The lesson teaches the review loop on a real course incident. Terminal-style cards typeset real output from 2026-11-27 with identifiers masked; code cards show real repository lines. The Insights SDK surface (Azure.AI.Projects 3.0.0-beta.6) is beta. Synthetic narration.

## 01 — Lab 17: what Insights returned
**Picture:** Lab title card, the reader's help output, real monitor listing with zero monitors, package reference.

**Narration:** Lab seventeen: from finding to regression test. Evaluation checks requirements we already know to ask about. Foundry Insights works from the other side: a monitor reads real traces and proposes findings. So we asked. The repository's reader utility listed the Insights monitors, first for our agent, then for the whole project. Both calls completed, and both report a count of zero. No monitor exists, so there is no generated finding to read. We did not create one to fill the gap. And zero findings is not a health result. One caveat about the tool itself: it uses the Azure A I Projects package, version three beta six. That surface is beta, so type names may change.

## 02 — The reader keeps partial results honest
**Picture:** Real reader source with moving highlights, then the real missing-monitor run.

**Narration:** Read the utility before trusting its output. It follows every result page, asks for expanded details and counts unique identifiers. After a successful pass it prints a completion record with complete equals true. If anything throws, the catch block prints complete equals false and returns exit code two. Here is that path for real. We asked for a monitor that does not exist. The service answers not found; the reader prints complete false and exits with two. An error is never reported as an empty, healthy list. The reader only reads. It creates no monitor, starts no analysis and applies no fix.

## 03 — Observation, hypothesis, intervention
**Picture:** Loop card, then the real failed consultation and the later successful one from Lab 11.

**Narration:** With no generated finding, we use a real incident from this course and treat it the same way. Observation: in Lab eleven the caller gave up while the Security specialist was still working. Here is that failed run. Hypothesis: the H T T P attempt budget of that client, ten seconds, was shorter than the work. Intervention: a longer budget for that one client, and no automatic retry of the POST, because repeating a request can repeat its effect. A later consultation completed. That is encouraging, but one good run is not proof.

## 04 — Pin the explanation with two tests
**Picture:** Real test source, both tests with their assertions visible.

**Narration:** Open Operations Agent A P I Tests. The first test replaces the specialist with a handler that waits eleven seconds, longer than the old budget. Its assertions require status O K and exactly one call. The second test returns service unavailable at once. Its assertions require that same status back, and again exactly one call. So a failed POST is not repeated. Both tests are model-free. They pin the transport boundary. They say nothing about whether a model's answer is correct.

## 05 — Validate, and name the limits
**Picture:** Real test run output with moving highlights.

**Narration:** Now validate. We ran both tests again from the built test project. In the first, the response headers arrive after about eleven seconds with status two hundred, and the test finishes. In the second, the five oh three comes back after one attempt. The summary: two tests, zero failed. That confirms the boundary we pinned. It does not confirm every timeout, and a generated finding would get the same treatment: evidence, a competing explanation, a test that could fail, then a decision by a person.

## 06 — Pause, close the loop and investigate
**Picture:** Exercise card, then the Investigate card with the five spoken questions.

**Narration:** Pause and do the exercise. Pick one real failure from these labs. Write the observation, and the evidence for it. Write a hypothesis, and one competing explanation. Then write a regression test, and the result that would prove you wrong. Then investigate five questions. One: which evidence supports the cause, and which only shows timing? Two: what does an empty or incomplete finding list really mean? Three: could a prompt fix hide a deterministic transport bug? Four: which checks should be model-free? Five: who reviews a recommendation before code or policy changes?
