# Lab 13 — hosting: local and Foundry habitats

**Video:** [Agentic C# · Lab 13](https://youtu.be/aEXRq0Avy1g) · [all lessons (playlist)](https://www.youtube.com/playlist?list=PLZ_ujyH-n0JA)

Outcome: trace execution, context and authorization across the local habitat and an existing Foundry-hosted deployment. Allow 20 minutes. Code baseline `4e5a6d3`; companion book chapter 12. Recorded 2026-11-27. No deployment, permission grant, consent or cloud configuration change is required or was performed.

Hosted agents (generally available since 9 July 2026) and toolboxes are generally available. The built-in Work IQ tool this demo uses (`work_iq_preview`, which calls the Work IQ A2A endpoint) is a **preview** feature, so its names, commands and behavior may change; Work IQ through its standard MCP endpoint (a `type: mcp` tool) is generally available. Checked on Microsoft Learn and the Foundry blog on 30 November 2026.

## Where an agent can run

Hosting decides where the code runs and who operates the runtime. Durability is a separate question: where the state is stored. [Lab 15](../unit-15-durable-recovery/lab.md) answers it.

| | Your own process or container | Foundry hosted agent | Foundry hosted agent on your AKS | Azure Functions |
|---|---|---|---|---|
| Who runs the runtime | You | Microsoft | Foundry runs the agent runtime; you run the cluster, network, registry and storage | The Functions platform; you own the app |
| How you ship | Any .NET host: Aspire on a laptop, Container Apps, App Service, your own Kubernetes | A container image, deployed with azd | The same APIs, azd flow and endpoint as Foundry hosting | A function app. A plain agent in a function is ordinary .NET code |
| What the platform keeps for you | Only what you build | Conversation history, session files (`$HOME`, `/files`) across idle periods, opt-in resilient long-running work | Not stated in the announcement | Nothing by default. With the Agent Framework durable extension (`Microsoft.Agents.AI.Hosting.AzureFunctions`, on Durable Functions): state, history, external events and timers (Lab 15) |
| Isolation | Yours to design | A VM-isolated sandbox per session; your VNet for outbound traffic | Each session in its own pod inside a lightweight VM (AKS pod sandboxing) | Your Functions plan's networking |
| Scale and cost | You size it and pay for it | Per session; idle sessions are suspended; billed for each session's allocated CPU and memory while its compute runs | Your cluster's capacity | Serverless; can scale to zero |
| In this course | Labs 01–12 (laptop) | Lab 13 | Explained, not demonstrated | Lab 15, running locally |

Pros and cons:

- **Own process or container:** full control and any stack; you build state, scaling and operations.
- **Foundry hosted agent:** the least to operate, platform-managed state and resilience; less control over the runtime.
- **Foundry hosted agent on your AKS:** Foundry's model with compute and storage in your own cluster; you still operate the cluster, and it is new (announced at Ignite 2026 as "AKS AI Manager for Foundry"; limited preview, public preview targeted for early December 2026; no Learn page yet).
- **Azure Functions:** serverless, event-driven, can scale to zero. Azure Functions is one more place to host an agent and can host a plain agent with no durability at all; Functions alone is not durability.

Sources: [Hosted agents in Foundry Agent Service](https://learn.microsoft.com/en-us/azure/foundry/agents/concepts/hosted-agents), [Resilience for long-running hosted agents](https://learn.microsoft.com/en-us/azure/foundry/agents/concepts/long-running-agent-resilience), [Agent Framework durable extension](https://learn.microsoft.com/en-us/agent-framework/hosting/durable-extension), [Run models and agents on your own Kubernetes clusters (Ignite 2026)](https://techcommunity.microsoft.com/blog/appsonazureblog/run-models-and-agents-on-your-own-kubernetes-clusters-aks-at-microsoft-ignite-20/4573912).

## What can reach your agent

A host also decides which protocols can reach the agent. Your own ASP.NET Core process serves anything you write; a Foundry hosted agent accepts only protocols the platform knows, and adapts some of them at its edge.

| Protocol | Your own ASP.NET Core | Foundry hosted agent | Azure Functions (durable extension) | Durable Task worker alone |
| --- | --- | --- | --- | --- |
| OpenAI Responses | `MapOpenAIResponses` | `responses` | Not generated | — |
| Invocations (any JSON in, JSON or SSE out) | Any route you write | `invocations` | HTTP triggers, or the generated `/api/agents/{name}/run` | — |
| WebSocket | ASP.NET Core WebSockets | `invocations_ws` | Through SignalR Service or Web PubSub | — |
| A2A | `MapA2AHttpJson`, `MapA2AJsonRpc` | Platform endpoint, adapted onto Responses (v1.0, blocking, text only) | — | — |
| MCP (the agent as a tool) | MCP C# SDK | — | MCP tool trigger (opt-in) | — |
| Activity (Teams, Microsoft 365) | Microsoft 365 Agents SDK | Translated onto Responses, or a native `activity` container | — | — |
| AG-UI | `MapAGUIServer` | Yourself, over Invocations | — | — |

In this repository: `OperationsAgent.Hosted` registers only `responses` (`Program.cs`, `RegisterProtocol`), yet Teams reaches it because the agent endpoint also enables Activity and Foundry translates it. `WorkforceAgent.Hosted` has no A2A code at all, while Lab 12's `WorkforceAgent.Api` maps A2A itself. A Foundry container must listen on port 8088, answer `GET /readiness`, and serve at least one of `/responses`, `/invocations` or `/activity/messages`. The Agent Framework hosting packages are prerelease; Foundry hosted agents are generally available. Sources: [Hosted agent runtime contract](https://learn.microsoft.com/en-us/azure/foundry/agents/concepts/hosted-agent-contract), [OpenAI-compatible endpoints](https://learn.microsoft.com/en-us/agent-framework/integrations/openai-endpoints), [A2A server](https://learn.microsoft.com/en-us/agent-framework/hosting/self-hosting/a2a/server), [Enable the A2A endpoint](https://learn.microsoft.com/en-us/azure/foundry/agents/how-to/enable-agent-to-agent-endpoint), [Durable extension](https://learn.microsoft.com/en-us/agent-framework/hosting/durable-extension).

## Behind the scenes: one request

1. The caller signs in with Entra (scope `https://ai.azure.com/.default`; least-privilege role Foundry Agent Consumer) and calls the agent endpoint.
2. Foundry's gateway validates the token and the protocol, then resolves the session. The session, not a replica, is the routing key.
3. If the session has no running compute, Foundry starts a VM-isolated micro VM for it and restores `$HOME` and `/files`.
4. The gateway never forwards the caller's `Authorization` header. It passes an allowlist of headers and adds `x-agent-user-id` (an opaque per-user key for your own data) and `x-agent-foundry-call-id` (forwarded to toolboxes, which resolve the caller from it).
5. After the idle timeout (15 minutes by default) compute is released. Foundry keeps the conversation and the files, not the process: anything only in memory is gone.
6. The agent runs as its own Microsoft Entra agent identity. Code gets tokens from a token service outside the sandbox; no secret is in the container. The identity has no rights on your resources until their owner grants them; here, the `EnergyHub.Read` app role (`scripts/Grant-AgentEnergyHubAccess.ps1`).
7. Acting as the user is configured on the tool connection. This demo's Work IQ connection is an OAuth2 connection: each user signs in to Microsoft 365 once, which is why a first-time user sees a consent link.

Sources: [Hosted agents](https://learn.microsoft.com/en-us/azure/foundry/agents/concepts/hosted-agents), [Manage hosted sessions](https://learn.microsoft.com/en-us/azure/foundry/agents/how-to/manage-hosted-sessions), [Agent identity](https://learn.microsoft.com/en-us/azure/foundry/agents/concepts/agent-identity), [User delegation for tools](https://learn.microsoft.com/en-us/azure/foundry/agents/concepts/user-delegation).

Terms used in the lesson:

- **Habitat** — this demo's word for where the agent runs: `LOCAL (Aspire)` on the laptop, or `FOUNDRY HOSTED`, a container that Microsoft Foundry operates.
- **Toolbox** — a Foundry resource that serves a managed set of tools to an agent.
- **Work IQ** — a toolbox tool that reads Microsoft 365 content as the signed-in person (delegated identity).

## Set up the hosted habitat

The local habitat needs nothing beyond Lab 01. The hosted habitat needs seven steps; each has a script in this repository ([deployment guide, Steps 4–7](../../docs/deployment.md)).

| Step | Script or action | Who |
| --- | --- | --- |
| 1. Deploy the hosted agent; Foundry creates its Entra agent identity with the first version | `.github/workflows/deploy-hosted-agent.yml` | You |
| 2. Give that identity its rights: Foundry User on the account and project; the `EnergyHub.Read` app role | `scripts/Grant-AgentProjectAccess.ps1`, `scripts/Grant-AgentEnergyHubAccess.ps1` | You, with directory rights for the app role |
| 3. Connect Work IQ over its GA MCP endpoint: app registration, admin consent, connection, toolbox | `scripts/Connect-WorkIQ.ps1` | Global Administrator once (consent), then you |
| 4. Tell the Command Center where the hosted agent lives | `scripts/Start-CaesareaDemo.ps1` | You |
| 5. Put the work order in your own OneDrive | `scripts/New-CaesareaWorkOrder.ps1` | You |
| 6. Verify: the toolbox default version carries exactly one Work IQ MCP tool and its endpoint answers | `scripts/Test-FoundryToolbox.ps1` | You |
| 7. Sign in to Work IQ: the first hosted answer is a consent request | Open the link, sign in, ask again | Each person, once |

### When the setup is not met

| What you see | Cause | Fix |
| --- | --- | --- |
| A consent request (`status: incomplete`, `oauth_consent_request`) instead of an answer | This person has not signed in to Work IQ yet | Open the link, sign in, ask again |
| The hosted answer says no Work IQ or work-record tool was available | The toolbox listed no tools: not configured, or its connection does not resolve (`Connection resolution failed … Forbidden` with the preview `work_iq_preview` connection, 27 Nov 2026) | `Test-FoundryToolbox.ps1`; re-run `Connect-WorkIQ.ps1` |
| `Principal does not have access to API/Operation` | The agent identity lacks Foundry User | `Grant-AgentProjectAccess.ps1` |
| The Energy Hub state read is refused (401/403) | The agent identity lacks `EnergyHub.Read` | `Grant-AgentEnergyHubAccess.ps1` |
| Work IQ answers 403 | No Copilot Credits billing, or no admin consent | Enable billing; Global Administrator consent |
| The cloud lamp is already off, with no override | The cloud city was restored since it started | Restart the `smartpole-simulator-api` revision, then `energyhub-api` |

## Steps and checkpoints

1. Demo Director → beat **13 Hosting** → read the confirmation (one change: set the stage; arranged by you: the deployed agent the Command Center knows, and the work order in your OneDrive) → **Confirm Hosting** → banner "Stage set to Hosting. Hosting is ready to present." Selecting the stage deploys nothing and does not switch the habitat.
2. Command Center, habitat LOCAL: **Ask about L-417's work records**. Recorded answer (take of 1 Dec 2026): work order WO-8732 and technician note WO-8732/NOTE-1 from the simulated work knowledge; the light was left on for post-maintenance verification; capability trace `search_work_knowledge`, 1 tool call over 2 model round trips; correlation `5ce93b898abe`.
3. Demo Director → **Agent Habitat** card → **FOUNDRY HOSTED**. The label changes from "Local (Aspire)" to "Foundry hosted".
4. Command Center, badge "Foundry-hosted": ask the same question. Recorded answer (about 40 s): WO-8732 "Streetlight L-417 maintenance" from Microsoft 365 — manual override for the crew's safety in daylight, left in place pending a replacement diffuser; follow-up: fit the diffuser, clear the override, return L-417 to scheduled mode; the record is a document in the owner's OneDrive, retrieved through Work IQ. Response prefix `caresp_03060`. The replacement diffuser is only in the real document, not in the simulated store.
5. Platform evidence (read-only, Azure CLI token for `https://ai.azure.com`; masked copies in `evidence/`):
   - `evidence/agent-record.txt` — `GET {project}/agents/caesarea-operations`: kind `hosted`, version 13, status `active`, container protocol `responses 2.0.0`, 1 CPU / 2Gi, `WORKIQ_TOOLBOX=caesarea-workiq` (read on 27 Nov; unchanged on 1 Dec).
   - `evidence/toolbox-test.txt` — `Test-FoundryToolbox.ps1`: default version 6 carries exactly one `mcp` tool bound to `caesarea-workiq-mcp`; its endpoint answers.
   - `evidence/hosted-direct-call-workiq.txt` — a direct `POST …/endpoint/protocols/openai/responses`: status `completed`, one tool call `workiq___retrieve`; the answer cites WO-8732 and the OneDrive location (the SharePoint URL is left out: it names the owner's account).
   - `evidence/consent-request.txt` — the same call before the first sign-in: `status: incomplete`, `oauth_consent_request` from server `workiq`.
6. Return the habitat to **LOCAL (Aspire)**.
7. Read `Services/OperationsAgent.Hosted/Program.cs`: conditional `AddFoundryToolboxes` (lines 110–117), the single-function tool list (202–216), `AddFoundryResponses` and `RegisterProtocol` (273–283). Registration is configuration, not authorization: the connection, the agent's roles and each person's sign-in decide who may use Work IQ, and as whom.

## Pause and investigate

1. Which code is shared, and what did the hosted composition deliberately omit?
2. What would prove that a specific document was read? Why is a habitat label insufficient?
3. Why can the cloud answer and the laptop map legitimately differ?
4. What changes when a user-delegated tool is invoked with no user present?
5. Compare session persistence with execution recovery. Current [hosted-agent documentation](https://learn.microsoft.com/en-us/azure/foundry/agents/concepts/hosted-agents) describes managed sessions and optional resilient execution; [Durable extension documentation](https://learn.microsoft.com/en-us/agent-framework/hosting/durable-extension) describes durable agent/workflow hosting.

Recovery: inspect the response status and the platform records above, then verify deployment composition and existing permissions with the owner. Do not grant permissions or consent merely to complete this exercise. Reset habitat to LOCAL.

Without your own deployment you can still do steps 1–2 and 7; steps 3–5 need an existing authorized hosted agent.

Not shown in this cut: the Foundry portal, and an independent read of the cloud Hub outside the agent.
