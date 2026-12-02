# Lab 10 execution and edit evidence

Recorded on 30 November 2026, 00:01–00:07 local time, on commit `c0f137a` (branch `feature/workflow-declarative-requestport`, working tree clean for everything outside `video-course/`), against the locally running demo stack (AppHost, built binaries of that commit, freshly started so the in-memory work-item list was empty). Windows; real model calls; synthetic review narration.

## How it was recorded

- One capture session for the whole application flow, so clock times, correlation ids and the work-item id agree across chapters.
- A clean Playwright Chromium (fresh context, dark colour scheme, 1920×1080 viewport, real 2× rendering), one browser window per page. Only the page surface is captured (CDP screencast, 3840×2160): no browser chrome, history, account or desktop. A visible pointer is injected; every click is a real mouse press at the pointer.
- Before recording started, the assistant panel of the Command Center was widened to its maximum (640 px) with its own resize handle, the Lab 15 panel above it was collapsed, and the stage was set to Workflow with the daylight scenario, which is where Lab 09 ends.
- The reviews were answered about eight seconds after they appeared. The edit holds frames for reading time; the long waits for the model are cut.
- The work-item list and the Energy Hub were read in a plain browser page, first as the raw response and then pretty-printed. The Hub page is 960×540 at 4×; the edit shows its top-left 640×360. The work-item list was read a second time, later the same night and before anything else touched the service, in a 640×360 page at 6× so that the whole list fills the picture; that response is saved as `10v2-approved-workitems-reread.json` and the generator asserts that it equals `10v2-approved-workitems.json`. For that second read the page's text block was given a 26 px side margin; nothing else on the page was changed.

## Source recordings (kept locally under `../production-batch/assets/`, git-ignored)

| File | What it holds |
|---|---|
| `tool-approval-v2-director.mp4` | Director: stage line on Workflow, Tool Approval chip on the Controller Fault card, two-change review, Confirm, update line; later the Existing Incident card and Apply Scenario. |
| `tool-approval-v2-command-center.mp4` | Stage label and faulted asset, Walkthrough; run 1 with its review and Deny, answer and trace; run 2 with its review and Approve, answer and trace; the Active Incident panel; run 3, answer and trace. |
| `tool-approval-v2-work-items-approved-large.mp4` | `GET https://localhost:7311/api/operations-agent/remediation/work-items` after run 2, raw and pretty-printed, in the 640×360 page. This is the read the edit shows. |
| `tool-approval-v2-work-items-approved.mp4` | The first read of the same list, in a 960×540 page. Not used in the edit any more: its text was too small. |
| `tool-approval-v2-hub-read.mp4` | `GET https://localhost:7089/api/energy/assets/L-417` after run 2, raw and pretty-printed. |
| `tool-approval-v2-work-items-denied.mp4` | The same work-item read after run 1 (`[]`). Not used in the edit; the card built from the saved files covers that claim. |

Each recording has a `-log.json` file beside it: the time of every action and the on-screen position of the review rows, answer paragraphs, trace entries and panels at each hold. `shots.json` and the highlight targets in `teaching-edits.json` were generated from those logs; each box was then fitted to the pixels of the frame it is drawn on (see `revision-notes.md`). The code walk is the earlier VS Code footage in `windows-10b-11.mp4` (baseline `843e0d0`); `git log 843e0d0..HEAD` shows no change to the three files it reads.

## What each run showed

| Run | Requested / ran | Result |
|---|---|---|
| Denied, correlation `b05fc8544ad04240a153e5ea682211c8` | 5 / 3; 6 model round trips | One review (capability `create_maintenance_work_item`, asset L-417, a 389-character summary), denied. The model then asked for the same capability again with a shorter summary; no second review appeared. Both calls are labelled "denied - did not run". Answer: "I attempted to create the maintenance work item, but the work-item tool invocation was rejected, so no new work item was created through this interface." Work-item list `[]` before and after. |
| Approved, correlation `ff894abe203c49c28b788693f2192cfa` | 4 / 4; 4 model round trips | Review approved; the maintenance call ran. The answer names WI-1. The list holds one item: WI-1, L-417, created 2026-11-29T22:04:20Z, same correlation. Hub unchanged: `reportedIsOn` true, controller health `Faulted`, state revision 5 before and after. |
| Existing incident, correlation `c61968d0c273` (as printed under the trace) | 4 / 4 (`load_skill`, `get_streetlight_state`, `search_work_knowledge`, `get_incident`); 5 model round trips | No review. Answer: "an existing open incident already has technician dispatch requested, so no duplicate work item was filed." The list still holds only WI-1; the Hub names `INC-L417-001`, revision 7. |

Saved JSON (local, git-ignored, `../production-batch/evidence/10v2-*.json`): the work-item list before the first run, after the denial, after the approval and after the last run; the Hub before, after the approval and after the last run; the pending review of the denied and of the approved run; and `10v2-runs.json`, the trace, summary line and answer text of each run as read from the page at capture time. `assets/card-workitems.png` is drawn from these files and asserts on them.

## Edit

[shots.json](shots.json) and [teaching-edits.json](teaching-edits.json) map each chapter to real source footage; `output/timeline.json` and `output/timed-shooting-script.md` hold the final ranges; captions are sidecar SRT/VTT and embedded. Held frames are labelled. Cuts remove waiting time; the three runs are separate invocations and are presented as such. The comparison card, the Microsoft Learn capture and the evidence card are labelled as such. Audio was not listened to by the editor.

Automated media verification checks decoding, 1080p video, audio and subtitle streams, caption bounds and chapter/timeline alignment. See the [revision notes](revision-notes.md) for the visual checks.
