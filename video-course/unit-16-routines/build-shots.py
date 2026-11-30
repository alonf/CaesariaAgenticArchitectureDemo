"""Writes shots.json for the 2026-11-27 re-cut. All pictures are cards built by build-cards.py."""
import json
from pathlib import Path


def s(name, anchor=None, seconds=4):
    shot = {'source': f'assets/{name}.png', 'seconds': seconds}
    if anchor:
        shot['narration_anchor'] = anchor
    return shot


shots = {
    'lab16-01': [s('title'), s('manifest-1', 'A Foundry routine pairs'), s('ext-list', 'The commands come from'),
                 s('help-1', 'Its help text says'), s('help-2', 'it lists the verbs'), s('scope', 'One thing up front', 8)],
    'lab16-02': [s('manifest-1'), s('manifest-2', 'The action invokes'), s('manifest-3', 'The input is the stored prompt'),
                 s('hosted-tools', 'Enforcement is the deployed composition', 8)],
    'lab16-03': [s('script-1'), s('script-2', 'Otherwise it fills'), s('script-3', 'it always passes'),
                 s('whatif-1', 'Now the real dry run'), s('whatif-2', 'Then pass a time in the past', 8)],
    'lab16-04': [s('show-1'), s('show-2', 'Asking A Z D for a Foundry token'), s('show-3', 'That is where an unattended helper'),
                 s('target', 'There is a second finding', 8)],
    'lab16-05': [s('runbook-1'), s('runbook-2', 'For a rehearsal'), s('runbook-3', 'Enable only', 8)],
    'lab16-06': [s('exercise', seconds=10), s('questions', 'Then investigate five questions', 10)],
}
unit = Path(__file__).resolve().parent
(unit / 'shots.json').write_text(json.dumps(shots, indent=1), encoding='utf-8')
(unit / 'teaching-edits.json').write_text(json.dumps(
    {'inserts': [], 'revisions': {}, 'shots': {}, 'phrase_markers': {}}, indent=1), encoding='utf-8')
print('shots.json written')
