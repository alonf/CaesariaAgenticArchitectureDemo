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

# Durability first, then why Durable Task (30 November 2026)

New export 6:54 (was 4:51). Brief: `.build/hosting-durability-lessons-brief.md`. Scene 01 said the lesson "adds an actual Agent Framework agent hosted in Durable Functions", which reads as if Functions were the source of durability.

| Change | Detail |
|---|---|
| Scene 01 (0:00–1:08) now "What must survive a crash" | Title card, then the durability table (`card-durability.png`, new `build-cards.py`, Lab 11 card helpers): nothing / the conversation / the process and its pending approvals, with how, where the state lives and works on; rows and options boxed as read. The Learn checkpoints still (`learn-workflow-checkpoints-view.png`) boxes "Pending requests and responses". The two sentences about "our planned workflow gate" (Lab 09) were removed; the opening cites Labs 03, 08 and 10, whose own narration says their waits are in memory |
| New scene `lab15-durable-task` (1:08–2:40) "Why this lab uses Durable Task" | The table with the gold Durable Task options boxed; an approval that can wait (five minutes in this run), an external event, a durable timer and replay; Foundry resilient execution restarts the handler instead. "The agent here is an Agent Framework durable agent, run by the Durable Task runtime. Its host is Azure Functions, running locally. That is a hosting choice, not the source of durability." The Learn hosting-model table (`learn-durable-extension-view.png`) shows bring-your-own compute. Then the four code stills scene 01 used to show, with their 30 Nov box rectangles, and the walkthrough panel. Keeps "This does not convert the earlier workflow graph into a durable graph"; nothing is said about Lab 09's demo |
| Facts checked 30 Nov 2026 | Workflow checkpoints at each superstep include pending requests and responses (Learn); .NET 1.28.0 ships `FileSystemJsonCheckpointStore` (package XML) while Learn's C# section shows only the in-memory manager, so the card says "a file, or your own store". Foundry resilience: opt-in, re-enters the handler from the beginning, not deterministic replay, use a workflow engine for durable timers (Learn). Durable extension: Functions or bring-your-own compute through `Microsoft.Agents.AI.DurableTask` (both Learn pages). Package status conflicts: NuGet lists 1.16.0 stable for both packages (published 9 Nov 2026, the version this repo uses) while both Learn pages still install with `--prerelease`; the narration claims neither GA nor preview |
| Captions | `caption-terms.d/unit-15-durable-recovery.json`: Labs three, eight and ten; S D K |

Verification: frames at every shot start and box of scenes 01 and `lab15-durable-task`; box scan 46 boxes, 2 "cross" both in unchanged scenes (4:55 `ConfigureDurableAgents` and 5:37 receipt reconciliation, where the bottom edge meets VS Code's bracket-match outline under the boxed line; from the earlier box pass), 5 "tight" also in unchanged scenes; 2-second sweep; `validate_media.py` passes. Re-voiced clips transcribed: only normalisation differences (the first take of "A deadline timer" was heard as "teamwork"; reworded to "A durable timer for the deadline" and re-voiced). Nobody has listened to the audio.

# Two wording corrections after Lab 09 gained checkpoints (30 November 2026)

Brief: `.build/durability-lessons-brief.md`. Only `lab15-durable-task` was re-voiced.
- "This lab uses the gold options" → "This lab uses the two options marked in gold" (both boxes follow the new phrase).
- "This does not convert the earlier workflow graph into a durable graph." → "Lab nine made its workflow durable with checkpoints; this lab uses a different mechanism." The table returns for that sentence with the workflow-checkpoints row boxed.
- `card-durability.png`: the workflow-checkpoints row's "Works on" reads "Any host (Lab 09)"; geometry unchanged.
New export 6:56. Verified: frames at every shot start and box of the scene; box scan (no flag in this scene; the two "cross" flags are the unchanged ones at 4:55 and 5:37 described above); transcription of the re-voiced clip (normalisation only, plus "and prove" heard as "improve" in an unchanged sentence). Audio not listened to.


---

# Opening from Lab 09 and the ingress line (1 December 2026)

Export 7:32 (was 6:54). Scene 01 now opens from Lab 09's checkpointed approval gate and ends: checkpoints and hosted agents do not use Azure Functions at all; Durable Task is the engine behind Durable Functions and also runs without Functions, in your own worker process (replacing the ambiguous "none of them requires Azure Functions"). Scene `lab15-durable-task` adds: Functions supplies the ingress, here HTTP triggers written in the demo with the generated agent endpoints turned off (`Program.cs:98`), and Lab 13 compares what each host lets in. Both scenes re-voiced; markers retimed with `retime_markers.py unit-15-durable-recovery`. The title card now holds about 24 s while the new introduction is spoken. Checks: media validation passes; transcript ratio 0.95 and 0.97 (spelling only).

---

# Beat 15 made a real beat; demo re-recorded (2 December 2026)

Export 7:41. The author found the Director inconsistent: chip 15 was only a link that never lit, and its panel's Prepare foundation button acted without the confirmation every other beat asks for. Chip 15 is now a beat like the others (preview "Prepare: Durable recovery", Confirm, lit while played; Now playing "Durable recovery (stage Workflow)"); the panel keeps only the on-stage controls. Build 0 warnings/0 errors; 644 tests pass (4 skipped).

- Take v3 (`windows-15-durable-v3.mp4`) replaces the old take in the preparation scene and scenes 02–04; zoomed stills `z3-*.png` and the pretty-printed Energy Hub card `card3-hub-json.png` are built by `build-take3.py`. The code views in scenes 05–06 are unchanged.
- `lab15-clarity-foundation` is now "Choose beat fifteen and confirm", with new narration; the old phrase markers of scenes 02 and 04 (drawn for the old layout) were removed, the new zooms carry their own boxes.
- The "Why Durable Task" scene's CC still at "Our outcome is to restart" now uses `z3-cc-walkthrough.png`.
