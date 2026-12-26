"""godot/assets/plants/leaves.png, cells 4 to 6: leaves along a twig that grows from the bottom to the top of the cell: oak, small leaves, fir. Cards with them lie along the branches they grow on (core/Make/Plant.cs), so a crown is made of branches and no longer of balls.
python3 -I tools/port/sprays.py <folder as for leaves.py>. Leaves: ambientCG LeafSet016 and LeafSet024, CC0; the fir is drawn needle by needle. Red: is there a leaf, green: how light, blue: the dice of each leaf. The first three cells stay as they are."""
import math, os, random, sys
import numpy as np
from PIL import Image, ImageFilter, ImageDraw
SRC = sys.argv[1]; OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../godot/assets/plants/leaves.png'); BIG = 1024
def leaves(name, cols, rows, keep):   # as in leaves.py
    c = Image.open(f'{SRC}/{name}_1K-JPG_Color.jpg').convert('L'); a = Image.open(f'{SRC}/{name}_1K-JPG_Opacity.jpg').convert('L').filter(ImageFilter.MedianFilter(13)); w, h = c.size[0] // cols, c.size[1] // rows; out = []
    for k in keep:
        box = (k % cols * w, k // cols * h, k % cols * w + w, k // cols * h + h); m = a.crop(box); bb = m.point(lambda v: 255 if v > 128 else 0).getbbox(); g = np.asarray(c.crop(box).crop(bb), float); q = np.asarray(m.crop(bb), float) / 255
        mean = g[q > .5].mean(); g = np.clip(.5 + (g - mean) / 255 * 2.6, 0, 1); out.append((Image.fromarray((g * 255).astype('uint8')), Image.fromarray((q * 255).astype('uint8'))))
    return out
small = lambda q: np.asarray(Image.fromarray((q.clip(0, 1) * 255).astype('uint8')).resize((512, 512), Image.LANCZOS))
def finish(there, light, each):
    k = there > .5; blur = np.asarray(Image.fromarray((np.where(k, light, light[k].mean()) * 255).clip(0, 255).astype('uint8')).filter(ImageFilter.GaussianBlur(8)), float) / 255
    light = np.where(there > .4, light, blur); light = np.clip(.44 + (light - light[k].mean()) * 1.05, 0, 1); print('covered', round(float(k.mean()), 3)); return np.dstack([small(there), small(light), small(each)])
def spray(kinds, size, seed, pairs, angle, wide):
    """A twig with side twigs; the leaves sit on both sides of each and point forward and out, the outer ones lie on top."""
    r = random.Random(seed); light = np.full((BIG, BIG), .4); each = np.full((BIG, BIG), .5); there = np.zeros((BIG, BIG)); wood = Image.new('L', (BIG, BIG)); d = ImageDraw.Draw(wood); at = []
    def way(x, y, a, l, w, first):
        n = max(3, int(l / (size * BIG * .36))); bend = r.uniform(-.35, .35)
        for i in range(n):
            t = (i + 1) / n; b = a + bend * t; x1, y1 = x + math.cos(b) * l / n, y - math.sin(b) * l / n; d.line([(x, y), (x1, y1)], fill=255, width=max(3, int(w * (1 - .7 * t)))); x, y = x1, y1
            if t > first:
                for s in (-1, 1): at.append((t, x, y, b + s * r.uniform(.45, 1.15)))
        at.append((1.2, x, y, b + r.uniform(-.2, .2)))
    way(BIG * .5, BIG * .985, math.pi / 2, BIG * .84, 13, .3)
    for i in range(pairs):
        t = .12 + .72 * i / pairs
        for s in (-1, 1): way(BIG * (.5 + r.uniform(-.01, .01)), BIG * (.985 - .84 * (t + r.uniform(-.04, .04))), math.pi / 2 + s * (angle + r.uniform(-.2, .2)), BIG * wide * (1 - .62 * t) * r.uniform(.72, 1.1), 8, .22)
    q = np.asarray(wood, float) / 255; there = np.maximum(there, q); light = light * (1 - q) + .2 * q; at.sort(key=lambda p: p[0] + r.uniform(-.25, .25))
    for t, x, y, a in at:
        g, m = r.choice(kinds); s = size * r.uniform(.72, 1.2) * (1.08 - .2 * t); k = s * BIG / g.size[1]; dim = (max(4, int(g.size[0] * k * r.uniform(.6, 1))), int(g.size[1] * k)); turn = math.degrees(a) - 90
        g = g.resize(dim, Image.LANCZOS).rotate(turn, expand=True, resample=Image.BICUBIC, fillcolor=128); m = m.resize(dim, Image.LANCZOS).rotate(turn, expand=True, resample=Image.BICUBIC)
        cx, cy = x + math.cos(a) * dim[1] * .5, y - math.sin(a) * dim[1] * .5; x0, y0 = int(cx - g.size[0] / 2), int(cy - g.size[1] / 2)
        if x0 < 10 or y0 < 10 or x0 + g.size[0] > BIG - 10 or y0 + g.size[1] > BIG - 10: continue
        sh = Image.new('L', (BIG, BIG)); sh.paste(m, (x0 + int(40 * size), y0 + int(110 * size))); light *= 1 - .5 * np.asarray(sh.filter(ImageFilter.GaussianBlur(60 * size)), float) / 255
        q = np.asarray(m, float) / 255; v = r.uniform(.36, .78) + .14 * t + (np.asarray(g, float) / 255 - .5) * .8; sl = np.s_[y0:y0 + g.size[1], x0:x0 + g.size[0]]; light[sl] = light[sl] * (1 - q) + v * q; each[sl] = each[sl] * (1 - q) + r.random() * q; there[sl] = np.maximum(there[sl], q)
    return finish(there, light, each)
def fir(seed):
    """A shoot with side shoots, every one a soft brush of thin needles; the young tips are light."""
    B = 3072; r = random.Random(seed); mask, light, each = Image.new('L', (B, B)), Image.new('L', (B, B), 100), Image.new('L', (B, B), 128); dm, dl, de = map(ImageDraw.Draw, (mask, light, each))
    def shoot(x, y, a, l, w):
        n = int(l / 13); bend = r.uniform(-.3, .3); own = r.uniform(.3, .5); dice = r.randrange(256); pts = []
        for i in range(n + 1): t = i / n; b = a + bend * t; pts.append((x, y, b, t)); x += math.cos(b) * l / n; y -= math.sin(b) * l / n
        for layer in range(3):
            for x, y, b, t in pts:
                for s in (-1, 1):
                    g = b + s * (r.uniform(.5, 1.25) if layer < 2 else r.uniform(0, .55)) * (1 - .6 * max(0, t - .8) / .2); e = w * r.uniform(.6, 1.12) * (1 - .3 * t) * (1 if layer < 2 else .75); v = own + .1 * layer + .22 * max(0, t - .6) / .4 + r.uniform(-.12, .12); q = [(x, y), (x + math.cos(g) * e, y - math.sin(g) * e)]
                    dm.line(q, fill=255, width=9); dl.line(q, fill=int(255 * min(1, max(0, v))), width=9); de.line(q, fill=dice, width=9)
        for (x0, y0, _, _), (x1, y1, _, _) in zip(pts, pts[1:]): dm.line([(x0, y0), (x1, y1)], fill=255, width=14); dl.line([(x0, y0), (x1, y1)], fill=52, width=8)
    N = 8
    for i in range(N):
        t = i / N
        for s in (-1, 1):
            l = B * .47 * (1 - t) ** .7 * r.uniform(.78, 1.05) + B * .05; x, y = B * .5, B * (.93 - .74 * t + r.uniform(-.015, .015)); a = math.pi / 2 + s * (1.0 - .25 * t + r.uniform(-.1, .1)); shoot(x, y, a, l, 88)
            if l > B * .22:
                for u in (.38, .62):
                    for z in (-1, 1): shoot(x + math.cos(a) * l * u, y - math.sin(a) * l * u, a + z * r.uniform(.6, .85), l * .34 * (1.15 - u), 70)
    shoot(B * .5, B * .985, math.pi / 2, B * .93, 88); f = lambda q: np.asarray(q.resize((BIG, BIG), Image.BOX), float) / 255; m, w = f(mask), None
    a = np.asarray(mask, float) / 255; g = np.asarray(light, float) / 255 * a; g = np.asarray(Image.fromarray(g.astype('float32'), 'F').resize((BIG, BIG), Image.BOX)) / np.maximum(m, .05); return finish(m, np.where(m > .05, g, .44), f(each))
if __name__ == '__main__':
    old = np.asarray(Image.open(OUT).convert('RGB')); new = np.zeros((512, 3072, 3), 'uint8'); new[:, :1536] = old[:, :1536]
    new[:, 1536:2048] = spray(leaves('LeafSet016', 3, 2, [0, 1, 3, 4, 5]), .092, 3, 6, .85, .46); new[:, 2048:2560] = spray(leaves('LeafSet024', 3, 3, [0, 1, 2, 3, 4, 5]), .074, 8, 7, .8, .46); new[:, 2560:] = fir(4); Image.fromarray(new).save(OUT, optimize=True)
