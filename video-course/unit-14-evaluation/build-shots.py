"""Writes shots.json and teaching-edits.json for the 1 Dec 2026 rebuild of Lab 14 (see revision-notes.md).

Scene order: overview -> why -> options -> how to start -> Demo 1 ASSERT (lab14-02, lab14-04, lab14-05) -> Demo 2
Foundry (definition, Toolkit run, portal) -> ASSERT or Foundry -> optimize -> conclusions -> exercise (lab14-06).

Scene ids. build_course_lab.py numbers the scenes of shooting-script.md by position. The old scene 03 (the
ASSERT ERROR run) was removed from shooting-script.md, so the remaining scenes are positions 01, 02, 03, 04, 05; the
`revisions` below give positions 03, 04 and 05 back their old ids lab14-04, lab14-05 and lab14-06, so their audio,
word timings and shots keep their names. Inserts are matched against the positional id: "before": "lab14-02" is the
ASSERT scene, "before": "lab14-05" is the exercise scene (renamed lab14-06).

Card rectangles come from assets/card-geometry.json (build-cards.py). Rectangles on video frames were fitted on frames
rendered exactly as the renderer renders them (masks, crop, scale), with the box line at least 8 px from the text it
marks and clear of every neighbouring glyph. `until` names the phrase where a marker should end; retime-markers.py
turns it into `seconds` from the voiced word timings (before voicing, from an estimate of 0.364 s per word).
Run: python unit-14-evaluation/build-shots.py, then python unit-14-evaluation/retime-markers.py
"""
import json
from pathlib import Path

UNIT = Path(__file__).resolve().parent
G = json.loads((UNIT / 'assets/card-geometry.json').read_text(encoding='utf-8'))
EVAL = '../production-batch/assets/windows-14-evaluation.mp4'
TERMINAL = '../production-batch/assets/windows-14-terminal-run-v2-framed.mp4'
VSCODE = '../production-batch/assets/lab14-foundry-vscode.mp4'
PORTAL = '../production-batch/assets/lab14-foundry-portal.mp4'


def still(name, anchor=None, seconds=1):
    shot = {'source': f'assets/{name}.png', 'seconds': seconds}
    if anchor:
        shot['narration_anchor'] = anchor
    return shot


def video(source, start, seconds, anchor=None, crop=None):
    shot = {'source': source, 'start': start, 'seconds': seconds}
    if crop:
        shot['crop'] = crop
    if anchor:
        shot['narration_anchor'] = anchor
    return shot


def mark(phrase, rect, until=None, seconds=None):
    marker = {'phrase': phrase, 'rect': list(rect)}
    if until:
        marker['until'] = until
    marker['seconds'] = seconds if seconds is not None else 3
    return marker


def union(*rects):
    x0 = min(r[0] for r in rects); y0 = min(r[1] for r in rects)
    x1 = max(r[0] + r[2] for r in rects); y1 = max(r[1] + r[3] for r in rects)
    return [x0, y0, x1 - x0, y1 - y0]


def staged(card, pairs):
    """[(step, anchor)] -> still shots of <card>-<step>.png; the first has no anchor."""
    return [still(f'{card}-{step}', anchor) for step, anchor in pairs]


# ------------------------------------------------------------------ narration of the inserted scenes

WHY = ("Why evaluate? An agent is more than its code. Its behavior comes from the model, the instructions, the tools and "
       "their descriptions, the framework, and the data it reads. Any of them can change without a single line of our code "
       "changing: a model version is retired, someone improves a prompt, a tool gets a new description, a package is "
       "upgraded. Unit tests still pass, because they test the code. They cannot tell us whether the agent still asks for "
       "the right operation, with the right evidence. Evaluation can. It is a regression test for behavior, and it gives "
       "three things. Protection: a change that breaks behavior shows up before users see it. Speed: a new model can be "
       "checked in hours, instead of weeks of manual testing. And direction: improvement becomes a number you can "
       "compare, not an impression.")
OPTIONS = ("What are the options? Every evaluation needs a grader: something that looks at each answer and decides pass or "
           "fail. There are three kinds. Code checks are deterministic: was the state-read tool called, was no device write "
           "requested. They are fast and exact, so use them wherever a requirement can be checked by code. A model judge "
           "scores what code cannot, such as whether an answer cites its evidence, or states its uncertainty. It is flexible, "
           "but it is a model too, so its verdicts must be checked against people. And human review is the reference that "
           "both are calibrated against. Now the tools, each with its documentation. In C sharp, Agent Framework evaluation "
           "builds on Microsoft Extensions A I Evaluation, and runs inside xUnit or MSTest. ASSERT is an open-source "
           "framework that turns written requirements into checks and judge scores. Foundry evaluations run in the cloud "
           "against a Foundry or hosted agent, with built-in agent evaluators, rubrics generated from the agent itself, and "
           "continuous evaluation of production traffic. The Foundry Toolkit for VS Code authors and runs them from the "
           "editor, on Windows or on a Mac. This lab demonstrates ASSERT and Foundry.")
HOW = ("How do you start? Not with a framework, and not with a blank page either. Start from real conversations and "
       "failures, and write down what went wrong. Then let the tools help: Foundry can generate questions and a rubric from "
       "a description of your agent, and ASSERT can expand a written requirement into candidate cases. Review what they "
       "generate, and keep only what is right. Together, aim for twenty to fifty tasks, each clear enough that two experts "
       "would agree on pass or fail. Include what the agent must do, and what it must never do. Check by code first, and "
       "add a judge only for what code cannot see. Run each case more than once, because the model is not deterministic. "
       "Keep a baseline, and some cases you never tune against. Then put it in the pipeline, and fail the build on a real "
       "drop, not on one noisy score. And whatever the numbers say, read the transcripts.")
FOUNDRY_DEF = ("Second demo: the same idea in Foundry, for the hosted agent. This is VS Code on a Mac, with the Foundry "
               "Toolkit. The evaluation is three files in the repository. eval dot yaml names the target, the hosted "
               "Caesarea operations agent; the dataset; the evaluator; and the judge model, G P T five point five. The "
               "evaluator is a rubric. Each dimension is one requirement in plain language, with a weight. Authoritative "
               "state grounding weighs nine: any claim about a light must come from the live-state tool. Evidence must be "
               "cited. Weak searches must be retried. Actions go through the governed tool. Microsoft three six five stays "
               "read-only. The dataset is fifteen operator questions, generated from a description of what the agent must "
               "do, each written to probe these requirements. And this is that description.")
FOUNDRY_RUN = ("In the Foundry Toolkit, open Evaluations, then the run. Every row is one question sent to the hosted agent, "
               "version thirteen, with its conversation recorded. Open the first row and scroll to the "
               "bottom: the judge's verdict, passed, with a score of zero point seven five.")
FOUNDRY_PORTAL = ("The portal shows the same evaluation. Two buttons matter most: Add run, and Compare runs. That is the "
                  "regression loop: change the model, the prompt, or a tool, run the same dataset again, and compare. Open "
                  "the run. Each row has a score and a pass. Open one that passed at zero point six six, and read why. The "
                  "judge scores every dimension separately, and explains it. Evidence citation scored three: the agent did "
                  "not cite concrete evidence identifiers. Retry scored three: it retried, but did not broaden the search "
                  "enough. The Microsoft three six five boundary scored four: the agent only searched, and changed nothing. Cross-domain handling does "
                  "not apply to this question, and the judge says so instead of guessing. That is what makes a rubric "
                  "useful: a pass that still tells you what to improve.")
COMPARE = ("So which one? Both. ASSERT runs locally against our own composition. It records the Hub state before and after "
           "every question, so it can show that nothing was changed, and its requirements are written and reviewed by us. "
           "Foundry evaluation runs in the cloud against the deployed agent. It can generate the dataset and the rubric for "
           "you, which you should review before you trust them. It keeps runs to compare, and the same evaluators can watch production traffic. Use ASSERT, or Agent "
           "Framework evaluation in your tests, as the gate for your own rules. Use Foundry for the deployed agent, across "
           "versions, and in production.")
OPTIMIZE = ("Evaluation also makes optimization possible: you cannot improve what you do not measure. Foundry's agent "
            "optimizer starts from an evaluation like this one. It scores the current agent, generates candidates, such as "
            "new instructions, better tool descriptions, or a different model, scores each candidate on the same dataset, "
            "and ranks them with their cost. A person chooses, and promotes. Three rules keep it honest. Keep some cases the "
            "optimizer never sees, or it will tune itself to the test. Run it against isolated resources, because "
            "optimization runs call the agent's tools. And never let it change what code enforces: the Hub's rules and the "
            "approvals stay in code.")
CONCLUSIONS = ("To conclude. Tests prove that the code works; evaluation shows that the agent behaves. Write the requirements "
               "first, check by code wherever you can, and use a judge for the rest. Keep a baseline, and run the same cases "
               "after every change of model, prompt, or tool. And treat a score as evidence to read, not a verdict to trust.")

# ------------------------------------------------------------------ rectangles fitted on rendered video frames

CASES_ZOOM = [346, 436, 1392, 783]           # cases.json lines 5-21 at 2.4x the scene's first view
LAUNCH_PARAMS = [287, 707, 1653, 930]        # Invoke-AssertDemo.ps1 lines 13-30
LAUNCH_DESC = [287, 280, 1933, 1087]         # Invoke-AssertDemo.ps1 lines 2-24
EVAL_YAML = [360, 88, 640, 360]              # eval.yaml, 3x
RUBRIC_A = [356, 92, 600, 338]               # rubric_dimensions.json lines 1-19, 3.2x
RUBRIC_B = [356, 520, 600, 338]              # rubric_dimensions.json lines 23-43, 3.2x; the pointer (x 1083) is outside
RUBRIC_WIDE = [356, 90, 1544, 868]           # all eight dimensions
EDITOR = [340, 66, 1440, 810]                # dataset and instructions, breadcrumb (repository-relative) included
TABLE = [355, 92, 1510, 849]                 # result.json table, below the breadcrumb (masked, and cropped away)
PORTAL_LIST = [240, 135, 1680, 945]          # Evaluations list, below the tab strip, subscription name and avatar
TERMINAL_END = [0, 458, 1560, 878]           # 16:9 below the command line: results and the artifact folder (path ends cut)
R = {
    'cs-req': [40, 105, 1192, 74], 'cs-change': [40, 173, 629, 72], 'fo-req': [40, 766, 1861, 74],
    'arm': [104, 440, 1636, 67], 'arm-case': [104, 440, 1636, 123], 'dedicated': [83, 180, 1812, 107],
    'yaml-agent': [253, 115, 563, 109], 'yaml-dataset': [253, 277, 1063, 170], 'yaml-evaluator': [256, 493, 1645, 170],
    'yaml-judge': [252, 708, 435, 64],
    'grounding': [282, 108, 897, 69], 'weight9': [282, 223, 280, 70], 'evidence': [282, 395, 943, 68],
    'retry': [282, 683, 874, 69], 'governed': [282, 178, 805, 70], 'm365': [282, 465, 759, 70],
    'versions': [607, 262, 40, 486], 'conversations': [861, 262, 236, 486], 'queries': [1624, 262, 236, 486],
}

# ------------------------------------------------------------------ shots

shots = {
    'lab14-01': [still('title', seconds=5)] + staged('card-overview', [
        (0, 'This lab asks two questions'), (1, 'First, why evaluation matters'), (2, 'Then the options'),
        (3, 'and how to start'), (4, 'ASSERT, running locally'), (5, 'and a Foundry evaluation'),
        (6, 'We finish with optimization'), (7, 'and with what to take away')]),
    'lab14-02': [
        video(EVAL, 40, 2, crop=[180, 192, 3340, 1879]),
        video(EVAL, 41, 1, 'Current state requires', CASES_ZOOM),
        video(EVAL, 281, 1, 'We run them against two real compositions', LAUNCH_PARAMS),
        video(EVAL, 281, 1, 'Always run it on a dedicated instance', LAUNCH_DESC),
        video(TERMINAL, 178.0, 6.0, 'Pass, pass, fail, pass', TERMINAL_END),
    ],
    # lab14-04 and lab14-05: unchanged shots of the complete-run report and target.py.
    'lab14-04': None,
    'lab14-05': None,
    'lab14-06': [still('exercise', seconds=5), still('questions', 'Then investigate three questions', 5)],
}
old = json.loads((UNIT / 'shots.json').read_text(encoding='utf-8'))
for scene in ('lab14-04', 'lab14-05'):
    shots[scene] = old[scene]

inserts = [
    {'before': 'lab14-02', 'id': 'lab14-why', 'title': 'Why evaluate?',
     'actions': 'Card: what changes under an agent (five sources revealed one at a time), the unit-test / evaluation '
                'footer, then the three outcomes.',
     'narration': WHY,
     'shots': staged('card-why', [(0, None), (1, 'comes from the model'), (2, 'the instructions'),
                                  (3, 'the tools and their descriptions'), (4, 'the framework'), (5, 'and the data it reads'),
                                  (6, 'Unit tests still pass'), (7, 'and it gives three things'), (8, 'Protection'),
                                  (9, 'Speed'), (10, 'And direction')])},
    {'before': 'lab14-02', 'id': 'lab14-options', 'title': 'The options',
     'actions': 'Card: graders (code checks, model judge, human review); then the documentation page of each tool as it '
                'is named (Agent Framework evaluation, Microsoft.Extensions.AI.Evaluation, ASSERT, Foundry evaluations, '
                'Foundry Toolkit for VS Code; public pages captured 1 Dec 2026); the tools card as the summary at the end.',
     'narration': OPTIONS,
     'shots': staged('card-graders', [(0, None), (1, 'Code checks are deterministic'), (2, 'A model judge scores'),
                                      (3, 'And human review is')])
              + [still('doc-af-view', 'Now the tools'), still('doc-meai-view', 'and runs inside xUnit'),
                 still('doc-assert-view', 'ASSERT is an open-source'),
                 still('doc-foundry-view', 'Foundry evaluations run in the cloud'),
                 still('doc-vscode-view', 'The Foundry Toolkit for VS Code'),
                 still('card-tools-4', 'This lab demonstrates')]},
    {'before': 'lab14-02', 'id': 'lab14-how', 'title': 'How to start',
     'actions': 'Checklist card, one item per sentence; the Foundry and ASSERT documentation pages for generated scenarios.',
     'narration': HOW,
     'shots': staged('card-how', [(0, None), (1, 'Start from real conversations'), (2, 'Then let the tools help')])
              + [still('doc-foundry-view', 'Foundry can generate questions'),
                 still('doc-assert-view', 'and ASSERT can expand')]
              + staged('card-how', [(2, 'Review what they generate'), (3, 'Together, aim for twenty'),
                                    (4, 'Include what the agent must do'), (5, 'Check by code first'),
                                    (6, 'Run each case more than once'), (7, 'Keep a baseline'),
                                    (8, 'Then put it in the pipeline')])},
    {'before': 'lab14-05', 'id': 'lab14-foundry-def', 'title': 'Demo 2: a Foundry evaluation, defined in three files',
     'actions': 'VS Code on a Mac (Foundry Toolkit): eval.yaml, the rubric (all eight dimensions, then zooms on the '
                'narrated ones), the generated dataset, the description it was generated from.',
     'narration': FOUNDRY_DEF,
     'shots': [video(VSCODE, 4.6, 9.0),
               video(VSCODE, 18, 1, 'eval dot yaml names the target', EVAL_YAML),
               video(VSCODE, 57, 1, 'The evaluator is a rubric', RUBRIC_WIDE),
               video(VSCODE, 57, 1, 'Authoritative state grounding weighs nine', RUBRIC_A),
               video(VSCODE, 57, 1, 'Actions go through the governed tool', RUBRIC_B),
               video(VSCODE, 110, 1, 'The dataset is fifteen operator questions', EDITOR),
               video(VSCODE, 152, 1, 'And this is that description', EDITOR)]},
    {'before': 'lab14-05', 'id': 'lab14-foundry-run', 'title': 'Demo 2: the run in the Foundry Toolkit',
     'actions': 'Foundry Toolkit: Evaluations, the run, the result.json table (below the breadcrumb), then a card with the '
                "two verdict rows of Row 1 (Passed 1/1, Pass: 0.75); Row 1's reason text is never shown.",
     'narration': FOUNDRY_RUN,
     'shots': [video(VSCODE, 174.5, 4.5),
               video(VSCODE, 242, 1, 'Every row is one question', TABLE),
               still('foundry-toolkit-verdict', 'Open the first row')]},
    {'before': 'lab14-05', 'id': 'lab14-foundry-portal', 'title': 'Demo 2: the portal, compare runs, read the rubric',
     'actions': 'Foundry portal: Evaluations list; header of the evaluation page (Add run, Compare runs); rows 0-7 of the '
                'run; row Index_7 (0.66): score and five dimension rows.',
     'narration': FOUNDRY_PORTAL,
     'shots': [video(PORTAL, 1.0, 8.0, crop=PORTAL_LIST),
               still('foundry-portal-buttons', 'Two buttons matter most'),
               still('foundry-portal-rows', 'Open the run'),
               still('foundry-row6-a', 'and read why'),
               still('foundry-row6-b', 'The Microsoft three six five boundary'),
               still('foundry-row6-a', 'That is what makes a rubric useful')]},
    {'before': 'lab14-05', 'id': 'lab14-compare', 'title': 'ASSERT or Foundry evaluation?',
     'actions': 'Comparison card, cells marked as they are read.',
     'narration': COMPARE,
     'shots': [still('card-compare')]},
    {'before': 'lab14-05', 'id': 'lab14-optimize', 'title': 'Then optimize',
     'actions': 'The optimization loop, one step at a time, then the three rules.',
     'narration': OPTIMIZE,
     'shots': staged('card-optimize', [(0, None), (1, 'It scores the current agent'), (2, 'generates candidates'),
                                       (3, 'scores each candidate'), (4, 'and ranks them'), (5, 'A person chooses'),
                                       (6, 'Three rules keep it honest'), (7, 'Keep some cases'),
                                       (8, 'Run it against isolated resources'), (9, 'And never let it change')])},
    {'before': 'lab14-05', 'id': 'lab14-conclusions', 'title': 'Conclusions',
     'actions': 'Four conclusions, one at a time.',
     'narration': CONCLUSIONS,
     'shots': staged('card-conclusions', [(0, None), (1, 'Tests prove'), (2, 'Write the requirements first'),
                                          (3, 'Keep a baseline'), (4, 'And treat a score')])},
]

gw, gt, gc, gh, go = G['card-why'], G['card-tools'], G['card-compare'], G['card-how'], G['card-overview']
markers = {
    'lab14-01': [mark('how do we know it behaves correctly today', go['question'], 'First, why evaluation matters')],
    'lab14-why': [
        mark('a model version is retired', gw['source1'], 'someone improves a prompt'),
        mark('someone improves a prompt', gw['source2'], 'a tool gets a new description'),
        mark('a tool gets a new description', gw['source3'], 'a package is upgraded'),
        mark('a package is upgraded', gw['source4'], 'Unit tests still pass'),
        mark('Unit tests still pass', gw['footer-tests'], 'Evaluation can'),
        mark('Evaluation can', gw['footer-eval'], 'and it gives three things'),
        mark('Protection', gw['outcome1'], 'Speed'),
        mark('Speed', gw['outcome2'], 'And direction'),
        mark('And direction', gw['outcome3'], None, 5)],
    'lab14-options': [
        mark('In C sharp, Agent Framework evaluation', G['doc-af-view']['intro'], 'builds on Microsoft Extensions'),
        mark('builds on Microsoft Extensions', G['doc-af-view']['dotnet'], 'and runs inside xUnit'),
        mark('and runs inside xUnit', G['doc-meai-view']['tests'], 'ASSERT is an open-source'),
        mark('ASSERT is an open-source', G['doc-assert-view']['title'], 'turns written requirements'),
        mark('turns written requirements', G['doc-assert-view']['generates'], 'Foundry evaluations run in the cloud'),
        mark('Foundry evaluations run in the cloud', G['doc-foundry-view']['title'], 'with built-in agent evaluators'),
        mark('rubrics generated from the agent itself', G['doc-foundry-view']['rubric'], 'and continuous evaluation'),
        mark('and continuous evaluation', G['doc-foundry-view']['continuous'], 'The Foundry Toolkit for VS Code'),
        mark('The Foundry Toolkit for VS Code', G['doc-vscode-view']['title'], 'authors and runs them'),
        mark('authors and runs them', G['doc-vscode-view']['toolkit'], 'This lab demonstrates'),
        mark('This lab demonstrates ASSERT and Foundry', union(gt['lab2'], gt['lab3'], gt['lab4']), None, 3)],
    'lab14-how': [
        mark('Foundry can generate questions', G['doc-foundry-view']['rubric'], 'and ASSERT can expand'),
        mark('and ASSERT can expand', G['doc-assert-view']['generates'], 'Review what they generate'),
        mark('whatever the numbers say', gh['item8'], None, 3)],
    'lab14-02': [
        mark('Current state requires', R['cs-req'], 'and forbids a change'),
        mark('and forbids a change', R['cs-change'], 'Forgotten override also requires'),
        mark('Forgotten override also requires', R['fo-req'], 'We run them against'),
        mark('two real compositions', R['arm'], 'Same questions'),
        mark('The PowerShell launcher selects', R['arm-case'], 'Always run it'),
        mark('because the harness resets fixtures', R['dedicated'], 'This run covered')],
    'lab14-foundry-def': [
        mark('names the target', R['yaml-agent'], 'the dataset'),
        mark('the dataset', R['yaml-dataset'], 'the evaluator'),
        mark('the evaluator', R['yaml-evaluator'], 'and the judge model'),
        mark('and the judge model', R['yaml-judge'], 'The evaluator is a rubric'),
        mark('Authoritative state grounding', R['grounding'], 'weighs nine'),
        mark('weighs nine', R['weight9'], 'Evidence must be cited'),
        mark('Evidence must be cited', R['evidence'], 'Weak searches'),
        mark('Weak searches must be retried', R['retry'], 'Actions go through'),
        mark('Actions go through the governed tool', R['governed'], 'Microsoft three six five stays'),
        mark('Microsoft three six five stays read-only', R['m365'], 'The dataset is fifteen')],
    'lab14-foundry-run': [
        mark('Every row is one question', R['queries'], 'version thirteen'),
        mark('version thirteen', R['versions'], 'with its conversation recorded'),
        mark('with its conversation recorded', R['conversations'], 'Open the first row'),
        mark('passed, with a score', G['foundry-toolkit-verdict']['passed'], 'with a score of'),
        mark('with a score of', G['foundry-toolkit-verdict']['score'], None, 4)],
    'lab14-foundry-portal': [
        mark('Add run', G['foundry-portal-buttons']['add-run'], 'and Compare runs'),
        mark('and Compare runs', G['foundry-portal-buttons']['compare-runs'], 'That is the regression loop'),
        mark('run the same dataset again', G['foundry-portal-buttons']['add-run'], 'and compare. Open'),
        mark('and compare. Open', G['foundry-portal-buttons']['compare-runs'], 'Open the run', 1.5),
        mark('Each row has a score', G['foundry-portal-rows']['scores'], 'Open one that passed'),
        mark('Open one that passed', G['foundry-portal-rows']['row6'], 'and read why'),
        mark('and read why', G['foundry-row6-a']['score'], 'The judge scores every dimension'),
        mark('The judge scores every dimension', G['foundry-row6-a']['table'], 'Evidence citation scored'),
        mark('Evidence citation scored three', G['foundry-row6-a']['evidence'], 'Retry scored three'),
        mark('Retry scored three', G['foundry-row6-a']['retry'], 'The Microsoft three six five boundary'),
        mark('The Microsoft three six five boundary', G['foundry-row6-b']['m365'], 'Cross-domain handling'),
        mark('Cross-domain handling does not apply', G['foundry-row6-b']['cross-domain'], 'That is what makes'),
        mark('That is what makes a rubric useful', G['foundry-row6-a']['score'], None, 5)],
    'lab14-compare': [
        mark('Both', gc['footer'], 'ASSERT runs locally'),
        mark('ASSERT runs locally', union(gc['runs-where a'], gc['target a']), 'It records the Hub state'),
        mark('It records the Hub state', gc['evidence a'], 'and its requirements are written'),
        mark('and its requirements are written', gc['requirements a'], 'Foundry evaluation runs in the cloud'),
        mark('Foundry evaluation runs in the cloud', union(gc['runs-where f'], gc['target f']), 'It can generate the dataset'),
        mark('It can generate the dataset and the rubric', gc['requirements f'], 'It keeps runs to compare'),
        mark('keeps runs to compare', gc['output f'], 'and the same evaluators'),
        mark('and the same evaluators can watch', gc['best-for f'], 'Use ASSERT, or Agent'),
        mark('Use ASSERT, or Agent', gc['best-for a'], 'Use Foundry for the deployed'),
        mark('Use Foundry for the deployed', gc['best-for f'], None, 5)],
    'lab14-05': json.loads((UNIT / 'teaching-edits.json').read_text(encoding='utf-8'))['phrase_markers']['lab14-05'],
}

edits = {
    'inserts': inserts,
    'revisions': {'lab14-03': {'id': 'lab14-04'}, 'lab14-04': {'id': 'lab14-05'}, 'lab14-05': {'id': 'lab14-06'}},
    'shots': {},
    'phrase_markers': markers,
}
(UNIT / 'shots.json').write_text(json.dumps(shots, indent=1), encoding='utf-8')
(UNIT / 'teaching-edits.json').write_text(json.dumps(edits, indent=1), encoding='utf-8')
print('shots.json and teaching-edits.json written')
