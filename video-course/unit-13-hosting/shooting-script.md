# Lab 13 — hosting: local and Foundry habitats

Fresh Windows take recorded 2026-11-27 with a clean, profile-less browser; code baseline `4e5a6d3`. Synthetic narration. Hosted agents, toolboxes and Work IQ are preview features. The hosted run completed but retrieved nothing through Work IQ; the lesson says so. Terminal-style cards typeset real output with identifiers masked.

## 01 — Lab 13: hosting, and three terms
**Picture:** Lab title card, then the local-versus-hosted comparison card; the three definitions appear as they are spoken.

**Narration:** Lab thirteen: hosting. The earlier lessons changed what the agent can do. Hosting changes where its code runs, and who operates that runtime. Three terms first. A habitat is this demo's word for the place where the agent runs: a process on this laptop under Aspire, or a container that Microsoft Foundry operates. A toolbox is a Foundry resource that serves a managed set of tools to an agent. Work IQ is one such tool: it reads Microsoft 365 content as the signed-in person. Hosted agents, toolboxes and Work IQ are preview features, so names and behavior may change. We deploy nothing in this lesson. We ask one question in both habitats and read what really comes back.

## 02 — Prepare: select Hosting and confirm
**Picture:** Director: select beat 13, confirmation dialog, Confirm, ready banner, stage notes.

**Narration:** In Demo Director the stage is still Deterministic. Select beat thirteen, Hosting. The director asks for confirmation. It lists one change: set the stage to Hosting. Below that it lists what the presenter arranged beforehand: a deployed hosted agent, and a work order in OneDrive. Confirm. The banner reports that the stage is set and Hosting is ready to present. Selecting the stage deploys nothing, and it does not switch the habitat. One caution. The stage notes on screen describe the fully configured path, where Work IQ retrieval succeeds. That is the plan. It is not what we observe in this run. The evidence is what our run returns.

## 03 — Local habitat: the simulated source
**Picture:** Command Center: Local habitat badge, ask about work records, answer, capability trace.

**Narration:** Open Command Center. First collapse the durable recovery panel; it belongs to a later lesson. The badge says Local habitat. Ask about L four seventeen's work records. This is a real model call by the local agent. The answer names work order W O eight seven three two, and it states where the record lives: simulated work knowledge. It also cites the technician note: the light was left on for verification after maintenance. The capability trace shows one tool call, search work knowledge, over two model round trips, and both records are marked as cited. This explains the lamp. It is not a command receipt, and the lamp is still on.

## 04 — Switch the habitat to Foundry Hosted
**Picture:** Director switchboard: Agent Habitat card, LOCAL selected, click FOUNDRY HOSTED, selection moves.

**Narration:** Back in Demo Director, scroll to the Agent Habitat card. Local, Aspire is selected. Now select Foundry Hosted. The selection moves, and the label in the corner changes to Foundry hosted. From now on the work-records question goes to the deployed agent, and our own Azure sign-in travels with the call. Nothing else moved: the laptop Energy Hub and the local tools stay where they are.

## 05 — Foundry Hosted: the same question
**Picture:** Command Center: Foundry-hosted badge, same button, hosted answer, footer, laptop map.

**Narration:** In Command Center the badge now says Foundry-hosted. The subtitle under it, Work IQ asks as you, states the design intent. Ask the same question. In this take the hosted call took about fifteen seconds; the wait is cut. Read the hosted answer. It says: I can't answer that from the available tools in this session. Its investigation procedure requires a search of the work records, but no Work IQ or maintenance-record search tool was available to it. So it names no work order, and it invents no facts. That is the behavior we want: missing evidence stays missing. The footer is careful too. It says the habitat label does not establish retrieval, and it gives a response identifier for this hosted run. Meanwhile the map still shows the laptop city, with the lamp on. The hosted agent reads a different, deployed Hub.

## 06 — Ask the platform: agent record, toolbox, direct call
**Picture:** Three real-output cards (masked), then Director: habitat back to LOCAL.

**Narration:** Why was the tool missing? Ask the platform. These cards show abridged real output. With an Azure command line token, read the agent record from the Foundry project. Kind: hosted. Latest version thirteen, status active. The container speaks the Responses protocol, with one CPU and two gigabytes of memory. And one environment setting names the Work IQ toolbox, so the tool is configured. Next, ask that toolbox for its tools, as the same signed-in person. The initialize call succeeds. The tools list call fails: connection resolution failed, forbidden. For this caller the toolbox listed no tools. That matches the agent's answer: no such tool was available to it. I did not grant a permission or a consent to make the demonstration pass. That decision belongs to the tenant owner. Finally, a direct call to the agent endpoint shows the trace: load skill, then get streetlight state. The cloud Hub reports the lamp off, with no override. That is the hosted city, not the laptop. Return the habitat to Local before the next lesson.

## 07 — Read the hosting boundary in C sharp
**Picture:** Real source lines of OperationsAgent.Hosted/Program.cs: toolbox registration, tool list, protocol.

**Narration:** Open OperationsAgent.Hosted, Program. The Work IQ toolbox is registered only when its setting is present. Registration is configuration; it is not authorization. Tonight's forbidden answer came from the platform, not from this code. The agent's own tool list holds exactly one function: get streetlight state. Approvals, workflow and the repair command are not composed here, so this habitat cannot write. Last, Add Foundry Responses and Register Protocol expose the Responses contract the platform calls. The comment about the hosting package version describes this repository today; check the current release before you copy it.

## 08 — Pause, compare and investigate
**Picture:** Exercise card, then the Investigate card with the four spoken questions.

**Narration:** Pause and do the exercise. Ask the work-records question in the local habitat, and note the provenance label. If you have an authorized hosted deployment, switch the habitat and ask again. Keep the response identifier, read the agent record, and say what is configured and what is authorized. Return the habitat to Local before the next lab. Then investigate four questions. One: which code is shared, and what did the hosted composition omit? Two: what would prove that a specific document was read? Three: why can the cloud answer and the laptop map differ? Four: what changes when a delegated tool runs with no user present?
