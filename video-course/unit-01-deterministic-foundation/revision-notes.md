# Lab 01 — revision notes (27 November 2026)

Export: `output/agentic-csharp-lab-01-rough-cut.mp4`, 12:24 (was 12:18 before the review, 12:11 after the
voice re-render). Times marked "old" refer to the pre-fix export in
`.build/pre-fix-backup-20261127/unit-01-deterministic-foundation/output/`.

How this was checked: after the final render every frame of the export was decoded, each frame that differs
from the previous one was kept (194 frames) and all of them were looked at on contact sheets (4 × 4 per
sheet, about 480 px per frame). That size is enough to see window types, dropdowns, tab strips, mask
positions and highlight positions; it is not enough to read small text, so small identifiers rely on the
registered masks, which I saw in place. I cannot hear audio.

## What changed

| Finding (old time) | Change | Verified |
|---|---|---|
| No lab title | New title card (`card-title.png`) for the first 3.8 s: "Agentic C# · Lab 01 · The deterministic foundation". | Frame 0 of the sweep. |
| Ghost text on slides 12 and 6 | The lab now uses the re-exported slides (`deck-12-fixed.png`, `deck-14-fixed.png`, `deck-6-fixed.png`). | Sweep: no "Scenar…" ghost; slide 6 shows the whole "Requirement" box. |
| Full-window VS Code too small (00:39–00:56) | Scene 2 shots are zoomed (README + Explorer, then the tree). | Sweep sheets 0–1. |
| Terminal shown while narration covers C# Dev Kit (01:28–01:45) | Reordered: `global.json` → terminal (`dotnet --version`) at "Check the version" → the VS Code command palette with the `.NET:` / "C# Dev Kit" commands at "C sharp Dev Kit supplies" (highlight on "Collect C# Dev Kit Logs") → project tree for the closing sentences. | Sweep frames 1259–1484. |
| Endpoint URL visible (02:00–02:45) | Masked by the shared sweep file (`raw-sweep.json`, 43.7–61.9 s of `mac-foundry.mp4`); the Code Asset mask now also covers the whole range. | Sweep frames 1795–2097: both rows are solid bars in every Foundry frame. |
| Project name / region in the tree | Left visible: the tree shows only the plain project name and region, no unique suffix. | Read at native resolution. |
| 47 s static Foundry hold | Scene 3 is now eleven shots tied to phrases: toolkit tree → project (highlight) → hosted agent (highlight) → details → tab row (highlight) → details → Deployment status (highlight) → details → editor → toolkit → Command Center for "the Energy Hub remains responsible". Longest hold 10 s. The Agents list page (where a registry mask landed on empty space as a stray bar) is no longer shown full-frame. | Sweep sheet 2–3. |
| 184 wpm over one static outcomes card | Card rebuilt as six builds (`card-outcomes-1…6.png`), each line appearing when it is spoken. Narration unchanged. | Sweep frames 2393–2776. |
| Safari address-bar dropdown (03:38–03:42) and the favourites frame | Source range is a registered cut (29.9–35.3 s of `mac-reset.mp4`); the prepare scene now uses 22.0–29.8 s and resumes at 36 s. | Sweep frames 3078–3294: Director → Command Center, no dropdown, no favourites grid. |
| Stack trace with `/Users/<name>/…` (04:19–04:21); wrong picture | It was still in the re-rendered export at 04:13.5. The walkthrough shot now ends at 24.0 s of `mac-main.mp4` (the trace starts at 24.6 s and is also a registered cut). The picture for "Check the facts" is now a zoom on the Selected Asset rows (Reported On / Schedule Off / Health), then the Hub `curl` output at "The Hub read provides". | Sweep frames 3647–3957. |
| Stray mask bars on the map (05:48–05:59) | Cause: terminal-prompt masks of `mac-proof.mp4` stayed on after the recording switched to the browser at 115 s. The activity shot now ends at 114.5 s. | Sweep sheet 6: activity JSON then the clean `mac-main.mp4` map. |
| Highlight boxes striking through text (05:27–05:39, 07:06–07:09, 09:33–10:06) | All highlights in scenes 5, 7, 8, 9 and 10 were re-measured and are now phrase markers or shot points with a margin around the lines. | Sweep sheets 5–10. Two boxes were only checked at sheet size: see "Not fully verified". |
| Quick Open list with Windows profile paths (06:15, 06:30) | The code scene starts each shot after the list has closed (112.7 s and 128 s); the list is also masked in the shared file. | Sweep frames 5475–5895: no list. |
| 30 s static code hold (07:09–07:38) | The guard frame is now six shots: wide → guard zoom (highlight) → assignment block (highlight) → wide → file → guard. Longest hold 10.8 s. | Sweep sheet 7. |
| Attach shown before it is narrated, frozen, reverted, repeated (07:57–08:24) | The "locate the controls" scene now shows the Energy Hub row before the click. The failure scene shows the attach once: before click → click and "Attaching…" → "Detach Visual Studio 2026" with "Debugger attached". | Sweep frames 7040–7509. |
| "Attach Visual Studio 2026… set a breakpoint" over VS Code (08:27–08:35) | Visual Studio 2026 (attached to `EnergyHub.Api.exe`) is shown right after the attach. Narration changed to "The row now reads Debugger attached" and "The breakpoint is an ordinary one, set at the confirmation guard", because setting the breakpoint was never recorded. | Sweep frame 7533; see pickups. |
| Visual Studio Locals too small (08:39) | The stop is shown as a top-left crop of Visual Studio (line 370 with the breakpoint glyph), then the existing Locals crop. | Sweep frames 7738–7899. |
| Banner shows a 30 s timeout (09:05–09:20) | Banner is zoomed and boxed; narration adds "The thirty second limit in the banner belongs to this recorded baseline; the budgets were tuned later." | Sweep frame 8187. |
| No announcement of the return to Mac footage | Narration in scene 10: "Back on the Mac, the same reset leaves the original anomaly ready…", and the Mac shot starts on that phrase. | Timeline + sweep frame 9278. |
| 56 s exercise card, 23 s question card; spoken questions not on the card | Exercise: four step builds, an "evidence note" card, four "expected results" builds (longest 13 s). Questions: the three spoken questions appear one by one, then the advice line, then "Which new requirement would justify an agent here?" (15 s), then slide 6. | Sweep sheets 10–12. |
| Caption typo "actual- state" | Already fixed by the shared caption builder: the cue reads "but omits actual-state confirmation?". | `output/agentic-csharp-lab-01.en.srt`. |

Files changed: `shots.json`, `teaching-edits.json`, `shooting-script.md` (three narration edits and one
picture note), new `build-cards.py` and the cards and fixed slides under `assets/`. Scenes 1 and 6 keep their
base timing files; the base files of all other scenes were removed because their shots are now placed with
narration anchors.

## Not fixed

- **In-app clock jumps (old 03:42–04:40).** The Mac scenes still mix takes recorded at 03:38, 03:40 and 03:45.
  Hiding the clock would also need the "Updated …" stamp and the event-stream times hidden. Needs a re-capture
  in one take.
- **"Paused for explanation" label** is still drawn on frozen video frames. It comes from `build_lab01.py`,
  which I may not edit.
- **Old Lab 01 cards** (`card-outcomes.png`, `card-exercise.png`, `card-questions.png`, `deck-12.png`,
  `deck-14.png`, `deck-6.png`) are no longer referenced; I left the files in place.

## Not fully verified

- The box on the four assignment lines (scene 8, "Only then does this path") was moved after the first render
  showed its top edge on the `DesiredIsOn` line. I did not open the corrected frame at full size.
- The thin per-line boxes in scene 7 (desired / reported / override / receipt) sit on the right lines at
  sheet size; I did not check each one at full size for edge contact.

## Pickups (new screen capture needed)

1. **Setting the breakpoint in Visual Studio 2026**: `EnergyHubService.cs` open at the confirmation guard
   (line 370), debugger attached and running, the breakpoint being set, before any stop. About 5 s.
2. **The first Restore click with the debugger attached**: Command Center, Controller Fault applied, click
   "Restore Scheduled Mode", then the wait. The current cut shows the Director card during that sentence.
3. **Optional:** one continuous Mac take of prepare → walkthrough → restore → Hub read, so the clock runs
   forward.

## Requests for shared files

- `build_lab01.py` / `build_course_lab.py`: drop the "Paused for explanation" label, or draw it only when a
  shot asks for it.
- `mac-proof.mp4` prompt masks in `privacy-redactions.json` (`[370,508,141,20]` and `[370,1010,141,22]`,
  90 s to end) should end at 114.9 s; after that the recording shows the browser and the masks land on the map.
- `mac-foundry.mp4` registry masks (24–56 s and 41.2–61.9 s) are active while the Agents list is shown
  (24–44 s), where they cover empty space. Starting them at 44 s would remove the stray bar.

## Second round (after the independent review of the new export)

Export is now 12:22. Times below are in the export the reviewer saw. Checked by a full every-frame sweep
after the main re-render (198 distinct frames; I looked at the sheets holding the changed scenes: 2, 5, 6, 8,
9, 10 and the end) and by single frames after two last box corrections. The corrected scene 8 box and the
scene 10 Director shot were not re-opened after the final render.

| Reviewer finding | Change | Verified |
|---|---|---|
| 8:22-8:30 breakpoint named over lines 426-441 | Sentence moved: "An ordinary breakpoint at the confirmation guard has stopped execution after the controller call" is now spoken over Visual Studio at line 370 with the breakpoint glyph. | Sweep frames 7533-7738. |
| 8:30-8:35 unseen Prepare / Restore steps narrated as shown | Reworded: "Before this take, Controller Fault was prepared and Restore Scheduled Mode was requested in Command Center." Picture: the Director card with Controller Fault applied. | Sweep frame 7609. |
| 1:24-1:27 terminal with no visible output | The output exists in the take but a shared mask (`raw-sweep.json`, `mac-foundry.mp4` 60.9-79.2 s, rect [365,68,155,85]) covers it. The terminal shot is removed; "Check the version" is spoken over `global.json` with a box on `"version": "11.0.100"`. | Sweep frame 1268. |
| 5:00-5:02 box through "Reported", Health left out | Box re-measured on the full frame; encloses Reported, Schedule, Effective target and Health, and ends before the cut to the terminal. | Frame at 05:03 at 2x. |
| 6:59-7:03 bottom edge through line 385 | Box moved to sit between lines 381/382 and 385/386. The line gap is about the box thickness, so the bottom edge still sits very close to line 385. | Frame at 07:00 from the previous position; final position not re-opened. |
| 10:09-10:17 return to the Faulted Command Center | Replaced by the Director's Energy Hub debugger row ("whether a debugger is paused"). | Shot definition; frame at 10:12 before the last re-render. |
| 27 s static hold 4:31-4:58 | Three views: full Command Center, zoom on the Operator Workflow panel with the Restore button, full view, then the click. Longest hold about 11 s. | Sweep frames 4053-4472. |
| Aspire dashboard small (3:45-3:52) | Zoomed 1.5x on the resource table. | Sweep frame 3374. |
| Slide 6 title | The owner's replacement `deck-6-fixed.png` is in the render. | Sweep frame 10785. |

Not fixed in this round: the "Code Asset" label half covered by its mask (1:58-2:27) is a shared mask
(`raw-sweep.json` [380,325,750,45] starts 5 px above the value row; starting it at y=332 would clear the label).

Request: the `mac-foundry.mp4` prompt mask at 60.9-79.2 s hides the `git rev-parse` and `dotnet --version`
output. If it is narrowed to the prompt rows (as the older three masks at 64-74 s do), the terminal shot can
come back.

Pickups are unchanged (breakpoint being set; first Restore click with the debugger attached).
