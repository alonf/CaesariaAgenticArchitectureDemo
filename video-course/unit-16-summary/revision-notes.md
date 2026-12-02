# Closing chapter (Lab 18) — revision notes (27 November 2026)

Export: `output/agentic-csharp-lab-18-rough-cut.mp4`, 09:39 (was 09:32 before the review). Narration is
unchanged, so no limit statement changed: Routines and Insights are still described as preparation only,
durable recovery as a local worker interruption only, and nothing claims a hosted retrieval.

How this was checked: the first render was decoded frame by frame, every frame that differs from the previous
one was kept (about 125 frames) and all were looked at on contact sheets. After a second render with five
small corrections, the sweep was repeated (124 frames) and I looked at the sheets that contain the corrected
shots (scenes 5, 6, 7, 9 and 10). The other scenes were not re-inspected after the second render; their shot
definitions did not change, apart from the title card now staying up 5.8 s instead of 2 s (read from the
timeline, not looked at again). I cannot hear audio.

All changes are made in `prepare-summary.py`, which regenerates `shots.json`, the cards,
`shooting-script.md`, `sources.json` and now `teaching-edits.json` (phrase highlights). Every excerpt still
comes from the frozen exports in `.build/pre-fix-backup-20261127/` (21 excerpt references in `shots.json`).

## What changed

| Finding (old time) | Change | Verified |
|---|---|---|
| No chapter title | Title card "Agentic C# · Course summary · The journey and your next step" for the first 5.8 s. | First sweep frame 0; duration from the timeline. |
| Three control points named, only tool approval shown; DENIED up 2.3 s (03:00–03:28) | One excerpt per control point, each starting on its sentence: Lab 08 MCP "Operator input required" (old Lab 08 01:16), Lab 09 workflow prompt "The workflow's approval node is paused" scrolling to the graph with the approval node (old Lab 09 01:18–01:22), Lab 10 protected-call review, then the Lab 10 "DENIED – DID NOT RUN" trace zoomed and held 4.4 s. | Second sweep, frames 2831–3044. |
| "A stale decision was refused" had no picture (03:27–03:34) | Lab 09 excerpt (old 02:22–02:27) zoomed on the run panel: "execute SKIPPED — State changed after the operator approved… The earlier approval does not carry over, so no command was issued." Narration unchanged. | Second sweep frame 3110. |
| Same card shown twice (01:30–01:38, 03:27–03:44) | The "Three responsibilities" card is used once (scene 2). Scene 5 opens with "Who owns the pause?" and ends with the same card gaining one line, "Enforce where the side effect can be stopped". | Second sweep frames 2693, 3207. |
| Two back-to-back 44 s cards (07:22–08:50); about 55% static cards | Cards are progressive builds: each line appears on the phrase that states it (journey, context, boundaries, measure, existing-system, new-system, design brief, closing). The design-brief scene adds a second card, "Challenge your proposal", with the three spoken questions. Longest still card is now about 14 s. | First sweep sheets 0–7. |
| Repository URL on two lines; Learn link without URL (06:27–06:38) | Card reads "Microsoft Learn: learn.microsoft.com/agent-framework" and "github.com/alonf/agentic-architecture-skills", each on one line. | Second sweep frame 5802. |
| Small text in reused excerpts (02:03–02:21, 03:45–03:55, 05:15–05:26) | Zoom (`focus`) added to the debug-console excerpt (Unit 00), the specialist verdict (Lab 11), the agent card JSON (Lab 12), the Director worker panel (Lab 15, two excerpts), the ASSERT report (Lab 14) and the C# tool (Lab 02). | First sweep for Unit 00, Lab 11 and Lab 14; second sweep for Lab 12, Lab 15 and Lab 02. |
| Slides held with no pointing | Phrase highlights on the context-engineering slide (tool request, tool result) and on each box of the decision map as it is named. Slides 12, 14 and 6 are the ghost-free re-exports. | Sweep frames 1660–1727 and 5365–5683. |
| Reused Lab 01 map with stray mask bars | The closing excerpt and its card thumbnail came from old Lab 01 05:50–05:57, inside the stray-bar range (05:48–05:59). Both now use old Lab 01 05:13–05:20 (lamp green, reported Off, no bars). | First sweep frames 8023–8113. |

## Privacy

- Excerpt ranges against the known leaks in the frozen exports: Unit 00 26:12–26:16 and 26:38–26:50 (leak at
  21:49); Lab 01 00:00–00:04, 05:06–05:14, 05:14–05:20, 05:27–05:35 (leaks at 02:00–02:45 and 03:38–03:41);
  Lab 02 03:24–03:36 (leaks at 00:30, 01:05, 02:32); Lab 11 02:10–02:18 (leak at 00:56). None overlaps.
- New excerpts (Lab 08 01:16–01:21, Lab 09 01:18–01:22 and 02:22–02:27) show only the Command Center panels.
- The two newly used frozen exports are registered in `production-batch/privacy-redactions.d/unit-18.json`
  (empty mask lists). `prepare-summary.py` no longer rewrites the shared `privacy-redactions.json`.
- I saw no account, path, hostname or browser-history content in either sweep. Sheets are about 480 px per
  frame, so this confirms window content and layout, not every small string.

## Not fixed

- The ASSERT report excerpt is itself zoomed in the frozen Lab 14 export for its first 2 s; my extra zoom
  cuts the "Expected behavior" column off at the right edge for those 2 s. The rest of the excerpt is larger
  and complete.
- The old Lab 01 Hub JSON excerpt (scene 2) keeps the old highlight boxes that touch the lines they mark; it
  is baked into the frozen export.
- The workflow-gate excerpt shows the approval prompt for 2.5 s and the graph for under 1 s before the cut.
- "Paused for explanation" still appears on frozen excerpt frames (drawn by `build_course_lab.py`).

## Pickups

None required. If Lab 01, 08, 09 or 10 are re-recorded, the excerpts can be re-picked from the new exports,
but the chapter deliberately stays on the frozen ones.

## Requests for shared files

- `build_course_lab.py`: remove or make optional the "Paused for explanation" label.
- If the Routines / Insights / hosting limits change after tonight's live runs, the sentences to edit are in
  scene 8 of `prepare-summary.py` ("The optional Routines and Insights lessons prepared…") and the first line
  of the `measure` card.

## Second round (after the independent review of the new export)

Export stays 09:39; narration is unchanged, so are all limit statements (item 8: no card or line presents
Lab 17 as a lesson that retrieves insights; the only mentions are "Routines / Insights: preparation only" and
the sentence that says they were not demonstrated). Checked by a full every-frame sweep of the new render
(114 distinct frames); I looked at the sheets for 00:00-04:27 and the last sheet, not the middle ones
(04:27-09:20), whose shots did not change except the closing excerpt offset.

| Reviewer finding | Change | Verified |
|---|---|---|
| 1:58-2:02 stray box on VS Code; small text | The slide highlight now ends before the cut (3 s); the watch-pane excerpt is zoomed. | Sweep frame 1775. |
| 2:20-2:28 "Retrieved evidence" box off-frame | The box is baked into the frozen Lab 04 export; the excerpt is zoomed inside it so no edge is in frame. | Sweep frames 2105-2210. |
| 1:18-1:27 receipt never boxed | Excerpt moved to the part of the old Lab 01 shot where the box is on `lastCommand`. Its edges are baked in and still touch neighbouring lines. | Sweep frames 1170-1245. |
| 3:47-3:51 MCP sentence over the specialist panel | New Lab 08 excerpt (old 02:02-02:06): capability trace with the MCP REMOTE badge and "discovered at runtime from the Energy Hub's MCP server"; the specialist verdict starts on its own sentence. | Sweep frames 3327-3468. |
| Strike-through asset box at 1:12 and 8:55 | Scene 2 excerpt is cropped to exclude the left panel; the closing excerpt starts after the box has gone. | Sweep frames 1048-1168; frame at 08:58. |
| Sub-second cuts at 3:14.7 and 3:44.1 | Gate excerpt ends before the scroll (prompt only); the specialist excerpt starts after its scroll. | Sweep frames 2881-2937, 3468. |
| Slide 6 title | The replacement slide is in the render; the five decision-map highlights land on Code, AI Capability, Single Agent, Workflow and Multi-Agent. | Frames at 05:58, 06:02, 06:07, 06:12, 06:15. |

## 29 November 2026 — Lab 09 excerpts re-pointed

The two Lab 09 excerpts in "Put authority at an explicit boundary" came from the frozen 27 November export, which shows the old demo (no definition badge, approval step without its revision). They now come from a frozen copy of the rebuilt Lab 09 export, `.build/lab09-v3-20261129/unit-09-workflow/output/` (`excerpt()` in `prepare-summary.py` uses that folder for Lab 09 only):

| Narration | Old excerpt | New excerpt |
|---|---|---|
| "A workflow paused at a gate we deliberately placed in its graph." | old `lab09-02` +17.9 s, 2.5 s (operator panel) | new `lab09-10` +14.6 s, 2.5 s: the diagram with the approval node waiting, dashed amber |
| "For the physical repair workflow, approval also had to match the state being changed. A stale decision was refused." | old `lab09-03` +20.5 s, 5 s | new `lab09-11` +29.45 s, 5 s: approval "for state revision 33", execute Skipped "State changed after the operator approved…" |

Both excerpts carry the highlight that is baked into the Lab 09 export at that moment. No `focus` is applied: the Lab 09 shots are already close-ups. Narration is unchanged (no audio was synthesized). The new source is registered in `production-batch/privacy-redactions.d/unit-18.json` (written by `prepare-summary.py`) and its hash is in `sources.json`. Checked on frames at every shot of the chapter. Audio not listened to.

---

# Renumbered to Lab 16 and scene 08 rewritten (1 December 2026)

Labs 16 and 17 were removed, so this chapter is now Lab 16 (`unit-16-summary`, scene ids `lab16-*`). Scene 08 no longer mentions Routines or Insights and uses the rebuilt Lab 14: the ASSERT table (5 s from `lab14-04`) and the Foundry rubric card (8 s from `lab14-foundry-portal`, at "In Foundry, a rubric"). The hand-tuned `lab16-03` marker rect `[700,727,1050,88]` is now in `prepare-summary.py`, so a re-run keeps it.

Re-rendered 1 Dec 2026 evening: export 9:36. Scene 08 shows two still frames from the frozen Lab 14 export (the ASSERT table and the 0.66 rubric card, `frozen_still` in `prepare-summary.py`) instead of short clips, so no "Paused for explanation" label overlaps the card caption. Media validation passes; transcript ratio 1.00.

Updated 2 Dec 2026: scene 07 (durable recovery) now uses five stills from the re-recorded Lab 15 (frozen copy in `.build/lab15-v3-20261202/`): the pending review, the worker restarted, the original review unchanged, the outcome, and the Energy Hub JSON at "an independent Hub check". Narration unchanged.
