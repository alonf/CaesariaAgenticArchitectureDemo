"""Set the `seconds` of every phrase marker that names an `until` phrase in teaching-edits.json.

A marker is drawn from 0.3 s after its phrase is spoken for `seconds`. With `until`, it ends 0.15 s before the `until`
phrase starts (0.3 s audio lead included). Timings come from assets/<scene>-words.json when it belongs to the current
narration (its voice stamp matches); otherwise they are estimated at 0.364 s per word (the measured rate of this
voice in Lab 14) and the script says so. Run it again after voicing.
Run: python retime_markers.py unit-13-hosting   (any unit folder; scene ids follow its number)
"""
import hashlib
import json
import os
import re
import sys
from pathlib import Path

UNIT = (Path(__file__).resolve().parent / sys.argv[1]).resolve()
sys.path.insert(0, str(UNIT.parent))
PREFIX = 'lab' + UNIT.name.split('-')[1]
os.environ['COURSE_UNIT'] = str(UNIT)
import course_pipeline as cp  # noqa: E402

raw = (UNIT / 'teaching-edits.json').read_text(encoding='utf-8')
INDENT = 1 if raw.startswith('{' + chr(10) + ' "') else 2   # keep the file's own layout
edits = json.loads(raw)
script = (UNIT / 'shooting-script.md').read_text(encoding='utf-8')
narration = {}
for index, section in enumerate(re.split(r'^## ', script, flags=re.M)[1:], 1):
    narration[f'{PREFIX}-{index:02}'] = ' '.join(section.split('**Narration:**', 1)[1].split())
for old, change in (edits.get('revisions') or {}).items():
    if 'narration' in change:
        narration[old] = ' '.join(change['narration'].split())
    if 'id' in change:
        narration[change['id'] + '#'] = narration.pop(old)
narration = {key.rstrip('#'): value for key, value in narration.items()}
for insert in edits['inserts']:
    narration[insert['id']] = insert['narration']


def timings(scene):
    words_path = UNIT / 'assets' / f'{scene}-words.json'
    stamp = UNIT / 'assets' / f'{scene}-voice.sha256'
    if words_path.exists() and stamp.exists() and stamp.read_text() == cp.voice_digest(narration[scene]):
        return cp.tokens(json.loads(words_path.read_text(encoding='utf-8'))), True
    estimated, clock = [], 0.0
    for word in narration[scene].split():
        for token in re.findall('[a-z0-9]+', word.lower()):
            estimated.append((token, clock))
        clock += 0.364 + (0.25 if word[-1] in '.:;?' else 0.1 if word[-1] == ',' else 0)
    return estimated, False


for scene, markers in edits['phrase_markers'].items():
    spoken, real = None, None
    for marker in markers:
        if 'until' not in marker:
            continue
        if spoken is None:
            spoken, real = timings(scene)
        start, end = cp.find_phrase(spoken, marker['phrase']), cp.find_phrase(spoken, marker['until'])
        assert start is not None and end is not None and end > start, (scene, marker)
        marker['seconds'] = round(max(0.8, end - start - 0.15), 2)
    if spoken is not None:
        print(f"{scene}: {'voiced timings' if real else 'ESTIMATED timings (not voiced yet)'}")
(UNIT / 'teaching-edits.json').write_text(json.dumps(edits, indent=INDENT, ensure_ascii=False) + chr(10), encoding='utf-8')
