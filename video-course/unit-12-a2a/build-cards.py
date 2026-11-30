"""Evidence and concept cards for Lab 12, in the same visual language as the shared title/exercise cards.

Title, exercise and questions cards come from ../unit-03-sessions/build-cards.py and this unit's cards.json.
Run from anywhere: python unit-12-a2a/build-cards.py
"""
import json
import subprocess
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

UNIT = Path(__file__).resolve().parent
COURSE = UNIT.parent
ASSETS = UNIT / 'assets'
LAB = 'Lab 12'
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


SOURCE = COURSE / 'production-batch/assets/windows-11-12.mp4'
LABEL = 'Synthetic demo data · presenter view, not the agent tool result'


def grab(name, crop, size):
    """One genuine frame of the presenter view (436.4 s); crop is x, y, w, h in 4K source pixels."""
    target = ASSETS / name
    x, y, w, h = crop
    subprocess.run(['ffmpeg', '-v', 'error', '-y', '-ss', '436.4', '-i', str(SOURCE), '-frames:v', '1',
                    '-vf', f'crop={w}:{h}:{x}:{y},scale={size[0]}:{size[1]}:flags=lanczos', str(target)], check=True)
    image = Image.open(target).convert('RGB')
    target.unlink()
    return image


def label(draw):
    width = draw.textlength(LABEL, font=font(34, BOLD))
    draw.rectangle((1920 - width - 70, 20, 1900, 84), fill=GOLD)
    draw.text((1920 - width - 45, 28), LABEL, font=font(34, BOLD), fill='#1b1b1b')


def relationship_card():
    image, draw = card('Labs 11 · 12', 'Two ways to delegate to another agent')
    columns = [('Lab 11 · Specialist as a tool', ['The model may select the tool.', 'Security returns a typed, sanitized verdict.',
                                                  'Transport: MCP.']),
               ('Lab 12 · Peer over A2A', ['Application code delegates a task.', 'Workforce answers in free prose, over records selected for sharing.',
                                           'Discovery: the agent card.'])]
    for x, (name, lines) in zip([104, 980], columns):
        draw.text((x, 300), name, font=font(44, BOLD), fill=GOLD)
        y = 390
        for line in lines:
            y = block(draw, x, y, line, 40, 780) + 30
    draw.line((100, 760, 1840, 760), fill=RULE, width=2)
    draw.text((104, 800), 'Who owns the task, the data and the final answer?', font=font(46, BOLD), fill=WHITE)
    draw.text((110, 890), 'A protocol does not answer that for us.', font=font(38), fill=GOLD)
    image.save(ASSETS / 'card-relationship.png')


def fixture_cards():
    """The whole presenter view once, then the WO-8732 rows at twice the size. Real pixels, labelled synthetic."""
    whole = grab('fixture-frame.png', (640, 652, 2528, 1422), (1920, 1080))
    label(ImageDraw.Draw(whole))
    whole.save(ASSETS / 'fixture-labelled.png')

    rows = Image.new('RGB', (1920, 1080), '#1c1630')
    draw = ImageDraw.Draw(rows)
    draw.text((40, 110), 'Workforce Records, presenter view: the full WO-8732 record', font=font(44), fill=WHITE)
    rows.paste(grab('fixture-rows.png', (660, 1076, 1280, 320), (1920, 480)), (0, 200))      # title to call-out rate
    draw.text((40, 700), 'Technician note (same record, full width):', font=font(34), fill=DIM)
    rows.paste(grab('fixture-note.png', (677, 1392, 2465, 80), (1920, 62)), (0, 756))
    draw.text((40, 880), 'Red fields never entered the agent context. They were not redacted; they were never selected.',
              font=font(38), fill=GOLD)
    label(draw)
    rows.save(ASSETS / 'fixture-rows.png')


if __name__ == '__main__':
    relationship_card()
    fixture_cards()
