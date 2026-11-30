# Optional Lab 16 — Routines: activation is not authority

This is a **preparation lab**. On 2026-11-27 no routine was created, enabled or dispatched: the first cloud step stopped at an expired multi-factor sign-in (details below). Outcome: read the activation boundary, reproduce the WhatIf check and the local validation failure, and specify the evidence a real run must produce. Allow 15 minutes. Code `4e5a6d3`; no cloud setting was changed.

Foundry Routines are a **preview** feature. The commands come from the azd extension `azure.ai.routines` (installed here: `1.0.0-beta.4`, with azd 1.31.2):

```powershell
azd extension install azure.ai.routines
azd ai routine --help
```

## Copyable local check

Run PowerShell 7 from the repository root. Keep `-WhatIf`. No network request is made on this path.

```powershell
./scripts/Manage-InvestigationRoutine.ps1 -Operation Create -ProjectEndpoint 'https://example.services.ai.azure.com/api/projects/example' -AgentName 'read-only-investigator' -AtUtc ([DateTimeOffset]::UtcNow.AddMinutes(10)) -WhatIf
```

Expected: `What if: Performing the operation "Create disabled routine" on target "caesarea-lighting-investigation at …"`. Change AtUtc to `'2000-01-01T00:00:00Z'`; expected local exception: "Create requires AgentName and a future AtUtc. The routine is created disabled." Real output of both: `evidence/03-whatif-and-past-time.txt`.

## Read the code

- `deployment/routines/lighting-investigation.json`: one-shot `timer` trigger, `invoke_agent_responses_api` action, placeholder target, read-only investigation prompt.
- `scripts/Manage-InvestigationRoutine.ps1:42` returns on WhatIf; `:45–46` fills agent and time; `:49` always passes `--enabled=false`; `:51–52` run list and show.
- `Services/OperationsAgent.Hosted/Program.cs:208–214`: the hosted tool list (one state read). A prompt is not authorization.

## What happened on 2026-11-27 (real output in `evidence/`)

1. `./scripts/Manage-InvestigationRoutine.ps1 -Operation Show` failed: `ERROR: get_routine: HTTP request failed: AzureDeveloperCLICredential: please run "azd auth login"…` (`04-show-blocked.txt`). `-Operation Runs` and `azd ai routine list` failed the same way.
2. `azd auth token --scope https://ai.azure.com/.default` gave the reason: `AADSTS50078` — the multi-factor authentication for the azd sign-in has expired and a fresh interactive sign-in is required (`05-azd-token.txt`). `azd auth login --check-status` still reports "Logged in", so that check alone is not enough.
3. Nothing was done to get around the prompt. No Create, Enable or Dispatch was performed. The error is not evidence that the project has no routines.
4. Second finding: the script header requires a target with `WORKIQ_TOOLBOX` unset for unattended runs; the deployed agent `caesarea-operations` (version 13) has `WORKIQ_TOOLBOX=caesarea-workiq` (`06-target-agent.txt`). The owner must choose the target and review the routine's identity before creating one.

## To finish the lab for real (owner)

```powershell
azd auth login --scope https://ai.azure.com/.default   # interactive, with MFA
```

Then follow `docs/runbooks/routines-and-insights.md` lines 22–34: Create (disabled) → Show → Dispatch → Runs → read the Hub again → optional Enable/Disable. Microsoft documents agent identity as the default and an explicit creator-identity option for delegated tools; this wrapper does not implement identity selection. See [the official Routines guide](https://learn.microsoft.com/en-us/azure/foundry/agents/how-to/use-routines). This repository example is a one-shot timer, not a Service Bus event integration.

## Pause and investigate

Write an acceptance record: exact target and version, effective invocation identity, trigger time, run identifier, terminal run status, response/tool evidence, Hub state before and after. Leave missing fields empty.

1. Why does a timer not authorize a repair?
2. Why is dispatch acceptance different from completion?
3. What would establish that the intended Hub was read?
4. Which identity reaches the tools when no operator is present?
5. Does disabling a routine cancel a run that already started? Verify the current service contract.
