# Agentic C# — release plan (YouTube)

Drafted 2 Dec 2026, after the author approved all 17 videos (Unit 00, Labs 01–16; about 2 h 47 min).
The steps are in dependency order. Every render must come before the final privacy sweep, and the sweep must come before the hashes and the upload.

## Already checked (2 Dec)

- **Secrets in git:** `gitleaks` ran over all 222 commits on every branch and found nothing.
- **GUIDs on the pushed branch:**
  - well-known Azure role IDs;
  - the Work IQ and Graph app IDs;
  - test and correlation IDs;
  - no tenant, subscription or object IDs.
- **Azure hostnames on the pushed branch:** placeholders only.
- **Commit author email:** the professional address in every commit, as already on `main`.
- **`review-publish-readiness.md`:** not tracked.
- **Raw evidence:** `production-batch/evidence/` is git-ignored. The tracked `evidence/` folders hold only rehearsal JSON and notes.
- **Captions:** no spoken mention of the removed Routines and Insights labs, of an old lab number, or of "rough cut" in any of the 17 published videos.

## 0. Lock the current state

- Commit and push `video-course/remaining-lessons`. This needs the author's OK.
- What is uncommitted:
  - the Director beat-15 change;
  - Lab 15 take v3;
  - the Lab 16 update;
  - the pause fixes;
  - `find_pauses.py`.

## 1. Code on `main`

1. Open a pull request from `video-course/remaining-lessons` to `main` (34 commits ahead), run CI, and merge with the author's OK.
2. Tag the course release, `course-agentic-csharp-v1` (not `agent-v*`, which triggers the hosted-agent deployment workflow). Every video description links to the tag, so the code a learner clones matches the video.
3. Unit 00 (07:25–07:51) shows the old GitHub page. Record a 20-second pickup against the new `main` (repository root, then the README stages section) and re-render Unit 00.

## 2. Learner-facing repository

- **Rewrite `video-course/README.md` as the course landing page.** Today it describes production ("Only Unit 00 is produced", "remote main has not been updated"). It should cover:
  - what the course is and who it is for;
  - prerequisites;
  - a per-lab table with the YouTube link and `lab.md`;
  - which labs need Azure, and roughly what they cost;
  - the setup scripts. Lab 13 needs the learner's own Microsoft 365 tenant, `Connect-WorkIQ.ps1` and the consent step.
- **Production material:** `review-index.md`, the pipeline and the notes move under `production-batch/`, or stay where they are and are marked as production notes. Whether they stay public is the author's decision.
- **Root `README.md`:** add a link to the course and the playlist.

## 3. Final quality pass

- **Reconcile the open review findings.** Give every Important item in `review-publish-readiness.md` a status: fixed, accepted, or open. Check each against the current captions and frames. Examples:
  - the 100-second timeout in U00, L02 and L10;
  - the Aspire update banner;
  - "Caesaria Agent" on the slide;
  - slide code labelled as simplified.

  Then rewrite the stale "Still open" list in `revision-summary.md`.
- **Optional:** a closing line at the end of Lab 15 that points to Lab 16.
- **Loudness:** −14 LUFS integrated with a −1 dBTP ceiling. The current level is −16. This is an audio-only remux, and the picture is unchanged.
- **Privacy sweep:** an every-frame sweep of all 17 final files. The last full sweep was on 27 Nov, and most videos changed after it.
- **Masters:** copy each final file to `release/` (local, git-ignored) under its public name, without "rough-cut". Store the SHA-256 in `release/manifest.json`.

## 4. Trailer (1–2 min)

1. Claude drafts the script from the approved footage:
   - the problem;
   - the city;
   - what you build lab by lab;
   - who it is for;
   - where the code is.
2. The author approves the script.
3. Claude voices it in the same voice, renders it, and runs the same checks.

## 5. YouTube package (per video, generated into `release/`)

- **Title:**
  - `Agentic C# · Lab 03 · Sessions and current truth`;
  - for Unit 00: `Agentic C# · Introduction`.
- **Description:**
  - two-line summary;
  - what you will learn;
  - links to the lab and the code at the release tag;
  - previous and next video;
  - the playlist;
  - the narration note (see the decisions below).
- **Chapters:** taken from each `timeline.json`, using YouTube's rules: the first one at 00:00, at least three, each at least 10 s. YouTube does not read the chapters embedded in the MP4.
- **Captions:** the existing `.en.srt`, uploaded as English.
- **Thumbnails:** 1280×720 in one template (lab number, title, a city frame). The author approves one sample before the rest are made.
- **Settings:** tags, category (Education or Science & Technology), and playlist order.
- **After upload:** end screens to the next video.

## 6. Upload and release

1. **Account check:**
   - Unit 00 (35:54) and Lab 09 (15:25) are over 15 minutes, which needs a verified YouTube account;
   - custom thumbnails also need one.
2. **Test upload:** upload one video as Private. Check:
   - small code text after YouTube's re-encode (the masters are 1080p, 15 fps, about 290 kbps);
   - captions;
   - chapters.

   If the text is soft, render the upload masters at 1440p or 2160p, which YouTube encodes at a higher quality, and test again.
3. **Batch:** upload the rest as Private, then review on YouTube.
4. **Release:** switch to Public (or Unlisted first), following the release decision below.

## 7. After release

- **Repository:** the README and each `lab.md` link to the published videos. Commit with the author's OK.
- **Foundry cleanup**, only with the author's OK, because the rule is not to delete without it:
  - the old Work IQ preview connection;
  - toolbox versions 1–5.
- **Cost:** keep cloud spending within the 100 USD budget.

## Decisions for the author

| Decision | Recommendation |
|---|---|
| Synthetic narration disclosure | One line in every description ("Narration: synthetic Azure voice; script, code and demos by Alon Fliess"). Check YouTube's current altered/synthetic-content rule and Azure Speech's disclosure guidance on upload day; tick YouTube's box if in doubt. |
| Release mode | All 17 plus the trailer at once, as one playlist. A course is watched in order. |
| Visibility path | Private, then the author reviews on YouTube, then Public. |
| Channel | The author's channel; which one is the author's choice. |
| Who uploads | The author in YouTube Studio, or Claude in the author's Chrome with an OK for each upload. Visibility changes stay with the author. |
| Production tooling in the public repo | Keep it, under `production-batch/` and clearly labelled; or move it out. |
