"""Evidence and concept cards for Lab 10, in the same visual language as the shared title/exercise cards.

Title, exercise and questions cards come from ../unit-03-sessions/build-cards.py and this unit's cards.json.
Run from anywhere: python unit-10-tool-approval/build-cards.py
"""
import json
import subprocess
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

UNIT = Path(__file__).resolve().parent
COURSE = UNIT.parent
ASSETS = UNIT / 'assets'
LAB = 'Lab 10'
FONT, BOLD, MONO = 'C:/Windows/Fonts/segoeui.ttf', 'C:/Windows/Fonts/seguisb.ttf', 'C:/Windows/Fonts/consola.ttf'
CYAN, GOLD, WHITE, DIM, RULE = '#8de6ed', '#ffd54f', 'white', '#c9c4d6', '#6f6a85'
GEOMETRY = {}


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


def workitems_card():
    """Values are read from the evidence saved during the recorded session, so the card cannot drift from it."""
    evidence = COURSE / 'production-batch/evidence'
    before = json.loads((evidence / '10v2-before-workitems.json').read_text(encoding='utf-8'))
    denied = json.loads((evidence / '10v2-denied-workitems.json').read_text(encoding='utf-8'))
    runs = json.loads((evidence / '10v2-runs.json').read_text(encoding='utf-8'))
    writes = [call for call in runs['denied']['trace'] if call['call'].startswith('create_maintenance_work_item(')]
    assert before == [] and denied == []
    assert len(writes) == 2 and all(call['status'] == 'denied - did not run' for call in writes), writes
    image, draw = card(f'{LAB} · Saved evidence', 'Work-item list: before the run, after Deny')
    draw.text((104, 250), 'Saved GET /api/operations-agent/remediation/work-items responses', font=font(30), fill=DIM)
    y = 370
    for key, name, value in [('before', 'Before the investigation   (10v2-before-workitems.json)', before),
                             ('denied', 'After the denied run   (10v2-denied-workitems.json)', denied)]:
        draw.line((100, y - 22, 1840, y - 22), fill=RULE, width=2)
        draw.text((104, y), name, font=font(40), fill=CYAN)
        draw.text((104, y + 70), json.dumps(value) + '      ' + str(len(value)) + ' items', font=font(60, MONO), fill=WHITE)
        GEOMETRY[key] = [90, y - 12, 1500, 172]
        y += 220
    draw.text((110, 880), 'Two requests for the write, two refusals, nothing filed.', font=font(38), fill=GOLD)
    image.save(ASSETS / 'card-workitems.png')
    (ASSETS / 'card-geometry.json').write_text(json.dumps({'card-workitems': GEOMETRY}, indent=1), encoding='utf-8')


if __name__ == '__main__':
    workitems_card()
