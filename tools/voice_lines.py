#!/usr/bin/env python3
"""Builds the voice recording scripts from docs/STORY_SCRIPT.md.
Writes docs/VOICE_LINES.md (one numbered list per voice, in recording order) and snd/vo/lines.json (voice -> [{id, text, where}]).
Each voice is recorded as ONE mp3, the lines read in order with a pause between them; tools/split_vo.py cuts it up by the pauses.
The voices are JAPANESE (tools/voice_ja.json: voice -> {English line: Japanese line}); the English line stays on screen as the subtitle.
A line with no Japanese yet is listed at the end of the run and left out of the recording scripts, so the counts still match."""
import re, json, os, collections
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
src = open(os.path.join(ROOT, 'docs/STORY_SCRIPT.md'), encoding='utf-8').read()
JA = json.load(open(os.path.join(ROOT, 'tools/voice_ja.json'), encoding='utf-8'))

VOICES = collections.OrderedDict([
    ('narrator', ('The newsreel narrator', 'Male, 1950s newsreel announcer. Brisk, cheerful, official. Never an exclamation mark in the voice: he reports the end of the world like a boat show.')),
    ('dispatch', ('Police dispatcher', 'Female, calm, tired, over a radio. Procedure first, disbelief second.')),
    ('officer_a', ('Police officer A (units 12 and 9)', 'Male, 30s, radio. Trying to sound professional about something that is not in the manual.')),
    ('officer_b', ('Police officer B (unit 7)', 'Male or female, older, radio. Deadpan. Has already decided to retire.')),
    ('hospital', ('Hospital PA and staff', 'Female, soft, sing-song public-address voice. Says alarming things soothingly. Staff lines (nurse, guard, medic) in the same session, a little more hurried.')),
    ('military', ('Military radio and base PA', 'Male, clipped, radio. Command, posts, tower, sonar room and the control ship: one voice is fine, or vary it slightly per call sign.')),
    ('ferrox', ('FERROX, the machine', 'Robotic, flat, slow. Reads status reports. No emotion at all, even when it is on fire.')),
    ('news', ('News anchor', 'Mid-Atlantic radio newsreader. Authoritative, slightly too calm. Weather and shipping forecast lines in the same voice, flatter.')),
    ('beach', ('Beach and boardwalk voices', 'Mixed bag: a beach radio DJ, a lifeguard on a megaphone, a carnival barker, a mother, a man, a trawler skipper. One actor doing voices is fine.')),
])
TAG2VOICE = {'DISPATCH': 'dispatch', 'UNIT 12': 'officer_a', 'UNIT 9': 'officer_a', 'OFFICER': 'officer_a', 'UNIT 7': 'officer_b', 'PA': 'hospital', 'NURSE': 'hospital', 'GUARD': 'hospital', 'MEDIC': 'hospital',
             'FERROX': 'ferrox', 'NEWS': 'news', 'WEATHER': 'news', 'SHIPPING': 'news', 'BEACH RADIO': 'beach', 'LIFEGUARD': 'beach', 'BARKER': 'beach', 'MOTHER': 'beach', 'MAN': 'beach', 'TRAWLER': 'beach', 'NATURE NOTE': 'narrator'}
MIL = ['COMMAND', 'POST', 'HELO', 'GATE', 'FUEL DEPOT', 'TOWER', 'CONTROL', 'OBSERVER', 'BASE PA', 'FERROX CONTROL', 'ENGINEER', 'SONAR']
# lines already spoken by the game's own police code (js/police.js), so the recordings can replace its captions
EXTRA = [('officer_a', 'c3', 'police.js', 'Freeze! Police!'), ('officer_a', 'c3', 'police.js', 'Visual on the suspect!'), ('officer_a', 'c3', 'police.js', 'Shots fired! Suspect is right here!'), ('officer_b', 'c3', 'police.js', 'I have eyes on it! Send everyone!'),
         ('officer_b', 'c3', 'police.js', 'On scene. Searching on foot.'), ('officer_a', 'c3', 'police.js', 'Responding, lights and siren.'), ('officer_b', 'c3', 'police.js', 'En route to assist.'),
         ('dispatch', 'c3', 'police.js', 'All units, reports of an animal attack near the beach.'), ('dispatch', 'c3', 'police.js', 'Multiple callers. Something is eating people.'), ('dispatch', 'c3', 'police.js', 'Officer down. All units, officer down!'), ('dispatch', 'c3', 'police.js', 'All units, suspect lost. Resume patrol.')]

def sec_key(title):
    m = re.match(r'^(P|\d+) ·', title)
    if m: return 'p' if m.group(1) == 'P' else 'c' + m.group(1)
    m = re.match(r'^Cut-scene (\d+)', title)
    return 'x' + m.group(1) if m else None

out = collections.OrderedDict((v, []) for v in VOICES); skipped = collections.Counter()
key = None; sub = ''
for ln in src.split('\n'):
    m = re.match(r'^## (.*)', ln)
    if m: key = sec_key(m.group(1)); sub = ''; continue
    if key is None: continue
    m = re.match(r'^\*\*([^*:]+):?\*\*', ln)
    if m: sub = m.group(1).strip().lower()
    table = ln.startswith('|')
    spans = re.findall(r'`([^`]+)`', ln)
    if not spans: continue
    note = ''
    mm = re.search(r'`\s*\(([^)]*)\)\s*$', ln)
    if mm: note = mm.group(1)
    if table and 'Card:' in ln: skipped['title cards'] += len(spans); continue
    for sp in spans:
        t = re.match(r"^([A-Z][A-Z0-9 .'\-]{1,24}):\s+(.*)$", sp)
        if t:
            tag, text = t.group(1), t.group(2); voice = TAG2VOICE.get(tag) or ('military' if any(tag.startswith(x) for x in MIL) else None)
            if not voice: skipped['unknown tag ' + tag] += 1; continue
            if tag == 'NATURE NOTE': text = text
            out[voice].append((key, tag.lower(), text, note)); continue
        if re.search(r'[(){}=_/]|\.js\b', sp): skipped['code references'] += 1; continue
        # untagged: what the narrator reads
        if key in ('c12', 'c13', 'x5', 'x6'): skipped['silent intertitles (chapters 12-13, by design)'] += 1; continue
        if key == 'x7': skipped['credits roll'] += 1; continue
        if sub.startswith('title card') or sub.startswith('hero card'): skipped['title cards'] += 1; continue
        if sub.startswith('tip'): skipped['tips (on-screen hints)'] += 1; continue
        if sub.startswith('countdown'):
            for w in sp.split('·'): out['military'].append((key, 'countdown', w.strip().capitalize() + '.', 'the count before the test'))
            continue
        if sub.startswith('ambient') and key in ('c9', 'c10', 'c11'): out['news'].append((key, 'ticker', sp, note)); continue
        if re.fullmatch(r"[A-Z0-9 ·:.'\-]+", sp) and not table and not sub.startswith('opening'): skipped['labels in capitals'] += 1; continue
        where = sub.split(' ')[0] if sub else ('scene' if table else 'line')
        out['narrator'].append((key, where, sp, note))
for v, k, w, text in EXTRA: out[v].append((k, w, text, 'already in the game as a caption'))

def speak(text):   # what to read aloud: captions use symbols a voice should not read
    t = text.replace(' · ', ', ').replace('·', ',').replace('"', '"')
    t = re.sub(r'\bR (\d)', r'radius \1', t); t = re.sub(r'(\d+(?:\.\d+)?) m\b', r'\1 meters', t); t = re.sub(r'(\d+) cm\b', r'\1 centimeters', t)
    if not re.search(r'[a-z]', t):   # a line in capitals is read as a sentence (the caption keeps its capitals)
        t = re.sub(r'(^|[.!?:] +)([a-z])', lambda m: m.group(1) + m.group(2).upper(), t.lower())
        for n in ['Ferrox', 'Deepmaw', 'Gormaul', 'Skritch', 'Pacific', 'Earth', 'Sun', 'Fort Calder', 'St. Mercy', 'Hangar', 'Bright Tomorrow Newsreel', 'PM', 'AM']: t = re.sub(r'\b' + re.escape(n) + r'\b', n, t, flags=re.I)
    return t
data = collections.OrderedDict(); md = ['# DEEPMAW voice lines', '',
    'All voices are **Japanese**; the English under each line is the subtitle the game shows and is not read. Use a Japanese voice in the generator and paste `docs/voice_<voice>.txt` (Japanese only).', '',
    'One recording per voice. Read the numbered lines **in order**, one take per line, with a clear pause of **about 2 seconds of silence between lines** (and no pause that long inside a line). Do not read the numbers. Save each voice as one MP3 named as shown and drop it in `snd/vo/`. `tools/split_vo.py` cuts each file at the pauses and matches piece N to line N, so the order and the count must match: if a line is skipped or read twice, tell me which, or re-record that voice.', '',
    'Generated by `tools/voice_lines.py` from `docs/STORY_SCRIPT.md`; do not edit by hand. Lines are grouped by chapter (`p` prologue, `c3` chapter 3, `x1` cut-scene 1).', '']
total = 0; missing = []
for v, (name, direction) in VOICES.items():
    seen = set(); rows = []
    for (k, w, text, note) in out[v]:
        sp = speak(text)
        if sp.lower() in seen: continue
        seen.add(sp.lower()); ja = (JA.get(v) or {}).get(sp)
        if not ja: missing.append((v, sp)); continue
        rows.append({'id': f'{v}_{len(rows) + 1:03d}', 'ja': ja, 'text': sp, 'caption': text, 'ch': k, 'where': w, 'note': note})
    data[v] = rows; total += len(rows)
    md += [f'## {name}', '', f'**File:** `snd/vo/{v}.mp3` · **Lines:** {len(rows)}', '', f'**Direction:** {direction}', '']
    last = None
    for i, r in enumerate(rows):
        if r['ch'] != last: last = r['ch']; md += ['', f'*{last}*', '']
        md.append(f"{i + 1}. {r['ja']}  \n   *{r['text']}*")
    md.append('')
md += ['## Not voiced', '', 'Left as on-screen text only: ' + '; '.join(f'{k} ({n})' for k, n in skipped.items()) + '.', '']
os.makedirs(os.path.join(ROOT, 'snd/vo'), exist_ok=True)
open(os.path.join(ROOT, 'docs/VOICE_LINES.md'), 'w', encoding='utf-8').write('\n'.join(md))
json.dump(data, open(os.path.join(ROOT, 'snd/vo/lines.json'), 'w', encoding='utf-8'), indent=1, ensure_ascii=False)
for v, rows in data.items():
    open(os.path.join(ROOT, f'docs/voice_{v}.txt'), 'w', encoding='utf-8').write('\n\n'.join(r['ja'] for r in rows) + '\n')
print('total', total, {v: len(r) for v, r in data.items()}); print('skipped', dict(skipped))
if missing: print('NO JAPANESE YET (left out):', *[f'  {v}: {t}' for v, t in missing], sep='\n')
