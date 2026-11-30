"""Lab 16 pictures for the 2026-11-27 re-cut: brand cards, masked real-output cards, real source lines.

No screen recording is used any more (the old take had a privacy cut and showed no routine).
Raw command output is git-ignored under production-batch/evidence/live-20261127; masked copies are in evidence/.
"""
import json
import re
import subprocess
import sys
from pathlib import Path

UNIT = Path(__file__).resolve().parent
sys.path.insert(0, str(UNIT.parent / 'unit-13-hosting'))
import live_cards as lc  # noqa: E402

REPO = lc.COURSE.parent
RAW = lc.COURSE / 'production-batch/evidence/live-20261127'
EVIDENCE, ASSETS = UNIT / 'evidence', UNIT / 'assets'
EVIDENCE.mkdir(exist_ok=True)
LAB = '16'
LABEL = 'Real output · 27 Nov 2026 · identifiers masked'
ENDPOINT_LINE = "PS> $endpoint = 'https://<account>.services.ai.azure.com/api/projects/<project>'; $agent = 'caesarea-operations'\n"


def raw(name):
    return (RAW / name).read_text(encoding='utf-8-sig').replace('\r\n', '\n')


def drop_update_notice(text):
    """The azd self-update notice is unrelated to the lesson; everything else is kept."""
    return '\n'.join(line for line in text.split('\n')
                     if not line.startswith(('Update available:', 'To update, run', 'WARNING: Some updates'))).strip() + '\n'


if RAW.exists():
    listing = drop_update_notice(raw('16-01-extension-list.txt'))
    (EVIDENCE / '01-extension-list.txt').write_text(lc.mask(listing), encoding='utf-8')
    (EVIDENCE / '02-routine-help.txt').write_text(lc.mask(drop_update_notice(raw('16-02-routine-help.txt'))), encoding='utf-8')
    what_if = raw('16-03-whatif.txt').strip().split('\n')
    # PowerShell wrote the WhatIf line to the host before the captured transcript line; restore reading order.
    command = next(l for l in what_if if l.startswith('PS>'))
    message = next(l for l in what_if if l.startswith('What if:'))
    past = [l for l in raw('16-04-past-time.txt').strip().split('\n') if not l.startswith('[exit code')]
    (EVIDENCE / '03-whatif-and-past-time.txt').write_text(lc.mask(
        ENDPOINT_LINE + command + '\n' + message + '\n\n' + '\n'.join(past) + '\n'), encoding='utf-8')
    show = raw('16-05-show-full.txt').strip()
    (EVIDENCE / '04-show-blocked.txt').write_text(lc.mask(
        'PS> ./scripts/Manage-InvestigationRoutine.ps1 -Operation Show -ProjectEndpoint $endpoint\n' + show + '\n[exit code: 1]\n'),
        encoding='utf-8')
    token = raw('16-06-auth-token-error.txt').strip().split('\n')
    error = json.loads(token[1])
    (EVIDENCE / '05-azd-token.txt').write_text(lc.mask(
        token[0] + '\n' + '\n'.join(f'{k}: {v}' for k, v in error.items()) + '\n'), encoding='utf-8')
    record = json.loads(raw('13-agent-summary.json'))
    (EVIDENCE / '06-target-agent.txt').write_text(
        'PS> # the existing deployed agent (read with the Azure CLI token; selected fields)\n'
        + json.dumps({k: record[k] for k in ('name', 'latest_version', 'kind', 'status', 'environment')}, indent=2) + '\n',
        encoding='utf-8')


def evidence(name):
    return (EVIDENCE / name).read_text(encoding='utf-8')


# ---------------------------------------------------------------- course cards (title, exercise, investigate)
subprocess.run([sys.executable, str(lc.COURSE / 'unit-03-sessions/build-cards.py'), UNIT.name], check=True, cwd=lc.COURSE)
lc.brand(LAB, 'Scope of this lesson', [
    ('Preparation only', lc.CYAN),
    '     no routine was created, enabled or run',
    ('What you will see', lc.CYAN),
    '     the manifest, the wrapper script, a real dry run',
    '     and the real sign-in blocker that stopped the cloud step',
], ASSETS / 'scope.png', footer='Foundry Routines and the azure.ai.routines extension are preview.', kind='Scope', step=66)

# ---------------------------------------------------------------- real output
ext = evidence('01-extension-list.txt')
lc.text_card(LAB, LABEL, ext, ASSETS / 'ext-list.png', highlight=[r'azure\.ai\.routines'], wrap=110)
help_text = (evidence('02-routine-help.txt').split('Flags:')[0]
             + '(global flags omitted on this card; full output: evidence/02-routine-help.txt)' + chr(10))
lc.text_card(LAB, LABEL, help_text, ASSETS / 'help-1.png', highlight=[r'\(Preview\)'], wrap=140)
lc.text_card(LAB, LABEL, help_text, ASSETS / 'help-2.png', wrap=140,
             highlight=[r'^  (create|show|enable|disable|dispatch|run) '])
dry = evidence('03-whatif-and-past-time.txt')
lc.text_card(LAB, LABEL, dry, ASSETS / 'whatif-1.png', highlight=[r'^What if:'], wrap=112)
lc.text_card(LAB, LABEL, dry, ASSETS / 'whatif-2.png', highlight=[r"2000-01-01", r'\| Create requires'], wrap=112)
show = evidence('04-show-blocked.txt')
lc.text_card(LAB, LABEL, show, ASSETS / 'show-1.png', highlight=[r'^ERROR: get_routine'], wrap=104)
token = evidence('05-azd-token.txt')
blocked = show.rstrip() + chr(10) * 2 + token
lc.text_card(LAB, LABEL, blocked, ASSETS / 'show-2.png', highlight=[r'AADSTS50078', r'^message:'], wrap=104)
lc.text_card(LAB, LABEL, blocked, ASSETS / 'show-3.png', highlight=[r'^suggestion:'], wrap=104)
target = evidence('06-target-agent.txt')
header = '\n'.join((REPO / 'scripts/Manage-InvestigationRoutine.ps1').read_text(encoding='utf-8').split('\n')[3:7])
lc.text_card(LAB, 'Script header (lines 4–7) and the deployed agent record · 27 Nov 2026',
             '# scripts/Manage-InvestigationRoutine.ps1\n' + header + '\n\n' + target, ASSETS / 'target.png',
             highlight=[r'WORKIQ_TOOLBOX'], wrap=104)

# ---------------------------------------------------------------- real source
manifest = (REPO / 'deployment/routines/lighting-investigation.json').read_text(encoding='utf-8')
for index, marks in enumerate(([r'"type": "timer"', r'"at"'], [r'invoke_agent_responses_api', r'agent_name'],
                               [r'"input"', r'"description"']), 1):
    lc.text_card(LAB, 'deployment/routines/lighting-investigation.json', manifest, ASSETS / f'manifest-{index}.png',
                 highlight=marks, kind='code', first_line=1, wrap=96)
script = (REPO / 'scripts/Manage-InvestigationRoutine.ps1').read_text(encoding='utf-8').split('\n')
for index, marks in enumerate(([r'ShouldProcess'], [r'agent_name = ', r'triggers\.default\.at'], [r'--enabled=false']), 1):
    lc.text_card(LAB, 'scripts/Manage-InvestigationRoutine.ps1 · lines 41–52', '\n'.join(script[40:52]),
                 ASSETS / f'script-{index}.png', highlight=marks, kind='code', first_line=41, wrap=118)
program = (REPO / 'Services/OperationsAgent.Hosted/Program.cs').read_text(encoding='utf-8').split('\n')
lc.text_card(LAB, 'Services/OperationsAgent.Hosted/Program.cs · lines 202–216', '\n'.join(program[201:216]),
             ASSETS / 'hosted-tools.png', highlight=[r'Tools =', r'GetStreetlightStateAsync'], kind='code', first_line=202, wrap=112)
runbook = (REPO / 'docs/runbooks/routines-and-insights.md').read_text(encoding='utf-8').split('\n')
block = '\n'.join(re.sub(r'^\./scripts/Manage-InvestigationRoutine\.ps1', './Manage-InvestigationRoutine.ps1', line)
                  for line in runbook[21:34])
for index, marks in enumerate(([r'-Operation Create .* -AtUtc \$at$', r'-Operation Show'],
                               [r'-Operation Dispatch', r'-Operation Runs'],
                               [r'-Operation Enable', r'-Operation Disable']), 1):
    lc.text_card(LAB, 'docs/runbooks/routines-and-insights.md · lines 22–34 (not run in this lesson)', block,
                 ASSETS / f'runbook-{index}.png', highlight=marks, kind='code', first_line=22, wrap=118)
print('Lab 16 cards built')
