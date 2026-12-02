"""Concept, code and evidence cards for Lab 09, in the same visual language as the shared title/exercise cards.

Title, exercise and questions cards come from ../unit-03-sessions/build-cards.py and this unit's cards.json.
Code cards quote real lines, read from the repository when the card is built; an assert fails if the
source moved. Evidence cards read the JSON saved while the lesson was recorded.
Every card also records where its rows are in assets/card-geometry.json, so highlight boxes can be
placed on the exact line that is being read.
Run from anywhere: python unit-09-workflow/build-cards.py
"""
import json
import sys
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

UNIT = Path(__file__).resolve().parent
COURSE = UNIT.parent
REPO = COURSE.parent
ASSETS = UNIT / 'assets'
EVIDENCE = COURSE / 'production-batch/evidence'
LAB = 'Lab 09'
FONT, BOLD, MONO = 'C:/Windows/Fonts/segoeui.ttf', 'C:/Windows/Fonts/seguisb.ttf', 'C:/Windows/Fonts/consola.ttf'
CYAN, GOLD, WHITE, DIM, RULE, GREY = '#8de6ed', '#ffd54f', 'white', '#c9c4d6', '#6f6a85', '#8b949e'
GOOD, BAD, CODE = '#7ee787', '#ff8a80', '#d4d4d4'
GEOMETRY = {}
RUN = '09v4'  # evidence saved by the recording sessions of 30 Nov 2026


def font(size, face=FONT):
    return ImageFont.truetype(face, size)


def card(crumb, title):
    """Course background with the shared header: cyan breadcrumb at 38, title at 64."""
    image = Image.open(COURSE / 'unit-00-agentic-csharp/assets/signature-background.png').convert('RGB').resize((1920, 1080))
    draw = ImageDraw.Draw(image, 'RGBA')
    draw.text((100, 70), f'Agentic C# · {crumb}', font=font(38), fill=CYAN)
    assert draw.textlength(title, font=font(64)) < 1720, title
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
        assert draw.textlength(line, font=font(size, face)) <= width + 4, line
        draw.text((x, y), line, font=font(size, face), fill=color)
        y += round(size * pitch)
    return y


def one(draw, x, y, text, size, color=WHITE, face=FONT, limit=1830):
    assert x + draw.textlength(text, font=font(size, face)) < limit, text
    draw.text((x, y), text, font=font(size, face), fill=color)


def arrow(draw, start, end, color=DIM, width=3, head=10):
    """A straight arrow; head drawn for horizontal, vertical and diagonal lines."""
    (x0, y0), (x1, y1) = start, end
    draw.line((x0, y0, x1, y1), fill=color, width=width)
    length = ((x1 - x0) ** 2 + (y1 - y0) ** 2) ** .5
    ux, uy = (x1 - x0) / length, (y1 - y0) / length
    left = (x1 - ux * head - uy * head * .6, y1 - uy * head + ux * head * .6)
    right = (x1 - ux * head + uy * head * .6, y1 - uy * head - ux * head * .6)
    draw.polygon([(x1, y1), left, right], fill=color)


# ------------------------------------------------------------------ concept cards

def why_card():
    image, draw = card(LAB, 'Why a workflow?')

    def label_box(cx, cy, w, h, text, outline=CYAN, size=30):
        draw.rounded_rectangle((cx - w / 2, cy - h / 2, cx + w / 2, cy + h / 2), 10, fill=(13, 17, 23, 200), outline=outline, width=3)
        width = draw.textlength(text, font=font(size))
        draw.text((cx - width / 2, cy - size * .68), text, font=font(size), fill=WHITE)

    one(draw, 100, 262, 'Until now: an agent loop', 36, GOLD, BOLD)
    draw.ellipse((150, 400, 330, 580), fill=(13, 17, 23, 200), outline=GOLD, width=4)
    width = draw.textlength('model', font=font(34, BOLD))
    draw.text((240 - width / 2, 466), 'model', font=font(34, BOLD), fill=WHITE)
    for cy, text in ((390, 'read state?'), (490, 'search?'), (590, 'restore?')):
        label_box(640, cy, 240, 64, text)
        arrow(draw, (336, 490 + (cy - 490) * .35), (514, cy), DIM, 3, 14)
    one(draw, 100, 660, 'The model picks the next step, on every run.', 32, WHITE)

    draw.line((930, 262, 930, 700), fill=RULE, width=2)
    one(draw, 980, 262, 'Now: a workflow', 36, GOLD, BOLD)
    names = ['validate', 'policy', 'approval', 'execute', 'verify']
    x = 1052
    for index, name in enumerate(names):
        label_box(x, 490, 146, 70, name, GOLD if name == 'approval' else CYAN, 28)
        if index < len(names) - 1:
            arrow(draw, (x + 75, 490), (x + 93, 490), DIM, 3, 9)
        x += 168
    one(draw, 980, 660, 'Every possible path is drawn before the run.', 32, WHITE)

    draw.line((100, 730, 1840, 730), fill=RULE, width=2)
    words = [('Organised', 'steps and edges in one graph'), ('Repeatable structure', 'the same steps and gates, every run'), ('Inspectable', 'every step leaves a record')]
    geometry = {'loop': [90, 250, 820, 460], 'path': [960, 250, 880, 460]}
    for x, (word, note) in zip((100, 700, 1300), words):
        one(draw, x, 760, word, 46, WHITE, BOLD)
        one(draw, x, 826, note, 30, DIM)
        geometry[word.lower()] = [x - 14, 752, 540, 118]
    takeaway = 'A model can work in a step or pick an edge, but only among the paths you drew.'
    one(draw, 100, 924, takeaway, 36, GOLD, limit=1700)
    geometry['takeaway'] = [90, 914, round(draw.textlength(takeaway, font=font(36))) + 22, 62]
    GEOMETRY['card-why'] = geometry
    image.save(ASSETS / 'card-why.png')


COLUMN_X, COLUMN_W = [400, 900, 1400], 440


def control_card():
    image, draw = card(LAB, 'How much control does the path need?')
    one(draw, 400, 248, 'more flexibility', 28, DIM)
    text = 'more control'
    one(draw, 1820 - draw.textlength(text, font=font(28)), 248, text, 28, DIM)
    arrow(draw, (640, 268), (1650, 268), DIM, 3, 16)
    heads = ['Model-driven agent', 'Agent inside a workflow', 'Deterministic graph']
    for x, head in zip(COLUMN_X, heads):
        one(draw, x, 312, head, 34, GOLD, BOLD)
    rows = [
        ('Who picks the next step', ['The model, while it runs',
                                     'The graph. A model works in a step, and may pick among drawn edges',
                                     'The graph. No model chooses the path']),
        ('You gain', ['Flexibility: it handles what you did not plan',
                      'A fixed order and gates around a flexible step',
                      'Predictable, auditable and testable runs']),
        ('You give up', ['Predictability: the path can differ on every run',
                         'Full predictability: a model step can still vary',
                         'Flexibility: only the planned paths exist']),
    ]
    row_y = [400, 540, 680]
    for y, (label, cells) in zip(row_y, rows):
        draw.line((100, y - 14, 1840, y - 14), fill=RULE, width=2)
        block(draw, 100, y, label, 30, 280, CYAN, BOLD)
        for x, cell in zip(COLUMN_X, cells):
            block(draw, x, y, cell, 30, COLUMN_W)
    draw.line((100, 816, 1840, 816), fill=RULE, width=2)
    one(draw, 100, 850, 'A consequential repair should follow a planned path.', 38, GOLD)
    one(draw, 100, 916, 'This lab is the third column: a deterministic graph, with a human gate.', 34, WHITE)
    GEOMETRY['card-control'] = {f'column{n + 1}': [x - 18, 300, COLUMN_W + 30, 506] for n, x in enumerate(COLUMN_X)}
    GEOMETRY['card-control']['takeaway'] = [90, 838, 1500, 128]
    image.save(ASSETS / 'card-control.png')


def glyph(draw, kind, x, y):
    """A small diagram of one orchestration pattern, about 150 x 70, top-left at (x, y)."""
    def node(cx, cy, r=11, fill=CYAN):
        draw.ellipse((cx - r, cy - r, cx + r, cy + r), fill=fill)

    def box(cx, cy, w=30, h=22, color=CYAN):
        draw.rectangle((cx - w / 2, cy - h / 2, cx + w / 2, cy + h / 2), outline=color, width=3)

    mid = y + 35
    if kind == 'sequential':
        for cx in (x + 15, x + 75, x + 135):
            node(cx, mid)
        arrow(draw, (x + 28, mid), (x + 62, mid)); arrow(draw, (x + 88, mid), (x + 122, mid))
    elif kind == 'concurrent':
        node(x + 15, mid); node(x + 135, mid)
        for cy in (y + 8, mid, y + 62):
            node(x + 75, cy, 9)
            arrow(draw, (x + 27, mid), (x + 64, cy), width=2, head=8)
            arrow(draw, (x + 86, cy), (x + 123, mid), width=2, head=8)
    elif kind == 'handoff':
        node(x + 20, mid); node(x + 110, y + 12); node(x + 110, y + 58)
        arrow(draw, (x + 33, mid - 5), (x + 97, y + 14), width=2, head=8)
        arrow(draw, (x + 97, y + 56), (x + 33, mid + 5), width=2, head=8)
        arrow(draw, (x + 110, y + 25), (x + 110, y + 45), width=2, head=8)
    elif kind == 'groupchat':
        box(x + 75, mid, 34, 24, GOLD)
        for cx, cy in ((x + 15, y + 10), (x + 135, y + 10), (x + 15, y + 60), (x + 135, y + 60)):
            node(cx, cy, 9)
            draw.line((cx, cy, x + 75, mid), fill=DIM, width=2)
        draw.rectangle((x + 58, mid - 12, x + 92, mid + 12), fill='#2b2440', outline=GOLD, width=3)
    elif kind == 'magentic':
        box(x + 75, y + 12, 64, 22, GOLD)
        for cx in (x + 20, x + 75, x + 130):
            node(cx, y + 58, 9)
            arrow(draw, (x + 75, y + 24), (cx, y + 47), width=2, head=8)
    elif kind == 'custom':
        box(x + 14, mid, 26, 20); box(x + 64, mid, 26, 20)
        draw.polygon([(x + 106, mid), (x + 118, mid - 12), (x + 130, mid), (x + 118, mid + 12)], outline=GOLD)
        box(x + 148, y + 12, 22, 18); box(x + 148, y + 58, 22, 18)
        arrow(draw, (x + 28, mid), (x + 50, mid), width=2, head=7)
        arrow(draw, (x + 78, mid), (x + 104, mid), width=2, head=7)
        arrow(draw, (x + 122, mid - 9), (x + 136, y + 16), width=2, head=7)
        arrow(draw, (x + 122, mid + 9), (x + 136, y + 54), width=2, head=7)


def patterns_card():
    image, draw = card(LAB, 'Orchestration patterns in Agent Framework')
    one(draw, 300, 252, 'Pattern', 26, CYAN, BOLD)
    one(draw, 560, 252, 'Use it when', 26, CYAN, BOLD)
    one(draw, 1250, 252, 'C# builder', 26, CYAN, BOLD)
    rows = [
        ('sequential', 'Sequential', 'Each step builds on the previous one', 'AgentWorkflowBuilder.BuildSequential'),
        ('concurrent', 'Concurrent', 'You want independent perspectives, in parallel', 'AgentWorkflowBuilder.BuildConcurrent'),
        ('handoff', 'Handoff', 'Delegation is dynamic: the receiving agent takes ownership', 'AgentWorkflowBuilder.CreateHandoffBuilderWith'),
        ('groupchat', 'Group chat', 'Agents refine one result in a shared conversation', 'AgentWorkflowBuilder.CreateGroupChatBuilderWith'),
        ('magentic', 'Magentic', 'The task is open-ended: a manager plans the path', 'MagenticWorkflowBuilder'),
        ('custom', 'Custom graph', 'You design the executors and the edges yourself', 'WorkflowBuilder'),
    ]
    y, geometry = 306, {}
    for kind, name, when, builder in rows:
        draw.line((100, y - 10, 1840, y - 10), fill=RULE, width=2)
        if kind == 'custom':
            draw.rectangle((92, y - 6, 1846, y + 86), fill=(255, 213, 79, 28))
        glyph(draw, kind, 110, y + 4)
        one(draw, 300, y + 16, name, 34, GOLD if kind == 'custom' else WHITE, BOLD)
        block(draw, 560, y + (16 if draw.textlength(when, font=font(30)) <= 660 else 0), when, 30, 660)
        one(draw, 1250, y + 24, builder, 22, DIM, MONO)
        if kind == 'custom':
            one(draw, 1480, y + 18, 'this lab', 30, GOLD, BOLD)
        geometry[kind] = [92, y - 8, 1756, 96]
        y += 98
    draw.line((100, y - 10, 1840, y - 10), fill=RULE, width=2)
    one(draw, 100, 924, 'The five built-in patterns are concepts here. The demo runs the custom graph.', 36, GOLD, limit=1400)
    geometry['takeaway'] = [90, 914, 1300, 62]
    GEOMETRY['card-patterns'] = geometry
    image.save(ASSETS / 'card-patterns.png')


def declarative_card():
    image, draw = card(LAB, 'One workflow, two definitions')
    columns = [
        (100, 'Built in C#', 'WorkflowBuilder', [
            ('+', 'Compiler, debugger and refactoring'),
            ('+', 'Typed messages on every edge'),
            ('–', 'Every change is a build and a deploy'),
        ]),
        (1000, 'Declared in YAML', 'DeclarativeWorkflowBuilder', [
            ('+', 'Change the order, a branch, or whether to ask: no rebuild'),
            ('+', 'Reviewable as data; portable to hosted runtimes'),
            ('–', 'No compiler: a typo can be silent. This demo validates the file'),
            ('–', 'Conditions are Power Fx text; tooling is weaker'),
        ]),
    ]
    geometry = {}
    draw.line((950, 262, 950, 850), fill=RULE, width=2)
    for x, kicker, name, bullets in columns:
        one(draw, x, 258, kicker, 30, GOLD, BOLD)
        one(draw, x, 300, name, 40, WHITE, BOLD)
        y = 392
        for index, (sign, text) in enumerate(bullets):
            draw.text((x, y - 4), sign, font=font(40, BOLD), fill=GOOD if sign == '+' else BAD)
            bottom = block(draw, x + 44, y, text, 34, 760)
            geometry[f"{'code' if x == 100 else 'yaml'}{index + 1}"] = [x - 14, y - 10, 830, bottom - y + 14]
            y = bottom + 26
    one(draw, 100, 900, 'The flow can be data. Step logic and safety rules stay in code.', 40, GOLD)
    geometry['takeaway'] = [90, 890, 1180, 70]
    GEOMETRY['card-declarative'] = geometry
    image.save(ASSETS / 'card-declarative.png')


def hil_card():
    image, draw = card(LAB, 'Human in the loop, the framework way')
    steps = [
        '1.  The graph reaches a request port: here, the approval node.',
        '2.  The run emits a request event and waits. The step shows Waiting.',
        '3.  The application asks the operator.',
        '4.  It records the answer with the state revision that was shown.',
        '5.  It sends the response, and the graph continues to Execute.',
    ]
    y, geometry = 290, {}
    for index, step in enumerate(steps, 1):
        bottom = block(draw, 110, y, step, 42, 1680)
        geometry[f'step{index}'] = [96, y - 8, 1500, bottom - y + 10]
        y = bottom + 34
    one(draw, 110, y + 8, 'In the YAML definition, the same gate is a RequestExternalInput action.', 36, DIM)
    geometry['yaml'] = [96, y, 1300, 62]
    bottom = block(draw, 110, 862, 'By default the run lives in memory: a pending approval does not survive a restart. '
                   'Checkpointed, every superstep is stored and the run resumes at its gate. Lab 15: Durable Task.', 34, 1300, GOLD)
    assert bottom <= 1040, bottom
    geometry['restart'] = [96, 852, 1330, bottom - 852 + 6]
    GEOMETRY['card-hil'] = geometry
    image.save(ASSETS / 'card-hil.png')


# ------------------------------------------------------------------ code cards

def find(path, fragment, after=1):
    """The line number of the first line at or after `after` that contains the fragment (the code may move)."""
    lines = (REPO / path).read_text(encoding='utf-8').splitlines()
    for number in range(after, len(lines) + 1):
        if fragment in lines[number - 1]:
            return number
    raise AssertionError(f'{path}: {fragment} not found after line {after}')


def source_lines(path, expect):
    lines = (REPO / path).read_text(encoding='utf-8').splitlines()
    for number, fragment in expect.items():
        assert fragment in lines[number - 1], f'{path}:{number} moved; re-pick lines ({fragment})'
    return lines


def code_rows(draw, lines, parts, x, top, size, pitch, width, gold=()):
    """Draw numbered source lines; parts are inclusive 1-based ranges. Returns {line number: rect}."""
    face, rects, y = font(size, MONO), {}, top
    for index, (first, last) in enumerate(parts):
        if index:
            draw.text((x + 62, y), '...', font=face, fill=GREY)
            y += pitch
        chosen = lines[first - 1:last]
        indent = min(len(line) - len(line.lstrip()) for line in chosen if line.strip())
        for number, line in zip(range(first, last + 1), chosen):
            text = line[indent:] if line.strip() else ''
            while draw.textlength(text, font=face) > width - 70:
                text = text[:-2].rstrip() + '…'
            draw.text((x, y), f'{number:>3}', font=face, fill=GREY)
            draw.text((x + 62, y), text, font=face, fill=GOLD if number in gold else CODE)
            rects[str(number)] = [x + 52, y - 3, round(draw.textlength(text, font=face)) + 22, pitch]
            y += pitch
    return rects, y


def code_card(name, title, path, parts, footer, expect, size=26, pitch=31, gold=()):
    lines = source_lines(path, expect)
    image, draw = card(f'{LAB} · Code card from the repository', title)
    count = sum(last - first + 1 for first, last in parts) + len(parts) - 1
    bottom = 300 + count * pitch + 18
    assert bottom <= 968, (name, bottom)
    draw.rounded_rectangle((90, 250, 1830, bottom), 18, fill=(13, 17, 23, 225))
    one(draw, 112, 262, path, 24, GREY, MONO)
    rects, _ = code_rows(draw, lines, parts, 112, 304, size, pitch, 1700, gold)
    one(draw, 110, 990, footer, 34, GOLD, limit=1420)
    rects['footer'] = [96, 982, 1330, 56]
    GEOMETRY[name] = rects
    image.save(ASSETS / f'{name}.png')


SERVICE = 'Services/OperationsAgent.Api/Services/RemediationWorkflowService.cs'


def graph_card():
    top = find(SERVICE, 'private Workflow CreateRemediationWorkflow')
    code_card('code-graph', 'The graph, built in C#', SERVICE, [(top, top + 22)],
              'Executors are the nodes. Edges, some with a condition, are the only ways through.',
              {top: 'CreateRemediationWorkflow', top + 4: 'RequestPort.Create<RemediationPlan, bool>("approval")',
               top + 13: 'policy, approval', top + 17: 'verify, workItem', top + 20: 'WithOutputFrom(complete)', top + 22: '}'},
              size=24, pitch=28)


def request_card():
    follow = find(SERVICE, 'private async Task FollowCodeRunAsync')
    raised = find(SERVICE, 'raisedGate = request.Request', follow)
    superstep = find(SERVICE, 'case SuperStepCompletedEvent completed', raised)
    answer = find(SERVICE, 'await AnswerCodeGateAsync(state, run, gate', superstep)
    ask = find(SERVICE, 'var approved = await AskOperatorAsync', answer)
    park = find(SERVICE, 'state.Park(gate', ask)
    create = find(SERVICE, '_pendingApprovals.Create(', park)
    decision = find(SERVICE, 'var approved = await decision', create)
    code_card('code-request', 'The host answers the request', SERVICE,
              [(raised - 1, raised), (superstep, answer), (ask, ask + 2), (park, park), (create, create), (decision, decision + 2)],
              'The run stops on a request event. The host asks, records, and sends the response.',
              {raised - 1: 'RequestInfoEvent request', superstep + 1: 'NoteCheckpoint', ask + 2: 'SendResponseAsync',
               decision + 2: 'RecordApproval'},
              size=24, pitch=28)
    return {'raised': raised - 1, 'superstep': superstep, 'answer': answer, 'ask': ask, 'send': ask + 2, 'park': park,
            'create': create, 'decision': decision, 'record': decision + 2}


def durable_card():
    """The checkpointed run: a file store per run, and the host's record written before the answer reaches the run."""
    store = find(SERVICE, 'One file store per run')
    run = find(SERVICE, 'RunStreamingAsync(workflow, input, checkpoints, state.RunId')
    resume = find(SERVICE, 'InProcessExecution.ResumeStreamingAsync(workflow, checkpoint, checkpoints')
    ask = find(SERVICE, 'var approved = await AskOperatorAsync')
    decision = find(SERVICE, 'var approved = await decision')
    leads = find(SERVICE, 'The record leads here', decision)
    recorded = find(SERVICE, 'if (!state.RecordDecision())', leads)
    code_card('code-durable', 'Checkpointed: the engine state and the host record', SERVICE,
              [(store, store + 2), (run, run), (resume, resume), (decision, decision + 2), (leads, recorded), (ask, ask + 2)],
              'A checkpoint alone is not enough: the approval rule lives in the host.',
              {store + 1: 'OpenCheckpoints', store + 2: 'CheckpointManager.CreateJson', decision + 2: 'RecordApproval',
               ask + 2: 'SendResponseAsync'},
              size=24, pitch=29)
    return {'store': store, 'manager': store + 2, 'run': run, 'resume': resume, 'decision': decision, 'record': decision + 2,
            'leads': leads, 'recorded': recorded, 'ask': ask, 'send': ask + 2}


def learn_checkpoints():
    """The clean Microsoft Learn still of the workflow checkpoints page (captured 30 Nov 2026), as Lab 15 shows it."""
    sys.path.insert(0, str(COURSE / 'unit-13-hosting'))
    import live_cards as lc
    GEOMETRY['learn-checkpoints'] = lc.learn_view(
        COURSE / 'production-batch/assets/clarity/learn-workflow-checkpoints.png', [570, 6, 768, 432], ASSETS / 'learn-checkpoints.png',
        boxes={'when': [616, 86, 688, 112],          # "Checkpoints are created at the end of each superstep ..."
               'pending': [636, 270, 670, 28]},      # "Pending requests and responses"
        label='Microsoft Learn · 30 Nov 2026')


def guard_card():
    code_card('code-guard', 'The rule that the definition cannot remove',
              'Services/OperationsAgent.Api/Services/RemediationSteps.cs',
              [(279, 282), (305, 318), (323, 323)],
              'Execute accepts only the recorded approval, for exactly the revision now in force.',
              {279: 'RefuseWithoutApproval', 307: 'RefuseWithoutApproval', 312: 'run.Approval is not { Approved: true }',
               317: 'this run holds none', 323: 'approval.StateRevision == twin.StateRevision'},
              size=25, pitch=30)


def yaml_card():
    path = 'workflows/restore-remediation.yaml'
    lines = source_lines(path, {13: 'kind: Workflow', 26: 'InvokeFunctionTool', 28: 'evaluate_policy', 33: 'ConditionGroup',
                                37: '=Local.plan.requiresApproval', 39: 'RequestExternalInput', 45: 'execute_restore'})
    image, draw = card(f'{LAB} · Code card from the repository', 'The same workflow, declared in YAML')
    draw.rounded_rectangle((90, 250, 1830, 940), 18, fill=(13, 17, 23, 225))
    one(draw, 112, 262, path, 24, GREY, MONO)
    left, _ = code_rows(draw, lines, [(13, 31)], 112, 306, 26, 32, 850)
    right, _ = code_rows(draw, lines, [(33, 48)], 980, 306, 26, 32, 850)
    one(draw, 110, 966, 'Steps call the same C# functions. Conditions are Power Fx text.', 34, GOLD, limit=1420)
    GEOMETRY['code-yaml'] = {**left, **right, 'footer': [96, 958, 1330, 56]}
    image.save(ASSETS / 'code-yaml.png')


# ------------------------------------------------------------------ evidence cards

def stale_card():
    """Values are read from the evidence saved during the recorded stale run, so the card cannot drift from it."""
    pending = json.loads((EVIDENCE / f'{RUN}-stale-pending.json').read_text(encoding='utf-8'))[0]
    before = json.loads((EVIDENCE / f'{RUN}-stale-hub-before.json').read_text(encoding='utf-8'))
    after = json.loads((EVIDENCE / f'{RUN}-stale-hub-after.json').read_text(encoding='utf-8'))
    result = json.loads((EVIDENCE / f'{RUN}-stale-hub-result.json').read_text(encoding='utf-8'))
    review = int({a['name']: a['value'] for a in pending['toolArguments']}['stateRevision'])
    assert review == before['stateRevision'] < after['stateRevision'] == result['stateRevision']
    assert result['reportedIsOn'] and result['manualOverride'] and result['lastCommand']['operation'] == 'Apply scenario'
    image, draw = card(f'{LAB} · Saved evidence', 'Same lamp, different revision')
    one(draw, 104, 250, f'Saved while the review was open: {RUN}-stale-pending.json, {RUN}-stale-hub-after.json', 30, DIM)
    one(draw, 104, 340, 'Open review (pending approval)', 40, GOLD, BOLD)
    one(draw, 104, 410, f'stateRevision   {review}', 68, WHITE, BOLD)
    one(draw, 104, 510, 'requested ' + pending['requestedAt'][11:19] + ' UTC', 36, DIM)
    one(draw, 1000, 340, 'Energy Hub after Apply again', 40, GOLD, BOLD)
    one(draw, 1000, 410, f"stateRevision   {after['stateRevision']}", 68, WHITE, BOLD)
    one(draw, 1000, 510, 'scenario applied ' + after['lastCommand']['completedAt'][11:19] + ' UTC', 36, DIM)
    draw.line((100, 600, 1840, 600), fill=RULE, width=2)
    block(draw, 104, 640, f"reportedIsOn {str(after['reportedIsOn']).lower()}, manualOverride {str(after['manualOverride']).lower()}: "
          'the lamp looks the same. The revision tells the Hub that the picture moved.', 40, 1700)
    one(draw, 110, 880, f"An approval of revision {review} must not clear an override at revision {after['stateRevision']}.", 38, GOLD)
    GEOMETRY['card-stale'] = {'review': [90, 330, 800, 240], 'hub': [986, 330, 800, 240], 'takeaway': [96, 870, 1500, 66],
                              'values': {'review': review, 'hub': after['stateRevision']}}
    image.save(ASSETS / 'card-stale.png')


if __name__ == '__main__':
    why_card()
    control_card()
    patterns_card()
    declarative_card()
    hil_card()
    graph_card()
    GEOMETRY['lines'] = {'request': request_card()}
    guard_card()
    yaml_card()
    GEOMETRY['lines']['durable'] = durable_card()
    learn_checkpoints()
    if (EVIDENCE / f'{RUN}-stale-hub-result.json').exists():
        stale_card()
    (ASSETS / 'card-geometry.json').write_text(json.dumps(GEOMETRY, indent=1), encoding='utf-8')
    print('Lab 09 cards written')
