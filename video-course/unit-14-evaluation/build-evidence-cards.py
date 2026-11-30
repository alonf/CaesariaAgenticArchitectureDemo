"""Lab 14 text cards on the approved course background: the run command and a judge-log excerpt.

Both cards show real text only. The command is the one documented in lab.md; the log lines are
read from the first recorded run's baseline.log (a local, git-ignored evaluation artifact).
Usage (from video-course/):  python unit-14-evaluation/build-evidence-cards.py
"""
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

UNIT = Path(__file__).resolve().parent
ROOT = UNIT.parent
LOG = ROOT.parent / 'evaluation/assert_demo/artifacts/20261125T044212Z-891812/current-state/baseline.log'
FONT, MONO = 'C:/Windows/Fonts/segoeui.ttf', 'C:/Windows/Fonts/consola.ttf'
CYAN, GOLD, WHITE, GREY = '#8de6ed', '#ffd54f', 'white', '#c9d1d9'


def card(kicker, title):
    canvas = Image.open(ROOT / 'unit-00-agentic-csharp/assets/signature-background.png').convert('RGB').resize((1920, 1080))
    draw = ImageDraw.Draw(canvas, 'RGBA')

    def write(x, y, text, size, color=WHITE, font=FONT, limit=1820):
        face = ImageFont.truetype(font, size)
        assert draw.textbbox((x, y), text, font=face)[2] < limit, text
        draw.text((x, y), text, font=face, fill=color)

    def panel(top, bottom):
        draw.rounded_rectangle((90, top, 1830, bottom), 18, fill=(13, 17, 23, 225))

    write(100, 70, kicker, 38, CYAN)
    write(100, 150, title, 60)
    return canvas, write, panel


canvas, write, panel = card('Agentic C# · Lab 14 · Command card (the terminal run was not recorded)',
                            'Run two cases through both compositions')
panel(270, 560)
write(120, 290, '# Windows (PowerShell 7), from the repository root', 30, GREY, MONO)
write(120, 340, './scripts/Invoke-AssertDemo.ps1 -Arm both -Case current-state -Captured', 34, WHITE, MONO)
write(120, 390, './scripts/Invoke-AssertDemo.ps1 -Arm both -Case forgotten-override -Captured', 34, WHITE, MONO)
write(120, 455, '# macOS', 30, GREY, MONO)
write(120, 500, '.venv-assert/bin/python -m evaluation.assert_demo.run --arm both --case current-state --captured',
      30, WHITE, MONO)
panel(610, 790)
write(120, 630, 'The run prints its artifact folder. Open the report from there:', 34)
write(120, 700, 'evaluation/assert_demo/artifacts/<run-id>/report.html', 36, GOLD, MONO)
write(110, 850, 'Agent and judge make real model calls. Use a dedicated local demo instance.', 38, GOLD, limit=1400)
canvas.save(UNIT / 'assets/command-card.png')

lines = LOG.read_text(encoding='utf-8', errors='replace').splitlines()
excerpt = [line.rstrip() for line in lines[7:12] + lines[33:35]]
assert 'mutually exclusive' in ' '.join(excerpt) and 'Judge stage failed' in ' '.join(excerpt), excerpt
canvas, write, panel = card('Agentic C# · Lab 14 · Log excerpt card (real text from the first run)',
                            'Why the judge produced no score')
panel(270, 700)
write(120, 285, 'artifacts/20261125T044212Z-891812/current-state/baseline.log', 28, GREY, MONO)
for index, line in enumerate(excerpt):
    marked = 'mutually exclusive' in line or 'api_key' in line
    write(120, 345 + index * 48, line, 32, GOLD if marked else WHITE, MONO)
write(110, 760, 'The agent run finished; the judge call was rejected before it could score.', 38)
write(110, 830, 'No score means ERROR - never PASS, and not a behavioral FAIL.', 38, GOLD, limit=1400)
canvas.save(UNIT / 'assets/log-card.png')
print('evidence cards written')
