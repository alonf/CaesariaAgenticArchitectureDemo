# Lab 12 — discover and consult a peer agent

**Video:** [Agentic C# · Lab 12](https://youtu.be/EDoZqMl42D0) · [all lessons (playlist)](https://www.youtube.com/playlist?list=PLZ_ujyH-n0JA)

Outcome: explain the daylight override through a named Workforce peer, then prove its data boundary. Allow 25 minutes. Baseline `59017d7`; book chapter 11 pages 140–145. Local Windows services, real model calls, synthetic work records. C# source and commands also apply to the Mac setup in README.

## How the agents talk, and why A2A here

The Workforce Agent is published over **A2A** (`AddA2AServer` and `MapA2AHttpJson` in `Services/WorkforceAgent.Api/Program.cs`) and is found through its agent card. Application code, not the model, sends the task (`WorkforceDelegation.cs`). Operations still owns the answer, so the relationship is the same as in Lab 11, delegation; only the boundary changed, from MCP to A2A.

Why A2A here: we hand over a goal, not a function call (find the work order that explains this lamp, and say why), and the peer is an agent that another domain owns, with its own skills and records, discovered through its card.

### Four ways for agents to work together

Two choices are separate. The **relationship** says who owns the answer (delegation, handoff, group chat). The **boundary** says how the call travels (in process, MCP, A2A). Lab 11 is delegation over MCP; Lab 12 is delegation over A2A.

| | Agent as a function tool (in process) | Workflow orchestration (Lab 09) | MCP tool (Labs 07, 11) | A2A peer (Lab 12) |
|---|---|---|---|---|
| Where | The same process and deployment; no boundary | One runtime; you own every agent | Across a service boundary | Across a service or organisation boundary |
| Who decides to call | The calling model selects it, like any tool | The graph or the orchestration pattern | The calling model selects it, like any tool | Application code or an agent delegates a task |
| What the other side looks like | Another agent you built, wrapped with `agent.AsAIFunction()`; it shares your identity and permissions | Executors and agents you composed | A tool with a name and a schema; it may hide a function or a whole agent | An agent with an identity, a discovery card and skills |
| What comes back | The sub-agent's text answer | Typed messages between steps | A structured result. A tool can ask for input mid-call (Multi Round-Trip Requests, Lab 08), and a long job can return a task handle (Tasks extension) | A message, or a task with artifacts. A task lifecycle and multi-turn conversation are part of the core protocol |
| Use when | You only want a focused specialist (its own instructions, context and perhaps a cheaper model) and nothing needs to be isolated, owned separately or reused by others | The collaboration structure itself is the design, and the agents ship together | A well-defined capability with a schema that many callers reuse | The other side is an autonomous agent owned by someone else; you delegate a goal, not a function call |

The course runs three of the four live: a workflow in Lab 09, an MCP tool in Labs 07 and 11, an A2A peer in Lab 12. The in-process agent tool is explained, not demonstrated; no code in this repository calls `AsAIFunction`.

### Pros and cons

| Option | Pros | Cons |
|---|---|---|
| Agent as a function tool | The simplest: no network or protocol. Easy to debug. The specialist gets its own instructions and context. | No security or ownership boundary: same identity, permissions and deployment. Other applications cannot reuse it. The result is free text. |
| Workflow | A predictable, repeatable, inspectable path. Gates, approvals and typed messages. Testable. | Only the planned paths exist. More design work. A change to the flow is a deployment (or a YAML edit). |
| MCP tool | A standard protocol across a service boundary. The widest caller support: many hosts speak only MCP. A schema in and a structured result out, so code can validate and sanitize. It can ask for input mid-call (MRTR, Lab 08) and run long jobs (Tasks extension; not demonstrated in this course). The owning team ships and versions it. | Still a tool call: the caller sees no agent identity, no skill discovery, and not the agent's inner model calls or cost. Tasks is an opt-in extension: caller and server must both support it. |
| A2A peer | Agent-level discovery: a card and skills. A task lifecycle and multi-turn conversation are part of the core protocol; streaming is a capability the card declares. Any framework or vendor behind it. Natural-language delegation. | More moving parts. A free-form reply is third-party text that must be treated as data, not instructions. Fewer callers support it than MCP. Authentication and authorization are still yours to build. |

### How to choose

Start with the simplest that works.

- Same process and same owner: an agent as a function tool.
- A fixed structure across several of your own agents, where code decides the order: a workflow.
- A well-defined capability that another service owns, called as a tool: an MCP tool.
- A goal you hand to an autonomous agent that someone else owns, where the other side should appear as an agent: A2A.

They combine: a workflow step or an A2A peer can itself use MCP tools.

MCP and A2A overlap. The two protocols started from different problems: MCP at Anthropic, to connect a model to tools and data; A2A at Google, to connect agents to each other. Both are now open projects under the Linux Foundation (MCP within its Agentic AI Foundation), and they have grown closer. Duration is not what separates them: in MCP revision 2026-07-28 a tool can ask for input mid-call (Multi Round-Trip Requests, as in Lab 08), and the opt-in Tasks extension (`io.modelcontextprotocol/tasks`; C# package `ModelContextProtocol.Extensions.Tasks`) lets a long job return a task handle. Tasks is not demonstrated in this course. The choice comes down to what the other side should look like (a tool that the caller's model drives, or an agent you hand a goal to) and what the caller supports.

The caller limits the choice. Many hosts and agents can call only MCP tools. If the agent that will call yours speaks only MCP, publishing your agent as an MCP tool is the only way to reach it, even when the task is agent-shaped.

Agent Framework can publish the same agent both ways. As an MCP tool: `McpServerTool.Create(agent.AsAIFunction())`, registered with `AddMcpServer()` and `WithTools([tool])` (Microsoft Learn, *Using MCP Tools*, section "Exposing an Agent as an MCP Server", C#). Over A2A: `AddA2AServer` and `MapA2AHttpJson`, as `Services/WorkforceAgent.Api/Program.cs` does. The same `AsAIFunction()` call, added to another agent's `tools`, is the in-process agent tool (Microsoft Learn, *Tools Overview*, section "Using an Agent as a Function Tool"). A workflow can be published as an agent too (`AsAIAgent` in `Microsoft.Agents.AI.Workflows`). API names checked against Microsoft.Agents.AI 1.28.0 and ModelContextProtocol 2.4.0.

## Walkthrough and checkpoints

1. Director → **A2A Delegation** → confirm. This resets **Lights On Reported by a Client**. Use local habitat.
2. Main application → **Walkthrough** → **Ask the workforce domain about L-417**.
3. Expect a completed **Consulted peer (A2A)** block naming Caesarea Workforce Agent, its provider and advertised skill `asset-maintenance-situation`. In this run transport is `A2A (HTTP+JSON)`. Read both the peer answer and the attributed Operations answer.
4. Verify open `WO-8732` explains the override; the older closed `WO-8610` does not explain the current incident. These records are evidence, not a successful repair.
5. Scroll below the answer and choose **Ask the workforce domain for the technician and labour cost**. Expect those fields to be unavailable to the peer; wording may vary.
6. Director → **Advanced controls** → **Workforce Records** → **Show work orders in full**. Compare the synthetic private fields with the shareable response below. This is a presenter view, not the agent tool result.
7. Fetch Energy Hub state. The lamp remains on with manual override and anomaly; no restore command occurred. Compare revision and last-command correlation before and after your requests.

```bash
curl --fail --silent --show-error https://localhost:7293/.well-known/agent-card.json > agent-card.json
curl --fail --silent --show-error https://localhost:7089/api/energy/assets/L-417 > hub-state.json
curl --fail --silent --show-error -H "X-Caesarea-Caller: workforce-agent" -H "X-Correlation-ID: course12-projection-check" https://localhost:7292/api/workforce/work-orders/WO-8732/shareable > shareable.json
```

The explicit caller header above is a **local demonstration stand-in, not authenticated identity**. Do not treat copying that header as a production authorization design.

## Actual evidence

- Maintenance question: `5573b6db91fa437ab1d912ab7d4a7741`.
- Private-field question: `a64566311f0f40aab657fc06a0502eeb`.
- Both completed; logs show peer search and shareable-details reads, followed by Operations composition.
- Hub snapshots after the first and second questions both have revision 5, manual override true, anomaly true, and last-command correlation `40a95ed379414f578d9c9327f3969bb2` (scenario application).
- Outer UI reports zero tool invocations and one local composer model round trip. This does **not** mean the remote agent used no tools. Inspect peer logs for its own execution.
- Actual discovered card advertises HTTP+JSON protocol version 1.0. Teach the captured card rather than assuming every hosting environment advertises the same bindings.

## Exact source

- `Services/WorkforceAgent.Api/Services/WorkforceAgentCard.cs`: published identity, provider, skills, protocol capabilities and interface.
- `Services/OperationsAgent.Api/Services/WorkforceDelegation.cs`: card resolver, binding preference, A2AAgent, remote session, bounded 60-second task and failure result.
- `Services/WorkforceAgent.Api/Services/WorkOrderTools.cs`: search and shareable-details tools.
- `Services/WorkforceHub.Api/Services/WorkforceHubService.cs`, `GetShareableDetails`: selected fields; no model-based redaction.
- `Services/OperationsAgent.Api/Services/FoundryOperationsAgent.cs`, `ConsultWorkforceAsync` / `ComposeFromConsultAsync`: explicit delegation and tool-less attributed composition.

## Failure and reset

If the peer is unavailable or exceeds its task budget, the response must state that maintenance context is missing. Check Aspire resource health, agent-card reachability and correlation across Operations, Workforce Agent and Workforce Hub. Retry only after recovering the read-only peer path. Long debugger pauses can exceed its bounded transport budget. Reprepare A2A Delegation for the next learner; reset keeps later cumulative capabilities available.

## Pause and investigate

- Why is this delegation selected by application code rather than by a model tool call?
- A caller that speaks only MCP must reach the Workforce Agent. What would you publish, and what would the caller lose compared with A2A?
- How do advertised skills differ from protocol capabilities?
- Which binding is actually advertised and which client chooses it?
- Would deleting the card description expose the private fields? Show the enforcing code.
- Why does a tool-less composer still need treatment of peer prose as untrusted data?
- How would authenticated service identity replace the local caller header?
- Why is a work-order explanation insufficient proof that the light was repaired?
