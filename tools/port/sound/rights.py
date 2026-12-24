"""Writes docs/SOUND_RIGHTS.md, the list to work through before a sale: python3 -I tools/port/sound/rights.py   needs git, ffmpeg.
   What stands there is read: names and dates of the uploads from git, tags and lengths from the files, sources from tools/port/sound/owner.py and the code it names. What is not known is called not known."""
import collections, hashlib, json, os, re, subprocess
R = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', '..'); os.chdir(R)
git = lambda *a: subprocess.run(['git', *a], capture_output=True, check=True).stdout
js = lambda p: json.load(open(p, encoding='utf-8'))
def probe(p):
    d = json.loads(subprocess.run(['ffprobe', '-v', 'error', '-show_entries', 'format=duration:format_tags:stream=sample_rate,channels:stream_tags', '-of', 'json', p], capture_output=True, check=True).stdout); s = d['streams'][0]; t = {k: v for q in (d['format'].get('tags', {}), s.get('tags', {})) for k, v in q.items() if k.lower() not in ('encoder',)}
    return float(d['format']['duration']), f"{int(s['sample_rate']) // 1000} kHz, {'stereo' if s['channels'] == 2 else 'mono'}", t
own = js('godot/assets/sound/owner.json'); files = sorted(f[:-4] for f in os.listdir('snd') if f.endswith('.mp3'))
table = {m[1]: (m[2], m[3]) for m in re.finditer(r'^\| (\w+) \| [\d.]+ \| [^|]+ \| ([^|]+) \| ([^|]+) \|$', open('docs/SOUND.md', encoding='utf-8').read(), re.M)}
# ---- which file is in which recording
V = {}
for sp, body in re.findall(r"^  (\w+): \{ rate(.*?)\n(?=  \w+: \{ rate|\};)", re.search(r'export const VOICE = \{\n(.*?\};)', open('js/sndmix.js', encoding='utf-8').read(), re.S)[1].replace('};', '\n};'), re.S | re.M):
    for kind in ('roar', 'hurt', 'mutter'):
        V[sp, kind] = [(q[0], float(q[1] or 0), float(q[2] or 0)) for q in re.findall(r"\['(\w+)', [\d.]+, [\d.]+, -?[\d.]+(?:, ([\d.]+))?(?:, ([\d.]+))?\]", re.search(kind + r': \[(.*?\])\]', body, re.S)[1] + ']' )]
BIG = [0.116, 0.317, 0.464, 0.634, 0.871]; SCR = ['scream', 'scream_m2', 'scream_m3', 'scream_w1', 'scream_w2', 'scream_w3', 'scream_w4']; NONE = 'no recording: synthesised by js/audio.js'
ONE = dict(l.split('=') for l in 'gulp=gulp grab=grab carAlarm=car_alarm horn.ferry=boat_big horn.small=boat_small tier=grow levelup=level_up lose=end_defeat pvp=pvp ray=atomic swim=swim siren=police ambulance=ambulance airraid=airraid charge=nuke_charge heart=heartbeat panic=crowd_panic hum=bot_idle gormaul.die=ape_death laser=laser_init nuke.beam=nuke_laser nuke.wind=nuke_wind bot.charge=bot_charge bot.ready=bot_ready cine.impact=cine_impact cine.whoosh=cine_whoosh grab.growl=grab_growl spot.near=spot_near spot.mid=spot_mid spot.far=spot_far spot.lost=lost_you step.person=step_person pant.out=panic1 pant.run=panic2 breath=mus_breath step.any=stomp nuke=nuke_ex1+nuke_ex2+nuke_wind swallow= topple= collapse=crumble crumble=crumble'.split())
def source(name):
    base, _, k = name.partition(':'); k = int(k or 0); m = re.fullmatch(r'(.*)\.([0-4])', base); b, s = (m[1], int(m[2])) if m else (base, 0)
    if tuple(b.split('.')) in V: l = [f for f, lo, hi in V[tuple(b.split('.'))] if (not lo or BIG[s] <= lo) and (not hi or BIG[s] >= hi)]; return l[k], ''
    if b == 'cry': return SCR[k], ''
    if b == 'bones': return ('bone1', 'bone1', 'bone2', 'bone3')[k], ''
    if b == 'step.ferrox': return ('bot_step_l' if BIG[s] > 0.5 else 'bot_step_m'), ''
    f = ONE[b]; return f, NONE if not f else 'under synthesis; in one of two renderings only' if b == 'crumble' else 'over synthesis' if b in ('collapse', 'step.any') else ''
WHERE = {'roar': 'roar, and when it goes for a rival', 'hurt': 'pain; slowed down also its death (not GORMAUL)', 'mutter': 'its voice at rest', 'die': 'death'}
HEARD = dict(l.split('=') for l in '''gulp=swallowing something small|swallow=swallowing a rival|bones=eating, torn parts|grab=seizing|grab.growl=seizing, once in a while|collapse=a house comes down|crumble=walls give way|topple=a small house or part falls|cry=people in fear|carAlarm=car alarm (Survival, flattened cars)|horn.ferry=ferry|horn.small=small boats|tier=the hero reaches a new form|levelup=a goal of the story is reached|lose=end of a lost match|pvp=fighting opens|ray=heat ray, held|laser=heat ray begins|swim=swimming|siren=police|ambulance=ambulances|airraid=air-raid siren of the town|charge=atomic breath charges|nuke=atomic blast, newsreel, star|nuke.beam=atomic breath leaves the mouth|nuke.wind=atomic charge begins|heart=Survival, a hunter near; the deep|panic=crowd in fear|hum=FERROX, always|laser_=|bot.charge=FERROX charges|bot.ready=FERROX, atomic ready; hangar 9|cine.impact=titles of the story|cine.whoosh=cuts of the story|spot.near=SPOTTED, under 15 m|spot.mid=SPOTTED, 15 to 40 m|spot.far=SPOTTED, beyond 40 m|spot.lost=LOST YOU|step.person=own steps in Survival|pant.out=Survival, out of breath|pant.run=Survival, running from a hunter|breath=first atomic breath|step.any=steps of DEEPMAW, GORMAUL, SKRITCH|step.ferrox=steps of FERROX'''.split('|'))
def heard(name):
    b = re.sub(r'\.[0-4]$', '', name.split(':')[0]); p = b.split('.'); return f'{p[0].upper()}: {WHERE[p[1]]}' if p[-1] in WHERE and p[0] in ('deepmaw', 'ferrox', 'gormaul', 'skritch') else HEARD[b]
uses = collections.defaultdict(list); rows = []
for e in own:
    f, note = source(e['name']); fs = [q for q in f.split('+') if q]; rows.append((e, fs, note)); [uses[q].append(e['name']) for q in fs]
MUS = {'mus_small': 'music of a small hero', 'mus_big': 'music from R 4.6 on', 'mus_space': 'music in space', 'mus_survival': 'music of Survival', 'mus_menu': 'title screen'}
# ---- history
def added(f):
    c = git('log', '--follow', '--diff-filter=A', '--format=%h %ad', '--date=short', '--', f'snd/{f}.mp3').decode().split('\n'); return [x for x in c if x][-1]
up = {}
for l in git('ls-tree', '-r', 'a5f24df4', '--', 'snd/incoming').decode().split('\n'):
    if l.endswith('.mp3') or l.endswith('.mp3"'): up[l.split()[2]] = l.split('\t')[1].strip('"').split('/')[-1][:-4]
def blob(f): return git('hash-object', f'snd/{f}.mp3').decode().strip()
md = collections.defaultdict(list); info = {}
for f in files: b = blob(f); md[b].append(f); info[f] = (*probe(f'snd/{f}.mp3'), b)
def origin(f):
    d, fmt, tags, b = info[f]; w = table.get(f, ('', ''))[1]; name = up.get(b); same = [q for q in md[b] if q != f]
    t = f'came with the first import of the project (f2b1606, 2026-12-15); no word about it' if 'first import' in w else w if not name else f'uploaded on 2026-12-15 (a5f24df) as "{name}"'
    return t + (f'; the same file as {", ".join(same)}' if same else '') + (f'; tags: {tags}' if tags else '; no tag in the file'), 'first import' in w
MISS = 'who made it, where it is from, licence text or proof of purchase'
def frow(f): d, fmt, *_ = info[f]; n = uses.get(f, []); w = MUS.get(f) or '; '.join(dict.fromkeys(heard(x) for x in n)) or 'nowhere in the Godot version'; return f'| [ ] | snd/{f}.mp3 | {w} | {d:.1f} s, {fmt} | {len(n) + (f in MUS)} | {origin(f)[0]} | {MISS} |'
H = '| done | File | Where it is heard | Length | Recordings made of it | What is known | What is missing |\n|---|---|---|---|---|---|---|\n'
a = [f for f in files if origin(f)[1]]; b = [f for f in files if f not in a]; a.sort(key=lambda f: (not f.startswith('mus'), f)); b.sort(key=lambda f: (not f.startswith('mus'), f))
vo = js('godot/assets/story/vo/lines.json'); lines = [dict(x, who=w) for w, l in vo.items() if isinstance(l, list) for x in l if isinstance(x, dict) and x.get('f')]
def vrow(f): l = [x for x in lines if x['f'] == f]; d, fmt, tags = probe(f'godot/assets/story/vo/{f}.mp3'); return f"| [ ] | godot/assets/story/vo/{f}.mp3 | {'prologue' if f == 'p' else 'chapter ' + f[1:] if f[0] == 'c' else 'scenes'}: {len(l)} lines, spoken by {', '.join(sorted({x['who'] for x in l})) or 'not in the list'} | {d:.1f} s, {fmt} | recorded takes, cut into lines by speech recognition (da70a8f and later, 2026-12-15); {'tags: ' + str(tags) if tags else 'no tag in the file'} | who speaks, or which service made it and its terms for a sale; consent of the speakers |"
vf = sorted((f[:-4] for f in os.listdir('godot/assets/story/vo') if f.endswith('.mp3')), key=lambda f: ('pcx'.index(f[0]), int(f[1:] or 0)))
cc = [l for l in open('snd/LICENSES.md', encoding='utf-8').read().split('\n') if l.startswith('| tools/')]; clean = [r for r in rows if not r[1]]
old = js('godot/assets/sound/music_old.json')
out = f'''# Sounds: what has to be known before a sale

Written by `tools/port/sound/rights.py`; do not edit by hand above the list of the {len(own)} recordings, run it again. Nothing here is guessed: "not known" means that neither the file, nor git, nor a document of this project says it.

**How to work through it.** The game holds {len(own)} short recordings of the web version's set, but they were cut from only {len([f for f in files if uses.get(f)])} files; settling a file settles all that was made of it. So work through parts 1 to 3: {len(a)} + {len(b)} + {len(vf)} files. For each file write down who made it and where it is from, and put the licence text or the receipt beside it. What cannot be settled: take its file out of `tools/port/sound/owner.py` and run that; the game then plays the CC0 sound of the same name, where there is one.

What holds for all of parts 1 and 2: supplied by the owner, who says it may be used commercially; source and licence text to be added by the owner before a sale. **No file carries a tag that names an author, and no commit names a source or a licence.**

## 1. Least is known: {len(a)} files that came with the first import

{H}''' + '\n'.join(map(frow, a)) + f'''

## 2. Uploaded by the owner on 2026-12-15 or later: {len(b)} files

The name of the upload is known, the maker is not.

{H}''' + '\n'.join(map(frow, b)) + '''

## 3. Spoken lines

| done | File | Where it is heard | Length | What is known | What is missing |
|---|---|---|---|---|---|
''' + '\n'.join(map(vrow, vf)) + f'''

The web version has the same files in `snd/vo/`. Texts: `docs/VOICE_LINES.md`.

## 4. Settled, or nearly

| What | Where from | What is missing |
|---|---|---|
| {len(cc)} free recordings (tools/snd_src/free) | CC0 1.0; author and page of each in `snd/LICENSES.md` and `godot/LICENSES.md` | nobody has opened the pages by hand (`docs/PORT_SOUND.md`, point 3) |
| {len(clean)} of the {len(own)} recordings (swallowing a rival, parts of houses that fall) | synthesised by js/audio.js, no recording in them | nothing |
| packs cues, web, extra, parts of all others | synthesised by code of this project; clips in them from the CC0 list | nothing |
| music of the option "New music" (packs music, pieces) | written and synthesised by tools/port/sound/music.py | nothing |
| drums and low tones over the web version's music ({len([e for e in old if '.' in e['name']])} loops in music_old) | synthesised by js/score.js | nothing for themselves; they are of no use without the tracks |

## 5. Every one of the {len(own)} recordings in owner.pak, and the five tracks

Unclear ones first. "Known": 1 = part 1 of this list, 2 = part 2, own = nothing to settle.

| Recording | Made from | Known | Where it is heard | Length |
|---|---|---|---|---|
''' + '\n'.join(f"| {n} | {m} | {k} | {w} | {s} |" for k, n, m, w, s in sorted(
    [('1' if any(f in a for f in fs) else '2' if fs else 'own', e['name'], (' + '.join(f'snd/{f}.mp3' for f in fs) + (f' ({note})' if note else '')) if fs else note, heard(e['name']), f"{e['sec']:.1f} s") for e, fs, note in rows] +
    [('1' if e['name'] in a else '2', e['name'], f"snd/{e['name']}.mp3", MUS[e['name']], f"{e['sec']:.1f} s, a loop") for e in old if '.' not in e['name']], key=lambda q: ('12o'.index(q[0][0]), q[2], q[1]))) + '\n'
open('docs/SOUND_RIGHTS.md', 'w', encoding='utf-8').write(out); no = [f for f in files if not uses.get(f) and f not in MUS]; print(len(a), 'first import,', len(b), 'uploads,', len(vf), 'voices,', len(rows), 'recordings; not used:', no)
