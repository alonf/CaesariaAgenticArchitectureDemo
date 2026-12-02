# Lab 04 — revision notes (27 November 2026)

New export: `output/agentic-csharp-lab-04-rough-cut.mp4`, 05:25 (was 05:26). Times below are in the new export.

## What changed

| Finding (old time) | Change | Verified |
|---|---|---|
| No lesson title | Title card `assets/title.png` for the first 9 s. | Frame 00:05. |
| Prepare runs backwards (00:35–01:00); intro over the prepared screen | Scene 01 ends on the Director before Knowledge is selected. Prepare is one pass: Knowledge chip (boxed) → click, chip shows "Awaiting confirmation" → dialog close-up, the two listed changes boxed → Confirm → ready banner (boxed) → Command Center. | Frames 00:34.6, 00:38, 00:40.7, 00:49, 00:55.8, 00:58.4; sheets 00:36–00:57. |
| Session walkthrough text "Zero tool calls… did not re-check the city" legible in this lab (00:51–01:00) | All Director shots taken before the stage change are framed on the scenario cards or on the dialog only; the Session step list is never in frame. | Sheets 00:15–00:54: no frame shows the step list. |
| 00:57–01:28 rushed: 176 wpm across five actions | Scene rewritten as shorter sentences, one action per sentence, each with its own shot: open Walkthrough (zoom) → close and Ask → first answer and one-tool trace (zoom, boxed) → Ask Why → two-tool trace (zoom, boxed) → count line (boxed). The scene is 31 s for the same content. | Frames 01:04.5–01:26.5. |
| Technician note cropped to its first line; "simulated work knowledge" never on screen (01:33–02:03) | The only recorded frame with the whole expanded note has the label inside the bottom strip that the shared mask covers. A still `assets/note-expanded.png` (a 3× crop of that genuine frame, source 505.8 s; no account, path or status-bar content — it is a full-screen browser frame) is used for the reading: the whole note, then the label "Technician note · recorded … · Simulated work knowledge" boxed when the narration names it. The click that opens the note is shown just before it. | Frames 01:37, 01:42, 01:49.5; sheets 01:37–01:53. |
| Evidence cards / "Cited in answer" badge | Retrieved-evidence cards zoomed and boxed, then the badge alone boxed when it is explained. | Frames 01:54, 01:59.6. |
| 32 s static Learn screenshot | Three views (page, zoom on the two retrieval patterns, page). | Frame 02:19. |
| Code hold | Zoomed code with five phrase-anchored boxes (callback, SourceName/Text, options, ContextProviders.Add, Describe). | Frames 02:43, 02:50, 02:58, 03:02. |
| "Uncheck evidence, start a fresh session" given twice; once over the Command Center (03:15–04:12); 18 px jitter | One instruction, in order. The Director insert now only withholds the evidence (panel zoom, checkbox boxed → unchecked → "No evidence" boxed), all three shots with the same framing, so there is no jitter. The following scene starts in the Command Center: fresh Ask, then Why, then the unchanged asset state (Reported On) boxed. Narration of both scenes rewritten so nothing is said twice. | Frames 03:20, 03:24.7, 03:31, 03:38–03:55. |
| "The retrieval card explicitly says no evidence was returned" — card below the frame (04:21–04:43) | Uses the later scroll position where the card is fully visible; one zoom holds the three-tool trace, the "3 tool call(s) ran over 4 model round trip(s)" line and the card "The work-knowledge search ran and returned no evidence"; the card is boxed when it is named. The "cannot identify who authorized the override" sentence and the reported facts get their own zooms. | Frames 04:08, 04:12, 04:17.8, 04:22. |
| End card static 43 s | Narration shortened; Exercise card (25 s) then Investigate card (22 s) with the three spoken questions. | Frames 04:52, 05:18. |

## Files

`shots.json`, `teaching-edits.json` rewritten; `cards.json`; `assets/title.png`, `exercise.png`, `questions.png` (from `unit-03-sessions/build-cards.py`); `assets/note-expanded.png`. `assets/*-words.base.json` removed (numbers are literal, later shots phrase-anchored).

## Privacy

Every distinct frame of the export was viewed (110 frames): demo applications, repository code, Microsoft Learn, cards. The Quick Open range of the raw recording (610.0–611.9 s) is not used. `note-expanded.png` was inspected at full size.

## Not fixed

- "The callback preserves a source name, identifier, provenance label, text, and time" is kept (the review accepted it as a simplification); the box now sits on the `SourceName`/`Text` lines so the folding is visible.
- The Command Center in this part of the recording is scrolled a few pixels to the right ("…ntrol Center" at the left edge). That is in the raw capture.
- "Paused for explanation" label on frozen frames comes from the shared renderer.

## Pickups (optional)

- Expanded technician note with its provenance label fully inside the window (scroll the agent column so the note sits mid-screen, hold 5 s). The still used now is genuine, but a moving shot would be nicer.

## Polish round (reviewer notes on the new export)

- 01:46.9 provenance label on the bottom edge: `assets/note-expanded.png` rebuilt from the same raw frame (505.8 s) with a wider crop and a plain dark strip added under it, so the label sits clear of the frame edge; the box was re-placed. The strip is padding, not recorded pixels. Verified on frames 01:40 and 01:47.
- 04:14.9 box edge through the first text line: box raised and enlarged. Verified on frame 04:15.5. Duration unchanged (05:25).
