# Lab 16 execution and edit evidence

Re-cut on 2026-11-27. Code baseline `4e5a6d3`. Synthetic narration. **Preparation lesson: no routine was created, enabled or dispatched, and no cloud object exists because of this lab.**

## What was actually done (2026-11-27, Windows, azd 1.31.2)

| Command | Result |
|---|---|
| `azd extension list --installed` | `azure.ai.routines` 1.0.0-beta.4 installed (nothing was installed or upgraded) |
| `azd ai routine --help` | "Manage Microsoft Foundry Routines from your terminal. (Preview)" and the verb list |
| `Manage-InvestigationRoutine.ps1 -Operation Create … -WhatIf` (real endpoint, real agent name) | `What if: Performing the operation "Create disabled routine" …`; no network call |
| Same with `-AtUtc '2000-01-01T00:00:00Z'` | Local exception: Create requires AgentName and a future AtUtc |
| `Manage-InvestigationRoutine.ps1 -Operation Show` | **Blocked**: `ERROR: get_routine: HTTP request failed: AzureDeveloperCLICredential: please run "azd auth login"…` (exit 1). `-Operation Runs` and `azd ai routine list`: same error |
| `azd auth token --scope https://ai.azure.com/.default` | **AADSTS50078**: multi-factor authentication expired; interactive re-authentication required |
| Agent record (Azure CLI token, read-only) | `caesarea-operations` v13 has `WORKIQ_TOOLBOX=caesarea-workiq`; the script header requires it unset for unattended runs |

Stopped there. The multi-factor prompt belongs to the account owner; no alternative credential path was used to create a routine. Create, Enable, Dispatch and a real run list remain a pickup for the owner (see `lab.md`).

## Sources

- `evidence/*.txt` — masked real output (endpoint host, GUIDs and local paths replaced). `02-routine-help.txt` is complete; the on-screen card omits the global-flags section and says so. The azd self-update notice lines were removed.
- Raw output: `../production-batch/evidence/live-20261127/16-*` (git-ignored).
- All pictures are cards: brand cards, terminal-style cards typeset from the masked real output, and code cards with real lines of `deployment/routines/lighting-investigation.json`, `scripts/Manage-InvestigationRoutine.ps1`, `Services/OperationsAgent.Hosted/Program.cs` and `docs/runbooks/routines-and-insights.md`. Rebuild with `python build-cards.py` and `python build-shots.py`.
- No screen recording is used any more. The old sources (`windows-16-17.mp4`, `windows-02-03.mp4`, `windows-13-hosting.mp4`), including the segment with the registered privacy cut, are out of this lesson.

Automated media verification checks decoding, streams, caption bounds and chapter alignment; an every-distinct-frame pass of the new export was reviewed. These do not replace the author's own review.
