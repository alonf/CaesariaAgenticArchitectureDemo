# Lab 06 — revision notes (27 November 2026)

New export: `output/agentic-csharp-lab-06-rough-cut.mp4`, 04:40 (was 04:27). Times below are in the new export.

## What changed

| Finding (old time) | Change | Verified |
|---|---|---|
| No lesson title | Title card `assets/title.png` for the first 6 s. | Frame 00:04. |
| Prepare runs backwards (00:34–01:00) | Scene 01 ends on the Director before Skills is selected (stage: Memory). Prepare is one pass: Skills chip (boxed) → click, dialog appears → dialog close-up with Confirm → Confirm → ready banner "Stage set to Skills" (boxed) → Command Center. Scene 02 starts in the Command Center. | Frames 00:33, 00:36, 00:46, 00:52.4, 00:54.3, 00:57; sheets 00:35–00:55. |
| Walkthrough promises "edit one rule and re-run"; narration later says the procedure was not edited (00:21–00:30, 01:03) | The walkthrough is zoomed with step 3 boxed while a new sentence says: "Its last step, editing one rule and re-running, is optional; we do not edit the procedure in this recording." | Frame 01:13.6. |
| 20 s frozen on "Investigating…" (01:06–01:28) | 8 s, as a close-up of the Investigating button and the operator question, under "Watch for the skill-load call in the trace…". | Frame 01:29. |
| Incident Brief summary and recommendation only in the wide shot (01:36–02:04) | Seven close-ups follow the narration: executive summary (boxed), observed-state table, evidence, classification (boxed), technician note (boxed), recommended next action (boxed), then the map marker still "On · Schedule mismatch" for "The lamp remains on". | Frames 01:38, 01:41, 01:44, 01:47, 01:50, 01:58, 02:03. |
| "Procedure LOADED" card cut at the bottom edge (01:51–02:04, 02:36–02:44) | The card sits in the bottom strip that the shared mask covers, so a still `assets/procedure-loaded.png` (3× crop of the genuine frame at 478 s, full-screen browser, no status bar) shows the whole card with the LOADED badge boxed when the narration says "The procedure card says Loaded". The trace close-up before it boxes the `load_skill` call. | Frames 02:44, 02:47; sheet frame 02:47.13. |
| Narration refers to `PrepareAsync` / `Describe`, below the visible region (03:09–03:42) | Narration changed to what is visible: "Below this region, PrepareAsync snapshots what was advertised" (the `PrepareAsync` signature at the bottom of the frame is boxed) and "Describe, which is off screen here, marks a skill as loaded only when…". | Frame 03:38.7 (sheet). |
| `DisableLoadSkillApproval = true` on screen for 33 s, never mentioned | New sentence: "Notice DisableLoadSkillApproval set to true. Approval for loading a skill is deliberately turned off in this stage; it returns in the tool-approval lab." The option is boxed. Wording follows the comment on screen ("Approval for load_skill is disabled here and returns in the ToolApproval stage"). The closing sentence now says the Markdown "does not bypass stage limits or Hub rules" instead of "approval controls". | Frames 03:25, 03:35. |
| SKILL.md preview | Zoomed; ordered steps and the mandated report format boxed when named. | Frames 02:59, 03:06. |
| Learn page static 30 s | Three views (page, zoom on the definition, page). | Frame 02:20. |
| End card static 44 s | Narration shortened; Exercise card (21 s) then Investigate card (21 s) with the three spoken questions. | Frames 04:10, 04:30. |

## Files

`shooting-script.md` (scenes 01–06 edited directly), `shots.json`, `teaching-edits.json`, `cards.json`, `assets/title.png`, `exercise.png`, `questions.png`, `assets/procedure-loaded.png`; caption spellings in `production-batch/caption-terms.d/unit-06-skills.json` ("Disable Load Skill Approval" → `DisableLoadSkillApproval`, "Prepare Async" → `PrepareAsync`). `assets/*-words.base.json` removed.

## Privacy

Every distinct frame of the export was viewed (80 frames): demo applications, repository code and SKILL.md preview, Microsoft Learn, cards. The Quick Open ranges of the raw recording (488.2–489.8 s, 509.9–511.4 s) are not used. `procedure-loaded.png` was inspected at full size.

## Not fixed

- `Describe` is not on screen in any recorded frame; the narration now says so.
- The first code view (4.6 s) is the whole editor at normal size before the zoom.
- The Command Center in this recording is scrolled a few pixels to the right ("…ntrol Center"); it is in the raw capture.
- "Paused for explanation" label on frozen frames comes from the shared renderer.

## Pickups (optional)

- `SkillsCapability.cs` scrolled to `PrepareAsync` and `Describe` (hold 8 s each) if the lesson should show the loaded-badge rule instead of describing it.

## Polish round (reviewer notes on the new export)

- 01:36.9–01:40 box edge on the "Caesarea Incident Brief" heading: box lowered to start under the heading. Verified on frame 01:37.
- 03:14–03:17 full editor at unreadable size: removed; the code chapter now opens directly on the zoomed view. Verified on frames 03:15 and 03:18. Duration unchanged (04:40).
