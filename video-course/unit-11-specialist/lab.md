# Lab 11 — a specialist with a narrow disclosure boundary

**Video:** [Agentic C# · Lab 11](https://youtu.be/59vL7CxwGsI) · [all lessons (playlist)](https://www.youtube.com/playlist?list=PLZ_ujyH-n0JA)

Outcome: explain intentional daylight lighting without exposing the Security domain's operational detail. Allow 20 minutes. Book chapter 11. Local Windows services and simulated city, real model calls.

## Baseline and actual takes

OFF footage: `843e0d0`, correlation `018d185af432`. ON footage: `59017d7`, correlation `37dcf6567f6840ac933f3283b8ae1148`. The app was restarted and the fixture reapplied between takes. These are separate requests, not one continuous request. The new baseline corrects agent transport budgets; 471 automated tests passed, four opt-in live debugger tests skipped. The code walk in the video (`SecurityConsultCapability.cs`, `SecurityAssessmentAgent.cs`) was re-recorded on `3ba506a`, after the Security Agent moved to structured output (`RunAsync<SecurityClassification>`) and a structured MCP result; the live answer and trace read the same on both commits.

## How the two agents talk

The consult in this lab travels over **MCP**. `Services/SecurityAgent.Api/Program.cs` hosts an MCP server (`AddMcpServer().WithHttpTransport().WithTools<SecurityMcpTools>()`, mapped at `/mcp`) with one tool, `assess_lighting_requirement`. The Operations Agent is its MCP client (`SecurityConsultCapability.cs`), exactly as in Lab 07. The difference is what sits behind the tool: a second Agent Framework agent (`SecurityAssessmentAgent`) with its own instructions, context and data. The tool returns a typed `SecurityLightingAssessment` and, with `UseStructuredContent = true` on `[McpServerTool]`, advertises its output schema and returns it as MCP structured content (plus the same JSON as text). The agent's own prose does not cross the boundary: the agent answers through Agent Framework's structured output (`RunAsync<SecurityClassification>`, two selections from closed sets), and `SecurityAssessmentSanitizer` checks that classification against the same records the agent read.

Why MCP here: the question is narrow (does this area need lighting?), the answer must be a typed verdict that code can sanitize, and any MCP caller can reuse it. A tool is the right shape for that; it is not a statement about how long an MCP call may run.

This demo writes the tool by hand (`SecurityMcpTools.cs`, about fifteen lines). Agent Framework's one-line export, `McpServerTool.Create(agent.AsAIFunction())`, is the quick path, and the way to reach a caller that speaks only MCP. The options for publishing an agent over MCP:

| Option | Input | Output | Checked against the records? | Good for |
|---|---|---|---|---|
| One-line export (`McpServerTool.Create(agent.AsAIFunction())`) | One free-text question | The agent's reply, as text | No | A general assistant whose reply is the product |
| + MCP tool options | Same | Text, plus read-only hints and an output schema | No | The same, better described |
| + agent run middleware | Same; the area must be parsed from the question | Text that middleware can replace | Yes, in middleware | Reusing the export while adding context and checks |
| + MCP call filter | Same | A rewritten result | Only what the protocol sees | Policy across many tools |
| **Hand-written tool (ours)** | One area name | A typed, structured result | Yes, against the same snapshot the agent read | A narrow question across a security boundary |

The Security agent reads restricted records, so a caller should neither get an open prompt into it nor get its prose back. The rule: use the one-line export when the agent's reply is the product; write the tool by hand when the boundary needs a typed, checked contract.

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

## Walkthrough

1. Director → **Multi-Agent** under **Security Operation** → confirm. Keep local habitat and **Consult OFF**.
2. Main application → **Walkthrough** → **Why is L-417 on during daylight? (new session)**. Expect intentional lighting from an external directive, without private operational attribution. Save the Hub snapshot.
3. Director → **Consult ON**. Ask the same question again in a new session.
4. Inspect **Capability trace**: `assess_lighting_requirement` must actually run. Inspect **Consulted specialist**, its identity, area, verdict, deadline, recommendation and details-withheld explanation.
5. Independently fetch the Hub again. Compare revision and last-command correlation; both must be unchanged by consultation. Expected: `reportedIsOn=true`, `effectiveTargetIsOn=true`, `operationContext.requiresLighting=true`, `isAnomalous=false`.

```bash
curl --fail --silent --show-error https://localhost:7089/api/energy/assets/L-417 > hub-state.json
```

Successful ON evidence is under `../production-batch/evidence/11-fixed-*`: before/after revision 3 and scenario receipt `7dd7691e4c6f4be9b1708773ed35d535`. Four outer tool calls/four outer model round trips. Specialist logs separately show restricted read and sanitized completion.

## Source investigation

- `Services/OperationsAgent.Api/Services/Capabilities/SecurityConsultCapability.cs`: stage/switch gate, MCP discovery, named-tool adoption and correlation.
- `Services/SecurityAgent.Api/Services/SecurityAssessmentAgent.cs`: one snapshot, bound area, separate instructions/tool/model run; `RunAsync<SecurityClassification>` returns a typed classification, `SecurityClassification.TryRead` fails closed (an unreadable reply is a missing classification), and `SecurityAssessmentSanitizer.Sanitize` produces the disclosed result from the records, keeping the agent's reason code and recommendation only where the records support them.
- `Services/SecurityAgent.Api/Services/SecurityClassification.cs`: the type whose JSON schema Agent Framework sends as the response format.
- `Services/SecurityAgent.Api/Services/SecurityMcpTools.cs`: the advertised tool returns the sanitized assessment as MCP structured content (`UseStructuredContent = true`) with an output schema.
- `Services/SecurityHub.Api/Services/CallerIdentity.cs`: local demonstration caller header; do not present this as authenticated production identity.

## Failure and recovery

The first ON take failed because the default 10-second HTTP attempt timeout could cancel a specialist with a 45-second execution budget. Commit `59017d7` replaces that client pipeline with bounded 50-second attempt/55-second total limits and disables unsafe POST retries. The new completed take is a separate run. The configured specialist default is 45 seconds; if changing that configuration, review caller budgets too. This is a local client-policy mismatch, not evidence of a cloud deployment failure. A paused debugger can still exceed transport budgets.

If no specialist result arrives, preserve the limited authoritative explanation, inspect correlation across both services, detach any debugger, and retry the read-only consultation. Do not infer permission to restore lighting. Reset through Director → Multi-Agent; this reapplies the fixture and turns consult OFF.

## Pause and investigate

- Which lighting facts are available before consultation?
- Where does model judgment stop and deterministic policy begin?
- Can a model request a different area from the snapshot-bound tool?
- Why is a second agent justified here, and when would a deterministic projection be sufficient?
- Which of the four ways would you choose if Security were a library in the same process? If another city owned it?
- What would the Operations Agent receive if `SecurityMcpTools` were replaced by `McpServerTool.Create(agent.AsAIFunction())`?
- Why does the outer trace not measure all model calls inside the specialist?
- What authentication and service authorization would replace the local header in a deployed system?
