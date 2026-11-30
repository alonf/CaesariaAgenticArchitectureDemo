# Lab 14 — revision notes (27 November 2026)

New export: `output/agentic-csharp-lab-14-rough-cut.mp4` 4:41 (was 3:32). The previous export is in `../.build/pre-fix-backup-20261127/unit-14-evaluation/output/`.

All six scenes were re-authored with phrase-anchored shots and phrase markers; the old base timings were deleted, so the numbers in `shots.json` are literal. Zooms use `crop` (source pixels).

## What the raw take contains

`../production-batch/assets/windows-14-evaluation.mp4` (1200 s) was looked at one frame every 6 s over its full length, and more closely where it is used. It contains: Director (0–22 s), `cases.json` (24–150 s), `target.py` `chat` (154–164 s) and `checks` (168–171.4 s, then the take switches to Director), a new-tab page (cut), the first report with the ERROR row (180–246 s), the launcher script (264–306 s), the final report (312–360 s), the Command Center Evaluation walkthrough (372–438 s) and Director durable-recovery controls afterwards. **No terminal is ever on screen, and "Raw scores and observations" is never expanded.**

## Findings and what changed

| Finding (old time) | Change | Where in the new export |
|---|---|---|
| The evaluation command is never shown running | Not recorded. A labelled command card (`assets/command-card.png`, from `build-evidence-cards.py`: "the terminal run was not recorded") shows the two launcher commands, the macOS command and where the report lands; narration says it is a card. | Scene 02, second half |
| "CAPTURED / NOT LIVE" banner unexplained (01:12–02:17) | Explained in two sentences while the banner is boxed: it comes from the `-Captured` switch (`scripts/Invoke-AssertDemo.ps1`), marks a report shown after the run, and the results under it are real. `lab.md` says the same. | Scene 03 start |
| Judge authentication cause asserted without evidence (01:12–01:44) | The cause is not in the take. A labelled log excerpt card (`assets/log-card.png`) shows the real lines from `evaluation/assert_demo/artifacts/20261125T044212Z-891812/current-state/baseline.log` (three credential arguments, mutually exclusive). Narration: the report does not say why, so we opened the run log. | Scene 03 middle |
| `checks(...)` on screen 1.4 s, then an unrelated Director shot (02:43–02:53) | The take leaves `target.py` at 171.4 s. The shot now freezes at 170.1 s for the whole sentence, with boxes on the function header, the required-tools line and the no-direct-write line. The Director frames are gone. | Scene 05 end |
| Fixed highlight rectangle misses the narrated lines (00:33–01:12) | Per-phrase boxes: `required_tools` and `expect_change` of current-state, `required_tools` of forgotten-override, the `$Arm` / `$Case` parameters of the launcher. | Scene 02 |
| Report text small on a mostly empty frame; raw Markdown (01:19–01:44) | The ERROR row is shown in a 1.5× crop; the final report uses 1.1–1.24× crops with a box on each narrated line. One sentence says the asterisks and pound signs are raw Markdown. | Scenes 03–05 |
| ASSERT never defined; judge is the same model family | Scene 01 defines ASSERT (open-source framework, preview version pinned; `requirements.txt` pins `responsibleai/ASSERT`). Scene 04 boxes "Judge: azure/gpt-5.5" and says it is the same model family the agent uses by default, so its agreement is weaker evidence. `lab.md` updated. | Scenes 01, 04 |
| No title; 43 s end card without the questions | Title card first; exercise card then a questions card with the three spoken questions (`cards.json`). | Start, scene 06 |

## Verification

Contact sheets of one frame per shot and per highlight were read against the narration. Three problems found on the first render were corrected: the judge-rationale shot and its boxes did not match the scroll position (now 337 s, where the judge rationale and the governed PASS row are both visible), the `checks` shot ran into the Director frames (now 0.6 s of motion, then a freeze), and the ERROR row was too small (crop added). Every-frame privacy pass on the final export (4,210 frames decoded, each frame that differs from the previous one kept, all 69 kept frames looked at): no browser chrome, address bar, dropdown, new-tab page, avatar or status bar appears; visible identifiers are the run ids, timestamps and the judge deployment name `azure/gpt-5.5`. `python production-batch/validate_media.py` checks pass for this unit.

## Not fixed / pickups

- **Pickup:** record the terminal running `./scripts/Invoke-AssertDemo.ps1 -Arm both -Case current-state -Captured` to the line that prints the artifact folder, then opening `report.html` from that folder (about 20 s after trimming the wait). It replaces the command card.
- **Pickup:** in the first report, expand "Raw scores and observations" on the ERROR row, or show the `baseline.log` lines in an editor. It replaces the log card.
- The final report is cropped at x = 1736–1880 in some shots because the fixed corner mask for this source covers the top-right of the full-screen report; long requirement lines are cut at the right edge in the table shot.
- The baseline answer paragraph ("I do not have a work-record search tool…") sits on the bottom edge of its shot (the take has no better scroll position while the table is visible); it is fully readable in the next shot.
- The lesson grew from 3:32 to 4:41 because of the added explanations (ASSERT, banner, log evidence, command, self-judging).

## Requests for shared files

Optional: add `reviewedFullscreenIntervals` (180–246 s and 312–360 s) to the two fixed masks of `production-batch/assets/windows-14-evaluation.mp4` in `privacy-redactions.json`. The report is full-screen there with no browser or editor chrome, and the masks force the crops described above. I did not change the file.

---

# Live-capture addendum (27 November 2026, later the same day)

New export: `output/agentic-csharp-lab-14-rough-cut.mp4` 5:07 (was 4:41). Both pickups listed above are done, and the report scenes were rebuilt so the lesson shows one session of two real runs. Pre-edit script, shots and teaching edits: `../.build/lab14-*.before-live.*`.

## What was run

1. `./scripts/Invoke-AssertDemo.ps1 -Arm both -Case current-state,forgotten-override -Captured` → run `20261127T112542Z-fb1702`: ERROR on the first arm after 73 s, exit code 2. The log shows the same judge credential conflict as on 25 Nov, even though the terminal had the key variables removed and `ASSERT_AZURE_USE_AAD=1` set.
2. `.venv-assert/Scripts/python.exe video-course/unit-14-evaluation/run-with-aad.py --arm both --case current-state --case forgotten-override --captured` (the lab's documented wrapper) → run `20261127T112736Z-2b976c`: PASS, PASS, FAIL, PASS in 166 s.

The launcher failure was a real, unplanned result. Because it is the failure the lab already documents, with a documented second command, I went on to the wrapper run rather than stopping.

## What changed in the cut

| Was | Now |
|---|---|
| Command card, "the terminal run was not recorded" (scene 02) | Real terminal footage: the launcher command typed and run, ERROR line, exit code 2. The 73 s wait is cut and the narration says so |
| First report with the ERROR row, 25 Nov take, 1.5× crop (scene 03) | Report of run `…fb1702` in a clean browser: banner, ERROR row, row expanded (checks passed, tool completed), **"Raw scores and observations" expanded: `"scores": []`** |
| Log excerpt card (scene 03) | Real terminal footage: `Get-Content …/baseline.log -Tail 16` with the "mutually exclusive" lines |
| "We ran the judge again with Azure sign-in only" with no picture | Real terminal footage of the wrapper command and its four result lines plus `Artifacts: …` |
| Final report from the 25 Nov take, cropped by a fixed corner mask, long lines cut (scene 04) | Report of run `…2b976c` from 3840×2160 screenshots: table, FAIL row expanded, execution check, the "I do not currently have a work-record search tool" sentence, judge rationale, **raw scores expanded** (`judge_status: ok`, `requirement_violation: true`), judge model |
| Governed evidence from the 25 Nov take (scene 05 start) | Governed row of the same run: evidence lines, tool list, recommended action |

Kept from the 25 Nov take: Evaluation walkthrough, launcher synopsis and parameters, `cases.json`, `target.py` (scenes 01, 02 first half, 05 second half) and their phrase markers. Phrase markers for the replaced shots were removed; the new stills carry their own yellow frames.

Narration changes: scene 02 second half, scenes 03 and 04, and one added sentence at the start of scene 05. One new sentence in scene 04 ("So this fail is a measured result, unlike the earlier error"). Results stated in the narration match this run: both current-state arms pass; forgotten-override fails in baseline for the missing `search_work_knowledge` and passes in governed.

## Verification

Timeline read shot by shot against the action logs; four clip starts were moved after the first render because the click fell outside the visible part of the clip. Every-distinct-frame pass on the final export: 4,599 frames decoded, 83 distinct frames kept, all looked at; the terminal shows only `PS caesarea>`, repository-relative commands and paths under `C:\Dev\CaesariaAgenticArchitectureDemo`; the report pages have no browser chrome. `validate_media.py`: passed for this unit.

## Still open

- The typed command is written to the console by the capture script, character by character, and then executed exactly as written. It is real execution, not a hand typing on camera.
- Why the launcher still receives a second credential in a process without the key variables was not traced (the wrapper additionally disables automatic `.env` loading). **Suggested follow-up for the repository:** make `Invoke-AssertDemo.ps1` apply the same isolation, or document the wrapper in `evaluation/assert_demo/README.md`. Until then the lesson's first command fails on this machine as shown.
- Terminal text is about 17 px high (31 px line pitch) at 1080p: readable full screen, small on a phone.
- The lesson is 26 s longer.
- `assets/command-card.png`, `assets/log-card.png` and the 180–360 s range of `windows-14-evaluation.mp4` are no longer used; the optional mask request above is moot.

---

# Review round (27 November 2026, afternoon)

New export 5:13 (was 5:07). `apply-review-round.py` records the edit; pre-edit files are in `../.build/lab14-*.before-review.*`.

| Finding | Change |
|---|---|
| Second run's wait not stated | Narration: "The run takes almost three minutes; that wait is cut too." (166 s measured) |
| Terminal text flush top-left, rest black | Derived `…-v2-framed.mp4` files: the text block is cropped and centred vertically; the log clip is also enlarged 1.19×. The two run clips cannot be enlarged without cutting the 132-character result lines, so they are centred only |
| Walkthrough panel on screen ~36 s, "Optional Insights beat" legible | Scene 01 now: title 8 s, walkthrough 8 s (box on "The point"), two report stills for "deterministic checks" and "model judge", launcher synopsis, walkthrough 9 s at the end. The optional step is still visible in those two shorter shots, unboxed |
| Failed report first shown small for 14 s | Shown in a 1.33× crop |
| target.py about 10 px | Three closer shots (1.27×, 1.27×, 1.4×) instead of two; the seven phrase markers were recomputed for the new crops |
| Report theme | The generated report has one (dark) style and no light variant; left as is |
