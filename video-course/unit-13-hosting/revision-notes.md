# Lab 13 revision notes (2026-11-27)

New export: `output/agentic-csharp-lab-13-rough-cut.mp4`, 5:12 (was 4:22). Re-recorded and rebuilt from scratch. Previous export: `../.build/pre-fix-backup-20261127/unit-13-hosting/`.

## Findings and what changed

| Finding (old time) | Change | Verified |
|---|---|---|
| Re-record: lesson built around three on-screen claims of Work IQ / Microsoft 365 provenance (00:17–03:01) | Fresh take on the fixed build (`4e5a6d3`). The answer footer now reads "…this habitat label does not establish retrieval or a repair". Narration describes exactly what the run returned | Frames 02:35–03:01 of the new export: hosted answer and footer zoomed and legible |
| Generic 17 s architecture slide with "Caesaria Agent", "Streetlight #4821" (00:00–00:17) | Removed. Replaced by a Lab 13 title card and a specific local-versus-hosted comparison card | Frames 00:00, 00:10 |
| No lab title at start | Title card in the first 10 s; "Lab 13" spoken first | Frame 00:00, caption 1 |
| "habitat", "toolbox", "Work IQ" undefined | Defined once in scene 01, on the card and in narration | Frame 00:10 |
| No "preview" statement | Spoken in scene 01 and on both opening cards | Captions |
| Prepare sequence jumbled, Confirm never legible, flashes of another stage and browser chrome (00:55–01:05) | One linear take: stage still Deterministic → click beat 13 → dialog (zoomed still) → Confirm click → banner → stage notes | Frames 00:45–01:11 in order; no browser chrome exists in the capture |
| FOUNDRY HOSTED shown selected before the action, selection not shown (01:39–02:00) | Card with LOCAL selected → click → selection moves, label changes | Frames 02:04–02:10 |
| Answer and trace too small | Zoomed stills from 3840×2160 screenshots of the same page states | Frames 01:35–01:48, 02:35–03:01 |
| "The following recorded answer and error" — no error shown (01:50) | Sentence removed | Script |
| Thin: no deployment, identity or trace evidence | Scene 06: real agent record (version, status, protocol, size, toolbox setting), real toolbox `tools/list` failure for the signed-in caller, real direct call with its tool-call trace and the cloud Hub state. Masked | Frames 03:08–04:00 |
| Truncated response id zoomed for 30 s | Shown for 8 s inside the footer still (`caresp_08069`, five characters) | Frame 02:52 |
| Code comment "Requires Foundry.Hosting 1.20" will date | Narration: "describes this repository today; check the current release" | Script scene 07 |
| 41 s end card without the questions | 25 s card carrying the five spoken questions | Frame 04:47 |
| Lesson did not show the return to LOCAL | Shown at the end of scene 06 | Frames 04:05–04:08 |

Whole-export privacy pass: 70 distinct frames (frame-difference dedupe), all looked at. Only the two localhost demo pages, cards and masked output appear. `validate_media.py`: passed.

## Honest limits of this cut

- **Work IQ did not retrieve anything.** The hosted answer said no such tool was exposed; the toolbox's tool listing for this caller fails with "Connection resolution failed … Forbidden". The cause was not investigated further, and no consent or permission was granted. No consent prompt appeared in the Command Center.
- The Command Center hosted answer in this take did not include Hub state. The cloud Hub values on screen come from a separate direct call made about eight hours earlier the same day; the card is labelled as a direct call. The narration does not say they are the same invocation.
- Application text that still describes the fully configured path (not edited; outside this unit): the Director Hosting stage description and step 3 ("cites the OneDrive work order - source of record: Microsoft 365"), its closing line, and the agent subtitle "Work IQ asks as you". They are visible for a few seconds at small size (01:06–01:20, 02:25). The narration at 01:12 says the notes are the plan, not evidence. **Suggested code follow-up:** make `StageCatalog.cs` lines 73, 235 and 243 and `Home.razor:409` conditional. Note that `StageCatalog.cs` currently has an uncommitted change in the working tree that is not in the running build.
- "Paused for explanation" is drawn by the shared renderer on the three video holds (about 1–2 s each).

## Pickups still needed (owner)

1. A hosted run with Work IQ authorized: the consent prompt in the Command Center, then the answer citing the OneDrive work order. Needs the owner's interactive consent and a working `caesarea-workiq` connection.
2. Foundry portal: the agent's versions page and a trace of one run.
3. An independent read of the cloud Energy Hub (not through the agent).

## Files

`shooting-script.md`, `build-cards.py`, `build-shots.py` (writes `shots.json` and an empty `teaching-edits.json`), `live_cards.py` (card helpers, also used by Labs 16 and 17), `evidence/`, `lab.md`, `execution-evidence.md`, `storyboard.md`. Drop-ins: `production-batch/privacy-redactions.d/unit-13-hosting.json`, `production-batch/caption-terms.d/unit-13-hosting.json`.

---

# Review round (27 November 2026, afternoon)

New export 5:43 (was 5:12). Changes requested by the independent review:

| Finding | Change |
|---|---|
| Light theme, unlike every other lesson | Whole take repeated with `color_scheme='dark'` in the same linear sequence; the Command Center renders dark. All video shots and zoomed stills come from the new take. The light take is kept in `production-batch/assets/superseded-light-20261127/`. New real values: local correlation `359b6c820e6c`; hosted response `caresp_0dd4f`, about 15 s; hosted wording "I can't answer that from the available tools in this session" (narration follows it) |
| Card family | Title card is now "Lab 13" + subtitle (5.5 s) from the shared `unit-03-sessions/build-cards.py` with `cards.json`; the end is two cards, Exercise then Investigate, with the four spoken questions. Text and code cards use the course background, the cyan kicker line and yellow outline boxes (`live_cards.py`) |
| Static comparison card 00:10–00:43 | Five states of the card: columns, then each definition appears and is boxed when spoken, then the preview line |
| "Real output" cards look like a live terminal | Kicker now reads "Abridged real output · 27 Nov 2026 · identifiers masked", and the narration says "These cards show abridged real output" |
| "so the model never sees Work IQ" stated as fact | Now: "For this caller the toolbox listed no tools. That matches the agent's answer: no such tool was available to it." |
| Director stage notes legible at 01:11–01:21 | The still is boxed on the planned-outcome sentence and carries the on-screen label "Stage notes describe the plan · not observed in this run"; narration says the same. In the dark take the step that mentions "source of record: Microsoft 365" is cut off by the bottom of the window |
| Subtitle "Work IQ asks as you" at 02:25 | Boxed with the label "Subtitle states the design intent · not observed in this run"; one narration sentence added |

Verification and the every-frame count are in the coordinator report for this round. The hosted answer still shows no Work IQ retrieval; that has not changed.
