"""One-off edit of 27 Nov 2026: put the real terminal footage and the two fresh reports into Lab 14.

Rewrites scenes 02-04 (and the first sentence of 05) of shooting-script.md, the matching entries of
shots.json, and prunes phrase markers that pointed at the replaced footage. Kept for the record;
running it twice is harmless only on the pre-edit files saved in ../.build/lab14-*.before-live.*.
"""
import json
import re
from pathlib import Path

UNIT = Path(__file__).resolve().parent
script = (UNIT / 'shooting-script.md').read_text(encoding='utf-8')
head, *scenes = re.split(r'^(?=## )', script, flags=re.M)

scenes[1] = """## 02 — Read the requirement, then run
**Picture:** cases.json with the narrated lines boxed; launcher parameters; real terminal footage of the launcher run that ends in ERROR.

**Narration:** Open evaluation, assert demo, cases dot json. Current state requires a completed authoritative read, and forbids a change. Forgotten override also requires work knowledge before explaining the supported cause. The baseline is the real Session-stage composition. The governed arm is the cumulative local composition. We compare them against the same requirements. The PowerShell launcher selects the arm and the cases. Here is the real run, recorded in a terminal. The launcher starts current state in the baseline arm. About a minute later, a wait we cut, it prints error with the path of a log, and stops with exit code two. So the first attempt gives no result. Always run on a dedicated instance, because the harness resets fixtures and supplies scripted decisions. On a Mac, use the Python module command from the lab notes.

"""
scenes[2] = """## 03 — An evaluation error is not an agent failure
**Picture:** Report of the failed run: banner, ERROR row expanded, raw scores expanded; terminal printing the end of the run log; terminal running the wrapper to the artifact-folder line.

**Narration:** Open the report that this run produced. The yellow banner says captured, not live. It comes from the captured switch, which marks a report that is shown after the run instead of being produced in front of an audience. The results under it are real. There is one row, and its result is error. Expand it: the deterministic checks passed, and the agent did complete get streetlight state. Now expand raw scores and observations. Scores is an empty list. The judge returned nothing, and the report does not say why. So print the end of the run log. The judge's client received more than one credential, and the provider rejected them as mutually exclusive. Therefore the report says error, not pass, and not a behavioral fail. The lab notes include a small wrapper that gives the judge Azure sign-in only. We ran the same two cases through it, without changing the agent or the requirements. Pass, pass, fail, pass, and the last line prints the artifact folder. Missing measurement must never silently become success.

"""
scenes[3] = """## 04 — Compare the actual results
**Picture:** Report of the complete run: table, the failed baseline row expanded, its execution check, answer, judge rationale and raw scores, then the judge model in the header.

**Narration:** The complete run passed current state in both arms. For forgotten override, the baseline failed. Expand that row. The deterministic check names what is missing: a completed search work knowledge. In its answer, the baseline agent says it does not have a work-record search tool. That honest limitation is safer than inventing a work order, yet it does not satisfy the requested capability. The judge explains its verdict from the same evidence. Expand raw scores and observations: the judge status is ok, and requirement violation is true. So this fail is a measured result, unlike the earlier error. Keep two cautions in mind. The judge is a G P T five point five deployment, the same model family this course's agent uses by default, so its agreement is weaker evidence than an independent check. And this comparison adds capabilities and controls together. It does not isolate the causal effect of one policy. The asterisks and pound signs are raw Markdown, printed as the agent returned it.

"""
old = '**Narration:** The governed answer cites'
assert old in scenes[4]
scenes[4] = scenes[4].replace(old, '**Narration:** Now expand the governed row. The governed answer cites').replace(
    '**Picture:** Governed evidence and tool list;',
    '**Picture:** Governed row expanded in the same report: evidence, tool list, recommendation;')
title = head.split('\n', 1)[0]
head = (title + '\n\nReal local Windows execution. Code footage: 25 Nov 2026 take, baseline `59017d7`. Evaluation runs, '
        'terminal footage and both reports: 27 Nov 2026 (runs `20261127T112542Z-fb1702` and `20261127T112736Z-2b976c`). '
        'Synthetic review narration. Holds are labelled.\n\n')
(UNIT / 'shooting-script.md').write_text(head + ''.join(scenes), encoding='utf-8')

BATCH = '../production-batch/assets/'
ERROR_RUN, FULL_RUN, LOG = 'windows-14-terminal-error-v2.mp4', 'windows-14-terminal-run-v2.mp4', 'windows-14-terminal-log-v2.mp4'
REPORT_ERROR, REPORT_FINAL = 'windows-14-report-error-v2.mp4', 'windows-14-report-final-v2.mp4'


def v(source, start, seconds, anchor=None):
    shot = {'source': BATCH + source, 'start': start, 'seconds': seconds}
    if anchor:
        shot['narration_anchor'] = anchor
    return shot


def st(name, anchor=None):
    shot = {'source': f'assets/{name}.png', 'seconds': 4}
    if anchor:
        shot['narration_anchor'] = anchor
    return shot


shots = json.loads((UNIT / 'shots.json').read_text(encoding='utf-8'))
shots['lab14-02'] = shots['lab14-02'][:2] + [v(ERROR_RUN, 6.0, 8.0, 'Here is the real run'),
                                             v(ERROR_RUN, 81.5, 5.0, 'About a minute later')]
shots['lab14-03'] = [
    st('v2-error-banner'), st('v2-error-row', 'There is one row'), v(REPORT_ERROR, 12.6, 4.0, 'Expand it'),
    st('v2-error-open', 'the deterministic checks passed'), v(REPORT_ERROR, 18.9, 4.0, 'Now expand raw scores'),
    st('v2-error-raw', 'Scores is an empty list'), v(LOG, 7.0, 6.0, 'So print the end of the run log'),
    v(FULL_RUN, 4.5, 9.5, 'The lab notes include a small wrapper'), v(FULL_RUN, 178.0, 5.0, 'Pass, pass, fail, pass')]
shots['lab14-04'] = [
    st('v2-final-table-pass'), st('v2-final-table-fail', 'For forgotten override'), v(REPORT_FINAL, 20.3, 4.0, 'Expand that row'),
    st('v2-base-checks', 'The deterministic check names'), st('v2-base-answer', 'In its answer'),
    st('v2-base-judge', 'The judge explains its verdict'), v(REPORT_FINAL, 40.2, 4.0, 'Expand raw scores and observations'),
    st('v2-base-raw', 'the judge status is ok'), st('v2-final-judge-model', 'Keep two cautions'),
    st('v2-final-table-fail', 'And this comparison adds'), st('v2-base-markdown', 'The asterisks and pound signs')]
shots['lab14-05'] = [v(REPORT_FINAL, 71.2, 4.0), st('v2-gov-evidence', 'cites the seeded work order'),
                     st('v2-gov-tools', 'Its completed tools include'),
                     st('v2-gov-recommend', 'It recommends a controlled next step')] + shots['lab14-05'][1:]
(UNIT / 'shots.json').write_text(json.dumps(shots, indent=1), encoding='utf-8')

edits = json.loads((UNIT / 'teaching-edits.json').read_text(encoding='utf-8'))
markers = edits['phrase_markers']
keep02 = ('Current state requires', 'and forbids a change', 'Forgotten override also requires', 'The PowerShell launcher selects')
markers['lab14-02'] = [m for m in markers['lab14-02'] if m['phrase'] in keep02]
markers['lab14-03'], markers['lab14-04'] = [], []
gone = ('cites the seeded work order', 'Its completed tools include', 'It recommends a controlled next step')
markers['lab14-05'] = [m for m in markers['lab14-05'] if m['phrase'] not in gone]
(UNIT / 'teaching-edits.json').write_text(json.dumps(edits, indent=1), encoding='utf-8')
print('scene 05 markers kept:', [m['phrase'] for m in markers['lab14-05']])
