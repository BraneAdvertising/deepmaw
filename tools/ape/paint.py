"""The maps of one form, computed per texel from the sculpt: base colour, normal, ORM, glow, and the wounded and charged states.
python paint.py <mesh.pkl> <out dir> <size>"""
import sys, os, numpy as np, time, pickle
sys.path.insert(0, __file__.rsplit('/', 1)[0]); from sdf import *
from scipy.spatial import cKDTree
from scipy.ndimage import map_coordinates, distance_transform_edt, gaussian_filter
from PIL import Image
V = lambda *p: np.array(p, float); FUR_V = .1875; NVAR = 6
ss = lambda a, b, x: (lambda t: t * t * (3 - 2 * t))(np.clip((x - a) / (b - a), 0, 1))
mixv = lambda a, b, t: a + (np.asarray(b) - a) * t[:, None]
unitv = lambda x: x / (np.linalg.norm(x, axis=1, keepdims=True) + 1e-12)
lin = lambda *c: np.array([(x / 255) ** 2.2 for x in c])
SR = lambda x: np.clip(x, 0, 1) ** (1 / 2.2)
def loops_tangent(v, f, uv):
    """tangent and handedness per triangle corner, averaged over the corners that share position and uv"""
    e1, e2 = v[f[:, 1]] - v[f[:, 0]], v[f[:, 2]] - v[f[:, 0]]; d1, d2 = uv[:, 1] - uv[:, 0], uv[:, 2] - uv[:, 0]; det = d1[:, 0] * d2[:, 1] - d2[:, 0] * d1[:, 1]; r = 1 / np.where(np.abs(det) < 1e-14, 1e-14, det); T = (e1 * d2[:, 1:2] - e2 * d1[:, 1:2]) * r[:, None]; B = (e2 * d1[:, 0:1] - e1 * d2[:, 0:1]) * r[:, None]; return T, B
def bakeframe(p, n):
    """unique render vertices (position, uv) of a part: v, n, uv, tangent (4), faces, source vertex"""
    f, uv = p['f'], p['uv']; T, B = loops_tangent(p['v'], f, uv); key = np.concatenate([f.reshape(-1, 1), np.round(uv.reshape(-1, 2) * 65536).astype(int), np.repeat(np.sign((np.cross(n[f[:, 0]], T) * B).sum(1)), 3)[:, None].astype(int)], 1); _, idx, inv = np.unique(key, axis=0, return_index=True, return_inverse=True); inv = inv.ravel(); src = f.reshape(-1)[idx]; N = n[src]; t = np.zeros((len(idx), 3)); b = np.zeros((len(idx), 3)); np.add.at(t, inv, np.repeat(unitv(T), 3, 0)); np.add.at(b, inv, np.repeat(unitv(B), 3, 0)); t = unitv(t - (t * N).sum(1, keepdims=True) * N); w = np.where((np.cross(N, t) * b).sum(1) < 0, -1.0, 1.0); return dict(v=p['v'][src], n=N, uv=uv.reshape(-1, 2)[idx], t=np.concatenate([t, w[:, None]], 1), f=inv.reshape(-1, 3), src=src)
def raster(parts, R):
    """texel -> triangle and barycentrics. Rows run with Blender's v (up)."""
    tid = np.full((R, R), -1, np.int32); bar = np.zeros((R, R, 3), np.float32); off = 0
    for p in parts:
        uv = p['uv'] * R - .5
        for k in range(len(uv)):
            a, b, c = uv[k]; lo = np.floor(np.minimum(np.minimum(a, b), c)).astype(int); hi = np.ceil(np.maximum(np.maximum(a, b), c)).astype(int); lo = np.maximum(lo, 0); hi = np.minimum(hi, R - 1); d = (b[0] - a[0]) * (c[1] - a[1]) - (c[0] - a[0]) * (b[1] - a[1])
            if abs(d) < 1e-9 or np.any(hi < lo): continue
            x = np.arange(lo[0], hi[0] + 1)[None, :]; y = np.arange(lo[1], hi[1] + 1)[:, None]; w1 = ((x - a[0]) * (c[1] - a[1]) - (c[0] - a[0]) * (y - a[1])) / d; w2 = ((b[0] - a[0]) * (y - a[1]) - (x - a[0]) * (b[1] - a[1])) / d; w0 = 1 - w1 - w2; m = (w0 >= -1e-4) & (w1 >= -1e-4) & (w2 >= -1e-4); q = (slice(lo[1], hi[1] + 1), slice(lo[0], hi[0] + 1)); tid[q][m] = off + k; bar[q][m] = np.stack([w0, w1, w2], -1)[m]
        off += len(uv)
    return tid, bar
class Vol:
    def __init__(s, F): s.lo, s.h, s.d = F['lo'], F['h'], F['d']
    def __call__(s, p): q = (np.stack([np.abs(p[:, 0]), p[:, 1], p[:, 2]], 0) - s.lo[:, None]) / s.h; return map_coordinates(s.d, q, order=1, mode='nearest')
    def grad(s, p, e=.004): return np.stack([s(p + V(*(e * (i == j) for j in range(3)))) - s(p - V(*(e * (i == j) for j in range(3)))) for i in range(3)], 1) / (2 * e)
def cells(p, size, seed=0):
    """distance to the nearest and second nearest of scattered points, and the index of the nearest"""
    k = np.unique(np.floor(p / size).astype(int), axis=0); nb = np.unique((k[:, None] + np.array([(x, y, z) for x in (-1, 0, 1) for y in (-1, 0, 1) for z in (-1, 0, 1)])[None]).reshape(-1, 3), axis=0); h = lambda j: ((nb[:, 0] * 73856093 ^ nb[:, 1] * 19349663 ^ nb[:, 2] * 83492791 ^ (seed * 7919 + j * 104729 + 17)) * 2654435761 >> 7 & 0xffffff) / 16777216.0; pts = (nb + np.stack([h(0), h(1), h(2)], 1)) * size;      # a point per cell that does not depend on what is asked for: the picture can be painted in bands
    d, i = cKDTree(pts).query(p, k=2, workers=-1); return d[:, 0] / size, d[:, 1] / size, i[:, 0]
def ridge(p, o=3, seed=0): return sum(.5 ** i * (1 - np.abs(vnoise(p * 2.03 ** i, seed + 11 * i))) for i in range(o)) / (2 - .5 ** (o - 1))
def seg(p, a, b): return (lambda t: np.linalg.norm(p - a - np.clip(t, 0, 1)[:, None] * (b - a), axis=1))(((p - a) @ (b - a)) / ((b - a) @ (b - a)))

def strands(R, H, seed=3):
    """the hair strip: NVAR wet locks, root at the bottom: colour factor, alpha, tangent normal. Many fine hairs drawn towards a few points, each with a length of its own, so that a lock ends in single hairs"""
    W = R // NVAR; px = 1 / W; rng = np.random.default_rng(seed); C = np.zeros((H, R)); A = np.zeros((H, R)); NX = np.zeros((H, R)); Y = np.linspace(0, 1, H)[:, None]
    for k in range(NVAR):
        X = np.arange(W)[None, :] / W; m = 7; tips = .5 + (np.arange(m) - (m - 1) / 2) * .135 + rng.normal(size=m) * .03; tl = .62 + .38 * rng.random(m); top = np.full((H, W), -1.0); s = np.s_[:, k * W:(k + 1) * W]
        for j in range(230):
            x0 = .06 + .88 * rng.random(); g = np.argmin(np.abs(tips - x0) + rng.random(m) * .10); stray = rng.random() < .12; ln = min(.995, tl[g] * (.30 + .70 * rng.random() ** .8)) if not stray else .6 + .38 * rng.random(); xt = tips[g] + rng.normal() * (.032 if not stray else .09); b = rng.normal() * .03; t = Y / ln; tc = np.clip(t, 0, 1); x = x0 + (xt - x0) * tc ** 1.5 + b * np.sin(np.pi * tc) + .006 * np.sin(tc * 9 + j); w = np.maximum((.0075 + .0050 * rng.random()) * (1 - tc) ** .6, .95 * px); d = (X - x) / w; hit = (np.abs(d) < 1) & (t < 1); z = rng.random() + (1 - d * d) * .12; hit &= z > top; z = np.broadcast_to(z, top.shape); top[hit] = z[hit]; sh = (.30 + .95 * rng.random()) * (.55 + .45 * tc); C[s][hit] = np.broadcast_to(sh * (.62 + .38 * (1 - d * d)), hit.shape)[hit]; NX[s][hit] = np.broadcast_to(d * .5, hit.shape)[hit]; A[s][hit] = 1
    idx = distance_transform_edt(A == 0, return_distances=False, return_indices=True); return C[tuple(idx)], A, NX[tuple(idx)] * (A > 0)

LIFT = 1.0      # the engine copy: how much lighter hide, stone and hair are than in the web's pictures (its shader lifts them; engine.py sets this)
def paint(M, R, log=print, band=None):
    """band: (first, last) row to paint, for sizes whose texels do not fit into memory at once"""
    t0 = time.time(); a, J, P = M['a'], M['J'], M['parts']; L = lambda x, y: float(x + (y - x) * a); hd = J['head']; import mesh, ape; g = ape.HEAD(a)
    for p in P:
        if p['n'] is None: p['n'] = mesh.vnorm(p['v'], p['f'])
        if p['mat'] == 'hard' and 'sid' in p:      # stones: facets half rounded
            pass
        p['rv'] = bakeframe(p, p['n'])
    tid, bar = raster(P, R); log('raster', round(time.time() - t0, 1)); ok = tid >= 0
    if band: ok[:max(0, band[0] - 6)] = False; ok[band[1] + 6:] = False
    I = np.where(ok); T = tid[I]; b = bar[I]; off = np.cumsum([0] + [len(p['f']) for p in P]); pid = np.searchsorted(off, T, 'right') - 1
    o2 = np.cumsum([0] + [len(p['rv']['v']) for p in P]); cat = lambda k: np.concatenate([p['rv'][k] for p in P]); rf = np.concatenate([p['rv']['f'] + o2[k] for k, p in enumerate(P)]); v, n, t, uv = cat('v'), cat('n'), cat('t'), cat('uv'); F = rf[T]; I3 = lambda A: (A[F] * b[..., None]).sum(1); p0, n0, tt = I3(v), unitv(I3(n)), I3(t); w = np.sign(tt[:, 3]); tt = unitv(tt[:, :3]); bb = np.cross(n0, tt) * w[:, None]
    # metres per texel along both axes of the picture
    Tn, Bn = loops_tangent(v, rf, uv[rf]); su, sv = np.linalg.norm(Tn, axis=1)[T] / R, np.linalg.norm(Bn, axis=1)[T] / R
    name = np.array([p['name'] for p in P])[pid]; mat = np.array([p['mat'] for p in P])[pid]; vol = Vol(M['field']); skin = mat == 'skin'; lidm = np.char.startswith(name, 'lid'); tl = name == 'tail'; hard = (mat == 'hard') & (name != 'teeth'); teeth = name == 'teeth'; mouth = mat == 'mouth'; eye = mat == 'eye'; head = name == 'head_skin'
    p1 = p0.copy(); k = np.where(skin & ~lidm & (name != 'tail'))[0]
    for _ in range(2): G = vol.grad(p1[k]); d = vol(p1[k]); p1[k] -= (G / (np.linalg.norm(G, axis=1, keepdims=True) + 1e-6)) * np.clip(d, -.02, .02)[:, None]
    n1 = n0.copy(); G = unitv(vol.grad(p1[k], .005)); q = (G * n0[k]).sum(1) > .2; n1[k[q]] = G[q]; fc = np.concatenate([p['v'][p['f']] for p in P])[T]; fn = unitv(np.cross(fc[:, 1] - fc[:, 0], fc[:, 2] - fc[:, 0])); n1[hard] = unitv(.80 * fn[hard] + .20 * n0[hard]); log('high', round(time.time() - t0, 1))
    N = len(p0); ht = np.zeros(N); hw = np.zeros(N); col = np.zeros((N, 3)); rough = np.full(N, .7); ao = np.ones(N); em = np.zeros((N, 3)); met = np.zeros(N); order = np.full(N, .5); chg = np.zeros((N, 3)); time_ = np.full(N, .5); wcol = np.zeros((N, 3)); wem = np.zeros((N, 3)); wr = np.zeros(N); mark = np.zeros(N)      # mark: where the wounds are (the engine opens only those)
    LAVA = np.stack([lin(255, 60, 6), lin(255, 150, 30), lin(255, 225, 120)]); hot = lambda x: mixv(LAVA[0] * np.clip(x, 0, 1)[:, None], LAVA[1], ss(.35, .75, x)) + (LAVA[2] - LAVA[1]) * ss(.75, 1.1, x)[:, None]
    # ---- occlusion from the volume and from the stones
    for h_, w_ in ((.012, .30), (.03, .30), (.07, .30), (.14, .22)): ao[skin] -= (1 - tl[skin]) * w_ * np.clip(1 - vol(p1[skin] + n1[skin] * h_) / h_, 0, 1)
    X = np.concatenate([np.concatenate([p['v'][p['f']].mean(1), p['v']]) for p in P if p['mat'] == 'hard' and 'sid' in p and '_broken' not in p['name']]); ds = cKDTree(X).query(p1, workers=-1, distance_upper_bound=.2)[0]; ds = np.where(np.isfinite(ds), ds, .2)
    # ---- skin
    k = np.where(skin)[0]; x = p1[k]; nn = n1[k]; m = x.copy(); m[:, 0] = np.abs(m[:, 0]); ft = cKDTree(M['hv']); dd, ii = ft.query(x, k=4, workers=-1); fw = M['furry'][ii].mean(1); fw = np.where(lidm[k], 0, fw); qh = (x - hd) / g; hh = head[k] | lidm[k]
    fw = np.clip(fw + .35 * (vnoise(x * 14, 5) * (fw > .05) * (fw < .95)), 0, 1); bare = 1 - fw
    kn, wr_, el, sh, to = J['claws_L'], J['hand_L'], J['forearm_L'], J['upperarm_L'], J['toe_L']; hand = ss(.30, .16, np.linalg.norm(m - (kn + wr_) / 2, axis=1)); footm = ss(.16, .06, x[:, 1]) * (x[:, 2] > -1); sole = ss(.02, .004, x[:, 1]); armu = ss(.34, .2, seg(m, sh, el)); face = np.exp(-((qh - V(0, .03, .27)) ** 2 @ V(20, 26, 22))) * hh; chest = (~hh) * ss(.0, .4, nn[:, 2]) * bare
    pw_ = 1 - np.maximum(ss(.70, .84, ((m - el) @ (wr_ - el)) / ((wr_ - el) @ (wr_ - el))) * (seg(m, el, wr_) < .3), ss(.34, .24, seg(m, wr_, kn)))      # no lava on wrist and hand
    gg = L(.62, 1.0); c1, c2, ci = cells(x + .004 * np.stack([vnoise(x * 60, i) for i in range(3)], 1), .021 * gg, 1); leather = ss(.0, .28, c2 - c1); d1, d2, _ = cells(x, .0075 * gg + .001, 2); pore = ss(.0, .35, d2 - d1)
    ws = np.stack([x[:, 0] * .8, x[:, 1] * 1.6 + x[:, 2] * .4, x[:, 2]], 1); wr1 = ridge(ws * 17 / gg + .4 * vnoise(x * 9, 4)[:, None], 3, 21); wr2 = ridge(x * V(26, 34, 26) / gg, 3, 31); vein = ss(.955, .995, 1 - np.abs(vnoise(x * V(9, 5, 9) / gg + .5 * fbm(x * 12, 2, 9)[:, None], 41))) * ss(.1, .5, vnoise(x * 4, 44) + .35)
    ht[k] = (.0005 * leather + .0005 * pore + (.0032 + .0092 * face + .0040 * hand) * -ss(.72, .97, wr1) + (.0012 + .0060 * face + .0026 * hand) * -ss(.70, .97, wr2) + .0046 * vein * (.25 + 2.6 * armu + .6 * chest) + .0050 * fbm(x * 11, 3, 51)) * gg * (bare * .9 + .1)
    # fibres of the muscles: fine ridges along each one's own pull
    c0 = J['chest']; fib = np.tile(V(.25, 1, .1), (len(x), 1)); pec = np.exp(-(((m - c0 - V(L(.13, .23), -.03, L(.26, .40))) / V(L(.17, .30), L(.13, .20), .30)) ** 2).sum(1) * .8); fib = mixv(fib, unitv(sh + V(0, .02, .1) - m + 1e-6), np.clip(pec * 1.6, 0, 1)); fib = mixv(fib, np.tile(unit(el - sh), (len(x), 1)), ss(.36, .22, seg(m, sh, el)) * (1 - np.clip(pec * 1.6, 0, 1))); fib = mixv(fib, np.tile(unit(wr_ - el), (len(x), 1)), ss(.36, .24, seg(m, el, wr_))); fib = unitv(fib - (fib * V(1, 1, 1) * np.stack([nn[:, 0] * np.sign(x[:, 0]), nn[:, 1], nn[:, 2]], 1)).sum(1, keepdims=True) * np.stack([nn[:, 0] * np.sign(x[:, 0]), nn[:, 1], nn[:, 2]], 1)); fsd = np.cross(np.stack([nn[:, 0] * np.sign(x[:, 0]), nn[:, 1], nn[:, 2]], 1), fib); fr = np.stack([(m * fsd).sum(1) * 62 / gg, (m * fib).sum(1) * 5, 0 * x[:, 0]], 1); stri = vnoise(fr + .5 * vnoise(x * 11, 201)[:, None], 202) + .5 * vnoise(fr * V(2.2, 1.4, 1), 203); ht[k] += .0017 * gg * stri * bare * (~hh) * (1 - hand) * (1 - footm)
    # fine wrinkles of the face: rings round the eyes and the nose, closer together than the sculpted folds
    eq = np.stack([np.abs(qh[:, 0]) - .088, qh[:, 1] - .130], 1); re = np.linalg.norm(eq * V(1, 1.25), axis=1); rn = np.linalg.norm(np.stack([np.abs(qh[:, 0]), qh[:, 1] - .05], 1) * V(1, .85), axis=1); wa = .9 * vnoise(x * 16, 301); wk = np.maximum(ss(.45, .98, np.sin(re * 330 + 3 * wa)) * ss(.115, .06, re) * ss(.028, .040, re), .8 * ss(.50, .98, np.sin(rn * 300 + 4 * wa)) * ss(.060, .080, rn) * ss(.17, .13, rn) * (qh[:, 1] < .11)) * (.45 + .55 * ss(-.4, .4, vnoise(x * 22, 302))) * np.clip(face * 2, 0, 1) * bare; ht[k] -= .0042 * gg * wk
    # knuckle creases on the fingers
    fk = np.sin((m[:, 1] * 1.0 + m[:, 2]) * 170 / gg); ht[k] -= .0016 * gg * ss(.55, .98, fk) * hand
    # the coat under the cards: streaks along the lie of the hair
    fl = np.tile(V(0, -1, -.35), (len(x), 1)); fl[hh] = V(0, -.35, -1); fl = unitv(fl - (fl * nn).sum(1, keepdims=True) * nn); sd = np.cross(nn, fl); al, ac = (x * fl).sum(1), (x * sd).sum(1); rows = np.stack([ac * 210, al * 8, (x * nn).sum(1) * 20], 1); st1 = vnoise(rows + .8 * vnoise(x * 18, 61)[:, None], 62); st2 = vnoise(rows * V(2.3, 1.8, 1), 63); ht[k] += (.0040 * st1 + .0022 * st2) * fw * gg
    # scars: old cuts on chest, arms and face
    rng = np.random.default_rng(77); cand = np.where(M['furry'] < .2)[0]; scar = np.zeros(len(x)); gash = np.zeros(len(x)); gl = np.zeros(len(x))
    for j in range(int(L(12, 34)) + 26):
        c = M['hv'][rng.choice(cand)]; dr = rng.normal(size=3); nc = vol.grad(c[None], .005)[0]; nc = nc / (np.linalg.norm(nc) + 1e-9); dr = unit(dr - nc * (dr @ nc)); ln = gg * (.05 + .10 * rng.random()); old = j < int(L(12, 34)); near = np.where(((x - c) ** 2).sum(1) < (ln * (1.6 if old else 2.4)) ** 2)[0]; y = x[near] + .006 * np.stack([vnoise(x[near] * 40, 70 + i) for i in range(3)], 1); s_ = seg(y, c - dr * ln, c + dr * ln); wd = gg * (.0062 if old else .021) * (1 - .8 * np.clip(np.abs((y - c) @ dr) / ln, 0, 1) ** 2)
        if old: scar[near] = np.maximum(scar[near], ss(1.6, .3, s_ / wd))
        else: gash[near] = np.maximum(gash[near], ss(1.5, .4, s_ / wd)); gl[near] = np.maximum(gl[near], ss(4.2, 1.0, s_ / wd))
    ht[k] += .0030 * gg * scar * (.4 + vnoise(x * 60, 82)); hw[k] = ht[k] - .0085 * gg * gash + .0022 * gg * (gl - gash) * (1 + vnoise(x * 120, 80))
    cav = np.clip(1 + (vol(x + nn * .016) - .016) / .010, 0, 1.25); cav = np.where(tl[k], 1, cav); deep = np.clip(1 + (vol(x + nn * .055 * gg) - .055 * gg) / (.030 * gg), 0, 1.3); deep = np.where(tl[k], 1, deep); tone = fbm(x * 5, 3, 90); base = np.tile(lin(86, 79, 77), (len(x), 1)); base = mixv(base, lin(126, 112, 105), ss(.0, .6, tone) * .6); base = mixv(base, lin(62, 58, 60), np.clip(hand * .55 + footm * .6, 0, .85)); base = mixv(base, lin(122, 111, 107), np.clip(face * 1.4, 0, .9)); ear = hh * ss(.155, .185, np.abs(qh[:, 0])) * ss(.10, .04, qh[:, 2]); base = mixv(base, lin(96, 76, 72), ear * .8); base = mixv(base, lin(92, 62, 56), .26 * ss(.2, .7, vnoise(x * 7, 91)) * (chest + .3 * face)); base *= (.84 + .16 * leather * (.7 + .3 * pore) + .10 * vnoise(x * 90, 92))[:, None]; base *= (1 - .50 * ss(.75, .98, wr1) * (.4 + .6 * np.maximum(face, hand)) - .30 * ss(.72, .98, wr2) * np.maximum(face, .4))[:, None]; base *= (1 - .42 * wk)[:, None]; base = mixv(base, lin(158, 100, 94), scar * .75); lips = np.exp(-((qh - V(0, -.08, .305)) ** 2 @ V(20, 420, 60))) * hh; base = mixv(base, lin(44, 34, 36), .55 * lips)
    inside = hh * (np.abs(qh[:, 0]) < .135) * ss(.318, .304, qh[:, 2]) * ss(-.060, -.068, qh[:, 1]) * ss(-.13, -.12, qh[:, 1]) * (qh[:, 2] > .02) * ss(.75, .40, deep); base = mixv(base, lin(92, 26, 26), inside); coat = np.tile(lin(58, 53, 52), (len(x), 1)) * (.75 + .5 * ss(-.7, .7, st1) + .25 * st2)[:, None]; base = mixv(base, coat, ss(.25, .7, fw)); fo = np.clip(face * 1.6, 0, 1) * (1 - inside); base *= ((.45 + .55 * np.clip(cav, 0, 1.15)) * (.28 + .72 * deep) * (1 - fo) + fo * (.48 + .52 * np.clip(cav, 0, 1.2)) * (.80 + .20 * deep))[:, None]
    # burnt skin round the stones, lava in the cracks between them
    dk = ds[k]; burn = ss(.075 * gg, .012 * gg, dk); base = mixv(base, lin(30, 26, 27), burn * .85 * (1 - hh * .5)); gap = ss(.026 * gg, .007 * gg, dk) * ss(-.25, .55, vnoise(x * 6, 95) + L(.08, .34)) * ~hh * pw_; fl_ = .55 + .45 * vnoise(x * 30, 96); E = hot(gap * (.55 + .5 * fl_)) * gap[:, None]
    c1_, c2_, _ = cells(x + .02 * np.stack([vnoise(x * 16, 100 + i) for i in range(3)], 1), .15 * gg, 9); vs = ss(.030, .004, c2_ - c1_) * ss(.24 * gg, .04, dk) * ss(.0, .5, vnoise(x * 5, 97) + L(-.25, .32)) * ~hh * pw_ * (1 - .5 * fw); E = np.maximum(E, hot(vs * .82) * vs[:, None]); ht[k] -= .004 * gg * vs; hw[k] -= .004 * gg * vs; em[k] = E * (1 - .0 * fw)[:, None]
    fold = ss(.85, .25, deep) * ~hh; base = base * (1 - .22 * armu * bare)[:, None]; col[k] = base; wetm = ss(-.35, .45, fbm(x * V(7, 3, 7), 3, 210)) * bare; rough[k] = np.clip(.66 - .20 * wetm + .10 * fw - .04 * hand - .05 * leather * bare - .05 * chest + .10 * vnoise(x * 25, 98) - .06 * lips - .25 * inside + .40 * fold, .32, 1); ao[k] = np.clip(ao[k], .15, 1) * (1 - .45 * fw) * (1 - .45 * ss(.03, .0, dk)); ao[k] = np.maximum(ao[k], .55 * fo); ao[k] *= 1 - .65 * fold      # no light and no shine in the folds: at night they stood out as white edges
    mark[k] = gl; wcol[k] = mixv(base, lin(150, 26, 20), gl * .9); wcol[k] = mixv(wcol[k], lin(60, 6, 6), gash * .8); wem[k] = np.maximum(em[k], hot(gash * .62) * (gash ** 2)[:, None] * .8); order[k] = np.clip(.5 + .5 * vnoise(x * 3.1, 120) * .8 + .25 * vnoise(x * 11, 121) + .25 * gl, .03, .97); chv = np.maximum(np.maximum(vs, gap), ss(.045, .006, c2_ - c1_) * (.9 - .5 * hh)); chg[k] = hot(chv * .95) * chv[:, None] + lin(255, 60, 6) * (.10 * burn)[:, None]
    # ---- stones
    k = np.where(hard)[0]; x = p0[k]; nn = n0[k]; sid = np.full(len(k), -1); cc = np.zeros((len(k), 3)); sn = np.zeros((len(k), 3)); hr = np.zeros((len(k), 3)); brk = np.char.find(name[k], '_broken') >= 0; horn = np.char.startswith(name[k], 'brk') | (name[k] == 'brow')
    for j, p in enumerate(P):
        q = np.where(pid[k] == j)[0]
        if len(q): s0 = p['sid'][p['f'][T[k[q]] - off[j], 0]]; cc[q] = p['sc'][s0]; sn[q] = p['sn'][s0]; hr[q] = np.random.default_rng(j).random((len(p['sc']), 3))[s0]; sid[q] = s0
    hg = ((x - cc) * sn).sum(1); big = ridge(x * 13 / gg + 9 * hr, 4, 130); lay_ = (x * unitv(sn + .5 * hr - .25)).sum(1); strat = np.abs(((lay_ + .016 * vnoise(x * 14, 131)) * 30 / gg) % 1 - .5) * 2; f1, f2, _ = cells(x + .015 * np.stack([vnoise(x * 24, 132 + i) for i in range(3)], 1), L(.125, .062) * gg, 12); chip = ss(.0, .16, f2 - f1); e1, e2, _ = cells(x, .016 * gg, 13); grain = vnoise(x * 160, 136); hs = (.0200 * big + .0040 * (1 - .7 * horn) * ss(.1, .5, strat) + .0046 * chip + .0016 * ss(0, .3, e2 - e1) + .0010 * grain) * gg; ht[k] = hs; hw[k] = hs
    rock = np.tile(lin(66, 61, 60), (len(k), 1)) * (.72 + .55 * hr[:, :1]); rock = mixv(rock, lin(118, 110, 104), ss(.60, .95, big) * .75); rock *= (.55 + .45 * chip)[:, None] * (.82 + .18 * ss(.1, .5, strat))[:, None] * (.9 + .22 * grain)[:, None]; tip = horn * ~brk * np.where(name[k] == 'brow', ss(-.005, .030 * gg, hg), ss(.10 * gg, .24 * gg, hg)); rock = mixv(rock, np.where((name[k] == 'brow')[:, None], lin(206, 194, 168), lin(138, 126, 110)), np.where(name[k] == 'brow', 1.0, tip * (.30 + .60 * ss(.35, .85, big)))); foot_ = ss(.013 * gg, -.006 * gg, hg) * ss(-.075 * gg, -.025 * gg, hg); crack = L(.72, 1.0) * ss(L(.060, .034), L(.012, .008), f2 - f1) * ss(.02, .45, vnoise(x * 6, 137) + L(.42, -.40) * np.where(np.char.find(name[k], 'mantle') + np.char.find(name[k], 'crag') > -2, 1.0, L(-1.2, 1.0))) * (1 - tip) * (1 - .5 * horn); fl_ = .6 + .4 * vnoise(x * 30, 96); ef = np.maximum(foot_ * L(.66, .76) * ss(-.3, .4, vnoise(x * 6, 95) + L(.18, .3)), crack * .85) * (name[k] != 'brow'); inn = brk * ss(.55, .95, (nn * sn).sum(1)); em[k] = np.maximum(hot(ef * fl_ * 1.15) * ef[:, None], hot(inn * (.35 + .6 * (1 - chip))) * (inn * (1 - .7 * chip))[:, None]); rock *= (1 - .55 * foot_ * 0)[:, None]; col[k] = rock; rough[k] = np.clip(.78 - .36 * ss(.3, .7, vnoise(x * 9, 211)) - .10 * ss(.5, .95, big) + .1 * grain - .18 * tip, .35, .95); ao[k] = np.clip(.42 + .58 * ss(-.01, .045 * gg, hg), 0, 1) * (.72 + .28 * chip); wcol[k] = rock * .8; cw = np.maximum(ef, ss(.075, .012, f2 - f1) * .9 * (1 - .7 * tip)); wem[k] = hot(cw * fl_ * 1.1) * cw[:, None] * .9; wem[k] = np.maximum(wem[k], em[k]); order[k] = np.clip(.45 + .5 * vnoise(cc * 9, 140), .03, .97); chg[k] = hot(cw * 1.1) * cw[:, None] * 1.0 + LAVA[0] * .12 * foot_[:, None]
    # ---- teeth, mouth, eyes
    k = np.where(teeth)[0]; x = p0[k]; tj = np.array(['j' if b_ == 'jaw' else 'h' for b_ in P[int(np.where([p['name'] == 'teeth' for p in P])[0][0])]['bone']]) if len(k) else []; ld = np.where(x[:, 1] > hd[1] - .083 * g, (hd[1] - .046 * g) - x[:, 1], x[:, 1] - (hd[1] - .118 * g)) / (.09 * g); base = mixv(np.tile(lin(138, 116, 86), (len(k), 1)), lin(218, 208, 182), ss(.05, .75, ld)); base *= (.88 + .16 * vnoise(x * V(160, 26, 160), 150))[:, None]; col[k] = base; wcol[k] = mixv(base, lin(120, 30, 20), .4 * ss(.6, .0, ld)); rough[k] = .32; ao[k] = .5 + .5 * ss(0, .5, ld); ht[k] = hw[k] = .0007 * g * vnoise(x * V(220, 24, 220), 151)
    k = np.where(mouth)[0]; x = p0[k]; z = (x[:, 2] - hd[2]) / g; bump = cells(x, .008 * g, 15); base = mixv(np.tile(lin(92, 40, 42), (len(k), 1)), lin(118, 66, 64), ss(.1, .6, vnoise(x * 24, 152) * .5 + .4)); gu = np.char.startswith(name[k], 'gum'); lipf = gu * ss(-.15, .35, n0[k][:, 2] + .5 * np.abs(n0[k][:, 0]) * (np.abs(x[:, 0]) > .05 * g) + np.where(name[k] == 'gum_upper', .9, -.9) * n0[k][:, 1]); base = mixv(base, lin(58, 47, 46), .92 * lipf); base *= (.35 + .65 * ss(.05, .30, z))[:, None]; col[k] = base; wcol[k] = base * V(.95, .7, .7); rough[k] = .30; ao[k] = .30 + .70 * ss(.08, .33, z); ht[k] = hw[k] = .0011 * g * ss(0, .4, bump[1] - bump[0]); chg[k] = LAVA[1] * .5 * ss(.30, .10, z)[:, None]; time_[k] = .8
    k = np.where(eye)[0]
    if len(k):
        x = p0[k]; s_ = np.where(x[:, 0] > 0, 1, -1); ec = np.where(s_[:, None] > 0, J['eye_L'], J['eye_R']); r_ = ape.EYE(a)[1] * g; dv = (x - ec) / r_; fwd = unitv(np.stack([s_ * .16, np.full(len(k), -.02), np.ones(len(k))], 1)); rr = np.linalg.norm(dv - (dv * fwd).sum(1, keepdims=True) * fwd, axis=1) + 2 * ((dv * fwd).sum(1) < 0); th = np.arctan2(dv[:, 1], dv[:, 0]); iris = L(.72, .66); pu = L(.32, .28); fib = .7 + .3 * vnoise(np.stack([np.cos(th) * 9, np.sin(th) * 9, rr * 3], 1), 160); I_ = ss(iris + .04, iris - .02, rr); pp = ss(pu + .03, pu - .03, rr); base = mixv(np.tile(lin(38, 24, 21), (len(k), 1)), lin(176, 78, 12), I_); base = mixv(base, lin(110, 26, 4), I_ * ss(iris * .72, iris, rr)); base *= (fib * (1 - .96 * pp))[:, None]; col[k] = base; wcol[k] = base; rough[k] = .55 - .43 * I_; ao[k] = .9; em[k] = lin(255, 104, 10) * (I_ * (1 - pp) * fib * (L(.05, .30) + L(.40, 1.5) * ss(iris * .50, iris * .98, rr)))[:, None] + lin(255, 70, 8) * (L(.02, .16) * (rr < 1.2))[:, None]; wem[k] = em[k]; chg[k] = lin(255, 170, 60) * I_[:, None]; time_[k] = .15
    log('height and colour', round(time.time() - t0, 1))
    # ---- charge runs from the fists up the arms to the back, then chest and throat
    x = p0; m = x.copy(); m[:, 0] = np.abs(m[:, 0]); base_t = np.full(N, .72); base_t = np.where(seg(m, wr_, kn) < .22, .06, base_t); da = seg(m, el, wr_); ta = np.clip(((m - wr_) @ (el - wr_)) / ((el - wr_) @ (el - wr_)), 0, 1); base_t = np.where((da < .27) & (base_t > .1), .12 + .24 * ta, base_t); du = seg(m, el, sh); tu = np.clip(((m - el) @ (sh - el)) / ((sh - el) @ (sh - el)), 0, 1); base_t = np.where((du < .30) & (da >= .27) & (base_t > .1), .38 + .20 * tu, base_t); base_t = np.where(np.char.startswith(name, 'brk_cinder') | np.char.startswith(name, 'ridge'), .80, base_t); j_ = ~(mouth | eye); time_[j_] = np.clip(base_t[j_] + .04 * vnoise(x[j_] * 9, 170), .01, .97)
    # ---- normals: the sculpt's own, tilted by the slope of the height picture
    def img(z, bg=0): A = np.full((R, R) + z.shape[1:], bg, np.float32); A[I] = z; return A
    near = distance_transform_edt(~ok, return_distances=False, return_indices=True); grow_ = lambda A: A[near[0], near[1]]
    base_ts = np.stack([(n1 * tt).sum(1), (n1 * bb).sum(1), (n1 * n0).sum(1)], 1)
    def normal(h): H = grow_(img(h)); hx = (np.roll(H, -1, 1) - np.roll(H, 1, 1))[I] / (2 * su); hy = (np.roll(H, -1, 0) - np.roll(H, 1, 0))[I] / (2 * sv); q = unitv(np.stack([base_ts[:, 0] - np.clip(hx, -1.4, 1.4), base_ts[:, 1] - np.clip(hy, -1.4, 1.4), np.maximum(base_ts[:, 2], .15)], 1)); A = np.zeros((R, R, 3), np.float32); A[..., 2] = 1; A[I] = q; return grow_(A)
    NM, NW = normal(ht), normal(hw); out = {'basecolor': grow_(img(col)), 'emissive': grow_(img(em)), 'orm': grow_(img(np.stack([ao, rough, met], 1))), 'wounded_basecolor': grow_(img(wcol)), 'wounded_emissive': grow_(img(wem)), 'wounded_orm': grow_(img(np.stack([ao, np.where(skin, rough * .8, rough), met], 1))), 'charge_emissive': grow_(img(chg)), 'order': grow_(img(np.stack([order, time_, mark], 1)))}
    # ---- the hair strip on top
    H0 = R - int(round(R * FUR_V)); C, A, NX = strands(R, R - H0); hc = lin(88, 82, 79) * C[..., None]; tipc = np.linspace(0, 1, R - H0)[:, None, None]; hc = hc * (L(.72, .55) + L(.45, .75) * tipc) + lin(176, 170, 165) * (L(.22, .42) * tipc ** 3 * C[..., None]); q = np.stack([NX, np.zeros_like(NX) + .15, np.sqrt(np.clip(1 - NX ** 2, .1, 1))], -1); q /= np.linalg.norm(q, axis=-1, keepdims=True)
    out['basecolor'] *= np.where(grow_(img(1.0 * (teeth | mouth | eye))) > .5, 1, LIFT)[..., None]; hc = hc * LIFT; alpha = np.ones((R, R), np.float32); alpha[H0:] = A
    for K_ in ('basecolor', 'wounded_basecolor'): out[K_][H0:] = hc * (1 if K_ == 'basecolor' else .8)
    for K_ in ('emissive', 'wounded_emissive', 'charge_emissive'): out[K_][H0:] = 0
    for K_ in ('orm', 'wounded_orm'): out[K_][H0:] = np.stack([np.broadcast_to(.45 + .55 * tipc[..., 0], C.shape), .68 + .15 * C, 0 * C], -1)
    out['order'][H0:] = (.5, .5, 0); NM[H0:] = q; NW[H0:] = q; log('maps', round(time.time() - t0, 1), 'filled', round(ok[:H0].mean(), 3)); return out, NM, NW, alpha
def save(out, NM, NW, alpha, d, stem, q=88):
    os.makedirs(d, exist_ok=True); up = lambda x: np.clip(x * 255 + .5, 0, 255).astype(np.uint8)[::-1]; F = {}
    for k, z in out.items():
        im = up(SR(z)) if k in ('basecolor', 'emissive', 'wounded_basecolor', 'wounded_emissive', 'charge_emissive') else up(z)
        if 'basecolor' in k: im = np.concatenate([im, up(alpha)[..., None]], -1)
        F[k] = im
    F['normal'] = up(NM * .5 + .5); F['wounded_normal'] = up(NW * .5 + .5)
    for k, im in F.items(): Image.fromarray(im).save(f'{d}/{stem}_{k}.png', compress_level=1)
    return F
def bands(M, R, n=4):
    """base colour and normal at a size that has to be painted in bands"""
    C = np.zeros((R, R, 3), np.float32); N = np.zeros((R, R, 3), np.float32)
    for j in range(n):
        a, b = R * j // n, R * (j + 1) // n; out, NM, _, al = paint(M, R, lambda *k: None, (a, b)); C[a:b] = out['basecolor'][a:b]; N[a:b] = NM[a:b]; print('band', j, flush=True)
    return C, N, al
if __name__ == '__main__':
    M = pickle.load(open(sys.argv[1], 'rb')); R = int(sys.argv[3]); r = paint(M, R); save(*r, sys.argv[2], 'gormaul_f%d' % M['form']); pickle.dump(M, open(sys.argv[2] + '/m%d.pkl' % M['form'], 'wb'))
