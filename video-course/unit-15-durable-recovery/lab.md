# Lab 15 — durable agent and pending repair

**Video:** [Agentic C# · Lab 15](https://youtu.be/kgJfdia52Do) · [all lessons (playlist)](https://www.youtube.com/playlist?list=PLZ_ujyH-n0JA)

Outcome: recover the same conversation and original approval across local Functions worker loss, then verify a terminal repair at Energy Hub. Allow 30 minutes. Recorded code `4e5a6d3`. Actual model calls, local scheduler/storage emulators, simulated SmartPole. No Azure Function App deployment is claimed.

## Durability first: what must survive a crash?

Durability depends on where state is stored, not on the host. It can be achieved by other methods and on other hosts:

| What must survive | How | Where the state lives | Works on |
|---|---|---|---|
| Nothing (demo grade) | In-memory sessions and waits | Process memory | Any host (Labs 03, 08 and 10) |
| The conversation | Save the serialized session to your own store; or Foundry-managed conversation history; or a durable entity | Your database; Foundry; the Durable Task Scheduler | Any host; a Foundry hosted agent; Functions or any Durable Task worker |
| The process and its pending approvals | Workflow checkpoints in storage, then resume; or a Durable Task orchestration; or Foundry resilient execution | A checkpoint store (`FileSystemJsonCheckpointStore` or your own `ICheckpointStore`); the Durable Task Scheduler; Foundry plus your own checkpoints | Any host; Functions or any Durable Task worker; a Foundry hosted agent |

- An Agent Framework workflow checkpoints at the end of each superstep, including pending requests and responses, and can resume from a checkpoint ([Learn: checkpoints](https://learn.microsoft.com/en-us/agent-framework/workflows/checkpoints)).
- A Foundry hosted agent keeps conversation history and, with opt-in resilient execution, re-enters your handler from the beginning after a process interruption; it is not deterministic replay, and your code keeps its own progress ([Learn: resilience](https://learn.microsoft.com/en-us/azure/foundry/agents/concepts/long-running-agent-resilience)).
- The Agent Framework durable extension keeps each agent session in a durable entity and runs orchestrations on the Durable Task Scheduler, hosted in Azure Functions (`Microsoft.Agents.AI.Hosting.AzureFunctions`) or in your own worker through the Durable Task SDK (`Microsoft.Agents.AI.DurableTask`) ([Learn: durable extension](https://learn.microsoft.com/en-us/agent-framework/hosting/durable-extension)).

**Why this lab uses Durable Task:** the pending repair needs an approval that can wait (five minutes in this run; hours or days in general), an external event that carries the supervisor's decision, a durable timer for the deadline, and replay, so a new worker rebuilds the orchestration's progress from its history. The agent is an Agent Framework durable agent run by the Durable Task runtime. Here its host is Azure Functions, running locally, with the Durable Task Scheduler emulator holding the state; the same durable agent can run in a plain worker through the Durable Task SDK. The host supplies the ingress: here, HTTP triggers written in `RecoveryHttpFunctions.cs`, with the extension's generated agent endpoints turned off (`enableHttpTrigger: false, enableMcpToolTrigger: false` in `Program.cs`). Self-hosted, you write and secure that API yourself. [Lab 13](../unit-13-hosting/lab.md#what-can-reach-your-agent) compares what each host lets in. Workflow checkpoints and Foundry hosted agents do not use Azure Functions at all. Lab 09 made its remediation workflow durable with checkpoints (a file store per run, resumed at the same gate after a restart); this lab uses a different mechanism.

## Prerequisites

Complete [one-time Functions setup](../../docs/runbooks/durable-recovery.md), including Docker, Core Tools, the separately built Functions project, existing model sign-in and private local settings. Do not commit credentials. Start the city using the root README. VS Code can display these files without adding the optional Functions project to the main solution; use its project explicitly for build/debug setup.

```powershell
dotnet build Services/OperationsAgent.Functions/OperationsAgent.Functions.csproj
```

## Walkthrough

1. Director → beat **15 Durable recovery**. Like every beat it opens **Prepare: Durable recovery** with the planned changes (start the emulators and the local Functions worker, set the stage to Workflow if it is lower, apply **Lights On Reported by a Client**) → **Confirm Durable recovery**. Check: chip 15 is lit, Now playing reads "Durable recovery (stage Workflow)", and the panel reports the foundation ready. A later stage is retained.
2. Command Center → durable panel → **Walkthrough** → **Ask the durable agent to recover L-417**.
3. Wait for **AwaitingApproval**, not just an operation ID. Save the original review/revision/expiry. The lamp must still be On with manual override.
4. Director → **Crash worker and restart**. Only its owned Functions process tree is interrupted; scheduler, Docker and city stay running.
5. Command Center → **Continue the same conversation after restart**. Its displayed prompt contains no operation ID. Verify the same session and **Original review confirmed unchanged**.
6. **Approve repair** before expiry. Wait for the terminal business outcome, then inspect Hub evidence and GET the Hub independently.

```bash
curl --fail --silent --show-error https://localhost:7089/api/energy/assets/L-417 > hub-state.json
```

Expected: `reportedIsOn=false`, `manualOverride=false`, `isAnomalous=false`, a matching `lastCommand.correlationId` and `status="Succeeded"`. Recorded revision 3→4, operation `repair-d58d3e7834fdfe7ba0ff87fc-7ee7121128e8beb80502f689`, approval expiry unchanged at `2026-11-25T05:15:02.9342621Z`; worker stopped 05:10:51Z, restarted 05:11:05Z, conversation recovered 05:11:36Z, approved 05:11:55Z, terminal observed 05:11:57Z. Application timestamps display local time.

## Code and limits

- `Services/OperationsAgent.Functions/Program.cs:66`: durable agent entity and tool surface.
- `RecoveryOrchestration.cs:36`: original review, external event, durable timer; `:69` revalidation and bounded activity retries.
- `RecoveryActivities.cs:52`: matching pending/succeeded receipt reconciliation; uncertain outcome is nullable, never false certainty.
- `RecoveryTools.cs:70`: only explicit pre-dispatch retry, fresh approval and bounded attempt count.
- `RecoveryAuthorization.cs`: signed decision binds the exact review. The agent cannot approve.

The live recording tests worker restart while approval is pending. Additional transient-read and in-flight-command cases are covered separately in `RecoveryOrchestrationTests.cs` and the recovery activity tests; they are not simulated into this footage. Scheduler loss, general exactly-once execution and completed cloud integration are not demonstrated.

## Failure and reset

Repeat with **Decline** and verify no new command. If expired, wait for terminal timeout and prepare a fresh foundation. If the continue button is disabled, read its reason: an unfinished action, missing worker restart, unavailable review or already-resumed conversation require different responses. Reconnect/refresh status before assuming failure. Do not terminate the orchestration to demonstrate restart.

If a port is occupied, use current code: Command Center discovers Demo Control through Aspire instead of hardcoding port 5187. Never stop an unrelated application to free a guessed port. This recording exposed that routing defect; `4e5a6d3` fixes it and adds two port-routing tests.

Reset only after the outcome is known: Director → beat **15**, confirm, for another durable run, or choose the next beat and its fixture. Preserve evidence before reset. If outcome is unknown, reconcile at the Hub first.

## Investigate

1. Which state belongs to the agent entity versus the repair orchestration?
2. Why must an orchestration use its own clock and activities for I/O?
3. Why can a matching pending receipt not become `CommandExecuted=false`?
4. What does a fresh attempt authorize, and why can an old decision not authorize it?
5. Compare current Functions and Foundry hosting documentation: which durable execution, identity and observability features would your architecture actually configure and verify?
