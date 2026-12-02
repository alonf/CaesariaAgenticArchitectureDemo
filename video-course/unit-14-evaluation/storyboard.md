# Lab 14 — evaluation: does the agent still behave?

Outcome: explain why agents need evaluation, choose graders and tools, start a small requirement-driven suite, and read
two real evaluations of this agent. Book chapter 13, pages 172–179; `evaluation/assert_demo` and the Foundry evaluation
files at the repository root are the executable authority.

1. Overview: two questions (does it behave correctly today; will it still, tomorrow?) and the seven parts of the lab.
2. Why: behavior comes from model, instructions, tools and descriptions, framework and SDK, data; unit tests check code,
   evaluation checks behavior; protection, speed, direction.
3. The options: graders, who decides pass or fail (code checks, model judge, human review); the tools, each shown on
   its documentation page (Agent Framework evaluation / Microsoft.Extensions.AI.Evaluation, ASSERT, Foundry
   evaluations, Foundry Toolkit for VS Code), then the tools card as a summary.
4. How to start: real failures first, then tool-generated scenarios reviewed by people; the eight-item checklist.
5. Demo 1, ASSERT: requirements in cases.json, two compositions, the launcher, the real run's four results; the report:
   the baseline FAIL is a requirement that was checked and not met; the governed PASS and the evidence adapter.
6. Demo 2, Foundry: eval.yaml, rubric, generated dataset, the description it came from; the run in the Toolkit
   (result.json, Row 1 verdict); the portal (Add run, Compare runs, rows, one pass at 0.66 read dimension by dimension).
7. ASSERT or Foundry: use both, for different jobs.
8. Optimization: the loop and three rules.
9. Conclusions, then the exercise and three questions.

Only evaluation results are shown as failures. No deployment or shared cloud settings change; all Foundry footage is
read-only.
