"""Shared narration, caption and mastering steps for every Agentic C# renderer.

Narration is synthesized with Azure Speech in Foundry (a licensed, prebuilt HD voice).
Word timings come from the service, so captions, cuts and highlights follow the voice.
The first timing set a scene was edited against is preserved as its *base* timing;
manifests keep their original numbers and are re-timed onto the current voice.
"""
import difflib
import hashlib
import json
import os
import re
import subprocess
import sys
import textwrap
import time
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path

ROOT = Path(__file__).resolve().parent
BUILD = ROOT / '.build'

VOICE = os.environ.get('COURSE_VOICE', 'en-US-Andrew:DragonHDLatestNeural')
SPEECH_RATE = '+0%'
# Any Azure AI Services / Speech resource in a region that offers HD voices. Its name stays
# out of the repository: set COURSE_SPEECH_* or copy speech-settings.example.json to the
# git-ignored speech-settings.local.json.
SPEECH_SETTINGS = ROOT / 'speech-settings.local.json'
_LOCAL_SPEECH = json.loads(SPEECH_SETTINGS.read_text(encoding='utf-8')) if SPEECH_SETTINGS.exists() else {}
SPEECH_RESOURCE = os.environ.get('COURSE_SPEECH_RESOURCE', _LOCAL_SPEECH.get('resource', ''))
SPEECH_GROUP = os.environ.get('COURSE_SPEECH_GROUP', _LOCAL_SPEECH.get('resourceGroup', ''))
SPEECH_REGION = os.environ.get('COURSE_SPEECH_REGION', _LOCAL_SPEECH.get('region', 'eastus2'))
LOUDNESS = 'loudnorm=I=-16:TP=-2.5:LRA=11'
ARTIST = 'Alon Fliess'


def voice_digest(narration):
    """Cache key for one scene's narration audio."""
    return hashlib.sha256((VOICE + SPEECH_RATE + narration).encode()).hexdigest()


_TOKEN = {}


def _az(command):
    return subprocess.check_output(command, shell=True, text=True).strip()


def _speech_config():
    sys.path.insert(0, str(BUILD / 'vendor'))
    import azure.cognitiveservices.speech as sdk
    if not SPEECH_RESOURCE or not SPEECH_GROUP:
        raise RuntimeError(f'No Speech resource configured: set COURSE_SPEECH_RESOURCE and COURSE_SPEECH_GROUP, '
                           f'or copy speech-settings.example.json to {SPEECH_SETTINGS.name} and fill it in.')
    resource = _az(f'az cognitiveservices account show -n {SPEECH_RESOURCE} -g {SPEECH_GROUP} --query id -o tsv')
    token = _az('az account get-access-token --resource https://cognitiveservices.azure.com --query accessToken -o tsv')
    _TOKEN['value'] = token
    config = sdk.SpeechConfig(auth_token=f'aad#{resource}#{token}', region=SPEECH_REGION)
    config.speech_synthesis_voice_name = VOICE
    config.set_speech_synthesis_output_format(sdk.SpeechSynthesisOutputFormat.Audio48Khz192KBitRateMonoMp3)
    return sdk, config


# Names the voice must say one fixed way. Captions and scripts keep the written form.
# Chosen by ear by the author on 2026-11-27: first name like the English word "alone"
# (stress on the second syllable), family name one stressed syllable with a short "ee".
PRONUNCIATION = [
    (r'\bFliess\b', '<phoneme alphabet="ipa" ph="ˈflis">Fliess</phoneme>'),
    (r'\bAlon\b', 'alone'),
    # Asset identifiers written in their display form are read digit-group by digit-group.
    (r'\bL-417\b', 'L four seventeen'),
    (r'\bL-528\b', 'L five twenty-eight'),
]


def spoken(text):
    """SSML for narration that contains a fixed pronunciation, otherwise None."""
    if not any(re.search(pattern, text) for pattern, _ in PRONUNCIATION):
        return None
    body = text.replace('&', '&amp;').replace('<', '&lt;').replace('>', '&gt;')
    for pattern, replacement in PRONUNCIATION:
        body = re.sub(pattern, replacement, body)
    return ('<speak version="1.0" xmlns="http://www.w3.org/2001/10/synthesis" xml:lang="en-US">'
            f'<voice name="{VOICE}">{body}</voice></speak>')


def synthesize(sdk, config, text, target):
    """Write one MP3 and return accurate word timings with character offsets into text."""
    part = target.with_suffix('.part.mp3')
    synthesizer = sdk.SpeechSynthesizer(speech_config=config,
                                        audio_config=sdk.audio.AudioOutputConfig(filename=str(part)))
    marked = spoken(text)
    result = (synthesizer.speak_ssml_async(marked) if marked else synthesizer.speak_text_async(text)).get()
    del synthesizer
    if result.reason != sdk.ResultReason.SynthesizingAudioCompleted:
        details = getattr(result, 'cancellation_details', None)
        raise RuntimeError(f'Speech failed: {result.reason} {details.error_details if details else ""}')
    if part.stat().st_size < 1000:
        raise RuntimeError('Speech response has no usable audio')
    words = align(text, part)
    part.replace(target)
    return words


def align(text, audio):
    """Time every narration word by transcribing the synthesized audio.

    HD voices report approximate word boundaries, so the audio itself is the reference.
    Words the recognizer writes differently (numbers, identifiers) are interpolated.
    """
    answer = audio.with_suffix('.stt.json')
    subprocess.run(['curl', '-s', '--fail', '-X', 'POST',
                    f'https://{SPEECH_RESOURCE}.cognitiveservices.azure.com/speechtotext/transcriptions:transcribe?api-version=2024-11-15',
                    '-H', 'Authorization: Bearer ' + _TOKEN['value'], '-F', f'audio=@{audio}',
                    '--form-string', 'definition={"locales":["en-US"]}', '-o', str(answer)], check=True)
    heard = []
    for phrase in json.loads(answer.read_text(encoding='utf-8'))['phrases']:
        for word in phrase.get('words', []):
            start = word['offsetMilliseconds'] / 1000
            for token in re.findall('[a-z0-9]+', word['text'].lower()):
                heard.append((token, start, start + word['durationMilliseconds'] / 1000))
    answer.unlink()
    written, parts = [], []
    for match in re.finditer(r'\S+', text):
        core = match.group().strip('.,;:!?"“”()—')
        if not re.search('[A-Za-z0-9]', core):
            continue
        index = len(written)
        written.append(dict(text=core, offset=match.start(), length=len(match.group()), start=None, end=None))
        parts += [(token, index) for token in re.findall('[a-z0-9]+', core.lower())]
    matcher = difflib.SequenceMatcher(None, [v[0] for v in parts], [v[0] for v in heard], autojunk=False)
    for block in matcher.get_matching_blocks():
        for k in range(block.size):
            word = written[parts[block.a + k][1]]
            _, start, end = heard[block.b + k]
            word['start'] = start if word['start'] is None else min(word['start'], start)
            word['end'] = end if word['end'] is None else max(word['end'], end)
    if sum(w['start'] is not None for w in written) < .6 * len(written):
        raise RuntimeError('Transcript does not match the narration closely enough to time it')
    total = max(v[2] for v in heard)
    index = 0
    while index < len(written):
        if written[index]['start'] is not None:
            index += 1
            continue
        last = index
        while last < len(written) and written[last]['start'] is None:
            last += 1
        before = written[index - 1]['end'] if index else 0.0
        after = written[last]['start'] if last < len(written) else total
        weights = [len(w['text']) + 1 for w in written[index:last]]
        position = before
        for word, weight in zip(written[index:last], weights):
            span = (after - before) * weight / sum(weights)
            word['start'], word['end'] = position, position + span
            position += span
        index = last
    previous = 0.0
    for word in written:
        word['start'] = round(max(word['start'], previous), 3)
        word['end'] = round(max(word['end'], word['start'] + .03), 3)
        previous = word['start']
    return written


def speech(scenes, assets):
    """Synthesize every stale scene. Preserves the first timing set as the base."""
    stale = []
    for scene in scenes:
        target = assets / f"{scene['id']}.mp3"
        boundary = assets / f"{scene['id']}-words.json"
        stamp = assets / f"{scene['id']}-voice.sha256"
        if target.exists() and boundary.exists() and stamp.exists() and stamp.read_text() == voice_digest(scene['narration']):
            continue
        stale.append((scene, target, boundary, stamp))
    if not stale:
        print('Speech: all cached', flush=True)
        return
    sdk, config = _speech_config()

    def speak(item):
        scene, target, boundary, stamp = item
        base = assets / f"{scene['id']}-words.base.json"
        if boundary.exists() and not base.exists():
            base.write_text(boundary.read_text(encoding='utf-8'), encoding='utf-8')
        for attempt in range(4):
            try:
                words = synthesize(sdk, config, scene['narration'], target)
                break
            except Exception as error:
                if attempt == 3:
                    raise
                print(f"Speech retry {scene['id']}: {str(error)[:120]}", flush=True)
                time.sleep(3 + attempt * 4)
        boundary.write_text(json.dumps(words, indent=1), encoding='utf-8')
        stamp.write_text(voice_digest(scene['narration']))
        print(f"Speech {scene['id']}: {words[-1]['end']:.1f}s", flush=True)

    with ThreadPoolExecutor(max_workers=3) as pool:
        list(pool.map(speak, stale))


# ---------------------------------------------------------------- re-timing

def tokens(words):
    """Spoken tokens with their start time."""
    return [(token, word['start']) for word in words for token in re.findall('[a-z0-9]+', word['text'].lower())]


def find_phrase(spoken, phrase):
    wanted = re.findall('[a-z0-9]+', phrase.lower())
    for index in range(len(spoken) - len(wanted) + 1):
        if [value[0] for value in spoken[index:index + len(wanted)]] == wanted:
            return spoken[index][1]
    return None


def load_words(assets, scene_id):
    """Return (base timing, current timing). They are the same list when no base exists."""
    current = json.loads((assets / f'{scene_id}-words.json').read_text(encoding='utf-8'))
    base_path = assets / f'{scene_id}-words.base.json'
    base = json.loads(base_path.read_text(encoding='utf-8')) if base_path.exists() else current
    return base, current


def warp(base, current):
    """Map a time in the base narration onto the current narration (piecewise linear)."""
    if base is current:
        return lambda value: value
    a, b = tokens(base), tokens(current)
    points = [(0.0, 0.0)]
    matcher = difflib.SequenceMatcher(None, [v[0] for v in a], [v[0] for v in b], autojunk=False)
    for block in matcher.get_matching_blocks():
        for k in range(block.size):
            x, y = a[block.a + k][1], b[block.b + k][1]
            if x > points[-1][0] and y >= points[-1][1]:
                points.append((x, y))
    end = (base[-1]['end'] + 0.01, max(current[-1]['end'], points[-1][1]) + 0.01)
    if end[0] > points[-1][0]:
        points.append(end)

    def convert(value):
        if value <= 0:
            return value
        for (x0, y0), (x1, y1) in zip(points, points[1:]):
            if value <= x1:
                return y0 + (value - x0) * (y1 - y0) / (x1 - x0)
        return points[-1][1] + (value - points[-1][0])
    return convert


def scene_time(assets, scene_id):
    """Return a function mapping a base scene time (0.3 s audio lead included) to now."""
    base, current = load_words(assets, scene_id)
    convert = warp(base, current)
    return lambda value: value if value < 0.3 else convert(value - 0.3) + 0.3


def retime(assets, scene_id, shots):
    """Place each shot against the current narration.

    shots: dicts with seconds, optional hold, narration_anchor, still (or an image source).
    The schedule is first computed exactly as it was edited (base timing), then every
    boundary is moved to where the same words are spoken now. Motion keeps its captured
    speed: extra time becomes a labeled hold, missing time trims the end of the motion.
    """
    base, current = load_words(assets, scene_id)
    spoken_base, spoken_now = tokens(base), tokens(current)
    convert = scene_time(assets, scene_id)
    result = [dict(shot) for shot in shots]
    starts, elapsed = [], 0.0
    for index, shot in enumerate(result):
        if shot.get('narration_anchor') and index:
            found = find_phrase(spoken_base, shot['narration_anchor'])
            if found is not None and found + .3 >= elapsed:
                elapsed = found + .3
        starts.append(elapsed)
        elapsed += shot.get('seconds', 0) + shot.get('hold', 0)
    moved = []
    for index, shot in enumerate(result):
        value = convert(starts[index])
        if shot.get('narration_anchor') and index:
            found = find_phrase(spoken_now, shot['narration_anchor'])
            if found is None:
                raise ValueError(f"Narration anchor not spoken in {scene_id}: {shot['narration_anchor']}")
            value = found + .3
        if moved:
            value = max(value, moved[-1] + .4)
        moved.append(value)
    for index, shot in enumerate(result[:-1]):
        available = moved[index + 1] - moved[index]
        still = shot.get('still') or str(shot.get('source', '')).lower().endswith(('.png', '.jpg'))
        if still or available < shot['seconds']:
            shot['seconds'], shot['hold'] = round(available, 4), 0
        else:
            shot['hold'] = round(available - shot['seconds'], 4)
    return result


# ---------------------------------------------------------------- captions

# Narration is written the way it should be spoken. Captions show the written form.
DISPLAY = [
    (r'\bAI Function Factory dot Create\b', 'AIFunctionFactory.Create'),
    (r'\bA I Function\b', 'AIFunction'),
    (r'\bAI Function Factory\b', 'AIFunctionFactory'),
    (r'\bAs AI Agent\b', 'AsAIAgent'),
    (r'\bGet Streetlight State Async\b', 'GetStreetlightStateAsync'),
    (r'\bReported Is On\b', 'reportedIsOn'),
    (r'\bIs Daylight\b', 'isDaylight'),
    (r'\bC sharp\b', 'C#'),
    (r'\bdot net eleven\b', '.NET 11'),
    (r'\bdot net ten\b', '.NET 10'),
    (r'\bdot net\b', '.NET'),
    (r'\bVisual Studio twenty twenty-six\b', 'Visual Studio 2026'),
    (r'\bI N C L four seventeen zero zero one\b', 'INC-L417-001'),
    (r'\bL four seventeen\b', 'L-417'),
    (r'\bL five twenty-eight\b', 'L-528'),
    (r'\bW O eight seven three two\b', 'WO-8732'),
    (r'\bW O eighty-seven thirty-two\b', 'WO-8732'),
    (r'\bW I one\b', 'WI-1'),
    (r'\bCASE one\b', 'CASE-1'),
    (r'\b[Ss][Kk][Ii][Ll][Ll] dot M D\b', 'SKILL.md'),
    (r'\b(\w+) dot C S\b', r'\1.cs'),
    (r'\b(\w+) dot (json|py|Text)\b', r'\1.\2'),
    (r'\bL T S\b', 'LTS'),
    (r'\bI O\b', 'I/O'),
    (r'\bUnit zero\b', 'Unit 00'),
    (r'\bone hundred second\b', '100-second'),
    (r'\bHTTP four ten\b', 'HTTP 410'),
    (r'\bF ten\b', 'F10'),
    (r'\bF five\b', 'F5'),
    (r'\bF eleven\b', 'F11'),
    (r'\bRun Async\b', 'RunAsync'),
    (r'\bA two A\b', 'A2A'),
    (r'\bM C P\b', 'MCP'),
    (r'\bA Z D\b', 'azd'),
    (r'\bLab one\b', 'Lab 01'),
]


def caption_terms():
    extra = [tuple(pair) for path in sorted((ROOT / 'production-batch/caption-terms.d').glob('*.json'))
             for pair in json.loads(path.read_text(encoding='utf-8'))]
    return extra + DISPLAY


def display(text):
    for pattern, written in caption_terms():
        text = re.sub(pattern, written, text, flags=re.I if pattern.startswith(r'\bdot') else 0)
    return text


def cues(narration, words, position, lead=.3, limit=84):
    """Punctuated caption cues: whole sentences or clauses, at most two 42-character lines."""
    if not words or 'offset' not in words[0]:
        return legacy_cues(words, position, lead)
    # Break candidates: after sentence punctuation, then after clause punctuation.
    pieces, start = [], 0
    for match in re.finditer(r'[.?!]+["”)]?\s+|[;:]\s+|,\s+|\s+—\s+', narration):
        pieces.append((start, match.end(), match.group().strip()[:1] in '.?!'))
        start = match.end()
    if start < len(narration):
        pieces.append((start, len(narration), True))
    merged, current = [], None
    for piece in pieces:
        if current is None:
            current = piece
        elif not current[2] and len(display(narration[current[0]:piece[1]].strip())) <= limit:
            current = (current[0], piece[1], piece[2])
        else:
            merged.append(current)
            current = piece
    if current:
        merged.append(current)
    groups = []
    for begin, end, sentence_end in merged:
        if len(display(narration[begin:end].strip())) > limit:
            groups.extend(split_long(narration, begin, end, limit))
        else:
            groups.append((begin, end, sentence_end))
    fitted = []
    for begin, end, sentence_end in groups:  # never more than two lines on screen
        pending = [(begin, end, sentence_end)]
        narrower = limit
        while pending:
            a, b, flag = pending.pop(0)
            if len(textwrap.wrap(display(narration[a:b].strip()), 42)) > 2 and narrower > 40:
                narrower -= 10
                pending = split_long(narration, a, b, narrower) + pending
            else:
                fitted.append((a, b, flag))
    result = []
    for begin, end, *_ in fitted:
        inside = [w for w in words if begin <= w['offset'] < end]
        text = display(narration[begin:end].strip())
        if not inside or not text:
            continue
        cue = [position + lead + inside[0]['start'], position + lead + inside[-1]['end'], text]
        if result and cue[1] - cue[0] < .7 and len(textwrap.wrap(result[-1][2] + ' ' + text, 42)) <= 2:
            result[-1][1], result[-1][2] = cue[1], result[-1][2] + ' ' + text  # too brief to read alone
        else:
            result.append(cue)
    result = [(a, b, chr(10).join(textwrap.wrap(text, 42))) for a, b, text in result]
    for index in range(len(result)):  # hold a cue until the next begins when the gap is short; never under 0.9 s
        a, b, text = result[index]
        nxt = result[index + 1][0] if index + 1 < len(result) else b + 1.0
        b = min(max(b, nxt - .05), b + 1.2) if nxt - b < 1.2 else b + .4
        result[index] = (a, max(b, min(a + .9, nxt - .05)), text)
    return result


def split_long(narration, begin, end, limit):
    parts, start = [], begin
    words = list(re.finditer(r'\S+\s*', narration[begin:end]))
    # Never break inside a spoken multi-word term (L four seventeen, run with A A D): its written form is one token.
    protected = [(m.start() + begin, m.end() + begin) for pattern, _ in caption_terms() if ' ' in pattern
                 for m in re.finditer(pattern, narration[begin:end])]
    for word in words:
        if any(a < word.start() + begin < b for a, b in protected):
            continue
        if word.end() + begin - start > limit - 6 and word.start() + begin > start:
            parts.append((start, word.start() + begin, False))
            start = word.start() + begin
    parts.append((start, end, True))
    return parts


def legacy_cues(words, position, lead):
    result, group = [], []
    for word in words:
        group.append(word)
        if len(' '.join(w['text'] for w in group)) >= 76 or len(group) >= 13 or word is words[-1]:
            result.append((position + lead + group[0]['start'], position + lead + group[-1]['end'],
                           '\n'.join(textwrap.wrap(' '.join(w['text'] for w in group), 44))))
            group = []
    return result


# ---------------------------------------------------------------- mastering

def master(run, joined, srt, chapters, final):
    """Mux captions and chapters, normalizing loudness for online playback."""
    run('ffmpeg', '-y', '-v', 'error', '-i', joined, '-i', srt, '-i', chapters,
        '-map', '0:v', '-map', '0:a', '-map', '1:0', '-map_metadata', '2', '-map_chapters', '2',
        '-c:v', 'copy', '-af', LOUDNESS, '-c:a', 'aac', '-b:a', '160k', '-ar', '48000', '-ac', '2',
        '-c:s', 'mov_text', '-metadata:s:s:0', 'language=eng', '-movflags', '+faststart', final)
