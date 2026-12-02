# Lab 11 — revision notes (27 November 2026)

New export: `output/agentic-csharp-lab-11-rough-cut.mp4`, 05:05. Old export and timeline: `../.build/pre-fix-backup-20261127/unit-11-specialist/output/`. Source times below are seconds in the raw recording.

## Findings and changes

| Finding (old export time) | Change |
|---|---|
| Privacy: address-bar dropdown at 00:55.67–00:56.47; cosmetic dropdown after it | The whole interval is out of the edit. The prepare chapter now comes from the earlier take in `windows-10b-11.mp4` (263–292), which has the full sequence without typing in the address bar. `windows-11-12.mp4` is used only from 46.4 s on, after the registered cuts (23.5–25.9). Checked on the new export: no dropdown frame. |
| Prepare sequence backwards (00:54–01:06) | Recorded order: Director with stage "Tool Approval" (263) → Multi-Agent chip on the Security Operation card (269) → two-change review (270) → Confirm (285.6) → update line and "Security consult: OFF to start" (286.8) → Command Center with green marker (291). |
| "Select Consult On…" over an event-stream crop with a leftover box (01:45–01:57) | Replaced. The chapter shows the Director ready list (46.4), the switchboard (57.0), then a close-up of the Security Consult tile. |
| "Turn Security Consult on" while OFF stayed selected (01:57–02:02) | The real click exists in the raw take at 60.0–60.5 s and is now shown: "Consult OFF" selected with the label "single agent" (59.0), then "Consult ON" selected and the label "consulting Security" (59.6–60.5, held). Button and label are boxed. Narration states that this ON take was recorded after a restart with the fixture reapplied. |
| Specialist block held 20 s unzoomed (02:11–02:31) | Zoomed 2.1× and each field (tool call RAN, specialist name, verdict, classification, recommendation, withheld note, 4 calls / 4 round trips) is boxed as it is read. |
| "…match the before snapshot" with only the after file (03:31–03:35) | `assets/card-hub.png`, built from `11-fixed-before-hub.json` and `11-fixed-after-hub.json` (revision 3, same scenario receipt, asserted equal), is shown for that sentence. |
| Caller header mentioned but not on screen (03:35–03:40) | Reworded: "One more caution from the lab notes: the Security Hub accepts a local caller header in this demo…". It no longer reads as if the header were on screen. |
| OFF run was described over the wrong picture | Scene 02 shows the OFF question, its answer (zoomed) and its trace summary "3 tool call(s) ran" from the same take as the prepare chapter. |
| Title / end card | Title card 3.5 s, then a plan card (same question twice, then the Hub check) instead of the Context Engineering slide. End card 32 s with the three spoken questions. |

## Not fixed, limits, pickups

- OFF and ON are separate takes (06:08 and 06:21–06:23 on the app clock); narration says so. The Director "Applied" time differs between them (06:08:08 and 06:21:55) and can be seen by a viewer who looks for it.
- The pickup `security-consult-off-to-on.mp4` was not needed.
- Sanitizer narration was tightened to what the code on screen shows (reason code recognised; the recommendation may not contradict the records).

## How this was verified

- After each render the whole export was decoded at 15 fps, every frame that differs from the previous kept frame was laid out on contact sheets (export seconds on each tile), and all sheets were read: picture against narration, zooms, highlight boxes, and privacy (browser chrome, account controls, paths, host names). Edited moments were re-checked at larger size by extracting the frame 1.6 s after the spoken phrase that anchors it.
- The last re-render only moved or shortened highlight boxes; it was swept again with coarser sheets.
- Audio was not listened to. Nothing here is a claim about how the voice sounds.
- All raw ranges used were looked at before use (15 fps around clicks, 5 fps elsewhere). No new mask or cut was needed for this unit. Crops exclude the browser/IDE title bar and status bar; full-frame shots are the app in full screen with no browser chrome.

## Editing notes

- `shots.json` and `teaching-edits.json` were rewritten; every shot uses `narration_anchor`, every highlight is a `phrase_markers` entry, and the old `*-words.base.json` files were deleted, so `seconds` and `hold` are literal.
- Cards are built by `build-cards.py` in this folder (Pillow, course background). Cards that show evidence values read them from `production-batch/evidence/*.json` and assert on them.
- Caption spellings: `production-batch/caption-terms.d/unit-11-specialist.json`.
- The clean Playwright pickups in `production-batch/assets/pickups-v2/` were not used: the original take contains the real select, review, confirm and result frames, and mixing takes would have shown different clock times and revisions.

## Round 2 (after independent review)

- **Card family:** title, Exercise and Investigate cards now come from the shared generator `unit-03-sessions/build-cards.py` with this unit's new `cards.json` (same fonts, sizes, colours and positions as Labs 03-07, 14, 15). The title card ("Lab NN" + subtitle) is held about 7-8 s. The single combined end card is replaced by two cards: Exercise, then Investigate when the questions are spoken. This unit's own `build-cards.py` now only builds the concept and evidence cards, restyled to the same header (cyan breadcrumb at 38, title at 64, gold takeaway line).
- **Stage-line box:** moved right so it no longer clips the word before "Stage:".
- **"Three calls" (01:35):** the shot now shows all three calls and the "3 tool call(s) ran" line together; one box surrounds the three calls, a second the summary line when "No specialist was consulted" is spoken.
- **VERDICT / classification / recommendation boxes:** narrowed to stay inside the frame.
- **Static plan card:** three phrase-timed boxes.

Verified by extracting frames at each changed moment after the re-render and by a de-duplicated sweep of the new export; audio not listened to.

## 30 November 2026: how the two agents talk, four ways to connect agents

Requested by the author: say plainly that the consult travels over MCP; explain when to use an agent as a function tool, a workflow, an MCP tool or A2A, with the reasoning, the options, the pros and cons, and then the demo; show that Agent Framework can publish an agent as an MCP tool. No application recording was made.

| Change | What was done |
|---|---|
| Four concept scenes before the demo (after scene 01, before the prepare sequence) | **How do two agents connect?** (card `card-choices.png`), **Four ways for agents to work together** (`card-collaboration.png`, with the Learn snippet for an agent as a function tool, labelled "Microsoft Learn · not from this repository"), **Pros and cons of each way** (`card-tradeoffs-1.png`, `card-tradeoffs-2.png`), **This lab: delegation over MCP** (`card-path.png`, then the table while the rule for choosing is read). |
| One scene after the code scene (04) | **Agent Framework can publish an agent as an MCP tool**: Microsoft Learn still, section overview then the code with the `McpServerTool.Create(agent.AsAIFunction())` statement and the registration block marked; then `code-tool.png`, a code card of `SecurityMcpTools.cs` built from the repository with line numbers asserted. Narration says the demo does not use the export and why. |
| Scene 03 | The sentence about the transport-timeout correction was deleted. A fourth shot (same frame, lower framing) shows the whole count line when it is read; before, the line was cut by the frame edge and partly covered by the hold label. |
| Shared cards | `card-choices`, `card-collaboration`, `card-tradeoffs-1`, `card-tradeoffs-2` are built here and also shown in Lab 12 (same precedent as Lab 08's `card-approvals`). `assets/card-geometry.json` records every highlight rectangle, computed from the ink of the text it wraps plus 16 px. |
| Learn stills | `production-batch/assets/clarity/learn-agent-function-tool.png` and `learn-agent-mcp-server.png`, captured on 29 November with a private headless Chromium (fresh context, dark scheme, 1920x1080, device scale 2). They show only the public pages. |
| Handout | `lab.md` gained "How the two agents talk", the comparison table, pros and cons and "How to choose". |
| Captions | New spellings in `production-batch/caption-terms.d/unit-11-specialist.json`: `AsAIFunction`, `McpServerTool.Create`, `SecurityMcpTools`, `SecurityLightingAssessment`, `Lab 07`. |

### MCP and A2A, corrected after the author's review

The first cut said that an MCP tool is "one call, one result, not for long-running or multi-turn work". That was wrong for the current protocol. Read before rewording: the MCP changelog for revision 2026-07-28 (Multi Round-Trip Requests are core; Tasks moved to the official extension `io.modelcontextprotocol/tasks`), the Tasks overview (a task handle, `tasks/get`, `tasks/update`; "requires explicit opt-in from both client and server"), the C# SDK page (`ModelContextProtocol.Extensions.Tasks`), and the A2A specification 1.0 (task states, multi-turn through context and task identifiers, streaming as a capability declared in the agent card, artifacts as task output, the agent card).

- The table, the second pros-and-cons card, the narration and the handout no longer say that MCP is short or single-shot. They say what differs: with MCP the other side appears as a tool; with A2A it appears as an agent.
- Tasks and MRTR are mentioned briefly and not as a reason to choose; the narration and the card say that the Tasks extension is not shown in this course.
- A2A: "task lifecycle and multi-turn conversation are in the core protocol; streaming is a capability that the card declares". The request suggested "streaming ... core"; the specification makes streaming optional (`AgentCard.capabilities.streaming`), so the lesson says that.
- "Why MCP here" is unchanged (narrow question, typed sanitized verdict, reuse by any MCP caller); the handout adds that this is about shape, not about how long an MCP call may run.

### Highlight boxes

The author found boxes that cut through the text they should wrap. Every phrase marker of the lesson was re-measured on a render without boxes (scratch tools `clean_render.py`, `ring.py`, `refit.py`): 75 markers checked, 37 of the 37 older markers changed, and all 38 markers of the new scenes re-derived from the card geometry.

- Rule applied: a box wraps whole lines or a whole element; the 4 px border and at least 8 px inside it hold no glyph, on every frame the box is shown.
- Code is recorded at 75 % of source size, where neighbouring lines are about 11 px apart; a single line cannot be boxed with that padding. Boxes on code therefore wrap the block between blank lines (for example the comment and the statement it explains, or `try` to the end of `catch`).
- A code line or block that runs past the edge of the frame gets an open side: the rectangle continues past the frame, so no border is drawn through the cut-off text.
- Buttons and the map marker are boxed as whole elements (the marker together with its label). The two map-marker boxes cross map lines, not text.
- Marker durations were clamped in every scene so that no box stays on screen across a cut or under the next box (13 durations shortened).

Deviations from the request, and why:

- The Learn address given in the request (`.../tutorials/agents/agent-as-mcp-tool`) now redirects to "Hosted MCP Tools", which does not show the export. The content is on **Using MCP Tools** (`agent-framework/agents/tools/local-mcp-tools`, C#), section "Exposing an Agent as an MCP Server"; the function-tool snippet is on **Tools Overview** (`agent-framework/agents/tools/`), section "Using an Agent as a Function Tool". The Learn page "Self-host agents as MCP tools" currently says that hosting support in .NET is coming soon; the lesson shows only the documented manual path.
- Learn says the agent's name and description "become the MCP server metadata"; the narration uses that wording.
- The pros and cons are two cards (inside your own runtime; across a boundary), not one, so the text stays at 34 px. The comparison table is one card with 30 px cells, the size of the Lab 08 approvals card.
- Length is 09:26 (was 05:05). The author accepted the length.

API names checked: `AIAgentExtensions.AsAIFunction` (Microsoft.Agents.AI 1.28.0 XML documentation: a query string in, the agent's response as a string out; name and description default to the agent's), `McpServerTool.Create(AIFunction, ...)` and `WithTools(IEnumerable<McpServerTool>)` (ModelContextProtocol 2.4.0), and the Learn pages above. No file in the repository calls `AsAIFunction`; `build-cards.py` asserts that for `SecurityMcpTools.cs`.

Verified after the final render: every marker cropped from the export with the coordinator's `boxes.py` and looked at; a sweep of the whole export at one frame every two seconds; captions read `MCP`, `A2A`, `AsAIFunction`, `McpServerTool.Create`; `validate_media.py` passes. Audio was not listened to.

## Why the Security tool is hand-written — 30 November 2026

The author asked why Lab 11 hand-writes the Security Agent's MCP tool instead of using `McpServerTool.Create(agent.AsAIFunction())`. The hand-written tool stays (it is the right design for a security boundary), but the code now uses two framework features: `RunAsync<SecurityClassification>` (Agent Framework structured output; `SecurityClassification.TryRead` fails closed) and `UseStructuredContent = true` on `[McpServerTool]` (commits `0cb830e`, `91702be`, `3ba506a`). The lesson was updated to match.

| Change | What was done |
|---|---|
| Code walk (scenes 04 and 05) | The old frames of `windows-11-12.mp4` (154–185 s) showed `RunAsync`/`response.Text`/`Sanitize(area, response.Text, …)` and `Sanitize(string area, string? answer, …)` with `ExtractCode`. Re-recorded in one session on `3ba506a`: `production-batch/assets/lab11-v2-editor.mp4` (+ `-log.json`), VS Code for the Web served locally into a clean Playwright Chromium (dark theme, 1920x1080 at device scale 2, injected cursor, status bar and banner asserted hidden, editor font 22 px with 44 px line pitch so single lines can be boxed). Four holds in the old reading order: `SecurityConsultCapability.cs` 22–43 (source 4.0 s), agent creation 67–88 (19.0 s), session / `RunAsync<SecurityClassification>` / `TryRead` / `Sanitize` 88–110 (37.0 s), `Sanitize` 168–190 (64.5 s). `SecurityConsultCapability.cs` did not change but was re-recorded so scene 04 keeps one editor look. The Hub JSON shots (200–201 s) and `card-hub.png` are unchanged. |
| Highlights of 04 and 05 | Measured from the recording: DOM line boxes (logged during the take, aligned to the drawn line numbers) and the ink of the hold frames, +14 px; each box clears the ink of the neighbouring lines by 9–10 px. 04: line 24, 28–29, 39–42, 70, 72–79, 95, 96–100, 102–108. 05: 176–181, 183, 185–190 (new box for the recommendation comment). |
| Export scene | Learn overview → Learn code (create, then registration) → new `card-export-options.png` ("Publishing an agent over MCP: the options"; rows 1, 2, 3, 4, 3, 5 marked as read; our row in gold) → `code-tool.png` (class, line 29 area, line 37 call, line 28 method, line 26 attribute, footer). |
| Cards | `build-cards.py` finds every quoted line by text (`find()`, exactly one match, asserted). `code-tool.png` wraps line 26 after `Destructive = false,` onto an unnumbered continuation line with `UseStructuredContent = true` in gold, boxed as one element; footer "One area name in. A typed, structured result out, checked against the records." `card-export-options.png` is new; row boxes are asserted clear of neighbouring rows and rules sit midway between rows. All shared cards (`card-choices`, `card-collaboration`, `card-tradeoffs-*`, `card-path`, the Learn still) rebuilt byte-identical. |
| Narration (approved by the author) | 04: "The agent returns a typed classification, through the framework's structured output, and the service checks it before anything crosses." 05: "The agent's reason code is kept only when the records support it." Export: the approved draft (options, the security-boundary reason, the rule). `Run Async of T` is not spoken: ffmpeg's SRT→mov_text conversion and WebVTT both drop `<T>`, so no narration needs angle brackets in captions. |
| Handout and evidence | `lab.md` (baseline note, structured output and structured content, the options table and the rule, source list), `storyboard.md`, `shooting-script.md`, `execution-evidence.md`. |
| Privacy | New `production-batch/privacy-redactions.d/unit-11-specialist.json` registers the new take; all 84 distinct frames were looked at. Only repository code, file names and the window title; for about 1 s (source 14.6–15.6 s, not used) a tab tooltip shows the repository path `C:\Dev\CaesariaAgenticArchitectureDemo\…` with no user or machine name. No mask or cut. |

Lab 12: it uses `windows-11-12.mp4` only at 238–537 s (no overlap with 154–205 s); its code frames show `WorkforceDelegation`, `WorkforceHubService`, `FoundryOperationsAgent` and JSON evidence, none touched by the three commits. Lab 12 was not changed.

Verified after the final render (10:09): box scan 85 boxes, 0 cross, 0 tight (a first render had 3 "tight" bottoms in the sanitizer view because the DOM was logged before smooth scrolling settled; fixed by aligning to the drawn line numbers); every crop of the 26 boxes of 04, export and 05 looked at; a frame at every shot start of those scenes; a 2-second sweep of the whole export; captions read `McpServerTool.Create`, `AsAIFunction`, `SecurityLightingAssessment`, `MCP`; `idcheck`: 1 mention, 0 flagged; transcription of the re-voiced clips matches the script apart from spelling and number forms (ratios 0.89–0.97); `validate_media.py` passes for all 19 units. Audio was not listened to.
