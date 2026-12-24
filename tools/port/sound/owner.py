"""The owner's own recordings (snd/*.mp3) as the first choice of the Godot version: python3 -I tools/port/sound/owner.py   needs git, ffmpeg.   -> godot/assets/sound/owner.pak + .json, the same form as bake.js
   What the web version makes of them (five sizes, takes, rooms off) was rendered once by its own sound engine (bake.js cues, voices, steps, beds, extra); those renderings lie in git and are taken from there byte for byte.
   The rest is cut here from the files, where the web version cuts them (js/sndbank.js, js/sndmix.js START and CIRCLE).
   SoundBank reads this pack before all others: what is in it is played first, the CC0 recordings of the same name are variants beside it (breaking, eating, the crowd) or silent (voices, steps, signals)."""
import json, os, re, subprocess, tempfile
ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', '..'); OUT = os.path.join(ROOT, 'godot/assets/sound'); TMP = tempfile.mkdtemp()
VOICES, REST = 'e86e9b1e', '3e0d8b1d^'   # the last commits whose packs were made from snd/
FROM = [(VOICES, 'voices', r'\w+\.(roar|hurt|mutter)', None), (VOICES, 'steps', r'step\.\w+', None), (REST, 'cues', 'gulp|swallow|bones|grab|crumble|collapse|topple|carAlarm|tier|levelup|lose|pvp', None), (REST, 'cues', 'scream', 'cry'), (REST, 'cues', 'boatHorn', 'horn.ferry'),
        (REST, 'beds', 'ray|swim|siren|ambulance|airraid|charge', None), (REST, 'beds', 'heartbeat', 'heart'), (REST, 'beds', 'crowd', 'panic'), (REST, 'beds', 'ferrox', 'hum'), (REST, 'extra', 'nuke', None)]
rows, blob = [], b''
def git(ref, name): return subprocess.run(['git', '-C', ROOT, 'show', f'{ref}:godot/assets/sound/{name}'], capture_output=True, check=True).stdout
def put(name, data, row): 
    global blob
    rows.append({'name': name, 'at': len(blob), 'len': len(data), **{k: row[k] for k in ('m', 'sec', 'loop') if k in row}}); blob += data
for ref, pack, want, new in FROM:
    raw = git(ref, pack + '.pak')
    for e in json.loads(git(ref, pack + '.json')):
        base, _, take = e['name'].partition(':'); m = re.fullmatch(rf'({want})(\.[0-4])?', base)
        if m: put((new + (m.group(m.lastindex) if base.endswith(('.0', '.1', '.2', '.3', '.4')) else '') if new else base) + (':' + take if take else ''), raw[e['at']:e['at'] + e['len']], e)
def cut(name, f, a=0, l=None, out=0.05, speed=1, circle=None, ch='1'):
    """a, l: from, length (s); out: fade at the end; circle: (from, to, crossfade), a loop without a seam"""
    o = os.path.join(TMP, 'a.ogg'); i = os.path.join(ROOT, 'snd', f + '.mp3')
    if circle: p, q, x = circle; flt = f'[0:a]aresample=48000,asplit[u][v];[u]atrim={p}:{q},asetpts=N/SR/TB[b];[v]atrim={max(0, p - x)}:{p},asetpts=N/SR/TB,adelay={int(1000 * (q - p - x))}:all=1,afade=t=in:st={q - p - x}:d={x}:curve=qsin[h];[b]afade=t=out:st={q - p - x}:d={x}:curve=qsin[c];[c][h]amix=inputs=2:normalize=0:duration=first'
    else:
        l = l or float(subprocess.run(['ffprobe', '-v', 'error', '-show_entries', 'format=duration', '-of', 'csv=p=0', i], capture_output=True, text=True).stdout) - a
        flt = f'[0:a]aresample=48000,atrim={a}:{a + l},asetpts=N/SR/TB,asetrate={int(48000 * speed)},aresample=48000,afade=t=in:d=0.004,afade=t=out:st={l / speed - out}:d={out}'
    peak = float(re.search(r'max_volume: (\S+)', subprocess.run(['ffmpeg', '-hide_banner', '-i', i, '-filter_complex', flt + ',volumedetect', '-ac', ch, '-f', 'null', '-'], capture_output=True, text=True).stderr).group(1))
    subprocess.run(['ffmpeg', '-v', 'error', '-y', '-i', i, '-filter_complex', flt + f',volume={-1 - peak}dB', '-ac', ch, '-map_metadata', '-1', '-c:a', 'libvorbis', '-q:a', '5', o], check=True)
    s = subprocess.run(['ffmpeg', '-hide_banner', '-nostats', '-i', o, '-af', 'apad=pad_dur=0.5,ebur128=framelog=verbose:metadata=1,ametadata=print:file=-', '-f', 'null', '-'], capture_output=True, text=True).stdout
    sec = float(subprocess.run(['ffprobe', '-v', 'error', '-show_entries', 'format=duration', '-of', 'csv=p=0', o], capture_output=True, text=True).stdout); w = r'r128\.S=(\S+)' if circle else r'r128\.M=(\S+)'
    put(name, open(o, 'rb').read(), {'m': round(max(float(v) for v in re.findall(w, s) if v != 'nan'), 1), 'sec': round(sec, 3), **({'loop': 0} if circle else {})})
for s, r in enumerate((1.35, 1.12, 1, 0.87, 0.72)): cut(f'gormaul.die.{s}:0', 'ape_death', speed=r)
for s, r in enumerate((1.14, 1.04, 0.97, 0.88, 0.765)): cut(f'bones.{s}:3', 'bone3', speed=r)   # the old renderings hold bone1 twice and bone2, never bone3
cut('nuke.beam', 'nuke_laser', out=0.3); cut('laser', 'laser_init'); cut('cine.impact', 'cine_impact'); cut('cine.whoosh', 'cine_whoosh'); cut('bot.ready', 'bot_ready'); cut('bot.charge', 'bot_charge', out=0.2); cut('nuke.wind', 'nuke_wind', out=0.2); cut('grab.growl', 'grab_growl', l=3.2, out=0.8)
for d in ('near', 'mid', 'far'): cut('spot.' + d, 'spot_' + d, l=11 if d != 'far' else 12, out=1.6) if d != 'mid' else cut('spot.mid', 'spot_mid', out=1.6)
cut('spot.lost', 'lost_you', out=0.5); cut('step.person', 'step_person'); cut('horn.small', 'boat_small', a=0.12)
cut('breath', 'mus_breath', ch='2')   # not mus_: the option "New music" leaves it alone
cut('pant.out', 'panic1', circle=(0.1, 7.3, 0.1)); cut('pant.run', 'panic2', circle=(0.35, 7.7, 0.15))
open(os.path.join(OUT, 'owner.pak'), 'wb').write(blob); open(os.path.join(OUT, 'owner.json'), 'w').write('[\n' + ',\n'.join(json.dumps(r) for r in rows) + '\n]\n')
print(len(rows), 'sounds', f'{len(blob) / 1048576:.1f} MB'); print(' '.join(sorted({r['name'].split(':')[0] for r in rows if not re.search(r'\.[1-4]$', r['name'].split(':')[0])})))
