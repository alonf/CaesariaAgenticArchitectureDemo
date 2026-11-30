# Lab 13 — hosting: local and Foundry habitats

Outcome: trace execution, context and authorization across the local habitat and an existing Foundry-hosted deployment. Allow 20 minutes. Code baseline `4e5a6d3`; companion book chapter 12. Recorded 2026-11-27. No deployment, permission grant, consent or cloud configuration change is required or was performed.

Hosted agents, toolboxes and Work IQ are **preview** features; names, commands and behavior may change.

Terms used in the lesson:

- **Habitat** — this demo's word for where the agent runs: `LOCAL (Aspire)` on the laptop, or `FOUNDRY HOSTED`, a container that Microsoft Foundry operates.
- **Toolbox** — a Foundry resource that serves a managed set of tools to an agent.
- **Work IQ** — a toolbox tool that reads Microsoft 365 content as the signed-in person (delegated identity).

## Steps and checkpoints

1. Demo Director → beat **13 Hosting** → read the confirmation (one change: set the stage) → **Confirm Hosting** → banner "Stage set to Hosting. Hosting is ready to present." Selecting the stage deploys nothing and does not switch the habitat. The stage notes describe the fully configured path (Work IQ consented and authorized); treat them as the plan, not as evidence.
2. Command Center, habitat LOCAL: **Ask about L-417's work records**. Recorded answer: work order WO-8732 and technician note WO-8732/NOTE-1, record location "Simulated work knowledge"; capability trace `search_work_knowledge`, 1 tool call over 2 model round trips; correlation `359b6c820e6c`.
3. Demo Director → **Agent Habitat** card → **FOUNDRY HOSTED**. The label changes from "Local (Aspire)" to "Foundry hosted".
4. Command Center, badge "Foundry-hosted": ask the same question. Recorded answer (about 15 s): "I can't answer that from the available tools in this session." Its `streetlight-investigation` procedure requires a work-record search, but no Work IQ or maintenance-record search tool was available to it; it named no work order. Response prefix `caresp_0dd4f`. **This is not a Work IQ retrieval.**
5. Platform evidence (read-only, Azure CLI token for `https://ai.azure.com`; masked copies in `evidence/`):
   - `evidence/agent-record.txt` — `GET {project}/agents/caesarea-operations`: kind `hosted`, version 13, status `active`, container protocol `responses 2.0.0`, 1 CPU / 2Gi, `WORKIQ_TOOLBOX=caesarea-workiq`.
   - `evidence/toolbox-tools-list.txt` — MCP `initialize` on the toolbox succeeds; `tools/list` for the signed-in caller fails: "Connection resolution failed … HTTP status: Forbidden". The toolbox therefore contributes no tools for this caller. The cause (missing consent, permission or connection sharing) was not investigated further and nothing was granted.
   - `evidence/hosted-direct-call.txt` — a direct `POST …/endpoint/protocols/openai/responses`: status `completed`, tool calls `load_skill` and `get_streetlight_state`; the cloud Energy Hub reported L-417 off, no override, not anomalous, while the laptop city showed the lamp on.
6. Return the habitat to **LOCAL (Aspire)**.
7. Read `Services/OperationsAgent.Hosted/Program.cs`: conditional `AddFoundryToolboxes` (lines 110–117), the single-function tool list (202–216), `AddFoundryResponses` and `RegisterProtocol` (273–283). Registration is configuration, not authorization. The comment "Requires Foundry.Hosting 1.20 or later" and the default model name describe the repository on the recording date.

## Pause and investigate

1. Which code is shared, and what did the hosted composition deliberately omit?
2. What would prove that a specific document was read? Why is a habitat label insufficient?
3. Why can the cloud answer and the laptop map legitimately differ?
4. What changes when a user-delegated tool is invoked with no user present?
5. Compare session persistence with execution recovery. Current [hosted-agent documentation](https://learn.microsoft.com/en-us/azure/foundry/agents/concepts/hosted-agents) describes managed sessions and optional resilient execution; [Durable extension documentation](https://learn.microsoft.com/en-us/agent-framework/hosting/durable-extension) describes durable agent/workflow hosting.

Recovery: inspect the response status and the platform records above, then verify deployment composition and existing permissions with the owner. Do not grant permissions or consent merely to complete this exercise. Reset habitat to LOCAL.

Without your own deployment you can still do steps 1–2 and 7; steps 3–5 need an existing authorized hosted agent.

Not shown in this cut: a successful Work IQ retrieval, an independent read of the cloud Hub outside the agent, the Foundry portal, and the consent flow. They need the tenant owner's interactive consent/permission and remain pickups.
