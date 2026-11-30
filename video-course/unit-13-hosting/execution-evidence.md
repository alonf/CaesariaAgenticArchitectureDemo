# Lab 13 execution and edit evidence

Re-recorded and re-cut on 2026-11-27 (two takes; the dark-theme take is the one shown). Code baseline `4e5a6d3` (the running services were started from the existing build with `--no-build`). Synthetic narration.

## What was actually done

| Step | Result |
|---|---|
| Demo Director: select 13 Hosting → Confirm | Banner "Stage set to Hosting. Hosting is ready to present." |
| Command Center, LOCAL: work-records question | Real local model call; WO-8732 and WO-8732/NOTE-1 from simulated work knowledge; `search_work_knowledge`, 1 tool call / 2 round trips; correlation `359b6c820e6c` |
| Director: Agent Habitat → FOUNDRY HOSTED | Selection and label changed |
| Command Center, FOUNDRY HOSTED: same question | Completed in about 15 s; answer: cannot answer from the available tools, no Work IQ / maintenance-record search tool available; response prefix `caresp_0dd4f` |
| `GET {project}/agents/caesarea-operations` (Azure CLI token) | hosted, version 13, active, `responses 2.0.0`, 1 CPU / 2Gi, `WORKIQ_TOOLBOX=caesarea-workiq` |
| Toolbox MCP `initialize` / `tools/list` as the signed-in caller | initialize OK; tools/list error −32007: connection resolution failed, HTTP 403 Forbidden |
| Direct `POST …/protocols/openai/responses` | completed; `load_skill`, `get_streetlight_state`; cloud Hub: L-417 off, no override, not anomalous; 3,044 tokens |
| Director: habitat back to LOCAL | Done and shown |

Not done, deliberately: no consent or permission was granted, no deployment or configuration was changed, no cloud object was created. **No Work IQ retrieval occurred and none is claimed.**

## Sources

- `../production-batch/assets/windows-13-hosting-v2.mp4` — new take, Playwright Chromium with a fresh context (no profile, history or address bar), 1920×1080, 30 fps, 171 s, dark color scheme (the take was repeated in dark on 27 Nov to match the other lessons; the first, light take is kept in `../production-batch/assets/superseded-light-20261127/`). Action log and 3840×2160 stills of the same page states: `../production-batch/assets/hosting-v2-stills/` (git-ignored).
- `evidence/` — masked text of the real platform output and of both Command Center answers.
- Raw, unmasked output: `../production-batch/evidence/live-20261127/13-*` (git-ignored; contains tenant identifiers).
- Zoomed stills (`assets/z-*.png`) are crops of the 3840×2160 screenshots taken during the take; yellow frames are editorial. Terminal-style cards (`assets/cli-*.png`) typeset the masked real output; code cards show real lines of `Services/OperationsAgent.Hosted/Program.cs`. Rebuild with `python build-cards.py` and `python build-shots.py`.

The old take `windows-13-hosting.mp4` is no longer used by this lesson (Lab 16 no longer uses it either).

## Known gaps in the application text (not changed here)

The Hosting stage notes in Demo Director and the agent subtitle "Work IQ asks as you" still describe the fully configured path. The narration says so explicitly. See `revision-notes.md`.

Automated media verification checks decoding, streams, caption bounds and chapter alignment; an every-distinct-frame pass of the new export was reviewed for privacy. These do not replace the author's own pedagogical and audio review.

The platform cards (agent record, toolbox listing, direct call) are labelled "Abridged real output": they show selected fields and shortened request lines, not a full terminal transcript. The direct call was made earlier the same day than the take shown.
