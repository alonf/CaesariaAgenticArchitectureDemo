# Lab 02 — revision notes (27 November 2026)

New export: `output/agentic-csharp-lab-02-rough-cut.mp4`, 8:02 (was 7:06). The previous export is in `../.build/pre-fix-backup-20261127/unit-02-agent-tool/output/`.

Every scene was re-authored: all shots now start on a spoken phrase (`narration_anchor`), all highlights are phrase markers, and the old base timings (`assets/*-words.base.json`) were deleted, so the numbers in `shots.json` and `teaching-edits.json` are literal. Zooms use `crop` (source pixels) instead of `focus`, which keeps the 4K detail.

## Findings and what changed

| Finding (old time) | Change | Checked by looking at |
|---|---|---|
| Address-bar dropdown, 00:30, 01:05, 02:32 (blocker) | The three holds came from source 418–422 s. That range is no longer used at all. Scene 01 now ends on the Command Center before any question (source 37–41 s); scene 02 stays on the context slide; scene 03 uses 393–403 s and 416 s. No shot touches the registered cuts (31.4–33.6, 420.3–422.7, 501.2–503.0, 838.7–849.6). | New export 0:12–0:42, 0:43–1:25, 2:17–3:10: no dropdown of any kind. |
| Static Director during the Walkthrough; answer and trace shown before "Then ask" (01:52–02:38) | Scene 03 is now linear: open Walkthrough (41.5 s) → Walkthrough steps zoomed and boxed → starting facts in the city panels → the pre-filled question → the Ask click and WORKING badge (383 s) → the answer (393 s) → the capability trace and summary line → unchanged city panels. Scene 02 no longer previews the result. | 2:17–3:10. |
| `StreetlightToolsCapability` narrated, only `EnergyTools.cs` shown (03:20–03:47) | The file was never opened in the take. `assets/code-card.png` (built by `build-cards.py` from the real file, lines 15, 29–30, 96–104, with line numbers) is shown while it is narrated, labelled "Code card from the repository (not opened in this take)"; narration says the same. | 4:23–4:43. |
| "One hundred second" timeout (04:57–05:06) | Narration now says the limit in this recorded take was 100 seconds (shown as 00:01:40), that current code allows about 200 seconds, and to trust the value in your own message. The message is zoomed and boxed. `lab.md` updated the same way. | 6:00–6:30. |
| Placeholder-endpoint anecdote without an action (06:36–06:50) | Anecdote removed. The preparation scene opens on a setup card with the real setting names and points to `lab.md` → *Configure the model*; the exercise repeats "check the model settings from the setup section". `lab.md` got that section (copied from the root README) and the wrong variable names `OperationsAgent__…` were corrected to `OperationsAgentApi__…`. | 1:26–1:43, 7:18–7:46. |
| Red `CS0103` watch entries unexplained (03:03–03:14) | One zoomed shot and two sentences: the names belong to another method, so the debugger reports they do not exist here. Scene 06 then points out that they have values. | 4:10–4:20, 5:01–5:12. |
| Debug-console payload too small, highlight on two of seven lines (04:07–04:57) | Console zoomed 1.43× from the 4K source; the box covers each whole value in turn (Exchange 0 received, the complete tool result, Exchange 1 received). | 5:19–5:59. |
| Prepare sequence order; return to the unconfirmed dialog | Select (beats row close-up) → review dialog → Confirm (button changes to "Preparing…") → update line, Now playing and readiness check. The setup instruction is spoken once (it was duplicated between the insert and scene 03). | 1:44–2:17. |
| Buttons already "Attaching…"; letterboxed Director crop (02:42–02:48, 05:39–06:00) | Attach scene shows the arm click on FUNCTION_TOOL, then the Attach click, Attaching, and "Debugger attached". All Director crops are 16:9. Detach scene shows Detach VS Code → click → Attach VS Code / "Debugger not attached". | 3:11–3:30, 6:51–7:17. |
| 63 s static exercise card; questions not on the card | Exercise card 28 s, questions card 15 s with the three spoken questions (`cards.json`, shared layout from `unit-03-sessions/build-cards.py`). | 7:18–8:02. |
| No lesson title | Title card for the first 5.5 s; "This is Lab two: the first function tool" is spoken. | 0:00–0:05. |

Other accuracy edits: "Visual Studio twenty twenty-six" (so the caption shows 2026); the statement that the breakpoint was hit is tied to the request staying in WORKING; the detach scene says only what is visible (FUNCTION_TOOL is no longer checked) without claiming why.

Caption spellings for this unit: `../production-batch/caption-terms.d/unit-02-agent-tool.json`.

## Verification

- Contact sheets of one frame per shot and per highlight (71 frames) were read against the narration; six placements were corrected and re-rendered. A browser tooltip ("Add this page to favorites") at the top of the first Director shot was cropped out. `validate_media.py` checks pass for this unit.
- Every-frame privacy pass on the final export (all 7,220 frames decoded, each frame that differs from the previous one kept, all kept frames looked at as contact sheets): no address-bar dropdown, no new-tab page, no account avatar, no endpoint host names, no user or machine names. Visible identifiers are local demo values only (localhost ports are cropped out in most shots, correlation identifiers, a local process id).

## Not fixed / pickups

- **Pickup (optional):** open `Services/OperationsAgent.Api/Services/Capabilities/StreetlightToolsCapability.cs` in VS Code at lines 96–104 for about 15 s, to replace the code card with real editor footage.
- **Pickup (optional):** the timeout shot was recorded with the old 100-second limit. A new take on current code would show the current value; until then the narration qualifies it.
- The first Ask in the raw take failed (placeholder endpoint) and is not shown; the lesson shows the later successful request. The clock on screen therefore jumps from 04:43 to 04:49 between the Walkthrough and the Ask; the zoomed crops hide the clock.
- The context slide is on screen for the whole of scene 02 (42 s) with eight moving highlights and no zoom change.
- The exercise card wraps three of its five lines.

## Requests for shared files

None required. Note for `teaching_clarity.focus_filter`: it scales to 1080p before cropping, so a `focus` zoom above about 1.3× is soft; `crop` avoids that.

## File changes outside the manifests

- `build-exercise.py` was removed: it wrote the old exercise card and would overwrite the new one. Cards now come from `cards.json` (`python unit-03-sessions/build-cards.py unit-02-agent-tool`) and `build-cards.py` (setup and code cards).
- The scenes were generated from one description per shot (crop, start phrase, boxes); the generated `shots.json` and `teaching-edits.json` are the source of truth and can be edited by hand.

## Second round (27 November 2026, after the independent review)

- **Exercise card static for 28 s (7:18–7:46):** the card now builds one step at a time as each step is spoken (`assets/exercise-1.png` … `exercise-4.png`, then the full card; made by `build-cards.py` from the shared-layout `exercise.png`). The longest hold on one state is 8 s. Checked at 7:19, 7:25, 7:32 and 7:38.
- **Tab strip and address bar at 0:11–0:25:** the shot is now a 16:9 crop below the browser chrome. The crop removes the left 208 px, so the page title and the City Domains column are cut off; the map, the workflow column and the agent panel are complete. Checked at 0:13 and 0:20.
- Duration unchanged (8:01). Captions were rebuilt with the shared two-line cap.
- Not repeated: the every-frame privacy pass. The second round adds no new source range (one tighter crop and card images only).
