"""Lab 02 text cards on the approved course background: model setup and the registration code.

The code card shows real lines of StreetlightToolsCapability.cs, read from the repository when
the card is built (the file was not opened in the recorded take). The setup card repeats the
setting names from the root README. Title, exercise and questions cards come from cards.json
through unit-03-sessions/build-cards.py.
Usage (from video-course/):  python unit-02-agent-tool/build-cards.py
"""
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

UNIT = Path(__file__).resolve().parent
ROOT = UNIT.parent
SOURCE = 'Services/OperationsAgent.Api/Services/Capabilities/StreetlightToolsCapability.cs'
FONT, MONO = 'C:/Windows/Fonts/segoeui.ttf', 'C:/Windows/Fonts/consola.ttf'
CYAN, GOLD, WHITE, GREY = '#8de6ed', '#ffd54f', 'white', '#8b949e'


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


canvas, write, panel = card('Agentic C# · Lab 02 · Setup card', 'Before you start Aspire: point the agent at your model')
panel(270, 640)
write(120, 290, '# PowerShell session that starts Aspire. Replace every <...> value.', 30, GREY, MONO)
write(120, 345, "az login --tenant '<your-tenant-id>'", 32, WHITE, MONO)
write(120, 410, "$env:OperationsAgentApi__FoundryProjectEndpoint =", 32, WHITE, MONO)
write(120, 455, "    'https://<your-account>.services.ai.azure.com/api/projects/<your-project>'", 32, GOLD, MONO)
write(120, 520, "$env:OperationsAgentApi__ModelDeploymentName = '<your-model-deployment-name>'", 32, WHITE, MONO)
write(120, 580, 'dotnet run --project Caesarea.AppHost/Caesarea.AppHost.csproj', 32, WHITE, MONO)
write(110, 700, 'Your signed-in identity needs access to that Foundry project. No key is stored.', 38)
write(110, 770, 'Full block and troubleshooting: lab.md, section "Configure the model".', 38, GOLD, limit=1400)
canvas.save(UNIT / 'assets/setup-card.png')

lines = (ROOT.parent / SOURCE).read_text(encoding='utf-8').splitlines()
assert 'class StreetlightToolsCapability' in lines[14] and 'IsAvailable' in lines[29], 'source moved; re-pick lines'
assert 'AIFunctionFactory.Create' in lines[99], 'source moved; re-pick lines'
shown = [15, 29, 30, None, 96, 97, 98, 99, 100, 101, 102, 103, 104]
canvas, write, panel = card('Agentic C# · Lab 02 · Code card from the repository (not opened in this take)',
                            'Where the function becomes a tool')
panel(250, 880)
write(120, 268, SOURCE, 26, GREY, MONO)
y = 325
for number in shown:
    if number is None:
        write(120, y, '...', 23, GREY, MONO)
        y += 40
        continue
    text = lines[number - 1]
    text = text[4:] if text.startswith('    ') else text
    write(120, y, f'{number:>3}', 23, GREY, MONO)
    key = 100 <= number <= 103
    write(185, y, text, 23, GOLD if key else WHITE, MONO)
    y += 40
write(110, 915, 'AIFunctionFactory.Create wraps the method; Tools.Add offers it to the model.', 36, limit=1400)
canvas.save(UNIT / 'assets/code-card.png')

# Progressive exercise card: exercise-1..4.png show the first n steps of assets/exercise.png
# (built by unit-03-sessions/build-cards.py); hidden steps are replaced by the plain background.
import json
import textwrap

import numpy as np

steps = json.loads((UNIT / 'cards.json').read_text(encoding='utf-8'))['exercise']['steps']
full = Image.open(UNIT / 'assets/exercise.png').convert('RGB')
plain = Image.open(ROOT / 'unit-00-agentic-csharp/assets/signature-background.png').convert('RGB').resize((1920, 1080))
differs = (np.abs(np.asarray(full, np.int16) - np.asarray(plain, np.int16)).max(axis=2) > 24)[280:830, 100:1400].any(axis=1)
rows, start = [], None
for y, on in enumerate(list(differs) + [False]):
    if on and start is None:
        start = y
    if not on and start is not None:
        rows.append((start + 280, y + 280))
        start = None
counts = [len(textwrap.wrap(step, 62)) for step in steps]
assert len(rows) == sum(counts), (len(rows), counts)
first_row = [sum(counts[:n]) for n in range(len(steps))]
for shown in range(1, len(steps)):
    top = rows[first_row[shown]][0] - 8
    card_image = full.copy()
    card_image.paste(plain.crop((0, top, 1920, 830)), (0, top))
    card_image.save(UNIT / f'assets/exercise-{shown}.png')
print('Lab 02 cards written')
