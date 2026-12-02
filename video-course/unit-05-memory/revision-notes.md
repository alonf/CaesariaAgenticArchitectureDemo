# Lab 05 — revision notes (27 November 2026)

New export: `output/agentic-csharp-lab-05-rough-cut.mp4`, 05:04 (was 05:25). Times below are in the new export.

## What changed

| Finding (old time) | Change | Verified |
|---|---|---|
| No lesson title | Title card `assets/title.png` for the first 8 s. | Frame 00:03.7. |
| Prepare runs backwards (00:37–01:02); mouse-selected (find-highlighted) text in the Director (00:33–00:37, 00:54–01:02) | Scene 01 ends on the Director before Memory is selected. Prepare is one pass: Memory chip (boxed) → click, chip shows "Awaiting confirmation" → dialog close-up with Confirm → Confirm → ready banner (boxed) → Command Center. Every Director shot before the stage change is framed on the scenario cards or on the dialog, so the yellow find-highlights lower on that page are never in frame. | Frames 00:23.7, 00:34.3, 00:37.7, 00:47.4, 00:55.4, 00:58; sheets 00:31–00:59. |
| Scene 02 narration did not match the recording ("If you refreshed the page…") | Narration follows what is recorded: read Walkthrough (zoom) → Ask agent → expand Earlier stages (zoom) → Ask Why → grounded answer with the work order and technician note boxed → Close case (zoom) → "Case recorded" and "Case CASE-1 recorded to the agent's memory for L-417" boxed. | Frames 01:03.8–01:29.7. |
| "Case recorded" close-up replays what was already shown (01:33–01:58) | The separate close-up chapter is removed; the click and its result are shown once, as a close-up, inside scene 02. | Scene list: no `lab05-clarity-close-case`. |
| L-528 answer, trace and Hypothesis card only in the wide shot (02:03–03:05) | Close-ups with boxes: the L-528 operator question; the three-call trace; the empty "Retrieved evidence" card; the "no work order… explaining why that override exists" paragraph; the sentence "A similar recalled case, CASE-1, involved a different asset, L-417… only an unconfirmed analogy"; the empty evidence card together with the amber CASE-1 HYPOTHESIS card; the expanded card (top, then the "Closed … agent case memory" line), then both cards together. | Frames 01:45, 01:49, 01:52, 01:56, 02:11.7, 02:17.8, 02:20.5, 02:22.7, 02:31.8. |
| Clear-memory sequence interrupted by the code walkthrough, then repeated (03:06–04:15); letterboxed Director; "no recalled-case card" not visible | Order is now: answer and cards → code → Director clear → fresh question → result. The Director insert is a 16:9 view of the Advanced controls area: Case Memory with one case (boxed) → Clear case memory → "Empty" (boxed) → fresh Command Center. The repeated "clear memory" instruction was removed from the next scene's narration. The result is shown as one close-up containing the trace, the tool count and the "returned no evidence" card, which is the last card in the column; the narration says "this time there is no recalled-case card below the empty evidence card". | Frames 03:27.9, 03:32, 03:36, 03:54, 03:57, 04:01; sheets 03:23–04:20. |
| 33 s code hold, half unrelated logger code, token matching never shown (03:37–04:09) | Four code views with phrase-anchored boxes: `ProvideAIContextAsync` reading the last user message; the end of the store class with its `TermRegex` (the only recorded part of the matching code — narration now says "The store, whose term expression ends just above the provider, uses bounded, deterministic token matching"); `CreateRecallContext` framed so the serialization and the `Instructions` / `Messages` lines fill the frame (a few logger lines remain at the bottom); the `RecallInstructions` text with the "hypotheses only… verify the current live state" lines boxed. | Frames 02:48, 02:56, 03:03.8, 03:15. |
| End card static 42 s | Narration shortened; Exercise card (23 s) then Investigate card (19 s) with the three spoken questions. The "ask an AI chat how it would make this durable" suggestion was dropped from the narration to keep the ending short; it is still in `lab.md` if wanted. | Frames 04:35, 04:58.7. |

## Files

`shots.json`, `teaching-edits.json` rewritten (the clear insert now sits before scene 06; narration revisions for scenes 02, 05, 06, 07); `cards.json`; `assets/title.png`, `exercise.png`, `questions.png`. `assets/*-words.base.json` and the audio of the removed close-case insert were deleted.

## Privacy

Every distinct frame of the export was viewed: demo applications, repository code, cards. The Quick Open range of the raw recording (257.8–259.8 s) is not used. One raw frame at 289.47 s (partly painted browser) is not used.

## Not fixed

- The store's matching method (`Recall`, threshold, capacity) was never recorded; only its `TermRegex` tail is visible. The narration no longer implies more than that.
- The Command Center in the first half of this recording is scrolled a few pixels to the right ("…ntrol Center"); it is in the raw capture.
- "Paused for explanation" label on frozen frames comes from the shared renderer.

## Pickups (optional)

- `CaseMemory.cs` scrolled to `InMemoryCaseMemoryStore.Recall` (matching threshold and capacity constants), hold 8 s, to replace the `TermRegex` view.

## Polish round (reviewer notes on the new export)

- Director Case Memory insert (03:22–03:37) was small: it is now three tighter views — the Case Memory panel at 2.4× with the CASE-1 line boxed, the same view for the Clear click, a 1.85× view with the "Empty" label boxed, then the panel again showing "No closed cases yet". Verified on frames 03:25, 03:31, 03:33.5, 03:34.5, 03:38. Duration unchanged (05:04).
