"""Zoomed stills and the Energy Hub card for Lab 15 take v3 (2 Dec 2026).

Take v3 (production-batch/assets/windows-15-durable-v3.mp4, stills in production-batch/assets/durable-v3-stills,
both git-ignored) records the durable rehearsal after beat 15 became a real Director beat: chip 15 opens
"Prepare: Durable recovery", and its confirmation runs the preparation. Crops and boxes are in still pixels
(3840x2160). The Energy Hub card typesets the real JSON the take read from /api/energy/assets/L-417; headless
Chromium shows it as one line, so it is pretty-printed here, values unchanged.
Run: python build-take3.py
"""
import importlib.util
import json
import sys
from pathlib import Path

UNIT = Path(__file__).resolve().parent
COURSE = UNIT.parent
_spec = importlib.util.spec_from_file_location('live_cards', COURSE / 'unit-13-hosting/live_cards.py')
lc = importlib.util.module_from_spec(_spec)
sys.modules['live_cards'] = lc
_spec.loader.exec_module(lc)

STILLS = COURSE / 'production-batch/assets/durable-v3-stills'
ASSETS = UNIT / 'assets'


def still(name, crop, out, boxes=(), label=None):
    lc.zoom(STILLS / f'take15-{name}.png', crop, ASSETS / out, boxes, label)


if not STILLS.exists():
    raise SystemExit(f'Missing {STILLS}: the take stills are local only.')

# Director: beat 15 previewed, confirmed, lit. Boxes measured on gridded crops of the stills.
still('dialog', (2400, 1350, 1440, 810), 'z3-dialog.png', [(2550, 1735, 1080, 160)])
still('dialog', (2400, 1350, 1440, 810), 'z3-dialog-arranged.png', [(2550, 1895, 1270, 110)])
still('ready', (560, 760, 1600, 900), 'z3-chip-lit.png', [(1615, 1035, 335, 90)])
still('now-playing', (560, 700, 1600, 900), 'z3-now-playing.png', [(630, 1043, 910, 72)])
still('panel-ready', (480, 560, 1600, 900), 'z3-panel-ready.png', [(628, 1050, 1370, 125)])
still('crash-after', (480, 640, 1600, 900), 'z3-crash-after.png', [(628, 1118, 1430, 125)])
# Command Center: the request, the real review, the continuation, the outcome.
still('cc-walkthrough', (2400, 580, 1440, 810), 'z3-cc-walkthrough.png', [(3150, 662, 680, 718)])
still('review-scroll00', (2688, 900, 1152, 648), 'z3-review-reply.png', [(3165, 1222, 660, 200)])
still('review-scroll01', (2688, 1480, 1152, 648), 'z3-review-status.png', [(3165, 1895, 670, 215)])
still('review-scroll01', (2688, 330, 1152, 648), 'z3-review-card.png', [(3165, 390, 640, 185)])
still('review-top', (1150, 400, 2688, 1512), 'z3-lamp-on.png', [(1185, 955, 450, 150)])
still('continue-scroll00', (2688, 250, 1152, 648), 'z3-continue-status.png', [(3165, 430, 640, 380)])
still('continue-scroll00', (2688, 960, 1152, 648), 'z3-continue-unchanged.png', [(3165, 1060, 640, 290)])
still('outcome-scroll00', (2688, 1180, 1152, 648), 'z3-timeline.png', [(3160, 1230, 640, 580)])
still('outcome-scroll01', (2688, 330, 1152, 648), 'z3-outcome.png', [(3165, 648, 600, 60)])
still('outcome-scroll01', (2688, 330, 1152, 648), 'z3-hub-evidence.png', [(3165, 700, 660, 90)])

# The independent Energy Hub read, pretty-printed.
hub = json.loads((STILLS / 'hub.json').read_text(encoding='utf-8'))
text = 'GET /api/energy/assets/L-417   (Energy Hub, read directly after the approval)\n' + json.dumps(hub, indent=2)
lc.text_card('15', 'Real output · 2 Dec 2026 · the Energy Hub endpoint, pretty-printed', text, ASSETS / 'card3-hub-json.png',
             highlight=[r'"reportedIsOn"', r'"manualOverride"', r'"status": "Succeeded"', r'"correlationId"', r'"stateRevision"'],
             wrap=110)
print('Lab 15 take v3 stills and card built')
