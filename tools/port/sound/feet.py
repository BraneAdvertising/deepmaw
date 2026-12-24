"""Time and bass of the steps, measured: python3 -I tools/port/sound/feet.py [out dir]    needs the built game, numpy, ffmpeg.
   Plays demo/sound_play.tscn --scene=walk for the four monsters at R 0.3, 3, 30, 300, takes the times from --soundtrace and the sound from the recordings of owner.pak as SoundView.Play bends them (speed, the octave below)."""
import json, os, re, subprocess, sys, tempfile, statistics as st, numpy as np
R = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', '..'); T = sys.argv[1] if len(sys.argv) > 1 else tempfile.mkdtemp(); G = os.environ.get('GODOT', 'godot'); SR = 48000
own = json.load(open(R + '/godot/assets/sound/owner.json')); pak = open(R + '/godot/assets/sound/owner.pak', 'rb').read()
jobs = [(w, r) for r in (0.3, 3, 30, 300) for w in ('deepmaw', 'gormaul', 'skritch', 'ferrox') if '--big' not in sys.argv or r > 9 and w in ('deepmaw', 'ferrox')]   # --big: only the largest two
def start(w, r): return subprocess.Popen([G, '--headless', '--path', R + '/godot', 'demo/sound_play.tscn', '--', '--scene=walk', f'--who={w}', f'--r={r}', '--noreef', '--soundlog', '--soundtrace', '--soundfor=22'], stdout=open(f'{T}/walk_{w}_{r}.log', 'w'), stderr=subprocess.STDOUT)
if '--read' not in sys.argv:
    for i in range(0, len(jobs), 4): [p.wait(120) for p in [start(*j) for j in jobs[i:i + 4]]]
def pcm(name):
    e = next(x for x in own if x['name'] == name); return np.frombuffer(subprocess.run(['ffmpeg', '-v', 'error', '-i', '-', '-f', 'f32le', '-ac', '1', '-ar', str(SR), '-'], input=pak[e['at']:e['at'] + e['len']], capture_output=True).stdout, np.float32)
def slow(x, k): n = int(len(x) / k); return np.interp(np.arange(n) * k, np.arange(len(x)), x)
def bass(who, big):
    AT = [0.116, 0.317, 0.464, 0.634, 0.871]; s = min(range(5), key=lambda i: abs(AT[i] - big)); k = 2 ** (np.clip(AT[s] - big, -0.12, 0.12) * 2.2) * (2 ** ((0.66 - big) * 1.7) if big > 0.66 else 1); x = slow(pcm(f"step.{'ferrox' if who == 'ferrox' else 'any'}.{s}:0"), k)
    sm = lambda a, b, v: (lambda u: u * u * (3 - 2 * u))(min(1, max(0, (v - a) / (b - a)))); y = np.zeros(0)
    if big > 0.44: h = 0.6 * sm(0.4, 0.68, big); y = slow(x, max(0.78, 0.56 - 0.12 * sm(0.6, 0.95, big))) * 10 ** ((-16 + 16 * h) / 20)
    z = np.zeros(max(len(x), len(y))); z[:len(x)] += x; z[:len(y)] += y; F = np.abs(np.fft.rfft(z)) ** 2; f = np.fft.rfftfreq(len(z), 1 / SR); q = np.cumsum(F) / F.sum(); e = np.cumsum(z ** 2) / (z ** 2).sum()
    return 100 * F[f < 80].sum() / F.sum(), f[np.searchsorted(q, 0.5)], np.searchsorted(e, 0.9) / SR
BIGS = {}
print('| R | monster | steps a second | seconds between two | level at the ear, LUFS | under 80 Hz | half of the energy below | 90 % over after |\n|---|---|---|---|---|---|---|---|')
for w, r in jobs:
    log = open(f'{T}/walk_{w}_{r}.log', errors='replace').read(); a = [(float(t), float(l)) for t, l in re.findall(rf'^AT ([\d.]+) step\.{w} (-?[\d.]+)', log, re.M) if float(t) > 6]; b = re.search(r'BIG ([\d.]+)', log); big = float(b[1]) if b else 0
    top = max((l for _, l in a), default=0); a = [q for q in a if q[1] > top - 6]; d = [y[0] - x[0] for x, y in zip(a, a[1:]) if y[0] - x[0] > 0.08]
    if not d: print(f'| {r} | {w} | no steps |'); continue
    m = st.median(d); p, f, l = bass(w, big); print(f'| {r} | {w} | {1 / m:.2f} | {m:.2f} | {st.median(q[1] for q in a):.1f} | {p:.0f} % | {f:.0f} Hz | {l:.2f} s |')
