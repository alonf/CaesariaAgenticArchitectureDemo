# Lab 09 — revision notes (27 November 2026)

New export: `output/agentic-csharp-lab-09-rough-cut.mp4`, 06:02. Old export and timeline: `../.build/pre-fix-backup-20261127/unit-09-workflow/output/`. Source times below are seconds in the raw recording.

## Findings and changes

| Finding (old export time) | Change |
|---|---|
| Prepare sequence backwards (01:00–01:09) | Rebuilt in recorded order from the raw take: Director with stage "Interactive Input" (17.0) → Workflow chip (23.4) → review with two changes (24.4) → Confirm (30.0) → update line (31.6) → Command Center with amber marker (44.4) → Walkthrough (46). |
| Deny and stale Approve clicks not shown (~01:21, ~02:16) | Deny press on screen (82.8–83.4). Stale Approve press on screen (150.8–151.3). Fresh Approve press on screen (634.4–635.0). |
| Stale-state action shown twice, Director time going back 05:45:20 → 05:43:41, "leave open" instruction after the fixture change (01:38–02:12) | The separate "clarity-stale" chapter is removed. Scene 03 is one sequence: second run → open review with revision 9 → Director before the change (applied 05:43:41) → Apply again pressed, applied time becomes 05:45:20 → card with the saved records (review 9, Hub 11) → back to the still-open review → Approve pressed → execute skipped, unresolved. |
| Revision 9 → 11 was only asserted | `assets/card-stale.png`, built from `09-stale-pending.json` and `09-changed-before-approval.json`. |
| Learn human-in-the-loop page implied the repo uses it (02:36–03:04) | Chapter rewritten. It says the gate does not use the framework request/response mechanism: `OperatorApprovalExecutor` parks a question in `PendingApprovalStore` and awaits it inside the executor, a custom in-process wait; no RequestPort or RequestInfoEvent in the repository. Picture: the Learn page for the first sentence, then `assets/card-approval-executor.png`, which renders the real executor source read from `RemediationWorkflow.cs` at build time. |
| Locals read while tiny; crop arrived late (03:39–04:05) | Locals are cropped to a 16:9 region as soon as "Now read Locals" is spoken; each value (ActionRequired, RequiresApproval, OperatorApproved, ValidatedStateRevision, Request, result) is boxed when read. |
| Visual Studio floating over the Command Center; Locals covering code; box through "PreconditionFailed" (03:14–04:13) | Every Visual Studio shot is cropped inside the VS window. The result box surrounds the PreconditionFailed and Status rows. |
| 168 wpm on the stale idea (02:01–02:36) | Sentences shortened; the idea is carried by the card and the ordered footage. |
| Comparison card reference | Scene 01 shows the shared card with the workflow column boxed. |
| Title / end card | Title card 3.5 s. End card 32 s with the three runs and the three spoken questions. |
| Narration said "approval required" for the Locals row | Now "requires approval", matching the row. |

## Not fixed, limits, pickups

- `windows-09-10.mp4` 273.6–330.6 (the Visual Studio Open File dialog masked by the raw sweep) is not used; the graph-builder shots end at 255.4 and the next shot starts at 608.2.
- Scene 04 is about 49 s with nine shots; it is dense, but every shot is anchored to its sentence.
- No pickup is needed.

## How this was verified

- After each render the whole export was decoded at 15 fps, every frame that differs from the previous kept frame was laid out on contact sheets (export seconds on each tile), and all sheets were read: picture against narration, zooms, highlight boxes, and privacy (browser chrome, account controls, paths, host names). Edited moments were re-checked at larger size by extracting the frame 1.6 s after the spoken phrase that anchors it.
- The last re-render only moved or shortened highlight boxes; it was swept again with coarser sheets.
- Audio was not listened to. Nothing here is a claim about how the voice sounds.
- All raw ranges used were looked at before use (15 fps around clicks, 5 fps elsewhere). No new mask or cut was needed for this unit. Crops exclude the browser/IDE title bar and status bar; full-frame shots are the app in full screen with no browser chrome.

## Editing notes

- `shots.json` and `teaching-edits.json` were rewritten; every shot uses `narration_anchor`, every highlight is a `phrase_markers` entry, and the old `*-words.base.json` files were deleted, so `seconds` and `hold` are literal.
- Cards are built by `build-cards.py` in this folder (Pillow, course background). Cards that show evidence values read them from `production-batch/evidence/*.json` and assert on them.
- Caption spellings: `production-batch/caption-terms.d/unit-09-workflow.json`.
- The clean Playwright pickups in `production-batch/assets/pickups-v2/` were not used: the original take contains the real select, review, confirm and result frames, and mixing takes would have shown different clock times and revisions.

## Round 2 (after independent review)

- **Card family:** title, Exercise and Investigate cards now come from the shared generator `unit-03-sessions/build-cards.py` with this unit's new `cards.json` (same fonts, sizes, colours and positions as Labs 03-07, 14, 15). The title card ("Lab NN" + subtitle) is held about 7-8 s. The single combined end card is replaced by two cards: Exercise, then Investigate when the questions are spoken. This unit's own `build-cards.py` now only builds the concept and evidence cards, restyled to the same header (cyan breadcrumb at 38, title at 64, gold takeaway line).
- **Stage-line box:** moved right so it no longer clips the word before "Stage:".
- **Stray box on the Walkthrough (01:10):** the amber-marker box now ends before the cut.
- **Static runs card:** five phrase-timed boxes (graph line, each run, the restart note).
- **Visual Studio text:** breakpoint shot cropped 2x; the executor and WorkflowBuilder shots use a crop aligned to the code (about 1.5x) that still shows the full conditional-edge lines.
- **Code card:** two more boxes (on "No RequestPort, no RequestInfoEvent…") so it is not static after the first two.

Verified by extracting frames at each changed moment after the re-render and by a de-duplicated sweep of the new export; audio not listened to.

## Rebuild of 29 November 2026 — new lesson on the new demo

Everything above describes the 27 November cut, which showed the old behaviour (a custom in-process gate, no definition switch). That cut is replaced. Its export stays in `../.build/pre-fix-backup-20261127/unit-09-workflow/output/` for comparison; nothing in the course uses it any more.

**Why:** the demo changed on `feature/workflow-declarative-requestport` (commit `c0f137a`): the approval gate is a framework `RequestPort`, the same workflow has a code-built and a YAML definition selected by a Director switch, Command Center shows a definition card with a badge and a run path coloured edge by edge, and the YAML is read from disk on every run.

**Order (as the author asked):** when and why → how much control → orchestration patterns → the custom graph in code → declarative or code → human in the loop the framework way → three ways to ask a human → the demo paths. 17 chapters; see `storyboard.md`.

**What is new**

- Script, shots, highlights, lab sheet, storyboard and evidence file were rewritten. `shots.json` and `teaching-edits.json` are generated from the capture logs (each recording has a `…-log.json` with the time of every action and the on-screen rectangles of panels, steps and diagram nodes), so every shot starts at a logged action and every highlight sits on a measured element.
- Seven new recordings `production-batch/assets/workflow-v3-*.mp4` (clean Playwright Chromium, dark, 1920×1080 at 2× rendering, page surface only). `windows-09-10.mp4` is no longer used by this unit.
- New cards from `build-cards.py` in this folder: why a workflow, control spectrum, orchestration patterns, two definitions, HIL sequence, three code cards and one YAML card (real lines with file name and line numbers; the script asserts the quoted lines are still where the card says), and the stale-revision evidence card (values read from `production-batch/evidence/09v3-*.json`).
- The shared comparison card (`unit-08-interactive-input/assets/card-approvals.png`) now says for Lab 09: asked by "the workflow graph: a request port at the approval step"; wait "in memory: the run waits on a request event; the host parks the question".

**Decisions worth knowing**

- The assistant panel was widened to its maximum with its own resize handle and the Lab 15 panel above it was collapsed before recording, so the run steps and the diagram are legible. A learner's panel is narrower by default; the lab sheet says how to widen it.
- The editor is VS Code for the Web in the same clean browser. It does not reload a file that changed on disk, so after `git restore` its text still showed the edit. The video therefore shows the restore in the maximized terminal only, and proves the result three ways: git's output, the fingerprint on the definition card, and a run in which the gate asks again.
- The renderer trims a shot to the narration slot that follows its anchor. Short slots ("Confirm", "Now deny", "Approve") therefore start a fraction of a second before the press so that the press itself is on screen; the git sequence is three short shots (one per command, each with its output) followed by a still of the final terminal frame (`assets/terminal-restored.png`, a frame of the recording, not a drawing).
- The Hub read ends on a still of the recording's last frame (`assets/hub-read-pretty.png`) because the capture stops when the page stops changing.
- Held video shots carry the pipeline's "Paused for explanation" label.
- Length: 12:27. The requested target was about 10–12 minutes. Nothing was padded; if it must be shorter, the cheapest cuts are chapter 07 (the comparison card, 24 s, also shown in Labs 08 and 10) and the second half of chapter 13 (the YAML deny, about 10 s).
- Not in the video: the no-action path (Security Operation) and the `WORKFLOW` breakpoint. Both are in the lab sheet.

**Verification**

- After each render: contact sheets of the first frame of every shot, of every highlight, and of the last frame of every video shot (the last-frame sheets are what exposed presses and git output being cut off in the second render). An export was then decoded frame by frame and all of its distinct frames (359) were read on sheets for picture against narration, box placement and privacy; the two highlight timings corrected after that sweep were checked again on extracted frames.
- All seven raw recordings were swept (every distinct frame at 5 fps; the editor recording with a lower threshold) and the text of each page was read at full resolution. Nothing private: fixture data, correlation ids, the repository folder name and the branch name. No mask or cut (`production-batch/privacy-redactions.d/unit-09-workflow.json`).
- `workflows/restore-remediation.yaml` is byte-identical to `HEAD` after the sessions.
- Spoken asset ids: `idcheck.py` hears all three "L-417" mentions correctly at the level of their neighbours; it flags one for a 0.32 s pause before the id (scene 12, after a colon). Left as is.
- Audio was not listened to. Nothing here is a claim about how the voice sounds.
