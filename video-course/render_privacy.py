"""Apply reviewed redactions to source pixels before any crop, zoom or freeze.

The manifest contains coordinates and reasons, never the sensitive text itself.
Rectangles use a normalized 1920 x 1080 source canvas. Opaque fills deliberately
replace pixels; a weak blur is not adequate for account identifiers.
"""
import json
from pathlib import Path

ROOT = Path(__file__).resolve().parent


def load_manifest():
    """The reviewed manifest plus per-unit additions in privacy-redactions.d/*.json."""
    manifest = json.loads((ROOT / 'production-batch/privacy-redactions.json').read_text())
    manifest.setdefault('cuts', {})
    for extra in sorted((ROOT / 'production-batch/privacy-redactions.d').glob('*.json')):
        data = json.loads(extra.read_text(encoding='utf-8'))
        for key, masks in data.get('sources', {}).items():
            manifest['sources'].setdefault(key, []).extend(masks)
        for key, cuts in data.get('cuts', {}).items():
            manifest['cuts'].setdefault(key, []).extend(cuts)
    return manifest


def source_filters(source, start=0, seconds=0):
    """Return FFmpeg filters for the requested source interval, including PTS reset."""
    source = Path(source).resolve()
    if source.suffix.lower() not in ('.mp4', '.mov'):
        return ''
    manifest = load_manifest()
    key = source.relative_to(ROOT).as_posix()
    if key not in manifest['sources']:
        raise ValueError(f'Footage has no privacy review entry: {key}')
    for cut in manifest.get('cuts', {}).get(key, []):
        if start < cut['end'] and cut['start'] < start + seconds:
            raise ValueError(f"Shot {key} {start}-{start + seconds} overlaps a privacy cut "
                             f"{cut['start']}-{cut['end']} ({cut['reason']})")
    filters = ['setpts=PTS-STARTPTS']
    for mask in manifest['sources'][key]:
        a, b = mask.get('start', 0), mask.get('end', 100000)
        if b < start or a > start + seconds:
            continue
        x, y, width, height = mask['rect']
        enabled = f'between(t,{max(0,a-start)},{b-start})'
        for excluded_start, excluded_end in mask.get('reviewedFullscreenIntervals', []):
            enabled += f'*not(between(t,{excluded_start-start},{excluded_end-start}))'
        filters.append(f"drawbox=x=iw*{x}/1920:y=ih*{y}/1080:"
                       f"w=iw*{width}/1920:h=ih*{height}/1080:color=0x252525:t=fill:"
                       f"enable='{enabled}'")
    return ','.join(filters) + ','


def safe_segments(source, start, seconds):
    """Split a requested source interval around registered privacy cuts."""
    source = Path(source).resolve()
    if source.suffix.lower() not in ('.mp4', '.mov'):
        return [(start, seconds)]
    manifest = load_manifest()
    cuts = sorted((c['start'], c['end']) for c in manifest.get('cuts', {}).get(source.relative_to(ROOT).as_posix(), []))
    segments, position, end = [], start, start + seconds
    if not any(a < end and position < b for a, b in cuts):
        return [(start, seconds)]
    for a, b in cuts:
        if b <= position or a >= end:
            continue
        if a - position >= .2:
            segments.append((position, round(a - position, 4)))
        position = max(position, b)
    if end - position >= .2:
        segments.append((position, round(end - position, 4)))
    return segments


def split_shots(unit, shots):
    """Expand dictionary shots so no segment touches a privacy cut."""
    result = []
    for shot in shots:
        source = (unit / shot['source']).resolve()
        parts = safe_segments(source, shot.get('start', 0), shot['seconds'])
        if parts == [(shot.get('start', 0), shot['seconds'])]:
            result.append(shot)
            continue
        if not parts:
            raise ValueError(f'Shot lies entirely inside a privacy cut: {shot}')
        for index, (start, seconds) in enumerate(parts):
            piece = {**shot, 'start': start, 'seconds': seconds}
            if index:
                piece.pop('narration_anchor', None)
            if index < len(parts) - 1:
                piece['hold'] = 0
            result.append(piece)
    return result
