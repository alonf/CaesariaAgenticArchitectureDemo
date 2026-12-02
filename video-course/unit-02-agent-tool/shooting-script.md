# Lab 02 — first function tool

Synthetic narration for review. All execution footage is actual local execution; no fabricated results. Final timestamps are generated in output/timed-shooting-script.md. Two inserted scenes (preparation, detach) live in teaching-edits.json.

## Beat 01 — From an operation to a tool

**Picture:** Title card, running-scenario slide, then the actual Command Center before any question is asked.

**Narration:** Welcome back to Agentic C sharp. This is Lab two: the first function tool. In the previous lab we operated the deterministic system and verified a command at the Energy Hub. Today we add one narrow capability to an agent: read the state of a streetlight. By the end, you should be able to prove that a model selected a C sharp function, that our code called the Hub, and that the result returned to the model before the answer reached the operator. We are deliberately starting with a read. Choosing a useful function and authorizing an operational change are different design decisions. The lamp in this lab is simulated, but the HTTP calls, tool execution and model responses you will inspect are real.

## Beat 02 — Recall the context loop

**Picture:** Context engineering slide for the whole beat, with highlights following the loop. No result is shown before the question is asked.

**Narration:** Recall the context engineering picture from the introduction. The application supplies instructions and a tool description to the Agent Framework. The model can respond with a request to call that tool instead of a final answer. The framework invokes the registered function and sends its result into a subsequent model exchange. Only then does the answer return to the caller. In the request recorded for this lesson, that meant one tool invocation over two model round trips. Those are observations, not a universal promise about every prompt or model. We will inspect the messages rather than guessing from the final sentence. This is when an agent adds value: the caller can express an intention in language while a focused deterministic boundary supplies the facts.

## Beat 03 — Walkthrough, then ask

**Picture:** Command Center: open Walkthrough, starting facts, the Ask action, then the answer and the capability trace, in that order.

**Narration:** In Command Center, open Walkthrough. It lists what this stage needs and the steps we will follow: ask one question and expect one tool call, read the code, and check that the deterministic panels do not change. Now confirm the starting facts in the city panels. L four seventeen is reported on, the schedule expects off, the controller is healthy, and the report says it is daylight. The operator question is already filled in: Is streetlight L four seventeen on? Select Ask agent. The status changes to working while the model and the tool run. The answer says the streetlight is currently reported on. Below it is the capability trace: get streetlight state, with the L four seventeen argument, and the outcome marked ran. The summary line counts one tool call over two model round trips. The deterministic panels are unchanged. The agent read the city; it did not repair it.

## Beat 04 — Attach at the tool boundary

**Picture:** Director advanced controls: arm FUNCTION_TOOL, Attach VS Code, attached. Command Center Ask. VS Code stopped in EnergyTools.

**Narration:** For the next request, we attach a debugger. In Demo Director, open the advanced controls. Under Demo Breakpoints, find the Operations Agent and arm Function Tool. Then select Attach VS Code. The button shows attaching, and then the status reads debugger attached. These controls attach to the service that is already running; they do not start a second instance. You can use VS Code on Windows or macOS. Visual Studio twenty twenty-six is another choice on Windows. Return to Command Center and ask again. This time the request stays in working, because the breakpoint has stopped in Energy Tools. We can inspect the asset identifier and follow the narrow Hub gateway. This is ordinary C sharp code inside the agent loop. Keep pauses short when you want the browser request to remain active. We will also show what happened when this recording stayed paused too long.

## Beat 05 — Metadata, registration and deterministic execution

**Picture:** EnergyTools description attributes; red watch entries; code card with the real registration lines; step into EnergyReadGateway.

**Narration:** Look at the Description attributes on the method and on its asset identifier parameter. They give the model meaningful metadata about the capability and its input. Notice the watch entries in red. They are expected here: question and response belong to a different method, so the debugger reports that those names do not exist in this context. An attribute alone does not register a tool. Registration happens in Streetlight Tools Capability, shown here from the repository because we did not open it in this take. AI Function Factory dot Create wraps the method as an AI function, names it, and adds it to the tools available at this stage. This is the local function path; a later lesson replaces it with a tool discovered over M C P. Now step into the Energy Read Gateway. It builds one focused GET request for this asset, passes the correlation identifier along, and checks the HTTP result. The language model is not reading a database or changing the digital twin directly. The Hub remains the authority for operational facts.

## Beat 06 — Read the two exchanges

**Picture:** Watch panel after RunAsync, expanded exchanges, then the Debug Console values zoomed, with the highlight over each whole value.

**Narration:** We continued to a temporary breakpoint just after Run Async. In the Watch panel, question and response dot Text now have values, because we are inside the method that owns them. Expand the recorded model exchanges. There are two. The first one ends with a tool call: get streetlight state. To read complete values, we evaluate them in the Debug Console. Exchange zero, received: the model asks for get streetlight state with asset identifier L four seventeen. Exchange one, sent: the tool result that our code returned to the model. It is the Hub's JSON, including reported is on true, is daylight true, expected scheduled state false, and manual override true. Exchange one, received: the natural language answer. These are observable messages and tool results, not private model reasoning. The debugger lets us separate the model's selection from deterministic execution, and see how that execution becomes context for the next model call.

## Beat 07 — A pause can outlive its caller

**Picture:** Actual timeout message zoomed, then the separate fresh request and its answer, then the unchanged city panels.

**Narration:** Here is a real failure from this session. We stayed in the debugger longer than the web caller was willing to wait. In this recorded take that limit was one hundred seconds; the message shows it as one minute forty. The current code allows about two hundred seconds, so trust the value in your own message, not the one in this video. The browser reports a timeout even though, in the debugger, we inspected a completed agent response. We do not edit those two facts into a fictional success. We continued the paused process, disabled the temporary breakpoint, and asked again. This is a separate, uninterrupted request. It answered with one tool call over two model round trips. When a caller times out, inspect correlated logs and authoritative state before retrying a command. Here the capability was read only, so neither request changed the lamp.

## Beat 08 — Pause and prove the boundary

**Picture:** Exercise card, then the questions card with the three spoken questions.

**Narration:** Pause and try it. Reapply the daylight fixture, ask the same question, and save the capability trace and correlation identifier. Read L four seventeen directly at the Energy Hub before and after, and confirm that nothing was repaired. Attach through Director and inspect the tool request and the second model exchange. If a request fails before any tool runs, open the Operations Agent logs in Aspire and check the model settings from the setup section first. Then investigate three questions. Where is the function registered? What describes its parameter to the model? Where is the correlation identifier propagated? Next, we add conversational continuity, and examine why a remembered answer is not a fresh observation.
