# Lab 10 — revision notes (27 November 2026)

New export: `output/agentic-csharp-lab-10-rough-cut.mp4`, 06:16. Old export and timeline: `../.build/pre-fix-backup-20261127/unit-10-tool-approval/output/`. Source times below are seconds in the raw recording.

## Findings and changes

| Finding (old export time) | Change |
|---|---|
| Prepare sequence backwards; wrong shot still on the Workflow stage (01:00–01:09) | Rebuilt in recorded order: Director with stage "Workflow" (761) → Tool Approval chip on the Controller Fault card (765.6) → two-change review (766.6) → Confirm (771.4) → update line (772.0) → Command Center whose stage label reads "Tool Approval stage" and whose asset shows Health Faulted (778.8), both boxed → Walkthrough (781). The Workflow-stage shot is gone. |
| Deny / Approve clicks not shown (~01:22, ~02:02) | Deny press on screen (959.6–960.3). Approve press on screen (1106.8–1107.4). |
| Approval panel ~6 s, not zoomed (01:15–01:22, 01:57–02:01) | Panel zoomed 2.25× for about 9 s with capability, asset and summary boxed in turn; the second panel is zoomed as well. |
| Timeout message three small grey lines (02:06–02:16) | Zoomed 3× and boxed for the whole explanation. |
| Timeout shown as 00:01:40 with no note that the budget was raised (02:07–02:44) | Narration: "one minute and forty seconds in this recorded build. The client budget was raised after this take, so on current code you may not reproduce this timeout." (Current `Apps/CommandCenter.Web/Program.cs`: 190/200/210 s.) |
| "The service work-item list stayed empty" with no list (01:45–01:48) | Not in the raw footage. A card built from the saved lists `10-before-workitems.json` and `10-denied-workitems.json` (both `[]`) is shown, and the sentence now says "the saved work-item list". |
| Trace summary not legible | Trace shown in two zooms; RAN calls, both "DENIED - DID NOT RUN" labels and the "3 of 5 … 2 requested but not executed" line are boxed. |
| Existing Incident apply shown twice with the old timeout message visible (04:12–04:16) | The apply is shown once (source 10b-11 152–157.6: card, Apply Scenario pressed, applied time 06:05:59), then the Command Center with the Active Incident panel. Scene 06 starts at the new investigation; no second apply. |
| Comparison card near the end | New 27 s chapter before the exercise shows the shared card, column by column, then the "survives a restart" row and Lab 15. Scene 01 also uses the card instead of the Context Engineering slide. |
| Learn chapter | Kept, shortened to 31 s, with two boxes; one sentence added that this lab, unlike Lab 09, does use the documented mechanism. |
| Title / end card | Title card 3.5 s. End card 31 s with the three steps and the three spoken questions. |

## Not fixed, limits, pickups

- The approved run's final answer never arrived (timeout). It is presented as what it is; no successful answer is implied.
- Optional pickup: a live view of the empty work-item list after a denial. The card from saved JSON covers the claim.

## How this was verified

- After each render the whole export was decoded at 15 fps, every frame that differs from the previous kept frame was laid out on contact sheets (export seconds on each tile), and all sheets were read: picture against narration, zooms, highlight boxes, and privacy (browser chrome, account controls, paths, host names). Edited moments were re-checked at larger size by extracting the frame 1.6 s after the spoken phrase that anchors it.
- The last re-render only moved or shortened highlight boxes; it was swept again with coarser sheets.
- Audio was not listened to. Nothing here is a claim about how the voice sounds.
- All raw ranges used were looked at before use (15 fps around clicks, 5 fps elsewhere). No new mask or cut was needed for this unit. Crops exclude the browser/IDE title bar and status bar; full-frame shots are the app in full screen with no browser chrome.

## Editing notes

- `shots.json` and `teaching-edits.json` were rewritten; every shot uses `narration_anchor`, every highlight is a `phrase_markers` entry, and the old `*-words.base.json` files were deleted, so `seconds` and `hold` are literal.
- Cards are built by `build-cards.py` in this folder (Pillow, course background). Cards that show evidence values read them from `production-batch/evidence/*.json` and assert on them.
- Caption spellings: `production-batch/caption-terms.d/unit-10-tool-approval.json`.
- The clean Playwright pickups in `production-batch/assets/pickups-v2/` were not used: the original take contains the real select, review, confirm and result frames, and mixing takes would have shown different clock times and revisions.

## Round 2 (after independent review)

- **Card family:** title, Exercise and Investigate cards now come from the shared generator `unit-03-sessions/build-cards.py` with this unit's new `cards.json` (same fonts, sizes, colours and positions as Labs 03-07, 14, 15). The title card ("Lab NN" + subtitle) is held about 7-8 s. The single combined end card is replaced by two cards: Exercise, then Investigate when the questions are spoken. This unit's own `build-cards.py` now only builds the concept and evidence cards, restyled to the same header (cyan breadcrumb at 38, title at 64, gold takeaway line).
- **Stage-line box:** moved right so it no longer clips the word before "Stage:".
- **Wrong box at "Inspect the trace" (04:58.9):** the previous answer box now ends before the cut to the trace.
- **Stale timeout message before the first investigation (01:10.7):** the wide shot is replaced by a close crop of the Investigate button that excludes the old message.
- **CAPABILITY box:** enlarged so it no longer cuts the label.
- The Faulted box in the prepare chapter ends before the cut to the Walkthrough.
- Scene 01: the comparison card appears at "This third control"; the two boxes that fired before it were removed.

Verified by extracting frames at each changed moment after the re-render and by a de-duplicated sweep of the new export; audio not listened to.

## 29 November 2026 — after the Lab 09 rebuild

- Chapter "The documented function-tool approval mechanism": the sentence "Unlike the workflow lesson, this demo does use the documented mechanism" is no longer true, because Lab 09 now uses the framework request port. It reads: "Both lessons use a documented framework mechanism: there, a request port in the graph; here, a wrapper around the function." Only this chapter's narration was synthesized again; its timing base file was deleted so the highlights follow the new take.
- The shared comparison card (shown in chapter 01 and in "Three approval mechanisms side by side") carries the new Lab 09 wording; see `../unit-08-interactive-input/revision-notes.md`.
- Re-rendered. Checked on frames at the card, at its highlights, and at the two highlights of the changed chapter; the new sentence is in the captions. Audio not listened to.

## Rebuild of 30 November 2026: one clean session, a normal approved run

Everything above describes earlier cuts. In those, the approved run wrote WI-1 but its answer never arrived, and a chapter was built around that. The author decided that this accident is not part of the lesson. The application flow was recorded again, in one session, and the lesson now shows an ordinary approved run. The old export stays in `../.build/pre-fix-backup-20261127/unit-10-tool-approval/output/`; Lab 18 still takes its two short Lab 10 excerpts (the denial review and the denied trace) from that frozen copy.

New export: `output/agentic-csharp-lab-10-rough-cut.mp4`, 06:17, eleven chapters.

**What was recorded** (details and ids in `execution-evidence.md`): Director prepare, Command Center stage label and Walkthrough, a denied run, an approved run, direct reads of the work-item list and of the Energy Hub, the Existing Incident fixture, and the same investigation on it. Take 2 is the one used. Take 1 was complete up to the approved run and then stopped on a mistake in the capture script (it waited for a Director banner that Apply Scenario does not show); nothing of it is in the video. Neither take showed an error message or a missing answer.

**Chapters**

| Chapter | Status |
|---|---|
| 01 Three owners of a human decision | Kept; narration not synthesized again. The title card has a new outcome line. |
| Select and confirm Tool Approval | New footage, same narration (not synthesized again). |
| 02 Inspect and deny the selected call | New footage, new narration. |
| 03 Check execution, not just trace presence | New footage, new narration, evidence card rebuilt from the new saved lists. |
| 04 Approve, then verify the one write | New chapter; replaces the old chapter 04. |
| The documented function-tool approval mechanism | Kept, untouched. |
| 05 Follow the policy in code | Kept: the three files are unchanged since the footage was taken (`git log 843e0d0..HEAD` is empty for them, and the lines on screen were compared with the working tree). One box, on "the declined set", used to stay on screen for about a second after the cut to MaintenanceTools; it now ends at the cut. |
| Apply the Existing Incident fixture | New footage, same narration (not synthesized again). |
| 06 The best write may be no write | New footage, same narration (not synthesized again): the sentences still describe the new run exactly. A fourth shot shows the evidence line and the recommendation that name the open incident. |
| Three approval mechanisms side by side | Kept, untouched. |
| 07 Pause, verify and investigate | Narration and both cards reworded. |

**What the model did after the denial.** As in the earlier take, it asked for the same capability a second time with a shorter summary. No second review appeared, and the trace labels both calls "denied - did not run". The narration says exactly that, in chapter 03, where both entries are on screen.

**How the edit was made.** `shots.json` and `teaching-edits.json` were generated from the capture logs (`production-batch/assets/tool-approval-v2-*-log.json`): shot times from the logged actions, highlight rectangles from the logged element positions. The generator asserts what the narration claims (five requested and three run, the second request shorter than the first, one work item whose correlation matches the trace, lamp on and controller Faulted in the saved Hub read, `get_incident` present and no maintenance call in the last run). Narration was synthesized for chapters 02, 03, 04 and 07 only; their timing base files were removed, so `seconds` and `hold` are literal. Caption spellings are unchanged.

**Privacy.** The five new recordings (six since the highlight pass below) are registered in `production-batch/privacy-redactions.d/unit-10-tool-approval.json`. Every distinct frame of each was looked at (5 fps frame-difference sweep); they show only the Demo Director, the Command Center and the JSON pages. No mask or cut was needed.

**Checks on the final render.**
- `python video-course/production-batch/validate_media.py`: all 19 units pass.
- A frame at every shot start and every highlight (97 points) and at the end of every video shot (33) was looked at on the final export. No error or missing-answer message anywhere; boxes on the intended elements; only fixture data, clock times and correlation ids.
- The whole export at one frame per second (377 frames, 167 distinct) was looked at on the render before the last one. The last render changed one box in chapter 05; its one-per-second frames were compared tile by tile with the ones already seen: identical except the frame at 04:11, where the stray box is gone, and chapter 05 was looked at again second by second.
- Corrections made between renders: the Deny and Approve presses start a little earlier; the box on the fourth scenario card surrounds the whole card; the box in chapter 05 mentioned above.
- The words "timeout", "timed out" and "times out" do not occur in the narration, the captions, the cards or the handout.
- `idcheck.py`: three asset-id mentions, two flagged. Chapter 02: a 0.28 s pause after "L-417", where the sentence has a comma; `revoice.py` scored the take 0.8 and kept it. "Apply the Existing Incident fixture": "expected 1 mentions, recognised 0", which is the incident id INC-L417-001, not an asset id; that narration was not changed.
- Audio was not listened to. Nothing here is a claim about how the voice sounds.

**Known cosmetics.** The first Director shot shows the browser's focus outline around the page title, as in Lab 09. Held frames carry the "Paused for explanation" label. The editor tabs in the first two shots of chapter 05 show the file names of the earlier evidence captures (`10-approved-workitems.json`, `10-approved-hub.json`).

## Highlight boxes and JSON close-ups (30 November 2026, later)

Review after the rebuild: yellow boxes cut through or hugged the text they were meant to surround, and the two JSON reads in chapter 04 were small text in the top-left corner. No narration changed and nothing was voiced again. Length is still 06:17.

**Rule applied to every box, on kept and on new footage.** A box surrounds whole lines and whole elements. The yellow line keeps 10 px clear of the glyphs where there is room; where a neighbouring line is closer, the free gap is split. A labelled field is boxed with its label; a list item with its number. A code line that runs past the visible area gets a box that goes to the edge of the panel or of the picture.

**How.** The generator still takes the element positions from the capture logs, but only as the target. Each box is then fitted to the pixels of the frames it is drawn on (first, middle and last frame of its time on screen, taken from the source footage with the shot's crop): the glyphs inside the target are found, cut lines are completed, and each side is placed by the rule above. Thin rules and panel borders are not treated as text; the box steps outside a border that hugs the content. Every side of every box is then measured again independently (glyph ink under the line, clear pixels inside and outside), and the sides that measured tight were looked at enlarged. Five sides were set by hand where the thing next to the content is not text (the STEPS label above the first Walkthrough step, the rule under the stage label, the buttons under the review summary, a faint editor rule, a bracket-match frame).

**What changed besides the rectangles.**
- Chapter 04, work-item list: read again from the running service in a 640x360 page at 6x (new recording `tool-approval-v2-work-items-approved-large.mp4`), so the whole list fills the picture at three picture pixels per page pixel. The response is identical to the one saved after the approved run (asserted). Boxes: the whole array, the `workItemId` and `assetId` lines, the `correlationId` line.
- Chapter 04, Energy Hub: the same recording as before, now shown as its top-left quarter (four picture pixels per page pixel). Boxes: the `reportedIsOn` line and the whole `controllerHealth` object. The object is longer than the picture, so it runs on below.
- Chapter 05, last shot (MaintenanceTools): framed 156 source pixels lower. The stage check was at the very bottom of the picture, cut after its third line, and ran under the "Paused for explanation" label; it is now whole (lines 58 to 61) and clear of the label.
- Chapter 03, second trace close-up: framed 12 page pixels lower so that the summary-line box does not touch the pause label.
- Prepare chapter: the Director shots are framed slightly wider so that boxes do not sit on the picture edge; "The stage line reads" boxes the page header as one element (label, title and the line that ends with the stage), and the Faulted highlight boxes the four facts of the selected asset, because single rows are too close together for a box of their own.
- Chapter 02: the summary box starts on the word "summary" (half a second later), after the pointer has passed the last line on its way to Deny. The DENIED badge in chapter 03 and the question card in chapter 02 are outlined as elements.

**Measured with the coordinator's scan** (`scan.py`, two frames per second on the export; it reports 59 boxes because it also picks up the yellow map marker twice): before 6 edges through text and about 30 boxes flush against text; after 0 edges through text and 5 flagged tight. The five are single code or JSON lines whose neighbours are 8 to 10 px away (the correlation line, the call identifier, the declined set, the top of the asset check and of the stage check); the gap is split there and nothing touches. Every crop of the final scan was looked at.

**Pointer on highlighted text (fixed in a further pass the same day).** In three close-ups the recorded pointer rested on or passed over the highlighted text. Each now uses frames of the same take from before the pointer gets there, held for the time the shot had:
- the fresh review in chapter 03: the quarter second after the review appears, before the pointer enters the picture (the frames are identical to the later ones apart from the pointer);
- the applied time in the Existing Incident chapter: the shot ends while the pointer is still on the button it pressed, 0.2 s before it starts across the time; its box became 22 px narrower because the pointer is no longer part of what it surrounds;
- the Active Incident close-up: the panel 1.6 s earlier in the take, before the pointer comes to rest on the paragraph.
No narration, cut time or other box changed. The wide Command Center shot before the close-up still shows the pointer travelling to the panel. Scan after this pass: 59 boxes, 0 through text, 5 tight (the same five).

**Checks.** The validator's check passes for this unit (video, audio, captions, 11 chapters, narration tails, no long silence, full decode). The full `validate_media.py` run stopped at unit 11, which another edit was changing at that moment, so `media-validation.json` was not rewritten by this pass. The new recording was swept frame by frame (17 distinct frames, only the JSON page). The changed shots were looked at on the final export. Audio was not listened to.

## 30 November 2026 — the workflow can be durable now

Brief: `.build/durability-lessons-brief.md`. `lab10-compare` said "All three waits live in memory, so none of them survives a restart. Durable approval, through an external event, is Lab fifteen." The Lab 09 workflow can now checkpoint its wait, so the sentence now reads: "In this lab and in Lab eight, the wait lives in memory, so a restart loses it. The workflow in Lab nine can checkpoint its wait and resume it. Lab fifteen shows another way: Durable Task." Re-voiced (only this scene). The shared card changed (see Lab 08's notes); the boxes of `lab10-compare` and `lab10-01` now use the card's geometry file, with new boxes on the restart row and the footer. New export 6:21. Verified: frames every 1.5 s of the scene and of the card in scene 01, box scan after the final render: 60 boxes, 0 "cross", 5 "tight", none in either changed scene; all crops looked at, transcription of the re-voiced clip (normalisation differences only: numbers, "wait" heard as "weight"). Audio not listened to.
