# Draws the drops that sim.py kept as pictures: python film.py DIR OUT.png   (numpy, scipy, pillow)
# Red: how much water covers the point; green: how much light still reaches it from above and the left. 8 x 5 pictures for each of the three films, one under the other.
import sys, numpy as np
from scipy.ndimage import gaussian_filter as blur, map_coordinates as at
from PIL import Image
D, OUT = sys.argv[1:3]; TW, TH, S = 256, 192, 3; W, H, POOL = 8.0, 6.0, 1.3; rng = np.random.default_rng(5)
def splat(u, v, w, nx, ny):
    i = np.floor(u).astype(int); j = np.floor(v).astype(int); f = u - i; g = v - j; o = np.zeros(nx * ny)
    for a, b, k in ((0, 0, (1 - f) * (1 - g)), (1, 0, f * (1 - g)), (0, 1, (1 - f) * g), (1, 1, f * g)):
        x = i + a; y = j + b; ok = (x >= 0) & (x < nx) & (y >= 0) & (y < ny); o += np.bincount(y[ok] * nx + x[ok], (k * w)[ok], nx * ny)
    return o.reshape(ny, nx)
sheet = np.zeros((3 * 5 * TH, 8 * TW, 3), np.uint8)
for row, kind in enumerate(('crown', 'flat', 'trail')):
    z = np.load(f'{D}/{kind}.npz')
    first, last, H, right = dict(crown=(3, 40, 6.0, 3.7), flat=(8, 40, 3.3, 3.7), trail=(3, 23, 3.3, 3.1))[kind]   # which pictures, how high the frame, where the wall of the pool begins to show
    for fr in range(40):
        k0 = f'p{round(first + (last - first) * fr / 39)}'; p = z[k0] if k0 in z else None
        if p is None or len(p) == 0: continue
        h = p[:, 2] - POOL; edge = np.clip((3.7 - np.maximum(abs(p[:, 0]), abs(p[:, 1]))) / 0.5, 0, 1); p = p[(h > 0.12) & (edge > 0) & (p[:, 0] < right) & (p[:, 2] < 5.84)]; h = p[:, 2] - POOL; edge = np.clip((3.7 - np.maximum(abs(p[:, 0]), abs(p[:, 1]))) / 0.5, 0, 1)
        if len(p) < 3: continue
        # drops grow finer than the solver can: each is a small cloud along its neighbours
        n = 5; q = np.repeat(p, n, 0) + rng.normal(0, 0.040, (len(p) * n, 3)); w = np.repeat(edge, n) * rng.exponential(1, len(q)) / n * np.clip((np.repeat(h, n) - 0.12) / 0.45, 0, 1) * np.clip((5.84 - np.repeat(p[:, 2], n)) / 1.0, 0, 1) * np.clip((right - np.repeat(p[:, 0], n)) / 0.8, 0, 1)
        # light: how much water lies between a drop and the sun (from above, a little from the left and the front)
        L = np.array((-0.45, -0.35, 0.82)); L /= np.linalg.norm(L); A = np.cross(L, (0, 1, 0)); A /= np.linalg.norm(A); B = np.cross(L, A); a, b, c = q @ A, q @ B, q @ L
        lit = np.ones(len(q)); acc = np.zeros((160, 160)); slab = np.digitize(-c, np.linspace((-c).min(), (-c).max() + 1e-3, 25)); ga, gb = (a + 6) / 12 * 159, (b + 6) / 12 * 159
        for s in range(1, 26):
            m = slab == s
            if m.any(): lit[m] = np.exp(-0.16 * at(blur(acc, 0.8), (gb[m], ga[m]), order=1)); acc += splat(ga[m], gb[m], w[m], 160, 160)
        # picture from the front (looking along +y), front drops cover those behind
        nx, ny = TW * S, TH * S; u = (q[:, 0] + W / 2) / W * nx; v = ny - (q[:, 2] - POOL + 0.15) / H * ny; col = np.zeros((ny, nx)); al = np.zeros((ny, nx)); deep = np.digitize(q[:, 1], np.linspace(-4, 4, 17))
        for s in range(18):   # front to back
            m = deep == s
            if not m.any(): continue
            c0 = splat(u[m], v[m], w[m], nx, ny); l0 = splat(u[m], v[m], (w * lit)[m], nx, ny); c1 = 0.75 * blur(c0, 0.9) + 0.25 * blur(c0, 2.4); l1 = 0.75 * blur(l0, 0.9) + 0.25 * blur(l0, 2.4)
            t = 1 - np.exp(-5.5 * c1); col += (1 - al) * t * l1 / np.maximum(c1, 1e-6); al += (1 - al) * t
        g = np.where(al > 1e-3, col / np.maximum(al, 1e-3), 0); al2 = al.reshape(TH, S, TW, S).mean((1, 3)); g2 = (g * al).reshape(TH, S, TW, S).mean((1, 3)) / np.maximum(al2, 1e-3)
        g3 = blur(g2 * al2, 3) / np.maximum(blur(al2, 3), 1e-3); g2 = np.where(al2 > 0.01, g2, g3)
        rim = np.minimum.outer(np.minimum(np.arange(TH), np.arange(TH)[::-1]), np.full(TW, 99)).clip(0, 3) / 3; rim *= (np.minimum(np.arange(TW), np.arange(TW)[::-1]).clip(0, 6) / 6)[None]; al2 = al2 * rim
        y, x = (row * 5 + fr // 8) * TH, (fr % 8) * TW; sheet[y:y + TH, x:x + TW, 0] = (al2.clip(0, 1) * 255).astype(np.uint8); sheet[y:y + TH, x:x + TW, 1] = (g2.clip(0, 1) * 255).astype(np.uint8)
    print(kind, 'drawn', flush=True)
Image.fromarray(sheet).save(OUT, optimize=True)
