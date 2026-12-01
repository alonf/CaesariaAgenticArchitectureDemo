"""Evidence and concept cards for Lab 08, in the same visual language as the shared title/exercise cards.

Title, exercise and questions cards come from ../unit-03-sessions/build-cards.py and this unit's cards.json.
Run from anywhere: python unit-08-interactive-input/build-cards.py
"""
import json
import subprocess
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

UNIT = Path(__file__).resolve().parent
COURSE = UNIT.parent
ASSETS = UNIT / 'assets'
LAB = 'Lab 08'
FONT, BOLD, MONO = 'C:/Windows/Fonts/segoeui.ttf', 'C:/Windows/Fonts/seguisb.ttf', 'C:/Windows/Fonts/consola.ttf'
CYAN, GOLD, WHITE, DIM, RULE = '#8de6ed', '#ffd54f', 'white', '#c9c4d6', '#6f6a85'


def font(size, face=FONT):
    return ImageFont.truetype(face, size)


def card(crumb, title):
    """Course background with the shared header: cyan breadcrumb at 38, title at 64."""
    image = Image.open(COURSE / 'unit-00-agentic-csharp/assets/signature-background.png').convert('RGB').resize((1920, 1080))
    draw = ImageDraw.Draw(image)
    draw.text((100, 70), f'Agentic C# · {crumb}', font=font(38), fill=CYAN)
    draw.text((100, 160), title, font=font(64), fill=WHITE)
    return image, draw


def block(draw, x, y, text, size, width, color=WHITE, face=FONT, pitch=1.28):
    """Word-wrapped text; returns the y below the last line."""
    lines, line = [], ''
    for word in text.split():
        trial = (line + ' ' + word).strip()
        if draw.textlength(trial, font=font(size, face)) <= width or not line:
            line = trial
        else:
            lines.append(line)
            line = word
    for line in lines + [line]:
        draw.text((x, y), line, font=font(size, face), fill=color)
        y += round(size * pitch)
    return y


# Geometry is shared with the phrase markers in teaching-edits.json (Labs 08, 09 and 10).
COLUMN_X, COLUMN_W, ROW_Y = [400, 900, 1400], 440, [372, 500, 620, 740, 860]


def approvals_card():
    """Facts follow EnergyMcpTools.cs, RemediationWorkflowService.cs (RequestPort, RequestInfoEvent, checkpointed runs in RemediationRunStore.cs), ToolApprovalResolver.cs and PendingApprovalStore.cs."""
    image, draw = card('Labs 08 · 09 · 10', 'Three ways to ask a human before acting')
    heads = [('Lab 08', 'MCP tool requests input'), ('Lab 09', 'Planned workflow gate'), ('Lab 10', 'Runtime tool approval')]
    for x, (lab, name) in zip(COLUMN_X, heads):
        draw.text((x, 262), lab, font=font(30, BOLD), fill=GOLD)
        draw.text((x, 300), name, font=font(34, BOLD), fill=WHITE)
    rows = [
        ('Who asks', ['The remote MCP tool, from the server',
                      'The workflow graph: a request port at the approval step',
                      'The agent runtime, around a protected function']),
        ('When', ['In the middle of the tool call',
                  'At a planned step, before Execute',
                  'When the model selects the function, before it runs']),
        ('Decision is bound to', ['A one-use request state for this asset (5 minutes)',
                                  'The validated state revision of the asset',
                                  'That one call: its call id and arguments']),
        ('Where the wait lives', ['Server: request state in memory. Client: pending store in memory',
                                  'In memory, or checkpointed to a file store',
                                  'In memory: pending store, then the same session resumes']),
        ('Survives a restart?', ['No', 'When checkpointed (Lab 09 shows both)', 'No']),
    ]
    bottoms = []
    for index, (y, (label, cells)) in enumerate(zip(ROW_Y, rows)):
        draw.line((100, y - 12, 1840, y - 12), fill=RULE, width=2)
        low = block(draw, 100, y, label, 30, 280, CYAN, BOLD)
        for x, cell in zip(COLUMN_X, cells):
            low = max(low, block(draw, x, y, cell, 30, COLUMN_W))
        assert index + 1 == len(ROW_Y) or low <= ROW_Y[index + 1] - 16, (label, low)
        bottoms.append(low)
    footer = ['Any wait can be made durable by persisting its state:', 'workflow checkpoints (Lab 09), Durable Task (Lab 15).']
    y = bottoms[-1] + 22
    widths = []
    for line in footer:
        widths.append(draw.textlength(line, font=font(32)))
        assert widths[-1] < 1300, line
        draw.text((100, y), line, font=font(32), fill=GOLD)
        y += 42
    assert y <= 1060, y
    # Rectangles for the phrase markers of Labs 08, 09 and 10 (whole columns, the restart row, the footer).
    geometry = {f'column{n + 1}': [x - 16, 250, COLUMN_W + 36, bottoms[-1] - 250 + 12] for n, x in enumerate(COLUMN_X)}
    geometry['restart'] = [84, ROW_Y[-1] - 10, 1770, bottoms[-1] - ROW_Y[-1] + 18]
    geometry['footer'] = [86, bottoms[-1] + 8, round(max(widths)) + 32, y - bottoms[-1] + 4]
    (ASSETS / 'card-approvals-geometry.json').write_text(json.dumps(geometry, indent=1), encoding='utf-8')
    image.save(ASSETS / 'card-approvals.png')


def mrtr_card():
    image, draw = card(LAB, 'MRTR = multi round-trip request (MCP)')
    steps = [
        '1.  The agent calls the remote tool.',
        '2.  The server answers "input required": a question, a schema, a one-use request state.',
        '3.  The MCP client asks the operator.',
        '4.  The client repeats the call with the answer and the request state.',
        '5.  The tool continues: it restores, or it cancels with no change.',
    ]
    y = 310
    for step in steps:
        y = block(draw, 110, y, step, 44, 1650) + 36
    draw.text((110, 880), 'For the agent this is still one tool invocation.', font=font(38), fill=GOLD)
    image.save(ASSETS / 'card-mrtr.png')


def hub_denied_card():
    """Values are read from the saved GET responses, so the card cannot drift from the evidence."""
    evidence = COURSE / 'production-batch/evidence'
    before = json.loads((evidence / '08-before.json').read_text(encoding='utf-8'))
    after = json.loads((evidence / '08-denied.json').read_text(encoding='utf-8'))
    image, draw = card(f'{LAB} · Saved evidence', 'Hub snapshot: before the request, after Deny')
    draw.text((104, 250), 'Saved GET /api/energy/assets/L-417 responses: 08-before.json, 08-denied.json', font=font(30), fill=DIM)
    draw.text((760, 320), 'Before', font=font(36, BOLD), fill=GOLD)
    draw.text((1300, 320), 'After Deny', font=font(36, BOLD), fill=GOLD)
    fields = [
        ('stateRevision', lambda s: s['stateRevision']),
        ('reportedIsOn', lambda s: str(s['reportedIsOn']).lower()),
        ('manualOverride', lambda s: str(s['manualOverride']).lower()),
        ('lastCommand.operation', lambda s: s['lastCommand']['operation']),
        ('lastCommand.correlationId', lambda s: s['lastCommand']['correlationId'][:12] + '…'),
        ('isAnomalous', lambda s: str(s['isAnomalous']).lower()),
    ]
    y = 396
    for name, read in fields:
        assert read(before) == read(after), name
        draw.line((100, y - 10, 1840, y - 10), fill=RULE, width=2)
        draw.text((104, y), name, font=font(38), fill=CYAN)
        draw.text((760, y), str(read(before)), font=font(38), fill=WHITE)
        draw.text((1300, y), str(read(after)), font=font(38), fill=WHITE)
        y += 76
    draw.text((110, 880), 'No new command receipt. The denial changed nothing at the Hub.', font=font(38), fill=GOLD)
    image.save(ASSETS / 'card-hub-denied.png')


if __name__ == '__main__':
    approvals_card()
    mrtr_card()
    hub_denied_card()
