"""Dry run of the pause-label rule: list every held shot whose label leaves bottom-right. No rendering, no writes.
Usage (from video-course): python -X utf8 production-batch/pause_label_dry_run.py <unit folder>   (one unit per process)"""
import json, math, os, sys
from pathlib import Path
unit = Path(sys.argv[1]).name
sys.path.insert(0, '.')
if unit == 'unit-00-agentic-csharp':
    import build_agentic_csharp as b
elif unit == 'unit-01-deterministic-foundation':
    import build_lab01 as b
else:
    os.environ['COURSE_UNIT'] = unit
    import build_course_lab as b
import teaching_clarity as tc, render_privacy
r = b.r
position, out = 0.0, []
def fmt(t): return f"{int(t // 60)}:{t % 60:04.1f}"
if unit != 'unit-00-agentic-csharp':
    manifest = tc.manifest(b.UNIT, json.loads((b.UNIT / 'shots.json').read_text(encoding='utf-8')))
for scene in r.SCENES:
    audio = r.ASSETS / (scene['id'] + '.mp3')
    length = math.ceil((r.duration(audio) + 1.2) * 15) / 15
    if unit == 'unit-00-agentic-csharp':
        shots = b.SHOTS.get(scene['title'])
        if shots:
            anchors = tc.edits(b.UNIT).get('motion_anchors', {}).get(scene['id']) or [None] * len(shots)
            timing = []
            for shot, anchor in zip(shots, anchors, strict=True):
                item = dict(seconds=shot[2], hold=shot[4] if len(shot) > 4 else 0, still=b.is_still(shot[0]))
                if anchor: item['narration_anchor'] = anchor
                timing.append(item)
            timing = tc.timed_shots(b.UNIT, scene, timing)
            shots = [[shot[0], shot[1], t['seconds'], shot[3], t.get('hold', 0)] for shot, t in zip(shots, timing)]
            highlights = b.resolve_highlights(scene) + tc.phrase_markers(b.UNIT, scene)
            generic = [dict(seconds=x[2], hold=x[4], label=bool(x[4]) and not b.is_still(x[0]), source=x[0]) for x in shots]
            tail = not b.is_still(shots[-1][0])
        else:
            generic = []
    else:
        shots = tc.timed_shots(b.UNIT, scene, render_privacy.split_shots(b.UNIT, manifest[scene['id']]))
        highlights = tc.absolute_highlights(b.UNIT, scene, manifest.get('highlights', {}).get(scene['id'], [])) + tc.phrase_markers(b.UNIT, scene)
        generic = [dict(shot, label=bool(shot.get('hold', 0))) for shot in shots]
        tail = Path(shots[-1]['source']).suffix.lower() not in ['.png', '.jpg']
    if generic:
        label_at, tail_at, moved = tc.pause_labels(generic, highlights, length, tail, override=tc.edits(b.UNIT).get('pause_label', {}).get(scene['id']))
        starts, t = [], 0
        for g in generic:
            starts.append(t); t += g['seconds'] + g.get('hold', 0)
        labels = sum(1 for g in generic if g['label']) + (1 if tail and length > t and not generic[-1]['label'] else 0)
        for index, corner, note in moved:
            if index == 'tail': a, z = t, length
            else:
                a = starts[index] + generic[index]['seconds']; z = length if index == len(generic) - 1 and length > t else a + generic[index].get('hold', 0)
            out.append(f"{unit} {scene['id']} {'tail' if index == 'tail' else 'shot ' + str(index)} {fmt(position + a)}-{fmt(position + z)} -> {corner}{' (' + note + ')' if note else ''}")
        globals()['total_labels'] = globals().get('total_labels', 0) + labels
    position += length
print(f"{unit}: {globals().get('total_labels', 0)} hold labels, {len(out)} change")
for line in out: print('   ' + line)
