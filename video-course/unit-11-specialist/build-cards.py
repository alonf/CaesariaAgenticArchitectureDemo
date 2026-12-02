"""Evidence, concept and code cards for Lab 11, in the same visual language as the shared title/exercise cards.

Title, exercise and questions cards come from ../unit-03-sessions/build-cards.py and this unit's cards.json.
The comparison cards (card-choices, card-collaboration, card-tradeoffs-1, card-tradeoffs-2) are shared with
Lab 12, the way Lab 08's card-approvals is shared with Labs 09 and 10.
Code cards quote real lines, read from the repository when the card is built; an assert fails if the source moved.
Every new card records where its rows are in assets/card-geometry.json, so highlight boxes sit on the element
that is being read. The Microsoft Learn stills are captured separately (see revision-notes.md); this script
only crops and labels them.
Run from anywhere: python unit-11-specialist/build-cards.py
"""
import json
import subprocess
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

UNIT = Path(__file__).resolve().parent
COURSE = UNIT.parent
REPO = COURSE.parent
ASSETS = UNIT / 'assets'
LAB = 'Lab 11'
FONT, BOLD, MONO = 'C:/Windows/Fonts/segoeui.ttf', 'C:/Windows/Fonts/seguisb.ttf', 'C:/Windows/Fonts/consola.ttf'
CYAN, GOLD, WHITE, DIM, RULE, GREY = '#8de6ed', '#ffd54f', 'white', '#c9c4d6', '#6f6a85', '#8b949e'
GOOD, BAD, CODE = '#7ee787', '#ff8a80', '#d4d4d4'
GEOMETRY = {}


def font(size, face=FONT):
    return ImageFont.truetype(face, size)


def card(crumb, title):
    """Course background with the shared header: cyan breadcrumb at 38, title at 64."""
    image = Image.open(COURSE / 'unit-00-agentic-csharp/assets/signature-background.png').convert('RGB').resize((1920, 1080))
    draw = ImageDraw.Draw(image, 'RGBA')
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


def plan_card():
    image, draw = card(LAB, 'Same question, asked twice')
    draw.text((104, 270), '"Why is L-417 on during daylight?"', font=font(44), fill=DIM)
    rows = [('Consult OFF', 'Operations answers from its own evidence. It knows that lighting is required, not why.'),
            ('Consult ON', 'Operations may call one Security tool. Security reasons privately and returns a sanitized verdict.'),
            ('Check', 'The Energy Hub state, revision and receipt stay unchanged. Nothing is repaired.')]
    y = 390
    for name, text in rows:
        draw.line((100, y - 20, 1840, y - 20), fill=RULE, width=2)
        draw.text((104, y), name, font=font(44, BOLD), fill=GOLD)
        y = block(draw, 104, y + 62, text, 40, 1700) + 48
    image.save(ASSETS / 'card-plan.png')


def hub_card():
    """Values are read from the saved GET responses, so the card cannot drift from the evidence."""
    evidence = COURSE / 'production-batch/evidence'
    before = json.loads((evidence / '11-fixed-before-hub.json').read_text(encoding='utf-8'))
    after = json.loads((evidence / '11-fixed-after-hub.json').read_text(encoding='utf-8'))
    image, draw = card(f'{LAB} · Saved evidence', 'Hub snapshot: before and after the consultation')
    draw.text((104, 250), 'Saved GET /api/energy/assets/L-417 responses: 11-fixed-before-hub.json, 11-fixed-after-hub.json',
              font=font(30), fill=DIM)
    draw.text((860, 316), 'Before', font=font(36, BOLD), fill=GOLD)
    draw.text((1360, 316), 'After', font=font(36, BOLD), fill=GOLD)
    fields = [
        ('stateRevision', lambda s: s['stateRevision']),
        ('reportedIsOn', lambda s: str(s['reportedIsOn']).lower()),
        ('effectiveTargetIsOn', lambda s: str(s['effectiveTargetIsOn']).lower()),
        ('operationContext.requiresLighting', lambda s: str(s['operationContext']['requiresLighting']).lower()),
        ('lastCommand.operation', lambda s: s['lastCommand']['operation']),
        ('lastCommand.correlationId', lambda s: s['lastCommand']['correlationId'][:12] + '…'),
        ('isAnomalous', lambda s: str(s['isAnomalous']).lower()),
    ]
    y = 386
    for name, read in fields:
        assert read(before) == read(after), name
        draw.line((100, y - 10, 1840, y - 10), fill=RULE, width=2)
        draw.text((104, y), name, font=font(36), fill=CYAN)
        draw.text((860, y), str(read(before)), font=font(36), fill=WHITE)
        draw.text((1360, y), str(read(after)), font=font(36), fill=WHITE)
        y += 68
    draw.text((110, 890), 'The consultation explained the situation. It changed nothing.', font=font(38), fill=GOLD)
    image.save(ASSETS / 'card-hub.png')


# ------------------------------------------------------------------ how agents connect (shared with Lab 12)

# A highlight box is drawn 4 px thick inside its rectangle. Every rectangle recorded in card-geometry.json is the
# ink of the element it marks plus PAD on every side, so 12 px stay clear between the box and the text.
PAD = 16


class Ink:
    """Remembers where text was really drawn (ink bounds, not line boxes), so boxes can wrap whole elements."""

    def __init__(self, draw):
        self.draw, self.boxes = draw, {}

    def note(self, key, box):
        if key is None:
            return
        old = self.boxes.get(key)
        self.boxes[key] = box if old is None else (min(old[0], box[0]), min(old[1], box[1]), max(old[2], box[2]), max(old[3], box[3]))

    def one(self, key, x, y, text, size, color=WHITE, face=FONT, limit=1840):
        """One line that must fit."""
        box = self.draw.textbbox((x, y), text, font=font(size, face))
        assert box[2] <= limit, (text, box[2])
        self.draw.text((x, y), text, font=font(size, face), fill=color)
        for name in key if isinstance(key, (list, tuple)) else [key]:
            self.note(name, box)
        return box[2] - x

    def wrapped(self, key, x, y, text, size, width, color=WHITE, face=FONT, pitch=1.2):
        """Word-wrapped text; no word may overflow the column. Returns the y below the last line."""
        face_font, lines, line = font(size, face), [], ''
        for word in text.split():
            assert self.draw.textlength(word, font=face_font) <= width, (word, width)
            trial = (line + ' ' + word).strip()
            if self.draw.textlength(trial, font=face_font) <= width or not line:
                line = trial
            else:
                lines.append(line)
                line = word
        for line in lines + [line]:
            self.one(key, x, y, line, size, color, face, limit=x + width + 2)
            y += round(size * pitch)
        return y

    def rect(self, *keys, pad=PAD):
        boxes = [self.boxes[key] for key in keys]
        x0, y0 = min(b[0] for b in boxes) - pad, min(b[1] for b in boxes) - pad
        x1, y1 = max(b[2] for b in boxes) + pad, max(b[3] for b in boxes) + pad
        assert x0 >= 0 and y0 >= 0 and x1 <= 1920 and y1 <= 1080, (keys, x0, y0, x1, y1)
        return [round(x0), round(y0), round(x1 - x0), round(y1 - y0)]


def arrow(draw, start, end, color=DIM, width=4, head=16):
    (x0, y0), (x1, y1) = start, end
    draw.line((x0, y0, x1, y1), fill=color, width=width)
    length = ((x1 - x0) ** 2 + (y1 - y0) ** 2) ** .5
    ux, uy = (x1 - x0) / length, (y1 - y0) / length
    draw.polygon([(x1, y1), (x1 - ux * head - uy * head * .6, y1 - uy * head + ux * head * .6),
                  (x1 - ux * head + uy * head * .6, y1 - uy * head - ux * head * .6)], fill=color)


def choices_card():
    """The two independent axes from docs/prompts/10-multi-agent.md: relationship first, boundary second."""
    image, draw = card('Labs 11 · 12', 'Two agents: two separate choices')
    ink = Ink(draw)
    blocks = [
        (100, 'relationship', 'The relationship', 'Who owns the answer?', [
            ('Delegation', 'the caller asks, and keeps the answer', True),
            ('Handoff', 'responsibility moves to the other agent', False),
            ('Group chat', 'agents share one conversation', False)]),
        (1000, 'boundary', 'The boundary', 'How does the call travel?', [
            ('In process', 'a function call, no boundary', False),
            ('MCP', 'a tool call across a service boundary', True),
            ('A2A', 'a task for a peer agent, found by its card', True)]),
    ]
    draw.line((950, 262, 950, 800), fill=RULE, width=2)
    for x, key, name, question, rows in blocks:
        ink.one(key, x, 264, name, 44, GOLD, BOLD)
        ink.one(key, x, 328, question, 36, DIM)
        y = 426
        for term, meaning, used in rows:
            draw.line((x, y - 16, x + 800, y - 16), fill=RULE, width=2)
            ink.one(key, x, y, term, 40, WHITE if used else DIM, BOLD, limit=x + 800)
            ink.one(key, x, y + 54, meaning, 32, WHITE if used else DIM, limit=x + 800)
            y += 128
    ink.one('labs', 100, 856, 'Lab 11: delegation over MCP.   Lab 12: delegation over A2A.', 42, WHITE, BOLD)
    ink.one('labs', 100, 930, 'Same relationship, different boundary.', 38, GOLD)
    GEOMETRY['card-choices'] = {key: ink.rect(key) for key in ('relationship', 'boundary', 'labs')}
    image.save(ASSETS / 'card-choices.png')


# Four columns, left to right by increasing separation. Cell text is 30 px, the size of the shared approvals card.
COLLAB_X, COLLAB_W = [300, 690, 1080, 1470], 356


def collaboration_card():
    """Facts: AIAgentExtensions.AsAIFunction (Microsoft.Agents.AI 1.28.0: a query string in, the agent's response
    as a string out), McpServerTool.Create(AIFunction) (ModelContextProtocol 2.4.0), SecurityMcpTools.cs (Lab 11),
    RemediationWorkflowService.cs (Lab 09), WorkforceAgent.Api/Program.cs MapA2AHttpJson (Lab 12).
    MCP revision 2026-07-28: Multi Round-Trip Requests are core; Tasks is the official extension
    io.modelcontextprotocol/tasks (a task handle, tasks/get, tasks/update; opt-in on both sides).
    A2A 1.0: tasks with a lifecycle and multi-turn interaction are core; streaming is a declared capability."""
    image, draw = card('Labs 11 · 12', 'Four ways for agents to work together')
    ink = Ink(draw)
    heads = [('Explained, not run', 'Agent as a function tool'), ('Lab 09', 'Workflow'),
             ('Labs 07 · 11', 'MCP tool'), ('Lab 12', 'A2A peer')]
    for column, (x, (lab, name)) in enumerate(zip(COLLAB_X, heads), 1):
        ink.one([f'head{column}', f'column{column}'], x, 262, lab, 26, GOLD, BOLD, limit=x + COLLAB_W)
        ink.one([f'head{column}', f'column{column}'], x, 296, name, 30, WHITE, BOLD, limit=x + COLLAB_W)
    rows = [
        ('Where', ['One process, one deployment. No boundary',
                   'One runtime. You own every agent',
                   'Across a service boundary',
                   'Across a service or organisation boundary']),
        ('Who decides to call', ['The calling model, like any tool',
                                 'The graph, or the orchestration pattern',
                                 'The calling model, like any tool',
                                 'Application code, or an agent, delegates a task']),
        ('The other side', ['Your own agent behind AsAIFunction(). Same identity, same permissions',
                            'Executors and agents that you composed',
                            'A tool: a name and a schema. It may hide a function or a whole agent',
                            'An agent: an identity, a discovery card and skills']),
        ('What comes back', ["The sub-agent's text answer",
                             'Typed messages between steps',
                             'A structured result; a task handle for a long job; input mid-call (MRTR)',
                             'A message, or a task with artifacts. Task lifecycle and multi-turn are core']),
        ('Use when', ['You only need a focused specialist. Nothing to isolate or reuse',
                      'The structure is the design, and the agents ship together',
                      'A well-defined capability with a schema that many callers reuse',
                      "Someone else's autonomous agent. You delegate a goal, not a call"]),
    ]
    y = 358
    for label, cells in rows:
        draw.line((100, y - 10, 1840, y - 10), fill=RULE, width=2)
        bottoms = [ink.wrapped('label ' + label, 100, y, label, 28, 186, CYAN, BOLD)]
        for column, (x, cell) in enumerate(zip(COLLAB_X, cells), 1):
            bottoms.append(ink.wrapped([f'column{column}', f'{label} {column}'], x, y, cell, 30, COLLAB_W, pitch=1.17))
        y = max(bottoms) + 20
    draw.line((100, y - 10, 1840, y - 10), fill=RULE, width=2)
    assert y <= 956, y
    ink.one('takeaway', 100, y + 4, 'Who owns the answer and how the call travels are separate choices.', 32, GOLD)
    ink.one('caller', 100, y + 64, 'The caller limits the choice too: many hosts can call only MCP tools.', 28, WHITE)
    assert y + 64 + 40 <= 1066, y
    geometry = {key: ink.rect(key) for key in ink.boxes if not key.startswith('label ')}
    # Column and heading boxes share one top, one bottom and one width, so the marker moves without changing shape.
    top = min(geometry[f'column{n}'][1] for n in range(1, 5))
    bottom = max(geometry[f'column{n}'][1] + geometry[f'column{n}'][3] for n in range(1, 5))
    head_bottom = max(geometry[f'head{n}'][1] + geometry[f'head{n}'][3] for n in range(1, 5))
    span = COLLAB_W + 2 * PAD
    assert COLLAB_X[0] + span - PAD + 12 <= COLLAB_X[1], 'a column box would touch the next column'
    for n, x in enumerate(COLLAB_X, 1):
        geometry[f'column{n}'] = [x - PAD, top, span, bottom - top]
        geometry[f'head{n}'] = [x - PAD, top, span, head_bottom - top]
    for first, last in ((2, 3), (3, 4), (2, 4)):
        width = COLLAB_X[last - 1] - COLLAB_X[first - 1] + span
        geometry[f'columns{first}-{last}'] = [COLLAB_X[first - 1] - PAD, top, width, bottom - top]
        geometry[f'heads{first}-{last}'] = [COLLAB_X[first - 1] - PAD, top, width, head_bottom - top]
    GEOMETRY['card-collaboration'] = geometry
    image.save(ASSETS / 'card-collaboration.png')


TRADEOFFS = [
    ('card-tradeoffs-1', 'Pros and cons: inside your own runtime', [
        ('Agent as a function tool', 'in process · AsAIFunction()', [
            ('+', 'The simplest: no network, no protocol'),
            ('+', 'Easy to debug'),
            ('+', 'The specialist gets its own instructions and context'),
            ('–', 'No security or ownership boundary: same identity, permissions and deployment'),
            ('–', 'Other applications cannot reuse it'),
            ('–', 'The result is free text')]),
        ('Workflow', 'Lab 09 · the graph decides', [
            ('+', 'A predictable, repeatable, inspectable path'),
            ('+', 'Gates, approvals and typed messages'),
            ('+', 'Testable'),
            ('–', 'Only the planned paths exist'),
            ('–', 'More design work'),
            ('–', 'A change to the flow is a deployment, or a YAML edit')])]),
    ('card-tradeoffs-2', 'Pros and cons: across a boundary', [
        ('MCP tool', 'Labs 07 · 08 · 11 · the other side appears as a tool', [
            ('+', 'A standard protocol, and the widest caller support: many hosts speak only MCP'),
            ('+', 'A schema in, a structured result out: code can validate and sanitize'),
            ('+', 'Can ask for input mid-call (MRTR, Lab 08) and run long jobs (Tasks extension, not shown in this course)'),
            ('+', 'The owning team ships and versions it'),
            ('–', 'Tasks is an opt-in extension: caller and server must both support it'),
            ('–', "Still a tool call: the caller sees no agent identity, no skills, and not the agent's model calls or cost")]),
        ('A2A peer', 'Lab 12 · the other side appears as an agent', [
            ('+', 'Discovery at agent level: a card and skills'),
            ('+', 'Task lifecycle and multi-turn conversation are in the core protocol; streaming is a declared capability'),
            ('+', 'Any framework or vendor behind it; you delegate in natural language'),
            ('–', 'More moving parts; fewer callers support it than MCP'),
            ('–', 'A free-form reply is third-party text: data, not instructions'),
            ('–', 'Authentication and authorization are still yours to build')])]),
]


def tradeoff_cards():
    """Second card: MCP revision 2026-07-28 (MRTR in the core protocol, Tasks as an opt-in extension) and A2A 1.0."""
    for name, title, columns in TRADEOFFS:
        image, draw = card('Labs 11 · 12', title)
        ink = Ink(draw)
        draw.line((950, 262, 950, 1000), fill=RULE, width=2)
        for index, (x, (option, kicker, bullets)) in enumerate(zip((100, 1000), columns), 1):
            ink.one([f'column{index}', f'head{index}', 'heads'], x, 262, kicker, 28, DIM, limit=x + 820)
            ink.one([f'column{index}', f'head{index}', 'heads'], x, 300, option, 42, WHITE, BOLD, limit=x + 820)
            y, seen_minus, counts = 384, False, {'+': 0, '–': 0}
            for sign, text in bullets:
                if sign == '–' and not seen_minus:
                    seen_minus = True
                    y += 16
                counts[sign] += 1
                group = ('plus' if sign == '+' else 'minus') + str(index)
                keys = [f'column{index}', group, f'{group}-{counts[sign]}']
                ink.one(keys, x, y - 6, sign, 40, GOOD if sign == '+' else BAD, BOLD)
                y = ink.wrapped(keys, x + 46, y, text, 34, 770) + 18
            assert y <= (1040 if index == 1 else 968), (name, option, y)
        GEOMETRY[name] = {key: ink.rect(key) for key in ink.boxes}
        image.save(ASSETS / f'{name}.png')


def find(path, fragment):
    """The number of the one line that contains the fragment. The code may move; a quoted line must exist exactly once."""
    lines = (REPO / path).read_text(encoding='utf-8').splitlines()
    found = [number for number, line in enumerate(lines, 1) if fragment in line]
    assert len(found) == 1, f'{path}: {fragment!r} found on lines {found}; re-pick the quoted line'
    return found[0]


def source_lines(path, fragments):
    """The file's lines, after asserting that every quoted fragment is still there, once. Returns (lines, {fragment: number})."""
    lines = (REPO / path).read_text(encoding='utf-8').splitlines()
    return lines, {fragment: find(path, fragment) for fragment in fragments}


def path_card():
    """How the consult travels. The quoted names are found in the repository by text; the line references follow them."""
    client = 'Services/OperationsAgent.Api/Services/Capabilities/SecurityConsultCapability.cs'
    server = 'Services/SecurityAgent.Api/Program.cs'
    agent = 'Services/SecurityAgent.Api/Services/SecurityAssessmentAgent.cs'
    _, at = source_lines(client, ['McpClient.CreateAsync', 'ListToolsAsync', 'OperationsAgentToolNames.AssessLightingRequirement'])
    client_lines = f"{at['McpClient.CreateAsync']}-{at['OperationsAgentToolNames.AssessLightingRequirement']}"
    assert at['McpClient.CreateAsync'] < at['ListToolsAsync'] < at['OperationsAgentToolNames.AssessLightingRequirement'], at
    _, at = source_lines(server, ['AddMcpServer()', 'WithHttpTransport()', 'WithTools<SecurityMcpTools>()', 'MapMcp("/mcp")'])
    assert at['WithHttpTransport()'] == at['AddMcpServer()'] + 1 and at['WithTools<SecurityMcpTools>()'] == at['AddMcpServer()'] + 2, at
    server_lines = f"{at['AddMcpServer()']}-{at['WithTools<SecurityMcpTools>()']}, {at['MapMcp(\"/mcp\")']}"
    source_lines('Services/SecurityAgent.Api/Services/SecurityMcpTools.cs',
                 ['"assess_lighting_requirement"', 'Task<SecurityLightingAssessment>', 'assessmentAgent.AssessAsync'])
    source_lines(agent, ['Instructions = Instructions', 'CreateSessionAsync', 'RunAsync<SecurityClassification>',
                         'SecurityAssessmentSanitizer.Sanitize('])
    image, draw = card('Lab 11', 'This lab: delegation over MCP')
    ink = Ink(draw)

    def box(key, rect, outline, title, kicker):
        draw.rounded_rectangle(rect, 14, fill=(13, 17, 23, 215), outline=outline, width=3)
        ink.note(key, rect)
        ink.one(None, rect[0] + 24, rect[1] + 16, kicker, 26, GOLD, BOLD, limit=rect[2] - 10)
        ink.one(None, rect[0] + 24, rect[1] + 50, title, 36, WHITE, BOLD, limit=rect[2] - 10)

    box('client', (100, 290, 600, 560), CYAN, 'Operations Agent', 'MCP client')
    ink.one(None, 124, 400, 'McpClient.CreateAsync', 24, CODE, MONO, limit=590)
    ink.one(None, 124, 434, 'ListToolsAsync', 24, CODE, MONO, limit=590)
    ink.one(None, 124, 484, f'SecurityConsultCapability.cs:{client_lines}', 20, GREY, MONO, limit=590)
    box('server', (1010, 290, 1840, 560), GOLD, 'Security Agent service', 'MCP server')
    ink.one(None, 1034, 400, 'AddMcpServer().WithHttpTransport()', 24, CODE, MONO, limit=1830)
    ink.one(None, 1034, 434, '.WithTools<SecurityMcpTools>()   MapMcp("/mcp")', 24, CODE, MONO, limit=1830)
    ink.one(None, 1034, 484, f'SecurityAgent.Api/Program.cs:{server_lines}', 20, GREY, MONO, limit=1830)
    # The arrows stop short of the two boxes, so a highlight around either box crosses nothing.
    arrow(draw, (626, 372), (984, 372), CYAN)
    width = draw.textlength('assess_lighting_requirement', font=font(24, MONO))
    ink.one(None, 805 - width / 2, 330, 'assess_lighting_requirement', 24, WHITE, MONO)
    arrow(draw, (984, 476), (626, 476), GOLD)
    width = draw.textlength('SecurityLightingAssessment', font=font(24, MONO))
    ink.one(None, 805 - width / 2, 490, 'SecurityLightingAssessment', 24, WHITE, MONO)
    width = draw.textlength('typed, sanitized by code', font=font(24))
    ink.one(None, 805 - width / 2, 522, 'typed, sanitized by code', 24, DIM)
    ink.one('behind', 1010, 590, 'Behind the tool: a second agent, with its own instructions, context and data.', 24, GOLD)
    draw.line((100, 668, 1840, 668), fill=RULE, width=2)
    ink.one(None, 100, 690, 'Why MCP here', 34, CYAN, BOLD)
    reasons = ['The question is narrow: does this area need lighting?',
               'The answer must be a typed verdict that code can sanitize.',
               'Any MCP caller can reuse it. Many hosts can call only MCP tools.']
    y = 752
    for index, reason in enumerate(reasons, 1):
        ink.one(f'reason{index}', 100, y, f'{index}.  {reason}', 36, WHITE)
        y += 66
    ink.one('takeaway', 100, 968, 'The same mechanism as Lab 07, with an agent behind the tool.', 36, GOLD)
    geometry = {key: ink.rect(key) for key in ink.boxes}
    assert geometry['client'][0] + geometry['client'][2] <= 622 and geometry['server'][0] >= 988
    assert geometry['behind'][1] >= 560 + 12 and geometry['reason3'][1] + geometry['reason3'][3] <= 968
    GEOMETRY['card-path'] = geometry
    image.save(ASSETS / 'card-path.png')


def tool_card():
    """SecurityMcpTools.cs, quoted from the repository and found by text. Lines are 46 px apart, so one line can be
    boxed on its own. The [McpServerTool] attribute is too long for one card line: it is wrapped after
    `Destructive = false,` onto a second, unnumbered card line, so `UseStructuredContent = true` stays whole, and both
    card lines are boxed as one element."""
    path = 'Services/SecurityAgent.Api/Services/SecurityMcpTools.cs'
    lines, at = source_lines(path, ['[McpServerToolType]', 'SecurityMcpTools(SecurityAssessmentAgent assessmentAgent',
                                    'AssessLightingRequirementToolName = "assess_lighting_requirement"',
                                    '[McpServerTool(Name = AssessLightingRequirementToolName', 'UseStructuredContent = true',
                                    'Task<SecurityLightingAssessment> AssessLightingRequirementAsync',
                                    'assessmentAgent.AssessAsync(area, correlationId, cancellationToken)'])
    assert not any('AsAIFunction' in line for line in lines), 'the demo now uses the one-line export; rewrite the scene'
    kind, name = at['[McpServerToolType]'], at['AssessLightingRequirementToolName = "assess_lighting_requirement"']
    attribute = at['[McpServerTool(Name = AssessLightingRequirementToolName']
    method = at['Task<SecurityLightingAssessment> AssessLightingRequirementAsync']
    call = at['assessmentAgent.AssessAsync(area, correlationId, cancellationToken)']
    assert at['SecurityMcpTools(SecurityAssessmentAgent assessmentAgent'] == kind + 1 and at['UseStructuredContent = true'] == attribute
    assert method == attribute + 2 and '[Description(' in lines[attribute] and 'string area' in lines[method], at
    parts = [(kind, kind + 1), (name, name), (attribute, method + 2), (call, call)]
    split, flag = 'Destructive = false,', 'UseStructuredContent = true'
    assert lines[attribute - 1].count(split) == 1 and lines[attribute - 1].rstrip().endswith(flag + ')]')
    image, draw = card(f'{LAB} · Code card from the repository', 'The Security tool is written by hand')
    ink = Ink(draw)
    size, pitch, face = 26, 46, font(26, MONO)
    count = sum(last - first + 1 for first, last in parts) + len(parts) - 1 + 1     # one more card line for the wrap
    bottom = 312 + count * pitch + 20
    draw.rounded_rectangle((90, 250, 1830, bottom), 18, fill=(13, 17, 23, 225))
    ink.one(None, 112, 264, path, 24, GREY, MONO)
    y = 316
    for index, (first, last) in enumerate(parts):
        if index:
            draw.text((174, y), '...', font=face, fill=GREY)
            y += pitch
        chosen = lines[first - 1:last]
        indent = min(len(line) - len(line.lstrip()) for line in chosen if line.strip())
        for number, line in zip(range(first, last + 1), chosen):
            text = line[indent:]
            ink.one(str(number), 112, y, f'{number:>3}', size, GREY, MONO)          # the line number is part of the boxed line
            if number == attribute:
                head, tail = text.split(split)
                ink.one(str(number), 174, y, head + split, size, CODE, MONO, limit=1806)
                y += pitch
                rest = tail.strip()[:-len(flag + ')]')]
                x = 174 + draw.textlength('    ', font=face)                 # the same source line, continued
                x += ink.one(str(number), x, y, rest, size, CODE, MONO, limit=1806)
                x += ink.one(str(number), x, y, flag, size, GOLD, MONO, limit=1806)
                ink.one(str(number), x, y, ')]', size, CODE, MONO, limit=1806)
            else:
                while draw.textlength(text, font=face) > 1610:
                    text = text[:-2].rstrip() + '…'
                ink.one(str(number), 174, y, text, size, GOLD if number in (method, call) else CODE, MONO, limit=1806)
            y += pitch
    ink.one('footer', 110, bottom + 30, 'One area name in. A typed, structured result out, checked against the records.', 34, GOLD)
    assert bottom + 30 + 50 <= 1040, bottom
    geometry = {key: ink.rect(key) for key in ink.boxes}
    geometry['class'] = ink.rect(str(kind), str(kind + 1))
    # Named aliases, so teaching-edits.json does not depend on line numbers.
    geometry.update({'name': geometry[str(name)], 'attribute': geometry[str(attribute)], 'method': geometry[str(method)],
                     'area': geometry[str(method + 1)], 'call': geometry[str(call)]})
    GEOMETRY['code-tool'] = geometry
    image.save(ASSETS / 'code-tool.png')


# One row per way to publish an agent over MCP; ours last, in gold. Facts: AIAgentExtensions.AsAIFunction (a query
# string in, the agent's reply as a string out), McpServerTool.Create(AIFunction, McpServerToolCreateOptions) (hints such
# as ReadOnly, and UseStructuredContent / an output schema), agent run middleware, MCP call filters (ModelContextProtocol
# 2.4.0), SecurityMcpTools.cs and SecurityAssessmentAgent.cs (RunAsync<SecurityClassification>, Sanitize).
EXPORT_COLUMNS = [('Option', 100, 380), ('Input', 516, 290), ('Output', 842, 310), ('Checked against the records?', 1188, 300),
                  ('Good for', 1524, 316)]
EXPORT_ROWS = [
    (('One-line export', 'McpServerTool.Create( agent.AsAIFunction())'), 'One free-text question', "The agent's reply, as text",
     'No', 'A general assistant whose reply is the product'),
    (('+ MCP tool options', None), 'Same', 'Text, plus read-only hints and an output schema', 'No', 'The same, better described'),
    (('+ agent run middleware', None), 'Same; the area must be parsed from the question', 'Text that middleware can replace',
     'Yes, in middleware', 'Reusing the export while adding context and checks'),
    (('+ MCP call filter', None), 'Same', 'A rewritten result', 'Only what the protocol sees', 'Policy across many tools'),
    (('Hand-written tool (ours)', 'SecurityMcpTools.cs'), 'One area name', 'A typed, structured result',
     'Yes, against the same snapshot the agent read', 'A narrow question across a security boundary'),
]


def export_options_card():
    """The options for publishing an agent over MCP, one row each, in the style of the comparison cards."""
    image, draw = card(LAB, 'Publishing an agent over MCP: the options')
    ink = Ink(draw)
    head_bottom = max(ink.wrapped('heads', x, 262, name, 26, width, CYAN, BOLD) for name, x, width in EXPORT_COLUMNS)
    gap = 36
    y = head_bottom + gap
    for index, (option, *cells) in enumerate(EXPORT_ROWS, 1):
        ours = index == len(EXPORT_ROWS)
        color, key = (GOLD if ours else WHITE), f'row{index}'
        (label, code), (_, x, width) = option, EXPORT_COLUMNS[0]
        bottom = ink.wrapped(key, x, y, label, 27, width, color, BOLD, pitch=1.15)
        if code:
            bottom = ink.wrapped(key, x, bottom + 8, code, 22, width, color if ours else DIM, MONO, pitch=1.3)
        bottoms = [bottom] + [ink.wrapped(key, x, y, cell, 27, width, color, pitch=1.15) for cell, (_, x, width) in zip(cells, EXPORT_COLUMNS[1:])]
        y = max(bottoms) + gap
    # Rules sit halfway between the ink of neighbouring rows, so a row's box (ink + 16 px) never meets a rule.
    keys = ['heads'] + [f'row{index}' for index in range(1, len(EXPORT_ROWS) + 1)]
    for upper, lower in zip(keys, keys[1:]):
        middle = round((ink.boxes[upper][3] + ink.boxes[lower][1]) / 2)
        assert middle - ink.boxes[upper][3] >= PAD + 4 and ink.boxes[lower][1] - middle >= PAD + 4, (upper, lower)
        draw.line((100, middle, 1840, middle), fill=RULE, width=2)
    middle = round(ink.boxes[keys[-1]][3] + PAD + 8)
    draw.line((100, middle, 1840, middle), fill=RULE, width=2)
    y = middle + 22
    takeaway = ['Use the export when the reply is the product.',
                'Write the tool by hand when the boundary needs a typed, checked contract.']
    for line in takeaway:
        ink.one('takeaway', 100, y, line, 30, GOLD)
        y += 42
    assert y <= 1050, y
    geometry = {key: ink.rect(key) for key in ink.boxes}
    # Every row box spans the table width, so the marker moves down without changing shape, and never meets a neighbour's ink.
    for index in range(1, len(EXPORT_ROWS) + 1):
        _, y0, _, h = geometry[f'row{index}']
        geometry[f'row{index}'] = [100 - PAD, y0, 1740 + 2 * PAD, h]
    for index in range(1, len(EXPORT_ROWS)):
        upper, lower = geometry[f'row{index}'], geometry[f'row{index + 1}']
        assert upper[1] + upper[3] + 8 <= ink.boxes[f'row{index + 1}'][1], f'row {index} box would touch row {index + 1}'
        assert lower[1] >= ink.boxes[f'row{index}'][3] + 8, f'row {index + 1} box would touch row {index}'
    assert geometry['row1'][1] >= ink.boxes['heads'][3] + 8
    GEOMETRY['card-export-options'] = geometry
    image.save(ASSETS / 'card-export-options.png')


# ------------------------------------------------------------------ Microsoft Learn stills

CLARITY = COURSE / 'production-batch/assets/clarity'
# Rectangles in CSS pixels, measured in the page when the stills were captured (1920x1080 viewport, device scale 2).
# Code lines on Learn are 19 px apart with about 3 px between them, too close to box one line; each rectangle
# is therefore a whole block between blank lines, or a whole paragraph.
LEARN = {
    'learn-agent-function-tool': {'statement': [629, 520, 548, 150]},     # "// Create the main agent" to "tools: [...]);"
    'learn-agent-mcp-server': {'metadata': [616, 82, 690, 86],             # first paragraph
                               'create': [629, 634, 492, 36],              # "// Convert the agent" and McpServerTool.Create
                               'register': [629, 691, 656, 112]},          # "// Set up the MCP server" to .WithTools([tool]);
}


def learn_views():
    """Crops of the clean Learn stills, and where the quoted blocks land in each 1920x1080 view."""
    still = Image.open(CLARITY / 'learn-agent-function-tool.png').convert('RGB')
    assert still.size == (3840, 2160)
    crop = [324, 14, 1296, 729]                                     # CSS pixels: the article column, heading to end of code
    view = still.crop((648, 28, 648 + 2592, 28 + 1458)).resize((1920, 1080), Image.LANCZOS)
    draw = ImageDraw.Draw(view)
    text = 'Microsoft Learn · not from this repository'
    width = draw.textlength(text, font=font(28, BOLD))
    assert 1920 - width - 64 > 1230, 'the label would cover the page heading'
    draw.rectangle((1920 - width - 64, 16, 1900, 68), fill=GOLD)
    draw.text((1920 - width - 42, 23), text, font=font(28, BOLD), fill='#1b1b1b')
    view.save(ASSETS / 'learn-function-tool-labelled.png')

    def placed(rect, crop):
        scale = 1920 / crop[2]
        return [round((rect[0] - crop[0]) * scale) - PAD, round((rect[1] - crop[1]) * scale) - PAD,
                round(rect[2] * scale) + 2 * PAD, round(rect[3] * scale) + 2 * PAD]

    GEOMETRY['learn-function-tool-labelled'] = {key: placed(rect, crop) for key, rect in LEARN['learn-agent-function-tool'].items()}
    # Two views of the MCP page, cut by the renderer: `crop` values for shots.json are device pixels.
    views = {'overview': [324, 14, 1296, 729], 'code': [408, 240, 1104, 621]}
    GEOMETRY['learn-agent-mcp-server'] = {
        name: {'crop': [round(v * 2) for v in crop], **{key: placed(rect, crop) for key, rect in LEARN['learn-agent-mcp-server'].items()}}
        for name, crop in views.items()}


if __name__ == '__main__':
    plan_card()
    hub_card()
    choices_card()
    collaboration_card()
    tradeoff_cards()
    path_card()
    tool_card()
    export_options_card()
    learn_views()
    (ASSETS / 'card-geometry.json').write_text(json.dumps(GEOMETRY, indent=1), encoding='utf-8')
    print('Lab 11 cards written')
