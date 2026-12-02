# Editing and rendering notes (November 2026 revision)

How the course videos are built after the publish-readiness fixes. The findings that drove this work are in `review-publish-readiness.md`, kept locally and not in the repository.

## What changed in the pipeline

- **Voice:** Azure Speech in Foundry, `en-US-Andrew:DragonHDLatestNeural`, through `course_pipeline.py`. Sign-in is the Azure CLI account; no key is stored. The resource is read from `COURSE_SPEECH_RESOURCE`, `COURSE_SPEECH_GROUP` and `COURSE_SPEECH_REGION`, or from the git-ignored `speech-settings.local.json` (copy `speech-settings.example.json`); `COURSE_VOICE` overrides the voice. The resource must be in a region that offers HD voices (East US 2 works; West US 3 does not).
- **Word timings:** HD voices report approximate word boundaries (they drift by seconds), so each generated MP3 is transcribed with Azure fast transcription and the narration text is aligned to the transcript. `assets/<scene>-words.json` holds one entry per narration word with `start`, `end`, `offset`, `length`.
- **Captions:** built from the narration text with its punctuation, split at sentence and clause ends, at most two 42-character lines. Spoken spellings are converted to written ones by the `DISPLAY` list in `course_pipeline.py` (for example "C sharp" → "C#", "L four seventeen" → "L-417"). Add a pair there when a new spoken spelling appears.
- **Loudness:** the final mux normalizes to −16 LUFS.
- **Privacy cuts:** `production-batch/privacy-redactions.json` has a `cuts` map (source → intervals that must never be shown). Lab renderers split shots around cuts automatically; any shot that still overlaps a cut fails the render. Masks stay in `sources`.
- **"Paused for explanation"** is no longer drawn on still images and cards.

## Re-timing: base timing and current timing

Shot durations in `shots.json`, `teaching-edits.json` and the Unit 00 `SHOTS` table were tuned against the earlier voice. That timing is kept as `assets/<scene>-words.base.json`. At render time every shot boundary and every absolute highlight time is moved to where the same words are spoken now. Motion keeps its recorded speed: extra time becomes a hold on the last frame, missing time trims the end of the motion.

Rules when editing a scene:

- Prefer `narration_anchor` on a shot (the shot starts when that phrase is spoken). Anchors always use the current voice and are exact. The first shot of a scene cannot have an anchor.
- Prefer `phrase_markers` (phrase-anchored highlights) over absolute `highlights`.
- If you restructure a scene's shots or rewrite most of its narration, delete that scene's `assets/<scene>-words.base.json` after the audio is regenerated. From then on its `seconds` and `hold` values are literal.
- A new scene has no base file; its numbers are literal.

## Shot fields (lab renderers)

`source` (path relative to the unit folder), `start`, `seconds`, optional `hold` (freeze the last frame), `crop` [x, y, w, h] in source pixels, `focus` [x, y, w, h] on a normalized 1920×1080 frame (zoom), `point` [x, y, w, h] (yellow box, normalized, converted through `focus`), `point_end`, `narration_anchor`.

`teaching-edits.json` layers on top of `shooting-script.md` and `shots.json`: `inserts` (new scenes placed before an existing scene id, with their own `shots`), `revisions` (per-scene overrides such as `narration` or `title`), `shots` (replacement shot lists), `highlights`, `phrase_markers`. The files in the unit folders are now edited directly; `prepare-clarity-edits.py` is no longer the single source and will overwrite direct edits if run.

## Commands (run from `video-course/`)

```powershell
# One lab (02–18)
$env:COURSE_UNIT = 'unit-03-sessions'; python -X utf8 build_course_lab.py --phase all
# Lab 01 and Unit 00
python -X utf8 build_lab01.py --phase all
python -X utf8 build_agentic_csharp.py --phase all
```

`--phase audio` only regenerates stale narration; `--phase video` re-renders scenes whose inputs changed. Scene clips are cached in `.build/`.

## Where the "Paused for explanation" label goes

The label marks a held frame. Its default place is bottom-right. `teaching_clarity.pause_labels()` moves it when a highlight would sit under it; all three renderers call it.

- **Rule:** for each held shot, take every highlight shown during the hold (scene `highlights` and `phrase_markers` that overlap it in time, and the shot's own `point` box). If any of their rectangles meets the label's rectangle plus an 8 px margin, the label goes to the first free corner in this order: bottom-left, top-right, top-left. If no corner is free it stays bottom-right.
- **Label size:** 242 × 24 px (`PAUSE_LABEL_SIZE`, measured from ffmpeg's output at font size 24). Re-measure it if the font, size or text changes.
- **Scene tail:** when the scene ends on a frozen last frame, the last shot's hold counts up to the scene end, so the label drawn in the shot and the tail label share one corner.
- **Unaffected shots** keep the exact filter string they had, so their cached clips are reused.
- **Override:** `"pause_label": {"<scene id>": "<corner>"}` in a unit's `teaching-edits.json` forces one corner (`bottom-right`, `bottom-left`, `top-right`, `top-left`) for every label of that scene. Lab 06 uses it for `lab06-05`, where the automatic choice (top-right) covered code and bottom-right only came within 3 px of a box.
- **Log line:** each moved, blocked or overridden label prints `Pause label <scene id> shot <n>|tail: <corner>` during the render, with the reason in brackets for a blocked or overridden one.
- **Dry run:** `python -X utf8 production-batch/pause_label_dry_run.py <unit folder>` from `video-course/` lists the same lines with output times, without rendering or writing anything. Run it once per unit.

## Sources and backups

- Raw recordings: `production-batch/assets/`, `unit-01-*/assets/`, `.build/*.mp4`. They are git-ignored and still contain the private frames; never publish them.
- The exports as they were before this revision are in `.build/pre-fix-backup-20261127/`. The closing chapter (Unit 18) takes its excerpts from those frozen files so later re-renders cannot shift them.

## Checks before calling a video done

1. Extract frames around every edited shot and confirm picture matches narration.
2. Run an every-frame privacy pass on the new export (keep each frame that differs from the previous one, look at all of them).
3. `python video-course/production-batch/validate_media.py` from the repository root.

## Per-unit additions to shared lists

- Extra privacy masks or cuts: add a file `production-batch/privacy-redactions.d/<unit>.json` with the same `sources` / `cuts` shape as the main manifest. Mask entries: `{"start": s, "end": e, "rect": [x, y, w, h], "reason": "..."}` in normalized 1920×1080 source coordinates and source seconds. A raw recording must already have a key in the main manifest (or get one in your file) before it can be used.
- Extra caption spellings: `production-batch/caption-terms.d/<unit>.json`, a list of `[regex, written form]` pairs.
