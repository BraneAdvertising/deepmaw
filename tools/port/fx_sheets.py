"""Packs the free picture sequences of Unity Labs Paris (CC0, see godot/LICENSES.md) into the sheets of the effects.
Usage: python3 -I tools/port/fx_sheets.py <folder with the unpacked *.exr sheets> godot/assets/fx
Red = how light the smoke is, green = heat (0..1, decoded in puff.gdshader), blue = thickness (a soft hill, for the light), alpha = cover. Pages are 2048 x 2048:
page0: 8 x 8 pictures: 0-24 big blast (Explosion02HD), 25-49 rough blast (Explosion01), 50-63 our own: 50 soft glow, 51 star flash, 52 ring, 53 gun flash from the side
page1: 8 x 8 pictures: 0-31 billow (Cloud01, every second one), 32-63 wisps (WispySmoke01, every second one)
page2: 16 x 8 narrow pictures: 0-63 big flame (Flame02), 64-127 small flame (SmallFlame01)"""
import sys, struct, numpy as np
from PIL import Image
SRC, OUT = sys.argv[1].rstrip('/') + '/', sys.argv[2].rstrip('/') + '/'

def exr(name):
    """An uncompressed sheet of half floats: one line of A, B, G, R after the other (or B, G, R)."""
    b = open(SRC + name + '.exr', 'rb').read(); p = 8; at = {}
    while b[p]:
        e = b.index(b'\0', p); key = b[p:e].decode(); p = e + 1; e = b.index(b'\0', p); p = e + 1; n = struct.unpack_from('<i', b, p)[0]
        if key == 'channels':   # these files give a wrong length here
            n = 0
            while b[p + 4 + n]: n = b.index(b'\0', p + 4 + n) + 17 - p - 4
            n += 1
        at[key] = b[p + 4:p + 4 + n]; p += 4 + n
    assert at['compression'] == b'\0'; x0, y0, x1, y1 = struct.unpack('<4i', at['dataWindow']); w, h = x1 - x0 + 1, y1 - y0 + 1; ch = []; q = 0; c = at['channels']
    while c[q]: e = c.index(b'\0', q); ch.append((c[q:e].decode(), struct.unpack_from('<i', c, e + 1)[0])); q = e + 17
    off = np.frombuffer(b, '<u8', h, p + 1); size = {1: 2, 2: 4}; im = {k: np.zeros((h, w), np.float32) for k, _ in ch}
    for o in off:
        y = struct.unpack_from('<i', b, int(o))[0] - y0; o = int(o) + 8
        for k, t in ch: im[k][y] = np.frombuffer(b, '<f2' if t == 1 else '<f4', w, o); o += w * size[t]
    return np.stack([im.get(k, np.ones((h, w), np.float32)) for k in 'RGBA'], -1)

def blur(a, r):
    if r < 0.5: return a
    k = np.exp(-0.5 * (np.arange(-int(3 * r), int(3 * r) + 1) / r) ** 2); k /= k.sum()
    m = len(k) // 2
    for ax in (0, 1): a = np.apply_along_axis(lambda v: np.convolve(v, k)[m:m + len(v)], ax, a)
    return a

def hill(al):
    """Thickness guessed from the outline: soft at the rim, full in the middle."""
    n = max(al.shape); s = 0.25 * al + 0.35 * blur(al, n * 0.03) + 0.4 * blur(al, n * 0.09); return np.clip(s, 0, 1) * np.clip(al * 3, 0, 1)

def size(a, w, h):
    return np.stack([np.asarray(Image.fromarray(a[..., i]).resize((w, h), Image.LANCZOS)) for i in range(a.shape[-1])], -1)

def cells(sheet, nx, ny): h, w = sheet.shape[0] / ny, sheet.shape[1] / nx; return [sheet[round(j * h):round((j + 1) * h), round(i * w):round((i + 1) * w)] for j in range(ny) for i in range(nx)]

HOT = 24.0
def heat(x): return np.clip(np.log2(1 + np.maximum(x, 0)) / np.log2(1 + HOT), 0, 1)

def pack(light, hot, al, w, h):
    """The colour of these sheets is not multiplied by the cover."""
    a = size(np.stack([light, heat(hot), hill(al), np.clip(al, 0, 1)], -1).astype(np.float32), w, h); a = np.clip(a, 0, 1)
    b = np.zeros((h, w, 4), np.float32); k = 10; q = size(a, w - 2 * k, h - 2 * k); b[k:h - k, k:w - k] = np.clip(q, 0, 1) * np.clip(np.minimum.outer(np.minimum(np.arange(h - 2 * k), np.arange(h - 2 * k)[::-1]), np.minimum(np.arange(w - 2 * k), np.arange(w - 2 * k)[::-1])) / 9, 0, 1)[..., None]; return b   # an empty rim, so that small sizes do not show the neighbour

def grey(l, top): return np.clip(np.maximum(l, 0) / top, 0, 1) ** 0.6   # one scale for a whole sheet, so that nothing flickers from picture to picture
def bright(sheet, ch=2): return float(np.percentile(sheet[..., ch][sheet[..., 3] > 0.5], 97))

def put(page, i, cell, nx): h, w = cell.shape[:2]; y, x = i // nx * h, i % nx * w; page[y:y + h, x:x + w] = cell

p0 = np.zeros((2048, 2048, 4), np.float32); p1 = p0.copy(); p2 = p0.copy()
big = exr('Explosion02HD_5x5'); top = 0.05
for i, c in enumerate(cells(big, 5, 5)):
    low = np.minimum(c[..., 2], 0.05); put(p0, i, pack(grey(low, top), np.maximum(c[..., 0] - 0.045, 0), c[..., 3], 256, 256), 8)
fire, cold = exr('Explosion01_5x5'), exr('Explosion01-nofire_5x5'); top = bright(cold, 1)
for i, (f, c) in enumerate(zip(cells(fire, 5, 5), cells(cold, 5, 5))): put(p0, 25 + i, pack(grey(c[..., 1], top), np.minimum(f[..., 0] - c[..., 0], 60), c[..., 3], 256, 256), 8)
yy, xx = np.mgrid[0:256, 0:256]; X, Y = (xx - 127.5) / 128, (yy - 127.5) / 128; rr = np.hypot(X, Y); th = np.arctan2(Y, X); rng = np.random.default_rng(7)
def own(i, a): a = np.clip(a, 0, 1) * np.clip((1 - rr) * 8, 0, 1); put(p0, i, np.stack([a, a, a, a], -1), 8)
own(50, np.maximum(0, 1 - rr) ** 2.2)
spikes = sum(np.exp(-(np.abs((th - t + np.pi) % (2 * np.pi) - np.pi) / 0.05) ** 1.3) * np.exp(-rr / l) for t, l in zip(rng.uniform(-np.pi, np.pi, 15), rng.uniform(0.12, 0.42, 15))); own(51, np.exp(-(rr / 0.16) ** 2) * 1.4 + spikes)
own(52, np.exp(-((rr - 0.86) / 0.035) ** 2) + 0.22 * np.clip((rr - 0.35) / 0.5, 0, 1) ** 3 * (rr < 0.88))
u = np.clip((X + 0.95) / 1.7, 0, 1); own(53, np.exp(-(np.abs(Y) / (0.02 + 0.30 * np.sin(np.pi * u ** 0.6) * (1 - 0.35 * u))) ** 2.2) * (X > -0.95) * (1 - u) ** 0.5 * (0.75 + 0.25 * np.sin(23 * u + 6 * Y)) * 1.6)
for at, n, k in ((0, 'Cloud01_8x8', 1), (32, 'WispySmoke01_8x8', 1.1)):
    q = exr(n); top = bright(q, 1)
    for i, c in enumerate(cells(q, 8, 8)[::2]): put(p1, at + i, pack(grey(c[..., 1], top), c[..., 1] * 0, np.clip(c[..., 3] * k, 0, 1), 256, 256), 8)
for k, n in enumerate(('Flame02_16x4', 'SmallFlame01_16x4')):
    for i, c in enumerate(cells(exr(n), 16, 4)): l = np.maximum(c[..., 0], 0); al = c[..., 3] if k == 0 else np.clip(l * 1.4, 0, 1) ** 0.8; put(p2, 64 * k + i, pack(l * 0 + 0.3, l * 2 * np.clip(al * 4, 0, 1), al, 128, 256), 16)   # the small flame has no cover of its own
# lossless: the other kind of WebP keeps colour at half size, and these four channels are not a colour
for i, p in enumerate((p0, p1, p2)): Image.fromarray((p * 255 + 0.5).astype(np.uint8), 'RGBA').save(OUT + f'puff{i}.webp', lossless=True, method=4, exact=True); print(i, [round(float(p[..., c].max()), 2) for c in range(4)])
