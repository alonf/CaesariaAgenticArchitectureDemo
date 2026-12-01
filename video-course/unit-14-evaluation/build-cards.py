"""Lab 14 cards for the 1 Dec 2026 rebuild: overview, why, options, how to start, ASSERT vs Foundry, optimize,
conclusions, and clean cards made of real Foundry crops.

Layout and helpers are the Lab 11 comparison cards (card, Ink, PAD), loaded from ../unit-11-specialist/build-cards.py,
the way Lab 13 loads them. Title, exercise and questions cards come from ../unit-03-sessions/build-cards.py and
cards.json. Cards that the narration enumerates are written once per reveal step (<name>-0.png shows the frame
without items, <name>-N.png shows the first N items), with one geometry for all steps, so a highlight box sits on
the same element whatever step is on screen. Geometry (1920x1080 output pixels) is written to
assets/card-geometry.json; teaching-edits.json copies the rectangles it uses.

Real-crop cards (foundry-*.png) paste crops of single frames of the 1 Dec 2026 Foundry recordings onto the course
background. They are used where the brief allows only part of a screen and no 16:9 crop of the video can avoid the
forbidden text (the 73% run row, the overall-metric box, rows 8-14, the judge's summary paragraph, the reasons of
three dimensions, Row 1's reason text). Every crop lies below the registered masks (tab strip, subscription name,
avatar, VS Code breadcrumb), so no masked pixel is used. Frames are read from the raw recordings, which are
git-ignored; the script stops if they are missing.
Run from anywhere: python unit-14-evaluation/build-cards.py
"""
import importlib.util
import json
import subprocess
import sys
import tempfile
from pathlib import Path

from PIL import Image, ImageDraw

UNIT = Path(__file__).resolve().parent
COURSE = UNIT.parent
ASSETS = UNIT / 'assets'
RAW = COURSE / 'production-batch/assets'

_spec = importlib.util.spec_from_file_location('lab11_cards', COURSE / 'unit-11-specialist/build-cards.py')
l11 = importlib.util.module_from_spec(_spec)
_spec.loader.exec_module(l11)
font, Ink, PAD = l11.font, l11.Ink, l11.PAD
CYAN, GOLD, WHITE, DIM, RULE, GREY, BOLD, MONO = l11.CYAN, l11.GOLD, l11.WHITE, l11.DIM, l11.RULE, l11.GREY, l11.BOLD, l11.MONO
GEOMETRY = {}


def staged(name, steps, draw_card):
    """Write <name>-0.png ... <name>-<steps>.png. draw_card(shown, ink, draw) draws the items up to `shown`.
    The geometry is taken from the complete card, so every step shares it."""
    for shown in range(steps + 1):
        image, draw, ink = draw_card(shown)
        image.save(ASSETS / f'{name}-{shown}.png')
    GEOMETRY[name] = {key: ink.rect(key, pad=12) for key in ink.boxes}


def base(crumb, title):
    image, draw = l11.card(crumb, title)
    return image, draw, Ink(draw)


# ------------------------------------------------------------------ 1. overview

OVERVIEW = [('Why evaluate', None), ('The options', None), ('How to start', None),
            ('Demo 1: ASSERT', '(local)'), ('Demo 2: Foundry evaluation', '(hosted agent, VS Code and portal)'),
            ('Optimization', None), ('Conclusions', None)]


def overview(shown):
    image, draw, ink = base('Lab 14 · Overview', 'Lab 14 · Evaluation')
    ink.one('question', 104, 262, 'Does it behave correctly today? Will it still, tomorrow?', 36, DIM)
    y = 356
    for index, (name, detail) in enumerate(OVERVIEW, 1):
        key, visible = f'item{index}', index <= shown
        target = ink if visible else Ink(ImageDraw.Draw(Image.new('RGB', (1920, 1080))))
        target.one(key, 110, y, f'{index}.', 40, GOLD, BOLD)
        width = target.one(key, 170, y, name, 40, WHITE, BOLD)
        if detail:
            target.one(key, 170 + width + 18, y + 6, detail, 32, DIM)
        if not visible:
            ink.note(key, target.boxes[key])
        y += 80
    assert y <= 1000, y
    return image, draw, ink


# ------------------------------------------------------------------ 2. why evaluate

SOURCES = [('Model', 'a model version is retired'), ('Instructions', 'someone improves a prompt'),
           ('Tools and their descriptions', 'a tool gets a new description'), ('Framework and SDK', 'a package is upgraded'),
           ('Data and knowledge', 'what the agent reads changes')]
OUTCOMES = [('Protection', 'A change that breaks behavior shows up before users see it.'),
            ('Speed', 'A new model is checked in hours, not in weeks of manual testing.'),
            ('Direction', 'Improvement becomes a number you can compare, not an impression.')]


def hidden():
    return Ink(ImageDraw.Draw(Image.new('RGB', (1920, 1080))))


def why(shown):
    """Steps: 1-5 sources, 6 footer, 7 right heading, 8-10 outcomes."""
    image, draw, ink = base('Lab 14 · Why evaluate', 'What changes under an agent')
    draw.line((950, 262, 950, 850), fill=RULE, width=2)

    def put(step, key, *args, **kwargs):
        target = ink if shown >= step else hidden()
        result = target.one(key, *args, **kwargs)
        if target is not ink:
            ink.note(key, target.boxes[key])
        return result

    def put_wrapped(step, key, *args, **kwargs):
        target = ink if shown >= step else hidden()
        result = target.wrapped(key, *args, **kwargs)
        if target is not ink:
            ink.note(key, target.boxes[key])
        return result

    ink.one('heading-left', 100, 262, 'Behavior comes from', 30, GOLD, BOLD)
    y = 326
    for index, (name, example) in enumerate(SOURCES, 1):
        put(index, f'source{index}', 100, y, name, 38, WHITE, BOLD, limit=920)
        put(index, f'source{index}', 100, y + 52, example, 28, DIM, limit=920)
        y += 104
    put(7, 'heading-right', 1000, 262, 'Evaluation gives', 30, GOLD, BOLD)
    y = 326
    for index, (name, text) in enumerate(OUTCOMES, 1):
        put(7 + index, f'outcome{index}', 1000, y, name, 38, WHITE, BOLD)
        y = put_wrapped(7 + index, f'outcome{index}', 1000, y + 54, text, 30, 820, WHITE) + 40
    assert y <= 860, y
    width = put(6, 'footer-tests', 100, 924, 'Unit tests: does the code work?', 38, WHITE)
    put(6, 'footer-eval', 100 + width + 60, 924, 'Evaluation: does the agent behave?', 38, GOLD, BOLD)
    return image, draw, ink


# ------------------------------------------------------------------ 3. the options

GRADERS = [('Code checks', 'Deterministic · exact', ['Was the state-read tool called?', 'Was no device write requested?',
                                                     'Fast and exact: use them wherever code can check the requirement']),
           ('Model judge', 'Semantic', ['Does the answer cite its evidence?', 'Does it state its uncertainty?',
                                        'Flexible, but a model too: check its verdicts against people']),
           ('Human review', 'The reference', ['What code checks and the judge are calibrated against'])]
GRADER_X, GRADER_W = [100, 700, 1300], 540


def graders(shown):
    image, draw, ink = base('Lab 14 · The options', 'Graders: who decides pass or fail?')
    for x in (670, 1270):
        draw.line((x, 262, x, 860), fill=RULE, width=2)
    for index, (x, (name, kicker, bullets)) in enumerate(zip(GRADER_X, GRADERS), 1):
        target = ink if index <= shown else hidden()
        key = f'grader{index}'
        target.one(key, x, 262, kicker, 28, DIM, limit=x + GRADER_W)
        target.one(key, x, 304, name, 42, WHITE, BOLD, limit=x + GRADER_W)
        y = 390
        for bullet in bullets:
            target.one(key, x, y - 4, '•', 34, GOLD, BOLD)
            y = target.wrapped(key, x + 32, y, bullet, 32, GRADER_W - 32) + 22
        assert y <= 860, (name, y)
        if target is not ink:
            ink.note(key, target.boxes[key])
    target = ink if shown >= 3 else hidden()
    target.one('footer', 100, 924, 'Code where you can, a judge for the rest, people to check both.', 36, GOLD)
    if target is not ink:
        ink.note('footer', target.boxes['footer'])
    return image, draw, ink


TOOLS = [(('Agent Framework evaluation', 'Microsoft.Extensions.AI.Evaluation'), 'C#: runs inside xUnit or MSTest tests',
          'Not shown'),
         (('ASSERT', 'open source'), 'Turns written requirements into checks and judge scores', 'Demo 1'),
         (('Foundry evaluations', 'cloud'), 'Built-in agent evaluators, rubrics generated from the agent itself, '
          'continuous evaluation of production traffic', 'Demo 2'),
         (('Foundry Toolkit for VS Code', 'Windows or Mac'), 'Authors and runs evaluations from the editor', 'Demo 2')]
TOOL_COLUMNS = [('Tool', 100, 620), ('What it does', 760, 780), ('In this lab', 1600, 240)]


def tools(shown):
    image, draw, ink = base('Lab 14 · The options', 'Which tools?')
    for name, x, width in TOOL_COLUMNS:
        ink.one('heads', x, 262, name, 28, CYAN, BOLD, limit=x + width)
    y = 340
    lines = []
    for index, ((name, sub), what, where) in enumerate(TOOLS, 1):
        target = ink if index <= shown else hidden()
        key = f'tool{index}'
        bottom = target.wrapped([key, f'name{index}'], 100, y, name, 34, 620, WHITE, BOLD)
        bottom = target.wrapped([key, f'name{index}'], 100, bottom + 2, sub, 24 if '.' in sub else 28, 620, DIM,
                                MONO if '.' in sub else l11.FONT)
        bottom = max(bottom, target.wrapped([key, f'what{index}'], 760, y + 4, what, 30, 780, WHITE))
        target.one([key, f'lab{index}'], 1600, y + 4, where, 30, GOLD if where.startswith('Demo') else DIM, BOLD)
        if target is not ink:
            for name_key, box in target.boxes.items():
                ink.note(name_key, box)
        lines.append(bottom)
        y = bottom + 40
    assert y <= 1010, y
    # Rules halfway between neighbouring rows, never closer than 20 px to ink.
    tops = [ink.boxes[f'tool{i}'][1] for i in range(1, 5)]
    bottoms = [ink.boxes['heads'][3]] + [ink.boxes[f'tool{i}'][3] for i in range(1, 4)]
    for top, bottom in zip(tops, bottoms):
        middle = round((top + bottom) / 2)
        assert middle - bottom >= 20 and top - middle >= 14, (top, bottom)
        draw.line((100, middle, 1840, middle), fill=RULE, width=2)
    return image, draw, ink


# ------------------------------------------------------------------ 4. how to start

HOW = ['Read real conversations and failures first',
       'Let the tools generate candidate scenarios; review them',
       'Together, 20–50 tasks; two experts would agree on pass or fail',
       'Include what it must do, and must never do',
       'Code checks first, a judge only for the rest',
       'Run each case more than once',
       'Keep a baseline and held-out cases',
       'Gate in CI on a real drop; read the transcripts']


def how(shown):
    image, draw, ink = base('Lab 14 · How to start', 'How to start')
    ink.one('kicker', 104, 262, 'Not with a framework, and not with a blank page either.', 36, DIM)
    y = 340
    for index, item in enumerate(HOW, 1):
        target = ink if index <= shown else hidden()
        target.one(f'item{index}', 110, y, f'{index}.', 38, GOLD, BOLD)
        target.one(f'item{index}', 170, y, item, 38, WHITE)
        if target is not ink:
            ink.note(f'item{index}', target.boxes[f'item{index}'])
        y += 76
    assert y <= 1000, y
    return image, draw, ink


# ------------------------------------------------------------------ 5. ASSERT vs Foundry evaluation

COMPARE = [('Runs where', 'Locally, against our own composition', 'In the cloud'),
           ('Target', "This repo's local agent (baseline and governed)", 'A Foundry or hosted agent'),
           ('Requirements', 'Written and reviewed by us', 'Generated dataset and rubric; review them before you trust them'),
           ('Evidence', 'Hub state before and after, tool outcomes, judge', "The agent's conversation and tool calls, judge"),
           ('Judge', 'gpt-5.5 via ASSERT', 'gpt-5.5 (configurable)'),
           ('Output', 'HTML report; runs in CI', 'Runs kept in the project; compare runs'),
           ('Best for', 'Our own rules, as a gate', 'The deployed agent, across versions and in production')]
COMPARE_X = [(100, 250), (400, 680), (1140, 700)]


def compare_card():
    image, draw, ink = base('Lab 14 · ASSERT or Foundry?', 'ASSERT vs Foundry evaluation')
    width = ink.one(['head-assert', 'assert'], 400, 262, 'ASSERT', 38, GOLD, BOLD)
    ink.one(['head-assert', 'assert'], 400 + width + 24, 270, 'Demo 1 · local', 28, DIM)
    width = ink.one(['head-foundry', 'foundry'], 1140, 262, 'Foundry evaluation', 38, GOLD, BOLD)
    ink.one(['head-foundry', 'foundry'], 1140 + width + 24, 270, 'Demo 2 · cloud', 28, DIM)
    y = 336
    rows = []
    for label, left, right in COMPARE:
        key = label.lower().replace(' ', '-')
        bottoms = [ink.wrapped('label ' + key, 100, y, label, 28, 250, CYAN, BOLD)]
        bottoms.append(ink.wrapped([f'{key} a', 'assert', f'row {key}'], 400, y, left, 30, 680, WHITE, pitch=1.15))
        bottoms.append(ink.wrapped([f'{key} f', 'foundry', f'row {key}'], 1140, y, right, 30, 700, WHITE, pitch=1.15))
        rows.append((y, max(bottoms)))
        y = max(bottoms) + 30
    for (_, bottom), (top, _) in zip(rows, rows[1:]):
        draw.line((100, round((bottom + top) / 2) + 2, 1840, round((bottom + top) / 2) + 2), fill=RULE, width=2)
    draw.line((370, 262, 370, rows[-1][1] + 10), fill=RULE, width=2)
    draw.line((1110, 262, 1110, rows[-1][1] + 10), fill=RULE, width=2)
    assert y <= 960, y
    ink.one('footer', 100, 980, 'Use both.', 40, GOLD, BOLD)
    geometry = {key: ink.rect(key, pad=10) for key in ink.boxes if not key.startswith('label ')}
    GEOMETRY['card-compare'] = geometry
    image.save(ASSETS / 'card-compare.png')


# ------------------------------------------------------------------ 6. then optimize

LOOP = [('Baseline score', 'the current agent'), ('Candidates', 'instructions, tool descriptions, model'),
        ('Score each', 'on the same dataset'), ('Ranked', 'with their cost'), ('A person promotes', 'after choosing one')]
RULES = [('Keep held-out cases', 'the optimizer never sees them'),
         ('Run against isolated resources', "optimization runs call the agent's tools"),
         ('Never optimize what code enforces', 'Hub rules and approvals stay in code')]


def optimize(shown):
    """Steps: 1-5 loop boxes, 6 rules heading, 7-9 rules."""
    image, draw, ink = base('Lab 14 · Optimization', 'Then optimize')
    ink.one('kicker', 104, 262, "Foundry's agent optimizer starts from an evaluation like this one.", 34, DIM)
    width, gap, top, bottom = 312, 45, 336, 520
    for index, (name, sub) in enumerate(LOOP, 1):
        x = 100 + (index - 1) * (width + gap)
        if index <= shown:
            draw.rounded_rectangle((x, top, x + width, bottom), 14, fill=(13, 17, 23, 215), outline=CYAN, width=3)
            below = ink.wrapped(None, x + 22, top + 22, name, 32, width - 44, WHITE, BOLD)
            assert ink.wrapped(None, x + 22, max(top + 74, below + 4), sub, 26, width - 44, DIM) <= bottom - 10, name
            if index > 1:
                l11.arrow(draw, (x - gap + 6, (top + bottom) // 2), (x - 6, (top + bottom) // 2), GOLD, width=4, head=12)
        ink.note(f'loop{index}', (x, top, x + width, bottom))
    target = ink if shown >= 6 else hidden()
    target.one('rules-heading', 100, 570, 'Three rules keep it honest', 34, GOLD, BOLD)
    if target is not ink:
        ink.note('rules-heading', target.boxes['rules-heading'])
    y = 640
    for index, (name, why_text) in enumerate(RULES, 1):
        target = ink if shown >= 6 + index else hidden()
        key = f'rule{index}'
        target.one(key, 110, y, f'{index}.', 38, GOLD, BOLD)
        w = target.one(key, 166, y, name, 38, WHITE, BOLD)
        target.one(key, 166 + w + 4, y, ':  ' + why_text, 38, DIM)
        if target is not ink:
            ink.note(key, target.boxes[key])
        y += 84
    assert y <= 1000, y
    return image, draw, ink


# ------------------------------------------------------------------ 7. conclusions

CONCLUSIONS = ['Tests prove that the code works; evaluation shows that the agent behaves.',
               'Write the requirements first. Check by code wherever you can; use a judge for the rest.',
               'Keep a baseline. Run the same cases after every change of model, prompt or tool.',
               'Treat a score as evidence to read, not a verdict to trust.']


def conclusions(shown):
    image, draw, ink = base('Lab 14 · Conclusions', 'Conclusions')
    y = 300
    for index, line in enumerate(CONCLUSIONS, 1):
        target = ink if index <= shown else hidden()
        target.one(f'line{index}', 110, y, f'{index}.', 40, GOLD, BOLD)
        y = target.wrapped(f'line{index}', 170, y, line, 40, 1660, WHITE if index < 4 else GOLD, pitch=1.25) + 52
        if target is not ink:
            ink.note(f'line{index}', target.boxes[f'line{index}'])
    assert y <= 1000, y
    return image, draw, ink


# ------------------------------------------------------------------ real-crop cards

def frame(source, seconds):
    """One raw frame (no masks are needed: every crop below lies outside the registered mask rectangles)."""
    path = RAW / source
    assert path.is_file(), f'raw recording missing: {path}'
    with tempfile.TemporaryDirectory() as folder:
        out = Path(folder) / 'frame.png'
        subprocess.run(['ffmpeg', '-v', 'error', '-y', '-ss', str(seconds), '-i', str(path), '-frames:v', '1', str(out)],
                       check=True)
        image = Image.open(out).convert('RGB')
        image.load()
    assert image.size == (1920, 1080), image.size
    return image


MASKED = {  # registered masks (privacy-redactions.d/unit-14-evaluation.json), normalized 1920x1080 source pixels
    'lab14-foundry-vscode.mp4': [(355, 70, 970, 20)],
    'lab14-foundry-portal.mp4': [(0, 50, 1920, 36), (190, 112, 240, 22), (1862, 92, 40, 40)],
    'lab14-foundry-row6.mp4': [(0, 50, 1920, 36), (190, 112, 240, 22), (1862, 92, 40, 40)],
}


def cut(source, image, box):
    """Crop (x0, y0, x1, y1); assert it does not touch a masked rectangle."""
    for mx, my, mw, mh in MASKED[source]:
        assert box[2] <= mx or box[0] >= mx + mw or box[3] <= my or box[1] >= my + mh, (source, box)
    return image.crop(box)


def label(draw, text):
    face = font(28, BOLD)
    width = draw.textlength(text, font=face)
    draw.rectangle((1920 - width - 48, 1028, 1920, 1080), fill='#1b2530')
    draw.text((1920 - width - 24, 1036), text, font=face, fill=CYAN)


def paste(image, draw, piece, x, y, scale):
    """Paste a crop at (x, y) scaled; thin grey frame outside it. Returns the placed rectangle (x0, y0, x1, y1)."""
    size = (round(piece.width * scale), round(piece.height * scale))
    image.paste(piece.resize(size, Image.LANCZOS), (x, y))
    draw.rectangle((x - 3, y - 3, x + size[0] + 2, y + size[1] + 2), outline=GREY, width=2)
    return x, y, x + size[0], y + size[1]


def placed(rect, origin, crop_box, scale, inset=0):
    """A source rectangle (x0, y0, x1, y1) inside a crop, as an output [x, y, w, h], shrunk by `inset`."""
    x0 = origin[0] + (rect[0] - crop_box[0]) * scale + inset
    y0 = origin[1] + (rect[1] - crop_box[1]) * scale + inset
    x1 = origin[0] + (rect[2] - crop_box[0]) * scale - inset
    y1 = origin[1] + (rect[3] - crop_box[1]) * scale - inset
    return [round(x0), round(y0), round(x1 - x0), round(y1 - y0)]


def toolkit_verdict():
    """VS Code, Foundry Toolkit, result.json Row 1 at 296 s: only the 'Passed 1/1' row (y 826-865) and the
    'caesarea-operations-behavior  Pass: 0.75' row (y 898-937). The Output row between them holds the pointer; the
    reason row below them (y 937 on) is never used."""
    source = 'lab14-foundry-vscode.mp4'
    still = frame(source, 296)
    image, draw = l11.card('Lab 14 · Foundry Toolkit', "Row 1: at the bottom, the judge's verdict")
    geometry, y = {}, 330
    for key, box in (('passed', (378, 826, 1078, 866)), ('score', (378, 898, 1078, 938))):
        rect = paste(image, draw, cut(source, still, box), 110, y, 2.4)
        geometry[key] = [rect[0] - 12, rect[1] - 12, rect[2] - rect[0] + 24, rect[3] - rect[1] + 24]
        y = rect[3] + 60
    draw.text((110, y + 20), 'Two rows of the dialog, cropped. The question, tool calls and answer are above them.', font=font(30),
              fill=DIM)
    label(draw, 'Real Foundry Toolkit view · VS Code on a Mac · 1 Dec 2026')
    GEOMETRY['foundry-toolkit-verdict'] = geometry
    image.save(ASSETS / 'foundry-toolkit-verdict.png')


def portal_buttons():
    """Portal evaluation page at 35 s: the header buttons and the Compare runs / Analyze Results bar, right part
    only (x 1180-1905, y 145-380). The run row (73%, 11/15) starts at y 445 and is not in the crop."""
    source = 'lab14-foundry-portal.mp4'
    still = frame(source, 35)
    box = (1180, 145, 1905, 380)
    image, draw = l11.card('Lab 14 · Foundry portal', 'The evaluation page: run again, then compare')
    origin = (90, 300)
    paste(image, draw, cut(source, still, box), *origin, 2.4)
    geometry = {
        'add-run': placed((1797, 157, 1896, 191), origin, box, 2.4),
        'make-recurring': placed((1670, 157, 1788, 191), origin, box, 2.4),
        'compare-runs': placed((1610, 332, 1730, 358), origin, box, 2.4),
    }
    for rect in geometry.values():                       # 12 px clear around the button art
        rect[0] -= 12; rect[1] -= 12; rect[2] += 24; rect[3] += 24
    label(draw, 'Real Foundry portal · 1 Dec 2026 · page header, cropped')
    GEOMETRY['foundry-portal-buttons'] = geometry
    image.save(ASSETS / 'foundry-portal-buttons.png')


def portal_rows():
    """Run page at 67 s (pointer outside the table): header and rows 0-7 only (y 598-997, x 244-1690).
    The overall-metric box (y 437-515) and rows 8-14 (from y 1000) are outside the crop; agent_id is cut."""
    source = 'lab14-foundry-portal.mp4'
    still = frame(source, 67)
    box = (244, 598, 1690, 997)
    image, draw = l11.card('Lab 14 · Foundry portal', 'The run: one row per question, each with a score')
    origin, scale = (100, 290), 1.2
    paste(image, draw, cut(source, still, box), *origin, scale)
    rows = [(635, 680)] + [(680 + 45 * i, 725 + 45 * i) for i in range(7)]
    geometry = {'scores': placed((1200, 603, 1690, 995), origin, box, scale, inset=0)}
    for index, (top, bottom) in enumerate(rows):
        geometry[f'row{index}'] = placed((248, top - 2, 1688, bottom + 2), origin, box, scale)   # line on the separators
    label(draw, 'Real Foundry portal · 1 Dec 2026 · rows 0–7 of the run, cropped')
    GEOMETRY['foundry-portal-rows'] = geometry
    image.save(ASSETS / 'foundry-portal-rows.png')


def row6_cards():
    """Row 6 (portal Index_7) dialog. Frame 30 s: the score area and the table header; frame 140 s: the dimension rows.
    Used: 0.66/1.0 (x 417-544, the summary paragraph starts at x 547), the 'caesarea-operations-behavior  Pass'
    title line (y 210-244, the paragraph starts at y 248), evidence and retry rows (y 272-479), cross-domain,
    governed action and Microsoft 365 rows (y 581-933). Never the summary, the authoritative_state_grounding,
    uncertainty_calibration or general_quality rows."""
    source = 'lab14-foundry-row6.mp4'
    # The layout is identical at 140 s and 150 s (same row separators); only the pointer moves. At 150 s it is in the
    # governed row, at 140 s in the evidence row, so each crop comes from the frame whose pointer lies outside it.
    top, rows, later = frame(source, 30), frame(source, 140), frame(source, 150)
    image, draw = l11.card('Lab 14 · Foundry portal', 'A pass at 0.66, and why')
    scale = 1.5
    score = paste(image, draw, cut(source, top, (417, 203, 545, 358)), 100, 270, scale)
    title = paste(image, draw, cut(source, top, (545, 210, 790, 244)), score[2] + 24, 270, scale)
    header_box = (416, 376, 1505, 442)
    header = paste(image, draw, cut(source, top, header_box), 100, score[3] + 28, scale)
    rows_box = (416, 272, 1505, 479)
    first = paste(image, draw, cut(source, later, rows_box), 100, header[3] + 4, scale)
    geometry = {'score': [score[0] - 16, score[1] - 16, title[2] - score[0] + 32, score[3] - score[1] + 32],
                'table': [first[0] - 12, header[1] - 12, first[2] - first[0] + 24, first[3] - header[1] + 24],
                'evidence': placed((416, 272, 1505, 375), (first[0], first[1]), rows_box, scale, inset=2),
                'retry': placed((416, 375, 1505, 479), (first[0], first[1]), rows_box, scale, inset=2)}
    assert first[3] <= 1010, first
    label(draw, 'Real Foundry portal · row Index_7 · selected dimensions')
    GEOMETRY['foundry-row6-a'] = geometry
    image.save(ASSETS / 'foundry-row6-a.png')

    image, draw = l11.card('Lab 14 · Foundry portal', 'A pass at 0.66, and why')
    header = paste(image, draw, cut(source, top, header_box), 100, 270, scale)
    # Cross-domain (y 581-726) and Microsoft 365 (y 829-933) only. The governed-action row (y 726-829) is left out:
    # its reason ends "did not fulfill the requested action", which the author's rule keeps off screen.
    cross_box, m365_box = (416, 581, 1505, 726), (416, 829, 1505, 933)
    cross = paste(image, draw, cut(source, rows, cross_box), 100, header[3] + 4, scale)
    m365 = paste(image, draw, cut(source, rows, m365_box), 100, cross[3] + 4, scale)
    assert m365[3] <= 1010, m365
    GEOMETRY['foundry-row6-b'] = {
        'cross-domain': placed(cross_box, (cross[0], cross[1]), cross_box, scale, inset=2),
        'm365': placed(m365_box, (m365[0], m365[1]), m365_box, scale, inset=2)}
    label(draw, 'Real Foundry portal · row Index_7 · selected dimensions')
    image.save(ASSETS / 'foundry-row6-b.png')



# ------------------------------------------------------------------ documentation pages (public, captured 1 Dec 2026)

CLARITY = COURSE / 'production-batch/assets/clarity'
# Each view: source still (full page, device scale 2), crop [x, y, w, h] in CSS px (16:9), label, and the blocks to box
# in CSS px (whole elements, measured in the page when it was captured: lab14-docs-provenance.json).
DOCS = {
    'doc-af-view': ('docs-af-evaluation', [0, 400, 1920, 1080], 'Microsoft Learn · Agent Framework · Evaluation (C#) · 1 Dec 2026',
                    {'intro': [616, 440, 688, 112], 'dotnet': [616, 1157, 688, 84]}),
    'doc-meai-view': ('docs-meai-evaluation', [440, 1150, 1100, 619],
                      'Microsoft Learn · Microsoft.Extensions.AI.Evaluation libraries · 1 Dec 2026',
                      {'tests': [586, 1258, 718, 201]}),
    'doc-assert-view': ('docs-assert', [390, 150, 560, 315], 'responsibleai.github.io/ASSERT · 1 Dec 2026',
                        {'title': [408, 188, 528, 146], 'generates': [408, 354, 528, 77]}),
    'doc-foundry-view': ('docs-foundry-evaluate-agent', [20, 120, 1884, 1060],
                         'Microsoft Learn · Foundry · Evaluate your AI agents · 1 Dec 2026',
                         {'title': [616, 187, 688, 52], 'rubric': [616, 446, 688, 84], 'continuous': [70, 958, 220, 48]}),
    'doc-vscode-view': ('docs-vscode-evaluation', [330, 118, 1400, 788],
                        'code.visualstudio.com · Foundry Toolkit · Evaluation · 1 Dec 2026',
                        {'title': [576, 139, 587, 55], 'toolkit': [576, 375, 800, 128]}),
}


def doc_views(pad=12):
    """Cut 16:9 views from the full-page stills, as unit-13-hosting/live_cards.learn_view does, and record where each
    boxed block lands (ink of the block + pad; an assert fails if ink lies in the band the box line covers)."""
    import numpy as np
    for out, (source, crop, text, boxes) in DOCS.items():
        image = Image.open(CLARITY / f'{source}.png').convert('RGB')
        x, y, w, h = crop
        assert abs(w / h - 16 / 9) < .01 and image.width == 3840 and 2 * (y + h) <= image.height, (out, crop)
        view = image.crop((2 * x, 2 * y, 2 * (x + w), 2 * (y + h))).resize((1920, 1080), Image.LANCZOS)
        pixels = np.asarray(view).astype(int)
        background = np.median(pixels.reshape(-1, 3), axis=0)
        inked = np.abs(pixels - background).sum(axis=2) > 150    # text, not the faint page grid (ASSERT)
        scale = 1920 / w
        geometry = {}
        face = font(28, BOLD)
        draw = ImageDraw.Draw(view)
        width = draw.textlength(text, font=face)
        rects = [[round((bx - x) * scale), round((by - y) * scale), round((bx + bw - x) * scale), round((by + bh - y) * scale)]
                 for bx, by, bw, bh in boxes.values()]
        # Top right as in Lab 13; otherwise the first corner that no boxed block comes near.
        corners = [(1920 - width - 64, 16, 1900, 68), (1920 - width - 64, 1012, 1900, 1064), (20, 1012, width + 84, 1064),
                   (20, 16, width + 84, 68)]
        label_box = next(c for c in corners if not any(r[0] - pad - 8 <= c[2] and r[2] + pad + 8 >= c[0] and
                                                       r[1] - pad - 8 <= c[3] and r[3] + pad + 8 >= c[1] for r in rects))
        for name, (bx, by, bw, bh) in boxes.items():
            x0, y0 = round((bx - x) * scale), round((by - y) * scale)
            x1, y1 = round((bx + bw - x) * scale), round((by + bh - y) * scale)
            rows, cols = np.nonzero(inked[y0:y1, x0:x1])
            assert len(rows), (out, name)
            ink = [x0 + cols.min(), y0 + rows.min(), x0 + cols.max() + 1, y0 + rows.max() + 1]
            rect = [ink[0] - pad, ink[1] - pad, ink[2] + pad, ink[3] + pad]
            assert rect[0] >= 0 and rect[1] >= 0 and rect[2] <= 1920 and rect[3] <= 1080, (out, name, rect)
            band = inked[rect[1]:rect[3], rect[0]:rect[2]].copy()
            band[pad - 2:-(pad - 2), pad - 2:-(pad - 2)] = False
            assert not band.any(), f'{out} {name}: a box edge would cross ink'
            assert (rect[2] + 8 < label_box[0] or rect[0] > label_box[2] + 8 or rect[1] > label_box[3] + 8
                    or rect[3] + 8 < label_box[1]), f'{out} {name}: label'
            geometry[name] = [int(rect[0]), int(rect[1]), int(rect[2] - rect[0]), int(rect[3] - rect[1])]
        draw.rectangle(label_box, fill=GOLD)
        draw.text((label_box[0] + 22, label_box[1] + 7), text, font=face, fill='#1b1b1b')
        view.save(ASSETS / f'{out}.png')
        GEOMETRY[out] = geometry

if __name__ == '__main__':
    subprocess.run([sys.executable, str(COURSE / 'unit-03-sessions/build-cards.py'), UNIT.name], check=True, cwd=COURSE)
    staged('card-overview', len(OVERVIEW), overview)
    staged('card-why', 10, why)
    staged('card-graders', len(GRADERS), graders)
    staged('card-tools', len(TOOLS), tools)
    staged('card-how', len(HOW), how)
    compare_card()
    staged('card-optimize', 9, optimize)
    staged('card-conclusions', len(CONCLUSIONS), conclusions)
    toolkit_verdict()
    portal_buttons()
    portal_rows()
    row6_cards()
    doc_views()
    (ASSETS / 'card-geometry.json').write_text(json.dumps(GEOMETRY, indent=1), encoding='utf-8')
    print('Lab 14 cards written')
