"""Build the local Agentic C# pilot from branded slides and genuine motion captures.

No application outputs are synthesized. Freeze holds are explicitly labeled.
Narration uses the existing synthetic voice pipeline; no presenter voice cloning.
"""
import argparse
import asyncio
import hashlib
import json
import math
import re
import runpy
import textwrap
from pathlib import Path

import build_foundations as speech_pipeline
import build_intro as r
import render_privacy
import teaching_clarity
import course_pipeline as cp

UNIT = Path(__file__).resolve().parent / 'unit-00-agentic-csharp'
lesson = runpy.run_path(str(UNIT / 'lesson.py'))
r.UNIT, r.ASSETS, r.OUT = UNIT, UNIT / 'assets', UNIT / 'output'
r.SPEECH_RATE = '+0%'
r.SCENES = [dict(id=f'agentic-{i:02}', title=t, visual=v, chapter=c, actions=a, narration=n)
            for i, (t, v, c, a, n) in enumerate(lesson['LESSON'], 1)]
r.SCENES = teaching_clarity.scenes(UNIT, r.SCENES)
r.VOICE = cp.VOICE

# Seconds refer to actual, local, uninterrupted source recordings. Unneeded waits
# and setup are cut. Motion remains at its captured speed. A hold is labeled.
SHOTS = {
 'Find your way around the repository': [('orientation-repo', 2, 18, None), ('orientation-repo', 48, 8, None), ('orientation-code', 24, 22, None)],
 'Use the Microsoft Learn starting point': [('orientation-learn', 2, 17, None), ('orientation-learn', 38, 15, None)],
 'Locate the project and its hosted agent': [('orientation-foundry', 2, 12, None), ('orientation-foundry', 28, 17, None), ('orientation-foundry', 47, 8, None), ('orientation-foundry', 57, 15, None)],

 'Aspire is our starting point': [('aspire-live', 0, 17, None)],
 'Read the resource graph': [('aspire-live', 17, 18, None)],
 'Director prepares the starting fixture': [('director-live', 49, 20, (310, 230, 1300, 732))],
 "Command Center is the operator's application": [('director-live', 76, 8, None), ('retry-live', 39, 13, (640, 0, 1280, 720))],
 'Attach VS Code': [('vscode-values', 4, 30, (320, 330, 1300, 732))],
 'Stop and single-step in C sharp': [('vscode-values', 81, 8, None), ('vscode-values', 90, 18, None)],
 'Inspect the tool boundary': [('vscode-values', 120, 6, None)],
 'Inspect AI results and model exchanges': [('vscode-values', 145, 2, None), ('vscode-values', 169, 5, None), ('vscode-values', 187, 7.5, (0, 80, 1450, 816))],
 'The Hub result becomes the next context': [('vscode-values', 322, 7.8, None)],
 'The second exchange produces the answer': [('vscode-values', 210, 12, (0, 80, 1450, 816))],
 'Detach VS Code through the Director': [('vscode-values', 400, 14, (320, 330, 1300, 732))],
 'Switch debuggers without restarting the service': [('card:editors', 0, 16.5, None), ('vs-values', 134, 5.5, (320, 330, 1300, 732)), ('vs-values', 180, 10, (320, 330, 1300, 732)), ('vs-values', 236, 9.5, (250, 45, 1660, 934)), ('vs-values', 261, 4.5, (250, 45, 1660, 934)), ('vs-values', 293, 5, (250, 45, 1660, 934)), ('vs-values', 317, 6, (255, 625, 650, 366)), ('vs-values', 392, 14, (255, 625, 650, 366), 7), ('vs-values', 524, 14, (320, 340, 1300, 732))],
 'Verify the outcome at the Hub': [('retry-live', 10, 25, None), ('card:hub-checkpoint', 0, 23, None)],
 'Pause, practice, and prepare Lab 01': [('reset-live', 15, 20, None), ('reset-live', 52, 10, None), ('card:practice', 0, 26, None)],
}
# Rendering changes participate in the cache: old bordered frames must not survive.
RENDER_VERSION = 'publish-fixes-v5'
SHOTS.update(teaching_clarity.edits(UNIT).get('motion', {}))

# Editorial markers point to genuine pixels; no UI values are changed.
# Phrase anchors use the synthesized word timings, keeping highlights in sync.
# Rectangles are measured on the final 1920x1080 frame after the shot crop.
MARKERS = {
 'Context Engineering: one request, several steps': [
  ('On the left', (30,155,400,695), 13),
  ('The model receives', (950,390,240,225), 8),
  ('On the right', (1605,280,285,415), 14),
  ('Follow the bottom arrow', (685,730,1090,85), 12),
 ],
 'Inspect AI results and model exchanges': [
  ('Step one', (177,688,1370,40), 12),
 ],
 'The second exchange produces the answer': [
  ('compare Sent', (150,578,1574,75), 4),
  ('with Received', (152,688,1275,39), 6),
  ('The response text agrees', (128,322,807,40), 6),
 ],
}

def is_still(name):
    """A still shot names an image in assets: 'card:<key>' or 'deck:<n>'."""
    return ':' in name

def source_path(name):
    """Still image, a recording elsewhere in the course ('unit-01-.../assets/x.mp4'), or .build/<name>.mp4."""
    if is_still(name): return r.ASSETS/(name.replace(':','-')+'.png')
    if '/' in name: return Path(__file__).resolve().parent/name
    return r.BUILD/(name+'.mp4')

def resolve_highlights(scene):
    words=json.loads((r.ASSETS/(scene['id']+'-words.json')).read_text())
    tokens=[]
    for w in words:
        for token in re.findall(r"[a-z0-9]+",w['text'].lower()):
            tokens.append((token,w['start']))
    result=[]
    for phrase,rect,seconds in MARKERS.get(scene['title'],[]):
        wanted=re.findall(r"[a-z0-9]+",phrase.lower())
        matches=[i for i in range(len(tokens)-len(wanted)+1)
                 if [v[0] for v in tokens[i:i+len(wanted)]]==wanted]
        if not matches: raise ValueError(f'Missing marker phrase: {phrase}')
        start=round(tokens[matches[0]][1]+.3,3)
        result.append(dict(phrase=phrase,start=start,end=round(start+seconds,3),rect=rect))
    return result

def cards():
    from PIL import Image, ImageDraw, ImageFont
    checkpoint=json.loads((UNIT/'evidence/after-visual-studio.json').read_text(encoding='utf-8-sig'))
    hub,debug=checkpoint['hub'],checkpoint['debugger']
    if debug['debuggerAttached'] or not hub['reportedIsOn']: raise RuntimeError('Checkpoint failed')
    lesson['CARDS']['hub-checkpoint']=('Independent service checkpoint',
        f"Recorded API evidence; earlier detached retry\n\nL-417 reported On: {hub['reportedIsOn']}\nOverride: {hub['manualOverride']}   Revision: {hub['stateRevision']}\nProcess: {debug['processId']}\nDebugger attached: {debug['debuggerAttached']}\n\nRead-only investigation; no repair requested.")
    layout={}
    bold=lambda size: ImageFont.truetype('C:/Windows/Fonts/segoeuib.ttf', size)
    plain=lambda size: ImageFont.truetype('C:/Windows/Fonts/segoeui.ttf', size)
    for key, (title, body) in lesson['CARDS'].items():
        im = Image.open(r.ASSETS / 'signature-background.png').convert('RGB').resize((1920,1080))
        draw = ImageDraw.Draw(im)
        draw.text((95,100),title,font=bold(62),fill='#8de6ed')
        rects=[]
        if isinstance(body, str):
            size = 46
            while True:
                font = plain(size)
                box = draw.multiline_textbbox((95,235),body,font=font,spacing=22)
                if box[2] < 1820 and box[3] < 930: break
                size -= 1
                if size < 40: raise RuntimeError(f'Card overflow: {key}')
            draw.multiline_text((95,235),body,font=font,spacing=22,fill='white')
            pitch=(box[3]-235)/max(1,body.count('\n')+1)
            for i,line in enumerate(body.split('\n')):
                if line.strip(): rects.append([75,round(235+i*pitch),round(draw.textlength(line,font=font))+45,round(pitch)])
        elif 'rows' in body:
            # Term and explanation in two aligned columns; one highlight rectangle per row.
            size=body.get('size',40); y=body.get('top',240); gap=body.get('gap',26)
            column=95+max(draw.textlength(term,font=bold(size)) for term,_ in body['rows'])+45
            for term,text in body['rows']:
                lines=textwrap.wrap(text, body.get('wrap',60))
                draw.text((95,y),term,font=bold(size),fill='#8de6ed')
                for i,line in enumerate(lines): draw.text((column,y+i*(size+14)),line,font=plain(size),fill='white')
                height=len(lines)*(size+14)
                width=max(draw.textlength(line,font=plain(size)) for line in lines)
                rects.append([75,y-6,round(column+width-75+25),height+10]); y+=height+gap
            if y>900 or max(v[0]+v[2] for v in rects)>1850: raise RuntimeError(f'Card overflow: {key}')
            if body.get('footer'): draw.text((95,max(y+20,body.get('footer_y',0))),body['footer'],font=plain(size),fill='#ffd54f')
        else:
            # Simple authored diagram: labeled boxes and arrows (not application output).
            for name,(x,y,w,h,label,fill) in body['boxes'].items():
                draw.rounded_rectangle((x,y,x+w,y+h),radius=18,fill=fill,outline='#8de6ed',width=3)
                lines=label.split('\n')
                for i,line in enumerate(lines):
                    font=bold(34) if i==0 else plain(27)
                    draw.text((x+w/2,y+h/2+(i-(len(lines)-1)/2)*42),line,font=font,fill='white',anchor='mm')
                rects.append([x-10,y-10,w+20,h+20])
            for (x0,y0,x1,y1,label) in body.get('arrows',[]):
                draw.line((x0,y0,x1,y1),fill='#ffd54f',width=5)
                angle=math.atan2(y1-y0,x1-x0)
                for turn in (2.6,-2.6): draw.line((x1,y1,x1+22*math.cos(angle+turn),y1+22*math.sin(angle+turn)),fill='#ffd54f',width=5)
                if label: draw.text(((x0+x1)/2,(y0+y1)/2-24),label,font=plain(26),fill='#ffd54f',anchor='mm')
            for (x,y,text,size) in body.get('notes',[]): draw.text((x,y),text,font=plain(size),fill='white')
        layout[key]=rects
        if key=='platform':
            # The slide brings its own signature; crop it out so the card shows exactly one.
            source=Image.open(r.ASSETS/'deck-15.png').convert('RGB').resize((1920,1080)).crop((200,20,1720,935))
            source.thumbnail((860,520))
            im.paste(source,(985,330))
        im.save(r.ASSETS / f'card-{key}.png')
    (r.ASSETS/'card-layout.json').write_text(json.dumps(layout,indent=1),encoding='utf-8')

def render():
    timeline, cues, clips, script = [], [], [], []
    position = 0
    for num, s in enumerate(r.SCENES,1):
        audio = r.ASSETS / (s['id']+'.mp3')
        expected_voice=hashlib.sha256((r.VOICE+r.SPEECH_RATE+s['narration']).encode()).hexdigest()
        if (r.ASSETS/(s['id']+'-voice.sha256')).read_text()!=expected_voice:
            raise RuntimeError(f"Stale narration for {s['title']}; run --phase audio first")
        shots = SHOTS.get(s['title'])
        anchors = teaching_clarity.edits(UNIT).get('motion_anchors', {}).get(s['id'])
        if shots:
            anchors = anchors or [None] * len(shots)
            timing = []
            for shot, anchor in zip(shots, anchors, strict=True):
                item = dict(seconds=shot[2], hold=shot[4] if len(shot)>4 else 0, still=is_still(shot[0]))
                if anchor:
                    item['narration_anchor'] = anchor
                timing.append(item)
            timing = teaching_clarity.timed_shots(UNIT, s, timing)
            shots = [[shot[0], shot[1], t['seconds'], shot[3], t.get('hold',0)] for shot,t in zip(shots,timing)]
        # Optional fifth field holds the final genuine frame for explanation.
        # Every such hold is labeled; motion is never slowed or synthesized.
        motion_total = sum(x[2] + (x[4] if len(x) > 4 else 0) for x in shots) if shots else 0
        length = math.ceil((r.duration(audio)+1.2)*15)/15
        inputs, filters = [], []
        highlights = resolve_highlights(s) + teaching_clarity.phrase_markers(UNIT, s)
        if shots:
            # The hold label moves to a free corner when a highlight shown during the hold would sit under it.
            label_at, tail_label_at, moved = teaching_clarity.pause_labels(
                [dict(seconds=x[2], hold=x[4] if len(x) > 4 else 0, label=bool(x[4] if len(x) > 4 else 0) and not is_still(x[0])) for x in shots],
                highlights, length, tail=not is_still(shots[-1][0]),
                override=teaching_clarity.edits(UNIT).get('pause_label', {}).get(s['id']))
            for index, corner, note in moved:
                print(f"Pause label {s['id']} {'tail' if index == 'tail' else 'shot ' + str(index)}: {corner}{' (' + note + ')' if note else ''}", flush=True)
            for i,shot in enumerate(shots):
                name,start,seconds,crop,*extra = shot
                hold = extra[0] if extra else 0
                if is_still(name):
                    inputs += ['-loop','1','-framerate','15','-t',str(seconds+hold),'-i',source_path(name)]
                else:
                    inputs += ['-ss',str(start),'-t',str(seconds),'-i',source_path(name)]
                cut = 'scale=1920:1080,' if is_still(name) else render_privacy.source_filters(source_path(name), start, seconds)
                cut += f'crop={crop[2]}:{crop[3]}:{crop[0]}:{crop[1]},' if crop else ''
                hold_filter = (f",tpad=stop_mode=clone:stop_duration={hold},drawtext=fontfile=sans.ttf:text='Paused for explanation':fontcolor=white:fontsize=24:box=1:boxcolor=0x222222:{label_at[i]}:enable='gte(t,{seconds})'" if hold and not is_still(name) else '')
                filters.append(f'[{i}:v]{cut}scale=1920:1080:force_original_aspect_ratio=decrease,pad=1920:1080:(ow-iw)/2:(oh-ih)/2:color=0x141122,setsar=1,fps=15,setpts=PTS-STARTPTS{hold_filter}[v{i}]')
            labels=''.join(f'[v{i}]' for i in range(len(shots)))
            filters.append(f'{labels}concat=n={len(shots)}:v=1:a=0,tpad=stop_mode=clone:stop_duration={max(0, length-motion_total)}[base]')
            ninputs=len(shots)
        else:
            kind,key=s['visual'].split(':')
            source=r.ASSETS/f'{kind}-{key}.png'
            if not source.exists(): raise RuntimeError(f'Missing source: {source}')
            inputs=['-loop','1','-framerate','15','-i',source]
            filters.append('[0:v]scale=1920:1080:force_original_aspect_ratio=decrease,pad=1920:1080:(ow-iw)/2:(oh-ih)/2:color=0x141122,setsar=1[base]')
            ninputs=1
        vf='[base]null'
        for h in highlights:
            x,y,w,hgt=h['rect']
            vf+=f",drawbox=x={x}:y={y}:w={w}:h={hgt}:color=0xffd54f:thickness=4:enable='between(t,{h['start']},{h['end']})'"
        if shots and length>motion_total and not is_still(shots[-1][0]):
            vf+=f",drawtext=fontfile=sans.ttf:text='Paused for explanation':fontcolor=white:fontsize=24:box=1:boxcolor=0x222222:{tail_label_at}:enable='gte(t,{motion_total})'"
        filters.append(vf+'[out]')
        clip=r.BUILD/(s['id']+'.mp4')
        digest=hashlib.sha256(json.dumps([RENDER_VERSION,s,SHOTS.get(s['title']),length,filters,highlights, hashlib.sha256(source.read_bytes()).hexdigest() if not shots else [hashlib.sha256(source_path(x[0]).read_bytes()).hexdigest() for x in shots if is_still(x[0])]]).encode()).hexdigest()
        stamp=clip.with_suffix('.sha256')
        if not clip.exists() or not stamp.exists() or stamp.read_text()!=digest:
            r.run('ffmpeg','-y','-v','error',*inputs,'-i',audio,'-filter_complex',';'.join(filters),'-map','[out]','-map',f'{ninputs}:a','-af','adelay=300:all=1,apad','-t',length,'-c:v','libx264','-preset','veryfast','-crf','21','-pix_fmt','yuv420p','-c:a','aac','-b:a','128k','-ar','48000','-ac','2',clip)
            stamp.write_text(digest)
        clips.append(clip)
        timeline.append({**s,'start':position,'end':position+length,'motionShots':shots,'highlights':highlights})
        script.append(f"## {r.srt_time(position)}–{r.srt_time(position+length)} | {s['title']}\n\n**Screen:** {s['actions']}\n\n**Source:** `{s['visual']}`; motion edits: `{shots}`. Holds are labeled.\n\n**Narration:** {s['narration']}\n")
        words=json.loads((r.ASSETS/(s['id']+'-words.json')).read_text())
        cues += cp.cues(s['narration'], words, position)
        position+=length
        print(f'Rendered {num}/{len(r.SCENES)}: {length:.1f}s',flush=True)
    srt=r.OUT/'agentic-csharp-unit-00.en.srt'
    srt.write_text('\n\n'.join(f'{i}\n{r.srt_time(a)} --> {r.srt_time(b)}\n{t}' for i,(a,b,t) in enumerate(cues,1))+'\n',encoding='utf-8')
    (r.OUT/'agentic-csharp-unit-00.en.vtt').write_text('WEBVTT\n\n'+'\n\n'.join(f'{r.srt_time(a).replace(",",".")} --> {r.srt_time(b).replace(",",".")}\n{t}' for a,b,t in cues),encoding='utf-8')
    chapters=[s for s in timeline if s['chapter']]
    meta=[';FFMETADATA1','title=Agentic C# - Unit 00','artist=' + cp.ARTIST]
    for i,s in enumerate(chapters):
        end=chapters[i+1]['start'] if i+1<len(chapters) else position
        meta+=['[CHAPTER]','TIMEBASE=1/1000',f'START={round(s["start"]*1000)}',f'END={round(end*1000)}','title='+s['chapter']]
    (r.BUILD/'agentic-chapters.txt').write_text('\n'.join(meta),encoding='utf-8')
    (r.BUILD/'agentic-concat.txt').write_text('\n'.join(f"file '{p.name}'" for p in clips))
    r.run('ffmpeg','-y','-v','error','-f','concat','-safe','0','-i','agentic-concat.txt','-c','copy','agentic-joined.mp4')
    cp.master(r.run,'agentic-joined.mp4',srt,'agentic-chapters.txt',r.OUT/'agentic-csharp-unit-00-rough-cut.mp4')
    (r.OUT/'timeline.json').write_text(json.dumps(timeline,indent=2),encoding='utf-8')
    (r.OUT/'chapters.txt').write_text('\n'.join(r.srt_time(s['start']).split(',')[0]+' '+s['chapter'] for s in chapters))
    (UNIT/'shooting-script.md').write_text('# Agentic C# — Unit 00 shooting script\n\nTiming follows the rendered edit. Real motion is at captured speed; cuts omit waits, and freeze holds are labeled. Synthetic narration is a review voice, not Alon\'s voice. Debug timeouts and the successful detached retry are separate requests.\n\n'+'\n'.join(script),encoding='utf-8')
    print(f'Complete: {position/60:.2f} minutes',flush=True)

if __name__=='__main__':
    parser=argparse.ArgumentParser();parser.add_argument('--phase',choices=['audio','video','all'],default='all');args=parser.parse_args()
    r.ASSETS.mkdir(exist_ok=True);r.OUT.mkdir(exist_ok=True)
    if args.phase in ['audio','all']: cp.speech(r.SCENES, r.ASSETS)
    if args.phase in ['video','all']: cards();render()
