# Lab 08 — revision notes (27 November 2026)

New export: `output/agentic-csharp-lab-08-rough-cut.mp4`, 05:33. Old export and timeline: `../.build/pre-fix-backup-20261127/unit-08-interactive-input/output/`. Source times below are seconds in the raw recording.

## Findings and changes

| Finding (old export time) | Change |
|---|---|
| Prepare sequence ran backwards, returned to the unconfirmed dialog (01:02–01:09) | Rebuilt from the raw take in recorded order: Director with stage "MCP Tools" (431.0) → chip click, "Awaiting confirmation" (435.4) → review dialog (436.2) → Confirm pressed and "Preparing" (441.0–441.9) → update line "Stage set to Interactive Input" (441.8) → Command Center Walkthrough (445). Each state appears once. |
| Deny / Approve clicks not shown (~01:27, ~01:57) | Deny press is on screen (source 479.6–480.2: button lights, panel disappears). Approve press is on screen (523.8–524.6). |
| No comparison of the three approval mechanisms | New card `assets/card-approvals.png` (who asks / when / decision bound to / where the wait lives / survives a restart, plus "Durable approval through an external event: Lab 15"). It replaces the Context Engineering slide as the opener here, and is reused in Labs 09 and 10. Facts checked against `EnergyMcpTools.cs`, `MrtrRequestStateStore.cs` (5 minutes, in memory), `RemediationWorkflow.cs`, `ToolApprovalResolver.cs`, `PendingApprovalStore.cs`. |
| "MRTR" on screen, never defined | Narration defines it once in scene 01 ("the MCP multi round-trip request, written M R T R on screen") over a new definition card `assets/card-mrtr.png`; captions show "MRTR". |
| Green RAN badge on the denied run unexplained (01:37–01:48) | Scene 03 zooms the trace, boxes the badge and says: the MCP tool was invoked and returned a cancellation; what never ran is the Hub command. |
| "The Hub snapshot confirms…" with no snapshot (01:42–01:46) | The raw footage has no before/after Hub view for the denial. The saved GET responses exist (`08-before.json`, `08-denied.json`), so a card built from them (`assets/card-hub-denied.png`: revision 6, override true, last command "Apply scenario", same correlation) is shown while the sentence is spoken. It is labelled as saved responses, not as live footage. |
| "The map becomes green" with the map out of shot (02:01–02:06) | A full-frame shot (526.6–529.2) shows the event stream filling and the marker turning green; both are boxed when named. |
| Stray different-layout shot, highlight striking a JSON line (00:57, 02:12–02:45) | Removed the stray shot. The Hub JSON is a 16:9 crop with four separate boxes (reportedIsOn, manualOverride, last command, correlation) placed around whole lines. |
| 172 wpm over a 23 s hold; client handler ~8 s (03:22–03:56) | Scene 06 rewritten in shorter sentences, split into two code shots with phrase-timed boxes; the handler has about 12 s. |
| No title; long end card without the questions | Title card for 3 s at 00:00. End card is 31 s and lists both branches and the three spoken questions. |
| Narration said "the correlation matches the application trace" | Now says the identifier starts 54bd, the same prefix the trace showed; the line is boxed. |

## Not fixed, limits, pickups

Nothing in the findings list for this lab is left open.

One judgement call: the denial evidence is a card built from saved JSON, not a recording. A short screen capture of the two saved files side by side would be a nicer replacement but is not required.

## How this was verified

- After each render the whole export was decoded at 15 fps, every frame that differs from the previous kept frame was laid out on contact sheets (export seconds on each tile), and all sheets were read: picture against narration, zooms, highlight boxes, and privacy (browser chrome, account controls, paths, host names). Edited moments were re-checked at larger size by extracting the frame 1.6 s after the spoken phrase that anchors it.
- The last re-render only moved or shortened highlight boxes; it was swept again with coarser sheets.
- Audio was not listened to. Nothing here is a claim about how the voice sounds.
- All raw ranges used were looked at before use (15 fps around clicks, 5 fps elsewhere). No new mask or cut was needed for this unit. Crops exclude the browser/IDE title bar and status bar; full-frame shots are the app in full screen with no browser chrome.

## Editing notes

- `shots.json` and `teaching-edits.json` were rewritten; every shot uses `narration_anchor`, every highlight is a `phrase_markers` entry, and the old `*-words.base.json` files were deleted, so `seconds` and `hold` are literal.
- Cards are built by `build-cards.py` in this folder (Pillow, course background). Cards that show evidence values read them from `production-batch/evidence/*.json` and assert on them.
- Caption spellings: `production-batch/caption-terms.d/unit-08-interactive-input.json`.
- The clean Playwright pickups in `production-batch/assets/pickups-v2/` were not used: the original take contains the real select, review, confirm and result frames, and mixing takes would have shown different clock times and revisions.

## Round 2 (after independent review)

- **Card family:** title, Exercise and Investigate cards now come from the shared generator `unit-03-sessions/build-cards.py` with this unit's new `cards.json` (same fonts, sizes, colours and positions as Labs 03-07, 14, 15). The title card ("Lab NN" + subtitle) is held about 7-8 s. The single combined end card is replaced by two cards: Exercise, then Investigate when the questions are spoken. This unit's own `build-cards.py` now only builds the concept and evidence cards, restyled to the same header (cyan breadcrumb at 38, title at 64, gold takeaway line).
- **Stage-line box:** moved right so it no longer clips the word before "Stage:".
- **Deny / Approve:** the pressed state is held (Deny about 4 s, Approve about 2.5 s) with a box on the button; the after-state follows. The cursor is not on the button in the recording at that frame; that is how the take was captured.
- The comparison card appears when the first mechanism is named; the title card carries the first sentence.

Verified by extracting frames at each changed moment after the re-render and by a de-duplicated sweep of the new export; audio not listened to.

## 29 November 2026 — comparison card after the Lab 09 rebuild

- The Lab 09 column of `assets/card-approvals.png` described the old demo (a custom in-process wait). The demo now uses a framework request port, so the column reads: who asks, "The workflow graph: a request port at the approval step"; where the wait lives, "In memory: the run waits on a request event; the host parks the question". The Lab 08 and Lab 10 columns and the "Survives a restart? No" row are unchanged.
- Re-rendered (card only; narration and footage unchanged). Checked on frames at the card and at each of its four highlights. Audio not listened to.

## 30 November 2026 — the workflow can be durable now

Brief: `.build/durability-lessons-brief.md`. The demo gained a checkpointed remediation workflow (Lab 09 shows a run killed in memory and one resumed from checkpoints), so "none of the three survives a restart" was no longer true.

- `assets/card-approvals.png` (shared with Labs 09 and 10): Lab 09 "Where the wait lives" → "In memory, or checkpointed to a file store"; "Survives a restart?" → "When checkpointed (Lab 09 shows both)" (Labs 08 and 10 stay "No"). Footer, two lines: "Any wait can be made durable by persisting its state: workflow checkpoints (Lab 09), Durable Task (Lab 15)." The builder now writes `assets/card-approvals-geometry.json` (columns, restart row, footer); the markers of Labs 08, 09 and 10 use it.
- `lab08-01` narration: "None of the three survives a restart; durable approval arrives in Lab fifteen." → "In this demo, the M C P wait and the tool-approval wait live in memory, so a restart loses them. The workflow can checkpoint its wait, and Lab fifteen shows Durable Task." Re-voiced (only this scene); boxes on the restart row and on the footer.
- New export 5:37. Verified: frames every 2 s of scene 01; box scan after the final render: 38 boxes, 2 "cross", 10 "tight", none on the card boxes (the footer box was given more room after the first scan flagged its bottom as tight; the two "cross" flags are the map-marker boxes at 1:41 and 2:58, unchanged scenes); all crops looked at; transcription of the re-voiced clip matches the script apart from number/acronym normalisation ("wait" heard as "weight"; the opening "Lab eight" was dropped by the full-clip transcription but is heard when the first 3 s are transcribed alone). Audio not listened to.
