"""YouTube thumbnails (1280x720) on the course background: lab number, a short hook, and one real frame from the video.

Run from the repository root:  python -X utf8 video-course/production-batch/build_thumbnails.py [lab numbers...]
Writes video-course/release/<public name>.thumbnail.png (the release folder is git-ignored). The hook and the frame
(time and crop in the final cut) per lesson are in THUMBS; a frame is read from the approved final cut, never edited.
"""
import subprocess
import sys
import tempfile
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont, ImageOps

COURSE = Path(__file__).resolve().parent.parent
sys.path.insert(0, str(Path(__file__).resolve().parent))
import package_release as pr  # noqa: E402

FONT, BOLD = 'C:/Windows/Fonts/segoeui.ttf', 'C:/Windows/Fonts/seguisb.ttf'
CYAN, GOLD, WHITE = '#8de6ed', '#ffd54f', 'white'
# number: (hook lines, frame time in seconds, crop box (x, y, w, h) in the 1920x1080 frame)
THUMBS = {
    0: (['Agents in C#', 'when and why'], 398.3, (150, 30, 1530, 1035)),
    1: (['Deterministic', 'foundation'], 247.3, (0, 60, 800, 900)),
    2: (['First tool', 'AIFunction'], 271.5, (150, 360, 1150, 620)),
    3: (['Sessions', 'current truth'], 174.1, (960, 0, 950, 1080)),
    4: (['Knowledge', 'and evidence'], 107.3, (1100, 290, 780, 740)),
    5: (['Case memory', 'as a lead'], 142.0, (1310, 150, 560, 930)),
    6: (['Skills', 'procedures'], 113.5, (880, 140, 960, 940)),
    7: (['MCP', 'tool boundary'], 159.8, (100, 380, 1250, 560)),
    8: (['Operator', 'input'], 114.8, (980, 460, 880, 600)),
    9: (['Workflows', 'code or YAML'], 560, (1180, 112, 400, 962)),
    10: (['Tool', 'approval'], 86.6, (700, 180, 1200, 680)),
    11: (['Specialist', 'agent'], 390, (1190, 170, 690, 840)),
    12: (['A2A', 'peer agents'], 121.5, (990, 220, 900, 860)),
    13: (['Hosting', 'on Foundry'], 391.3, (780, 0, 1100, 1080)),
    14: (['Evaluate', 'the agent'], 483.3, (90, 260, 1150, 760)),
    15: (['Durable', 'recovery'], 250.5, (800, 0, 1110, 1080)),
    16: (['Your next', 'step'], 159.9, (970, 300, 800, 480)),
}


def frame(number, unit, at):
    src, _ = pr.source(number, unit)
    out = Path(tempfile.gettempdir()) / f'thumb-{number:02}.png'
    subprocess.run(['ffmpeg', '-v', 'error', '-y', '-ss', str(at), '-i', str(src), '-frames:v', '1', str(out)],
                   check=True, stdin=subprocess.DEVNULL)
    return Image.open(out).convert('RGB')


def build(number, unit, title):
    hook, at, (x, y, w, h) = THUMBS[number]
    canvas = Image.open(COURSE / 'unit-00-agentic-csharp/assets/signature-background.png').convert('RGB').resize((1280, 720))
    draw = ImageDraw.Draw(canvas)
    shot = frame(number, unit, at).crop((x, y, x + w, y + h))
    # The frame sits inside a dark mat, then a thin cyan line, clear of the edges and of the signature below it.
    shot.thumbnail((560, 540))
    shot = ImageOps.expand(shot, border=18, fill='#1b1626')
    shot = ImageOps.expand(shot, border=4, fill=CYAN)
    canvas.paste(shot, (1280 - shot.width - 70, 40))
    draw.text((56, 44), 'AGENTIC C#', font=ImageFont.truetype(BOLD, 44), fill=CYAN)
    label = 'INTRO' if number == 0 else f'LAB {number:02}'
    draw.text((50, 96), label, font=ImageFont.truetype(BOLD, 150), fill=WHITE)
    face = ImageFont.truetype(BOLD, 80)
    for n, line in enumerate(hook):
        draw.text((56, 300 + n * 100), line, font=face, fill=GOLD if n == 0 else WHITE)
        assert draw.textbbox((56, 0), line, font=face)[2] < 1280 - shot.width - 70, line
    out = pr.RELEASE / f'{pr.public_name(number, title)}.thumbnail.png'
    pr.RELEASE.mkdir(exist_ok=True)
    canvas.save(out)
    print(out.name)


if __name__ == '__main__':
    wanted = {int(a) for a in sys.argv[1:]} or set(THUMBS)
    for number, unit, title in pr.LESSONS:
        if number in wanted:
            build(number, unit, title)
