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
    9: (['Workflows', 'code or YAML'], 560, (1180, 112, 400, 962)),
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
    shot.thumbnail((480, 520))
    shot = ImageOps.expand(shot, border=18, fill='#1b1626')
    shot = ImageOps.expand(shot, border=4, fill=CYAN)
    canvas.paste(shot, (1280 - shot.width - 70, 40))
    draw.text((56, 44), 'AGENTIC C#', font=ImageFont.truetype(BOLD, 44), fill=CYAN)
    label = 'INTRO' if number == 0 else f'LAB {number:02}'
    draw.text((50, 96), label, font=ImageFont.truetype(BOLD, 150), fill=WHITE)
    face = ImageFont.truetype(BOLD, 84)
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
