#!/usr/bin/env python3
"""The beach of chapters 1 and 2:  python3 tools/port/shore_assets.py      ->  godot/assets/story/beach.glb, godot/assets/story/beach/*.webp
Barrel, bin, crate, bucket, can and bottle are free scans (Poly Haven, CC0, godot/LICENSES.md); dog, cone, parasol, lounger, surfboard and sandcastle are modelled here. Every model takes the size and the ground of the web's model it stands for (godot/assets/story/shore.glb), so the rules keep their numbers.
Own models: COLOR rgb the colour, a what it is made of (MADE below), UV.x 1 = takes the tint of its instance. Needs numpy, scipy, scikit-image, trimesh, fast-simplification, Pillow. Downloads go to ~/.dmport/dl/beach."""
import io, json, math, os, struct, urllib.request
import numpy as np, trimesh, fast_simplification
from PIL import Image
from skimage.measure import marching_cubes
here = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.join(here, '../../godot'); OUT = os.path.join(ROOT, 'assets/story/beach'); DL = os.path.expanduser('~/.dmport/dl/beach'); os.makedirs(DL, exist_ok=True); os.makedirs(OUT, exist_ok=True)
MADE = dict(plastic=0.05, cloth=0.25, wood=0.45, sand=0.65, fur=0.85, metal=0.97)

# ---- files
def get(url, name):
    f = os.path.join(DL, name)
    if not os.path.exists(f):
        os.makedirs(os.path.dirname(f), exist_ok=True); open(f, 'wb').write(urllib.request.urlopen(urllib.request.Request(url, headers={'User-Agent': 'asset-script'}), timeout=60).read())
    return f
def haven(a):
    j = json.load(open(get(f'https://api.polyhaven.com/files/{a}', a + '.json')))['gltf']['1k']['gltf']; f = get(j['url'], f'{a}/{a}.gltf')
    for k, v in j['include'].items(): get(v['url'], f'{a}/{k}')
    return trimesh.load(f, process=False), json.load(open(f)), os.path.dirname(f)
IMPORT = open(os.path.join(ROOT, 'assets/kaiju/hide/deepmaw_f0_hurt.webp.import')).read().split('[params]')[1]
def picture(pic, name, normal=False, side=512):
    pic = pic.convert('RGB').resize((side, side), Image.LANCZOS); f = os.path.join(OUT, name + '.webp'); pic.save(f, quality=90 if normal else 86, method=6); p = IMPORT.replace('compress/normal_map=0', 'compress/normal_map=1' if normal else 'compress/normal_map=2')
    open(f + '.import', 'w').write(f'[remap]\n\nimporter="texture"\ntype="CompressedTexture2D"\n\n[deps]\n\nsource_file="res://assets/story/beach/{name}.webp"\n\n[params]{p}')
def old():
    b = open(os.path.join(ROOT, 'assets/story/shore.glb'), 'rb').read(); j = json.loads(b[20:20 + struct.unpack('<I', b[12:16])[0]]); return {m['name']: [np.array(j['accessors'][m['primitives'][0]['attributes']['POSITION']][k]) for k in ('min', 'max')] for m in j['meshes']}
class Glb:
    def __init__(s): s.b = bytearray(); s.v = []; s.a = []; s.m = []; s.n = []
    def put(s, x, comp, kind, target, **k): s.b += b'\0' * (-len(s.b) % 4); s.v.append(dict(buffer=0, byteOffset=len(s.b), byteLength=x.nbytes, target=target)); s.b += x.tobytes(); s.a.append(dict(bufferView=len(s.v) - 1, componentType=comp, count=len(x) if kind != 'SCALAR' else x.size, type=kind, **k)); return len(s.a) - 1
    def add(s, name, P, F, N, UV, C):
        P = P.astype('<f4'); at = dict(POSITION=s.put(P, 5126, 'VEC3', 34962, min=P.min(0).tolist(), max=P.max(0).tolist()), NORMAL=s.put(N.astype('<f4'), 5126, 'VEC3', 34962), TEXCOORD_0=s.put(UV.astype('<f4'), 5126, 'VEC2', 34962))
        if C is not None: at['COLOR_0'] = s.put((np.clip(C, 0, 1) * 255 + .5).astype('u1'), 5121, 'VEC4', 34962, normalized=True)
        s.m.append(dict(name=name, primitives=[dict(attributes=at, indices=s.put(F.astype('<u4').ravel(), 5125, 'SCALAR', 34963))])); s.n.append(dict(name=name, mesh=len(s.m) - 1)); print('  ', name, len(F), 'triangles', P.min(0).round(2), P.max(0).round(2))
    def save(s, f):
        s.b += b'\0' * (-len(s.b) % 4); t = json.dumps(dict(asset=dict(version='2.0', generator='DEEPMAW'), scene=0, scenes=[dict(nodes=list(range(len(s.n))))], nodes=s.n, meshes=s.m, accessors=s.a, bufferViews=s.v, buffers=[dict(byteLength=len(s.b))])).encode(); t += b' ' * (-len(t) % 4)
        open(f, 'wb').write(struct.pack('<4sII', b'glTF', 2, 28 + len(t) + len(s.b)) + struct.pack('<I4s', len(t), b'JSON') + t + struct.pack('<I4s', len(s.b), b'BIN\0') + bytes(s.b)); print(f, (28 + len(t) + len(s.b)) >> 10, 'KB')

# ---- own models: lists of (points, faces, colour, made of, tinted)
def rgb(h): return np.array([(h >> 16 & 255), (h >> 8 & 255), h & 255]) / 255
class Kit:
    def __init__(s): s.l = []
    def add(s, P, F, c, made, tint=0): P = np.asarray(P, float); c = np.asarray(rgb(c) if isinstance(c, int) else c, float); s.l.append((P, np.asarray(F, int), np.broadcast_to(c, (len(P), 3)).copy(), MADE[made], tint)); return s
    def grid(s, P, c, made, tint=0, close=False):
        n, m = P.shape[:2]; F = []
        for i in range(n - 1):
            for k in range(m if close else m - 1): a, b, d, e = i * m + k, i * m + (k + 1) % m, (i + 1) * m + k, (i + 1) * m + (k + 1) % m; F += [(a, d, b), (b, d, e)]
        return s.add(P.reshape(-1, 3), F, c, made, tint)
    def lathe(s, prof, c, made, tint=0, n=28, at=(0, 0, 0)):
        t = np.linspace(0, 2 * math.pi, n, endpoint=False); return s.grid(np.stack([np.stack([r * np.cos(t), np.full(n, y), r * np.sin(t)], 1) for r, y in prof]) + np.array(at), c, made, tint, True)
    def rod(s, a, b, r, c, made, tint=0, n=10, r1=None):
        a, b = np.array(a, float), np.array(b, float); d = (b - a) / np.linalg.norm(b - a); u = np.cross(d, [0, 0, 1] if abs(d[2]) < .9 else [1, 0, 0]); u /= np.linalg.norm(u); v = np.cross(d, u); t = np.linspace(0, 2 * math.pi, n, endpoint=False); r1 = r if r1 is None else r1
        ring = lambda p, q: p + q * (np.outer(np.cos(t), u) + np.outer(np.sin(t), v)); return s.grid(np.stack([ring(a, 1e-4), ring(a, r * .8), ring(a + d * r * .2, r), ring(b - d * r1 * .2, r1), ring(b, r1 * .8), ring(b, 1e-4)]), c, made, tint, True)
    def slab(s, mid, size, c, made, tint=0, soft=.012, turn=None):
        """A box with rounded edges."""
        q = trimesh.creation.box(extents=[1, 1, 1]).subdivide().subdivide(); h = np.array(size) / 2; soft = min(soft, h.min() * .98); p = np.sign(q.vertices) * np.minimum(np.abs(q.vertices) * 2, 1); k = h - soft; d = p * h; core = np.clip(d, -k, k); e = d - core; l = np.linalg.norm(e, axis=1, keepdims=True); P = core + np.where(l > 1e-9, e / np.maximum(l, 1e-9) * soft, 0)
        if turn is not None: P = P @ np.asarray(turn).T
        return s.add(P + np.array(mid), q.faces, c, made, tint)
    def make(s, sharp=50):
        P = []; F = []; C = []; U = []; n = 0
        for p, f, c, a, t in s.l: P.append(p); F.append(f + n); C.append(np.c_[c, np.full(len(p), a)]); U.append(np.c_[np.full(len(p), t), np.zeros(len(p))]); n += len(p)
        return smooth(np.vstack(P), np.vstack(F), np.vstack(C), np.vstack(U), sharp)
def smooth(P, F, C, U, sharp):
    """Normals per corner: faces that meet at less than `sharp` degrees share one."""
    e1, e2 = P[F[:, 1]] - P[F[:, 0]], P[F[:, 2]] - P[F[:, 0]]; fn = np.cross(e1, e2); ar = np.linalg.norm(fn, axis=1); ok = ar > 1e-12; F, fn, ar = F[ok], fn[ok], ar[ok]; un = fn / ar[:, None]
    key = np.unique(np.round(P * 20000).astype(int), axis=0, return_inverse=True)[1].ravel(); by = {}
    for i, f in enumerate(F):
        for v in f: by.setdefault(key[v], []).append(i)
    lim = math.cos(math.radians(sharp)); seen = {}; oP, oN, oC, oU, oF = [], [], [], [], []
    for i, f in enumerate(F):
        t = []
        for v in f:
            near = [j for j in by[key[v]] if un[j] @ un[i] > lim]; nn = fn[near].sum(0); nn /= max(1e-12, np.linalg.norm(nn)); k = (v, *np.round(nn, 2))
            if k not in seen: seen[k] = len(oP); oP.append(P[v]); oN.append(nn); oC.append(C[v]); oU.append(U[v])
            t.append(seen[k])
        oF.append(t)
    return np.array(oP), np.array(oF), np.array(oN), np.array(oU), np.array(oC)

def cone():
    k = Kit(); k.slab((0, .02, 0), (.5, .04, .5), 0x1d1e20, 'plastic', soft=.018)
    r = lambda y: .172 - (y - .04) / .66 * .142; seg = [(0xe8540f, .04, .27), (0xf1efe9, .27, .39), (0xe8540f, .39, .47), (0xf1efe9, .47, .55), (0xe8540f, .55, .69)]
    k.lathe([(.215, .04), (.21, .05), (.19, .056), (r(.06) + .004, .07)], 0xe8540f, 'plastic')
    for c, a, b in seg: o = .0035 if c == 0xf1efe9 else 0; k.lathe([(r(y) + o, y) for y in np.linspace(max(a, .066), b, 4)], c, 'plastic')
    k.lathe([(r(.69), .69), (r(.69) - .003, .698), (r(.69) - .009, .7), (.018, .69), (.016, .6)], 0xe8540f, 'plastic'); return k.make()

def parasol():
    k = Kit(); n = 8; per = 8; top = 2.62; R = 1.38; tilt = np.array([[1, 0, 0], [0, math.cos(.12), -math.sin(.12)], [0, math.sin(.12), math.cos(.12)]])
    def at(u, a):
        q = (a / (2 * math.pi) * n) % 1; sag = math.sin(math.pi * q); r = R * u * (1 - .055 * sag * u); y = top - .62 * u ** 1.75 - .05 * sag * u * (1 - .55 * u) - .02 * sag * u; return tilt @ np.array([r * math.cos(a), y - top, r * math.sin(a)]) + [0, top, 0]
    for i in range(n):
        A = np.linspace(i, i + 1, per + 1) / n * 2 * math.pi; t = i % 2 == 0; c = 0xffffff if t else 0xf4efe2; P = np.array([[at(u, a) for a in A] for u in np.linspace(.02, 1, 9)]); k.grid(P, c, 'cloth', t)
        e = P[-1]; V = np.stack([e, e + np.array([[0, -.08 - .015 * math.sin(3 * math.pi * j / per), 0] for j in range(per + 1)])]); k.grid(V, c, 'cloth', t); a = A[0]; q = [at(u, a) - [0, .012, 0] for u in np.linspace(.05, .99, 6)]
        for x, y in zip(q, q[1:]): k.rod(x, y, .006, 0xc9ccd0, 'metal', n=5)
        k.rod(at(.52, a) - [0, .014, 0], np.array([0, 2.02, -.06]), .005, 0xc9ccd0, 'metal', n=5)
    k.rod((0, -.0, 0), (0, 1.5, 0), .021, 0xf2f2ee, 'metal'); k.rod((0, 1.46, 0), (0, 2.66, 0), .017, 0xe9e9e4, 'metal'); k.rod((0, 1.42, 0), (0, 1.52, 0), .028, 0x3a3d42, 'plastic'); k.rod((0, 1.98, 0), (0, 2.05, 0), .032, 0x3a3d42, 'plastic'); k.rod((0, 2.6, 0), (0, 2.76, 0), .02, 0xf4efe2, 'plastic', r1=.006)
    m = np.linspace(0, 2 * math.pi, 20, endpoint=False); k.grid(np.stack([np.stack([r * np.cos(m), y + .012 * np.sin(m * 3), r * np.sin(m)], 1) for r, y in ((.3, -.02), (.2, .03), (.1, .075), (.03, .09))]), 0xd9bd8b, 'sand', close=True); return k.make()

def lounger():
    k = Kit(); w = 0xb98a5a; a = -.92; back = np.array([[1, 0, 0], [0, math.cos(a), math.sin(a)], [0, -math.sin(a), math.cos(a)]]); hinge = np.array([0, .34, -.22])
    for x in (-.31, .31):
        k.slab((x, .31, .31), (.05, .07, 1.08), w, 'wood'); k.slab((x, .155, .72), (.055, .31, .06), w, 'wood'); k.slab((x, .155, -.12), (.055, .31, .06), w, 'wood'); k.slab(hinge + back @ np.array([x, 0, -.36]), (.045, .05, .74), w, 'wood', turn=back); k.rod((x, .3, -.02), hinge + back @ np.array([x, -.02, -.42]) - [0, .0, .12], .014, 0x8d9094, 'metal'); k.rod((x, 0, -.62), hinge + back @ np.array([x, -.02, -.42]), .016, w, 'wood')
    for z in np.linspace(-.16, .8, 11): k.slab((0, .345, z), (.6, .02, .07), w, 'wood', soft=.007)
    def pad(z0, z1, T, o, y):
        n, m = 25, 13; Z = np.linspace(z0, z1, n); X = np.linspace(-.29, .29, m); q = np.zeros((2 * n, m, 3))
        for i, z in enumerate(Z):
            e = min(1, (min(z - z0, z1 - z) / .035 + .02)) ** .5; seam = 1 - .3 * math.exp(-((((z - z0) / .235) % 1 - .5) / .09) ** 2)
            for j, x in enumerate(X): f = min(1, ((.29 - abs(x)) / .035 + .02)) ** .5 * e; h = .036 * f; q[i, j] = (x, y + h + .012 * f * seam, z); q[2 * n - 1 - i, j] = (x, y - h * .5, z)
        P = q @ T.T + o; c = np.where((np.abs(np.abs(q[..., 0]) - .2) < .032)[..., None], rgb(0xf6f1e4), rgb(0xffffff)); k.grid(P, c.reshape(-1, 3), 'cloth', 1)
    pad(-.2, .84, np.eye(3), np.zeros(3), .388); pad(-.72, -.01, back, hinge, .055); k.rod(hinge + back @ np.array([-.2, .125, -.64]), hinge + back @ np.array([.2, .125, -.64]), .055, 0xf6f1e4, 'cloth', n=14); return k.make()

def surfboard():
    k = Kit(); n = 40; m = 20; L = 2.28; P = np.zeros((n, m, 3)); C = np.zeros((n, m, 3))
    for i in range(n):
        s = i / (n - 1); u = .5 - .5 * math.cos(math.pi * s); w = .25 * max(1e-3, (1 - abs(2 * u - 1.06) ** 2.6 / 1.06 ** 2.6 if u < .53 else 1 - (abs(u - .53) / .47) ** 2.3)) ** .62; th = .034 * min(1, w / .12) ** .7; rock = .11 * max(0, (u - .62) / .38) ** 2 + .03 * max(0, (.2 - u) / .2) ** 2
        for j in range(m):
            t = 2 * math.pi * j / m; x = w * math.copysign(abs(math.cos(t)) ** .8, math.cos(t)); z = th * math.copysign(abs(math.sin(t)) ** .9, math.sin(t)); P[i, j] = (x, u * L - .24, z - rock); d = abs(x - .55 * (u - .5) * .3); C[i, j] = rgb(0xf6f2e6) if u > .72 or .3 < u < .36 or .39 < u < .41 else rgb(0xffffff)
    white = C.reshape(-1, 3)[:, 2] < .95; F = []
    tilt = np.array([[1, 0, 0], [0, math.cos(-.07), -math.sin(-.07)], [0, math.sin(-.07), math.cos(-.07)]]); Q = P.reshape(-1, 3) @ tilt.T
    for i in range(n - 1):
        w = C[i, 0, 2] < .95 or C[i + 1, 0, 2] < .95; a = [i * m + j for j in range(m)] + [(i + 1) * m + j for j in range(m)]; f = []
        for j in range(m): f += [(j, m + j, (j + 1) % m), ((j + 1) % m, m + j, m + (j + 1) % m)]
        k.add(Q[a], f, 0xf4efe2 if w else 0xffffff, 'plastic', 0 if w else 1)
    k.add((np.array([[-.004, y, z] for y, z in S_line(P)] + [[.004, y, z] for y, z in S_line(P)])) @ tilt.T, strip(len(S_line(P))), 0x6b4a2c, 'wood')
    for x, s in ((0, 1), (-.11, .7), (.11, .7)): f = np.array([(x, .02, -.03), (x, .17, -.03), (x, .10, -.03 - .13 * s), (x, .03, -.03 - .14 * s)]); g = np.vstack([f + [.004, 0, 0], f - [.004, 0, 0]]) @ tilt.T; k.add(g, [(0, 1, 2), (0, 2, 3), (4, 6, 5), (4, 7, 6), (1, 5, 2), (2, 5, 6), (2, 6, 3), (3, 6, 7)], 0x24262a, 'plastic')
    return k.make()
def S_line(P): i = 5; return [(P[r, i, 1], P[r, i, 2] + .002) for r in range(2, len(P) - 2)]
def strip(n): return [t for i in range(n - 1) for t in ((i, n + i, i + 1), (i + 1, n + i, n + i + 1))]

# ---- shapes melted together: distances on a raster, then a skin
def field(f, lo, hi, step, faces):
    g = [np.arange(a, b + step, step) for a, b in zip(lo, hi)]; X = np.stack(np.meshgrid(*g, indexing='ij'), -1); D = f(X); v, t, _, _ = marching_cubes(D, 0, spacing=(step,) * 3); v = v + np.array(lo); t = t[:, ::-1] if np.sign(trimesh.Trimesh(v, t, process=False).volume) < 0 else t
    v, t = fast_simplification.simplify(v.astype('f4'), t.astype('i4'), target_reduction=max(0, 1 - faces / len(t))); return np.asarray(v, float), np.asarray(t, int)
def melt(a, b, k): h = np.clip(.5 + .5 * (b - a) / k, 0, 1); return b + (a - b) * h - k * h * (1 - h)
def bone(X, a, b, ra, rb): a, b = np.array(a, float), np.array(b, float); d = b - a; t = np.clip(((X - a) @ d) / (d @ d), 0, 1); return np.linalg.norm(X - a - t[..., None] * d, axis=-1) - (ra + (rb - ra) * t)
def egg(X, c, r): r = np.array(r, float); q = (X - np.array(c, float)) / r; l = np.linalg.norm(q, axis=-1); return (l - 1) * r.min() * np.clip(l, .4, 1) ** 0
def grain(X, f, seed=1):
    r = np.random.default_rng(seed); o = np.zeros(X.shape[:-1])
    for i in range(10): d = r.normal(size=3); d /= np.linalg.norm(d); o += np.sin(X @ d * f * (.6 + .9 * r.random()) + r.random() * 6.28)
    return o / 10
def castle():
    def f(X):
        x, y, z = X[..., 0], X[..., 1], X[..., 2]; d = np.full(x.shape, 9.); r = np.hypot(x, z)
        d = melt(d, np.maximum(r - .43 + .55 * np.clip(y, 0, 1), y - .13), .05)
        def tower(cx, cz, R, H, teeth):
            q = np.hypot(x - cx, z - cz); t = np.maximum(q - R + .16 * R / .1 * .1 * (y / H), y - H); a = np.arctan2(z - cz, x - cx); t = np.maximum(t, -np.maximum(np.maximum(q - R * .58, H - .035 - y), y - 2)); return np.maximum(t, -np.maximum(np.cos(a * teeth) * R * .5 + .004, H - .03 - y))
        for cx, cz in ((-.27, -.27), (.27, -.27), (-.27, .27), (.27, .27)): d = melt(d, tower(cx, cz, .088, .36, 5), .018)
        d = melt(d, tower(0, 0, .15, .55, 7), .02)
        for a, b in (((-.27, -.27), (.27, -.27)), ((-.27, .27), (.27, .27)), ((-.27, -.27), (-.27, .27)), ((.27, -.27), (.27, .27))):
            a, b = np.array(a), np.array(b); e = b - a; l = np.linalg.norm(e); e = e / l; u = (x - a[0]) * e[0] + (z - a[1]) * e[1]; v = np.abs((x - a[0]) * -e[1] + (z - a[1]) * e[0]); d = melt(d, np.maximum(np.maximum(v - .035, y - .23 + .02 * (np.sin(u * 50) > 0)), np.abs(u - l / 2) - l / 2), .015)
        gate = np.maximum(np.maximum(np.abs(x) - .05, np.hypot(np.minimum(0, .13 - y), x) - .05), np.abs(z - .27) - .06); d = np.maximum(d, -gate); return np.maximum(d + .006 * grain(X, 60) + .003 * grain(X, 170, 5), -y)
    v, t = field(f, (-.46, -.01, -.46), (.46, .6, .46), .0095, 7000); k = Kit(); k.add(v, t, 0xdcbc86, 'sand'); k.rod((0, .5, 0), (0, .77, 0), .006, 0x9a7448, 'wood', n=6); w = np.linspace(0, .15, 7); k.grid(np.array([[(x, y, .012 * math.sin(x * 40)) for x in w] for y in (.765, .67)]), 0xd23a2e, 'cloth'); k.grid(np.array([[(x, y, .012 * math.sin(x * 40)) for x in w] for y in (.67, .765)]), 0xd23a2e, 'cloth'); return k.make(38)
def dog():
    def f(X):
        X = X.copy(); X[..., 0] = np.abs(X[..., 0]); d = egg(X, (0, .435, .14), (.098, .125, .15)); d = melt(d, egg(X, (0, .45, -.02), (.085, .098, .17)), .06); d = melt(d, egg(X, (0, .455, -.17), (.082, .095, .11)), .05)     # chest, belly, hips
        d = melt(d, bone(X, (0, .48, .2), (0, .6, .30), .075, .056), .05); d = melt(d, egg(X, (0, .635, .325), (.062, .062, .072)), .025); d = melt(d, bone(X, (0, .618, .37), (0, .597, .468), .037, .025), .022); d = melt(d, bone(X, (0, .588, .36), (0, .576, .445), .024, .016), .012)     # neck, skull, muzzle, jaw
        d = melt(d, egg(X, (.034, .655, .368), (.017, .013, .014)), .012); d = melt(d, bone(X, (.05, .675, .31), (.083, .60, .325), .021, .012) + 0, .012)      # brow, ear that hangs
        d = melt(d, bone(X, (.062, .43, .16), (.068, .29, .145), .052, .031), .035); d = melt(d, bone(X, (.068, .29, .145), (.068, .06, .165), .027, .019), .015); d = melt(d, egg(X, (.068, .026, .182), (.026, .024, .038)), .014)     # front leg
        d = melt(d, bone(X, (.058, .43, -.17), (.068, .28, -.135), .066, .038), .035); d = melt(d, bone(X, (.068, .28, -.135), (.068, .165, -.225), .033, .021), .015); d = melt(d, bone(X, (.068, .165, -.225), (.068, .05, -.2), .02, .018), .01); d = melt(d, egg(X, (.068, .026, -.182), (.026, .024, .038)), .014)
        p = [(0, .49, -.25), (0, .53, -.31), (0, .60, -.345), (0, .665, -.335)]
        for i in range(3): d = melt(d, bone(X, p[i], p[i + 1], .026 - .005 * i, .022 - .005 * i), .02)
        return d + .0022 * grain(X * np.array([1, 1, .35]), 190, 3)
    v, t = field(f, (-.15, -.01, -.40), (.15, .74, .53), .0062, 5200); x, y, z = np.abs(v[:, 0]), v[:, 1], v[:, 2]; s = lambda a, b, q: np.clip((q - a) / (b - a), 0, 1) ** 2 * (3 - 2 * np.clip((q - a) / (b - a), 0, 1)); g = .5 + .5 * grain(v, 26, 8)
    c = np.ones(len(v)) * .92; dark = np.maximum(s(.50, .56, y) * s(.12, -.02, z) * s(-.36, -.2, z) * .5, s(.045, .062, x) * (z > .27) * (z < .36) * (y > .58) * .55); c = c * (1 - dark) * (.86 + .24 * g); C = np.stack([c, c, c], 1)
    pale = np.maximum.reduce([s(.40, .34, y) * (y > .3) * (np.abs(z) < .2) * .8, s(.13, .07, y) * .75, s(.40, .43, z) * (y < .61) * .6, s(.2, .26, z) * s(.56, .5, y) * .7]); C = C + (np.array([1.5, 1.45, 1.4]) - C) * pale[:, None] * .45; C /= 1.25
    k = Kit(); k.l.append((v, t, C, MADE['fur'], 1))
    for q, r, h in (((0, .606, .488), (.0145, .011, .011), 0x141210),) + tuple(((e * .036, .642, .384), (.0092, .0092, .0082), 0x0d0a08) for e in (-1, 1)): b = trimesh.creation.icosphere(subdivisions=2); k.add(b.vertices * r + q, b.faces, h, 'plastic')
    k.lathe([(.077, -.012), (.081, -.008), (.081, .008), (.077, .012)], 0xc23326, 'cloth', n=20); p, *r = k.l.pop(); a = .72; T = np.array([[1, 0, 0], [0, math.cos(a), -math.sin(a)], [0, math.sin(a), math.cos(a)]]); k.l.append((p * [.86, 1, .98] @ T.T + [0, .545, .258], *r)); return k.make(70)

if __name__ == '__main__':
    box = old(); g = Glb()
    for name, a, lie in (('barrel', 'Barrel_02', 0), ('bin', 'metal_trash_can', 0), ('crate', 'wooden_crate_01', 0), ('bucket', 'wooden_bucket_01', 0), ('can', 'can_rusted', 1), ('bottle', 'plastic_bottle_gallon', 1)):
        sc, j, d = haven(a); parts = [m for m in sc.dump(concatenate=False) if hasattr(m.visual, 'uv') and m.visual.uv is not None]; print(a, [(m.metadata.get('name'), len(m.faces), m.bounds.round(2).tolist()) for m in parts])
        if a == 'metal_trash_can': parts = [m for m in parts if m.bounds[0][0] > -.05] or parts[:1]
        m = parts[0] if len(parts) == 1 else trimesh.util.concatenate(parts); P, F, N, UV = np.array(m.vertices), np.array(m.faces), np.array(m.vertex_normals), np.array(m.visual.uv); UV = np.c_[UV[:, 0], 1 - UV[:, 1]]
        if lie: R = np.array([[0, 1, 0], [-1, 0, 0], [0, 0, 1]]); P, N = P @ R.T, N @ R.T
        lo, hi = box[name]; size = (hi - lo); s = (np.prod(size) / np.prod(np.ptp(P, axis=0))) ** (1 / 3) if name == 'crate' else size.max() / np.ptp(P, axis=0).max(); P = P * s; P -= [(P[:, 0].min() + P[:, 0].max()) / 2, P[:, 1].min() - max(0, lo[1]), (P[:, 2].min() + P[:, 2].max()) / 2]
        g.add(name, P, F, N, UV, None); mt = j['materials'][0]; src = lambda t: os.path.join(d, j['images'][j['textures'][t['index']]['source']]['uri']); col = Image.open(src(mt['pbrMetallicRoughness']['baseColorTexture'])); nor = Image.open(src(mt['normalTexture'])).convert('RGB'); arm = Image.open(src(mt['pbrMetallicRoughness']['metallicRoughnessTexture'])).convert('RGB').resize(nor.size)
        picture(col, name + '_col'); r, gg, _ = nor.split(); picture(Image.merge('RGB', (r, gg, arm.split()[1])), name + '_nrm')      # x, y of the relief and the roughness
    for name, f in (('cone', cone), ('umbrella', parasol), ('lounger', lounger), ('surfboard', surfboard), ('sandcastle', castle), ('dog', dog)): P, F, N, U, C = f(); g.add(name, P, F, N, U, C)
    g.save(os.path.join(ROOT, 'assets/story/beach.glb'))
