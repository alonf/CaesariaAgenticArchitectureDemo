"""Lab 17 pictures for the 2026-11-27 re-cut: brand cards, masked real-output cards, real source lines.

Raw command output is git-ignored under production-batch/evidence/live-20261127; masked copies are in evidence/.
"""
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
LAB = '17'
LABEL = 'Real output · 27 Nov 2026 · identifiers masked'


def raw(name):
    return (RAW / name).read_text(encoding='utf-8-sig').replace('\r\n', '\n').strip() + '\n'


if RAW.exists():
    (EVIDENCE / '01-help-and-invalid-endpoint.txt').write_text(
        lc.mask(raw('17-01-help.txt') + '\n' + raw('17-02-invalid-endpoint.txt')), encoding='utf-8')
    (EVIDENCE / '02-list-monitors.txt').write_text(
        lc.mask(raw('17-03-list-monitors-agent.txt') + '\n' + raw('17-04-list-monitors-all.txt'))
        .replace('https://<account>.services.ai.azure.com/api/projects/<project>', '$endpoint'), encoding='utf-8')
    missing = raw('17-05-missing-monitor.txt')
    # The service error body repeats the same message as an escaped JSON string; keep the first statement of it.
    head, tail = missing.split('{\n  "error"', 1)
    (EVIDENCE / '03-missing-monitor.txt').write_text(
        lc.mask(head).replace('https://<account>.services.ai.azure.com/api/projects/<project>', '$endpoint')
        + "(service error body: Agent Insights monitor 'no-such-monitor' was not found; code NotFoundError)\n"
        + tail.strip().split('\n')[-1] + '\n', encoding='utf-8')
    tests = raw('17-06-tests.txt')
    keep = [line for line in tests.split('\n') if re.search(
        r'^PS>|\[STARTING\]|\[FINISHED\]|Received HTTP response headers|Execution attempt|TEST EXECUTION SUMMARY|Total:|exit code', line)]
    (EVIDENCE / '04-regression-tests.txt').write_text(lc.mask('\n'.join(
        re.sub(r'Caesarea\.Deterministic\.Tests\.OperationsAgentApiTests\.', '', line).strip() if 'PS>' not in line else line
        for line in keep)) + '\n', encoding='utf-8')
    (EVIDENCE / '04-regression-tests-full.txt').write_text(lc.mask(tests), encoding='utf-8')


def evidence(name):
    return (EVIDENCE / name).read_text(encoding='utf-8')


# ---------------------------------------------------------------- course cards (title, exercise, investigate)
subprocess.run([sys.executable, str(lc.COURSE / 'unit-03-sessions/build-cards.py'), UNIT.name], check=True, cwd=lc.COURSE)
lc.brand(LAB, 'The engineering loop', [
    ('1. Observation', lc.CYAN), '     the caller gave up while the specialist was still working',
    ('2. Hypothesis', lc.CYAN), '     a ten-second HTTP attempt budget, shorter than the work',
    ('3. Intervention', lc.CYAN), '     a longer budget for that client; no automatic retry of the POST',
    ('4. Regression test, then validate', lc.CYAN), '     model-free boundary tests, run again on 27 Nov 2026',
], ASSETS / 'loop.png', kind='Method', size=36, step=64)

# ---------------------------------------------------------------- real output
monitors = evidence('02-list-monitors.txt')
lc.text_card(LAB, LABEL, monitors, ASSETS / 'monitors.png', highlight=[r'"count":0'], wrap=112)
missing = evidence('03-missing-monitor.txt')
lc.text_card(LAB, LABEL, missing, ASSETS / 'missing.png', highlight=[r'"complete":false', r'exit code: 2'], wrap=112)
local = evidence('01-help-and-invalid-endpoint.txt')
lc.text_card(LAB, LABEL, local, ASSETS / 'help.png', highlight=[r'^FoundryInsights <'], wrap=112)
lc.text_card(LAB, LABEL, local, ASSETS / 'invalid.png', highlight=[r'A valid HTTPS', r'exit code: 1'], wrap=112)
tests = evidence('04-regression-tests.txt')
lc.text_card(LAB, 'Real output, selected lines · 27 Nov 2026 · full log: evidence/04-regression-tests-full.txt', tests,
             ASSETS / 'tests-run-1.png', highlight=[r'after 11\d\d\d\.\d+ms - 200', r'Timeout \[FINISHED\]'], wrap=118)
lc.text_card(LAB, 'Real output, selected lines · 27 Nov 2026 · full log: evidence/04-regression-tests-full.txt', tests,
             ASSETS / 'tests-run-2.png', highlight=[r"Result: '503'", r'Repeated \[FINISHED\]'], wrap=118)
lc.text_card(LAB, 'Real output, selected lines · 27 Nov 2026 · full log: evidence/04-regression-tests-full.txt', tests,
             ASSETS / 'tests-run-3.png', highlight=[r'Total: 2'], wrap=118)

# ---------------------------------------------------------------- real source
reader = (REPO / 'tools/FoundryInsights/Program.cs').read_text(encoding='utf-8').split('\n')
READER = 'tools/FoundryInsights/Program.cs'
lc.text_card(LAB, f'{READER} · lines 59–80', '\n'.join(reader[58:80]), ASSETS / 'reader-1.png',
             highlight=[r'GetInsightsAsync', r'includeDetails: true', r'ids\.Add'], kind='code', first_line=59, wrap=104)
lc.text_card(LAB, f'{READER} · lines 59–80', '\n'.join(reader[58:80]), ASSETS / 'reader-2.png',
             highlight=[r'complete = true'], kind='code', first_line=59, wrap=104)
lc.text_card(LAB, f'{READER} · lines 59–80', '\n'.join(reader[58:80]), ASSETS / 'reader-3.png',
             highlight=[r'complete = false', r'return 2'], kind='code', first_line=59, wrap=104)
project = (REPO / 'tools/FoundryInsights/FoundryInsights.csproj').read_text(encoding='utf-8')
lc.text_card(LAB, 'tools/FoundryInsights/FoundryInsights.csproj', project, ASSETS / 'csproj.png',
             highlight=[r'Azure\.AI\.Projects" Version'], kind='code', first_line=1, wrap=108)
tests_source = (REPO / 'Tests/Caesarea.Deterministic.Tests/OperationsAgentApiTests.cs').read_text(encoding='utf-8').split('\n')
TESTS = 'Tests/Caesarea.Deterministic.Tests/OperationsAgentApiTests.cs'
for name, first, last, marks in (
        ('test1-a', 25, 38, [r'FromSeconds\(11\)']),
        ('test1-b', 25, 38, [r'Assert\.']),
        ('test2-a', 40, 53, [r'ServiceUnavailable\);$']),
        ('test2-b', 40, 53, [r'Assert\.'])):
    lc.text_card(LAB, f'{TESTS} · lines {first}–{last}', '\n'.join(tests_source[first - 1:last]), ASSETS / f'{name}.png',
                 highlight=marks, kind='code', first_line=first, wrap=100)
print('Lab 17 cards built')
