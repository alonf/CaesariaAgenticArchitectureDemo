"""One-off edit of 27 Nov 2026 (review round): legibility and pacing fixes for Lab 14.

- terminal clips: use the vertically centred (and, for the log clip, enlarged) derived files;
- scene 01: the walkthrough panel no longer sits for 36 s; two report stills carry the middle;
- scene 03: say that the second run's wait is cut; larger first view of the failed report;
- scene 05: target.py shown closer, in three shots; phrase markers moved with the new crops.
"""
import json
from pathlib import Path

UNIT = Path(__file__).resolve().parent
OLD = '../production-batch/assets/windows-14-evaluation.mp4'

script = (UNIT / 'shooting-script.md').read_text(encoding='utf-8')
before = 'Pass, pass, fail, pass, and the last line prints the artifact folder.'
assert before in script
script = script.replace(before, 'The run takes almost three minutes; that wait is cut too. Pass, pass, fail, pass, and the last line '
                                'prints the artifact folder.')
(UNIT / 'shooting-script.md').write_text(script, encoding='utf-8')

shots = json.loads((UNIT / 'shots.json').read_text(encoding='utf-8'))
for scene in shots.values():
    for shot in scene:
        if '-terminal-' in shot['source'] and 'framed' not in shot['source']:
            shot['source'] = shot['source'].replace('-v2.mp4', '-v2-framed.mp4')

first = shots['lab14-01']
assert len(first) == 4
shots['lab14-01'] = [first[0], first[1],
                     {'source': 'assets/v2-base-checks.png', 'seconds': 4, 'narration_anchor': 'Deterministic checks over live runs'},
                     {'source': 'assets/v2-base-judge.png', 'seconds': 4, 'narration_anchor': 'A model judge scores'},
                     first[2], first[3]]

chat, checks = shots['lab14-05'][-2:]
assert chat['start'] == 160 and checks['start'] == 169.5
shots['lab14-05'] = shots['lab14-05'][:-2] + [
    {**chat, 'crop': [140, 200, 2200, 1238]},
    {'source': OLD, 'start': 161.5, 'seconds': 0.5, 'crop': [440, 880, 2200, 1238], 'narration_anchor': 'For each question'},
    {**checks, 'crop': [200, 1000, 2000, 1125]}]
(UNIT / 'shots.json').write_text(json.dumps(shots, indent=1), encoding='utf-8')

edits = json.loads((UNIT / 'teaching-edits.json').read_text(encoding='utf-8'))
markers = edits['phrase_markers']
for marker in markers['lab14-01']:
    if marker['phrase'] == 'Separate three kinds of evidence':
        marker['seconds'] = 4.4
moved = {
    'the chat function is the adapter': [132, 73, 1237, 61],
    'it captures Hub state before': [70, 273, 678, 57],
    'sends the actual question': [70, 315, 1744, 57],
    'and stores the response': [70, 525, 1534, 141],
    'then inspects': [88, 139, 1303, 63],
    'which required tools completed': [155, 552, 1610, 63],
    'and that no direct device write': [155, 598, 1457, 63],
}
for marker in markers['lab14-05']:
    marker['rect'] = moved[marker['phrase']]
(UNIT / 'teaching-edits.json').write_text(json.dumps(edits, indent=1), encoding='utf-8')
print('Lab 14 review-round edit applied')
