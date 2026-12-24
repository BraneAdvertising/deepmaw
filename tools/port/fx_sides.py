"""Bakes how each smoke picture looks when it is lit from the right, the left, above and below (red, green, blue, alpha), from the sheets fx_sheets.py made.
Usage: python3 -I tools/port/fx_sides.py godot/assets/fx
The idea of six pictures of light per sprite is published (Unity's article on six-way lighting names it; the sum over the axes is the ambient cube of McTaggart, 2004). Code and pictures here are our own:
each picture is blown up into a small volume (its cover, as thick as its blue channel says), light is followed through it along each axis and what the viewer sees of it is kept. Front and back come from the first sheets."""
import sys, numpy as np
from PIL import Image, ImageFilter
D = sys.argv[1].rstrip('/') + '/'; N, Z = 128, 48; zz = (np.arange(Z) + 0.5) / Z * 2 - 1

def through(rho, axis, back):
    r = np.flip(rho, axis) if back else rho; c = np.cumsum(r, axis) - 0.5 * r; return np.flip(c, axis) if back else c

def soft(a, r): return np.asarray(Image.fromarray((np.clip(a, 0, 1) * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(r))).astype(np.float32) / 255

def sides(cell):
    light, thick, cover = cell[..., 0], cell[..., 2], cell[..., 3]
    light = np.clip(0.55 + 1.3 * (light - soft(light * cover, 9) / np.maximum(soft(cover, 9), 0.05)), 0, 1)   # only the bulges: the sheets were lit from one side, that must not count as depth
    depth = np.sqrt(np.clip(thick, 0, 1)) * (0.55 + 0.6 * light)                      # bright places stand forward: that gives the bulges their own shadows
    front = depth[..., None] - zz[None, None]; behind = 0.8 * np.sqrt(np.clip(thick, 0, 1))[..., None] + zz[None, None]
    rho = (cover[..., None] * np.clip(front * 6, 0, 1) * np.clip(behind * 6, 0, 1)).astype(np.float32)   # y down, x right, z towards the viewer
    seen = np.exp(-through(rho, 2, True) * 30 / Z) * rho; whole = seen.sum(2); out = []
    for axis, back in ((1, True), (1, False), (0, False), (0, True)):                 # from the right, the left, above, below
        t = through(rho, axis, back) * 13 / N; lit = 0.68 * np.exp(-t) + 0.32 * np.exp(-0.22 * t)   # the second part has bounced about inside
        out.append((seen * lit).sum(2) / np.maximum(whole, 1e-4))
    o = np.stack(out, -1); w = np.clip(whole / 0.2, 0, 1)[..., None]; mean = (o * w).sum((0, 1)) / max(w.sum(), 1e-4); return o * w + (0.5 * mean + 0.35) * (1 - w)

for page in (0, 1):
    im = np.asarray(Image.open(f'{D}puff{page}.webp').convert('RGBA')).astype(np.float32) / 255; out = np.zeros((1024, 1024, 4), np.float32)
    for i in range(64):
        y, x = i // 8, i % 8; c = im[y * 256:y * 256 + 256, x * 256:x * 256 + 256]; c = c.reshape(N, 2, N, 2, 4).mean((1, 3)); out[y * N:y * N + N, x * N:x * N + N] = sides(c)
    Image.fromarray((np.clip(out, 0, 1) * 255 + 0.5).astype(np.uint8), 'RGBA').save(f'{D}side{page}.webp', lossless=True, method=4, exact=True); print(page, out.reshape(-1, 4).mean(0), out.reshape(-1, 4).min(0))
