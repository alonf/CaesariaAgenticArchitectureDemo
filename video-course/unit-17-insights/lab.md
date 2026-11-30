# Optional Lab 17 — from finding to regression test

Outcome: treat a finding as a hypothesis, read the Insights reader's completeness contract, and close the loop observation → hypothesis → regression test → validation on a real course incident. Allow 20 minutes. Code `4e5a6d3`. Recorded 2026-11-27.

**No generated Insights finding is shown.** The project has no Agent Insights monitor (verified below), and none was created: no monitor creation, analysis run, status change, deployment or telemetry publication.

The Insights service was announced GA; the .NET surface used here is **beta**: `Azure.AI.Projects 3.0.0-beta.6` with the preview Agent Insights API (`AAIP001`). Type names may change.

## Commands (real output in `evidence/`)

```powershell
dotnet build tools/FoundryInsights/FoundryInsights.csproj
dotnet run --no-build --project tools/FoundryInsights -- --help
dotnet run --no-build --project tools/FoundryInsights -- http://localhost --list-monitors     # rejected locally, exit 1
# With a real project endpoint and an Azure CLI sign-in (read-only):
dotnet run --no-build --project tools/FoundryInsights -- $endpoint --list-monitors caesarea-operations
dotnet run --no-build --project tools/FoundryInsights -- $endpoint --list-monitors
dotnet run --no-build --project tools/FoundryInsights -- $endpoint no-such-monitor            # error path
```

Observed on 2026-11-27:

- Both monitor listings: `{"kind":"completion","complete":true,"count":0}` — zero monitors (`02-list-monitors.txt`). Zero findings is not a health result.
- A monitor that does not exist: `{"kind":"completion","complete":false,"count":0}`, HTTP 404 NotFound, exit code 2 (`03-missing-monitor.txt`). An error is never reported as an empty healthy list.

## Read the code

- `tools/FoundryInsights/Program.cs:59–80`: follows continuation pages, `includeDetails: true`, unique IDs; `complete = true` after success (line 69), `complete = false` and exit 2 in the catch block (lines 78–80).
- `Tests/Caesarea.Deterministic.Tests/OperationsAgentApiTests.cs:25–38`: an eleven-second specialist response must succeed with exactly one call; `:40–53`: a 503 must come back with exactly one call (no automatic retry of the POST).

## Real course incident, not a generated Insight

In Lab 11 the Security specialist call hit the old default ten-second HTTP attempt budget. Commit `59017d7` adjusts that client's budgets and disables automatic retries. A later consultation completed with correlation `37dcf6567f6840ac933f3283b8ae1148`; Hub state was unchanged. The failed and the successful invocation are distinct evidence.

Validation run on 2026-11-27 from the built test project (`04-regression-tests.txt`): response headers after 11,009.9 ms with 200; a single 503 attempt; `Total: 2, Errors: 0, Failed: 0`. The tests replace the response handler; they call no model and do not certify agent semantics.

```powershell
# xunit v3 executable; run after a build
Tests/Caesarea.Deterministic.Tests/bin/Debug/net11.0/Caesarea.Deterministic.Tests.exe -method *ASpecialistCallCanOutliveTheDefaultShortRequestTimeout -method *AFailedSpecialistPostIsNotAutomaticallyRepeated
```

## Pause and investigate

Create a review note: observed failure; exact evidence/correlation; two competing explanations; minimal intervention; deterministic regression; held-out behavioral case; a result that would falsify the hypothesis; rollback criteria.

1. Which evidence supports the cause, and which only establishes timing?
2. What does an empty or incomplete finding list really mean?
3. Could a prompt fix conceal a deterministic transport bug?
4. Which checks should be model-free, and which need representative model runs?
5. Who reviews a recommendation before code or policy changes?

To see generated findings, an Insights monitor must first be configured for the agent and fed representative traces ([Insights guidance](https://learn.microsoft.com/en-us/azure/foundry/observability/how-to/agent-insights)). That is a deliberate setup decision about telemetry and is outside this lab. Keep real telemetry and proposed patches in private artifacts.
