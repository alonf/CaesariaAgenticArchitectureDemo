# Lab 15 execution and edit evidence

## Take v3 (2 December 2026)

Beat 15 is now a real Director beat: its chip opens "Prepare: Durable recovery" with the planned changes (start the emulators and the local Functions worker, set the stage to Workflow if lower, apply Lights On Reported by a Client) and waits for Confirm; while it is played the chip is lit and Now playing reads "Durable recovery (stage Workflow)". The panel's separate Prepare foundation button was removed (`Apps/DemoControl.Web/Components/Pages/Home.razor`, `RecoveryPanel.razor`).

Take v3 recorded the whole durable rehearsal in one session after that change: `../production-batch/assets/windows-15-durable-v3.mp4` (Playwright Chromium, fresh context, 1920×1080, dark, 217 s; action log, 3840×2160 stills, rail text and the Hub JSON in `../production-batch/assets/durable-v3-stills/`, git-ignored). Observed: foundation ready 19 s after Confirm; the durable agent's review AwaitingApproval (Hub revision 3, deadline 00:54:31) 19 s after the request; worker killed and restarted (owned launcher 103896 → 183044); continuation answered without an operation ID, original review confirmed unchanged; approval queued 00:51:02, completed 00:51:04 with command executed yes and resolved yes; Hub light off, override off, revision 4, receipt `Succeeded` with the operation's correlation. The code views in scenes 05–06 still come from `windows-15b-durable.mp4` (the code is unchanged).

---

## Take of 25 November 2026, kept for reference

Code baseline: `4e5a6d3`. Actual Windows capture; synthetic review narration. Source recording(s), retained locally under `../production-batch/assets/`: `windows-15b-durable.mp4`.

Actual worker kill/restart, same session/review, approval and Hub receipt.

The [companion lab](lab.md) records checkpoints, correlations where applicable, exact code, recovery and reset. [shots.json](shots.json) maps each scene to real source footage. The local `output/timeline.json` and `output/timed-shooting-script.md` contain final edit ranges; captions are both sidecar SRT/VTT and embedded in the MP4. Paused frames are labeled. Cuts remove wait/navigation time; separate failed/successful invocations are not presented as one success.

Raw local service snapshots and correlation logs are retained under `../production-batch/evidence/` and ignored by git. The evaluation report is under `evaluation/assert_demo/artifacts/20261125T044722Z-5fd3b0/`; durable original/terminal evidence is `15-durable-rehearsal.json` and `15-hub-after.json`. These are local evidence locations, not publicly published fixtures.

Automated media verification checks decoding, 1080p video/audio/subtitle streams, caption bounds and chapter/timeline alignment. Visual contact-sheet review checks scene content and shot boundaries. These checks do not replace Alon's full pedagogical and audio review. See [batch review notes](../review-index.md).
