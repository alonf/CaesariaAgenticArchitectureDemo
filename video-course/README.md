# Agentic C# — Building C# Agentic Systems with MAF and Foundry

I am **Alon Fliess**, a software architect. I have been developing software for more than 40 years, and professionally for 30. I am a Microsoft Foundry MVP, a Microsoft Regional Director, and the CTO and founder of ZioNet. I have spent my career building C# and .NET systems.

This free course is what I would want a C# team to know before it builds its first agentic system, or adds agents to a system it already runs.

## Who should watch, and why

The course is for C# and .NET developers, architects and technical leads. You need no prior agent experience.

Agents are easy to demo and hard to get right. A model that answers well in a chat window can still act on stale data, claim a repair that never happened, or reach something it should never touch. This course teaches you to build agents that:
- read the system's own state;
- act only through narrow, approved paths;
- can be shown to have done what they claim.

## What you will learn

The course covers more than an API tour. For each capability it answers three questions:

- **When:** does this problem need an agent at all?
- **Why:** which mechanism fits? The course compares the options against each other:
  - a function tool or an MCP server;
  - a free agent or a planned workflow;
  - an approval in code or in the framework;
  - your own host or a Foundry hosted agent.
- **How:** build it in C# with the **Microsoft Agent Framework** and **Microsoft Foundry**, then verify it against the running system. The course covers:
  - tools, sessions, knowledge, memory and skills;
  - MCP, operator input and runtime approval;
  - workflows, specialist and peer agents (A2A);
  - hosting, evaluation and durable recovery.

## Why see the code when an agent writes it?

Today, much of our code is written by a coding agent. Someone still has to decide what to ask for, judge what comes back, and notice when the agent made a choice it should not have made. When a coding agent decides for us, we humans still carry the responsibility.

You can only instruct, observe and review what you understand. That is why this course opens the mechanism:
- the API calls, the context the model receives, and the tool call it selects;
- the state the system records, in the debugger and in the code.

## How the course works

The course grows one application: the fictional smart city of Caesarea.
- The city starts as an ordinary, deterministic C# system.
- An Operations Agent is added to it, capability by capability.
- Every lab runs the real code in this repository and checks the result against the system's own state, not against the model's answer.

**Watch:** [the Agentic C# playlist on YouTube](https://www.youtube.com/playlist?list=PLZ_ujyH-n0JA).
**Code:** this repository at the course release tag, [`course-agentic-csharp-v1`](https://github.com/alonf/CaesariaAgenticArchitectureDemo/tree/course-agentic-csharp-v1), so the code you clone is the code in the videos.

## Lessons

Each video has a companion lab, with steps, checkpoints, a reset and questions to investigate. Captions are included.

| # | Lesson | Length | What it needs | Companion lab |
| --- | --- | --- | --- | --- |
| 00 | [Introduction: the course, the city, the architecture, your first debug session](https://youtu.be/xKTMY1iGhI0) | 35:54 | .NET SDK; a Foundry model for the AI part | [Unit 00](unit-00-agentic-csharp/lab.md) |
| 01 | [Deterministic foundation: operate and verify](https://youtu.be/PmEIG04G8G0) | 12:22 | Local only, no model | [Lab 01](unit-01-deterministic-foundation/lab.md) |
| 02 | [The first function tool](https://youtu.be/dD-35sUb0_w) | 08:02 | Foundry model | [Lab 02](unit-02-agent-tool/lab.md) |
| 03 | [Sessions and current truth](https://youtu.be/v7FrEfOgGjA) | 05:37 | Foundry model | [Lab 03](unit-03-sessions/lab.md) |
| 04 | [Knowledge and missing evidence](https://youtu.be/oOAsvQQAyLc) | 05:24 | Foundry model | [Lab 04](unit-04-knowledge/lab.md) |
| 05 | [Case memory as a lead](https://youtu.be/vNMLtg6__gY) | 04:57 | Foundry model | [Lab 05](unit-05-memory/lab.md) |
| 06 | [Skills as procedural context](https://youtu.be/4e0HDLPkndw) | 04:40 | Foundry model | [Lab 06](unit-06-skills/lab.md) |
| 07 | [MCP: the same capability across a service boundary](https://youtu.be/EoQHiV1QHWU) | 04:28 | Foundry model | [Lab 07](unit-07-mcp/lab.md) |
| 08 | [Tool-requested operator input](https://youtu.be/IEZCHRTQpI4) | 05:38 | Foundry model | [Lab 08](unit-08-interactive-input/lab.md) |
| 09 | [Workflow: a planned path, in code or in YAML](https://youtu.be/SSg57ybY9A8) | 15:25 | Foundry model | [Lab 09](unit-09-workflow/lab.md) |
| 10 | [Runtime tool approval: verify the one write](https://youtu.be/W0AlOOuVqis) | 06:22 | Foundry model | [Lab 10](unit-10-tool-approval/lab.md) |
| 11 | [A security specialist behind a narrow boundary](https://youtu.be/59vL7CxwGsI) | 10:09 | Foundry model | [Lab 11](unit-11-specialist/lab.md) |
| 12 | [A2A: discover and consult a peer agent](https://youtu.be/EDoZqMl42D0) | 07:53 | Foundry model | [Lab 12](unit-12-a2a/lab.md) |
| 13 | [Hosting: local and Foundry habitats](https://youtu.be/aEXRq0Avy1g) | 12:30 | Foundry hosted agent (deployed with `azd`); your own Microsoft 365 tenant for Work IQ | [Lab 13](unit-13-hosting/lab.md) |
| 14 | [Evaluation: does the agent still behave?](https://youtu.be/TSE7rvwCDEA) | 10:44 | Foundry model; Python for ASSERT; Foundry evaluations | [Lab 14](unit-14-evaluation/lab.md) |
| 15 | [Durable recovery: a pending repair survives a crash](https://youtu.be/kgJfdia52Do) | 07:41 | Foundry model; Docker; Azure Functions Core Tools | [Lab 15](unit-15-durable-recovery/lab.md) |
| 16 | [The journey and your next step](https://youtu.be/6bwj8ANK1Og) | 09:36 | Nothing to run: a design exercise for your own system | [Exercise](unit-16-summary/lab.md) |

Total: about 2 hours 47 minutes.

## Before you start

- **Tools:**
  - Git and PowerShell 7;
  - the .NET SDK selected by [`global.json`](../global.json);
  - VS Code (Windows, macOS, Linux) or Visual Studio 2026 (Windows).

  See [Run locally](../README.md#run-locally) in the root README.
- **Lab 01** runs entirely on your machine.
- **From Lab 02 on**, the agent calls a model. You need:
  - an Azure subscription;
  - a Microsoft Foundry project with a chat model deployment;
  - an Azure CLI sign-in.

  Authentication uses your sign-in, and no key is stored. Lab 02 shows where to put your endpoint.
- **Lab 13** deploys a Foundry hosted agent and connects Work IQ to your own Microsoft 365. The lab's setup table lists:
  - each step and the script that does it;
  - who must run it, because consent needs a Global Administrator once;
  - how to tell when the setup is not met.
- **Lab 15** needs Docker and Azure Functions Core Tools for the local Durable Task emulator. See the [one-time setup](../docs/runbooks/durable-recovery.md).

## Cost

- **Pay-as-you-go:** model calls and Foundry evaluations are billed per token. A full pass through the labs is a small amount of usage.
- **Hosted agents (Lab 13):** billed for the compute of each active session; idle sessions are released.
- **Remove what you create:** delete your resources when you finish (see [Deploying](../README.md#deploying)). Check current prices for your region in the Azure pricing pages.

## About the narration

The narration uses a synthetic Azure AI Speech voice. Alon Fliess wrote the course, the scripts, the code and the demos. Every screen recording shows real runs of this repository.

## Going further

- *The Agentic Revolution in .NET*, the [companion book](../docs/companion-book.md) (free PDF).
- *Architecting Scalable Solutions*, my software architecture book: course participants get it at a discount with the [AgenticCSharp coupon](https://leanpub.com/the-software-architecture-book/c/AgenticCSharp).
- [Architecture and stage documentation](../docs/) and [demo runbooks](../docs/runbooks/).
- [Architecture skills](https://github.com/alonf/agentic-architecture-skills).

## For maintainers

This folder also holds the tooling that produced the videos. The video files themselves are not in the repository.

| What | Where |
| --- | --- |
| Narration, shots and edits | Each unit's `shooting-script.md`, `shots.json` and `teaching-edits.json` |
| The build | `build_course_lab.py` |
| How to edit and render | [production-batch/pipeline-notes.md](production-batch/pipeline-notes.md) |
| Revision history | [production-batch/revision-summary.md](production-batch/revision-summary.md) |
| Internal review index | [review-index.md](review-index.md) |
| Release plan | [production-batch/release-plan.md](production-batch/release-plan.md) |
