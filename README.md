# Caesarea Agentic Architecture Demo

A complete, stage-by-stage **agentic system in .NET**, built with C# and the **Microsoft Agent
Framework (MAF)** on Microsoft Foundry. The story: the fictional smart city of Caesarea runs a
deterministic Command & Control center — and capability by capability, an Operations Agent grows
inside it: reasoning, tools, sessions, knowledge retrieval, memory, skills, and MCP boundaries,
each added live at the flip of a presenter switch.

This repository is the companion code for two **Visual Studio Live! San Diego 2026** sessions —
but it is written to stand on its own: **if you want to learn how to build agentic systems with
MAF in C#, this codebase and its stage-by-stage documentation are for you.** Every capability is
a small, reviewable increment with the exact SDK code in a marked region, deterministic tests,
and a documented lecture beat explaining *why* it is built that way.

## Agentic C# — the video course

**Building C# Agentic Systems with MAF and Foundry**: a free, self-paced video course built on this repository.
- It has 17 lessons, from the deterministic city to hosting, evaluation and durable recovery.
- Each lesson has a companion lab.

Start at the [course page](video-course/README.md), or go straight to the [playlist on YouTube](https://www.youtube.com/playlist?list=PLZ_ujyH-n0JA).

## VSLive San Diego 2026 — Session Materials

You don't need to copy what's on the screen: this page is the permanent landing page for the slides, the
code, the book and everything that comes later. The QR code shown in both sessions points here.

| Session | Slides | Resources |
| --- | --- | --- |
| **W20** — The Agentic Revolution: From Code Builders to System Rulers (Wed, Sep 16) | [Slides (PDF)](https://github.com/alonf/CaesariaAgenticArchitectureDemo/releases/download/vslive-san-diego-2026/VSLive-SanDiego-2026-W20.pdf) | [Companion book](docs/companion-book.md) · [Specrew](https://github.com/alonf/specrew) (the spec-driven development loop) |
| **H08** — Developing Agentic Systems in .NET: From Concept to Code (Thu, Sep 17) | [Slides (PDF)](https://github.com/alonf/CaesariaAgenticArchitectureDemo/releases/download/vslive-san-diego-2026/VSLive-SanDiego-2026-H08.pdf) | [Demo stages](#the-cumulative-demo-stages) · [Demo runbooks](docs/runbooks/) · [Run locally](#run-locally) |

Both decks are live ([details and how to verify a download](docs/presentations.md)).

### Additional resources

- [The Agentic Revolution in .NET — companion book](docs/companion-book.md) (free PDF, 205 pages)
- [Architecture and implementation documentation](docs/)
- [Demo runbooks](docs/runbooks/) and [deployment](docs/deployment.md)

<p align="center"><img src="docs/presentations/qr-caesarea-repo.png" alt="QR code to github.com/alonf/CaesariaAgenticArchitectureDemo" width="180"><br><sub>Demo code, slides &amp; resources — github.com/alonf/CaesariaAgenticArchitectureDemo</sub></p>

## The lectures

### H08 — Developing Agentic Systems in .NET: From Concept to Code

*Thursday, September 17, 2026 · [session page](https://vslive.com/events/san-diego-2026/sessions/thursday/h08-agentic-systems.aspx)*

> Chatbots just talk; Agents act. We are leaving the era of passive AI assistants and entering the
> age of Agentic Systems — intelligent applications that perceive, plan, and execute complex
> goals. For the .NET developer, this is not just a new library; it is a fundamental architectural
> shift.
>
> In this practical, code-focused session, we will use C# and the Microsoft Agent Framework (MAF)
> to build robust, autonomous agents. We will move rapidly from theory to implementation, telling
> the story of a production-ready agent through its four essential components. We start by
> constructing the **Brain**, implementing reasoning loops, memory, and state management using
> standard .NET abstractions. Once the agent can think, we give it **Hands** to interact with the
> real world, using the MAF function call capability and the Model Context Protocol (MCP) to
> connect to APIs, databases, and local systems securely. As needs grow, we scale from a single
> agent to a **Team**, demonstrating how to orchestrate complex multi-agent workforces using
> patterns like Group Chat and Handoffs. Finally, we establish the **Habitat**, exploring diverse
> strategies for deploying stateful agents — whether self-hosted in ASP.NET Core and Azure
> Functions, or running on the fully managed Microsoft Agent Service (Foundry). We will conclude
> by securing this digital fleet with Agent 365, demonstrating the critical role of auditing and
> governance in the enterprise.

### W20 — The Agentic Revolution: From Code Builders to System Rulers

*Wednesday, September 16, 2026 · [session page](https://vslive.com/events/san-diego-2026/sessions/wednesday/w20-agentic-revolution.aspx)*

> We are standing at the event horizon of a vertical shift in software engineering. The transition
> from Generative AI to Agentic Systems is not just a platform upgrade; it is a fundamental
> rewrite of our profession, moving us from deterministic code builders to probabilistic "System
> Rulers." In this session, we will navigate the 2026 landscape where AI is no longer just a
> tool, but a universal employee that requires a new kind of governance. We will explore how to
> tame the chaos of "vibe coding" through Spec-Driven Engineering — a rigorous methodology in
> which natural-language specifications serve as the single source of truth for autonomous
> agents. Beyond theory, we will architect the complete solution using the Microsoft Agents
> Universe: designing in Foundry, deploying stateful resources via the Agent Service, and
> connecting tools with the Model Context Protocol (MCP). Finally, we will address the critical
> "Anti-Shadow AI" challenge, demonstrating how to secure your digital fleet with Entra ID and
> Agent 365.

## About the presenter

**Alon Fliess** is a **Microsoft Regional Director** (since 2010) and **Microsoft Foundry MVP**
(MVP since 2005) with over 30 years of experience in software architecture. As the **CTO and
Founder of ZioNet**, he specializes in Azure, AI integration, and scalable microservices systems.
A frequent speaker at major global conferences — including a featured lecture at **Microsoft
Build 2025** and serving as a Subject Matter Expert at the Microsoft Foundry booth at **Ignite
2025** — Alon is the author of *Architecting Scalable Solutions*, a recognized community leader,
and leads the Azure Israel developer community.

## Who this repository is for

Anyone learning to build agentic systems with the **Microsoft Agent Framework in C#**. The demo
grows one capability at a time, and each stage maps to a concrete MAF concept:

| Stage | MAF concept demonstrated |
| --- | --- |
| InvestigationAgent | `AIProjectClient.AsAIAgent(...)` + one `AIFunctionFactory` tool |
| Session | `AgentSession` serialize/deserialize — conversational context, safely stored |
| Knowledge | `TextSearchProvider` with on-demand function calling (RAG as a context provider) |
| Memory | A hand-written `AIContextProvider` — recalled cases as explicitly framed hypotheses |
| Skills | `AgentSkillsProvider` — progressive disclosure of documented, auditable procedures |
| McpTools | MCP server (`ModelContextProtocol.AspNetCore`) + runtime tool discovery (`McpClient`) |
| InteractiveInput | MCP Multi Round-Trip Requests — `InputRequiredException` + elicitation handler |
| Workflow | `Microsoft.Agents.AI.Workflows` — code-built graph (`WorkflowBuilder`) or declarative YAML (`DeclarativeWorkflowBuilder`), `RequestPort` approval gate, self-rendered diagram with the run's path, in-memory or checkpointed durability (`FileSystemJsonCheckpointStore`) |
| ToolApproval | `ApprovalRequiredAIFunction` — the model selects a protected capability and the framework intercepts it |
| MultiAgent | A second agent with its own permission boundary, consulted as a remote capability over MCP (a hand-written `[McpServerTool]` runs the agent, which classifies through `RunAsync<T>` structured output, and returns a sanitized, typed assessment as MCP structured content with an advertised output schema) |
| A2ADelegation | `Microsoft.Agents.AI.A2A` — a peer agent in another domain, discovered by its agent card and given a task (`A2ACardResolver`, `A2AAgent`) |
| Hosting | The Foundry hosted runtime (`AgentHost`, `AddFoundryResponses`) + `AddFoundryToolboxes` — the same agent code, platform-owned runtime and identity, with Work IQ reading the presenter's own Microsoft 365 |

Each stage has a build-and-design document under [docs/prompts/](docs/prompts/), the exact
lecture-slide code lives in named `#region` blocks (see the deck anchors in the docs), and
[docs/product-status/](docs/product-status/) records API-drift notes and review history.
[docs/runbooks/](docs/runbooks/) is the presenter's page per lecture: what runs live, what stays on
a slide, and what this demo does not have.

## The cumulative demo stages

The demo runs as one application with a presenter-controlled `DemoStage`:

- `DemoStage=Deterministic` — the Stage 0 smart-city system with no model or agent.
- `DemoStage=InvestigationAgent` — adds the first, intentionally minimal Caesarea Operations Agent.
- `DemoStage=Session` — adds conversational context (`AgentSession`), so a follow-up like
  **"Why?"** refers to the previous question. Session state is never the authoritative city state.
- `DemoStage=Knowledge` — adds on-demand organizational knowledge retrieval
  (`search_work_knowledge`), so **"Why?"** gets an evidence-grounded explanation citing the
  seeded work order WO-8732 and its technician note.
- `DemoStage=Memory` — adds case memory: closed investigations are recalled in later sessions as
  explicitly framed **hypotheses** (asking about the L-528 fixture recalls the closed L-417 case).
  Memory is never evidence: live state is still verified and real evidence still searched.
- `DemoStage=Skills` — adds documented procedures: the agent discovers `skills/*/SKILL.md`,
  loads one on demand (`load_skill`), and the investigation follows the expert-authored triage
  guide and the mandated Caesarea Incident Brief format. Edit the markdown, re-run, and the
  behavior changes — skills are auditable configuration, not code.
- `DemoStage=McpTools` — the Energy Hub serves `get_streetlight_state` over the Model Context
  Protocol at its own boundary, and a presenter toggle (`Tools: LOCAL / MCP`) switches the agent
  between the compiled-in function and runtime discovery. Same capability, same behavior, new
  boundary.
- `DemoStage=InteractiveInput` — the first write-capable tool: `restore_scheduled_mode` over MCP
  with **Multi Round-Trip Requests (MRTR)**. The tool pauses input-required for explicit operator
  approval and produces no side effect before the input arrives; deny and the state provably
  does not change.
- `DemoStage=MultiAgent` — a **second agent for a real boundary**. The Security Hub holds records the
  Operations Agent may not read (an architecture test pins that it has no route to them at all),
  so it consults a Security Operations Agent and receives a sanitized judgment while keeping
  ownership of the answer. Turn the consult off and the same question yields a thinner answer:
  the lamp is intentional, but the reason belongs to a domain that will not disclose it.
- `DemoStage=ToolApproval` — the third human-control point, and the reactive one: the agent may
  decide by itself to file a maintenance work item, and `ApprovalRequiredAIFunction` makes the
  framework intercept that call so a supervisor approves before it runs. MRTR was the tool asking,
  the workflow gate was a node we drew; here the model chooses and policy intercepts.
- `DemoStage=A2ADelegation` — a peer agent in **another domain**, discovered by its agent card and
  given a task over A2A rather than called as a tool. The workforce domain's work orders carry
  commercial and personal detail that may not cross, so its agent's extraction tool returns only a
  shareable projection — the sensitive fields are never selected into it. Ask the peer for the
  technician's labour cost and it does not refuse on policy; it answers that the cost is not visible
  in the records it can access. Stage 10's Security Agent *holds* the secret and must be stopped
  from saying it; this one was never given it. Context minimisation beats output sanitisation
  wherever it is achievable.
- `DemoStage=Workflow` — remediation becomes an **explicit workflow**: validate, policy, an
  operator-approval gate (a framework `RequestPort`) when a manual override would be cleared,
  execute, verify, and a maintenance work item when the correction does not hold. The agent stops
  writing and starts *requesting* the operation; the command carries the state revision it was
  decided on, so a picture that moved is refused rather than acted on. One step library runs under
  two definitions, switched live in Demo Director: the code-built graph, or
  `workflows/restore-remediation.yaml` executed by the C# declarative runtime and read from disk
  on every run. The host owns the approval and the invariants — deleting the gate from the YAML or
  forging its arguments cannot authorize a restore, and a file the runtime would partly skip is
  refused before it runs. Live steps stream to the Command Center and the diagram (generated from
  the graph, or derived from the YAML) colors the path the run took. A second switch sets the
  run's **durability**: in memory (a crash loses the run) or checkpointed to a file store outside
  the repository, so a run waiting for approval survives a kill of the Operations Agent and is
  resumed at the same gate — Demo Director's *Kill and restart Operations Agent* shows both.
- `DemoStage=Hosting` — the same Operations Agent, **hosted by Microsoft Foundry**. A switchboard
  toggle (`Habitat: LOCAL / FOUNDRY HOSTED`) routes the Command Center's question to the deployed
  agent: the platform owns the runtime, the endpoint and the agent's Entra identity, the Energy Hub
  it reads is the cloud one, and the work-order evidence comes from the presenter's **own OneDrive**
  through Work IQ — asked as the signed-in person, consent flow and all. The answer names Microsoft
  365 as its source of record, which the local simulated store never does. Requires the deployed
  half (see [docs/deployment.md](docs/deployment.md)); without it, the local demo is unchanged.

`CommandCenter.Api` owns the selected stage. `DemoScenario.Api` reads and changes it through that authoritative
boundary, so switching stages does not restart the application.

## Deploying

The demo runs entirely on a laptop under Aspire, needing nothing in Azure but a model deployment.
For the cloud half — the platform and the Foundry hosted agent — see
**[docs/deployment.md](docs/deployment.md)**: prerequisites, the one-time bootstrap script, the two
workflows, expected output at each step, teardown, and how to rebuild the whole thing from a clone.

## Architecture boundaries

- `EnergyHub.Api` owns authoritative lighting state — and serves its streetlight tool over MCP at `/mcp`.
- `SmartPole.Simulator.Api` simulates the physical/vendor system behind Energy Hub.
- `CommandCenter.Api` aggregates the deterministic operational view without calling SmartPole directly.
- `DemoScenario.Api` applies synthetic presenter scenarios.
- `OperationsAgent.Api` hosts one general, read-only **Caesarea Operations Agent**.
- `SecurityHub.Api` owns active security operations, including restricted detail.
- `SecurityAgent.Api` hosts the **Security Operations Agent** — the only service that may read the
  Security Hub, published to other domains as a consult capability.
- `WorkforceHub.Api` owns work orders, including the commercial and personal detail that may never
  leave the domain. Its full-record route serves the presenter's own view, and needs both the
  switchboard's caller name and a loopback connection - in a demo where every service is local,
  neither condition is a boundary on its own.
- `WorkforceAgent.Api` hosts the **Caesarea Workforce Agent** — the only service that may read the
  Workforce Hub, published to other domains over **A2A** with its own agent card. It receives only
  the shareable projection of a work order, so it cannot disclose what it never held.

The agent has no direct SmartPole access and no write capability below the InteractiveInput stage.
In that stage's window the single write tool (`restore_scheduled_mode`) exists only over MCP and
only behind an interactive operator approval — the tool pauses before any side effect. At the
Workflow stage even that is withdrawn: the agent asks the governed operation to start, and the
workflow owns validation, policy, approval, execution, and verification.
Deterministic Hubs keep operational authority at every stage: sessions are context, memory is
hypothesis, knowledge is evidence, and skills are procedure — the agent's answers cite which is
which.

## Configuration

```json
{
  "OperationsAgentApi": {
    "EnergyHubBaseUri": "https+http://energyhub-api",
    "FoundryProjectEndpoint": "https://<your-account>.services.ai.azure.com/api/projects/<your-project>",
    "ModelDeploymentName": "gpt-5.5",
    "AgentName": "Caesarea Operations Agent"
  }
}
```

Authentication uses `DefaultAzureCredential`; no key is stored. The agent is created in code with
`AIProjectClient.AsAIAgent(...)`. The API can start without an Azure credential; authentication is
required only when the operator asks the agent a question. Committed agent settings use a reserved
`example.invalid` endpoint so a clone never calls another developer's project. Set your own endpoint
and model deployment in the PowerShell session that starts Aspire; all three local agents need them:

```powershell
az login --tenant '<your-tenant-id>'
az account set --subscription '<your-subscription-id>'
$projectEndpoint = 'https://<your-account>.services.ai.azure.com/api/projects/<your-project>'
$modelDeployment = '<your-model-deployment-name>'
$env:OperationsAgentApi__FoundryProjectEndpoint = $projectEndpoint
$env:SecurityAgentApi__FoundryProjectEndpoint = $projectEndpoint
$env:WorkforceAgentApi__FoundryProjectEndpoint = $projectEndpoint
$env:OperationsAgentApi__ModelDeploymentName = $modelDeployment
$env:SecurityAgentApi__ModelDeploymentName = $modelDeployment
$env:WorkforceAgentApi__ModelDeploymentName = $modelDeployment
./scripts/Start-CaesareaDemo.ps1 -ProjectEndpoint $projectEndpoint
```

Replace every `<...>` value before running. Your signed-in identity needs access to that Foundry
project. If running `OperationsAgent.Hosted` directly on the laptop, also set
`$env:FOUNDRY_PROJECT_ENDPOINT = $projectEndpoint` and
`$env:MODEL_DEPLOYMENT_NAME = $modelDeployment`. The cloud release gets its configuration from your
GitHub environment and the Foundry runtime. Keep personal values in environment variables or .NET
user secrets, outside committed appsettings files.

## Run locally

Prerequisites, on any OS: the .NET SDK named in [global.json](global.json) (11.0.100 or a later
11.0 feature band); PowerShell 7 for the scripts; the Azure CLI, signed in to a tenant that holds
a Foundry project with a `gpt-5.5` deployment, for every stage past Deterministic. Nothing else is
installed for the core demo: Aspire 17.0.0 is pinned by the AppHost's hosting packages, and
`dotnet run` obtains its matching CLI/dashboard bundle on first launch. Allow that first download
to finish. A separate global Aspire installation is optional.
[docs/deployment.md](docs/deployment.md) lists what the cloud half needs on top.

```powershell
./scripts/Start-CaesareaDemo.ps1
```

For a per-user SDK installation, the startup script selects the installed .NET 11 SDK automatically.
Before other CLI commands, use `. ./scripts/Use-CaesareaSdk.ps1` in the same PowerShell session.
The optional [Durable Functions recovery rehearsal](docs/runbooks/durable-recovery.md) demonstrates
a persisted MAF conversation and supervised repair surviving a worker restart. It uses a separate
local host and preserves the earlier Stage 8 workflow.

See the [upgrade execution record](docs/product-status/net11-upgrade.md) for the tested dependency
set and the [Routines and Insights walkthrough](docs/runbooks/routines-and-insights.md) for the
new presenter-side tools. Published September slides and book remain historical editions.

One command, safe to run every time: it checks the per-machine setup - the hosted agent's project
endpoint in user secrets (resolved automatically from the GitHub environment or the Azure resource
group when missing) and the Azure sign-in the hosted call runs as - repairs what it can, reports
what it cannot as a warning naming the fix, and starts the Aspire AppHost. Nothing cloud-side is
required for the Deterministic stage. Agent stages need the model configuration above; the Hosting
stage's FOUNDRY HOSTED beat additionally needs the cloud deployment. Ctrl+C stops everything;
when that console is gone, or a build fails because a running service holds its DLL,
`./scripts/Stop-CaesareaDemo.ps1` stops the host, kills what survived and clears the Aspire CLI's
stale socket files. An explicit `-ProjectEndpoint`
replaces a previously stored hosted endpoint, for example when switching deployments.
`dotnet run --project .\Caesarea.AppHost` still works when the machine is already set up.

Use `DemoControl.Web` (the presenter switchboard) to pick a scenario and stage, then open
`CommandCenter.Web` and ask: **"Is streetlight L-417 on?"** — and follow the stage documents in
[docs/prompts/](docs/prompts/) for each lecture beat.

### macOS setup (VS Code)

Install the .NET SDK specified in [global.json](global.json): Arm64 for Apple Silicon or x64 for
an Intel Mac. Install VS Code and Microsoft's C# Dev Kit. Foundry Toolkit is optional for browsing
your Foundry project; the Deterministic stage needs neither Azure credentials nor a model.
Visual Studio 2026 is Windows-only; VS Code is available on both platforms.

```bash
git clone https://github.com/alonf/CaesariaAgenticArchitectureDemo.git
cd CaesariaAgenticArchitectureDemo
dotnet --version
dotnet dev-certs https --trust
dotnet dev-certs https --check --trust
dotnet restore
dotnet build
dotnet test --project Tests/Caesarea.Deterministic.Tests/Caesarea.Deterministic.Tests.csproj
dotnet run --project Caesarea.AppHost
```

Run these from your normal account, without `sudo`. Complete any macOS keychain/password prompt
yourself. Open the repository folder in VS Code and review/trust your checkout. If .NET 11 is
installed per user in `~/.dotnet11`, select it **before** the commands above:

```bash
export DOTNET_ROOT="$HOME/.dotnet11"
export PATH="$DOTNET_ROOT:$PATH"
dotnet --info
```

These exports affect the current terminal only. New terminals and VS Code launched from the Dock
may still discover an older Homebrew SDK. Check the C# extension's output as well as `dotnet --info`;
use the official SDK installer or configure the editor for your installation. Keep personal SDK
paths out of committed workspace settings. PowerShell 7 is needed for the `.ps1` convenience
scripts; the commands above work in zsh/bash.

If certificate setup reports permission denied under `~/.aspnet/dev-certs`, inspect ownership with
`ls -ld ~/.aspnet ~/.aspnet/dev-certs ~/.aspnet/dev-certs/https`. An earlier elevated SDK command
can leave these owned by root. Repair only the affected per-user directory, then rerun the trust
and check commands as your normal user. Do not disable certificate validation to hide the problem.
See Microsoft's [development certificate command reference](https://learn.microsoft.com/en-us/dotnet/core/tools/dotnet-dev-certs).

Use the **complete Aspire login URL printed in the terminal**, including its token. From its
resource list open Demo Control and Command Center. Select Deterministic for the first exercise.
Verify HTTPS independently in another terminal:

```bash
curl --fail --silent --show-error https://localhost:7089/api/energy/assets/L-417
```

The response is the Energy Hub's authoritative snapshot. For the Director's VS Code Attach/Detach
buttons, install this repository's Caesarea Demo Attach extension and reload VS Code; see
[the extension guide](tools/vscode-demo-attach/README.md). The four live IDE tests are opt-in;
ordinary test passes do not prove a live debugger session.

### Port conflicts and restarting Aspire

Run one AppHost for this checkout. Stop it with **Ctrl+C in its launching terminal** before
starting another copy. The public demo ports are stable; Aspire allocates the backend ports.
An `address already in use` error is a local listener conflict, not evidence of an Azure deployment
failure. Inspect the exact port in the failing resource's console log:

```bash
# macOS: replace 22119 with the port from the error
lsof -nP -iTCP:22119 -sTCP:LISTEN
```

```powershell
# Windows: identify the owning process before stopping anything
Get-NetTCPConnection -LocalPort 22119 -State Listen |
    Select-Object LocalAddress, LocalPort, OwningProcess
```

If it is a previous demo instance, stop that instance normally. On Windows, the repository's
`./scripts/Stop-CaesareaDemo.ps1` also cleans up orphaned demo processes. Do not kill all `dotnet`
processes: editors and other projects use them too. If an unrelated service legitimately owns a
fixed port, choose an unused port in the affected project's `Properties/launchSettings.json`.
Dashboard, OTLP and resource-service ports live in the AppHost's launch settings; do not assign
those ports to a city service. Restart the whole AppHost after changing configuration and use the
new URLs from its dashboard. Keep service discovery references instead of hardcoding backend ports.
See Aspire's [networking guidance](https://aspire.dev/fundamentals/networking-overview/)
and [troubleshooting guide](https://aspire.dev/get-started/troubleshooting/).

The durable recovery panel also uses Aspire discovery (`democontrol-web`) to reach this
AppHost's Director. A different application on port 5187 must not receive recovery requests.
If that panel returns 401 while the Director itself works, check the destination and the
`WithReference(demoControlWeb)` dependency before changing credentials or stopping another app.
This follows Aspire's [service-discovery configuration](https://aspire.dev/fundamentals/service-discovery/).

## Quality commands

The [ASSERT evaluation example](evaluation/assert_demo/README.md) adds the **Evaluation** stage:
reviewed L-417 behaviors, frozen baseline/governed comparisons, and a report combining model
judgments with actual tool, approval, and Hub outcomes. Start with
`./scripts/Invoke-AssertDemo.ps1 -PrepareOnly -Arm both`, then follow the guide for model setup.

```powershell
dotnet restore
dotnet format
dotnet build
dotnet test --project Tests/Caesarea.Deterministic.Tests/Caesarea.Deterministic.Tests.csproj
git diff --check
```

## License

Licensed under the [MIT License](LICENSE).
