"""Compose Lab 01's title, outcome, exercise and question cards on the approved course background.

Cards are built as progressive reveals: one PNG per build, so no card sits static for long.
Run from anywhere: python -X utf8 build-cards.py
"""
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

unit = Path(__file__).resolve().parent
background = unit.parent / 'unit-00-agentic-csharp/assets/signature-background.png'
CYAN, YELLOW, DIM = '#8de6ed', '#ffd54f', '#6f7f96'


def card(name, title, lines, shown, footer=None, kicker='Agentic C# · Lab 01', size=44, step=100):
    """lines: text rows; shown: how many rows are revealed (the rest are not drawn)."""
    canvas = Image.open(background).convert('RGB').resize((1920, 1080))
    draw = ImageDraw.Draw(canvas)

    def write(x, y, text, points, color='white', face='segoeui.ttf'):
        font = ImageFont.truetype('C:/Windows/Fonts/' + face, points)
        assert draw.textbbox((x, y), text, font=font)[2] < 1830, text
        draw.text((x, y), text, font=font, fill=color)

    write(100, 80, kicker, 38, CYAN)
    write(100, 165, title, 64)
    for index, line in enumerate(lines[:shown]):
        latest = index == shown - 1 and shown < len(lines) + (0 if footer is None else 1)
        write(110, 310 + index * step, line, size, 'white' if latest or shown >= len(lines) else '#c9d3e3')
    if footer:
        write(110, 880, footer, 38, YELLOW)
    canvas.save(unit / 'assets' / name)


def title_card():
    canvas = Image.open(background).convert('RGB').resize((1920, 1080))
    draw = ImageDraw.Draw(canvas)
    font = lambda points, face='segoeui.ttf': ImageFont.truetype('C:/Windows/Fonts/' + face, points)
    draw.text((100, 300), 'Agentic C#', font=font(54), fill=CYAN)
    draw.text((100, 390), 'Lab 01', font=font(120, 'segoeuib.ttf'), fill='white')
    draw.text((100, 560), 'The deterministic foundation', font=font(72), fill='white')
    draw.text((104, 680), 'Operate, verify, fail and reset — before any agent', font=font(40), fill=YELLOW)
    canvas.save(unit / 'assets/card-title.png')


title_card()

outcomes = [
    'Trace one command: operator UI → Hub → controller',
    'Separate the intended state from the confirmed state',
    'Prove both success and failure',
    'Reset the lab for another attempt',
]
for count in range(1, 5):
    card(f'card-outcomes-{count}.png', 'By the end of this lab', outcomes, count)
card('card-outcomes-5.png', 'By the end of this lab', outcomes, 4,
     'Deterministic code first: a bounded operation with explicit rules')
card('card-outcomes-6.png', 'By the end of this lab', outcomes, 4,
     'An agent may investigate later. It does not own the repair.')

steps = [
    '1. Prepare the deterministic starting fixture.',
    '2. Restore the schedule; verify Hub state and receipt.',
    '3. Prepare Controller Fault; repeat; prove the failure.',
    '4. Reset the original anomaly.',
]
for count in range(1, 5):
    card(f'card-exercise-{count}.png', 'Pause and do the lab', steps, count)

card('card-evidence.png', 'Your evidence note', [
    '• Starting facts',
    '• Correlation ID of the successful command',
    '• Correlation ID of the failed command',
    '• The reported state after each command',
    '• The source location that enforces confirmation',
], 5, step=95)

expected = [
    'Success:  desired Off · reported Off · override cleared · Succeeded',
    'Failure:   reported stays On · receipt says Failed',
    'Reset:     controller healthy · reported On · override enabled',
]
for count in range(1, 4):
    card(f'card-expected-{count}.png', 'Expected results', expected, count, size=42, step=120)
card('card-expected-4.png', 'Expected results', expected, 3,
     'Different result? Explain it with the receipt and the Aspire logs.', size=42, step=120)

questions = [
    'Where is the scheduled target computed?',
    'What if a response says success but omits the actual state?',
    'Where does a stale revision get rejected?',
]
for count in range(1, 4):
    card(f'card-questions-{count}.png', 'Investigate the code', questions, count, step=110)
card('card-questions-4.png', 'Investigate the code', questions, 3,
     'Docs or an AI assistant may help: require file locations, compare with your run.', step=110)
card('card-questions-5.png', 'One more question', [
    'Which new requirement would justify an agent here?',
    '• Interpreting a report',
    '• Finding evidence',
    '• Choosing among capabilities',
    '• Coordinating a longer investigation',
], 5, 'A fixed, well-defined operation did not need one.', step=95)
