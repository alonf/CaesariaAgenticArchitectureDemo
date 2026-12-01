# Lab 14 execution and edit evidence

Code footage: Windows take of 25 Nov 2026, baseline `59017d7` (`../production-batch/assets/windows-14-evaluation.mp4`). Evaluation runs, terminal footage and both reports: 27 Nov 2026 on the running local demo. Synthetic review narration.

## Evaluation runs shown in the video (27 Nov 2026)

| Run | Command (repository root, PowerShell 7) | Result |
|---|---|---|
| `20261127T112542Z-fb1702` | `./scripts/Invoke-AssertDemo.ps1 -Arm both -Case current-state,forgotten-override -Captured` | `current-state / baseline` → ERROR after 73 s; launcher exit code 2. Judge error in `current-state/baseline.log`: `api_key`, `azure_ad_token` and `azure_ad_token_provider` are mutually exclusive. Report: one ERROR row, execution checks passed, `"scores": []` |
| `20261127T112736Z-2b976c` | `.venv-assert/Scripts/python.exe video-course/unit-14-evaluation/run-with-aad.py --arm both --case current-state --case forgotten-override --captured` | PASS, PASS, FAIL (forgotten-override baseline: missing `completed:search_work_knowledge`; judge status ok, `requirement_violation: true`), PASS; 166 s; exit 0 |

Judge: `azure/gpt-5.5` with Azure sign-in. Terminal environment, set off screen before recording: `AZURE_API_BASE`, `AZURE_API_VERSION`, `ASSERT_AZURE_USE_AAD=1`; `AZURE_API_KEY`, `AZURE_OPENAI_API_KEY`, `OPENAI_API_KEY` and the AD-token variables removed from that process. The harness drove stage and scenario on the local demo during both runs; afterwards the demo was returned to Deterministic / Normal Operation.

The earlier complete run `20261125T044722Z-5fd3b0` and the earlier ERROR report (25 Nov) are no longer shown. The four results are the same as on 25 Nov; the wording of the answers differs.

## New sources (git-ignored, under `../production-batch/assets/`)

- `windows-14-terminal-error-v2.mp4` (88 s), `windows-14-terminal-run-v2.mp4` (184 s), `windows-14-terminal-log-v2.mp4` (16 s): one dedicated console window captured by window title with ffmpeg gdigrab — client area only, never the desktop. Prompt `PS caesarea>`, Consolas 26, 132×34 characters (2376×1326, padded to 2376×1336). The command line is written to the console character by character by the capture script and then executed as written; the output is the command's own. Waits are cut in the edit and the narration says so.
- `windows-14-report-error-v2.mp4` (34 s), `windows-14-report-final-v2.mp4` (99 s): the generated `report.html` files opened from disk in a profile-less Playwright Chromium (no address bar), with real clicks on "Answer, checks, and trace evidence" and "Raw scores and observations". 3840×2160 screenshots of the same page states are in `evaluation-v2-stills/`; `assets/v2-*.png` are crops of them with editorial yellow frames (`build-live-stills.py`).
- Registered in `../production-batch/privacy-redactions.d/unit-14-evaluation.json`.

`apply-live-run.py` and `apply-live-docs.py` record the edit made on 27 Nov; the pre-edit script, shots and teaching edits are in `../.build/lab14-*.before-live.*`. `assets/command-card.png` and `assets/log-card.png` are no longer used.

Automated media verification checks decoding, streams, caption bounds and chapter alignment; an every-distinct-frame pass of the new export was reviewed. These checks do not replace the author's own pedagogical and audio review.

## 1 Dec 2026 rebuild: what the video uses now

- ASSERT: `windows-14-evaluation.mp4` (cases.json at 40–41 s, launcher at 281 s, target.py as before), only the end of
  `windows-14-terminal-run-v2-framed.mp4` (178–184 s, cropped below the command line: the four results and the artifact
  folder), and the complete-run report `windows-14-report-final-v2.mp4` with its `v2-final-*`, `v2-base-*`, `v2-gov-*`
  stills. The ERROR run (`windows-14-terminal-error-v2*`, `windows-14-report-error-v2.mp4`, `windows-14-terminal-log-v2*`,
  `v2-error-*`) and the wrapper command line are no longer shown.
- Foundry (author's Mac over VNC, 1 Dec 2026, read-only; action logs beside each file): `lab14-foundry-vscode.mp4`
  (4.6–13.6 s, 18 s, 57 s, 110 s, 152 s, 174.5–179 s, 242 s; card from 296 s), `lab14-foundry-portal.mp4` (1–9 s; cards
  from 35 s and 67 s), `lab14-foundry-row6.mp4` (cards from 30 s, 140 s, 150 s). Evaluation `caesarea-operations-behavior`,
  hosted agent `caesarea-operations` version 13, 15 rows, judge `gpt-5.5`. What may be shown from these takes, and the
  crops that keep the rest out, are listed in `revision-notes.md`.

Foundry evaluation shown: `caesarea-operations-behavior`, created 5 Sep 2026 23:52 (portal 05/09/2026; the Toolkit
shows 9/5/2026 11:52 PM), one completed run against hosted version 13, 15 rows, judge `gpt-5.5`. Shown: the run list,
the result table, Row 1's two verdict rows (Passed 1/1, Pass: 0.75), the portal's evaluation-page header, rows 0–7 of
the run (all Pass), and row Index_7 (0.66): score, title with Pass, evidence citation (3), retry (3), cross-domain
(N/A) and Microsoft 365 boundary (4). Cropped away: the 73% / 11-of-15 run row, the overall-metric box, rows 8–14,
the row 8 and row 0 dialogs, Row 1's reason, and row Index_7's summary and its grounding, uncertainty, governed-action
and general-quality reasons. ASSERT: only the complete run `20261127T112736Z-2b976c`.

Public documentation stills (1 Dec 2026), shown in the options and how-to-start scenes: see
`../production-batch/assets/clarity/lab14-docs-provenance.json`.
