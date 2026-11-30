# Lab 12 — revision notes (27 November 2026)

New export: `output/agentic-csharp-lab-12-rough-cut.mp4`, 05:49. Old export and timeline: `../.build/pre-fix-backup-20261127/unit-12-a2a/output/`. Source times below are seconds in the raw recording.

## Findings and changes

| Finding (old export time) | Change |
|---|---|
| Prepare sequence backwards (00:59–01:04) | Recorded order: Director with stage "Multi-Agent" (238) → A2A Delegation chip (243.6) → two-change review (244.4) → Confirm (251.0) → update line (252.0) → Command Center with amber marker (254) → Walkthrough (261.4). |
| Private fixture revealed before the question that tests it, then again (02:07–03:05) | The separate "clarity-projection" chapter is removed. Scene 04 order: second question pressed (369.6) → the task text zoomed → the refusal zoomed, with the three "Not available to that agent" bullets boxed → only then "Show work orders in full" pressed in Director (435.2) → the fixture, once. |
| Letterboxed fixture chapter, highlight slicing the heading, browser find-highlight visible (02:07–02:30) | The fixture is one real frame (source 436.4 s) cropped 16:9 from below the find bar and the highlighted words; boxes surround the technician/badge/cost rows and the call-out rate and note rows. |
| No "synthetic" label on the fixture | Yellow label on the frame: "Synthetic demo data · presenter view, not the agent tool result" (`assets/fixture-labelled.png`, made by `build-cards.py`). |
| Peer block held ~28 s without zoom (01:15–01:43) | Zoomed 2.7× and read field by field with boxes: agent, provider, advertised skill, the peer's skill description, transport, task sent; then the peer's own reply and the "No tool was invoked (1 local composer round trip)" line. |
| `GetShareableDetails` got ~8 s (03:19–03:27) | About 22 s: the signature is boxed, then the selected fields are boxed while they are listed, followed by the saved shareable JSON. |
| Caller header mentioned but not on screen (03:33–03:38) | Reworded to "The lab's curl command for it also sends a caller-name header. That header is a local teaching stand-in…". |
| A2A packages prerelease; on-screen comment hard-codes binding/version details (03:06–03:18) | Narration: "The A2A packages were prerelease when this was recorded, so treat the binding names and versions in this comment as a snapshot." The comment block is boxed while this is said. |
| Title / end card | Title card 3.5 s, then a card contrasting the Lab 11 specialist with the Lab 12 peer. End card 33 s with the three spoken questions. |
| Hub check | Saved Hub JSON zoomed; manualOverride, last command, revision 5 and isAnomalous boxed as read. |

## Not fixed, limits, pickups

- Fixture pseudo-names and costs remain visible by the owner's decision; they are now labelled synthetic.
- The first-question answer on screen is paraphrased, not quoted.
- No pickup needed.

## How this was verified

- After each render the whole export was decoded at 15 fps, every frame that differs from the previous kept frame was laid out on contact sheets (export seconds on each tile), and all sheets were read: picture against narration, zooms, highlight boxes, and privacy (browser chrome, account controls, paths, host names). Edited moments were re-checked at larger size by extracting the frame 1.6 s after the spoken phrase that anchors it.
- The last re-render only moved or shortened highlight boxes; it was swept again with coarser sheets.
- Audio was not listened to. Nothing here is a claim about how the voice sounds.
- All raw ranges used were looked at before use (15 fps around clicks, 5 fps elsewhere). No new mask or cut was needed for this unit. Crops exclude the browser/IDE title bar and status bar; full-frame shots are the app in full screen with no browser chrome.

## Editing notes

- `shots.json` and `teaching-edits.json` were rewritten; every shot uses `narration_anchor`, every highlight is a `phrase_markers` entry, and the old `*-words.base.json` files were deleted, so `seconds` and `hold` are literal.
- Cards are built by `build-cards.py` in this folder (Pillow, course background). Cards that show evidence values read them from `production-batch/evidence/*.json` and assert on them.
- Caption spellings: `production-batch/caption-terms.d/unit-12-a2a.json`.
- The clean Playwright pickups in `production-batch/assets/pickups-v2/` were not used: the original take contains the real select, review, confirm and result frames, and mixing takes would have shown different clock times and revisions.

## Round 2 (after independent review)

- **Card family:** title, Exercise and Investigate cards now come from the shared generator `unit-03-sessions/build-cards.py` with this unit's new `cards.json` (same fonts, sizes, colours and positions as Labs 03-07, 14, 15). The title card ("Lab NN" + subtitle) is held about 7-8 s. The single combined end card is replaced by two cards: Exercise, then Investigate when the questions are spoken. This unit's own `build-cards.py` now only builds the concept and evidence cards, restyled to the same header (cyan breadcrumb at 38, title at 64, gold takeaway line).
- **Stage-line box:** moved right so it no longer clips the word before "Stage:".
- **Boxes striking text (01:58.9, 02:02.9):** provider, skill, description and transport boxes re-measured to clear the text.
- **Fixture rows:** after the whole presenter view (kept for context), a second card `assets/fixture-rows.png` shows the WO-8732 rows at about twice the size (real pixels from the same frame, labelled synthetic), with boxes on technician/badge/cost and on call-out rate/note. The technician note is one full-width line pair and stays small; the narration only names it.
- **Static relationship card:** three phrase-timed boxes.

Verified by extracting frames at each changed moment after the re-render and by a de-duplicated sweep of the new export; audio not listened to.

## 30 November 2026: why A2A here, and the closing comparison

Requested by the author together with the Lab 11 change (see `../unit-11-specialist/revision-notes.md`). No application recording was made.

| Change | What was done |
|---|---|
| New scene after scene 01 | **Why A2A here?** The comparison table from Lab 11 (`../unit-11-specialist/assets/card-collaboration.png`) with the A2A column marked, then the two cells that explain the choice, then the line that relationship and boundary are separate. |
| New scene before the exercise | **Four ways, and how to choose**: three of the four ran live, the function tool was explained only; the rule for choosing with one column marked per sentence; then, on the across-a-boundary pros and cons card, where the two protocols came from, that they overlap, and that the caller limits the choice; Agent Framework can publish the same agent as an MCP tool or over A2A. |
| Scene 01 | "This lesson uses a different relationship." became "This lesson keeps the delegation and changes the boundary." The old sentence contradicted the new material: both labs are delegation (`docs/prompts/11-a2a-delegation.md`: "this is delegate, not handoff"). For the same reason the card title "Two relationships between agents" became "Two ways to delegate to another agent". |
| Scene 03 | Two framing changes on the same recorded frames. The task that was sent is read from a lower framing, clear of the hold label. The agent-card JSON is shown at source size instead of 75 %, so one block of the card can be boxed without touching its neighbours. |
| Handout | `lab.md` gained "How the agents talk, and why A2A here", the comparison table, pros and cons and "How to choose". |
| Captions | `production-batch/caption-terms.d/unit-12-a2a.json`: `Labs 07 and 11`. |

### MCP and A2A, corrected after the author's review

The first cut described MCP as answered "in one call" and A2A as the choice for long-running or multi-turn work. That is not what separates them (see the Lab 11 notes for the sources read). The closing scene now says:

- the rule: a well-defined capability another service owns, called as a tool, is MCP; a goal handed to an autonomous agent someone else owns, where the other side should appear as an agent, is A2A;
- origins and overlap: MCP started at Anthropic, to connect a model to tools and data; A2A at Google, to connect agents to each other; both are now open projects under the Linux Foundation; they have grown closer and overlap; MCP can also wait for input and run long jobs, so duration alone does not decide;
- the choice comes down to what the other side should look like (a tool or an agent) and what the caller supports. Neither protocol is presented as the winner.

Sources for the origin and governance sentence: the Linux Foundation announcement of the Agent2Agent project ("an open protocol created by Google"), the Linux Foundation announcement of the Agentic AI Foundation (Anthropic donating MCP), and the MCP site ("a Series of LF Projects, LLC"). The request said "each has grown toward the other"; MCP's growth toward long-running and interactive work is documented, the reverse direction was not verified, so the narration says "they have grown closer".

"Why A2A here?" no longer argues from the task being open-ended: "We hand over a goal, not a function call ... The peer is an agent that another domain owns".

### Highlight boxes

Every phrase marker of the lesson was re-measured on a render without boxes (see the Lab 11 notes for the rule and the tools): 51 markers checked, 32 of the 32 older markers changed, and all 19 markers of the two new scenes derived from the card geometry. Blocks of code are boxed between blank lines; lines that run past the frame get an open side; the map marker is boxed with its label (that box crosses map lines and the report arrow, not text). Marker durations were clamped so no box crosses a cut or sits under the next box (10 durations shortened).

Length is 07:53 (was 05:49). The author accepted the length.

"Agent Framework can publish the same agent both ways" rests on `McpServerTool.Create(agent.AsAIFunction())` (Microsoft Learn, *Using MCP Tools*, "Exposing an Agent as an MCP Server"; Microsoft.Agents.AI 1.28.0, ModelContextProtocol 2.4.0) and on this repository's `AddA2AServer` / `MapA2AHttpJson` in `Services/WorkforceAgent.Api/Program.cs`. The demo publishes the Workforce agent over A2A only.

Verified after the final render: every marker cropped from the export with the coordinator's `boxes.py` and looked at; a sweep of the whole export at one frame every two seconds; captions read `MCP` and `A2A`; `validate_media.py` passes. Audio was not listened to. `idcheck.py` flags the L-417 mention in scene 02 (0.40 s pause after it, at a sentence end); that audio was not changed in this revision.
