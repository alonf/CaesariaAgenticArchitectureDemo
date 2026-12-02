"""Package the approved course videos for YouTube (release plan steps 3 and 5).

For each lesson:
- copy the final cut to video-course/release/ under its public name;
- bring the audio to -14 LUFS integrated, -1 dBTP, using two-pass loudnorm (the picture, captions and chapters are copied unchanged);
- copy the English captions;
- write the YouTube chapter list from the chapters embedded in the MP4, following YouTube's rules
  (first at 0:00, at least three, each at least 10 s; a shorter chapter is merged into the one before it).
The script also records duration, loudness and SHA-256 in release/manifest.json. The release folder is git-ignored.

Run from the repository root:
    python -X utf8 video-course/production-batch/package_release.py [lab numbers...]
With no lab numbers, all 17 lessons are packaged.
Add --descriptions-only to rewrite just the description files (for example, once the video links are known).
"""
import hashlib
import json
import re
import shutil
import subprocess
import sys
from pathlib import Path

COURSE = Path(__file__).resolve().parent.parent
RELEASE = COURSE / 'release'
TARGET_I, TARGET_TP, TARGET_LRA = -14.0, -1.0, 11.0

# (number, unit folder, public title). The title follows the playlist pattern "Agentic C# · Lab NN · topic".
LESSONS = [
    (0, 'unit-00-agentic-csharp', 'Introduction'),
    (1, 'unit-01-deterministic-foundation', 'Deterministic foundation: operate and verify'),
    (2, 'unit-02-agent-tool', 'The first function tool'),
    (3, 'unit-03-sessions', 'Sessions and current truth'),
    (4, 'unit-04-knowledge', 'Knowledge and missing evidence'),
    (5, 'unit-05-memory', 'Case memory as a lead'),
    (6, 'unit-06-skills', 'Skills as procedural context'),
    (7, 'unit-07-mcp', 'MCP: the same capability across a service boundary'),
    (8, 'unit-08-interactive-input', 'Tool-requested operator input'),
    (9, 'unit-09-workflow', 'Workflow: a planned path, in code or in YAML'),
    (10, 'unit-10-tool-approval', 'Runtime tool approval: verify the one write'),
    (11, 'unit-11-specialist', 'A security specialist behind a narrow boundary'),
    (12, 'unit-12-a2a', 'A2A: discover and consult a peer agent'),
    (13, 'unit-13-hosting', 'Hosting: local and Foundry habitats'),
    (14, 'unit-14-evaluation', 'Evaluation: does the agent still behave?'),
    (15, 'unit-15-durable-recovery', 'Durable recovery: a pending repair survives a crash'),
    (16, 'unit-16-summary', 'The journey and your next step'),
]


def run(*args):
    return subprocess.run(args, capture_output=True, text=True, encoding='utf-8', errors='replace',
                          stdin=subprocess.DEVNULL, check=True)


def source(number, unit):
    name = 'agentic-csharp-unit-00' if number == 0 else f'agentic-csharp-lab-{number:02}'
    out = COURSE / unit / 'output'
    return out / f'{name}-rough-cut.mp4', out / f'{name}.en.srt'


def public_name(number, title):
    slug = re.sub(r'[^a-z0-9]+', '-', title.lower()).strip('-')
    return f'agentic-csharp-{number:02}-{slug}'


def measure(path, extra=''):
    """First loudnorm pass: returns the measured values as a dict."""
    af = f'loudnorm=I={TARGET_I}:TP={TARGET_TP}:LRA={TARGET_LRA}:print_format=json{extra}'
    err = run('ffmpeg', '-hide_banner', '-nostats', '-i', str(path), '-map', '0:a:0', '-af', af, '-f', 'null', '-').stderr
    return json.loads(err[err.rindex('{'):err.rindex('}') + 1])


def duration(path):
    return float(run('ffprobe', '-v', 'error', '-show_entries', 'format=duration', '-of', 'csv=p=0', str(path)).stdout)


def chapters(path):
    data = json.loads(run('ffprobe', '-v', 'error', '-show_chapters', '-of', 'json', str(path)).stdout)['chapters']
    merged = []
    for c in data:
        start, end, title = float(c['start_time']), float(c['end_time']), c['tags']['title']
        if merged and end - start < 10:
            merged[-1]['end'] = end  # too short for YouTube: fold into the previous chapter
            continue
        merged.append({'start': start, 'end': end, 'title': title})
    if merged:
        merged[0]['start'] = 0.0
    return merged


def stamp(seconds):
    s = int(seconds)
    return f'{s // 3600}:{s // 60 % 60:02}:{s % 60:02}' if s >= 3600 else f'{s // 60}:{s % 60:02}'


def description(number, unit, chap):
    """The YouTube description. Before upload the video links are placeholders ({PREVIOUS_URL}, {NEXT_URL});
    after upload they come from 'videos' in youtube-metadata.json."""
    meta = json.loads((Path(__file__).with_name('youtube-metadata.json')).read_text(encoding='utf-8'))
    repo, tag, videos = meta['repo'], meta['tag'], meta.get('videos', {})
    lab = 'Exercise' if number == 16 else 'Companion lab'
    lines = [meta['lessons'][str(number)], '',
             f'{lab}: {repo}/blob/{tag}/video-course/{unit}/lab.md',
             f'Code, as shown in this video: {repo}/tree/{tag}',
             f"All lessons (playlist): {meta['playlist']}", meta['book']]
    if number > 0:
        lines.append(f"Previous lesson: {videos.get(str(number - 1), '{PREVIOUS_URL}')}")
    if number < LESSONS[-1][0]:
        lines.append(f"Next lesson: {videos.get(str(number + 1), '{NEXT_URL}')}")
    lines += ['', 'Chapters'] + [f"{stamp(c['start'])} {c['title']}" for c in chap]
    lines += ['', meta['narration'], '', '#csharp #dotnet #aiagents']
    return '\n'.join(lines) + '\n'


def sha256(path):
    h = hashlib.sha256()
    with open(path, 'rb') as f:
        for block in iter(lambda: f.read(1 << 20), b''):
            h.update(block)
    return h.hexdigest()


def package(number, unit, title):
    src, srt = source(number, unit)
    name = public_name(number, title)
    mp4 = RELEASE / f'{name}.mp4'
    m = measure(src)
    af = (f"loudnorm=I={TARGET_I}:TP={TARGET_TP}:LRA={TARGET_LRA}:measured_I={m['input_i']}:measured_TP={m['input_tp']}"
          f":measured_LRA={m['input_lra']}:measured_thresh={m['input_thresh']}:offset={m['target_offset']}:linear=true,"
          f"aresample=48000")
    run('ffmpeg', '-y', '-v', 'error', '-i', str(src), '-map', '0', '-map_chapters', '0', '-map_metadata', '0',
        '-c', 'copy', '-af', af, '-c:a', 'aac', '-b:a', '192k', '-ar', '48000', '-ac', '2',
        '-movflags', '+faststart', str(mp4))
    after = measure(mp4)
    d_src, d_out = duration(src), duration(mp4)
    assert abs(d_src - d_out) < 0.1, (name, d_src, d_out)
    assert abs(float(after['input_i']) - TARGET_I) < 1.0, (name, after['input_i'])
    assert float(after['input_tp']) <= TARGET_TP + 0.5, (name, after['input_tp'])
    shutil.copyfile(srt, RELEASE / f'{name}.en.srt')
    chap = chapters(mp4)
    assert len(chap) >= 3, (name, 'YouTube needs at least three chapters')
    (RELEASE / f'{name}.chapters.txt').write_text(
        '\n'.join(f"{stamp(c['start'])} {c['title']}" for c in chap) + '\n', encoding='utf-8')
    public_title = 'Agentic C# · Introduction' if number == 0 else f'Agentic C# · Lab {number:02} · {title}'
    (RELEASE / f'{name}.description.txt').write_text(description(number, unit, chap), encoding='utf-8')
    return {'number': number, 'unit': unit, 'file': mp4.name, 'title': public_title,
            'seconds': round(d_out, 2), 'loudness_before': float(m['input_i']), 'loudness_after': float(after['input_i']),
            'true_peak_after': float(after['input_tp']), 'chapters': len(chap), 'sha256': sha256(mp4),
            'source_sha256': sha256(src)}


def descriptions_only(wanted):
    """Rewrite only the description files from the packaged MP4s (no re-encode), e.g. after the video links are known."""
    for number, unit, title in LESSONS:
        if wanted and number not in wanted:
            continue
        name = public_name(number, title)
        chap = chapters(RELEASE / f'{name}.mp4')
        (RELEASE / f'{name}.description.txt').write_text(description(number, unit, chap), encoding='utf-8')
        print(f'{name}.description.txt', flush=True)


def main():
    if '--descriptions-only' in sys.argv:
        descriptions_only({int(a) for a in sys.argv[1:] if a != '--descriptions-only'})
        return
    wanted = {int(a) for a in sys.argv[1:]}
    RELEASE.mkdir(exist_ok=True)
    manifest_path = RELEASE / 'manifest.json'
    manifest = json.loads(manifest_path.read_text(encoding='utf-8')) if manifest_path.exists() else {}
    for number, unit, title in LESSONS:
        if wanted and number not in wanted:
            continue
        entry = package(number, unit, title)
        manifest[str(number)] = entry
        print(f"{entry['file']}: {entry['seconds']:.0f}s, {entry['loudness_before']:.1f} -> {entry['loudness_after']:.1f} LUFS, "
              f"TP {entry['true_peak_after']:.1f}, {entry['chapters']} chapters", flush=True)
    manifest_path.write_text(json.dumps(dict(sorted(manifest.items(), key=lambda kv: int(kv[0]))), indent=1) + '\n',
                             encoding='utf-8')


if __name__ == '__main__':
    main()
