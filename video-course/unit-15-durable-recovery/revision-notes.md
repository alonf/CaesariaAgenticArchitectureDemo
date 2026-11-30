# Lab 15 — revision notes (27 November 2026)

New export: `output/agentic-csharp-lab-15-rough-cut.mp4`, 4:52 (was 4:50). The previous export is in `../.build/pre-fix-backup-20261127/unit-15-durable-recovery/output/`.

Scenes 01, 02, 05, 06 and 07 were re-authored with phrase-anchored shots and phrase markers (their base timings were deleted, so their numbers are literal). Scene 03 and the inserted preparation scene are unchanged. Scene 04 keeps its base timing; only its first shot was split.

## Findings and what changed

| Finding (old time) | Change | New time |
|---|---|---|
| 80 s of dense code, no highlights, one frame held up to 19 s (02:51–04:12) | Scenes 05 and 06 now use 1.28× crops from the 4K source and a box on the lines each sentence describes: `ConfigureDurableAgents`, the two retention options, the three `AIFunctionFactory.Create` tools, the "You cannot approve…" instruction, `CallActivityAsync … BoundedRetry`, the review and `WaitForExternalEvent`, the reread and `StateChanged` branch, the activity summary, the receipt check, the pending receipt, the changed-revision branch, `OutcomeUnknown`, the retry comment and the three-attempt loop. Code shots last 3 to 13 s and each carries one to three boxes that follow the sentences. | 2:52–4:10 |
| Intro starts on an already prepared stage (00:00–00:17) | Scene 01 opens on the title card, then shows the agent registration and the orchestration with boxes, then only the five Walkthrough steps (zoomed, without the timeline that showed "Foundation ready"). | 0:00–0:37 |
| VS Code go-to-line popup (00:21) | The 548 s shot is no longer used; code shots start at 545, 560, 576, 585, 594, 606 and 621 s, after the navigation. | — |
| The agent's first answer never shown in full (01:03–01:35) | Recorded at 357–359 s. New shot: the whole "Initial conversation" answer in a 2× crop, with boxes on "I started a supervised recovery request" and on "I did not approve it. Acceptance only means…". The Walkthrough and the Ask click are shown first; the pending review follows. | 1:07–1:36 |
| Approve click not shown (02:13–02:18) | Recorded at 452.3–453.0 s (cursor on Approve repair, button pressed, review panel closes). Scene 04 now opens with a 2.2× crop of that click with a box on the button, then the full frame as before. | 2:13–2:16 |
| No title; 43 s end card without the questions | Title card for the first 11 s; exercise card (17 s) then a questions card (24 s) with the three spoken questions (`cards.json`), instead of one 43 s card. | 0:00–0:11, 4:10–4:52 |

The three investigation questions are new wording (the old ending had no questions): where the conversation history lives and where the approval waits; what proves the repair; what to inspect before retrying after an unknown outcome. They follow from the lesson and `lab.md`.

## Verification

Contact sheets of one frame per shot and per highlight were read against the narration (the code line numbers in the boxes were checked against the frames). One highlight in scene 01 sat on the top edge of the crop and was moved to the `.AsAIAgent(...)` line. Every-frame privacy pass on the final export (4,379 frames decoded, each frame that differs from the previous one kept, all 102 kept frames looked at): no address bar, dropdown, avatar or status-bar account appears; visible identifiers are operation and correlation ids, a local process id and timestamps. No shot touches the registered cut at 494.4–496.2 s. `validate_media.py` checks pass for this unit.

## Not fixed / pickups

- Scene 03 (crash and restart) and the preparation insert were not changed; they were not flagged.
- Scene 04 holds the Energy Hub JSON for about 31 s, as before; three boxes were added for `reportedIsOn`, `manualOverride` and the succeeded receipt while they are read.
- The end cards total about 41 s (the brief asks for about 30 s); the narration under them carries the exercise, three questions and the local-rehearsal limit.
- No pickups are needed for this lab.

## Requests for shared files

None.

## Second round (27 November 2026, after the independent review)

- **Code walkthrough not zoomed (02:52–04:09):** every code sentence now has its own 16:9 source-pixel `crop` centred on the lines being read (1.4× to 1.75×, was 1.28×), still with a box on those lines. Applied to scenes 05 and 06 and to the two code shots of scene 01. Checked on a contact sheet of every shot and box: each box sits on the narrated lines; some long lines are cut at the right edge of the frame.
- **Black bands on Director shots (00:38–01:05, 01:36–01:47):** they were letterboxing from non-16:9 `focus` rectangles. Both are now 16:9 `crop`s of the same area; the frames fill the screen with no bands. Checked at 0:38, 0:54, 1:05, 1:37 and 1:39.
- Duration unchanged (4:52). Captions were rebuilt with the shared two-line cap.
- Not repeated: the every-frame privacy pass. The second round uses only source ranges that were already in the first-round export (same frames, tighter crops).
