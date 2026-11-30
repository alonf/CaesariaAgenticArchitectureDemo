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
PREVIEW = 'All three are preview features: names and behavior may change.'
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
PLAN = 'Stage notes describe the plan · not observed in this run'
if STILLS.exists():
    def still(name, crop, out, boxes=(), label=None):
        lc.zoom(STILLS / f'take13-{name}.png', crop, ASSETS / out, boxes, label)

    still('dialog', (2400, 1350, 1440, 810), 'z-dialog.png', [(2545, 1745, 1240, 60)])
    still('ready', (540, 0, 2880, 1620), 'z-ready.png', [(604, 236, 2632, 92)])
    still('ready', (540, 630, 2720, 1530), 'z-nowplaying.png', [(600, 1412, 2580, 164)], PLAN)
    still('local-before', (2688, 380, 1152, 648), 'z-local-badge.png', [(3145, 560, 290, 78)])
    still('local-scroll00', (2688, 1110, 1152, 648), 'z-local-answer-1.png', [(3210, 1167, 435, 38), (3210, 1626, 595, 96)])
    still('local-scroll00', (2688, 1110, 1152, 648), 'z-local-answer-2.png', [(3205, 1397, 610, 133)])
    still('local-scroll02', (2400, 960, 1440, 810), 'z-local-trace.png')
    still('habitat-local', (480, 1350, 1440, 810), 'z-habitat-local.png', [(636, 1818, 304, 88)])
    still('habitat-hosted', (480, 1350, 1440, 810), 'z-habitat-hosted.png', [(952, 1818, 360, 88), (1660, 1462, 230, 56)])
    still('hosted-before', (2688, 380, 1152, 648), 'z-hosted-badge.png', [(3145, 560, 330, 78), (3225, 694, 575, 96)],
          'Subtitle states the design intent · not observed in this run')
    still('hosted-scroll00', (2688, 1000, 1152, 648), 'z-hosted-answer.png')
    still('hosted-scroll00', (2688, 1290, 1152, 648), 'z-hosted-footer.png', [(3140, 1622, 690, 250)])
    still('hosted-scroll00', (1150, 400, 2688, 1512), 'z-hosted-wide.png', [(1185, 955, 450, 150), (3140, 1020, 690, 570)])
print('Lab 13 cards built')
