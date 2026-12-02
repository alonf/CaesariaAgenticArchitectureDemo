# Lab 07 — revision notes (27 November 2026)

New export: `output/agentic-csharp-lab-07-rough-cut.mp4`, 04:26 (was 04:24). Times below are in the new export.

## What changed

| Finding (old time) | Change | Verified |
|---|---|---|
| No lesson title | Title card `assets/title.png` for the first 9 s. | Frame 00:03.6. |
| Prepare runs backwards (00:40–01:03); Director shot dominated by the Lab 15 panel (01:12–01:14) | Scene 01 ends on the Director before MCP Tools is selected (stage: Skills). Prepare is one pass: MCP Tools chip (boxed) → click, chip shows "Awaiting confirmation" → dialog close-up with Confirm → Confirm → ready banner (boxed) → Command Center. No wide Director shot of the durable-recovery panel remains. | Frames 00:37.7, 00:41.3, 00:49.9, 00:57, 00:59.5; sheets 00:34–00:58. |
| Tool Source insert letterboxed (~43 % black) for 22 s with unrelated durable-recovery text; the Local→MCP switch replayed after its result (01:32–01:54) | The separate insert chapter is removed. The switch is shown once, in order, inside scene 02: local answer and trace (close-up) → "Now go back to Director and switch Tool Source from Local function to MCP remote" over `assets/tool-source-inset.mp4` → ask again → MCP REMOTE badge (boxed) → "discovered at runtime from the Energy Hub's MCP server" (boxed). The inset is a full 16:9 picture: the Tool Source panel sharp, the rest of the same recorded frame blurred and darkened so no other text is legible. It is registered in `production-batch/privacy-redactions.d/unit-07-mcp.json`. | Frames 01:11, 01:12.6, 01:14.7, 01:21, 01:25.7; sheets 01:09–01:28. |
| Transport and correlation-header lines 48–57 narrated but never on screen (02:03–02:30) | Lines 48–51 are in the recording at the very bottom of the first code view; the view is now framed and held (no freeze label) so `CreateClient("energyhub-mcp")` and `DefaultRequestHeaders.Add(CorrelationHeaderNames.XCorrelationId, correlationId)` are readable and boxed. Narration changed to what is visible: "the code creates a named HTTP client and adds the correlation identifier header" (the `HttpClientTransport` line 52 was never recorded). The second view boxes `McpClient.CreateAsync`/`ListToolsAsync`, the adoption line and the Interactive Input window in turn. | Frames 01:41–01:45, 01:53, 01:59. |
| Busiest frame; three stale red watch errors (02:39–03:08) | The debugger is shown as separate close-ups that leave the Watch panel out: the editor with the breakpoint line boxed; the Locals panel alone with `assetId = "L-417"` boxed; the editor with the `[McpServerTool(… ReadOnly = true, Destructive = false, Idempotent = true …)]` attribute boxed; the step to `GetState`; the Debug Console with the printed twin. The red watch entries are no longer on screen, so no explanation is needed. | Frames 02:27, 02:29.8, 02:38.4, 02:44.3, 02:50; sheets 02:25–03:02. |
| Twin values hard to read; `StateRevision = 0` explained only in `lab.md` (02:57–03:08) | Debug Console at 2.5×; `ReportedIsOn`, `ExpectedScheduledState`, `ManualOverride` boxed as each is named (narration now says "expected scheduled state", the property on screen). New closing sentence: "The state revision of zero belongs to this private in-memory object; compare published revisions through the Hub's public interface", with `StateRevision` boxed. | Frames 02:47.7, 02:49, 02:51.5, 02:56–03:00. |
| Timeout asserted; only a small generic error line on screen (03:09–03:20) | The failure message "The Operations Agent request could not be completed." is shown at 3× and boxed while the narration says "the Command Center reports that the request could not be completed". The narration already ties the timeout to "this take"; no duration is quoted. The successful separate retry is also a close-up with the MCP REMOTE trace boxed. | Frames 03:17.6, 03:27. |
| End card static 38 s | Narration lightly reworded; Exercise card (21 s) then Investigate card (17 s) with the three spoken questions. | Frames 03:58.7, 04:21. |

## Files

`shots.json`, `teaching-edits.json` rewritten (narration revisions for scenes 02–06; the `lab07-clarity-source` insert removed); `cards.json`; `assets/title.png`, `exercise.png`, `questions.png`; `assets/tool-source-inset.mp4`; drop-in `production-batch/privacy-redactions.d/unit-07-mcp.json`. `assets/*-words.base.json` and the audio of the removed insert were deleted.

## Privacy

Every distinct frame of the export was viewed (five contact sheets) after the main re-edit: demo applications, repository code, debugger panels with demo values only, cards. Two later touch-ups changed one marker duration and moved one Director shot start by 0.5 s inside the same already-viewed range; the frames around both were checked again.

## Not fixed

- Arming the `MCP_SERVER` checkbox is not visible as its own action: in the recording the tick appears together with "Attaching…". The narration says "arm MCP server… and attach VS Code there" over that one moment.
- `F11` into `GetState` is a fast step (about 1 s) followed directly by the console view.
- The Director detach shot (03:21) is the full windowed page; the "Detaching…" button is small.
- The local trace also shows a "Procedure" card from the Skills stage below it; it is outside the close-ups.
- "Paused for explanation" label on frozen frames comes from the shared renderer.

## Pickups (optional)

- `StreetlightToolsCapability.cs` lines 48–58 mid-screen (client, correlation header, `HttpClientTransport`), hold 8 s.
- Director: tick `MCP_SERVER` on the Energy Hub row, pause 2 s, then click Attach VS Code.
- The correlated log line of the timed-out request (Debug Console or Aspire structured logs) to show the timeout itself rather than the generic message.

## Polish round (reviewer notes on the new export)

- 03:04.9–03:05.2 flash of the tab strip and URL bar: the failure shot now starts one second later in the source, after the window is full screen. Verified on frames 03:04.9, 03:05.2, 03:07.
- 03:21.6 Director detach shot: looking at the raw frames again showed that the earlier shot ended before the click; the real click is at 359.1 s. The shot is now a 2× crop of the Energy Hub row (no browser chrome) showing "Detach VS Code" change to "Detaching…", held 4.4 s. Narration changed to "We detach through Director; the button on the Energy Hub row changes to Detaching. Then we make a separate read request." The row returning to "Attach VS Code" was not recorded. Verified on frames 03:20.9, 03:21.6, 03:23.5. New duration 04:28.
