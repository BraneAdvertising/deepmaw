"""godot/assets/plants/leaves.png, the middle cell: a bough of a fir seen from above, needle by needle. python3 -I tools/port/bough.py   No photographed twig was found that could be taken: ambientCG has broad leaves, the fir of Poly Haven is a model with single needles.
Red: is there a needle, green: how light it is. It covers about 0.26 of the cell, the coarser ones before covered 0.21 and 0.25."""
import math, os, random
import numpy as np
from PIL import Image, ImageDraw
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../godot/assets/plants/leaves.png'); B = 3072; r = random.Random(4)
mask = Image.new('L', (B, B)); light = Image.new('L', (B, B), 100); dm, dl = ImageDraw.Draw(mask), ImageDraw.Draw(light)
def line(a, b, w, v): dm.line([a, b], fill=255, width=w); dl.line([a, b], fill=int(max(0, min(255, v * 255))), width=w)
def twig(x, y, a, l, deep, own):
    n = max(3, int(l / 15)); bend = r.uniform(-.25, .1) * (1 if math.cos(a) > 0 else -1)
    px, py = x, y
    for i in range(1, n + 1):
        t = i / n; b = a + bend * t; qx, qy = px + math.cos(b) * l / n, py + math.sin(b) * l / n; line((px, py), (qx, qy), 9 if deep else 16, .2); young = max(0, (t - .72) / .28)
        for s in (-1, 1):
            for k in range(2):
                g = b + s * r.uniform(.75, 1.15) * (1 - .55 * young); e = 44 * r.uniform(.75, 1.15) * (1 - .35 * t); line((px, py), (px + math.cos(g) * e, py + math.sin(g) * e), 11, own + r.uniform(-.13, .13) + .3 * young)
        px, py = qx, qy
        if not deep and i % 9 == 5 and t < .8:
            for s in (-1, 1): twig(px, py, b + s * .8, l * .2 * (1 - t) + 40, 1, own + r.uniform(-.06, .1))
line((B * .5, B * .985), (B * .5, B * .08), 26, .16); N = 18   # ten thick twigs a side looked like the teeth of one large leaf
for i in range(N):
    t = i / (N - 1); y = B * (.93 - .84 * t); l = B * .41 * (1 - t) ** .75 + B * .035
    for s in (-1, 1): twig(B * .5, y + r.uniform(-25, 25), -math.pi / 2 + s * (1.12 - .45 * t + r.uniform(-.08, .08)), l * (r.uniform(.45, .7) if r.random() < .3 else r.uniform(.8, 1.12)), 0, r.uniform(.34, .52))
m = np.asarray(mask.resize((512, 512), Image.LANCZOS)).astype(float); g = np.asarray(light, float); w = np.asarray(mask, float) / 255
small = lambda q: np.asarray(Image.fromarray(q.astype('float32'), 'F').resize((512, 512), Image.BOX)); mean = small(g * w) / np.maximum(small(w), .02); mean = np.where(small(w) > .03, mean, 108)
old = np.asarray(Image.open(OUT).convert('RGB')).copy(); cell = old[:, 512:1024].copy(); on = cell[..., 0] > 128; print('before: covered', round(float(on.mean()), 3), 'light', round(float(cell[..., 1][on].mean()), 1)); k = m > 128; mean = np.clip(mean - mean[k].mean() + 108, 0, 255); print('now: covered', round(float(k.mean()), 3))
yy, xx = np.mgrid[0:512, 0:512]; way = yy + .62 * abs(xx - 256); tone = np.random.default_rng(3).random(64)[(way / 26).astype(int) * 2 % 62 + (xx > 256)]   # blue: the dice of each side twig
old[:, 512:1024] = np.dstack([m.clip(0, 255), mean, 255 * tone]).astype('uint8'); Image.fromarray(old).save(OUT, optimize=True)
