"""Editorial inserts with stable scene IDs and emphasis on genuine pixels."""
import copy
import json
import re


def edits(unit):
    path = unit / 'teaching-edits.json'
    return json.loads(path.read_text(encoding='utf-8')) if path.exists() else {}


def scenes(unit, original):
    config = edits(unit)
    result = []
    for scene in original:
        for insert in config.get('inserts', []):
            if insert['before'] == scene['id']:
                result.append({k: v for k, v in insert.items() if k not in ('before', 'shots')})
        result.append({**scene, **config.get('revisions', {}).get(scene['id'], {})})
    ids = [s['id'] for s in result]
    if len(ids) != len(set(ids)):
        raise ValueError('Duplicate editorial scene ID')
    return result


def manifest(unit, original):
    result = copy.deepcopy(original)
    config = edits(unit)
    result.update(config.get('shots', {}))
    for insert in config.get('inserts', []):
        result[insert['id']] = insert['shots']
    for scene, markers in config.get('highlights', {}).items():
        result.setdefault('highlights', {}).setdefault(scene, []).extend(markers)
    return result


def focus_filter(shot):
    if 'focus' not in shot:
        return ''
    x, y, w, h = shot['focus']
    if min(x, y) < 0 or min(w, h) <= 0 or x + w > 1920 or y + h > 1080:
        raise ValueError(f'Invalid normalized focus rectangle: {shot}')
    return f'scale=1920:1080,crop={w}:{h}:{x}:{y},'


def point_rect(shot):
    """Output-pixel rectangle [x, y, w, h] of a shot's point box, or None when the shot has none."""
    rect = shot.get('point')
    if not rect:
        return None
    x, y, w, h = rect
    fx, fy, fw, fh = shot.get('focus', [0, 0, 1920, 1080])
    scale = min(1920 / fw, 1080 / fh)
    x = round((x-fx)*scale + (1920-fw*scale)/2)
    y = round((y-fy)*scale + (1080-fh*scale)/2)
    return [x, y, round(w*scale), round(h*scale)]


def guide_filter(shot):
    rect = point_rect(shot)
    if not rect:
        return ''
    x, y, w, h = rect
    enabled = f"between(t,0.6,{shot['point_end']})" if 'point_end' in shot else 'gte(t,0.6)'
    return f",drawbox=x={x}:y={y}:w={w}:h={h}:color=0xffd54f:thickness=4:enable='{enabled}'"


# 'Paused for explanation' as drawtext renders it (fontsize 24, sans.ttf): measured once on a 1920x1080 frame.
PAUSE_LABEL_SIZE = (242, 24)
PAUSE_LABEL_CORNERS = (('bottom-right', 'x=w-tw-24:y=h-th-22'), ('bottom-left', 'x=24:y=h-th-22'),
                       ('top-right', 'x=w-tw-24:y=22'), ('top-left', 'x=24:y=22'))


def label_corner(rects):
    """First corner whose label rectangle, with an 8 px margin, meets no highlight rectangle.

    Returns (corner name, drawtext position, blocked). Bottom-right is the default and also the fallback
    when every corner is taken (blocked is then True).
    """
    tw, th = PAUSE_LABEL_SIZE
    for name, position in PAUSE_LABEL_CORNERS:
        lx = 24 if 'left' in name else 1920 - tw - 24
        ly = 22 if 'top' in name else 1080 - th - 22
        if not any(x < lx + tw + 8 and x + w > lx - 8 and y < ly + th + 8 and y + h > ly - 8 for x, y, w, h in rects):
            return name, position, False
    return (*PAUSE_LABEL_CORNERS[0], True)


def pause_labels(shots, highlights, length, tail, override=None):
    """Place the 'Paused for explanation' label of every held shot, and of the frozen scene tail.

    shots: dicts with seconds, hold, label (the renderer draws a hold label on this shot) and optionally
    point / focus / point_end. highlights: scene-time dicts with start, end, rect. length: scene length.
    tail: the renderer labels the frozen tail after the last shot.
    override: a corner name from the unit's teaching-edits.json (`pause_label: {scene id: corner}`); every
    label of the scene then uses that corner instead of the automatic choice.
    Returns (positions, tail_position, moves): one drawtext position per shot (None without a label), the
    tail's position, and (shot index or 'tail', corner name, note) for every label that leaves the default
    corner, finds no free one, or is overridden. A label keeps the default position unless a highlight
    shown during its hold would sit under it.
    """
    if override is not None and override not in dict(PAUSE_LABEL_CORNERS):
        raise ValueError(f'Unknown pause_label corner: {override}')

    def place(rects):
        name, position, blocked = label_corner(rects)
        if override is not None:
            return override, dict(PAUSE_LABEL_CORNERS)[override], f'override in teaching-edits.json; automatic choice was {name}'
        return name, position, 'no free corner, kept bottom-right' if blocked else ''

    def shown(start, end):
        return [h['rect'] for h in highlights if h['start'] < end and h['end'] > start]

    def point(shot, moment):
        visible = 'point_end' not in shot or shot['point_end'] >= moment
        return [point_rect(shot)] if shot.get('point') and visible and shot['seconds'] + shot.get('hold', 0) > .6 else []

    total = 0
    for shot in shots:
        total += shot['seconds'] + shot.get('hold', 0)
    frozen = length > total
    positions, moves, elapsed, choice = [], [], 0, None
    for index, shot in enumerate(shots):
        start = elapsed + shot['seconds']
        elapsed = start + shot.get('hold', 0)
        if not shot.get('label'):
            positions.append(None)
            continue
        # The frozen tail repeats the last frame, label included, so the last shot's hold runs to the scene end.
        end = length if frozen and index == len(shots) - 1 else elapsed
        choice = place(shown(start, end) + point(shot, shot['seconds']))
        positions.append(choice[1])
        if choice[0] != 'bottom-right' or choice[2]:
            moves.append((index, choice[0], choice[2]))
    tail_position = PAUSE_LABEL_CORNERS[0][1]
    if tail and frozen:
        last = shots[-1]
        if not last.get('label'):
            choice = place(shown(total, length) + point(last, last['seconds'] - 1 / 15))
            if choice[0] != 'bottom-right' or choice[2]:
                moves.append(('tail', choice[0], choice[2]))
        tail_position = choice[1]
    return positions, tail_position, moves


def timed_shots(unit, scene, shots):
    """Align cuts to spoken phrases and re-time the edit onto the current voice."""
    import course_pipeline
    return course_pipeline.retime(unit / 'assets', scene['id'], copy.deepcopy(shots))


def absolute_highlights(unit, scene, highlights):
    """Move highlights authored against the base narration onto the current voice."""
    import course_pipeline
    convert = course_pipeline.scene_time(unit / 'assets', scene['id'])
    return [{**h, 'start': round(convert(h['start']), 3), 'end': round(convert(h['end']), 3)} for h in highlights]


def phrase_markers(unit, scene):
    config = edits(unit).get('phrase_markers', {}).get(scene['id'], [])
    if not config:
        return []
    words = json.loads((unit / 'assets' / (scene['id']+'-words.json')).read_text())
    tokens = [(t, w['start']) for w in words for t in re.findall('[a-z0-9]+', w['text'].lower())]
    result = []
    for marker in config:
        wanted = re.findall('[a-z0-9]+', marker['phrase'].lower())
        matches = [i for i in range(len(tokens)-len(wanted)+1)
                   if [t[0] for t in tokens[i:i+len(wanted)]] == wanted]
        if not matches:
            raise ValueError(f'Missing narration anchor: {marker}')
        start = tokens[matches[0]][1] + .3
        result.append(dict(start=start, end=start+marker.get('seconds', 5), rect=marker['rect']))
    return result
