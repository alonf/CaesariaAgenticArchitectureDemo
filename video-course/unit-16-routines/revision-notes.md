# Lab 16 revision notes (2026-11-27)

New export: `output/agentic-csharp-lab-16-rough-cut.mp4`, 4:09 (was 3:07). Rebuilt from scratch from real command output and real source lines. Previous export: `../.build/pre-fix-backup-20261127/unit-16-routines/`.

**The lab was attempted for real and stopped at the first cloud step. No routine exists because of this work.** The lesson stays a preparation lesson and says so at 00:40 and on the title card.

## The blocker, exactly

- `azd ai routine list` / `show` / `run list`: `AzureDeveloperCLICredential: please run "azd auth login"…`
- `azd auth token --scope https://ai.azure.com/.default`: `AADSTS50078` — multi-factor authentication for the azd sign-in has expired; interactive re-authentication is required. (`azd auth login --check-status` still says "Logged in".)
- Category: sign-in / MFA prompt. I did not sign in, and I did not route azd through another credential to get past it.
- Second finding: the deployed agent has `WORKIQ_TOOLBOX` set, while the script header requires it unset for unattended runs. Target and identity need the owner's decision before Create.

## Findings and what changed

| Finding (old time) | Change | Verified |
|---|---|---|
| Privacy blocker 00:22–00:33 (browser history dropdown) and unrelated footage under the intro | No screen recording is used at all any more; every picture is a card | Whole-export pass: 22 distinct frames, all cards |
| Thin content; no routine shown; extension never mentioned; no "preview" | Scene 01 shows the installed extension list and the real `azd ai routine --help` ("Preview", verbs), names `azure.ai.routines` and the install command | Frames 00:15–00:27, captions |
| Terminal letterboxed; command and WhatIf line cut off at the right (01:22–01:51) | Real output typeset with wrapping; nothing is cut | Frames 01:46–01:57 |
| Highlight on lines 173–195 while narration is on the tool list (00:57–01:13) | Code card of `Program.cs` 202–216 with the tool list highlighted | Frame 01:15 |
| Error began `list_routines:`, not the taught script's output (01:51–02:06) | The taught script was run: `-Operation Show` → `get_routine` error plus the script's own exception, followed by the azd token error that explains it | Frames 02:10–02:31 |
| No lab title; 40 s end card without the questions | Title card in the first 15 s; 30 s end card with the five spoken questions | Frames 00:00, 03:39 |
| 24 s hold on one card (first render tonight) | Split by a highlight change at "That is where an unattended helper must stop" | Timeline: 9.5 s + 14.7 s |

`validate_media.py`: passed. Captions checked for `azd`, `azure.ai.routines`, `WhatIf`, `ShouldProcess`, `--enabled=false`, `get_routine`.

## Not fixed

- The lesson still shows no created routine, no dispatch and no run list. Scene 05 shows the runbook commands and is labelled "not run in this lesson" on the card and in narration.
- The help card omits the global-flags section (stated on the card; full text in `evidence/02-routine-help.txt`).

## Pickup for the owner (about 10 minutes)

1. `azd auth login --scope https://ai.azure.com/.default` (interactive, MFA).
2. Decide the target: an agent version without `WORKIQ_TOOLBOX`, or an explicitly reviewed identity.
3. Run runbook lines 22–34 and save the output of Show, Dispatch and Runs, plus the Hub state before and after. With that output the lesson can gain a real "show → dispatch → run list" scene using the same card pipeline (`build-cards.py`).

Shared-file note: `caption-terms.d/unit-16-routines.json` adds `What If` → `WhatIf` and `Should Process` → `ShouldProcess`; the terms are capitalised phrases and should not match other units' narration, but they do apply course-wide.

---

# Review round (27 November 2026, afternoon)

New export 4:34 (was 4:09).

| Finding | Change |
|---|---|
| Card family; bulleted title returning at 00:40 | "Lab 16" + subtitle title card (6 s) from the shared builder with `cards.json`; Exercise then Investigate cards at the end with the five spoken questions; a "Scope" card replaces the second use of the title. Text and code cards restyled (course background, cyan kicker, yellow outline boxes) |
| Extension list shows every extension as "Incompatible" | One narration sentence: the status says Incompatible only because the newer extension releases need a newer azd than this one (that is what azd's own warning under the list says; the full text is in `evidence/01-extension-list.txt`, where only the self-update notice lines were dropped) |
| Static end card | Two cards, 23 s and 10 s plus the tail |

Still a preparation lesson: no routine was created. The owner may sign in with MFA later; nothing was attempted.
