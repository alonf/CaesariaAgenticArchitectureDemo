# Lab 17 revision notes (2026-11-27)

New export: `output/agentic-csharp-lab-17-rough-cut.mp4`, 3:29 (was 3:06). Retitled **"From finding to regression test"** and rebuilt. Previous export: `../.build/pre-fix-backup-20261127/unit-17-insights/`.

## What Insights returned

The reader utility was run for real against the project with the Azure CLI identity: both monitor listings completed with `count: 0`. **There is no Insights monitor, so no generated finding exists.** No monitor was created. The lesson states this in the first 30 seconds and on the title card.

## Findings and what changed

| Finding (old time) | Change | Verified |
|---|---|---|
| "Retitle or defer": no Insights output, real subject is the finding-to-regression loop | Retitled; scene 01 shows the real zero-monitor output; the loop is the subject | Frames 00:00–00:29 |
| "This session lacks the Insights retrieval tool" — unclear, and the utility on screen was never run (01:14–01:31) | Sentence removed. The utility was run: listings and the error path are shown | Frames 00:14, 01:03 |
| Second test's assertions cropped off (00:36–01:14) | Both tests as code cards with full bodies; assertions highlighted when spoken | Frames 01:56–02:12 |
| One frozen frame for 38 s | Four cards, 3–9 s each, highlight changes on the spoken phrase | Timeline scene 04 |
| Highlight missed the `complete = false` line (01:31–01:51) | Three states of one card: paging/details → `complete = true` → `complete = false` and `return 2`; then the real run that produced `complete:false`, exit 2 | Frames 00:44–01:03 |
| No beta/preview caveat | Spoken and shown: `Azure.AI.Projects 3.0.0-beta.6` (csproj card, title card) | Frame 00:33, captions |
| No lab title; 43 s end card without the questions | Title card first; 33 s end card with the five spoken questions | Frames 00:00, 02:56 |
| No validation step | Scene 05: the two tests re-run from the existing test build; real timing lines and summary | Frames 02:26–02:40 |

Whole-export privacy pass: 22 distinct frames, all looked at. `validate_media.py`: passed.

## Honest limits

- No generated finding, monitor page or portal view is shown; none was available.
- The tests were run from the test build of 26 Nov, not rebuilt tonight (a rebuild would have collided with the running demo services). The test file and `Services/OperationsAgent.Api` were last committed on 25 Nov and have no working-tree changes, so the build matches the source shown; this was checked with git, not with a fresh build.
- The reader was started with `dotnet <built dll>`; the cards show the equivalent `dotnet run --no-build --project tools/FoundryInsights --` form from the runbook.
- The on-screen test output is a selection of lines (labelled on the card); the full log is `evidence/04-regression-tests-full.txt`.
- The end card is 33 s, slightly above the ~30 s target, because it carries a task and five questions.
- The successful-consultation clip (01:50–01:56) is a full-frame shot with small text; it is there as a picture of "a later run completed", not to be read.

## Pickup for the owner (optional)

To teach real generated findings: configure an Insights monitor for `caesarea-operations`, let it collect representative traces, then run `FoundryInsights $endpoint <monitor-id>` and save the output privately. The card pipeline (`build-cards.py`) can typeset a masked finding with its evidence.

Shared-file note: `caption-terms.d/unit-17-insights.json` adds course-wide terms `H T T P` → `HTTP` and `Lab eleven` → `Lab 11`.

---

# Review round (27 November 2026, afternoon)

New export 3:36 (was 3:29).

| Finding | Change |
|---|---|
| Card family | "Lab 17" + subtitle title card (7 s) from the shared builder with `cards.json`; Exercise then Investigate cards with the five spoken questions; the loop card and all text/code cards restyled. The reader's real help output now fills the second half of the old title hold |
| 01:28–01:35 "Here is that failed run" showed only the question | The clip now starts at 548 s of the source with a taller zoom, so the message "The Operations Agent request could not be completed." is on screen for the whole observation sentence, with a yellow box on it |
