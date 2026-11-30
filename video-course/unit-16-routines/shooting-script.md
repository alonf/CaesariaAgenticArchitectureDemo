# Optional Lab 16 — Routines: activation is not authority

Re-cut 2026-11-27; code baseline `4e5a6d3`. Preparation lesson: no routine was created, enabled or dispatched. Every terminal-style card typesets real command output from 2026-11-27 with identifiers masked; code cards show real repository lines. Foundry Routines and the `azure.ai.routines` azd extension are preview. Synthetic narration.

## 01 — Lab 16: what a routine is
**Picture:** Lab title card, the manifest, installed azd extensions, `azd ai routine --help`, scope card.

**Narration:** Lab sixteen: Routines. Until now an operator started every investigation. A Foundry routine pairs a trigger with an action: a timer, a schedule or an event invokes an agent with a stored prompt. Routines are a preview feature. The commands come from an A Z D extension named azure A I routines. You add it with A Z D extension install. On this machine it is a beta build. The status column says Incompatible only because the newer extension releases need a newer A Z D than this one. Its help text says Preview, and it lists the verbs we care about: create, show, enable, disable, dispatch, and run for the run history. A routine decides when an agent is invoked. It never decides what the agent may change. One thing up front: this is a preparation lesson. No routine was created or run, and you will see exactly what stopped us.

## 02 — The manifest: trigger, target, prompt
**Picture:** Real manifest with moving highlights, then the hosted agent's tool list.

**Narration:** Open deployment, routines, lighting investigation dot json. The trigger is a timer with one future moment; the date here is a placeholder. The action invokes an agent through the Responses protocol; the agent name is a placeholder too. The input is the stored prompt. It asks for the current Hub state and a bounded recommendation, and it excludes remediation, approval and work items. Those words state intent. They do not enforce anything. Enforcement is the deployed composition: the hosted agent's tool list holds one function, a state read. There is no repair tool to call, whatever the prompt says.

## 03 — The wrapper script and its dry run
**Picture:** Real script lines, then real WhatIf output and the past-time rejection.

**Narration:** The management script wraps the extension. For Create it first asks Should Process; with What If it returns right there, before any network call. Otherwise it fills the agent name and the time into the manifest, and it always passes enabled equals false. A new routine starts disabled. Now the real dry run, with the real project endpoint masked. The output says What if: performing the operation Create disabled routine. Nothing was created. Then pass a time in the past. The script rejects it locally: Create requires an agent name and a future time. Both checks ran on this machine only. They say nothing about permissions, the service or execution.

## 04 — The first cloud step stops at sign-in
**Picture:** Real Show failure, the azd token error, then the script header beside the deployed agent record.

**Narration:** The first real cloud step is Show: does the routine already exist? It fails. The extension reports get routine, and the A Z D credential asks for a new login. Asking A Z D for a Foundry token gives the reason: the multi-factor authentication for this sign-in has expired, and policy requires a fresh interactive sign-in. That is where an unattended helper must stop. A script, or an assistant, must not answer a multi-factor prompt for a person. So no routine was created, enabled or dispatched. And this error is not evidence that the project has no routines. There is a second finding. The script's header says the target must be the read-only composition with the Work IQ toolbox unset, because an unattended run has no signed-in user. The deployed agent's record shows that the toolbox is set. So the owner must first choose the target and review the identity that the routine will use.

## 05 — What a real run still has to show
**Picture:** Runbook command block with moving highlights (not run).

**Narration:** After a fresh sign-in, the runbook sequence is short. These commands were not run in this lesson. Create, then Show, to confirm the routine exists and is disabled. For a rehearsal, Dispatch fires it once; acceptance is not completion. Runs lists the run with its real status. Then read the Hub again and confirm that the lamp did not change. Enable only for the live timer beat, and Disable afterwards. Keep the trigger time, the run identifier, the status, the caller identity and the Hub state before and after. Leave any missing field empty.

## 06 — Pause, design the evidence and investigate
**Picture:** Exercise card, then the Investigate card with the five spoken questions.

**Narration:** Pause and do the exercise. Run only the What If check, and read its output. Then pass a time in the past, and explain why it fails before any network call. Write the acceptance record you would collect from a real run: target, identity, trigger time, run status, and Hub state before and after. Leave every field you cannot fill empty. Then investigate five questions. One: why does a timer not authorize a repair? Two: why is dispatch acceptance different from completion? Three: what would establish that the intended Hub was read? Four: which identity reaches the tools when no operator is present? Five: does disabling a routine cancel a run that already started? Check the current service contract before you rely on that.
