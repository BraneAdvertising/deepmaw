"""The same line said three times while a tower falls: python3 -I tools/port/sound/heard3.py DIR LINE.wav [SECOND]      (DIR/t.wav of demo/sound_play.tscn -- --scene=tower --say=...). As heard.py, each time looked for from where the last one ended; a recording without a voice scores about 0.35."""
import os, sys, re, numpy as np
H = os.path.dirname(os.path.abspath(__file__)); src = open(H + '/heard.py').read(); ns = {}; exec(src[src.index('import wave'):src.index('for k in range(1,5)')].replace('D=sys.argv[1]', 'D=sys.argv[1]').replace('/talk.wav', '/t.wav'), ns); Ys, env, rs, rd, stoi = (ns[k] for k in ('Ys', 'env', 'rs', 'rd', 'stoi'))
x, s2 = rd(sys.argv[2]); X = env(rs(x[:, 0], s2)); L = X.shape[1]; st = [a for a in range(0, L - 78, 39) if (X[:, a:a + 78].sum(0) > X.sum(0).max() * .04).mean() > .5]; c = int(float(sys.argv[3] if len(sys.argv) > 3 else 15.5) / .0128)
for rep in range(3):
    best = (-1, 0)
    for o in range(max(0, c - 60), c + 200, 4):
        q = np.mean([stoi(X[:, a:a + 78], Ys[0][:, o + a:o + a + 78]).mean() for a in st if o + a + 78 < Ys[0].shape[1]] or [0]); best = max(best, (q, o))
    o = best[1]; v = [max(stoi(X[:, a:a + 78], V[:, b:b + 78]).mean() for V in Ys for b in range(o + a - 16, min(o + a + 17, V.shape[1] - 79))) for a in st if o + a + 95 < Ys[0].shape[1]]; print(f'time {rep + 1}: at {o * .0128:.1f} s {np.mean(v):.2f}   by the second ' + ' '.join(f'{z:.2f}' for z in v)); c = o + L if best[0] > .3 else c + L
