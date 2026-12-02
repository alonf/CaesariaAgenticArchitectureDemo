# Lab 14 — revision notes

## 1 December 2026 (round 2) — author's three changes; not voiced

- `lab14-01`: "This lab asks two questions: how do we know it behaves correctly today, and how do we know it will still
  behave correctly tomorrow?"; overview card subtitle "Does it behave correctly today? Will it still, tomorrow?".
- `lab14-options`: new narration (graders defined first); graders card retitled "Graders: who decides pass or fail?".
  Each tool's documentation page is shown while it is named, with the named block boxed: `doc-af-view` (intro, then
  "In .NET, the evaluation framework builds on Microsoft.Extensions.AI.Evaluation"), `doc-meai-view` ("Test
  integration": MSTest, xUnit), `doc-assert-view` (title, then "ASSERT generates … test scenarios"), `doc-foundry-view`
  (title, "rubric evaluator generated from your agent's context", sidebar "Continuous and scheduled evaluation"),
  `doc-vscode-view` (title, "Foundry Toolkit for Visual Studio Code has four evaluation experiences"). The tools card
  (`card-tools-4`) is the summary at the end of the scene ("This lab demonstrates ASSERT and Foundry").
- `lab14-how`: new narration (real failures plus tool-generated scenarios); 8-item checklist (`card-how-0..8`); the
  Foundry and ASSERT pages are shown again for "Foundry can generate questions…" and "ASSERT can expand…". The wording
  matches `evaluation/assert_demo/README.md` ("With `-Generate`, ASSERT generates additional candidate categories and test
  cases for review").
- Documentation stills (public pages; Playwright Chromium, fresh context, no profile, dark scheme, 1920x1080 CSS px,
  device scale 2, full page; no consent banner appeared): `production-batch/assets/clarity/docs-af-evaluation.png`,
  `docs-meai-evaluation.png`, `docs-assert.png`, `docs-foundry-evaluate-agent.png`, `docs-vscode-evaluation.png`;
  URL, final URL, capture time and block positions in `production-batch/assets/clarity/lab14-docs-provenance.json`. The
  views are cut by `build-cards.py` (`doc_views`); the VS Code page's deprecation banner and the fixed license footer are
  outside its view.
- Silent preview (estimated timings): 11:35, 76 boxes, 0 crossing, 2 "tight" (Add run button edge, not text).
- Voicing was **not** done: the request to voice came through the coordinating agent, and the permission check blocked
  synthesizing audio without the author's own go-ahead. Order when approved: `--phase audio`, `retime-markers.py`,
  `--phase video`; no stale `*-words.base.json` remains for any changed scene (only `lab14-05`, unchanged, keeps one).

## 1 December 2026 — rebuild: overview, why, options, how, demos, optimization, conclusions

Author's direction: order overview → why → options → how to start → demos → optimization → conclusions → exercise; no
failure on screen or in narration that is not an evaluation result; the lesson discusses evaluation itself. Stopped
before voicing: **no narration was synthesized**. The drafts are for the author's review. The previous files are in the
session scratchpad (`fix-lab14/before/`).

### Scenes (14; estimated length about 11 minutes at 0.364 s per word)

| id | content | picture |
|---|---|---|
| `lab14-01` | Overview | title card; `card-overview-0..7` (one part per phrase) |
| `lab14-why` | Why evaluate | `card-why-0..10`: five sources, footer, three outcomes; boxes on each source as its example is spoken |
| `lab14-options` | Graders and tools | `card-graders-0..3`, `card-tools-0..4`; box on the "In this lab" cells |
| `lab14-how` | How to start | `card-how-0..7` |
| `lab14-02` | Demo 1: ASSERT | cases.json (40 s), 2.4× zoom with three line boxes; launcher parameters (zoom, `$Arm` then `$Arm`/`$Case` boxed); launcher description (zoom, "dedicated rehearsal instance" lines boxed); terminal 178–184 s cropped below the command line |
| `lab14-04` | Compare the results | unchanged shots; one sentence replaced (no reference to the removed error) |
| `lab14-05` | The pass and the adapter | unchanged (narration, audio, shots, boxes) |
| `lab14-foundry-def` | eval.yaml, rubric, dataset, description | VS Code 4.6–13.6 s (explorer, eval.yaml opens); eval.yaml 3× with four block boxes; rubric wide; rubric 3.2× (ids of grounding, evidence, retry and the weight 9 boxed); rubric 3.2× lower half (governed, m365 boxed); dataset; instructions.md |
| `lab14-foundry-run` | The Toolkit run | VS Code 174.5–179 s (Toolkit tree, click Evaluations, run list appears at 177 s); result.json table below the breadcrumb (query, agent_version, conversation_id columns boxed); card `foundry-toolkit-verdict` (Passed 1/1, Pass: 0.75) |
| `lab14-foundry-portal` | The portal | Evaluations list (1–9 s, cropped below tab strip/subscription/avatar); cards `foundry-portal-buttons`, `foundry-portal-rows`, `foundry-row6-a`, `foundry-row6-b` |
| `lab14-compare` | ASSERT or Foundry | `card-compare`, cells boxed as read |
| `lab14-optimize` | Then optimize | `card-optimize-0..9` |
| `lab14-conclusions` | Conclusions | `card-conclusions-0..4` |
| `lab14-06` | Exercise, questions | `exercise.png`, `questions.png` (new `cards.json`) |

### How the files fit

- Scene ids: `build_course_lab.py` numbers shooting-script scenes by position. Scene 03 (the ERROR run) was deleted from
  `shooting-script.md`; `revisions` in `teaching-edits.json` give positions 03, 04, 05 their old ids `lab14-04`,
  `lab14-05`, `lab14-06`, so their audio and timings keep their names. Inserts use the positional id in `before`.
- `build-cards.py`: all new cards (Lab 11 `card`/`Ink` helpers) and the real-crop cards; writes
  `assets/card-geometry.json`. `build-shots.py`: writes `shots.json` and `teaching-edits.json` (insert narration,
  shots, phrase markers). `retime-markers.py`: sets each marker's `seconds` from its `until` phrase — **run it after
  voicing** (until then the values are estimates).
- Removed from the edit: `windows-14-terminal-error-v2*`, `windows-14-report-error-v2.mp4`, `windows-14-terminal-log-v2*`,
  `v2-error-*`, the wrapper command line (cropped away), `command-card.png`, `log-card.png`. The files remain on disk.
- Deleted (derived): `assets/lab14-03.*` (removed scene); `*-words.base.json` and `*-words.json` of the changed scenes
  01, 02, 04, 06, so voicing does not turn the stale timings into a new base. `lab14-05` keeps its audio and base.
- Caption terms: Microsoft.Extensions.AI.Evaluation, eval.yaml, cases.json, Microsoft 365, and VS Code / xUnit / MSTest
  if they are ever spelled phonetically. The narration writes "VS Code", "xUnit", "MSTest" as words.
- Narration normalized to the course's spoken forms: "C#" → "C sharp"; "Microsoft 365" → "Microsoft three six five" in
  `lab14-foundry-def` (the portal scene already used it).

### Real-crop cards (Foundry)

Where the brief allows only part of a screen and no 16:9 crop of the video avoids forbidden text, the picture is a card
built from crops of single raw frames (labelled "Real Foundry portal/Toolkit view … cropped"); every crop lies outside
the registered mask rectangles:

- `foundry-toolkit-verdict`: VS Code 296 s, the "Passed 1/1" and "caesarea-operations-behavior Pass: 0.75" rows only
  (the pointer sits in the Output row between them; the reason row is below the crop).
- `foundry-portal-buttons`: portal 35 s, x 1180–1905, y 145–380: Delete, Make recurring, Add run, Cancel runs, Compare
  runs, Analyze Results. The run row (73%, 11/15) starts at y 445.
- `foundry-portal-rows`: portal 67 s, header and rows 0–7 (all Pass), y 598–997, without agent_id; the overall-metric box
  and rows 8–14 are outside.
- `foundry-row6-a`/`-b`: row6 take 30 s (0.66/1.0, the title line with Pass, the table header), 150 s (evidence and retry
  rows; pointer elsewhere), 140 s (cross-domain, governed action, m365 rows; pointer elsewhere). Never the summary
  paragraph, `authoritative_state_grounding`, `uncertainty_calibration` or `general_quality`.

### Voicing order (important)

`teaching_clarity.phrase_markers` uses `seconds` only; `until` is read by `retime-markers.py`. All `seconds` are now
estimates (0.364 s per word). After approval run: `build_course_lab.py --phase audio`, then
`python unit-14-evaluation/retime-markers.py`, then `--phase video`. Re-running `build-shots.py` resets the estimates,
so `retime-markers.py` must always follow it.

### Verification (silent preview)

A full render was made in the scratchpad with the current shots, silent audio and estimated word timings
(`fix-lab14/preview.py`; nothing in `video-course` written): 14 scenes, 11:01. Box scan (`boxaudit/scan.py`): 64 boxes,
0 crossing, 2 "tight" (the Add run box edge next to the button art, not text). One frame at the start and end of every
shot was read against the narration (`fix-lab14/sheets.py`). The terminal shot is now a 16:9 crop (`[0, 458, 1560,
878]`): no command line, PASS/PASS/FAIL/PASS and the `Artifacts:` line visible, the right ends of the long paths cut.
The two uncropped VS Code shots (4.6–13.6 s, 174.5–179 s) were checked frame by frame: the author's name and a generic
avatar icon only. Repeat the scan and an every-frame privacy pass on the voiced render.

---

## 27 November 2026 (superseded by the rebuild above)

The earlier notes described the version with the ERROR run (scene 03), the command card and the log card; see the
scratchpad copy `fix-lab14/before/revision-notes.md` and git history.

## Final render and verification (1 December 2026)

Voiced and rendered after the author's go-ahead ("do all, create the lab, I will review in the morning"). Export 10:34. Scene starts: 01 0:00, why 0:38, options 1:28, how 2:44, 02 (ASSERT) 3:37, 04 4:29, 05 5:32, foundry-def 6:19, foundry-run 7:10, foundry-portal 7:27, compare 8:19, optimize 8:56, conclusions 9:38, 06 10:00.

- `validate_media.py`: all 19 units pass. Box scan: 76 boxes, 0 crossing text, 2 tight (the Add run button edge, not text). idcheck: 0 mentions, 0 flagged.
- Re-voiced scenes transcribed against the script (ratio 0.90–1.00): differences are number and term spellings (14, gpt55, 365, evalyaml); "ASSERT" was transcribed "acert" in `lab14-how` and `lab14-compare`, and "C sharp" as "C" in `lab14-options`. Listen there. Nobody has listened to the audio.
- Frames: the Foundry scenes (6:19–8:19) at 1 fps; the options scene at 1 fps; the whole export every 3 s. No 73%/11-15 summary, no failed row, no overall-metric box, no row 8/row 0 dialog, no Row 1 reason, no row 6 summary/grounding/uncertainty/general-quality/governed reason; no ASSERT error footage or wrapper command (the terminal shot shows only PASS/PASS/FAIL/PASS and the artifact lines); the VS Code breadcrumb and Safari tab strip are outside every crop.
