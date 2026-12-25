#!/usr/bin/env python3
"""How far the ground, the sea and the clouds in real pictures stray from where 64-bit sums put them: python3 tools/port/wobble_pics.py FOLDER (made by tools/port/wobble_pics.sh).
Every patch round a known place is looked for in the next picture (phase of the spectrum, to a fraction of a point); printed is what is left after taking off the sums and an even drift (wind). Points of a picture 1080 high."""
import sys, numpy as np
from PIL import Image
d = sys.argv[1]; names = open(d + '/points.txt').read().split('\n'); t = np.loadtxt(d + '/table.tsv', ndmin=2); pos = t[:, 11:].reshape(len(t), -1, 2)
im = [np.asarray(Image.open(f'{d}/{k:03d}.png').convert('L'), float) for k in range(len(t))]; h, w = im[0].shape; f = h / 1080; N = 48; win = np.outer(np.hanning(N), np.hanning(N))
def patch(a, x, y): x, y = int(round(x)), int(round(y)); return a[y - N // 2:y + N // 2, x - N // 2:x + N // 2]
def shift(a, b):
    A, B = np.fft.fft2((a - a.mean()) * win), np.fft.fft2((b - b.mean()) * win); c = A.conj() * B; fy, fx = np.meshgrid(np.fft.fftfreq(N), np.fft.fftfreq(N), indexing='ij'); low = np.exp(-(fx**2 + fy**2) / 0.02); r = np.fft.ifft2(c * low).real; j, i = np.unravel_index(r.argmax(), r.shape)
    def sub(m, o, p): q = m - 2 * o + p; return 0 if q == 0 else 0.5 * (m - p) / q
    return ((i + N // 2) % N - N // 2 + sub(r[j, i - 1], r[j, i], r[j, (i + 1) % N]), (j + N // 2) % N - N // 2 + sub(r[j - 1, i], r[j, i], r[(j + 1) % N, i]))
together = []
for n, name in enumerate(names):
    if not name: continue
    e = []; texture = []
    for k in range(1, len(t) - 1):   # picture k + 1 shows row k
        (x0, y0), (x1, y1) = [(w / 2 + pos[q, n, 0] * f, h / 2 - pos[q, n, 1] * f) for q in (k - 1, k)]; m = N // 2 + 2
        if not (m < min(x0, x1) and max(x0, x1) < w - m and m < min(y0, y1) and max(y0, y1) < h - m): continue
        a, b = patch(im[k], x0, y0), patch(im[k + 1], x1, y1); texture.append(a.std()); sx, sy = shift(a, b); e.append((sx + round(x1) - x1 - round(x0) + x0, sy + round(y1) - y1 - round(y0) + y0))
    if len(e) < 6: continue
    e = np.array(e) / f; e -= e.mean(0)
    if len(e) == len(t) - 2 and abs(pos[:, n, 0]).min() > 200: together.append(e)   # beside the hero, whose own body moves
    r = np.hypot(*e.T); print(f'{name:28s} at {pos[1, n, 0]:6.0f} {pos[1, n, 1]:6.0f}  contrast {np.mean(texture):5.1f}  strays {np.sqrt((r**2).mean()):6.2f}, at most {r.max():6.2f}')
if len(together) > 3:
    g = np.median(np.array(together), 0); r = np.hypot(*g.T); print(f'TOGETHER {len(together)} patches beside the hero jump in step by {np.sqrt((r**2).mean()):.2f}, at most {r.max():.2f} points'); print('  picture by picture (x y):', ' '.join(f'{x:.2f},{y:.2f}' for x, y in g))
