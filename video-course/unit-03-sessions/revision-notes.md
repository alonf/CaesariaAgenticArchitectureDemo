# Lab 03 — revision notes (27 November 2026)

New export: `output/agentic-csharp-lab-03-rough-cut.mp4`, 05:36 (was 05:18). Times below are in the new export; old-export times are the ones used in `production-batch/review-publish-readiness.md`.

## What changed

| Finding (old time) | Change | Verified |
|---|---|---|
| No lesson title (all labs) | Title card `assets/title.png` for the first 8 s: "Lab 03 — Sessions: a conversation remembers; the Hub knows". | Frame at 00:02. |
| Prepare runs backwards; ready banner at 00:21; Confirm not shown; picture returns to the unconfirmed dialog (00:35–00:57) | Scene 01 now ends on the Director *before* Session is selected (stage: Investigation Agent). The prepare chapter is one pass in recorded order: Session chip (highlighted) → click, dialog appears → dialog close-up with the Confirm button → Confirm, "Preparing…" → ready banner (highlighted) → Command Center. Scene 02 starts in the Command Center; nothing is replayed. | Frames 00:34, 00:37.6, 00:45, 00:54.6, 00:57.5 and the every-frame sheets 00:36–00:57. |
| Walkthrough predicts "Zero tool calls… did not re-check the city" 35 s before it is disclaimed (00:21–00:24, 00:57–01:05) | The walkthrough is now shown on purpose: zoomed, with the prediction boxed, while a new narration line says "It predicts that the follow-up will be answered from session context alone, with zero tool calls. Keep that prediction in mind, and watch what actually happens." The Director ready shot is framed above the step list, so the same text is not legible there. The contradiction is resolved at 01:44 (trace: one tool call over two round trips, boxed). The app text itself was not edited (code is out of scope). | Frames 01:10 and 01:50. |
| Evidence too small | Agent answer, trace count, session identifier, the "cannot verify" sentence and the second answer are shown as 2.6–3× close-ups with a box on the line being read. | Frames 01:20, 01:25, 01:41, 01:50, 01:58, 02:01, 02:53, 03:08. |
| Restore close-up excludes the map and values, frozen 19 s, box strikes through text, "Now use Restore…" spoken over the restored state (02:00–02:54) | The insert now comes *before* the click and shows three things in turn: the Restore button, the bottom state row (Observed On / Schedule Off / Override Yes) with the map, and the same-session Why button. Narration for the insert was rewritten to describe only the state before the click. The click itself is shown once, at "Now use the deterministic Restore Scheduled Mode action" (marker turns green), followed by the same map/state view with Observed Off / Override No boxed. | Frames 02:15, 02:22, 02:30, 02:40.5, 02:47. |
| 22 s frozen code hold with no highlights (03:37–03:57) | Both code views are zoomed (1.5×) and five phrase-anchored boxes follow the narration: dictionary, lifetime/cap, create session, restore session, `RunAsync`. | Frames 03:44, 03:47, 03:51, 03:54, 03:56. |
| HTTP 410 evidence: one fixed box | Zoomed JSON; one box on the unknown `sessionId`, then one on the `response` block. | Frames 04:22, 04:28. |
| Learn page static 28 s | Three views (page, zoom on the definition, page). | Frame 03:18. |
| End card static 63 s; spoken questions not on the card | Narration shortened (45 s). Two cards made by `build-cards.py` from `cards.json`: Exercise (26 s) and Investigate (18 s) with the three spoken questions. | Frames 05:00, 05:25. |

## Files

- `shots.json`, `teaching-edits.json` rewritten (every later shot is phrase-anchored; `assets/*-words.base.json` removed so numbers are literal).
- `cards.json` + `build-cards.py` (shared by Labs 03–07: `python unit-03-sessions/build-cards.py <unit>` writes `assets/title.png`, `exercise.png`, `questions.png`). Note: `production-batch/build-review-cards.py` would overwrite `exercise.png` with the old design if it is run again.
- Narration changes are in `teaching-edits.json` → `revisions` (scenes 02 and 07) and in the two inserts.

## Privacy

Every distinct frame of the new export was viewed (113 frames, 5 contact sheets): only the demo applications on localhost, repository code, the saved 410 evidence file, the Microsoft Learn still and the cards. No new raw range outside the already swept recording was used; the Quick Open ranges (165.5–167.2, 199.4–200.9, 208.2–209.7 s) and the un-maximized browser range (220.8 s onward) are not used.

## Not fixed

- The application's own walkthrough and Director text still say "Zero tool calls" (`StageCatalog.cs`); the video now frames it as a prediction to test. If the text is corrected in code, re-record 29–36 s of the Command Center walkthrough and drop the added narration line.
- Pace: the speaking rate is set by the shared pipeline. The two fast passages (old 00:00–00:29, 02:23–02:54) now play over the title/slide and over zoomed single-subject shots, but the words per minute are unchanged.
- "Paused for explanation" is still drawn by the renderer on frozen video frames (shared file `build_course_lab.py`).

## Pickups

None required.

## Polish round (reviewer notes on the new export)

- Wide shots that showed the browser tab strip, address bar and the grey mask blocks (00:36.9, 00:56.9–01:07, 01:16.7, 01:28–01:36, 02:04–02:08, 02:40–02:56): every full-frame video shot is now cropped below the browser chrome and above the status bar (`focus` [204, 75, 1716, 965]; the Director select shot uses [240, 95, 1680, 945], which also removes a browser tooltip). The 16:9 crop drops the left 204 px, so the City Domains column is partly cut, as in Labs 04–07. Verified on frames 00:36.9, 00:37.8, 00:57.5, 01:02, 01:06.6, 01:17, 01:32, 02:06, 02:40.5, 03:00: no chrome, no mask blocks. Duration unchanged (05:36).
