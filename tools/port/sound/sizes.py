"""Does a sound follow the size of the monster? python3 -I tools/port/sound/sizes.py <out dir> [--cues=a,b] [--away=1] [--old=dir]    needs the built game, numpy, ffmpeg.
   Plays each sound alone through the real buses (demo/sound_play.tscn --scene=sizes) for a hero of 3 ft, 60 ft, 750 ft and 1 mile and measures: LUFS (loudest 0.4 s), peak, length (until it stays 30 dB under its loudest 20 ms), the frequency below which half of the energy above 25 Hz lies, and what lies between 25 and 90 Hz.
   Marks what does not follow: a larger one that is shorter, higher or more than 1.5 LU quieter. --old: a directory of an earlier run, to print before and after."""
import json, os, re, subprocess, sys, numpy as np
R = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', '..'); T = sys.argv[1]; os.makedirs(T, exist_ok=True); G = os.environ.get('GODOT', 'godot'); arg = {k: v for k, v in (a[2:].split('=', 1) for a in sys.argv[2:] if '=' in a)}
SIZES = [('3 ft', 0.398), ('60 ft', 7.95), ('750 ft', 99.4), ('1 mile', 699.7)]
CUES = ['hit'] + arg.get('cues', 'step.deepmaw,step.ferrox,ground.street,hit,bite,chomp,tear,down,thud,quake,splash,bigsplash,wade,gulp,swallow,bones,grab,crunch,eat.deepmaw,collapse,crumble,topple,impact,debris,metal,steel,shatter,boom,explode,blast,whirl,dash,jump,whoosh,getup,runoff,deepmaw.roar,deepmaw.hurt,gormaul.roar,treefall,crash').replace('hit,', '').split(','); TAKES = int(arg.get('takes', 1)); CUES = CUES * TAKES; EV = 4.5; SR = 48000
def run(i):
    n, r = SIZES[i]; return subprocess.Popen(['xvfb-run', '-a', G, '--path', R + '/godot', '--rendering-driver', 'opengl3', '--resolution', '64x64', '--fixed-fps', '30', '--write-movie', f'{T}/{i}.avi', 'demo/sound_play.tscn', '--', '--scene=sizes', f'--r={r}', '--cues=' + ','.join(CUES), f'--every={EV}', '--away=' + arg.get('away', '1')], stdout=open(f'{T}/{i}.log', 'w'), stderr=subprocess.STDOUT)   # the film writer keeps sound and picture in step; without a sound card the audio clock of a running game slips
if '--read' not in sys.argv: [p.wait(120 + EV * len(CUES) * 2) for p in [run(i) for i in range(4)]]
def lufs(x):
    p = subprocess.run(['ffmpeg', '-hide_banner', '-nostats', '-f', 'f32le', '-ar', str(SR), '-ac', '1', '-i', '-', '-af', 'ebur128=metadata=1,ametadata=print:file=-', '-f', 'null', '-'], input=np.concatenate([x, np.zeros(SR // 2, np.float32)]).astype(np.float32).tobytes(), capture_output=True).stdout.decode(); return max([float(v) + 3 for v in re.findall(r'\.M=(\S+)', p) if v != 'nan'] or [-99])   # both speakers
out = {}
for i in range(4):
    x = np.frombuffer(subprocess.run(['ffmpeg', '-v', 'error', '-i', f'{T}/{i}.avi', '-af', 'pan=mono|c0=0.5*c0+0.5*c1', '-f', 'f32le', '-ar', str(SR), '-'], capture_output=True).stdout, np.float32); marks = re.findall(r'MARK (\S+) ([\d.]+) (\w+)', open(f'{T}/{i}.log', errors='replace').read()); print(SIZES[i][0], re.findall(r'BIG .*', open(f'{T}/{i}.log', errors='replace').read())[:1], len(marks), 'sounds')
    starts = [float(m[1]) for m in marks]
    for q, (name, t, ok) in enumerate(marks):
        a = int(starts[q] * SR); z = int((starts[q + 1] - 0.1) * SR) if q + 1 < len(starts) else a + int(EV * SR); y = x[a:z]; pk = np.abs(y).max() if len(y) else 0
        if ok != 'True' or pk < 1e-4: out.setdefault(name, [None] * 4); continue
        e = np.cumsum(y.astype(float) ** 2); on = np.searchsorted(e, 0.001 * e[-1]); end = np.searchsorted(e, 0.95 * e[-1]); F = np.abs(np.fft.rfft(y)) ** 2; f = np.fft.rfftfreq(len(y), 1 / SR); q = np.cumsum(F * (f > 25)); low = F[(f >= 25) & (f < 90)].sum() / F[f >= 25].sum()
        env = np.sqrt(np.convolve(y.astype(float) ** 2, np.ones(960) / 960, 'same')); over = np.nonzero(env > env.max() * 0.0316)[0]
        got = [round(lufs(y), 1), round(float(20 * np.log10(pk)), 1), round((over[-1] - over[0]) / SR, 2), round(float(f[np.searchsorted(q, q[-1] / 2)])), round(100 * float(low)), round((end - on) / SR, 2)]
        w_ = out.setdefault(name, [None] * 4); w_[i] = (w_[i] or []) + [got]
for v in out.values():
    for i in range(4): v[i] = [round(float(np.median(c)), 2) for c in zip(*v[i])] if v[i] else None
json.dump(out, open(T + '/sizes.json', 'w'))
def faults(v):
    l = []
    for (na, _), (nb, _), a, b in zip(SIZES, SIZES[1:], v, v[1:]):
        if not a or not b: l.append(f'{nb}: not heard'); continue
        if b[2] < 0.9 * a[2]: l.append(f'{nb} shorter')
        if b[3] > 1.08 * a[3] + 2: l.append(f'{nb} higher')
        if b[0] < a[0] - 1.5: l.append(f'{nb} quieter')
    return l
old = json.load(open(arg['old'] + '/sizes.json')) if 'old' in arg else {}
print('| sound | LUFS | peak dBFS | length s (30 dB down) | half below Hz | 25 to 90 Hz % | does not follow |\n|---|---|---|---|---|---|---|'); bad = 0
for n, v in out.items():
    for tag, w in ((' before', old.get(n)), ('', v)):
        if w is None: continue
        g = faults(w); bad += bool(g) and not tag; print(f'| {n}{tag} | ' + ' | '.join(' / '.join('-' if not q else f'{q[k]:g}' for q in w) for k in range(5)) + ' | ' + '; '.join(g) + ' |')
print(len(out), 'sounds,', bad, 'do not follow')
