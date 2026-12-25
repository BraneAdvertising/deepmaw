"""godot/assets/plants/leaves.png, cells 1 (oak twig) and 3 (small leaves), put together from photographed leaves: ambientCG LeafSet016 (oak) and LeafSet024 (beech), CC0.
python3 -I tools/port/leaves.py <folder with LeafSet016_1K-JPG_Color.jpg, _Opacity.jpg and the same of 024>. The middle cell (bough of needles) stays as drawn.
Red: is there a leaf, green: how light it is, blue: the dice of each leaf, for its hue; each leaf throws a soft shadow on those below. A leaf is 7 and 6 hundredths of the card, about 8 and 4 cm on a grown tree (it was twice that: every leaf looked as large as a plate). As many points are covered as in the drawn twigs (0.45 and 0.27), so crowns keep their density."""
import math, os, random, sys
import numpy as np
from PIL import Image, ImageFilter
SRC = sys.argv[1]; OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../godot/assets/plants/leaves.png'); BIG = 1024
def leaves(name, cols, rows, keep):
    c = Image.open(f'{SRC}/{name}_1K-JPG_Color.jpg').convert('L'); a = Image.open(f'{SRC}/{name}_1K-JPG_Opacity.jpg').convert('L').filter(ImageFilter.MedianFilter(13)); w, h = c.size[0] // cols, c.size[1] // rows; out = []
    for k in keep:
        box = (k % cols * w, k // cols * h, k % cols * w + w, k // cols * h + h); m = a.crop(box); bb = m.point(lambda v: 255 if v > 128 else 0).getbbox(); g = np.asarray(c.crop(box).crop(bb), float); q = np.asarray(m.crop(bb), float) / 255
        mean = g[q > .5].mean(); g = np.clip(.5 + (g - mean) / 255 * 2.6, 0, 1); out.append((Image.fromarray((g * 255).astype('uint8')), Image.fromarray((q * 255).astype('uint8'))))
    return out
def twig(kinds, size, cover, seed, wide, arms_n=9, last=900):
    r = random.Random(seed); light = np.full((BIG, BIG), .5); each = np.full((BIG, BIG), .5); there = np.zeros((BIG, BIG)); arms = [(i + r.uniform(-.3, .3)) * 2 * math.pi / arms_n for i in range(arms_n)]; n = 0
    while there.mean() < cover and n < 9000:
        n += 1; out = 1 - n / last; a = r.choice(arms) + r.uniform(-.22, .22); d = (.05 + .95 * r.random() ** .75) * max(.25, min(1, out + r.uniform(0, .5))); x = BIG * (.5 + .44 * wide * d * math.cos(a)); y = BIG * (.5 + .40 * d * math.sin(a)); turn = math.degrees(-a) - 90 + r.uniform(-55, 55); s = size * r.uniform(.75, 1.2)
        g, m = r.choice(kinds); k = s * BIG / g.size[1]; dim = (max(4, int(g.size[0] * k * r.uniform(.7, 1))), int(g.size[1] * k)); g = g.resize(dim, Image.LANCZOS).rotate(turn, expand=True, resample=Image.BICUBIC, fillcolor=128); m = m.resize(dim, Image.LANCZOS).rotate(turn, expand=True, resample=Image.BICUBIC)
        x0, y0 = int(x - g.size[0] / 2), int(y - g.size[1] / 2)
        if x0 < 14 or y0 < 14 or x0 + g.size[0] > BIG - 14 or y0 + g.size[1] > BIG - 14: continue
        sh = Image.new('L', (BIG, BIG)); sh.paste(m, (x0 + int(56 * size), y0 + int(96 * size))); light *= 1 - .5 * np.asarray(sh.filter(ImageFilter.GaussianBlur(72 * size)), float) / 255
        q = np.asarray(m, float) / 255; own = r.uniform(.42, .92); v = own + (np.asarray(g, float) / 255 - .5) * .8; sl = np.s_[y0:y0 + g.size[1], x0:x0 + g.size[0]]; light[sl] = light[sl] * (1 - q) + v * q; each[sl] = each[sl] * (1 - q) + r.random() * q; there[sl] = np.maximum(there[sl], q)
    blur = np.asarray(Image.fromarray((np.where(there > .5, light, .5) * 255).clip(0, 255).astype('uint8')).filter(ImageFilter.GaussianBlur(6)), float) / 255; light = np.where(there > .4, light, blur)   # no edge of another tone when it is made smaller
    k = there > .5; light = np.clip(.44 + (light - light[k].mean()) * 1.05, 0, 1)   # as light on the whole as the drawn ones
    f = lambda q: np.asarray(Image.fromarray((q.clip(0, 1) * 255).astype('uint8')).resize((512, 512), Image.LANCZOS)); print(n, 'leaves, covered', round(float(there.mean()), 3)); return np.dstack([f(there), f(light), f(each)])
old = np.asarray(Image.open(OUT).convert('RGB')).copy(); print('drawn:', [round(float((old[:, 512 * i:512 * i + 512, 0] > 128).mean()), 3) for i in range(3)])
old[:, :512] = twig(leaves('LeafSet016', 3, 2, [0, 1, 3, 4, 5]), .074, .45, 5, 1.12, 13, 2200); old[:, 1024:] = twig(leaves('LeafSet024', 3, 3, [0, 1, 2, 3, 4, 5]), .056, .27, 9, 1.05, 11, 1500); Image.fromarray(old).save(OUT, optimize=True)
