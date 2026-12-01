"""Lab 13 pictures for the 2026-11-27 re-cut: brand cards, masked real-output cards, zoomed stills.

Raw inputs are git-ignored (production-batch/evidence/live-20261127, production-batch/assets/hosting-v2-stills).
Masked text copies are written to evidence/ in this unit so the cards can be rebuilt and reviewed.
"""
import json
import subprocess
import sys
from pathlib import Path

import live_cards as lc

UNIT = Path(__file__).resolve().parent
RAW = lc.COURSE / 'production-batch/evidence/live-20261127'
STILLS = lc.COURSE / 'production-batch/assets/hosting-v2-stills'
EVIDENCE, ASSETS = UNIT / 'evidence', UNIT / 'assets'
EVIDENCE.mkdir(exist_ok=True)
LAB = '13'

# ---------------------------------------------------------------- masked evidence text
if RAW.exists():
    record = json.loads((RAW / '13-agent-summary.json').read_text(encoding='utf-8-sig'))
    # Same values, arrays and the small environment object kept on one line each for legibility.
    agent = '{' + chr(10) + (',' + chr(10)).join(f'  "{k}": {json.dumps(v)}' for k, v in record.items()) + chr(10) + '}'
    (EVIDENCE / 'agent-record.txt').write_text(
        'PS> $a = Invoke-RestMethod "$endpoint/agents/caesarea-operations?api-version=v1" -Headers $bearer\n'
        'PS> # selected fields of the record (identities, image digest and URLs left out)\n' + lc.mask(agent) + '\n',
        encoding='utf-8')
    tools = json.loads((RAW / '13-toolbox-mcp-tools-list.txt').read_text(encoding='utf-8-sig'))
    init = json.loads((RAW / '13-toolbox-mcp-initialize.txt').read_text(encoding='utf-8-sig'))
    (EVIDENCE / 'toolbox-tools-list.txt').write_text(lc.mask(
        'PS> # Work IQ toolbox "caesarea-workiq", default version, called as the signed-in person\n'
        'PS> POST $endpoint/toolboxes/caesarea-workiq/versions/1/mcp   method: initialize\n'
        'HTTP 200  serverInfo: ' + json.dumps(init['result']['serverInfo']) + '\n\n'
        'PS> POST $endpoint/toolboxes/caesarea-workiq/versions/1/mcp   method: tools/list\n'
        'HTTP 200  error.code: ' + str(tools['error']['code']) + '\n'
        'error.message: ' + tools['error']['message'] + '\n'), encoding='utf-8')
    response = json.loads((RAW / '13-hosted-direct-response.json').read_text(encoding='utf-8-sig'))
    lines = ['PS> $r = Invoke-RestMethod -Method Post "$endpoint/agents/caesarea-operations/endpoint/protocols/openai/responses?api-version=v1" -Headers $bearer -Body $question',
             'PS> # output items of the response, in order',
             f"status: {response['status']}   agent: {response['output'][0]['agent_reference']['name']} "
             f"version {response['output'][0]['agent_reference']['version']}   total tokens: {response['usage']['total_tokens']}", '']
    hub = None
    for item in response['output']:
        if item['type'] == 'function_call':
            lines.append(f"function_call          {item['name']} {item['arguments']}")
        elif item['type'] == 'function_call_output':
            flat = ' '.join(item['output'].split())
            lines.append(f"function_call_output   {flat[:58]} ...")
            if flat.startswith('{'):
                hub = json.loads(item['output'])
        elif item['type'] == 'message':
            lines.append('message                (the answer text)')
        else:
            lines.append(item['type'])
    keep = ['assetId', 'reportedIsOn', 'expectedScheduledState', 'manualOverride', 'isAnomalous', 'stateRevision']
    lines += ['', 'PS> # get_streetlight_state output: the CLOUD Energy Hub (selected fields)',
              json.dumps({k: hub[k] for k in keep}, indent=2)]
    (EVIDENCE / 'hosted-direct-call.txt').write_text(lc.mask('\n'.join(lines)) + '\n', encoding='utf-8')
    for name in ('local-outcome.txt', 'hosted-outcome.txt'):
        (EVIDENCE / ('command-center-' + name)).write_text((STILLS / name).read_text(encoding='utf-8'), encoding='utf-8')

LABEL = 'Abridged real output · 27 Nov 2026 · identifiers masked'

# ---------------------------------------------------------------- course cards (title, exercise, investigate)
subprocess.run([sys.executable, str(lc.COURSE / 'unit-03-sessions/build-cards.py'), UNIT.name], check=True, cwd=lc.COURSE)

LEFT = ('LOCAL (Aspire)', [
    'Runs as a process on this laptop',
    'Reads the laptop Energy Hub',
    'Work records: simulated store',
    'Identity: developer sign-in',
    'Approvals, workflow, peers available',
])
RIGHT = ('FOUNDRY HOSTED', [
    'Runs in a container Foundry operates',
    'Reads a separate, deployed Energy Hub',
    'Work records: Work IQ, if authorized',
    'Identity: agent identity + the caller',
    'Reduced: one read tool, no writes',
])
TERMS = [
    ('Habitat', "where the agent runs: the demo's word for its runtime"),
    ('Toolbox', 'a Foundry resource that serves a managed set of tools to an agent'),
    ('Work IQ', 'a toolbox tool that reads Microsoft 365 content as the signed-in person'),
]
PREVIEW = 'Built-in Work IQ tool: preview. Work IQ over MCP: generally available.'
for name, shown, mark, footer in (('compare-1', 0, None, None), ('compare-2', 1, 0, None), ('compare-3', 2, 1, None),
                                  ('compare-4', 3, 2, None), ('compare-5', 3, 'footer', PREVIEW)):
    lc.columns(LAB, 'Same agent code, two habitats', LEFT, RIGHT, ASSETS / f'{name}.png', terms=TERMS, shown=shown,
               mark=mark, footer=footer)

# ---------------------------------------------------------------- real-output cards
agent_text = (EVIDENCE / 'agent-record.txt').read_text(encoding='utf-8')
lc.text_card(LAB, LABEL, agent_text, ASSETS / 'cli-agent-1.png', highlight=[r'"kind"', r'"latest_version"', r'"status"'], wrap=100)
lc.text_card(LAB, LABEL, agent_text, ASSETS / 'cli-agent-2.png', highlight=[r'responses 2\.0\.0', r'"cpu"', r'"memory"'], wrap=100)
lc.text_card(LAB, LABEL, agent_text, ASSETS / 'cli-agent-3.png', highlight=[r'WORKIQ_TOOLBOX', r'"Entra"'], wrap=100)
tool_text = (EVIDENCE / 'toolbox-tools-list.txt').read_text(encoding='utf-8')
lc.text_card(LAB, LABEL, tool_text, ASSETS / 'cli-toolbox-1.png', highlight=[r'serverInfo'], wrap=104)
lc.text_card(LAB, LABEL, tool_text, ASSETS / 'cli-toolbox-2.png', highlight=[r'error\.', r'Forbidden', r'tools/list failed', r'Connection resolution'], wrap=104)
call_text = (EVIDENCE / 'hosted-direct-call.txt').read_text(encoding='utf-8')
lc.text_card(LAB, LABEL, call_text, ASSETS / 'cli-call-1.png', highlight=[r'^function_call  ', r'^status'], wrap=110)
lc.text_card(LAB, LABEL, call_text, ASSETS / 'cli-call-2.png', highlight=[r'reportedIsOn', r'manualOverride', r'isAnomalous'], wrap=110)

# ---------------------------------------------------------------- real source lines
program = (lc.COURSE.parent / 'Services/OperationsAgent.Hosted/Program.cs').read_text(encoding='utf-8').split('\n')


def code(first, last, out, highlight):
    lc.text_card(LAB, f'Services/OperationsAgent.Hosted/Program.cs · lines {first}–{last}', '\n'.join(program[first - 1:last]),
                 ASSETS / out, highlight=highlight, kind='code', first_line=first, wrap=112)


code(110, 117, 'code-toolbox.png', [r'WORKIQ_TOOLBOX', r'AddFoundryToolboxes'])
code(202, 216, 'code-tools.png', [r'Tools =', r'GetStreetlightStateAsync', r'StreetlightStateToolName'])
code(273, 283, 'code-protocol.png', [r'^builder\.'])
handler = (lc.COURSE.parent / 'Services/OperationsAgent.Hosted/Program.cs').read_text(encoding='utf-8').split('\n')
code(29, 29, 'code-host-line.png', [r'AgentHost'])

# ---------------------------------------------------------------- zoomed stills from the take
# Take v3, 1 Dec 2026 (production-batch/assets/windows-13-hosting-v3.mp4, stills in hosting-v3-stills). The Director
# and badge layouts match take v2, so those crops are unchanged; the answers are new, so their boxes are new. The
# hosted scroll stills carry a painted mask over the work order's SharePoint URL (account and tenant name).
STILLS3 = lc.COURSE / 'production-batch/assets/hosting-v3-stills'
if STILLS3.exists():
    def still(name, crop, out, boxes=(), label=None):
        lc.zoom(STILLS3 / f'take13-{name}.png', crop, ASSETS / out, boxes, label)

    still('dialog', (2400, 1350, 1440, 810), 'z-dialog.png', [(2545, 1745, 1240, 60)])
    still('dialog', (2400, 1350, 1440, 810), 'z-dialog-arranged.png', [(2545, 1810, 1240, 230)])
    still('ready', (540, 0, 2880, 1620), 'z-ready.png', [(604, 236, 2632, 92)])
    still('local-before', (2688, 380, 1152, 648), 'z-local-badge.png', [(3145, 560, 290, 78)])
    still('local-scroll00', (2688, 250, 1152, 648), 'z-local-answer-1.png', [(3205, 712, 590, 192)])
    still('local-scroll00', (2688, 250, 1152, 648), 'z-local-answer-2.png', [(3205, 428, 590, 152)])
    still('local-scroll02', (2400, 840, 1440, 810), 'z-local-trace.png')
    still('habitat-local', (480, 1350, 1440, 810), 'z-habitat-local.png', [(636, 1818, 304, 88)])
    still('habitat-hosted', (480, 1350, 1440, 810), 'z-habitat-hosted.png', [(952, 1818, 360, 88), (1660, 1462, 230, 56)])
    still('hosted-before', (2688, 380, 1152, 648), 'z-hosted-badge.png', [(3145, 560, 330, 78), (3225, 694, 575, 96)])
    still('hosted-answer-top', (2688, 1300, 1152, 648), 'z-hosted-answer.png', [(3170, 1628, 570, 118)])
    still('hosted-scroll00', (2688, 680, 1152, 648), 'z-hosted-answer-2a.png', [(3205, 700, 600, 128)])
    still('hosted-scroll00', (2688, 680, 1152, 648), 'z-hosted-answer-2b.png', [(3205, 828, 600, 222)])
    still('hosted-scroll00', (2688, 680, 1152, 648), 'z-hosted-answer-2c.png', [(3205, 1058, 600, 262)])
    still('hosted-scroll01', (2688, 1300, 1152, 648), 'z-hosted-footer.png', [(3140, 1615, 690, 255)])
    still('hosted-answer-top', (1150, 400, 2688, 1512), 'z-hosted-wide.png', [(1185, 955, 450, 150), (3140, 1478, 690, 428)])
# ---------------------------------------------------------------- where an agent can run (added 2026-11-30)
# Same layout and helpers as the Lab 11 comparison cards ("Four ways for agents to work together" and the two
# pros-and-cons cards). Facts, checked on 30 Nov 2026:
# - Foundry hosted agents (Learn, concepts/hosted-agents, updated 24 Nov 2026; GA since 9 Jul 2026): Microsoft runs the
#   runtime; container image deployed with azd; platform-managed conversation history; $HOME and /files persisted across
#   idle periods; per-session VM-isolated sandbox; customer VNet for outbound traffic; scales per session, idle compute
#   is suspended, billing is per session for allocated CPU and memory. Resilient execution is opt-in
#   (concepts/long-running-agent-resilience) and GA since Ignite 2026 (Foundry blog, 18 Nov 2026).
# - Foundry hosted agents on your AKS: "AKS AI Manager for Foundry" (Apps on Azure blog, Ignite 2026, updated 23 Nov
#   2026): Foundry runs the agent runtime on your cluster; same APIs, azd flow and endpoint; your team operates the
#   cluster, node pools, networking, container registry and storage; each session in its own pod inside a lightweight
#   VM (AKS pod sandboxing). Limited preview; public preview targeted for early December 2026. No Learn page yet.
# - Azure Functions: Microsoft.Agents.AI.Hosting.AzureFunctions is the Functions integration of the Agent Framework
#   durable extension (it depends on Microsoft.Agents.AI.DurableTask); a plain agent in a function is ordinary .NET code.
import importlib.util  # noqa: E402

_spec = importlib.util.spec_from_file_location('lab11_cards', lc.COURSE / 'unit-11-specialist/build-cards.py')
l11 = importlib.util.module_from_spec(_spec)
_spec.loader.exec_module(l11)
GEOMETRY = {}
HOST_X, HOST_W = [330, 710, 1090, 1470], 350


def hosting_card():
    image, draw = l11.card('Lab 13 · Hosting', 'Where can an agent run?')
    ink = l11.Ink(draw)
    heads = [('Labs 01–12 · laptop', 'Your own process or container'), ('Lab 13', 'Foundry hosted agent'),
             ('Ignite 2026 · preview', 'Foundry hosted agent on your AKS'), ('Lab 15 · running locally', 'Azure Functions')]
    bottoms = []
    for column, (x, (kicker, name)) in enumerate(zip(HOST_X, heads), 1):
        keys = [f'head{column}', f'column{column}']
        ink.one(keys, x, 262, kicker, 26, l11.GOLD, l11.BOLD, limit=x + HOST_W)
        bottoms.append(ink.wrapped(keys, x, 298, name, 30, HOST_W, l11.WHITE, l11.BOLD, pitch=1.15))
    rows = [
        ('Who runs the runtime', ['You', 'Microsoft',
                                  'Foundry runs the agent runtime; you run cluster, network, registry, storage',
                                  'The Functions platform; you own the app']),
        ('How you ship', ['Any .NET host: Aspire on a laptop, Container Apps, App Service, Kubernetes',
                          'A container image, deployed with azd',
                          'The same APIs, azd flow and endpoint as Foundry hosting',
                          'A function app. A plain agent is ordinary .NET code']),
        ('What the platform keeps', ['Only what you build',
                                     'Conversations, session files across idle periods, opt-in resilient long work',
                                     'Not stated in the announcement',
                                     'Nothing by default. Durable extension: state, history, events, timers']),
        ('Isolation', ['Yours to design', 'A sandbox per session; your VNet for outbound traffic',
                       'Each session in its own pod inside a lightweight VM', "Your Functions plan's networking"]),
        ('Scale and cost', ['You size it and pay for it', 'Per session; idle sessions suspend; billed per session',
                            "Your cluster's capacity", 'Serverless; can scale to zero']),
    ]
    y = max(bottoms) + 22
    for label, cells in rows:
        draw.line((100, y - 10, 1840, y - 10), fill=l11.RULE, width=2)
        heights = [ink.wrapped('label ' + label, 100, y, label, 26, 200, l11.CYAN, l11.BOLD, pitch=1.15)]
        for column, (x, cell) in enumerate(zip(HOST_X, cells), 1):
            heights.append(ink.wrapped([f'column{column}', f'{label} {column}'], x, y, cell, 28, HOST_W, pitch=1.17))
        y = max(heights) + 18
    draw.line((100, y - 10, 1840, y - 10), fill=l11.RULE, width=2)
    ink.one('takeaway', 100, y + 6, 'Hosting is where the code runs. Durability is where the state is kept: Lab 15.', 32,
            l11.GOLD, limit=1420)
    assert y + 6 + 46 <= 1060, y
    geometry = {key: ink.rect(key, pad=12) for key in ink.boxes if not key.startswith('label ')}
    # Column boxes share one top, one bottom and one width, so the marker moves without changing shape.
    top = min(geometry[f'column{n}'][1] for n in range(1, 5))
    bottom = max(geometry[f'column{n}'][1] + geometry[f'column{n}'][3] for n in range(1, 5))
    span = HOST_W + 24
    assert HOST_X[0] + span - 12 + 8 <= HOST_X[1], 'a column box would touch the next column'
    for n, x in enumerate(HOST_X, 1):
        geometry[f'column{n}'] = [x - 12, top, span, bottom - top]
    GEOMETRY['card-hosting'] = geometry
    image.save(ASSETS / 'card-hosting.png')


def hosting_tradeoffs_card():
    """2 x 2 grid: one quadrant per hosting option, pluses before minuses, as in Lab 11's pros-and-cons cards."""
    image, draw = l11.card('Lab 13 · Hosting', 'Pros and cons of each host')
    ink = l11.Ink(draw)
    options = [
        (100, 262, 1, 'Labs 01–12', 'Your own process or container',
         [('+', 'Full control, and any stack'), ('–', 'You build state, scaling and operations')]),
        (1000, 262, 2, 'Lab 13', 'Foundry hosted agent',
         [('+', 'The least to operate'), ('+', 'Platform-managed state and resilience'),
          ('–', 'Less control over the runtime')]),
        (100, 640, 3, 'Ignite 2026 · explained, not demonstrated', 'Foundry hosted agent on your AKS',
         [('+', "Foundry's model; compute and storage in your own cluster"), ('–', 'You still operate the cluster'),
          ('–', 'New: in preview')]),
        (1000, 640, 4, 'Lab 15 · running locally', 'Azure Functions',
         [('+', 'Serverless and event-driven; can scale to zero'), ('–', 'Functions alone is not durability')]),
    ]
    draw.line((950, 262, 950, 1000), fill=l11.RULE, width=2)
    draw.line((100, 612, 1840, 612), fill=l11.RULE, width=2)
    for x, top, index, kicker, name, bullets in options:
        keys = [f'option{index}', f'head{index}']
        ink.one(keys, x, top, kicker, 26, l11.DIM, limit=x + 820)
        ink.one(keys, x, top + 36, name, 38, l11.WHITE, l11.BOLD, limit=x + 820)
        y, seen_minus, counts = top + 106, False, {'+': 0, '–': 0}
        for sign, text in bullets:
            if sign == '–' and not seen_minus:
                seen_minus = True
                y += 8
            counts[sign] += 1
            group = ('plus' if sign == '+' else 'minus') + str(index)
            keys = [f'option{index}', group, f'{group}-{counts[sign]}']
            ink.one(keys, x, y - 6, sign, 38, l11.GOOD if sign == '+' else l11.BAD, l11.BOLD)
            y = ink.wrapped(keys, x + 44, y, text, 32, 780) + 12
        assert y <= (600 if top == 262 else (1040 if x == 100 else 950)), (name, y)
    GEOMETRY['card-hosting-tradeoffs'] = {key: ink.rect(key, pad=12) for key in ink.boxes}
    image.save(ASSETS / 'card-hosting-tradeoffs.png')


def learn_hosted_view():
    """Clean public still: Learn, Hosted agents in Foundry Agent Service, section 'When to use hosted agents'."""
    GEOMETRY['learn-hosted-agents-view'] = lc.learn_view(
        lc.COURSE / 'production-batch/assets/clarity/learn-hosted-agents.png', [570, 6, 768, 432],
        ASSETS / 'learn-hosted-agents-view.png',
        boxes={'stateful': [636, 264, 670, 112]},     # "Run stateful workloads" and "Run long-lived work resiliently"
        label='Microsoft Learn · 30 Nov 2026')


# ---------------------------------------------------------------- what can reach your agent, and behind the scenes
# Added 2026-12-01. Facts, checked that day on Microsoft Learn (hosted-agent-contract, hosted-agents,
# manage-hosted-sessions, agent-identity, user-delegation, tool-authentication, agent-framework hosting/durable-extension,
# integrations/openai-endpoints, hosting/self-hosting/a2a/server, integrations/ag-ui) and in this repository:
# - A Foundry container listens on port 8088 and serves at least one of /responses, /invocations, /activity/messages;
#   invocations_ws is the WebSocket variant. A2A is a platform endpoint layered over Responses (verified on a deployed
#   agent, docs/product-status/hosted-agent.md); Activity is translated onto Responses unless the container is native.
# - The gateway validates the Entra token, never forwards Authorization, and injects x-agent-user-id and
#   x-agent-foundry-call-id. Sessions are the routing key; compute is created or resumed per session; after the idle
#   timeout (default 900 s) compute is released and $HOME, /files and the conversation are kept, process memory is not.
# - Foundry creates a Microsoft Entra agent identity (blueprint + identity); tokens come from a token service outside
#   the sandbox; no roles on your resources until granted (ours: EnergyHub.Read, scripts/Grant-AgentEnergyHubAccess.ps1).
#   Work IQ here is an OAuth2 connection: a per-user sign-in, hence the consent link.
# - Azure Functions durable extension: a generated run endpoint and an opt-in MCP tool trigger; no Responses, A2A or
#   AG-UI. A Durable Task worker alone has no ingress. ASP.NET Core: MapOpenAIResponses, MapA2AHttpJson/MapA2AJsonRpc,
#   MapAGUIServer; MCP through the MCP C# SDK; Activity through the Microsoft 365 Agents SDK.
PROTO_X, PROTO_W = [440, 800, 1160, 1520], 330


def protocols_card():
    image, draw = l11.card('Lab 13 · Hosting', 'What can reach your agent?')
    ink = l11.Ink(draw)
    heads = [('Any protocol you write', 'Your own ASP.NET Core'), ('Protocols it knows', 'Foundry hosted agent'),
             ('Triggers', 'Azure Functions'), ('No ingress of its own', 'Durable Task worker alone')]
    bottoms = []
    for column, (x, (kicker, name)) in enumerate(zip(PROTO_X, heads), 1):
        keys = [f'head{column}', f'column{column}']
        ink.one(keys, x, 262, kicker, 26, l11.GOLD, l11.BOLD, limit=x + PROTO_W)
        bottoms.append(ink.wrapped(keys, x, 298, name, 30, PROTO_W, l11.WHITE, l11.BOLD, pitch=1.15))
    rows = [
        ('OpenAI Responses', ['MapOpenAIResponses', 'responses', 'Not generated', '—']),
        ('Invocations: any JSON', ['Any route you write', 'invocations', 'HTTP triggers, or a generated run endpoint', '—']),
        ('WebSocket', ['ASP.NET Core WebSockets', 'invocations_ws', 'Through SignalR or Web PubSub', '—']),
        ('A2A', ['MapA2AHttpJson, MapA2AJsonRpc', 'Adapted onto Responses by Foundry', '—', '—']),
        ('MCP server', ['MCP C# SDK', '—', 'MCP tool trigger', '—']),
        ('Activity (Teams)', ['Microsoft 365 Agents SDK', 'Adapted onto Responses, or native', '—', '—']),
        ('AG-UI', ['MapAGUIServer', 'Yourself, over Invocations', '—', '—']),
    ]
    y = max(bottoms) + 20
    for label, cells in rows:
        draw.line((100, y - 9, 1840, y - 9), fill=l11.RULE, width=2)
        heights = [ink.wrapped('label ' + label, 100, y, label, 26, 300, l11.CYAN, l11.BOLD, pitch=1.15)]
        for column, (x, cell) in enumerate(zip(PROTO_X, cells), 1):
            color = l11.DIM if cell == '—' else l11.WHITE
            heights.append(ink.wrapped([f'column{column}', f'{label} {column}'], x, y, cell, 26, PROTO_W, color, pitch=1.15))
        y = max(heights) + 16
    draw.line((100, y - 9, 1840, y - 9), fill=l11.RULE, width=2)
    ink.one('takeaway', 100, y + 8, 'Your own host: any protocol you write. Foundry: the protocols it knows, adapted at its edge.',
            30, l11.GOLD, limit=1840)
    assert y + 8 + 44 <= 1060, y
    geometry = {key: ink.rect(key, pad=12) for key in ink.boxes if not key.startswith('label ')}
    top = min(geometry[f'column{n}'][1] for n in range(1, 5))
    bottom = max(geometry[f'column{n}'][1] + geometry[f'column{n}'][3] for n in range(1, 5))
    span = PROTO_W + 24
    assert PROTO_X[0] + span - 12 + 8 <= PROTO_X[1], 'a column box would touch the next column'
    for n, x in enumerate(PROTO_X, 1):
        geometry[f'column{n}'] = [x - 12, top, span, bottom - top]
    GEOMETRY['card-protocols'] = geometry
    image.save(ASSETS / 'card-protocols.png')


def request_path_card():
    """One request through Foundry: caller -> gateway -> session sandbox, then the agent's identity and the tool call.

    Drawn twice: a first pass on a scratch card measures where the text ends, so the frames can be drawn first and
    the text stays on top of them."""
    frame = dict(radius=16, fill=(13, 17, 23, 170), outline=l11.RULE, width=2)
    tops = 262
    upper = [('caller', 100, 470, 'Caller', ['An Entra token for Foundry', 'Calls the agent endpoint']),
             ('gateway', 570, 1130, 'Foundry gateway', ['Checks the token and the protocol', 'Routes by session, not by replica',
                                                        "Drops the caller's token", 'Adds who is calling, and a call ID']),
             ('sandbox', 1230, 1820, 'Session sandbox: a micro VM', [
                 'Created or woken on demand', 'Your container on port 8088', 'Idle 15 minutes: compute released',
                 'Kept: the conversation and the files', 'Lost: anything only in memory'])]
    lower = [('identity', 100, 960, "The agent's own identity", [
                 'A Microsoft Entra agent identity', 'Tokens from a service outside the sandbox: no secret inside',
                 'No rights until a resource owner grants them']),
             ('tools', 1060, 1820, 'Acting as the user', [
                 'Set on the tool connection, not in code', 'Work IQ: each user signs in to Microsoft 365'])]

    def text(ink, row, y0):
        ends = []
        for key, x0, x1, title, lines in row:
            ink.one([key, key + '-title'], x0 + 30, y0 + 26, title, 32, l11.CYAN, l11.BOLD, limit=x1 - 30)
            y = y0 + 84
            for index, line in enumerate(lines, 1):
                y = ink.wrapped([key, f'{key}-{index}'], x0 + 30, y, line, 27, x1 - x0 - 60, pitch=1.18) + 10
            ends.append(y + 18)
        return max(ends)

    _, scratch = l11.card('Lab 13 · Hosting', '')
    bottom = text(l11.Ink(scratch), upper, tops)
    low = bottom + 50
    end = text(l11.Ink(scratch), lower, low)
    assert end <= 1060, end
    image, draw = l11.card('Lab 13 · Hosting', 'Behind the scenes: one request')
    for _, x0, x1, *_ in upper:
        draw.rounded_rectangle((x0, tops, x1, bottom), **frame)
    for _, x0, x1, *_ in lower:
        draw.rounded_rectangle((x0, low, x1, end), **frame)
    l11.arrow(draw, (478, tops + 130), (562, tops + 130))
    l11.arrow(draw, (1138, tops + 130), (1222, tops + 130))
    l11.arrow(draw, (1525, bottom + 6), (1525, low - 6))
    ink = l11.Ink(draw)
    text(ink, upper, tops)
    text(ink, lower, low)
    geometry = {key: ink.rect(key, pad=12) for key in ink.boxes}
    geometry['gateway-route'] = ink.rect('gateway-1', 'gateway-2', pad=12)
    geometry['gateway-token'] = ink.rect('gateway-3', 'gateway-4', pad=12)
    geometry['sandbox-start'] = ink.rect('sandbox-1', 'sandbox-2', pad=12)
    geometry['sandbox-idle'] = ink.rect('sandbox-3', 'sandbox-4', 'sandbox-5', pad=12)
    GEOMETRY['card-request-path'] = geometry
    image.save(ASSETS / 'card-request-path.png')


def learn_protocol_views():
    GEOMETRY['learn-hosted-contract-view'] = lc.learn_view(
        lc.COURSE / 'production-batch/assets/clarity/learn-hosted-agent-contract.png', [560, 610, 800, 450],
        ASSETS / 'learn-hosted-contract-view.png',
        boxes={'table': [610, 768, 700, 284]},      # the "Your container must" table: port 8088, readiness, endpoints
        label='Microsoft Learn · 1 Dec 2026')
    GEOMETRY['learn-agent-identity-view'] = lc.learn_view(
        lc.COURSE / 'production-batch/assets/clarity/learn-agent-identity.png', [560, 140, 800, 450],
        ASSETS / 'learn-agent-identity-view.png',
        boxes={'provisions': [610, 500, 700, 82]},   # "Microsoft Foundry automatically provisions and manages agent identities"
        label='Microsoft Learn · 1 Dec 2026')


def repo_code(path, first, last, out, highlight):
    lines = (lc.COURSE.parent / path).read_text(encoding='utf-8').split('\n')
    lc.text_card(LAB, f'{path} · lines {first}–{last}', '\n'.join(lines[first - 1:last]), ASSETS / out,
                 highlight=highlight, kind='code', first_line=first, wrap=112)


# ---------------------------------------------------------------- setup, and how to tell it is not met (1 Dec 2026)
# Scripts in this repository: .github/workflows/deploy-hosted-agent.yml, scripts/Grant-AgentProjectAccess.ps1,
# Grant-AgentEnergyHubAccess.ps1, Connect-WorkIQ.ps1 (GA Work IQ MCP path since 1 Dec 2026), Start-CaesareaDemo.ps1,
# New-CaesareaWorkOrder.ps1, Test-FoundryToolbox.ps1. Symptoms and fixes: docs/deployment.md, Step 6.
def table_card(title, heads, widths, rows, out, size=33):
    image, draw = l11.card('Lab 13 · Hosting', title)
    ink = l11.Ink(draw)
    xs = [100]
    for w in widths[:-1]:
        xs.append(xs[-1] + w + 40)
    for x, w, head in zip(xs, widths, heads):
        ink.one('head', x, 262, head, 30, l11.GOLD, l11.BOLD, limit=x + w)
    y = 322
    for index, cells in enumerate(rows, 1):
        draw.line((100, y - 10, 1840, y - 10), fill=l11.RULE, width=2)
        bottoms = []
        for column, (x, w, cell) in enumerate(zip(xs, widths, cells)):
            color, face = (l11.CYAN, l11.BOLD) if column == 0 else (l11.WHITE, l11.FONT)
            bottoms.append(ink.wrapped([f'row{index}'], x, y, cell, size, w, color, face, pitch=1.16))
        y = max(bottoms) + 22
    draw.line((100, y - 10, 1840, y - 10), fill=l11.RULE, width=2)
    assert y <= 1000, (out, y)
    GEOMETRY[out] = {key: ink.rect(key, pad=10) for key in ink.boxes if key.startswith('row')}
    image.save(ASSETS / f'{out}.png')


def setup_cards():
    table_card('Set up the hosted habitat', ['Step', 'Script or action', 'Who'], [520, 820, 320], [
        ['1 · Deploy the hosted agent', 'deploy-hosted-agent.yml · Foundry creates the agent identity', 'You'],
        ['2 · Give the identity its rights', 'Grant-AgentProjectAccess.ps1 · Grant-AgentEnergyHubAccess.ps1', 'You, with directory rights'],
        ['3 · Connect Work IQ over MCP', 'Connect-WorkIQ.ps1 · app, admin consent, connection, toolbox', 'Global Administrator once, then you'],
        ['4 · Tell Command Center the agent', 'Start-CaesareaDemo.ps1', 'You'],
        ['5 · Put the work order in OneDrive', 'New-CaesareaWorkOrder.ps1', 'You'],
        ['6 · Verify the toolbox', 'Test-FoundryToolbox.ps1', 'You'],
        ['7 · Sign in to Work IQ', 'The consent link on the first hosted question', 'Each person, once'],
    ], 'card-setup')
    table_card('When the setup is not met', ['What you see', 'Cause', 'Fix'], [520, 620, 500], [
        ['A consent request, no answer', 'This person has not signed in to Work IQ yet', 'Open the link, sign in, ask again'],
        ['"No Work IQ tool was available"', 'The toolbox listed no tools: not configured, or its connection does not resolve', 'Test-FoundryToolbox.ps1 · Connect-WorkIQ.ps1'],
        ['"Principal does not have access"', 'The agent identity lacks Foundry User', 'Grant-AgentProjectAccess.ps1'],
        ['The state read is refused', 'The agent identity lacks EnergyHub.Read', 'Grant-AgentEnergyHubAccess.ps1'],
        ['Work IQ answers 403', 'No Copilot Credits billing, or no admin consent', 'Billing · Global Administrator'],
        ['The cloud lamp is already off', 'The cloud city was restored since it started', 'Restart its simulator, then the Hub'],
    ], 'card-setup-missing')


RAW3 = lc.COURSE / 'production-batch/evidence/live-20261201'
LABEL3 = 'Abridged real output · 1 Dec 2026 · identifiers masked'
if RAW3.exists():
    test = (RAW3 / '13-test-foundry-toolbox.txt').read_text(encoding='utf-8-sig').split('\n')
    keep = [l for l in test if l.strip() and not l.strip().startswith(('version 1', 'version 2', 'version 3', 'version 4', 'version 5', '- caesarea'))]
    (EVIDENCE / 'toolbox-test.txt').write_text(lc.mask('PS> ./scripts/Test-FoundryToolbox.ps1 -ToolboxName caesarea-workiq\n'
                                                       '# older versions of the toolbox left out\n' + '\n'.join(keep)) + '\n', encoding='utf-8')
    response = json.loads((RAW3 / '13-hosted-direct-response-2.json').read_text(encoding='utf-8-sig'))
    lines = ['PS> $r = Invoke-RestMethod -Method Post "$endpoint/agents/caesarea-operations/endpoint/protocols/openai/responses?api-version=v1" -Headers $bearer -Body $question',
             'PS> # output items of the response, in order',
             f"status: {response['status']}   agent: caesarea-operations version 13   total tokens: {response['usage']['total_tokens']}", '']
    for item in response['output']:
        if item['type'] == 'function_call':
            lines.append(f"function_call          {item['name']} {item['arguments']}")
        elif item['type'] == 'function_call_output':
            lines.append('function_call_output   ' + ' '.join(item['output'].split())[:58] + ' ...')
        elif item['type'] == 'message':
            lines.append('message                (the answer text)')
    answer = next(i for i in response['output'] if i['type'] == 'message')['content'][0]['text'].replace('**', '')
    shown = [l for l in answer.split('\n') if l.strip() and 'Record URL' not in l]
    lines += ['', "PS> # the answer (the record's SharePoint URL is left out: it names the owner's account)"] + shown
    (EVIDENCE / 'hosted-direct-call-workiq.txt').write_text(lc.mask('\n'.join(lines)) + '\n', encoding='utf-8')
    (EVIDENCE / 'consent-request.txt').write_text(lc.mask(
        'PS> # the same direct call, made before this person had signed in to Work IQ (1 Dec 2026)\n'
        'PS> $r.status\nincomplete\n'
        'PS> $r.output | Select-Object type, server_label\n'
        'type                   server_label\n'
        'oauth_consent_request  workiq\n'
        'PS> $r.output[0].consent_link\n'
        'https://logic-westus3-001.consent.azure-apihub.net/login?data=<one-time sign-in link, masked>\n'), encoding='utf-8')
    test_text = (EVIDENCE / 'toolbox-test.txt').read_text(encoding='utf-8')
    lc.text_card(LAB, LABEL3, test_text, ASSETS / 'cli-toolbox-test.png',
                 highlight=[r'default_version', r'version 6', r'\[found\] default version 6', r'AddFoundryToolboxes'], wrap=108)
    call_text = (EVIDENCE / 'hosted-direct-call-workiq.txt').read_text(encoding='utf-8')
    lc.text_card(LAB, LABEL3, call_text, ASSETS / 'cli-call3-1.png', highlight=[r'^function_call  ', r'^status'], wrap=112)
    lc.text_card(LAB, LABEL3, call_text, ASSETS / 'cli-call3-2.png',
                 highlight=[r'^Maintenance record found', r'replacement diffuser', r"OneDrive"], wrap=112)
    lc.text_card(LAB, 'Real output · 1 Dec 2026, before the first sign-in · link masked',
                 (EVIDENCE / 'consent-request.txt').read_text(encoding='utf-8'), ASSETS / 'cli-consent.png',
                 highlight=[r'^incomplete', r'^oauth_consent_request'], wrap=108)


hosting_card()
hosting_tradeoffs_card()
learn_hosted_view()
setup_cards()
protocols_card()
request_path_card()
learn_protocol_views()
repo_code('Services/WorkforceAgent.Api/Program.cs', 92, 96, 'code-workforce-a2a.png', [r'MapA2AHttpJson'])
repo_code('Services/WorkforceAgent.Hosted/Program.cs', 10, 20, 'code-workforce-hosted.png',
          [r'no\s*$', r'^// A2A code here', r'implements the Responses protocol', r'agent card and the protocol adaptation'])
(ASSETS / 'card-geometry.json').write_text(json.dumps(GEOMETRY, indent=1), encoding='utf-8')
print('Lab 13 cards built')
