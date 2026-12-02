# Lab 14 — evaluation: does the agent still behave?

**Video:** [Agentic C# · Lab 14](https://youtu.be/TSE7rvwCDEA) · [all lessons (playlist)](https://www.youtube.com/playlist?list=PLZ_ujyH-n0JA)

Outcome: explain why an agent needs evaluation as well as tests, choose graders (code checks, a model judge, human
review), start a small requirement-driven suite, and read two real evaluations of this agent: ASSERT locally and a
Foundry evaluation of the hosted agent. Allow 45 minutes. Code baseline `59017d7`; book chapter 13 pages 172–179. Agent
and judges make real model calls against existing authorized resources; city data is synthetic. Results are samples,
not guarantees.

## Why, the options, how to start

An agent's behavior comes from the model, the instructions, the tools and their descriptions, the framework and SDK, and
the data it reads. Any of them can change while the code and its unit tests stay the same. Evaluation is the regression
test for behavior: protection (a broken behavior shows up before users see it), speed (a new model is checked in hours),
direction (improvement becomes a number you can compare).

- Graders (what looks at each answer and decides pass or fail): code checks (deterministic, exact; use them wherever a
  requirement can be checked by code), a model judge (semantic; check its verdicts against people), human review (the
  reference both are calibrated against).
- Tools, with their documentation (pages as shown in the video, captured 1 Dec 2026):
  - Agent Framework evaluation, which in .NET builds on `Microsoft.Extensions.AI.Evaluation` and runs in xUnit or MSTest:
    <https://learn.microsoft.com/en-us/agent-framework/agents/evaluation>,
    <https://learn.microsoft.com/en-us/dotnet/ai/evaluation/libraries>.
  - ASSERT (open source, requirement-driven; Demo 1): <https://responsibleai.github.io/ASSERT/>.
  - Foundry evaluations (cloud; built-in agent evaluators, rubrics generated from the agent, continuous evaluation;
    Demo 2): <https://learn.microsoft.com/en-us/azure/foundry/observability/how-to/evaluate-agent>.
  - Foundry Toolkit for VS Code (author and run from the editor, Windows or Mac):
    <https://code.visualstudio.com/docs/intelligentapps/evaluation>.
- Start, not with a framework and not with a blank page: (1) read real conversations and failures; (2) let the tools
  generate candidate scenarios (Foundry generates questions and a rubric from a description of the agent; ASSERT's
  `-Generate` expands a written requirement into candidate categories and cases without running the target) and review
  them; (3) together, 20–50 tasks that two experts would grade alike; (4) include what the agent must do and must never
  do; (5) code checks first, a judge only for the rest; (6) run each case more than once; (7) keep a baseline and
  held-out cases; (8) gate in CI on a real drop, and read the transcripts.

## Demo 1 — ASSERT, locally

ASSERT is an open-source evaluation framework (`responsibleai/ASSERT`, pinned here to a preview commit in
`evaluation/assert_demo/requirements.txt`) that scores recorded agent behavior against written requirements. The judge
is a `gpt-5.5` deployment, the same model family the agent uses by default, so treat its agreement as weaker evidence
than an independent check.

Follow [ASSERT setup](../../evaluation/assert_demo/README.md). Use a dedicated running local demo; the harness resets
fixtures and supplies scripted decisions, so do not interact with the switchboard while it runs. Read `cases.json` first.

```powershell
./scripts/Invoke-AssertDemo.ps1 -PrepareOnly -Arm both
./scripts/Invoke-AssertDemo.ps1 -Arm both -Case current-state -Captured
./scripts/Invoke-AssertDemo.ps1 -Arm both -Case forgotten-override -Captured
```

```bash
.venv-assert/bin/python -m evaluation.assert_demo.run --arm both --case current-state --captured
.venv-assert/bin/python -m evaluation.assert_demo.run --arm both --case forgotten-override --captured
```

`-Captured` stamps the report "CAPTURED / NOT LIVE": it marks a report shown after the run. Each run prints its artifact
folder; open `evaluation/assert_demo/artifacts/<run-id>/report.html`.

The video shows run `20261127T112736Z-2b976c` (27 Nov 2026): current-state PASS in baseline and governed;
forgotten-override FAIL in baseline (the Session-stage composition has no work-knowledge tool, so the required completed
`search_work_knowledge` is missing; judge status ok, `requirement_violation: true`) and PASS in governed; 166 seconds.
Only these two cases, once per arm, were measured. It compares compositions, not a controlled experiment isolating one
policy.

Trace the implementation: `evaluation/assert_demo/target.py` (`chat`: fixture reset, same session, Hub state before and
after; `checks`: completed tools and no direct device write; `project_observation`: public execution evidence, not raw
timing or hidden reasoning) and `run.py` (`collect_result`: incomplete evidence becomes ERROR, never PASS).

If the judge cannot be reached, the harness reports ERROR: that is a missing measurement, not a result. Check the
per-case log in the artifact folder and the judge configuration in the evaluation README. If your judge client receives
both a key and an Azure AD token, `run-with-aad.py` in this folder runs the same harness with Azure sign-in only (it
removes the conflicting variables in its own process and disables `.env` loading); the recorded run used it:

```powershell
.venv-assert/Scripts/python.exe video-course/unit-14-evaluation/run-with-aad.py --arm both --case current-state --case forgotten-override --captured
```

## Demo 2 — a Foundry evaluation of the hosted agent

Three files at the repository root define it (shown in VS Code with the Foundry Toolkit on a Mac, 1 Dec 2026):

- `eval.yaml`: the target (hosted agent `caesarea-operations`), the dataset, the evaluator and `eval_model: gpt-5.5`.
- `evaluators/caesarea-operations-behavior/rubric_dimensions.json`: eight weighted dimensions in plain language, for
  example `authoritative_state_grounding` (weight 9), `evidence_retrieval_and_citation`, `weak_evidence_retry_behavior`,
  `governed_action_execution`, `m365_read_only_boundary`.
- `datasets/caesarea-operations-behavior/caesarea-operations-behavior_dg.jsonl`: fifteen operator questions generated
  from the description in `.agent_configs/baseline/instructions.md`.

In the Foundry Toolkit, Evaluations → the evaluation → the run opens `result.json`: one row per question sent to hosted
version 13, with its conversation recorded; each row's dialog ends with the judge's verdict. In the Foundry portal the
same evaluation has **Add run** and **Compare runs**: change the model, the prompt or a tool, run the same dataset again
and compare. Open a row's details to read the score of every dimension and the judge's reason. Read every row, the
failures as well as the passes, before acting on the overall number.

## Then optimize

An optimizer (in Foundry, the agent optimizer) starts from an evaluation like this one: it scores the current agent,
generates candidates (instructions, tool descriptions, model), scores each on the same dataset and ranks them with their
cost; a person chooses and promotes. Keep held-out cases the optimizer never sees, run it against isolated resources
(optimization runs call the agent's tools), and never optimize what code enforces: the Hub's rules and the approvals
stay in code.

## Pause, verify, extend and reset

Run current-state first; predict the evidence, then compare tool status, answer and Hub state. Run forgotten-override in
both arms and explain any difference; wording and scores can vary. After the harness exits, Director → Lights On
Reported by a Client resets the incident; never reset during evaluation or a pending repair. Then add one requirement of
your own to the rubric and one case that tests it; do not promote generated cases or proposed fixes automatically.

Investigate: Which of your checks could be code instead of a judge? Could the judge miss a blind spot in the
specification? Why do repeated and held-out cases matter?
