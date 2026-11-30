# Lab 09 execution and edit evidence

Recorded in the night of 28–29 November 2026 on commit `c0f137a` (branch `feature/workflow-declarative-requestport`, working tree clean for everything outside `video-course/`), against the locally running demo stack (AppHost, built binaries of that commit). Windows; synthetic review narration.

## How it was recorded

- A clean Playwright Chromium (fresh context, dark colour scheme, 1920×1080 viewport, real 2× rendering) — one browser window per page, so every page keeps painting. Only the page surface is captured (CDP screencast, 3840×2160); there is no browser chrome, history, account or desktop in any frame. A visible pointer is injected; every click is a real mouse press at the pointer.
- The assistant panel of the Command Center was widened to its maximum (640 px) with its own resize handle, and the Lab 15 panel above it was collapsed, before recording started.
- The editor and terminal are VS Code for the Web, served locally into the same clean browser (no profile, no extensions, prompt `PS caesarea>`). The file content, the edits, the commands and their output are real.
- No model call is involved: the remediation workflow is deterministic.

## Source recordings (kept locally under `../production-batch/assets/`, git-ignored)

| File | What it holds |
|---|---|
| `workflow-v3-code-director.mp4` | Director: Workflow chip, two-change review, Confirm, update line; the Workflow Definition switch (Code-built); later Apply again during the open review. |
| `workflow-v3-code-command-center.mp4` | Code-built definition card and YAML tab; run 1 deny; run 2 stale approval; run 3 fresh approval. |
| `workflow-v3-code-hub-read.mp4` | `GET https://localhost:7089/api/energy/assets/L-417` after run 3, raw and pretty-printed. |
| `workflow-v3-yaml-director.mp4` | Director: Apply again, switch to YAML; later Apply again before the YAML deny. |
| `workflow-v3-yaml-command-center.mp4` | Badge flips to YAML; derived graph, engine graph and YAML tabs; YAML approve; YAML deny. |
| `workflow-v3-edit-editor-terminal.mp4` | Editor: gate block selected, deleted, saved; `ConditionGroup` → `If`, saved; terminal panel maximized, then `git status --short workflows`, `git restore workflows/restore-remediation.yaml`, `git status workflows`. |
| `workflow-v3-edit-command-center.mp4` | New fingerprint and gate-less diagram; run refused by execute; refused definition; refused run; fingerprint restored; normal approved run. |

Each recording has a `…-log.json` beside it: the time of every action and the on-screen position of the panels, steps and diagram nodes at each hold. `shots.json` and the highlight boxes were generated from those logs.

## What each run showed (values from the saved evidence)

| Run | Definition | Result |
|---|---|---|
| Deny | Code-built | Review for revision 33; approval Declined, execute Skipped, verify/complete Unresolved; Hub still on, override set, revision 33; no work item. |
| Stale approval | Code-built | Review for revision 33 left open; Apply again moved the Hub to 35; Approve → execute Skipped ("State changed after the operator approved … does not carry over"); Hub unchanged at 35. |
| Fresh approval | Code-built | Review for revision 35; all steps Completed; Hub `reportedIsOn=false`, `manualOverride=false`, last command "Restore scheduled mode" Succeeded, revision 36. |
| Approve | YAML (`sha dfd3198cb962`) | Review for revision 38; same steps and gate; Succeeded; Hub off, override cleared, revision 39. |
| Deny | YAML | Review for revision 41; approval Declined, execute Skipped, Unresolved; Hub still on at 41; no work item. |
| Gate removed | YAML (`sha cbdfa4afbb32`) | No question; execute Skipped: "Refused: clearing the manual override on L-417 requires an operator approval for revision 44, and this run holds none. No command was issued." The run has no `approval` row; Hub unchanged at 44. |
| `kind: If` | YAML (`sha b03e1dfe7189`) | Definition refused on the card; Run: "The workflow could not be run: …"; nothing executed. |
| After `git restore` | YAML (`sha dfd3198cb962`) | Gate asks (revision 44); approved; Succeeded; Hub off at revision 45. |

Saved JSON (local, git-ignored, `../production-batch/evidence/09v3-*.json`): Hub state after each run, the pending approval of the stale run, the Hub before and after Apply again, and the YAML definition endpoint answers for each file state. `assets/card-stale.png` is drawn from these files and asserts on them.

`workflows/restore-remediation.yaml` was verified byte-identical to `HEAD` after the session (`git status --short workflows` empty, same SHA-256).

Known limit of the capture: the browser-hosted editor does not reload a file changed on disk, so after `git restore` its text still showed the edited file. The video therefore shows the restore in the maximized terminal only, and proves the result with git's own output, the fingerprint on the definition card, and a run in which the gate asks again. The last terminal picture in that chapter is a still of the recording's final frame (`assets/terminal-restored.png`), and the Hub read ends on `assets/hub-read-pretty.png`: both are frames of the recordings, not drawings.

## Edit

[shots.json](shots.json) maps each scene to real source footage; `output/timeline.json` and `output/timed-shooting-script.md` hold the final ranges; captions are sidecar SRT/VTT and embedded. Code cards quote real lines with file name and line numbers and are rebuilt from the repository by `build-cards.py`, which asserts that the quoted lines are still where the card says. Concept cards and the two Microsoft Learn captures are labelled as such; the five built-in orchestration patterns are explained, not demonstrated. Separate runs are never presented as one run. Audio was not listened to by the editor.
