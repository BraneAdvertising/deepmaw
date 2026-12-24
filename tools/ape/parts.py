"""What grows on the skin: basalt slabs and wet fur. Both read the sculpted surface (Skin) and region functions given in terms of the joints."""
import numpy as np
from scipy.spatial import cKDTree, ConvexHull
from sdf import *
import ape
V = lambda *p: np.array(p, float); L_ = lambda a, x, y: float(x + (y - x) * a)
ss = lambda a, b, x: (lambda t: t * t * (3 - 2 * t))(np.clip((x - a) / (b - a), 0, 1))

class Skin:
    def __init__(s, meshes, J, a):
        s.J, s.a = J, a; s.v = np.concatenate([m[0] for m in meshes]); o = np.cumsum([0] + [len(m[0]) for m in meshes]); s.f = np.concatenate([m[1] + o[i] for i, m in enumerate(meshes)]); s.part = np.concatenate([np.full(len(m[0]), i) for i, m in enumerate(meshes)])
        n = np.cross(s.v[s.f[:, 1]] - s.v[s.f[:, 0]], s.v[s.f[:, 2]] - s.v[s.f[:, 0]]); s.n = np.zeros_like(s.v)
        for i in range(3): np.add.at(s.n, s.f[:, i], n)
        s.n /= np.linalg.norm(s.n, axis=1, keepdims=True) + 1e-12; s.tree = cKDTree(s.v)
        # what lies inside another part (the neck in the head and so on) carries nothing
        s.free = np.ones(len(s.v), bool)
        t = [cKDTree(m[0]) for m in meshes]
        for i in range(len(meshes)):
            for j in range(len(meshes)):
                if i == j: continue
                k = np.where(s.part == i)[0]; d, q = t[j].query(s.v[k], distance_upper_bound=.25); ok = np.isfinite(d); w = o[j] + q[ok]; s.free[k[ok]] &= ((s.v[k[ok]] - s.v[w]) * s.n[w]).sum(1) > -.002
def along(p, a, b):
    d = b - a; t = ((p - a) @ d) / (d @ d); return t, np.linalg.norm(p - a - np.clip(t, 0, 1)[:, None] * d, axis=1)

def grow(P, w, size, high, rng, up, spikes, name, bone, side, jag=1.0):
    """basalt on the region w > .5 (one side of the body): cells of about `size`, each a slab that fills its cell but for the crack; spikes: how many cells grow into horns"""
    k = np.where((w > .5) & P.free & (P.v[:, 0] * side > .01))[0]; out = []
    if len(k) < 20: return out
    v, n = P.v[k], P.n[k]; order = rng.permutation(len(k)); seeds = []; pick = np.zeros((0, 3))
    for i in order:
        if len(pick) == 0 or np.min(np.linalg.norm(pick - v[i], axis=1)) > size * (.72 + .55 * rng.random()): seeds.append(i); pick = v[seeds]
    for _ in range(3): lab = cKDTree(pick).query(v)[1]; pick = np.stack([v[lab == j].mean(0) if np.any(lab == j) else pick[j] for j in range(len(pick))])
    lab = cKDTree(pick).query(v)[1]; cen = [np.where(lab == j)[0] for j in range(len(pick))]; score = np.array([(n[c].mean(0) @ up + .35 * w[k][c].mean() + .25 * rng.random()) if len(c) > 5 else -9 for c in cen]); horn = set(np.argsort(-score)[:spikes])
    for j, c in enumerate(cen):
        if len(c) < 12: continue
        m = v[c].mean(0); nn = unit(n[c].mean(0)); q = v[c]; gap = .93 - .05 * rng.random(); base = m + (q - m) * gap; edge = ss(.5, .8, w[k][c].mean()); hh = high * (.55 + .75 * rng.random()) * (.45 + .55 * edge); far = np.linalg.norm(q - m, axis=1); s0 = far.max()
        X = frame(nn); d = (q - m) @ X.T; ang = np.arctan2(d[:, 1], d[:, 0]); rim = []
        nr = rng.integers(5, 8)
        for t in np.linspace(-np.pi, np.pi, nr, endpoint=False) + rng.random() * .6:
            a = np.where(np.abs((ang - t + np.pi) % (2 * np.pi) - np.pi) < np.pi / nr)[0]
            if len(a): rim.append(a[np.argmax(far[a])])
        if len(rim) < 4: continue
        rm = base[rim]; pts = [rm - nn * size * .30, rm + nn * hh * (.35 + .35 * rng.random((len(rim), 1)))]; tilt = unit(rng.normal(size=3)); top = m + (rm - m) * (.50 + .28 * rng.random((len(rim), 1))); ut = unit(up - nn * (up @ nn)); low = -((rm - m) @ ut) / s0; lean = 1 + .75 * jag * low + .30 * jag * ((top - m) @ tilt / s0)      # the lower edge stands off and reaches over the next slab
        pts[1] = rm + (rm - m) * (.26 * np.maximum(0, low))[:, None] + nn * hh * (lean * (.55 + .25 * rng.random(len(rim))))[:, None]; pts.append(top + (rm - m) * (.10 * np.maximum(0, low))[:, None] + nn * hh * np.maximum(.25, lean * 1.05)[:, None])
        if j in horn:
            dr = unit(nn * .8 + up + rng.normal(size=3) * .08); ln = size * (.55 + .40 * rng.random()) * (.65 + .35 * edge); bend = unit(up - nn * .4) * ln * .16; ax = m + nn * hh * .5
            ring = lambda t, q: ax + (rm - m) * q + dr * ln * t + bend * t * t * 1.4; pts = [rm - nn * size * .30, rm + nn * hh * .45, ring(.18, .86), ring(.48, .56), ring(.78, .27), ring(.95, .10)]
        try: h = ConvexHull(np.concatenate(pts))
        except Exception: continue
        fv = h.points; ff = h.simplices.copy(); nrm = np.cross(fv[ff[:, 1]] - fv[ff[:, 0]], fv[ff[:, 2]] - fv[ff[:, 0]]); fl = (nrm * h.equations[:, :3]).sum(1) < 0; ff[fl] = ff[fl][:, ::-1]; use = np.unique(ff); mp = np.zeros(len(fv), int); mp[use] = np.arange(len(use)); out.append(dict(name=name, bone=bone, v=fv[use], f=mp[ff], horn=j in horn, c=m, n=nn))
    return out

def rocks(P, seed=5):
    """slabs per region; each entry one stone: name (which cluster), bone, v, f"""
    J, a, v = P.J, P.a, P.v; rng = np.random.default_rng(seed); R = []; body = P.part == 0; hd = J['head']
    for s, S in ((1, 'L'), (-1, 'R')):
        sh, el, wr = J['upperarm_' + S], J['forearm_' + S], J['hand_' + S]; ak = ape.THICK(a); r = L_(ak, .13, .235)
        d = np.linalg.norm((v - sh - V(s * r * .2, r * .25, -r * .1)) / V(r * 1.34, r * 1.45, r * 1.34), axis=1); w = body * ss(1.18, .92, d) * ss(-.45, .0, P.n @ unit(V(s * .72, .70, -.12))); R += grow(P, w, L_(a, .205, .315), L_(a, .046, .090), rng, unit(V(s * .35, 1, -.55)), int(L_(a, 3, 6)), 'cap', 'x_chg_cap_' + S, s)
        t, q = along(v, el, wr); w = body * ss(L_(a, .10, -.02), L_(a, .22, .10), t) * ss(1.0, .84, t) * (q < L_(ak, .18, .34)) * ss(-.55, -.10, P.n @ unit(V(s * .85, .1, -.35))); R += grow(P, w, L_(a, .160, .255), L_(a, .042, .082), rng, unit(V(s * .85, .55, -.55)), int(L_(a, 3, 6)), 'ulna', 'x_chg_ulna_' + S, s)
        # the back: two columns from the hump down beside the spine
        c = J['chest']; x = v[:, 0] * s; y0 = L_(a, 1.22, 1.12); w = body * ss(.012, .035, x) * ss(L_(a, .16, .36), L_(a, .11, .25), x) * ss(-.05, .35, P.n @ unit(V(0, .55, -.85))) * ss(y0 - .08, y0 + .04, v[:, 1]) * ss(hd[2] - .10, hd[2] - .30, v[:, 2]); R += grow(P, w, L_(a, .160, .250), L_(a, .038, .080), rng, unit(V(s * .18, 1, -.65)), int(L_(a, 3, 6)), 'vent', 'x_chg_vent_' + S, s)
        # small thorns on the ridge of the brow
        for x, y, z, l in ((.072, .238, .318, .030), (.100, .240, .300, .050), (.126, .228, .270, .038), (.150, .205, .232, .044), (.112, .262, .262, .024)):
            g = ape.HEAD(a); at = P.tree.query(hd + V(s * x, y, z) * g)[1]; m, nn = P.v[at], P.n[at]; X = frame(nn); l = l * g * (.85 + .3 * rng.random()); dr = unit(nn * .8 + V(s * .25, .75, .1)); c = [m + (X[0] * np.cos(t) + X[1] * np.sin(t)) * l * .21 * q + nn * l * u + (dr - nn) * l * u * u for u, q in ((-.2, 1.25), (.12, 1.0), (.6, .52), (1.0, .10)) for t in np.linspace(0, 2 * np.pi, 6, endpoint=False)]; h = ConvexHull(np.array(c)); fv, ff = h.points, h.simplices.copy(); nrm = np.cross(fv[ff[:, 1]] - fv[ff[:, 0]], fv[ff[:, 2]] - fv[ff[:, 0]]); fl = (nrm * h.equations[:, :3]).sum(1) < 0; ff[fl] = ff[fl][:, ::-1]; use = np.unique(ff); mp = np.zeros(len(fv), int); mp[use] = np.arange(len(use)); R.append(dict(name='brow', bone='head', v=fv[use], f=mp[ff], horn=True, c=m, n=nn))
        # knuckles: a crust over the back of the hand
        kn = J['claws_' + S]; t, q = along(v, wr, kn); w = body * ss(-.05, .12, t) * ss(.98, .80, t) * (q < L_(ak, .14, .21)) * ss(.05, .5, P.n @ unit(V(s * .15, .35, .9))); R += grow(P, w, L_(a, .055, .088), L_(a, .016, .030), rng, unit(V(0, 1, .4)), 0, 'fist', 'x_chg_fist_' + S, s)
    return R

def furry(P):
    """0 .. 1: how much hair stands at each point: head, nape, back, flanks, thighs, forearms; bare chest, belly, face, hands, feet, soles"""
    J, a, v, n = P.J, P.a, P.v, P.n; x = np.abs(v[:, 0]); hd = J['head']; g = ape.HEAD(a); h = P.part == 1; w = np.zeros(len(v)); q = (v - hd) / g
    face = ss(.03, .10, q[:, 2] + .10 * ss(.10, .30, q[:, 1]) * -1 - .55 * np.maximum(0, .02 - 0)) * ss(.262, .228, q[:, 1]) * ss(-.200, -.165, q[:, 1]) * ss(.018, -.022, np.abs(q[:, 0]) - np.interp(q[:, 1], [-.20, -.10, -.02, .06, .14, .22], [.060, .112, .122, .136, .168, .172]))      # the mask of eyes, nose and mouth
    ear = np.linalg.norm((np.stack([np.abs(q[:, 0]), q[:, 1], q[:, 2]], 1) - V(L_(a, .215, .185), .10, L_(a, -.045, -.010))) / V(L_(a, .085, .075), L_(a, .125, .100), L_(a, .105, .110)), axis=1); face = np.maximum(face, ss(1.15, .9, ear) * (np.abs(q[:, 0]) > L_(a, .160, .150)))
    w[h] = (1 - face)[h]; b = P.part == 0; front = ss(-.25, .35, n[:, 2] + .25 * n[:, 1] * 0); trunk = ss(.52, .40, x / L_(a, .62, 1)) ; w[b] = 1; w[b] *= (1 - .97 * front * ss(L_(a, .30, .48), L_(a, .20, .36), x) * (v[:, 1] > J['hips'][1] - .02) * ss(-.35, -.10, v[:, 2]))[b]
    el, wr, sh = J['forearm_L'], J['hand_L'], J['upperarm_L']; m = np.stack([x, v[:, 1], v[:, 2]], 1); t, d = along(m, sh, el); w *= 1 - .75 * ((d < L_(ape.THICK(a), .14, .25)) & (t > .15) & (t < .95) & b); t, d = along(m, el, wr); arm = (d < L_(ape.THICK(a), .18, .34)) & b; w *= np.where(arm & (t > .80), 1 - ss(.86, 1.02, t), 1)
    w *= np.where(b & (v[:, 1] < J['foot_L'][1] + .06), ss(.05, .16, v[:, 1]), 1); w *= np.where(b & (m[:, 2] > J['hand_L'][2] - .1) & (v[:, 1] < J['hand_L'][1]), 0, 1); w *= 1 - b * (x < L_(ape.THICK(a), .24, .37)) * (v[:, 2] > J['spine_2'][2] + .20) * (v[:, 1] > J['hips'][1]) * (v[:, 1] < J['chest'][1] + .14); w[P.part == 2] = 1; w *= 1 - (np.abs(q[:, 0]) < .122) * (q[:, 1] < .0) * (q[:, 1] > -.15) * (q[:, 2] > .03) * h; return w * P.free

def fur(P, count=None, seed=9, seg=3, stones=()):
    """wet clumps: each a folded, tapered blade that leaves the skin, bends with the lie of the coat and with its own weight"""
    J, a, v, n = P.J, P.a, P.v, P.n; rng = np.random.default_rng(seed); w = furry(P); hd = J['head']
    if len(stones): q = np.concatenate([s['v'] for s in stones]); d = cKDTree(q).query(v, distance_upper_bound=.09)[0]; c = np.concatenate([[s['c']] for s in stones]); rad = np.array([np.linalg.norm(s['v'] - s['c'], axis=1).mean() for s in stones]); dd, k = cKDTree(c).query(v); w = w * ss(rad[k] * .55, rad[k] * .95, dd)
    count = count or int(L_(a, 6500, 9500)); ar = np.linalg.norm(np.cross(v[P.f[:, 1]] - v[P.f[:, 0]], v[P.f[:, 2]] - v[P.f[:, 0]]), axis=1); pf = ar * w[P.f].min(1) * (w[P.f].min(1) > .42) * (1 + 1.3 * (P.part[P.f[:, 0]] == 1)); i = rng.choice(len(P.f), count, p=pf / pf.sum()); b = rng.random((count, 2)); b[b.sum(1) > 1] = 1 - b[b.sum(1) > 1]; F3 = P.f[i]; p = v[F3[:, 0]] + (v[F3[:, 1]] - v[F3[:, 0]]) * b[:, :1] + (v[F3[:, 2]] - v[F3[:, 0]]) * b[:, 1:]; N = n[F3[:, 0]]; W = w[F3].mean(1); isH = P.part[F3[:, 0]] == 1
    sgn = np.sign(p[:, 0])[:, None]; flow = np.tile(V(0, -1, -.35), (count, 1)); flow[isH] = V(0, -.25, -1); m = p * np.concatenate([sgn, np.ones((count, 2))], 1)
    for A, B in (('upperarm_L', 'forearm_L'), ('forearm_L', 'hand_L'), ('thigh_L', 'shin_L'), ('shin_L', 'foot_L')):
        t, d = along(m, J[A], J[B]); q = (d < L_(ape.THICK(a), .19, .34)) & (t > 0) & (t < 1.05) & ~isH; flow[q] = unit(J[B] - J[A]) * V(1, 1, 1) + V(0, -.35, -.1); flow[q, 0] *= sgn[q, 0]
    beard = isH & (p[:, 1] < hd[1] - .02); flow[beard] = V(0, -1, .05)
    if '_tail' in J:
        K = J['_tail']
        for A, B in zip(K[:-1], K[1:]): t, d = along(p, A, B); q = (P.part[F3[:, 0]] == 2) & (t > -.1) & (t < 1.1) & (d < .10); flow[q] = unit(B - A)
    flow += .22 * rng.normal(size=(count, 3)); T = flow - (flow * N).sum(1, keepdims=True) * N; T /= np.linalg.norm(T, axis=1, keepdims=True) + 1e-9; B = np.cross(N, T)
    ln = L_(a, .060, .075) * (.55 + .9 * rng.random(count)) * (.45 + .55 * W); crest = isH & (p[:, 1] > hd[1] + .22); ln[crest] *= 1.15; ln[isH & ~crest] *= .85; back = ~isH & (N[:, 2] < -.2) & (p[:, 1] > J['hips'][1] - .1); ln[back] *= 1.25; ln[~isH & (p[:, 1] < J['hips'][1])] *= 1.35; ln[P.part[F3[:, 0]] == 2] *= .55
    wd = ln * (.16 + .10 * rng.random(count)); lift = (.42 + .30 * rng.random(count)); vs, fs = [], []; tt = np.linspace(0, 1, seg + 1)
    for k, t in enumerate(tt):
        c = p + N * (ln * lift * t * (1 - .55 * t) - .004)[:, None] + T * (ln * (t * .92))[:, None] + V(0, -1, 0) * (ln * .22 * t * t)[:, None]; r = (wd * (1 - t) ** .75 * (1.0 if k else .9))[:, None]
        if k < seg: vs += [c - B * r, c + N * r * .55, c + B * r]
        else: vs += [c]
    n0 = np.arange(count)
    for k in range(seg):
        A = [n0 + count * (3 * k + j) for j in range(3)]
        if k < seg - 1: C = [n0 + count * (3 * k + 3 + j) for j in range(3)]; fs += [np.stack(q, 1) for q in ((A[0], C[1], A[1]), (A[0], C[0], C[1]), (A[1], C[2], A[2]), (A[1], C[1], C[2]))]
        else: tip = n0 + count * 3 * seg; fs += [np.stack((A[0], tip, A[1]), 1), np.stack((A[1], tip, A[2]), 1)]
    f = np.concatenate(fs); vv = np.concatenate(vs); q = np.cross(vv[f[:, 1]] - vv[f[:, 0]], vv[f[:, 2]] - vv[f[:, 0]]); s = (q * N[f[:, 0] % count]).sum(1).sum(); return dict(name='fur', v=vv, f=f if s > 0 else f[:, ::-1], root=p, clump=np.arange(len(vv)) % count, t=np.repeat(np.concatenate([np.repeat(tt[:-1], 3), [1.0]]), count))

def cards(P, stones, count, seed=9, seg=2, nvar=6):
    """locks of hair: narrow strips that lie on the skin along the coat's flow and leave it only at the tip; the hairs are cut out by the atlas (alpha). Short on head and chest, long on forearms, back and thighs"""
    q = fur(P, count, seed, seg, stones); n = count; r = q['v'].reshape(-1, n, 3); root = q['root']; N = P.n[P.tree.query(root)[1]]; mid1 = (r[3] + r[5]) / 2; T = mid1 - (r[0] + r[2]) / 2; T = unit_(T - (T * N).sum(1, keepdims=True) * N); rng = np.random.default_rng(seed + 1); a = P.a; J = P.J; hd = J['head']; m = root * V(1, 1, 1); m[:, 0] = np.abs(m[:, 0]); g = ape.HEAD(a); qh = (root - hd) / g
    ish = (qh[:, 1] > -.30) & (qh[:, 2] > -.12) & (np.abs(qh[:, 0]) < .32); t, d = along(m, J['forearm_L'], J['hand_L']); fore = (d < L_(ape.THICK(a), .19, .34)) & (t > .05); t, d = along(m, J['thigh_L'], J['shin_L']); leg = (m[:, 1] < J['hips'][1]) & ~fore; back = ~ish & (N[:, 2] < 0) & (root[:, 1] > J['hips'][1] - .1); tail = np.zeros(n, bool)
    if '_tail' in J: tail = np.min([along(root, A, B)[1] for A, B in zip(J['_tail'][1:-1], J['_tail'][2:])], 0) < .09
    reg = np.where(ish, .66 + .22 * (qh[:, 1] < -.05) + .22 * (qh[:, 1] > .24), np.where(fore, .92, np.where(leg, 1.15, np.where(back, 1.30, .85)))); reg = np.where(tail, .5, reg); base = L_(a, .125, .175); ln = base * reg * (.50 + .85 * rng.random(n)); hw = base * np.where(ish | tail, .55, .80) * (.24 + .15 * rng.random(n)); lift = .10 + .20 * rng.random(n) ** 2; lift[ish & (qh[:, 1] > .22)] += .12
    side = np.cross(N, T); T = unit_(T + side * (rng.normal(size=n) * .20)[:, None]); B = np.cross(N, T); B = unit_(B + N * ((rng.random(n) - .5) * .5)[:, None]); var = rng.integers(0, nvar, n); flip = rng.random(n) < .5; v, uv, nn = [], [], []
    for k in range(seg + 1):
        u = k / seg; c = root - N * .008 + T * (ln * u)[:, None] + N * (ln * lift * u + .012 * np.sin(np.pi * u))[:, None] + V(0, -1, 0) * (ln * .16 * u * u)[:, None]; near = P.tree.query(c)[1]; dep = ((c - P.v[near]) * P.n[near]).sum(1); c = c + P.n[near] * np.maximum(0, (.006 + .012 * u) * (k > 0) - dep)[:, None] * (np.abs(dep) < .10)[:, None]; w = hw * (1, 1.05, .9)[min(2, round(2 * u))]; Nk = unit_(N * .6 + P.n[near] * .4)
        for s in (-1, 1): v.append(c + B * (s * w)[:, None]); uv.append(np.stack([(var + np.where(flip, .5 - s * .47, .5 + s * .47)) / nvar, np.full(n, u)], 1)); nn.append(unit_(Nk + T * .15))
    v, uv, nn = (np.stack(x, 1) for x in (v, uv, nn)); o = np.arange(n)[:, None] * (2 * seg + 2); f = np.concatenate([np.stack([o[:, 0] + 2 * k + j for j in t], 1) for k in range(seg) for t in ((0, 1, 3), (0, 3, 2))]); v3 = v.reshape(-1, 3); c = np.cross(v3[f[:, 1]] - v3[f[:, 0]], v3[f[:, 2]] - v3[f[:, 0]]); fl = (c * N[f[:, 0] // (2 * seg + 2)]).sum(1) < 0; f[fl] = f[fl][:, ::-1]
    return dict(v=v3, f=f, vuv=uv.reshape(-1, 2), n=nn.reshape(-1, 3), root=np.repeat(root, 2 * seg + 2, 0), per=2 * seg + 2)
unit_ = lambda x: x / (np.linalg.norm(x, axis=1, keepdims=True) + 1e-12)
