# Lab 11 execution and edit evidence

Code baseline: `843e0d0 OFF / 59017d7 ON`; the code walk (scenes 04 and 05) was re-recorded on `3ba506a`, after `SecurityAssessmentAgent` moved to `RunAsync<SecurityClassification>` and the tool to MCP structured content. Actual Windows capture; synthetic review narration. Source recording(s), retained locally under `../production-batch/assets/`: `windows-10b-11.mp4`, `windows-11-12.mp4` and `lab11-v2-editor.mp4` (with `lab11-v2-editor-log.json`).

OFF/ON consultation; old HTTP-budget defect fixed and new live invocation recorded.

The [companion lab](lab.md) records checkpoints, correlations where applicable, exact code, recovery and reset. [shots.json](shots.json) maps each scene to real source footage. The local `output/timeline.json` and `output/timed-shooting-script.md` contain final edit ranges; captions are both sidecar SRT/VTT and embedded in the MP4. Paused frames are labeled. Cuts remove wait/navigation time; separate failed/successful invocations are not presented as one success.

Raw local service snapshots and correlation logs are retained under `../production-batch/evidence/` and ignored by git. The evaluation report is under `evaluation/assert_demo/artifacts/20261125T044722Z-5fd3b0/`; durable original/terminal evidence is `15-durable-rehearsal.json` and `15-hub-after.json`. These are local evidence locations, not publicly published fixtures.

Automated media verification checks decoding, 1080p video/audio/subtitle streams, caption bounds and chapter/timeline alignment. Visual contact-sheet review checks scene content and shot boundaries. These checks do not replace Alon's full pedagogical and audio review. See [batch review notes](../review-index.md).
