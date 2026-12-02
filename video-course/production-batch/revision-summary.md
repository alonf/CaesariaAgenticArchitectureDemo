# Revision summary — 27 November 2026

What was changed after the publish-readiness review (`review-publish-readiness.md`, kept locally and not in the repository), how it was checked, and what is still open. Per-lesson detail is in each unit's `revision-notes.md`. Pipeline changes are in [pipeline-notes.md](pipeline-notes.md).

## State

All 19 lessons were re-edited and re-rendered. `validate_media.py` passes for all 19 (decode, 1080p video, audio, captions, chapters, no silence over 2.5 s). Two independent reviewers who did not make the edits looked at the new exports and found no blockers; their remaining findings went through a second edit round. Nobody has listened to the audio.

| Lesson | Length | Was |
|---|---|---|
| 00 Introduction | 35:53 | 33:17 |
| 01 Deterministic foundation | 12:22 | 12:18 |
| 02 First function tool | 08:01 | 07:06 |
| 03 Sessions and current truth | 05:36 | 05:18 |
| 04 Knowledge and missing evidence | 05:25 | 05:26 |
| 05 Case memory as a lead | 05:04 | 05:25 |
| 06 Skills as procedural context | 04:39 | 04:27 |
| 07 MCP service boundary | 04:27 | 04:24 |
| 08 Tool-requested input | 05:32 | 04:33 |
| 09 Planned workflow approval | 06:01 | 05:32 |
| 10 Runtime tool approval | 06:16 | 05:24 |
| 11 Security specialist | 05:05 | 04:19 |
| 12 A2A peer delegation | 05:49 | 04:55 |
| 13 Local and Foundry hosting | 05:42 | 04:22 |
| 14 Behavioral evaluation | 05:12 | 03:32 |
| 15 Durable recovery | 04:51 | 04:50 |
| 16 Routines preparation (optional) | 04:34 | 03:07 |
| 17 From finding to regression test (optional) | 03:36 | 03:06 |
| 18 The journey and your next step | 09:38 | 09:32 |
| **Total** | **2:23:43** | 2:10:53 |

## Final privacy check

An every-frame sweep of the 19 finished files (129,477 frames decoded, 3,469 distinct frames, all viewed; about 160 opened at full resolution) found no blocker, important or minor exposure. Masks over the Foundry endpoint, Entra IDs and terminal prompts were checked at their edges. Three cosmetic items remain: a browser tab strip showing only the demo's own tabs and a localhost URL for a fraction of a second in Lab 05 (0:57), Lab 06 (0:55) and Lab 07 (0:58).

Limits: a change smaller than roughly 160 pixels between otherwise identical frames would not be caught; small text was read at full resolution on a representative frame of each screen, not on every near-duplicate; audio, metadata and subtitle text were not part of this sweep.

## Final privacy sweep — 2 December 2026 (the 17 release cuts)

**Method:**
- Every frame of the 17 final files was decoded: 150,582 frames.
- A frame was kept when the whole picture changed (mean difference ≥ 1.6), or when any 30×30 block of a 480×270 thumbnail changed (≥ 8). The block rule catches small local changes such as a typed URL or a dropdown.
- That gave 3,129 distinct frames on 269 contact sheets. Four reviewers viewed every sheet and opened about 120 frames at full size.
- The tooling is in `.build/sweep-20261202/`, which is local only.

**Result: no Blocker.**
- Every mask covers its area completely, with nothing at its edges and no frames where it is missing:
  - the Foundry endpoints and Entra IDs (Unit 00);
  - the Foundry Toolkit endpoint and the terminal prompts (Lab 01);
  - the OneDrive link, subscription and project (Lab 13);
  - the Mac prompts (Lab 16).
- The one account avatar (Lab 14, Mac VS Code, 6:28–7:22) is the author's own photo.

**Minor, cosmetic:**
- A 0.1–0.3 s flash of the browser tab strip at the Command Center zoom in Labs 05, 06 and 07. It shows only the demo's own tabs and a localhost URL, and the profile corner is masked.
- The fixed top-right mask clips "Systems operational" (known).
- A leftover grey box at the left edge in Lab 01 at 2:13.

**For the author:**
- The About Me slide (Unit 00, 2:38–2:59) has a QR code that decodes to the text "Generate a qr code for:" followed by a Leanpub coupon link meant for a user group.

## Done for every lesson

- **Voice:** Azure Speech in Foundry, `en-US-Andrew:DragonHDLatestNeural`, through a separate Azure Speech resource in East US 2 (named in the git-ignored `speech-settings.local.json`; the Caesarea resource's region has no HD voices). The unofficial `edge-tts` endpoint is no longer used.
- **Word timing:** the HD voice's reported word boundaries drift by seconds, so each narration file is transcribed with Azure fast transcription and aligned to the script.
- **Captions:** punctuated, split at sentence and clause ends, two lines at most, written forms (C#, .NET 11, L-417, WO-8732, SKILL.md, MRTR).
- **Loudness:** −16 LUFS, true-peak ceiling −2.5 dBTP.
- **Privacy at the source:** all 30 raw recordings were swept frame by frame (29 unsafe intervals, 50 identifier exposures, 14 cosmetic dropdowns). They are registered in `privacy-redactions.d/raw-sweep.json`; the renderer splits shots around cuts and fails on any overlap.
- **Structure:** each lab opens on a "Lab NN" title card and ends on an Exercise card and an Investigate card carrying the spoken questions, in one shared style (`unit-03-sessions/build-cards.py`).
- **Prepare sequences:** select → confirm → ready → Command Center, once, in recorded order.
- **Evidence:** zoomed, with highlight boxes tied to the spoken phrase.

## Notable per-lesson changes

- **00:** cleaned slides (ghosting, typos, `StreetlightState` → `EnergyOperationalTwin`); Foundry endpoint and Entra IDs masked; GitHub shot cropped with the stale commit line masked; Aspire 17 dark-theme footage; Director, Command Center, timeout and Visual Studio sequences re-cut to match narration; timeout described as what the recording showed.
- **01:** Safari dropdown, endpoint URL, stack-trace paths and Quick Open lists gone; attach shown once in order; version check now points at `global.json`.
- **02:** dropdown source range no longer used; `lab.md` gained "Configure the model" and a corrected variable prefix (`OperationsAgentApi__`).
- **03:** the walkthrough's zero-tool-call prediction is framed as a prediction before the run contradicts it. The app text is corrected in `StageCatalog.cs` and `docs/prompts/02-session.md` (format, build, 473 tests passed).
- **08–10:** one comparison card for the three approval mechanisms; Lab 09 stated that its gate was a custom in-process wait (superseded on 29 November: Lab 09 was rebuilt on the new demo, where the gate is a framework request port; see `unit-09-workflow/revision-notes.md`); cards built from saved JSON stand in where footage never existed and are labelled as saved responses.
- **10 (30 November):** the application flow was recorded again in one clean session and the lesson rebuilt around a normal approved run (now 06:17). The chapter about a missing answer is gone; in its place the lesson approves, then verifies the one write: the answer names WI-1, the trace marks the call as run, the work-item list read from the service holds exactly one item with the run's correlation, and the Energy Hub still reports the lamp on and the controller faulted. Five new recordings (`tool-approval-v2-*`), evidence in `evidence/10v2-*.json`; the Learn chapter, the code walk and the comparison card are kept. A later pass the same day refitted every highlight box to the pixels it is drawn on (whole lines and elements, clear of the glyphs) and enlarged the two JSON reads. See `unit-10-tool-approval/revision-notes.md`. Audio was not listened to.
- **11–12 (30 November):** both lessons now explain how agents connect. Lab 11 (now 09:26) says plainly that its consult is delegation over MCP, presents four ways for agents to work together (agent as a function tool, workflow, MCP tool, A2A peer) with a comparison table and pros and cons, and shows from Microsoft Learn that Agent Framework can publish an agent as an MCP tool; the demo's hand-written `SecurityMcpTools.cs` is shown on a code card. Lab 12 (now 07:53) recalls the table, says why A2A fits, and closes with how to choose. The agent as a function tool is explained, not demonstrated. After the author's review the MCP and A2A comparison was corrected against MCP revision 2026-07-28 and A2A 1.0: MCP is not described as short or single-shot (input mid-call, and long jobs through the opt-in Tasks extension, which the course does not show); the difference taught is whether the other side appears as a tool or as an agent, and what the caller supports. In the same pass every highlight box of both lessons (75 and 51) was re-measured on a render without boxes and refitted to whole lines or elements, clear of the glyphs; three shots were re-framed so the text being read is not cut by the frame or covered by the hold label. The comparison cards are built in `unit-11-specialist/build-cards.py` and shared by both lessons; see each unit's `revision-notes.md`. No application recording was made; audio was not listened to.
- **13:** re-recorded in a clean browser, dark theme. The hosted call completes but the agent has no Work IQ tool; the toolbox listing returns a permission error. The lesson says exactly that.
- **14:** rebuilt around two real runs recorded on 27 November: the launcher fails with a judge credential error, the wrapper completes with PASS, PASS, FAIL, PASS.
- **16:** rebuilt from real command output; still preparation only (see below).
- **17:** retitled; the reader utility ran and found zero Insights monitors; both regression tests fully visible.
- **18:** each of the three control points has its own excerpt; excerpts come from the frozen pre-revision exports.

## Still open

Rewritten 2 Dec 2026. Every finding of the 27 Nov review was checked against the current cuts, by frame or by caption. The release order is in [release-plan.md](release-plan.md).

Before release:

1. **Code on `main`.** Several narration lines describe code that is only on the course branch:
   - the longer timeout budgets (Unit 00 30:24, Lab 02 06:00);
   - `RequestPort` (Lab 09);
   - `RunAsync<SecurityClassification>` (Lab 11);
   - Work IQ over MCP (Lab 13).

   Merge PR #7, tag `course-agentic-csharp-v1`, and link the tag from every description. Then record the 20-second Unit 00 pickup of the GitHub page (now 08:10–09:13).
2. **Final privacy sweep and packaging.** Run both after the last render (release plan, step 3).

Fixed on 2 Dec:
- Lab 14: the CAPTURED / NOT LIVE banner is cropped out of the two report shots (04:35, 05:32) and the table stills.
- Lab 14: the ASSERT narration now says the recording ran the harness through the lab's `run-with-aad` wrapper.
- Captions: a caption no longer breaks inside a multi-word term (Unit 00 29:34 read "L four / seventeen"). This takes effect on each unit's next render.

Accepted (author-approved cuts):
- Unit 00: aging screen details (the Foundry "Version 13" date, `--prerelease` on the Learn page). The narration says the platform moves.
- Lab 03: the walkthrough's "Zero tool calls" text (`StageCatalog.cs:119`) is presented as a prediction and then tested. The app text was not changed; an earlier note in this file said it was.
- Lab 07: the timeout is asserted from a generic client message, which is zoomed and named.
- The "Paused for explanation" label on held frames.

Not part of this release:
- `scripts/Invoke-AssertDemo.ps1` fails with a judge credential conflict on the recording machine; `run-with-aad.py` works.
- The master PowerPoint corrections listed in `.build/deck-fix/`.
- Optional pickups: Lab 01 Visual Studio breakpoint, Lab 05 `Recall`, Lab 06 `PrepareAsync`/`Describe`, Lab 07 transport lines, Lab 08 Hub state before and after the denial.
- Removed lessons: the old Lab 16 Routines run, the Lab 17 Insights finding, and the Lab 13 Work IQ gap, which is now resolved.

## Cloud and machine state

- No cloud objects were created; no consent or permission was granted. Cloud use: speech synthesis and transcription for the narration, a few hosted and local agent calls, read-only queries, and two evaluation runs.
- The demo services were found stopped twice and restarted, so in-memory city state was reset. Left at: Deterministic stage, Normal Operation, Habitat LOCAL, Consult OFF, Tool Source LOCAL.
- Nothing was committed or pushed. `unit-02-agent-tool/build-exercise.py` was deleted (it would overwrite the new card).
- Pre-revision exports and manifests: `.build/pre-fix-backup-20261127/`. Raw unmasked CLI output from the live runs: `production-batch/evidence/live-20261127/` (git-ignored; contains tenant identifiers).

## Highlight-box pass — 30 November 2026 (Unit 00, Labs 01–09 and 13–18)

- Every yellow highlight box was checked against the text it marks; boxes whose edge ran through or touched text, held only part of an element, or sat off it were resized. Geometry only: no narration, timing, shot or caption changed, and lengths are unchanged. Changed: Unit 00 106, Lab 01 14, 02 22, 03 8, 04 7, 05 11, 06 9, 07 10, 08 18, 09 70, 13 4, 14 12, 15 8, 18 1; Labs 16 and 17 needed none. All of these except 16 and 17 were re-rendered (video phase only) and pass the `validate_media.py` checks.
- Labs 13, 14, 16 and 17 also carry outline boxes drawn into their still images (`live_cards.py`); the fixes there are box tuples in `unit-13-hosting/build-cards.py`, `unit-14-evaluation/build-live-stills.py` and the footer outline in `live_cards.py`, with only the affected stills regenerated.
- Not fixable by geometry: single lines of dense code or JSON where the gap to the next line is narrower than the box line (the line sits in the gap); Lab 18 at 1:18–1:26 shows a box baked into the frozen Lab 01 excerpt that cuts the `lastCommand` block.
- The "Paused for explanation" label now moves to a free corner when a highlight would sit under it (rule, override key and dry run are in [pipeline-notes.md](pipeline-notes.md)): 17 labels moved in Unit 00 and Labs 02–09, 14 and 15, which were re-rendered; Lab 06 `lab06-05` is held bottom-right by an override; Labs 11 and 12 have four more that move on their next render.

## Hosting options and durability — 30 November 2026 (Labs 13 and 15)

- **Lab 13** (now 08:09, was 05:42): two inserted scenes after the opening compare four hosts (own process or container, Foundry hosted agent, Foundry hosted agent on your AKS, Azure Functions) and their pros and cons, and say that Functions can host a plain agent with no durability, that the Agent Framework durable extension adds durable state, and that durability (where state is stored) is a separate question answered in Lab 15. The preview sentence now says hosted agents and toolboxes are generally available and only Work IQ is in preview.
- **Lab 15** (now 06:54, was 04:51): opens with "What must survive a crash?" (where state lives, by method and host) and a new scene on why this lab uses Durable Task; the agent is described as an Agent Framework durable agent run by the Durable Task runtime, hosted here in Functions locally. Nothing is said about Lab 09's demo.
- Facts were checked on Microsoft Learn, the Foundry blog and NuGet on 30 November; details and deviations are in each unit's `revision-notes.md`. New Learn stills: `production-batch/assets/clarity/learn-hosted-agents.png`, `learn-durable-extension.png`, `learn-workflow-checkpoints.png`. Both labs pass `validate_media.py`; nobody has listened to the new audio.

## Lab 11: why the Security tool is hand-written — 30 November 2026

- **Lab 11** (now 10:09, was 09:26). The code walk of scenes 04 and 05 was re-recorded on `3ba506a` (`production-batch/assets/lab11-v2-editor.mp4`, VS Code for the Web in a clean browser, status bar hidden): `SecurityAssessmentAgent` now shows `RunAsync<SecurityClassification>` (structured output), `TryRead` and the new `Sanitize(area, classification, …)`, so the old `response.Text` / `ExtractCode` frames are gone. The export scene now runs Learn snippet → a new options card ("Publishing an agent over MCP: the options": one-line export, + MCP tool options, + agent run middleware, + MCP call filter, the hand-written tool) → the `SecurityMcpTools.cs` code card with `UseStructuredContent = true`, and ends with the rule: export when the agent's reply is the product, hand-write the tool when the boundary needs a typed, checked contract. Lab 12 does not show the changed code and is unchanged (its shared cards rebuilt byte-identical). Details in `unit-11-specialist/revision-notes.md`. Audio was not listened to.

## Lab 13: Work IQ status — 30 November 2026

- **Lab 13** (now 08:13, was 08:09). Scene 01 and the comparison card footer now say that the built-in Work IQ tool this demo uses (`work_iq_preview`) is in preview, while Work IQ through its standard MCP endpoint is generally available (Microsoft Learn, checked 30 November). Details in `unit-13-hosting/revision-notes.md`. Audio was not listened to.

## Lab 14: evaluation rebuilt — 1 December 2026

- **Lab 14** (now 10:34, was 05:12). New order: overview (does it behave correctly today, and tomorrow?) → why evaluate (what changes under an agent; protection, speed, direction) → the options (graders: code checks, model judge, human review; tools, each shown on its documentation page: Agent Framework evaluation / Microsoft.Extensions.AI.Evaluation, ASSERT, Foundry evaluations, Foundry Toolkit for VS Code) → how to start (real failures plus tool-generated scenarios, reviewed; 8-step checklist) → demo 1 ASSERT (complete run only) → demo 2 Foundry evaluation of the hosted agent (`eval.yaml`, rubric, dataset in VS Code on the author's Mac; Foundry Toolkit run; portal: Add run / Compare runs, passing rows, row 6 at 0.66 with clean dimension reasons) → ASSERT vs Foundry → optimization → conclusions → exercise. The ASSERT error run (credential conflict) and every failed or errored Foundry row are removed; nothing from a failed run is shown. New raw recordings `production-batch/assets/lab14-foundry-{vscode,portal,row6}.mp4` with masks in `privacy-redactions.d/unit-14-evaluation.json`; documentation stills in `production-batch/assets/clarity/docs-*.png` (provenance `lab14-docs-provenance.json`). Details in `unit-14-evaluation/revision-notes.md`. Audio was not listened to.

## Labs 16 and 17 removed; the summary is now Lab 16 — 1 December 2026

- Routines (old Lab 16) and Insights (old Lab 17) left the course: neither showed its feature working. Their folders, caption terms and privacy drop-in are kept locally under `.build/removed-20261201/`; the demo's routine manifest, script, runbook and Insights reader stay in the repository. None of their caption terms was used by another lesson ("Lab eleven" is also in Lab 11's file).
- The closing chapter moved from `unit-18-summary` to `unit-16-summary` (scene ids `lab16-*`, export `agentic-csharp-lab-16-rough-cut.mp4`; voices reused, only scene 08 re-voiced). Its privacy drop-in is now `privacy-redactions.d/unit-16.json`.
- Summary scene 08 rewritten: no mention of Routines, Insights or "an evaluation error"; it now shows the rebuilt Lab 14 (ASSERT pass/fail table, then the Foundry 0.66 rubric card) from a frozen copy in `.build/lab14-v2-20261201/`. The measure card's first line is now "Code checks first, a judge for the rest". Both new excerpt windows were checked at 1 fps.
- Course order unchanged (13 Hosting, 14 Evaluation, 15 Durable recovery, 16 Summary). Index, storyboard, book alignment and hashes updated.

## Mid-phrase pauses fixed course-wide — 2 December 2026

The synthetic voice sometimes paused inside a name or phrase ("Microsoft ‖ Learn"). `find_pauses.py --names-only` lists every such pause from the word timings (a gap at a point where the script has no punctuation, inside a known name or right after a linking word). The author's review of Lab 15 confirmed the rule: a split term is wrong, a breath between clauses is fine. Eleven sentences were reworded (Unit 00 and Labs 01, 02, 03 ×2, 06, 09, 12 ×2, 13, 14, 15), plus `AsAIAgent`, which split after the first re-voice. Two names are hyphenated for the voice only (`Lights-On-Reported-by-a-Client`, `As-AI-Agent`), with caption terms restoring the written form. Only the changed scenes were re-voiced; anchored highlights were moved with their words. After the fix the scan finds no split term in any video; media validation passes for all 17.
