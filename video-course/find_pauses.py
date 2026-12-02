"""List pauses in the synthetic narration that fall inside a phrase rather than at punctuation.

A gap between two spoken words is reported when it is longer than --gap seconds (default 0.18) and the
narration has no punctuation there (no . , ; : ? ! or dash after the first word; read through the word offsets). Gaps inside a known multi-word name
(Microsoft Learn, Durable Task, ...) are marked NAME, and gaps right after a linking word (the, our, in, ...)
are marked LINK: those are the ones a listener hears as a break in the middle of a term or phrase.
--names-only lists just those two kinds (the author's review of Lab 15 on 2 Dec 2026 confirmed that a
breath between clauses is fine and a split term is not). Timings come from assets/<scene>-words.json, which the voicing step writes.

Run from video-course:  python -X utf8 find_pauses.py unit-15-durable-recovery [--gap 0.18] [--names-only]
"""
import argparse
import json
import re
from pathlib import Path

NAMES = ['Microsoft Learn', 'Microsoft Foundry', 'Microsoft Entra', 'Microsoft three six five', 'Durable Task',
         'Durable Functions', 'Durable Task Scheduler', 'Azure Functions', 'Agent Framework', 'Command Center',
         'Demo Director', 'Energy Hub', 'Work IQ', 'Foundry hosted', 'Functions worker', 'Configure Durable Agents',
         'Recovery Orchestration', 'Recovery Activities', 'Recovery Tools', 'As AI Agent', 'Lights On Reported',
         'L four seventeen', 'W O eight seven three two', 'Awaiting Approval', 'Your First Agent',
         'Reported by a Client', 'Why question', 'function call', 'consulted-peer block', 'Microsoft three six five',
         'Visual Studio Code', 'Visual Studio', 'A S P dot net Core', 'Command Center demo', 'Foundry Toolkit']
# A pause right after one of these words breaks a phrase: the word needs what follows it.
LINKING = {'the', 'a', 'an', 'our', 'your', 'their', 'its', 'my', 'this', 'that', 'these', 'those', 'in', 'on',
           'of', 'to', 'for', 'with', 'at', 'by', 'from', 'into', 'and', 'or', 'is', 'are', 'was', 'open'}


def words(text):
    return re.findall(r"[a-z0-9']+", text.lower())


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument('unit')
    parser.add_argument('--gap', type=float, default=0.18)
    parser.add_argument('--names-only', action='store_true')
    args = parser.parse_args()
    unit = Path(args.unit)
    timeline = {s['id']: s for s in json.loads((unit / 'output/timeline.json').read_text(encoding='utf-8'))}
    names = [words(n) for n in NAMES]
    found = 0
    for scene_id, scene in timeline.items():
        path = unit / 'assets' / f'{scene_id}-words.json'
        if not path.exists():
            continue
        spoken = json.loads(path.read_text(encoding='utf-8'))
        tokens = [words(w['text']) for w in spoken]
        narration = scene.get('narration', '')
        for i in range(len(spoken) - 1):
            first, second = spoken[i], spoken[i + 1]
            gap = second['start'] - first['end']
            # The timing words carry no punctuation; the narration text between the two words' offsets does.
            between = narration[first['offset']:second['offset']]
            if gap < args.gap or re.search(r'[.,;:?!—–]| - ', between):
                continue
            # Is this boundary inside a known name? Look at a window of words around it.
            flat, owner = [], []
            for j in range(max(0, i - 4), min(len(spoken), i + 5)):
                for t in tokens[j]:
                    flat.append(t); owner.append(j)
            inside = False
            for name in names:
                for k in range(len(flat) - len(name) + 1):
                    if flat[k:k + len(name)] == name and owner[k] <= i < owner[k + len(name) - 1]:
                        inside = True
            linking = words(first['text'])[-1:] in ([w] for w in LINKING) if words(first['text']) else False
            if args.names_only and not (inside or linking):
                continue
            found += 1
            context = ' '.join(w['text'] for w in spoken[max(0, i - 4):i + 1]) + ' ‖ ' + \
                ' '.join(w['text'] for w in spoken[i + 1:i + 5])
            at = scene['start'] + 0.3 + first['end']
            print(f"{'NAME ' if inside else 'LINK ' if linking else '     '}{scene_id:28} {int(at // 60)}:{at % 60:05.2f}  gap {gap:.2f}s  {context}")
    print(f'{found} pause(s) at or above {args.gap:.2f}s inside phrases')


if __name__ == '__main__':
    main()
