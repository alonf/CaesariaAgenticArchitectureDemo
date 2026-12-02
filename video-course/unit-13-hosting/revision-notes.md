# Lab 13 revision notes (2026-11-27)

New export: `output/agentic-csharp-lab-13-rough-cut.mp4`, 5:12 (was 4:22). Re-recorded and rebuilt from scratch. Previous export: `../.build/pre-fix-backup-20261127/unit-13-hosting/`.

## Findings and what changed

| Finding (old time) | Change | Verified |
|---|---|---|
| Re-record: lesson built around three on-screen claims of Work IQ / Microsoft 365 provenance (00:17–03:01) | Fresh take on the fixed build (`4e5a6d3`). The answer footer now reads "…this habitat label does not establish retrieval or a repair". Narration describes exactly what the run returned | Frames 02:35–03:01 of the new export: hosted answer and footer zoomed and legible |
| Generic 17 s architecture slide with "Caesaria Agent", "Streetlight #4821" (00:00–00:17) | Removed. Replaced by a Lab 13 title card and a specific local-versus-hosted comparison card | Frames 00:00, 00:10 |
| No lab title at start | Title card in the first 10 s; "Lab 13" spoken first | Frame 00:00, caption 1 |
| "habitat", "toolbox", "Work IQ" undefined | Defined once in scene 01, on the card and in narration | Frame 00:10 |
| No "preview" statement | Spoken in scene 01 and on both opening cards | Captions |
| Prepare sequence jumbled, Confirm never legible, flashes of another stage and browser chrome (00:55–01:05) | One linear take: stage still Deterministic → click beat 13 → dialog (zoomed still) → Confirm click → banner → stage notes | Frames 00:45–01:11 in order; no browser chrome exists in the capture |
| FOUNDRY HOSTED shown selected before the action, selection not shown (01:39–02:00) | Card with LOCAL selected → click → selection moves, label changes | Frames 02:04–02:10 |
| Answer and trace too small | Zoomed stills from 3840×2160 screenshots of the same page states | Frames 01:35–01:48, 02:35–03:01 |
| "The following recorded answer and error" — no error shown (01:50) | Sentence removed | Script |
| Thin: no deployment, identity or trace evidence | Scene 06: real agent record (version, status, protocol, size, toolbox setting), real toolbox `tools/list` failure for the signed-in caller, real direct call with its tool-call trace and the cloud Hub state. Masked | Frames 03:08–04:00 |
| Truncated response id zoomed for 30 s | Shown for 8 s inside the footer still (`caresp_08069`, five characters) | Frame 02:52 |
| Code comment "Requires Foundry.Hosting 1.20" will date | Narration: "describes this repository today; check the current release" | Script scene 07 |
| 41 s end card without the questions | 25 s card carrying the five spoken questions | Frame 04:47 |
| Lesson did not show the return to LOCAL | Shown at the end of scene 06 | Frames 04:05–04:08 |

Whole-export privacy pass: 70 distinct frames (frame-difference dedupe), all looked at. Only the two localhost demo pages, cards and masked output appear. `validate_media.py`: passed.

## Honest limits of this cut

- **Work IQ did not retrieve anything.** The hosted answer said no such tool was exposed; the toolbox's tool listing for this caller fails with "Connection resolution failed … Forbidden". The cause was not investigated further, and no consent or permission was granted. No consent prompt appeared in the Command Center.
- The Command Center hosted answer in this take did not include Hub state. The cloud Hub values on screen come from a separate direct call made about eight hours earlier the same day; the card is labelled as a direct call. The narration does not say they are the same invocation.
- Application text that still describes the fully configured path (not edited; outside this unit): the Director Hosting stage description and step 3 ("cites the OneDrive work order - source of record: Microsoft 365"), its closing line, and the agent subtitle "Work IQ asks as you". They are visible for a few seconds at small size (01:06–01:20, 02:25). The narration at 01:12 says the notes are the plan, not evidence. **Suggested code follow-up:** make `StageCatalog.cs` lines 73, 235 and 243 and `Home.razor:409` conditional. Note that `StageCatalog.cs` currently has an uncommitted change in the working tree that is not in the running build.
- "Paused for explanation" is drawn by the shared renderer on the three video holds (about 1–2 s each).

## Pickups still needed (owner)

1. A hosted run with Work IQ authorized: the consent prompt in the Command Center, then the answer citing the OneDrive work order. Needs the owner's interactive consent and a working `caesarea-workiq` connection.
2. Foundry portal: the agent's versions page and a trace of one run.
3. An independent read of the cloud Energy Hub (not through the agent).

## Files

`shooting-script.md`, `build-cards.py`, `build-shots.py` (writes `shots.json` and an empty `teaching-edits.json`), `live_cards.py` (card helpers, also used by Labs 16 and 17), `evidence/`, `lab.md`, `execution-evidence.md`, `storyboard.md`. Drop-ins: `production-batch/privacy-redactions.d/unit-13-hosting.json`, `production-batch/caption-terms.d/unit-13-hosting.json`.

---

# Review round (27 November 2026, afternoon)

New export 5:43 (was 5:12). Changes requested by the independent review:

| Finding | Change |
|---|---|
| Light theme, unlike every other lesson | Whole take repeated with `color_scheme='dark'` in the same linear sequence; the Command Center renders dark. All video shots and zoomed stills come from the new take. The light take is kept in `production-batch/assets/superseded-light-20261127/`. New real values: local correlation `359b6c820e6c`; hosted response `caresp_0dd4f`, about 15 s; hosted wording "I can't answer that from the available tools in this session" (narration follows it) |
| Card family | Title card is now "Lab 13" + subtitle (5.5 s) from the shared `unit-03-sessions/build-cards.py` with `cards.json`; the end is two cards, Exercise then Investigate, with the four spoken questions. Text and code cards use the course background, the cyan kicker line and yellow outline boxes (`live_cards.py`) |
| Static comparison card 00:10–00:43 | Five states of the card: columns, then each definition appears and is boxed when spoken, then the preview line |
| "Real output" cards look like a live terminal | Kicker now reads "Abridged real output · 27 Nov 2026 · identifiers masked", and the narration says "These cards show abridged real output" |
| "so the model never sees Work IQ" stated as fact | Now: "For this caller the toolbox listed no tools. That matches the agent's answer: no such tool was available to it." |
| Director stage notes legible at 01:11–01:21 | The still is boxed on the planned-outcome sentence and carries the on-screen label "Stage notes describe the plan · not observed in this run"; narration says the same. In the dark take the step that mentions "source of record: Microsoft 365" is cut off by the bottom of the window |
| Subtitle "Work IQ asks as you" at 02:25 | Boxed with the label "Subtitle states the design intent · not observed in this run"; one narration sentence added |

Verification and the every-frame count are in the coordinator report for this round. The hosted answer still shows no Work IQ retrieval; that has not changed.

# Hosting options and durability (30 November 2026)

New export 8:09 (was 5:42). Brief: `.build/hosting-durability-lessons-brief.md`. The lesson paired "durable" only with Azure Functions and never compared hosts.

| Change | Detail |
|---|---|
| New scene `lab13-hosting-options` (0:47–2:32) "Where can an agent run?" | Four-host comparison card (`card-hosting.png`, layout and helpers of the Lab 11 "Four ways" card): own process or container, Foundry hosted agent, Foundry hosted agent on your AKS, Azure Functions; one column or cell boxed as it is read. The Microsoft Learn hosted-agents still (`learn-hosted-agents-view.png`, cut from `production-batch/assets/clarity/learn-hosted-agents.png`) boxes "Run stateful workloads" and "Run long-lived work resiliently". Narration says Functions is one more host, can host a plain agent with no durability, adds durable state with the Agent Framework durable extension (Lab 15), and that durability (where state is stored) is a separate question answered in Lab 15 |
| New scene `lab13-hosting-tradeoffs` (2:32–3:11) "Pros and cons of each host" | 2 x 2 pros-and-cons card (`card-hosting-tradeoffs.png`), one quadrant boxed at a time |
| Scene 01 preview sentence | Was "Hosted agents, toolboxes and Work IQ are preview features". Now "Hosted agents and toolboxes are now generally available; Work IQ is still a preview feature, so its names and behavior may change." The `compare-5.png` footer reads "Work IQ is a preview feature: names and behavior may change." Base timing file deleted; anchor updated in `shots.json` |
| Facts checked 30 Nov 2026 | Hosted agents GA since 9 Jul 2026 (Foundry blog recap) and the Learn page has no preview banner; toolboxes GA (same recap; no banner); the Work IQ Learn page title says "(preview)"; resilient execution is opt-in (Learn resilience page) and GA since Ignite (Foundry blog, 18 Nov); idle timeout 2–240 min; $HOME and /files persist across idle periods; per-session VM-isolated sandbox, customer VNet for outbound; billing per session for allocated CPU and memory. AKS: "AKS AI Manager for Foundry" (Apps on Azure blog, updated 23 Nov): limited preview, public preview targeted for early December, no Learn page; narration says "announced at Ignite 2026, and it is in preview" |
| Deviations from the approved table | "Pay per use" became "Per session; idle sessions suspend; billed per session" (billing is per allocated CPU and memory, including idle time before suspension). The Functions "How you ship" cell says a plain agent is ordinary .NET code in a function: `Microsoft.Agents.AI.Hosting.AzureFunctions` depends on `Microsoft.Agents.AI.DurableTask`, so it is the durable extension, not a plain hosting package. The AKS pro says "compute and storage in your own cluster" (the post names storage, not data). "In this course" moved into the column kickers |
| Captions | `caption-terms.d/unit-13-hosting.json`: Labs one to twelve, A K S, Ignite twenty twenty-six |

Verification: frames at every shot start and box of scenes 01, options and tradeoffs; box scan 28 boxes, 0 cross (3 "tight" are the pre-existing rounded lamp marker at 5:37); `compare-5.png` footer outline checked by eye; 2-second sweep of the whole export; `validate_media.py` passes. Re-voiced clips transcribed: only spelling-normalisation differences (the first take of "A P Is" was heard as "APUs"; re-voiced with "APIs"). Nobody has listened to the audio. Scenes 02–08 are unchanged (re-rendered only because the card images were rebuilt).

# Work IQ status sentence (30 November 2026, late)

New export 8:13 (was 8:09). Scene 01 is 0:00–0:51; every later scene moves by about 4 s and is otherwise unchanged.

| Change | Detail |
|---|---|
| Scene 01 status sentence | Was "Work IQ is still a preview feature, so its names and behavior may change." Now "The built-in Work IQ tool this demo uses is still in preview, so its names and behavior may change. Work IQ through its standard M C P endpoint is generally available." |
| `compare-5.png` footer | Was "Work IQ is a preview feature: names and behavior may change." Now "Built-in Work IQ tool: preview. Work IQ over MCP: generally available." |
| Fact checked 30 Nov 2026 | The Foundry Work IQ Learn page: the standard MCP tool (`type: mcp`) at the Work IQ MCP endpoint is GA and recommended for new agents; the built-in `work_iq_preview` tool (Work IQ A2A endpoint) and the Work IQ retrieve tool are preview. Work IQ was announced GA in Foundry and Copilot Studio at Ignite 2026. This demo's toolbox carries `work_iq_preview` (`scripts/Connect-WorkIQ.ps1`), so the preview statement is about the tool used here |

Verification: frame of the new footer (box whole, clear of text); box scan 27 boxes, 0 cross, 3 tight (the existing lamp marker); `validate_media.py` passes for all 19 units; idcheck flags only `lab13-03` (unchanged audio from 27 Nov); the re-voiced clip transcribes as the script except spelling forms (workiq, mcp, builtin) and the opening "Lab thirteen", which the transcriber dropped although speech is present at 0.0–1.2 s. Nobody has listened to the new audio.


---

# Protocols and behind the scenes (1 December 2026)

Export 10:35 (was 8:13). Two scenes inserted before the exercise (`teaching-edits.json`), cards built by `build-cards.py`:

- `lab13-protocols` "What can reach your agent" (7:32): host-by-protocol card (`card-protocols.png`, one column marked at a time), `WorkforceAgent.Api/Program.cs` 92–96 (`MapA2AHttpJson`), the Learn runtime-contract table (`learn-hosted-contract-view.png`), the existing Responses-only `code-protocol.png`, and `WorkforceAgent.Hosted/Program.cs` 10–20 (no A2A code).
- `lab13-behind-scenes` "Behind the scenes: one request" (8:42): request-path diagram (`card-request-path.png`), each box marked as named, ending on the Learn agent-identity page (`learn-agent-identity-view.png`).

Facts were checked on Microsoft Learn on 1 Dec 2026 (hosted-agent contract, hosted agents, manage hosted sessions, agent identity, user delegation, durable extension, OpenAI endpoints, A2A server); the hosted A2A layering is first-hand in `docs/product-status/hosted-agent.md`. Learn stills: `production-batch/assets/clarity/learn-hosted-agent-contract.png`, `learn-agent-identity.png`, provenance in `lab13-docs-provenance.json`. Markers are timed from the voiced words with `retime_markers.py unit-13-hosting`. Checks: media validation passes; transcript ratio 0.90 and 0.96 (differences are spelling only); frames every 3 s.

Repo follow-up (not in the video): `Services/OperationsAgent.Hosted/Program.cs` lines 98–105, `docs/deployment.md:401` and `docs/prompts/12-hosting.md:65` call Work IQ an on-behalf-of exchange driven by `x-agent-user-id`; per Learn it is a per-user OAuth2 connection and the toolbox resolves the caller from `x-agent-foundry-call-id`. Changing Program.cs shifts the line numbers that `build-cards.py` shows (110–117, 202–216, 273–283).

---

# Work IQ fixed and the hosted part re-recorded (1 December 2026)

Export 12:31. The 27 Nov take showed the hosted agent without Work IQ: the toolbox's preview A2A connection failed with "Connection resolution failed … Forbidden". Work IQ now uses its GA MCP endpoint (new connection `caesarea-workiq-mcp`, toolbox version 6, default; `scripts/Connect-WorkIQ.ps1` and `scripts/Test-FoundryToolbox.ps1` updated to match), the presenter signed in once, and the cloud simulator and Hub were restarted into the forgotten-override state.

- Take v3 (`windows-13-hosting-v3.mp4`) replaces v2 in scenes 02–06; same sequence, same crops for the Director and badges; new boxes for the answers. The hosted answer names WO-8732 from Microsoft 365, the replacement diffuser and the OneDrive location. The SharePoint URL is masked in the stills and in the video.
- New scene `lab13-setup` (3:15): the seven setup steps and their scripts, who runs each, and the real `Test-FoundryToolbox.ps1` verdict.
- New scene `lab13-setup-missing` (7:43): what each missing piece looks like and which script fixes it; the real consent request (1 Dec, before the first sign-in) and the 27 Nov toolbox failure, shown as the example of a toolbox that lists no tools.
- Scene 02 drops the "stage notes describe the plan" caution; scene 05 shows the successful answer; scene 06 uses the agent record and a clean direct call whose trace is one `workiq___retrieve`; scene 07 no longer refers to a forbidden answer.
- Checks: media validation passes for all 17 videos; transcript ratios 0.90–0.98 (spelling only; in scene 07 "contract" was heard as "can track"); frames every 3–4 s reviewed.
