"""Title, exercise and questions cards for Labs 03-07 on the approved course background.

Usage (from video-course/):  python unit-03-sessions/build-cards.py unit-04-knowledge
Reads <unit>/cards.json and writes <unit>/assets/title.png, exercise.png and questions.png.
One script for the five labs keeps their cards identical in layout.
"""
import json
import sys
import textwrap
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parents[1]
unit = ROOT / sys.argv[1]
spec = json.loads((unit / 'cards.json').read_text(encoding='utf-8'))
LAB = f"Lab {spec['lab']:02}"
FONT, BOLD = 'C:/Windows/Fonts/segoeui.ttf', 'C:/Windows/Fonts/seguisb.ttf'
CYAN, GOLD, WHITE = '#8de6ed', '#ffd54f', 'white'


def card():
    canvas = Image.open(ROOT / 'unit-00-agentic-csharp/assets/signature-background.png').convert('RGB').resize((1920, 1080))
    draw = ImageDraw.Draw(canvas)

    def write(x, y, text, size, color=WHITE, font=FONT, limit=1820):
        face = ImageFont.truetype(font, size)
        assert draw.textbbox((x, y), text, font=face)[2] < limit, text
        draw.text((x, y), text, font=face, fill=color)
    return canvas, write


def numbered(write, items, top, bottom):
    """Numbered lines, evenly spaced; a long item wraps onto an indented second line."""
    rows = [textwrap.wrap(item, 62) for item in items]
    lines = sum(len(r) for r in rows)
    step = min(100, (bottom - top) / (lines + .35 * (len(rows) - 1)))
    size = 44 if step >= 78 else 40
    y = top
    for index, row in enumerate(rows, 1):
        for n, line in enumerate(row):
            write(110 if n == 0 else 163, y, (f'{index}. ' if n == 0 else '') + line, size)
            y += step if n == len(row) - 1 else step * .78
        y += step * .35 if len(rows) > 1 and step < 100 else 0


canvas, write = card()
write(100, 70, 'Agentic C# · Building C# Agentic Systems with MAF and Foundry', 38, CYAN)
write(100, 300, LAB, 130, WHITE, BOLD)
for n, line in enumerate(line for part in spec['title']['title'].splitlines() for line in textwrap.wrap(part, 44)):
    write(104, 500 + n * 88, line, 68)
write(106, 790, spec['title']['outcome'], 38, GOLD, limit=1400)
canvas.save(unit / 'assets/title.png')

canvas, write = card()
write(100, 70, f'Agentic C# · {LAB} · Exercise', 38, CYAN)
write(100, 160, spec['exercise']['title'], 64)
numbered(write, spec['exercise']['steps'], 300, 800)
write(110, 860, spec['exercise']['takeaway'], 38, GOLD, limit=1400)
canvas.save(unit / 'assets/exercise.png')

canvas, write = card()
write(100, 70, f'Agentic C# · {LAB} · Investigate', 38, CYAN)
write(100, 160, spec['questions']['title'], 64)
numbered(write, spec['questions']['items'], 300, 800)
write(110, 860, spec['questions']['next'], 38, GOLD, limit=1400)
canvas.save(unit / 'assets/questions.png')
print('cards written for', unit.name)
