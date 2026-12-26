"""What a person on foot hears of a monster's steps: python3 -I tools/port/sound/tread.py DIR      needs tools/port/setup.sh, numpy
   Records demo/sound_play.tscn --scene=tread and prints for each size and distance: the loudest 50 ms (dBFS), the middle of the spectrum (Hz), when it comes after the foot fell, how much louder the right side is, how much is left after 0.45 s (echo)."""
import os, re, subprocess, sys, wave, numpy as np
H = os.path.dirname(os.path.abspath(__file__)); D = os.path.abspath(sys.argv[1]); os.makedirs(D, exist_ok=True)
if len(sys.argv) < 3: subprocess.run(['bash', '-c', '. ~/.dmport/env.sh; cd "$0/../../../godot"; timeout 118 $GODOT --headless --path . demo/sound_play.tscn -- --scene=tread --noreef --soundlog --soundfor=110 --soundrec="$1/tread.wav" > "$1/tread.log" 2>&1', H, D])
w = wave.open(D + '/tread.wav'); sr = w.getframerate(); a = np.frombuffer(w.readframes(w.getnframes()), np.int16).reshape(-1, 2) / 32768; log = open(D + '/tread.log', errors='replace').read(); L = [tuple(map(float, m)) for m in re.findall(r'^TREAD (\S+) (\S+) (\S+) (\S+)', log, re.M)]
def env(x): n = int(.01 * sr); return np.sqrt((x[:len(x) // n * n].reshape(-1, n) ** 2).mean(1))
# the recording begins a little before or after the clock of the scene, and without a sound card it runs a little slow: fitted to the loudest steps
E = env(a.mean(1)); best = max(((sum(np.log(E[int(100 * (o + k * t)):int(100 * (o + k * t)) + 12].max() + 1e-5) - np.log(E[max(0, int(100 * (o + k * t)) - 12):int(100 * (o + k * t))].max() + 1e-5) for r, d, s, t in L if d <= 60 and 100 * (o + k * t) + 12 < len(E)), o, k) for o in np.arange(-1.5, 1.5, .02) for k in np.arange(.95, 1.006, .001)))
_, o, k = best; print(f'clock: {o:+.2f} s, x {k:.3f}'); T = {}
for r, d, s, t in L:
    i = int((o + k * t) * sr); x = a[i:i + int(1.5 * sr)]
    if len(x) < sr: continue
    m = x.mean(1); e = env(m); n = int(.05 * sr); p = max(np.sqrt((m[j:j + n] ** 2).mean()) for j in range(0, int(1.1 * sr), n // 2)); F = np.abs(np.fft.rfft(m[:int(.9 * sr)])) ** 2; f = np.fft.rfftfreq(int(.9 * sr), 1 / sr); on = int(np.argmax(e > .5 * e[:110].max())) / 100
    side = 10 * np.log10((x[:, 1] ** 2).sum() / ((x[:, 0] ** 2).sum() + 1e-12) + 1e-9) * s; T.setdefault((r, d), []).append((20 * np.log10(p + 1e-6), (F * f).sum() / (F.sum() + 1e-12), on, side, 10 * np.log10((m[int(.45 * sr):] ** 2).sum() / (m ** 2).sum() + 1e-6)))
for (r, d), v in T.items(): q = np.median(np.array(v), 0); print(f'R {r:3.0f} at {d:4.0f} m: {q[0]:6.1f} dBFS, {q[1]:5.0f} Hz, after {q[2]:.2f} s, its side {q[3]:+5.1f} dB, after 0.45 s still {q[4]:5.1f} dB')
