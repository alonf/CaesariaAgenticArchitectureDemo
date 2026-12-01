"""Card helpers for the lessons re-cut on 2026-11-27 (Labs 13, 16, 17).

Three kinds of picture, none of them invented app output:
- brand cards (title, comparison, exercise) on the approved signature background;
- text cards that typeset REAL command output or REAL source lines (identifiers masked);
- zoomed stills cut from real 3840x2160 screenshots taken during the recorded take.
"""
import re
import textwrap
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

COURSE = Path(__file__).resolve().parents[1]
BACKGROUND = COURSE / 'unit-00-agentic-csharp/assets/signature-background.png'
SANS = 'C:/Windows/Fonts/segoeui.ttf'
SANS_BOLD = 'C:/Windows/Fonts/seguisb.ttf'
MONO = 'C:/Windows/Fonts/consola.ttf'
MONO_BOLD = 'C:/Windows/Fonts/consolab.ttf'
CYAN, YELLOW, WHITE, RED, GREEN, GREY = '#8de6ed', '#ffd54f', 'white', '#ff8a80', '#9be7a4', '#9aa7b4'

GUID = re.compile(r'[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}')


def mask(text):
    """Remove tenant-specific identifiers from real output before it is shown or committed."""
    text = re.sub(r'https://[a-z0-9-]+\.services\.ai\.azure\.com/api/projects/[a-z0-9-]+',
                  'https://<account>.services.ai.azure.com/api/projects/<project>', text)
    text = re.sub(r'/subscriptions/[^/\s"\']+/resourceGroups/[^/\s"\']+/providers/Microsoft\.CognitiveServices/accounts/[^/\s"\']+/projects/[^/\s"\']+',
                  '/subscriptions/<subscription>/.../projects/<project>', text)
    text = GUID.sub('<guid>', text)
    text = re.sub(r'[\w.+-]+@[\w-]+\.[\w.]+', '<email>', text)
    text = re.sub(r'C:\\Dev\\CaesariaAgenticArchitectureDemo\\', '', text)
    text = re.sub(r'\(ID = \'[0-9a-f]{20,}\'\)', "(ID = '<id>')", text)
    return text


def _font(path, size):
    return ImageFont.truetype(path, size)


def _card(kicker):
    """Course card base, same layout as Labs 03-07, 14, 15: cyan kicker at the top left."""
    canvas = Image.open(BACKGROUND).convert('RGB').resize((1920, 1080))
    draw = ImageDraw.Draw(canvas, 'RGBA')
    size = 38
    while draw.textlength(kicker, font=_font(SANS, size)) > 1720:
        size -= 1
    assert size >= 26, kicker
    draw.text((100, 70 + (38 - size) // 2), kicker, font=_font(SANS, size), fill=CYAN)
    return canvas, draw


def _outline(draw, box):
    """The course's emphasis mark: a yellow outline box."""
    for inset in range(4):
        draw.rounded_rectangle((box[0] - inset, box[1] - inset, box[2] + inset, box[3] + inset), radius=8, outline=YELLOW)


def brand(lab, title, lines, out, footer=None, kind='Overview', size=40, step=70):
    """Statement card in the exercise-card layout. A line may be (text, color)."""
    canvas, draw = _card(f'Agentic C# · Lab {lab} · {kind}')
    draw.text((100, 160), title, font=_font(SANS, 64), fill=WHITE)
    y = 300
    for line in lines:
        text, color = line if isinstance(line, tuple) else (line, WHITE)
        font = _font(SANS, size)
        assert draw.textbbox((110, y), text, font=font)[2] < 1820, text
        draw.text((110, y), text, font=font, fill=color)
        y += step
    assert y <= 860, 'too many lines'
    if footer:
        draw.text((110, 860), footer, font=_font(SANS, 38), fill=YELLOW)
    canvas.save(out)


def columns(lab, title, left, right, out, footer=None, terms=None, shown=None, mark=None, kind='Overview'):
    """Two-column comparison card. shown = how many term rows to draw; mark = term index (or 'footer') to outline."""
    canvas, draw = _card(f'Agentic C# · Lab {lab} · {kind}')
    draw.text((100, 160), title, font=_font(SANS, 64), fill=WHITE)
    bottom = 290 + 84 + 58 * len(left[1]) + 16
    for x, (heading, lines), color in ((100, left, GREEN), (990, right, CYAN)):
        draw.rounded_rectangle((x, 290, x + 830, bottom), radius=18, outline=color, width=3, fill=(13, 17, 23, 150))
        draw.text((x + 30, 304), heading, font=_font(SANS_BOLD, 42), fill=color)
        for i, line in enumerate(lines):
            font = _font(SANS, 34)
            assert draw.textbbox((x + 30, 0), line, font=font)[2] < x + 815, line
            draw.text((x + 30, 376 + 58 * i), line, font=font, fill=WHITE)
    y = bottom + 44
    terms = terms or []
    for index, (term, meaning) in enumerate(terms[:len(terms) if shown is None else shown]):
        draw.text((110, y), term, font=_font(SANS_BOLD, 34), fill=YELLOW)
        font = _font(SANS, 34)
        end = draw.textbbox((330, y), meaning, font=font)[2]
        assert end < 1840, meaning
        draw.text((330, y), meaning, font=font, fill=WHITE)
        if mark == index:
            _outline(draw, (96, y - 4, end + 16, y + 50))
        y += 60
    if footer:
        font = _font(SANS, 38)
        draw.text((110, 990), footer, font=font, fill=YELLOW)
        if mark == 'footer':
            _outline(draw, (96, 990, 126 + draw.textlength(footer, font=font), 1052))
    canvas.save(out)


def text_card(lab, label, text, out, highlight=(), kind='terminal', first_line=None, wrap=118, max_size=34,
              note=None):
    """Typeset real output or real source on the course card background.

    highlight = regexes; runs of matching lines get a yellow outline box (the course's emphasis mark).
    Long lines are wrapped (never cut). first_line turns on source line numbers.
    """
    rows = []  # (text, is_highlighted, number)
    for index, raw in enumerate(text.rstrip('\n').split('\n')):
        hit = any(re.search(h, raw) for h in highlight)
        pieces = textwrap.wrap(raw, wrap, subsequent_indent='    ', replace_whitespace=False,
                               drop_whitespace=False) or ['']
        for j, piece in enumerate(pieces):
            rows.append((piece, hit, first_line + index if first_line is not None and j == 0 else None))
    gutter = 6 if first_line is not None else 0
    width = max(len(r[0]) for r in rows) + gutter
    limit = 840 if note is None else 780
    size = max_size
    while size > 14:
        font = _font(MONO, size)
        char = font.getlength('M')
        line_height = round(size * 1.34)
        if char * width <= 1670 and line_height * len(rows) <= limit:
            break
        size -= 1
    assert size > 16, f'{out}: text too small ({size}px); split the card'
    canvas, draw = _card(f'Agentic C# · Lab {lab} · {label}')
    top = 150
    bottom = top + 28 + line_height * len(rows) + 24
    draw.rounded_rectangle((90, top, 1830, bottom), 18, fill=(13, 17, 23, 232))
    bold = _font(MONO_BOLD, size)
    y = top + 28
    run_start = None
    for index, (piece, hit, number) in enumerate(rows + [('', False, None)]):
        if hit and run_start is None:
            run_start = y
        if not hit and run_start is not None:
            _outline(draw, (104, run_start - 3, 1816, y - 6))
            run_start = None
        if index == len(rows):
            break
        x = 124
        if gutter:
            if number is not None:
                draw.text((x, y), f'{number:>4}', font=font, fill='#6b7b8c')
            x += char * gutter
        color = '#e6edf3'
        stripped = piece.lstrip()
        if kind == 'terminal':
            if stripped.startswith('PS>'):
                color = CYAN
            elif re.match(r'(ERROR|Exception|error:|Incomplete|HTTP 4)', stripped) or 'AADSTS' in piece:
                color = RED
            elif stripped.startswith('What if:') or 'Total: ' in piece:
                color = GREEN
            elif stripped.startswith('[exit code') or stripped.startswith('('):
                color = GREY
        elif stripped.startswith(('//', '#', '<!--')):
            color = '#8fb996'
        draw.text((x, y), piece, font=bold if (kind == 'terminal' and stripped.startswith('PS>')) else font, fill=color)
        y += line_height
    if note:
        draw.text((110, min(bottom + 24, 1000)), note, font=_font(SANS, 34), fill=YELLOW)
    canvas.save(out)


def zoom(source, crop, out, boxes=(), label=None):
    """Cut a 16:9 region (source pixels) from a real screenshot; boxes are in source pixels too."""
    image = Image.open(source).convert('RGB')
    x, y, w, h = crop
    assert abs(w / h - 16 / 9) < .01 and x >= 0 and y >= 0 and x + w <= image.width and y + h <= image.height, crop
    scale = 1920 / w
    result = image.crop((x, y, x + w, y + h)).resize((1920, 1080), Image.LANCZOS)
    draw = ImageDraw.Draw(result)
    for bx, by, bw, bh in boxes:
        rect = [round((bx - x) * scale), round((by - y) * scale), round((bx + bw - x) * scale), round((by + bh - y) * scale)]
        for inset in range(5):
            draw.rounded_rectangle([rect[0] - inset, rect[1] - inset, rect[2] + inset, rect[3] + inset], radius=10, outline=YELLOW)
    if label:
        font = _font(SANS_BOLD, 28)
        width = draw.textlength(label, font=font)
        draw.rectangle((1920 - width - 48, 1028, 1920, 1080), fill='#1b2530')
        draw.text((1920 - width - 24, 1036), label, font=font, fill=CYAN)
    result.save(out)


def learn_view(source, crop, out, boxes=None, label='Microsoft Learn', pad=12):
    """Cut a 16:9 view (CSS pixels, device scale 2) from a clean Microsoft Learn still and label it as documentation.

    boxes: {name: [x, y, w, h] in CSS pixels} around whole blocks. Each returned rectangle (1920x1080 output pixels)
    is the ink inside that block plus `pad` on every side; the renderer draws its 4 px line inside the rectangle,
    so about pad - 4 px stay clear. An assert fails if any ink lies in the band the line would cover.
    """
    import numpy as np
    image = Image.open(source).convert('RGB')
    assert image.size == (3840, 2160), image.size
    x, y, w, h = crop
    assert abs(w / h - 16 / 9) < .01, crop
    view = image.crop((2 * x, 2 * y, 2 * (x + w), 2 * (y + h))).resize((1920, 1080), Image.LANCZOS)
    pixels = np.asarray(view).astype(int)
    background = np.median(pixels.reshape(-1, 3), axis=0)
    inked = np.abs(pixels - background).sum(axis=2) > 90
    scale = 1920 / w
    geometry = {}
    for name, (bx, by, bw, bh) in (boxes or {}).items():
        x0, y0 = round((bx - x) * scale), round((by - y) * scale)
        x1, y1 = round((bx + bw - x) * scale), round((by + bh - y) * scale)
        rows, cols = np.nonzero(inked[y0:y1, x0:x1])
        assert len(rows), name
        ink = [x0 + cols.min(), y0 + rows.min(), x0 + cols.max() + 1, y0 + rows.max() + 1]
        rect = [ink[0] - pad, ink[1] - pad, ink[2] + pad, ink[3] + pad]
        assert rect[0] >= 0 and rect[1] >= 0 and rect[2] <= 1920 and rect[3] <= 1080, (name, rect)
        band = inked[rect[1]:rect[3], rect[0]:rect[2]].copy()
        band[pad - 2:-(pad - 2), pad - 2:-(pad - 2)] = False      # the line plus 2 px either side must be empty
        assert not band.any(), f'{name}: a box edge would cross ink'
        geometry[name] = [int(rect[0]), int(rect[1]), int(rect[2] - rect[0]), int(rect[3] - rect[1])]
    if label:
        draw = ImageDraw.Draw(view)
        font = _font(SANS_BOLD, 28)
        width = draw.textlength(label, font=font)
        draw.rectangle((1920 - width - 64, 16, 1900, 68), fill=YELLOW)
        draw.text((1920 - width - 42, 23), label, font=font, fill='#1b1b1b')
    view.save(out)
    return geometry
