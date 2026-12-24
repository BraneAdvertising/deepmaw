"""Plants of the sea built leaf by leaf: giant kelp and sea grass, with painted leaves. Vertex colour for the swaying shader: R height in the plant, G way out along the leaf, B a number of its own for each leaf."""
import math
import numpy as np


def leaf_picture(S, W, H, stem, light, dark, veins=9, wrinkle=1., seed=1):
    """Colour and height of a leaf, W along it, H across; row 0 at the bottom."""
    x, y = np.meshgrid(np.linspace(0, 1, W), np.linspace(-1, 1, H)); p = np.stack([x * 14, y * 2.2, 0 * x], -1); n = S.noise(p, seed, 5); n2 = S.noise(p * 5, seed + 1, 3)
    fan = (y + .10 * np.sin(x * 9) * (1 - y * y)) * veins; vein = np.exp(-((fan - np.round(fan)) / .09) ** 2) * (1 - .4 * np.abs(y)); mid = np.exp(-(y / .05) ** 2) * (1 - x * .8)
    wr = np.sin(x * 70 + 5 * n + 3 * np.abs(y) * 4) * (.35 + .65 * np.abs(y)) * wrinkle; h = .5 + .13 * wr + .25 * (n - .5) + .14 * vein + .2 * mid
    k = np.clip(.45 + .55 * (n - .5) * 2 + .12 * wr - .25 * vein + .18 * np.abs(y) ** 3, 0, 1)[..., None]; c = np.array(dark) * (1 - k) + np.array(light) * k; c = c * (1 - .35 * mid[..., None]) + np.array(stem) * .35 * mid[..., None]; spots = S.ss(.70, .78, n2)[..., None]; c = c * (1 - .45 * spots); tip = S.ss(.82, 1., x)[..., None]; c = c * (1 - .3 * tip) + np.array([.16, .10, .04]) * .3 * tip
    return c, h


def normal_from(S, h, k):
    gy, gx = np.gradient(h); n = np.stack([-gx * k, -gy * k, np.ones_like(h)], -1); n /= np.linalg.norm(n, axis=-1, keepdims=True); return n * .5 + .5


class Build:
    def __init__(s): s.v = []; s.uv = []; s.c = []; s.f = []
    def grid(s, P, U, C, close=False):
        r, c = P.shape[:2]; b = len(s.v); s.v += P.reshape(-1, 3).tolist(); s.uv += U.reshape(-1, 2).tolist(); s.c += C.reshape(-1, 3).tolist()
        for i in range(r - 1):
            for j in range(c - 1): s.f.append((b + i * c + j, b + i * c + j + 1, b + (i + 1) * c + j + 1, b + (i + 1) * c + j))
    def make(s, name):
        import bpy
        me = bpy.data.meshes.new(name); me.from_pydata(s.v, [], s.f); l = np.empty(len(me.loops), np.int32); me.loops.foreach_get('vertex_index', l); u = me.uv_layers.new(name='UVMap'); u.data.foreach_set('uv', np.array(s.uv, np.float32)[l].ravel()); a = me.color_attributes.new('Color', 'BYTE_COLOR', 'CORNER'); C = np.concatenate([np.array(s.c, np.float32), np.ones((len(s.c), 1), np.float32)], 1)[l]; a.data.foreach_set('color', C.ravel()); me.color_attributes.render_color_index = 0; me.color_attributes.active_color_index = 0
        o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o); return o


def strip(B, base, out, up, length, width, curl, seg, wide, uv, hgt, rnd, ripple, rng):
    """One leaf: from `base` in the direction `out`, hanging by `curl`; uv: (u0, u1, v0, v1) of its picture."""
    out = out / np.linalg.norm(out); side = np.cross(out, up); side /= np.linalg.norm(side); P = np.zeros((seg + 1, wide + 1, 3)); U = np.zeros((seg + 1, wide + 1, 2)); C = np.zeros((seg + 1, wide + 1, 3)); p = np.array(base, float); d = out.copy(); ph = rng.random() * 7
    for i in range(seg + 1):
        t = i / seg; w = width * (math.sin(math.pi * min(1, .06 + t * .94)) ** .55) * (1 - .55 * t) * (1 if t < 1 else .1)
        for j in range(wide + 1):
            q = j / wide * 2 - 1; n = np.cross(side, d); P[i, j] = p + side * q * w * .5 + n * (abs(q) * w * .16 + ripple * width * math.sin(t * 13 + ph + q * 2.2) * abs(q)); U[i, j] = (uv[0] + (uv[1] - uv[0]) * t, uv[2] + (uv[3] - uv[2]) * (q * .5 + .5)); C[i, j] = (hgt, t, rnd)
        p = p + d * length / seg; d = d + np.array([0, 0, -1.]) * curl / seg + side * (rng.random() - .5) * .25 / seg * 2; d /= np.linalg.norm(d)
    B.grid(P, U, C)


def kelp(S, name, L=14., stipes=5, step=.23, seed=3, tex=1024):
    """Giant kelp: a few ropes from one holdfast, a leaf with a gas bulb at every step, a crown of small leaves under the surface."""
    W = tex; H = tex // 2; c1, h1 = leaf_picture(S, W, H, (.42, .26, .07), (.52, .38, .075), (.24, .165, .032), seed=seed); c2, h2 = leaf_picture(S, W, H // 2, (.28, .16, .05), (.38, .25, .06), (.18, .11, .03), veins=14, wrinkle=.3, seed=seed + 5); col = np.concatenate([c1, c2, c2], 0); h = np.concatenate([h1, h2, h2], 0); nor = normal_from(S, h, 9.)
    im = S.image(name + '_color', S.srgb(col), q=88); nm = S.image(name + '_normal', nor, data=True, q=86); mat = S.material(name, im, nm, .38, double=True); out = []; up = np.array([0, 0, 1.])
    for lod, (sg, wd, sides, every, rings) in enumerate(((5, 2, 5, 1, 1), (3, 1, 3, 1, 4), (2, 1, 2, 4, 10))):
        rng = np.random.default_rng(seed); B = Build()
        for s in range(stipes):
            a0 = s / stipes * 6.283 + rng.random(); top = L * (1 - .22 * rng.random()); n = int(top / step); z = np.linspace(0, top, n + 1); lean = .05 * L; r0 = .12 + .8 * z / L; cx = np.cos(a0) * r0 * (1 + .3 * np.sin(z * .7 + s)) + .25 * np.sin(z * .33 + s * 2); cy = np.sin(a0) * r0 * (1 + .3 * np.cos(z * .6 + s)) + .25 * np.cos(z * .29 + s); path = np.stack([cx, cy, z], 1); rad = .022 * (1 - .55 * z / top); k = list(range(0, n + 1, rings)); k += [n] if k[-1] != n else []
            P = np.zeros((len(k), sides + 1, 3)); U = np.zeros((len(k), sides + 1, 2)); C = np.zeros((len(k), sides + 1, 3))
            for i, q in enumerate(k):
                for j in range(sides + 1): t = j / sides * 6.283; P[i, j] = path[q] + np.array([math.cos(t), math.sin(t), 0]) * rad[q] * (1 if lod < 2 else 1.6); U[i, j] = (z[q] * .35, .53 + .2 * j / sides); C[i, j] = (z[q] / L, 0, s / stipes)
            B.grid(P, U, C)
            for i in range(2, n + 1):
                t = i / n; a = i * 2.4 + s; rn = rng.random(3); crown = S.ss(.86, 1., np.array(t)); ln = (.95 + .5 * rn[0]) * (1 - .45 * float(crown)); wi = ln * (.24 + .08 * rn[1]); d = np.array([math.cos(a), math.sin(a), .35 + .5 * float(crown)])
                if i % every: continue
                big = 1 if every == 1 else 1.75; b = path[i] + d / np.linalg.norm(d) * .03; k0 = d / np.linalg.norm(d)
                if lod == 0:                 # the gas bulb
                    e = np.cross(k0, up); e /= np.linalg.norm(e); g = np.cross(e, k0); PP = np.zeros((4, 6, 3)); UU = np.zeros((4, 6, 2)); CC = np.zeros((4, 6, 3)); CC[..., 0] = z[i] / L; CC[..., 2] = rn[2]
                    for m, (u, rr) in enumerate(((0, .004), (.035, .017), (.075, .02), (.12, .004))):
                        for j in range(6): t2 = j / 5 * 6.283; PP[m, j] = b + k0 * u + (e * math.cos(t2) + g * math.sin(t2)) * rr; UU[m, j] = (u * 2, .78 + .2 * j / 5)
                    B.grid(PP, UU, CC); b = b + k0 * .11
                strip(B, b, d, up, ln * big ** .5, wi * big, 1.2 + 1.1 * rn[1], sg, wd, (0, 1, .005, .495), z[i] / L, rn[2], .10, rng)
        o = B.make('%s_LOD%d' % (name, lod)); S.smooth(o); o.data.materials.append(mat); out.append(o)
    return out, None, tex


def grass(S, name, L=.9, n=46, seed=5, tex=512):
    """A tuft of sea grass (ribbon leaves)."""
    c, h = leaf_picture(S, tex, tex // 2, (.12, .2, .05), (.13, .24, .05), (.045, .10, .025), veins=6, wrinkle=.15, seed=seed); im = S.image(name + '_color', S.srgb(np.concatenate([c, c], 0)), q=88); nm = S.image(name + '_normal', normal_from(S, np.concatenate([h, h], 0), 5.), data=True, q=86); mat = S.material(name, im, nm, .45, double=True); out = []; up = np.array([0, 0, 1.])
    for lod, (sg, wd, every, big) in enumerate(((6, 1, 1, 1), (3, 1, 2, 1.5), (2, 1, 5, 2.8))):
        rng = np.random.default_rng(seed); B = Build()
        for i in range(n):
            a, r, q = rng.random() * 6.283, (rng.random() ** .5) * .22, rng.random(4); ln = L * (.55 + .45 * q[0])
            if i % every: rng.random(sg + 2); continue
            strip2(B, np.array([math.cos(a) * r, math.sin(a) * r, 0]), np.array([math.cos(a + q[1]) * .22, math.sin(a + q[1]) * .22, 1.]), a + q[2] * 6, ln, .014 * (1 + .5 * q[3]) * big, .35 + .5 * q[1], sg, (0, 1, .02 + .25 * int(q[2] * 3.9) / 1., .02 + .25 * int(q[2] * 3.9) + .22), q[3])
        o = B.make('%s_LOD%d' % (name, lod)); S.smooth(o); o.data.materials.append(mat); out.append(o)
    return out, None, tex


def strip2(B, base, d, face, length, width, bend, seg, uv, rnd):
    side = np.array([math.cos(face), math.sin(face), 0]); d = d / np.linalg.norm(d); p = base.astype(float); P = np.zeros((seg + 1, 2, 3)); U = np.zeros((seg + 1, 2, 2)); C = np.zeros((seg + 1, 2, 3)); o = np.array([d[0], d[1], 0]); o = o / (np.linalg.norm(o) + 1e-6)
    for i in range(seg + 1):
        t = i / seg; w = width * (1 - max(0, t - .7) / .3 * .85)
        for j in (0, 1): P[i, j] = p + side * (j - .5) * w; U[i, j] = (uv[0] + (uv[1] - uv[0]) * t, uv[2] + (uv[3] - uv[2]) * j); C[i, j] = (t, t, rnd)
        p = p + d * length / seg; d = d + o * bend * (.3 + 1.4 * t) / seg; d[2] -= .15 * t / seg; d /= np.linalg.norm(d)
    B.grid(P, U, C)
