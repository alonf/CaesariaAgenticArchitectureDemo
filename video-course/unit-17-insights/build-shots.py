"""Writes shots.json for the 2026-11-27 re-cut. Cards come from build-cards.py; two clips are the
real Lab 11 runs already used (and privacy-reviewed) in the previous cut."""
import json
from pathlib import Path

FAILURE = [1216, 324, 704, 396]


def s(name, anchor=None, seconds=4):
    shot = {'source': f'assets/{name}.png', 'seconds': seconds}
    if anchor:
        shot['narration_anchor'] = anchor
    return shot


def v(source, start, seconds, anchor, **extra):
    return {'source': f'../production-batch/assets/{source}', 'start': start, 'seconds': seconds,
            'narration_anchor': anchor, **extra}


shots = {
    'lab17-01': [s('title'), s('help', 'Foundry Insights works from the other side'),
                 s('monitors', "The repository's reader utility"), s('csproj', 'One caveat about the tool', 8)],
    'lab17-02': [s('reader-1'), s('reader-2', 'After a successful pass'), s('reader-3', 'If anything throws'),
                 s('missing', 'Here is that path for real', 8)],
    'lab17-03': [s('loop'), v('windows-10b-11.mp4', 548, 4, 'Observation', focus=FAILURE,
                               point=[1568, 626, 300, 42]),
                 s('loop', 'Hypothesis'), v('windows-11-12.mp4', 110, 8, 'A later consultation completed')],
    'lab17-04': [s('test1-a'), s('test1-b', 'Its assertions require status O K'), s('test2-a', 'The second test returns'),
                 s('test2-b', 'Its assertions require that same status', 8)],
    'lab17-05': [s('tests-run-1'), s('tests-run-2', 'In the second'), s('tests-run-3', 'The summary', 8)],
    'lab17-06': [s('exercise', seconds=10), s('questions', 'Then investigate five questions', 10)],
}
unit = Path(__file__).resolve().parent
(unit / 'shots.json').write_text(json.dumps(shots, indent=1), encoding='utf-8')
(unit / 'teaching-edits.json').write_text(json.dumps(
    {'inserts': [], 'revisions': {}, 'shots': {}, 'phrase_markers': {}}, indent=1), encoding='utf-8')
print('shots.json written')
