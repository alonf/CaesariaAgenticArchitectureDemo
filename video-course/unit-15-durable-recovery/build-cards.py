"""Concept card and Microsoft Learn views for Lab 15 (added 2026-11-30): what must survive a crash, and where it lives.

Title, exercise and questions cards still come from ../unit-03-sessions/build-cards.py with this unit's cards.json.
The card reuses the layout helpers of the Lab 11 comparison cards (../unit-11-specialist/build-cards.py) and the
Learn-view helper in ../unit-13-hosting/live_cards.py. Every element's rectangle goes to assets/card-geometry.json,
so highlight boxes enclose whole lines with clear space.

Facts, checked on 30 Nov 2026:
- Agent Framework workflows checkpoint at the end of each superstep, including pending requests and responses, and
  resume from a checkpoint (Learn, agent-framework/workflows/checkpoints). .NET 1.28.0 ships
  Checkpointing.FileSystemJsonCheckpointStore and the ICheckpointStore interface for your own store.
- Foundry hosted agents keep conversation history in Foundry (Responses protocol). Resilient execution is opt-in;
  recovery re-enters the handler from its beginning, is not deterministic replay, and the agent keeps its own progress
  (Learn, foundry/agents/concepts/long-running-agent-resilience).
- The Agent Framework durable extension keeps each agent session in a durable entity and runs orchestrations on the
  Durable Task Scheduler, hosted in Azure Functions or in your own worker through the Durable Task SDK
  (Learn, agent-framework/hosting/durable-extension; azure/durable-task/sdks/durable-agents-microsoft-agent-framework).
Run from anywhere: python unit-15-durable-recovery/build-cards.py
"""
import importlib.util
import json
import sys
from pathlib import Path

UNIT = Path(__file__).resolve().parent
COURSE = UNIT.parent
ASSETS = UNIT / 'assets'
CLARITY = COURSE / 'production-batch/assets/clarity'
sys.path.insert(0, str(COURSE / 'unit-13-hosting'))
import live_cards as lc  # noqa: E402

_spec = importlib.util.spec_from_file_location('lab11_cards', COURSE / 'unit-11-specialist/build-cards.py')
l11 = importlib.util.module_from_spec(_spec)
_spec.loader.exec_module(l11)
GEOMETRY = {}
COLUMNS = [(100, 290), (420, 520), (980, 400), (1420, 420)]       # (x, width): what, how, where, works on

ROWS = [
    ('Nothing (demo grade)', [
        ('In-memory sessions and waits', 'Process memory', 'Any host (Labs 03, 08 and 10)', False)]),
    ('The conversation', [
        ('Save the serialized session to your own store', 'Your database', 'Any host', False),
        ('Foundry-managed conversation history', 'Foundry', 'Foundry hosted agent', False),
        ('A durable entity', 'Durable Task Scheduler', 'Functions or any Durable Task worker', True)]),
    ('The process and its pending approvals', [
        ('Workflow checkpoints in storage, then resume', 'A checkpoint store: a file, or your own store', 'Any host (Lab 09)', False),
        ('A Durable Task orchestration', 'Durable Task Scheduler', 'Functions or any Durable Task worker', True),
        ('Foundry resilient execution: re-enters your handler; your code keeps its progress',
         'Foundry, plus your own checkpoints', 'Foundry hosted agent', False)]),
]


def durability_card():
    image, draw = l11.card('Lab 15 · Durability', 'What must survive a crash?')
    ink = l11.Ink(draw)
    for (x, width), head in zip(COLUMNS, ['What must survive', 'How', 'Where the state lives', 'Works on']):
        ink.one('heads', x, 262, head, 30, l11.GOLD, l11.BOLD, limit=x + width)
    y = 330
    for index, (label, options) in enumerate(ROWS, 1):
        draw.line((100, y - 12, 1840, y - 12), fill=l11.RULE, width=2)
        row = f'row{index}'
        bottoms = [ink.wrapped([row, f'{row}-label'], COLUMNS[0][0], y, label, 28, COLUMNS[0][1], l11.CYAN, l11.BOLD,
                               pitch=1.17)]
        top = y
        for number, (how, where, works, this_lab) in enumerate(options, 1):
            keys = [row, f'{row}-{number}']
            color = l11.GOLD if this_lab else l11.WHITE
            lows = [ink.wrapped(keys, x, top, text, 28, width, color, pitch=1.17)
                    for (x, width), text in zip(COLUMNS[1:], (how, where, works))]
            top = max(lows) + 24
        y = max(bottoms + [top]) + 10
    draw.line((100, y - 12, 1840, y - 12), fill=l11.RULE, width=2)
    ink.one('takeaway', 100, y + 4, 'Durability is where the state is stored, not where the code runs.', 34, l11.GOLD, limit=1420)
    ink.one('this-lab', 100, y + 60, 'Gold: what this lab uses. Its host is Azure Functions, running locally.', 28, l11.WHITE,
            limit=1420)
    assert y + 60 + 40 <= 1060, y
    geometry = {key: ink.rect(key, pad=12) for key in ink.boxes}
    # Sub-row boxes span the three value columns, so options read as one line of the table.
    for index, (_, options) in enumerate(ROWS, 1):
        for number in range(1, len(options) + 1):
            x, y0, w, h = geometry[f'row{index}-{number}']
            geometry[f'row{index}-{number}'] = [COLUMNS[1][0] - 12, y0, 1840 + 12 - (COLUMNS[1][0] - 12), h]
    for index in range(1, len(ROWS) + 1):
        x, y0, w, h = geometry[f'row{index}']
        geometry[f'row{index}'] = [88, y0, 1852 - 88, h]
    GEOMETRY['card-durability'] = geometry
    image.save(ASSETS / 'card-durability.png')


def learn_views():
    """Clean public stills (production-batch/assets/clarity), captured 30 Nov 2026 with a private headless Chromium."""
    GEOMETRY['learn-workflow-checkpoints-view'] = lc.learn_view(
        CLARITY / 'learn-workflow-checkpoints.png', [570, 6, 768, 432], ASSETS / 'learn-workflow-checkpoints-view.png',
        boxes={'when': [616, 86, 688, 112],                       # "Checkpoints are created at the end of each superstep ..."
               'pending': [636, 270, 670, 28]},                   # "Pending requests and responses"
        label='Microsoft Learn · 30 Nov 2026')
    GEOMETRY['learn-durable-extension-view'] = lc.learn_view(
        CLARITY / 'learn-durable-extension.png', [520, 0, 889, 500], ASSETS / 'learn-durable-extension-view.png',
        boxes={'table': [610, 118, 700, 254],                     # the whole "Choose a hosting model" table
               'byo': [618, 266, 684, 96],                        # the bring-your-own-compute row (text only)
               'scale': [616, 381, 688, 112]},                    # "When hosted in the Azure Functions Flex Consumption ..."
        label='Microsoft Learn · 30 Nov 2026')


if __name__ == '__main__':
    durability_card()
    learn_views()
    (ASSETS / 'card-geometry.json').write_text(json.dumps(GEOMETRY, indent=1), encoding='utf-8')
    print('Lab 15 cards written')
