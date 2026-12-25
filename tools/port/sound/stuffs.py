"""How things sound by stuff and size: python3 -I tools/port/sound/stuffs.py <dir with <stuff>.log and .wav>    needs numpy, ffmpeg.
   Record them first, eight times:  godot --headless --path godot demo/sound_play.tscn -- --scene=stuff --only=wood --soundlog --soundfor=60 --soundrec=<dir>/wood.wav > <dir>/wood.log
   For small / middle / big: LUFS (loudest 0.4 s), peak, length until it stays 30 dB under its loudest 20 ms, the frequency below which half of the energy lies. Marks a larger one that is shorter, higher or fainter."""
import re, subprocess, sys, numpy as np
T = sys.argv[1]; SR = 48000; bad = 0; print('| stuff, deed | LUFS | peak dBFS | length s | half below Hz | does not follow |\n|---|---|---|---|---|---|')
def lufs(x):
    p = subprocess.run(['ffmpeg', '-hide_banner', '-nostats', '-f', 'f32le', '-ar', str(SR), '-ac', '1', '-i', '-', '-af', 'ebur128=metadata=1,ametadata=print:file=-', '-f', 'null', '-'], input=np.concatenate([x, np.zeros(SR // 2, np.float32)]).astype(np.float32).tobytes(), capture_output=True); return max([float(m) for m in re.findall(rb'r128\.M=(\S+)', p.stdout)] or [-99])
for e in 'glass wood steel stone cloth water paper plastic'.split():
    log = open(f'{T}/{e}.log', errors='replace').read(); x = np.frombuffer(subprocess.run(['ffmpeg', '-v', 'error', '-i', f'{T}/{e}.wav', '-af', 'pan=mono|c0=0.5*c0+0.5*c1', '-ar', str(SR), '-f', 'f32le', '-'], capture_output=True).stdout, np.float32)
    marks = [(n, float(t)) for n, t in re.findall(r'MARK (\S+) ([\d.]+)', log)]; end = marks[-1][1] + 3; k = min(1.05, max(0.95, len(x) / SR / float(re.search(r'SOUNDS (\d+) s', log)[1]))); got = {}
    for (n, t), (_, u) in zip(marks, marks[1:] + [('', end)]):
        y = x[int(max(0, t * k - 0.05) * SR):int((u * k - 0.15) * SR)]; p = np.abs(y).max() if len(y) else 0
        if p < 1e-5: got[n] = None; continue
        env = np.sqrt(np.convolve(y.astype(float) ** 2, np.ones(960) / 960, 'same')); on = np.nonzero(env > env.max() * .0316)[0]; F = np.abs(np.fft.rfft(y)) ** 2; f = np.fft.rfftfreq(len(y), 1 / SR); c = np.cumsum(F * (f > 25)); got[n] = (lufs(y), 20 * np.log10(p), (on[-1] - on[0]) / SR, f[np.searchsorted(c, c[-1] / 2)])
    for d in ('break', 'fall', 'hit', 'made', 'roll'):
        v = [got.get(f'{e}.{d}.{s}') for s in ('small', 'middle', 'big')]
        if all(q is None for q in v): continue
        w = [] if None not in v else ['one not heard']
        for s, a, b in zip(('middle', 'big'), v, v[1:]):
            if a and b: w += [f'{s} {t}' for t, c in (('fainter', b[0] < a[0] - 1), ('shorter', b[2] < .9 * a[2] and d not in ('roll', 'made')), ('higher', b[3] > 1.1 * a[3])) if c]
        bad += bool(w); print(f'| {e}, {d} | ' + ' | '.join(' / '.join('-' if q is None else f'{q[i]:.{(1, 1, 2, 0)[i]}f}' for q in v) for i in range(4)) + ' | ' + ', '.join(w) + ' |')
print(bad, 'do not follow')
