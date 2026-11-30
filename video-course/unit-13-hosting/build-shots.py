"""Writes shots.json for the 2026-11-27 re-cut. Video times are seconds in windows-13-hosting-v2.mp4
(action log: production-batch/assets/hosting-v2-stills/take13-log.json)."""
import json
from pathlib import Path

V = '../production-batch/assets/windows-13-hosting-v2.mp4'
HABITAT = [150, 560, 924, 520]


def v(start, seconds, anchor=None, **extra):
    shot = {'source': V, 'start': start, 'seconds': seconds}
    if anchor:
        shot['narration_anchor'] = anchor
    return {**shot, **extra}


def s(name, anchor=None, seconds=4):
    shot = {'source': f'assets/{name}.png', 'seconds': seconds}
    if anchor:
        shot['narration_anchor'] = anchor
    return shot


shots = {
    'lab13-01': [s('title'), s('compare-1', 'Hosting changes where'), s('compare-2', 'A habitat is'),
                 s('compare-3', 'A toolbox is'), s('compare-4', 'Work IQ is one such tool'),
                 s('compare-5', 'Hosted agents, toolboxes and Work IQ are preview', 8)],
    'lab13-02': [v(5.6, 5.6), s('z-dialog', 'It lists one change'), v(23.0, 1.3, 'Confirm.'),
                 s('z-ready', 'The banner reports'), s('z-nowplaying', 'One caution', 8)],
    'lab13-03': [v(45.6, 5.5), s('z-local-badge', 'The badge says'), v(57.1, 4.2, 'Ask about'),
                 v(71.8, 5.0, 'This is a real model call'), s('z-local-answer-1', 'The answer names'),
                 s('z-local-answer-2', 'It also cites'), s('z-local-trace', 'The capability trace', 8)],
    'lab13-04': [v(98.9, 3.2), s('z-habitat-local', 'Local, Aspire is selected'),
                 v(107.1, 4.0, 'Now select Foundry Hosted', focus=HABITAT),
                 s('z-habitat-hosted', 'the label in the corner', 8)],
    'lab13-05': [v(124.4, 3.0), s('z-hosted-badge', 'the badge now says'), v(132.2, 4.6, 'Ask the same question'),
                 v(148.9, 4.0, 'Read the hosted answer'), s('z-hosted-answer', 'It says'),
                 s('z-hosted-footer', 'The footer is careful'), s('z-hosted-wide', 'Meanwhile the map', 8)],
    'lab13-06': [s('cli-agent-1'), s('cli-agent-2', 'The container speaks'), s('cli-agent-3', 'And one environment setting'),
                 s('cli-toolbox-1', 'Next, ask that toolbox'), s('cli-toolbox-2', 'The tools list call fails'),
                 s('cli-call-1', 'Finally, a direct call'), s('cli-call-2', 'The cloud Hub reports'),
                 v(163.6, 6.8, 'Return the habitat to Local', focus=HABITAT)],
    'lab13-07': [s('code-toolbox'), s('code-tools', "The agent's own tool list"),
                 s('code-protocol', 'Last, Add Foundry Responses', 8)],
    'lab13-08': [s('exercise', seconds=10), s('questions', 'Then investigate four questions', 10)],
}
unit = Path(__file__).resolve().parent
(unit / 'shots.json').write_text(json.dumps(shots, indent=1), encoding='utf-8')
(unit / 'teaching-edits.json').write_text(json.dumps(
    {'inserts': [], 'revisions': {}, 'shots': {}, 'phrase_markers': {}}, indent=1), encoding='utf-8')
print('shots.json written')
