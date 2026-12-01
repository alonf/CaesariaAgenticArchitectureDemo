# Lab 09 execution and edit evidence

Recorded on 30 November 2026, 06:40–06:57 local time, in one session, on commit `890d024` (branch `feature/workflow-durable-checkpoints`, working tree clean for everything outside `video-course/`), against the locally running demo stack (Aspire AppHost, built binaries of that commit, restarted fresh before the session). Windows; synthetic review narration. The earlier v3 recordings (`workflow-v3-*`, commit `c0f137a`) are no longer used by this unit.

## How it was recorded

- A clean Playwright Chromium (fresh context, dark colour scheme, 1920×1080 viewport, real 2× rendering), one browser per page so every page keeps painting. Only the page surface is captured (CDP screencast, 3840×2160); there is no browser chrome, history, account or desktop in any frame. A visible pointer is injected; every click is a real mouse press at the pointer.
- The Command Center assistant panel was widened to its maximum (640 px) with its own resize handle, and the Lab 15 panel above it was collapsed, before recording started.
- The crash is Demo Director's own **Kill and restart Operations Agent** control (with its confirmation); no process was killed by the recording scripts. The Director's "Rehearsal: no confirmations" box was checked to be off, so the confirmation is on screen.
- The editor and terminal are VS Code for the Web, served locally into the same clean browser (no profile, no extensions, status bar hidden so the git branch is not shown, prompt `PS caesarea>`). The file content, the edits, the commands and their output are real.
- No model call is involved: the remediation workflow is deterministic.
- At every captured hold the visible text of the Command Center page was checked for private path fragments (`AppData`, `:\Users`, the Windows user name): 46 checks, none found. The Director's text was checked after each restart, and both pages' full text again after the session: none.

## Source recordings (kept locally under `../production-batch/assets/`, git-ignored)

| File | What it holds |
|---|---|
| `workflow-v4-code-director.mp4` | Director: Workflow chip, two-change review, Confirm, update line; the Workflow Definition and Workflow Durability switches; Apply again during the open review; Apply again for the durability beat; Kill and restart (in memory), CHECKPOINTED, Kill and restart (checkpointed), each with confirmation and status line. |
| `workflow-v4-code-command-center.mp4` | Code-built definition card (two badges) and YAML tab; run 1 deny; run 2 stale approval; run 3 fresh approval; the in-memory run left waiting and the lost-run message; the checkpointed run left waiting, resumed with its marker, approved. |
| `workflow-v4-code-hub-read.mp4` | `GET https://localhost:7089/api/energy/assets/L-417` after run 3, raw and pretty-printed. |
| `workflow-v4-durable-hub-read.mp4` | The same read after the resumed run was approved. |
| `workflow-v4-yaml-director.mp4` | Director: Apply again, switch to YAML; later Apply again before the YAML deny. |
| `workflow-v4-yaml-command-center.mp4` | Badge flips to YAML; derived graph, engine graph and YAML tabs; YAML approve; YAML deny. |
| `workflow-v4-edit-editor-terminal.mp4` | Editor: gate block selected, deleted, saved; `ConditionGroup` → `If`, saved; terminal maximized, `git status --short workflows`, `git restore workflows/restore-remediation.yaml`, `git status --short workflows` (no output). |
| `workflow-v4-edit-command-center.mp4` | New fingerprint and gate-less diagram; run refused by execute; refused definition; refused run; fingerprint restored; normal approved run. |

Each recording has a `…-log.json` beside it: the time of every action and the on-screen rectangles of the panels, steps, badges and diagram nodes at each hold. `shots.json` and the highlight boxes were generated from those logs (`make_edit4.py` in the working folder of this revision).

## What each run showed (values from the saved evidence, `../production-batch/evidence/09v4-*.json`)

| Run | Definition, durability | Result |
|---|---|---|
| Deny | Code-built, in memory | Review for revision 8; approval Declined, execute Skipped, verify/complete Unresolved; Hub still on, override set, revision 8; no work item. |
| Stale approval | Code-built, in memory | Review for revision 8 left open; Apply again moved the Hub to 10; Approve → execute Skipped ("State changed after the operator approved … does not carry over"); Hub unchanged at 10. |
| Fresh approval | Code-built, in memory | Review for revision 10; all steps Completed; Hub `reportedIsOn=false`, `manualOverride=false`, last command "Restore scheduled mode" Succeeded, revision 11. |
| Crash, in memory | Code-built, in memory | Apply again (Hub 13); review for revision 13 (approval `00cf93a1…`) left open; Director: "Restarted: process 180220 was killed at 06:46:41; the AppHost started process 132848 at 06:46:46, on the same addresses. Switches set back: definition CODE-BUILT, durability IN MEMORY." Command Center: "Run 72ff1a66 did not survive the restart (durability: In memory). The Operations Agent restarted at 06:46:45; the run existed only in its memory and was waiting for approval, so the approval is gone and nothing was executed." Pending approvals after: none. Hub unchanged (on, override, 13). |
| Crash, checkpointed | Code-built, checkpointed | Review for revision 13 (approval `54d1a34e…`) left open; Director: "… process 132848 was killed at 06:48:02; the AppHost started process 176720 at 06:48:07 … durability CHECKPOINTED." Command Center: "Resumed after restart from checkpoint 66ee9786 at 06:48:08"; validate and policy Completed, approval Waiting; the same approval id `54d1a34e…` pending after the restart. Approve → all steps Completed; Hub off, override cleared, last command "Restore scheduled mode" (correlation of the run), revision 14. |
| Approve | YAML (`sha dfd3198cb962`), checkpointed | Review for revision 16; same steps and gate; Succeeded; Hub off, revision 17. |
| Deny | YAML, checkpointed | Review for revision 19; approval Declined, execute Skipped, Unresolved; Hub still on at 19; no work item. |
| Gate removed | YAML (`sha cbdfa4afbb32`) | No question; execute Skipped: "Refused: clearing the manual override on L-417 requires an operator approval for revision 19, and this run holds none. No command was issued." Hub unchanged at 19. |
| `kind: If` | YAML (`sha b03e1dfe7189`) | Definition refused on the card; Run: "The workflow could not be run: …"; nothing executed. |
| After `git restore` | YAML (`sha dfd3198cb962`) | Gate asks (revision 19); approved; Succeeded; Hub off at revision 20. |

`assets/card-stale.png` is drawn from `09v4-stale-pending.json` and `09v4-stale-hub-*.json` and asserts on them. `09v4-durability-panels.json` holds the Director status lines, the lost-run message, the resume marker and the run panel text before and after the approve.

`workflows/restore-remediation.yaml` was verified byte-identical to `HEAD` after the session (`git status --short workflows` empty).

Known limits of the capture: the browser-hosted editor does not reload a file changed on disk, so after `git restore` its text still showed the edited file; the video shows the restore in the maximized terminal only and proves it with git's output, the fingerprint on the definition card, and a run in which the gate asks again. The screencast stops sending frames when a page stops changing, so the last terminal picture (`assets/terminal-restored.png`) and the two pretty-printed Hub reads (`assets/hub-read-pretty.png`, `assets/hub-durable-pretty.png`) are stills of the recordings' last frames, not drawings. After each restart the Director's Tool Source switch (not part of this lesson) shows its default again, because only the definition and durability switches are set back.

## Edit

[shots.json](shots.json) maps each scene to real source footage; the two inserted scenes (`lab09-durability`, `lab09-checkpoint-code`) carry their shots in `teaching-edits.json`. `output/timeline.json` and `output/timed-shooting-script.md` hold the final ranges; captions are sidecar SRT/VTT and embedded. Code cards quote real lines with file name and line numbers and are rebuilt from the repository by `build-cards.py`, which finds each quoted line by its text and asserts it. Concept cards and the Microsoft Learn captures are labelled as such. Separate runs are never presented as one run. Audio was not listened to by the editor.
