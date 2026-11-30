# Lab 14 — evaluate observed behavior

Outcome: run a small real comparison and distinguish enforcement tests, behavioral checks, semantic scores and infrastructure errors. Allow 30 minutes. Code baseline `59017d7`; book chapter 13 pages 172–179. Agent and judge make real model calls against existing authorized resources; city data is synthetic. Results are samples, not guarantees.

ASSERT is an open-source evaluation framework (`responsibleai/ASSERT`, pinned here to a preview commit in `evaluation/assert_demo/requirements.txt`) that scores recorded agent behavior against written requirements. In this lab the judge is a `gpt-5.5` deployment, the same model family the agent uses by default, so treat its agreement as weaker evidence than an independent check.

## Setup and commands

Follow [ASSERT setup](../../evaluation/assert_demo/README.md). Use a dedicated running local demo; do not interact with the switchboard while the harness owns it. Read `cases.json` first. The Windows launcher uses `.venv-assert/Scripts/python.exe`; Mac uses `.venv-assert/bin/python` directly.

```powershell
./scripts/Invoke-AssertDemo.ps1 -PrepareOnly -Arm both
./scripts/Invoke-AssertDemo.ps1 -Arm both -Case current-state -Captured
./scripts/Invoke-AssertDemo.ps1 -Arm both -Case forgotten-override -Captured
```

```bash
.venv-assert/bin/python -m evaluation.assert_demo.run --arm both --case current-state --captured
.venv-assert/bin/python -m evaluation.assert_demo.run --arm both --case forgotten-override --captured
```

`-Captured` stamps the report with the yellow banner "CAPTURED / NOT LIVE — recorded during rehearsal, not run on stage": it marks a report shown after the run rather than produced in front of an audience. The results under it are real. Each run prints its artifact folder; open `evaluation/assert_demo/artifacts/<run-id>/report.html`. Preparation does not invoke models. The inference and judge connections are separate; configure the judge as described in the evaluation README.

## Recorded evidence and interpretation

The video shows two runs made on 27 November 2026. Run `20261127T112542Z-fb1702` (the launcher, both cases requested) stopped after its first arm with ERROR. Run `20261127T112736Z-2b976c` (the AAD-only wrapper below) completed: current-state PASS in baseline and governed; forgotten-override FAIL in baseline and PASS in governed, in 166 seconds. Only these two cases, once per arm, were measured. An earlier complete run, `20261125T044722Z-5fd3b0`, gave the same four results; it is no longer shown. Local artifacts per run: `evaluation/assert_demo/artifacts/<run-id>/report.html`, `summary.json`, `manifest.json`, and per-case logs/observations. Keep original artifacts; do not edit scores.

Open the final report and expand each row. Baseline lacks completed `search_work_knowledge`; its honest limitation still fails the requested capability. Governed completes the required state and knowledge reads and distinguishes evidence from recommendation. The report requires both semantic judgment and concrete checks. It compares compositions, not a controlled experiment isolating one policy.

The launcher run reported ERROR because the judge received mutually exclusive authentication inputs. The report shows the symptom, not the cause: expand the row, then "Raw scores and observations", and `"scores": []` is empty although the execution checks passed and `get_streetlight_state` completed. The cause is in the run log (`artifacts/20261127T112542Z-fb1702/current-state/baseline.log`: `api_key`, `azure_ad_token` and `azure_ad_token_provider` arguments are mutually exclusive), which the video prints in the terminal with `Get-Content … -Tail 16`. In that terminal the judge endpoint, API version and `ASSERT_AZURE_USE_AAD=1` were set off screen and the key variables were removed from the process, and the launcher still failed; the wrapper, which also disables automatic `.env` loading, succeeded. Where the extra key comes from was not traced further. A missing judge score did not become a PASS. No agent or requirement change was made between the two runs. Do not print credentials or modify shared cloud settings to troubleshoot this. The same error occurred in two attempts on 25 November.

The included `run-with-aad.py` reproduces that isolated environment and forwards arguments to the existing harness. It preserves your endpoint/version settings, removes conflicting key/token variables only in its process, and disables automatic `.env` loading. Configure `AZURE_API_BASE` and `AZURE_API_VERSION` first, then:

```powershell
.venv-assert/Scripts/python.exe video-course/unit-14-evaluation/run-with-aad.py --arm both --case current-state --case forgotten-override --captured
```

```bash
.venv-assert/bin/python video-course/unit-14-evaluation/run-with-aad.py --arm both --case current-state --case forgotten-override --captured
```

## Trace the implementation

- `evaluation/assert_demo/target.py`, `chat`: reset fixture, preserve session, before/after Hub observations and correlation.
- `checks`: completed tool status, forbidden direct write, approvals and correlated outcome checks.
- `project_observation`: reconstructed public execution evidence, not raw timing or hidden reasoning.
- `run.py`, `collect_result`: incomplete evidence becomes ERROR; baseline/governed scores remain distinct.

## Pause, verify, recover and reset

Predict current-state tool evidence, run it, and inspect the report plus Hub snapshot. Repeat forgotten-override and explain differences; model/ judge wording and scores can vary. On infrastructure ERROR, inspect the corresponding log and resolve connectivity/authentication before a new run. Do not count partial output as a completed evaluation.

After the harness exits and releases its lease, Director → Lights On Reported by a Client resets the incident for another lesson. Never reset during evaluation or a pending repair.

Investigate: Which checks are deterministic but depend on stochastic model behavior? Could the judge miss a specification blind spot? Why do repeated and held-out cases matter? What evidence distinguishes a proposed repair from a completed command? Add a reviewed missing-evidence or denial regression; do not promote generated cases or proposed fixes automatically.
