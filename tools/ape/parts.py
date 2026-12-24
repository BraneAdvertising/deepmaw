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
    lab = cKDTree(pick).query(v)[1]; cen = [np.where(lab == j)[0] for j in range(len(pick))]; score = np.array([(n[c].mean(0) @ up + .35 * w[k][c].mean() + .25 * rng.random()) if len(c) > 5 else -9 for c in cen]); horn = {int(j): (.86, .70, .58, .48, .40)[min(4, k)] for k, j in enumerate(np.argsort(-score)[:spikes])}
    for j, c in enumerate(cen):
        if len(c) < 12: continue
        if name in ('vent', 'cap') and P.a > .5 and np.linalg.norm(v[c].mean(0) - P.J['neck_1']) < .46: continue      # no loose shards beside the neck
        near = 1.0 if name in ('ulna', 'fist') else float(.42 + .58 * ss(.34, .80, np.linalg.norm(v[c].mean(0) - P.J['neck_1'])))
        m = v[c].mean(0); nn = unit(n[c].mean(0)); q = v[c]; gap = .93 - .05 * rng.random(); base = m + (q - m) * gap; edge = ss(.5, .8, w[k][c].mean()); hh = high * (.55 + .75 * rng.random()) * (.45 + .55 * edge); far = np.linalg.norm(q - m, axis=1); s0 = far.max()
        X = frame(nn); d = (q - m) @ X.T; ang = np.arctan2(d[:, 1], d[:, 0]); rim = []
        nr = rng.integers(5, 8)
        for t in np.linspace(-np.pi, np.pi, nr, endpoint=False) + rng.random() * .6:
            a = np.where(np.abs((ang - t + np.pi) % (2 * np.pi) - np.pi) < np.pi / nr)[0]
            if len(a): rim.append(a[np.argmax(far[a])])
        if len(rim) < 4: continue
        rm = base[rim]; pts = [rm - nn * size * (.10 if name == 'fist' else .30), rm + nn * hh * (.35 + .35 * rng.random((len(rim), 1)))]; tilt = unit(rng.normal(size=3)); top = m + (rm - m) * (.50 + .28 * rng.random((len(rim), 1))); ut = unit(up - nn * (up @ nn)); low = -((rm - m) @ ut) / s0; lean = 1 + .75 * jag * low + .30 * jag * ((top - m) @ tilt / s0)      # the lower edge stands off and reaches over the next slab
        pts[1] = rm + (rm - m) * (.26 * np.maximum(0, low))[:, None] + nn * hh * (lean * (.55 + .25 * rng.random(len(rim))))[:, None]; pts.append(top + (rm - m) * (.10 * np.maximum(0, low))[:, None] + nn * hh * np.maximum(.25, lean * 1.05)[:, None])
        if j in horn:      # a broken tusk of rock: rings that step in like layers, bent back, the point knocked off at a slant
            dr = unit(nn * .8 + up + rng.normal(size=3) * .14); ln = size * (.62 + .22 * rng.random()) * horn[j] * (.65 + .35 * edge) * near; bend = unit(up - nn * .4) * ln * .20; ax = m + nn * hh * .4; sides = 7; X = frame(dr); r0 = np.median(np.linalg.norm(rm - m, axis=1)) * .92; ang = np.linspace(0, 2 * np.pi, sides, endpoint=False) + rng.random(); ob = .80 + .40 * rng.random(sides); vv = []; lv = [(-.30, 1.02), (.10, 1.0), (.16, .86), (.40, .74), (.45, .60), (.70, .43), (.75, .33), (.97, .17)]
            for t, q in lv:
                jit = ob * (1 + .16 * rng.normal(size=sides)); cc_ = ax + dr * ln * t + bend * max(t, 0) ** 2 * 1.4; vv.append(cc_ + ((X[0] * np.cos(ang)[:, None] + X[1] * np.sin(ang)[:, None]) * (r0 * q * jit)[:, None]) + dr * (ln * .035 * rng.normal(size=sides))[:, None])
            sl = unit(rng.normal(size=3)); vv[-1] += dr * (ln * .10 * np.clip((vv[-1] - vv[-1].mean(0)) @ sl / (r0 * .17), -1, 1))[:, None]; n_ = len(lv); vv.append((vv[-1].mean(0) + dr * ln * .02)[None]); vv = np.concatenate(vv); ff = [(a_ * sides + b_, a_ * sides + (b_ + 1) % sides, (a_ + 1) * sides + (b_ + 1) % sides) for a_ in range(n_ - 1) for b_ in range(sides)] + [(a_ * sides + b_, (a_ + 1) * sides + (b_ + 1) % sides, (a_ + 1) * sides + b_) for a_ in range(n_ - 1) for b_ in range(sides)] + [((n_ - 1) * sides + b_, (n_ - 1) * sides + (b_ + 1) % sides, n_ * sides) for b_ in range(sides)]; ff = np.array(ff); c_ = np.cross(vv[ff[:, 1]] - vv[ff[:, 0]], vv[ff[:, 2]] - vv[ff[:, 0]]); mid = vv[ff].mean(1); away = mid - (ax + dr * ((mid - ax) @ dr)[:, None]); away[-sides:] = dr
            if ((c_ * away).sum(1) < 0).mean() > .5: ff = ff[:, ::-1]
            out.append(dict(name=name, bone=bone, v=vv, f=ff, horn=True, c=m, n=nn)); continue
        ut = unit(up - nn * (up @ nn)); side_ = np.cross(nn, ut); hh = hh * (.55 + .45 * near); layers = [(rm, hh, 1.0, pts)]
        if len(c) > 40 and near > .72 and rng.random() < .75:      # a second sheet split off the first, set down the slope and askew
            sh_ = -ut * s0 * (.16 + .14 * rng.random()) + side_ * s0 * .22 * rng.normal(); r2 = m + (rm - m) * (.60 + .14 * rng.random((len(rm), 1))) + sh_; tl = unit(-ut * .9 + side_ * rng.normal() * .5); q_ = 1 + .85 * ((r2 - m) @ tl) / s0; layers.append((r2, hh, .7, [r2 + nn * hh * .55, r2 + (r2 - r2.mean(0)) * .06 + nn * (hh * 1.25 * np.maximum(.5, q_))[:, None], r2.mean(0) + (r2 - r2.mean(0)) * (.62 + .2 * rng.random((len(r2), 1))) + nn * (hh * 1.55 * np.maximum(.5, q_))[:, None]]))
        for _, _, _, pt in layers:
            try: h = ConvexHull(np.concatenate(pt))
            except Exception: continue
            fv = h.points; ff = h.simplices.copy(); nrm = np.cross(fv[ff[:, 1]] - fv[ff[:, 0]], fv[ff[:, 2]] - fv[ff[:, 0]]); fl = (nrm * h.equations[:, :3]).sum(1) < 0; ff[fl] = ff[fl][:, ::-1]; use = np.unique(ff); mp = np.zeros(len(fv), int); mp[use] = np.arange(len(use)); out.append(dict(name=name, bone=bone, v=fv[use], f=mp[ff], horn=False, c=m, n=nn))
    return out

def rocks(P, seed=5):
    """slabs per region; each entry one stone: name (which cluster), bone, v, f"""
    J, a, v = P.J, P.a, P.v; rng = np.random.default_rng(seed); R = []; body = P.part == 0; hd = J['head']
    for s, S in ((1, 'L'), (-1, 'R')):
        sh, el, wr = J['upperarm_' + S], J['forearm_' + S], J['hand_' + S]; ak = ape.THICK(a); r = L_(ak, .13, .235)
        d = np.linalg.norm((v - sh - V(s * r * .2, r * .25, -r * .1)) / V(r * 1.34, r * 1.45, r * 1.34), axis=1); w = body * ss(1.10, .90, d) * ss(-.10, .22, P.n @ unit(V(s * .62, .80, -.12))); R += grow(P, w, L_(a, .185, .300), L_(a, .036, .066), rng, unit(V(s * .35, 1, -.55)), int(L_(a, 4, 5)), 'cap', 'x_chg_cap_' + S, s)
        t, q = along(v, el, wr); w = body * ss(L_(a, .10, .04), L_(a, .22, .16), t) * ss(.86, .72, t) * (q < L_(ak, .18, .34)) * ss(-.48, -.12, P.n @ unit(V(s * .85, .1, .10))); R += grow(P, w, L_(a, .170, .285), L_(a, .034, .062), rng, unit(unit(el - wr) * 1.1 + V(s * .75, 0, -.25)), int(L_(a, 4, 5)), 'ulna', 'x_chg_ulna_' + S, s)
        # the back: two columns from the hump down beside the spine
        c = J['chest']; x = v[:, 0] * s; y0 = L_(a, 1.22, 1.12); w = body * ss(.012, .035, x) * ss(L_(a, .16, .36), L_(a, .11, .25), x) * ss(-.05, .35, P.n @ unit(V(0, .55, -.85))) * ss(y0 - .08, y0 + .04, v[:, 1]) * ss(hd[2] - .10, hd[2] - .30, v[:, 2]); R += grow(P, w, L_(a, .135, .205), L_(a, .038, .080), rng, unit(V(s * .18, 1, -.65)), int(L_(a, 5, 9)), 'vent', 'x_chg_vent_' + S, s)
        # small thorns on the ridge of the brow
        for x, y, z, l in ((.108, .214, .296, .022), (.130, .208, .270, .034), (.150, .192, .236, .028), (.132, .228, .246, .018)):
            g = ape.HEAD(a); at = P.tree.query(hd + V(s * x, y, z) * g)[1]; m, nn = P.v[at], P.n[at]; X = frame(nn); l = l * g * (.85 + .3 * rng.random()); dr = unit(nn * .8 + V(s * .25, .75, .1)); c = [m + (X[0] * np.cos(t) + X[1] * np.sin(t)) * l * .21 * q + nn * l * u + (dr - nn) * l * u * u for u, q in ((-.2, 1.25), (.12, 1.0), (.6, .52), (1.0, .10)) for t in np.linspace(0, 2 * np.pi, 6, endpoint=False)]; h = ConvexHull(np.array(c)); fv, ff = h.points, h.simplices.copy(); nrm = np.cross(fv[ff[:, 1]] - fv[ff[:, 0]], fv[ff[:, 2]] - fv[ff[:, 0]]); fl = (nrm * h.equations[:, :3]).sum(1) < 0; ff[fl] = ff[fl][:, ::-1]; use = np.unique(ff); mp = np.zeros(len(fv), int); mp[use] = np.arange(len(use)); R.append(dict(name='brow', bone='head', v=fv[use], f=mp[ff], horn=True, c=m, n=nn))
        # knuckles: a crust over the back of the hand
        kn = J['claws_' + S]; t, q = along(v, wr, kn); w = body * ss(.30, .45, t) * ss(.98, .84, t) * (q < L_(ak, .14, .21)) * ss(.25, .6, P.n @ unit(V(s * .15, .35, .9))); R += grow(P, w, L_(a, .070, .110), L_(a, .014, .026), rng, unit(V(0, 1, .4)), 0, 'fist', 'x_chg_fist_' + S, s)
    return R

def furry(P):
    """0 .. 1: how much hair stands at each point: head, nape, back, flanks, thighs, forearms; bare chest, belly, face, hands, feet, soles"""
    J, a, v, n = P.J, P.a, P.v, P.n; x = np.abs(v[:, 0]); hd = J['head']; g = ape.HEAD(a); h = P.part == 1; w = np.zeros(len(v)); q = (v - hd) / g
    face = ss(.03, .10, q[:, 2] + .10 * ss(.10, .30, q[:, 1]) * -1 - .55 * np.maximum(0, .02 - 0)) * ss(.236, .172, q[:, 1] + .045 * vnoise(v * 26, 404)) * ss(-.200, -.165, q[:, 1]) * ss(.018, -.022, np.abs(q[:, 0]) - np.interp(q[:, 1], [-.20, -.10, -.02, .06, .14, .22], [.072, .134, .152, .166, .184, .180]))      # the mask of eyes, nose and mouth
    ear = np.linalg.norm((np.stack([np.abs(q[:, 0]), q[:, 1], q[:, 2]], 1) - V(L_(a, .215, .185), .10, L_(a, -.045, -.010))) / V(L_(a, .085, .075), L_(a, .125, .095), L_(a, .105, .085)), axis=1); face = np.maximum(face, ss(1.15, .9, ear) * (np.abs(q[:, 0]) > L_(a, .160, .150)))
    w[h] = (1 - face)[h]; b = P.part == 0; front = ss(-.25, .35, n[:, 2] + .25 * n[:, 1] * 0); trunk = ss(.52, .40, x / L_(a, .62, 1)) ; w[b] = 1; w[b] *= (1 - .97 * front * ss(L_(a, .30, .48), L_(a, .20, .36), x) * ss(-.20, .10, v[:, 1] - J['hips'][1] + .10 * vnoise(v * 9, 401)) * ss(-.35, -.10, v[:, 2]))[b]
    el, wr, sh = J['forearm_L'], J['hand_L'], J['upperarm_L']; m = np.stack([x, v[:, 1], v[:, 2]], 1); t, d = along(m, sh, el); w *= 1 - (.50 + .22 * vnoise(v * 11, 405)) * b * (d < L_(ape.THICK(a), .14, .25)) * ss(.05, .28, t) * ss(1.02, .74, t + .16 * vnoise(v * 12, 402)); t, d = along(m, el, wr); arm = (d < L_(ape.THICK(a), .18, .34)) & b; w *= np.where(arm & (t > .80), 1 - ss(.86, 1.02, t), 1)
    w *= np.where(b & (v[:, 1] < J['foot_L'][1] + .06), ss(.05, .16, v[:, 1]), 1); w *= np.where(b & (m[:, 2] > J['hand_L'][2] - .1) & (v[:, 1] < J['hand_L'][1]), 0, 1); w *= 1 - b * (x < L_(ape.THICK(a), .24, .37)) * (v[:, 2] > J['spine_2'][2] + .20) * ss(-.16, .12, v[:, 1] - J['hips'][1] + .10 * vnoise(v * 9, 401)) * (v[:, 1] < J['chest'][1] + .14); ak = ape.THICK(a); c = J['chest']; hp = J['hips']; torso = b * (v[:, 1] > hp[1] + .06) * (m[:, 1] > el[1] - .3) * (along(m, el, wr)[1] > L_(ak, .17, .32)); spine = ss(L_(ak, .20, .34), L_(ak, .10, .20), x) * ss(-.15, -.55, n[:, 2]) + .9 * ss(.24, -.06, v[:, 1] - hp[1] - .06 + .10 * vnoise(v * 9, 401)) + 1.0 * ss(.12, .0, np.linalg.norm((v - J['neck_1'] - V(0, .02, -.14)) / V(1.35, 1, 1.25), axis=1) - L_(ak, .30, .60)); w = np.where(torso, w * np.clip(spine, 0, 1), w); nk = J['neck_1'] * .6 + J['neck_2'] * .4; w = np.maximum(w, b * ss(L_(ak, .36, .66), L_(ak, .26, .50), np.linalg.norm((v - nk - V(0, .02, -.06)) / V(1.15, 1, 1), axis=1) + .05 * vnoise(v * 9, 403)) * ss(1.08, .70, n[:, 2]) * ss(c[1] - .05, c[1] + .12, v[:, 1])); w[P.part == 2] = 1; w *= 1 - (np.abs(q[:, 0]) < .122) * (q[:, 1] < .0) * (q[:, 1] > -.15) * (q[:, 2] > .03) * h; return w * P.free

def fur(P, count=None, seed=9, seg=3, stones=()):
    """wet clumps: each a folded, tapered blade that leaves the skin, bends with the lie of the coat and with its own weight"""
    J, a, v, n = P.J, P.a, P.v, P.n; rng = np.random.default_rng(seed); w = furry(P); hd = J['head']
    if len(stones): q = np.concatenate([s['v'] for s in stones]); d = cKDTree(q).query(v, distance_upper_bound=.09)[0]; c = np.concatenate([[s['c']] for s in stones]); rad = np.array([np.linalg.norm(s['v'] - s['c'], axis=1).mean() for s in stones]); dd, k = cKDTree(c).query(v); w = w * ss(rad[k] * .55, rad[k] * .95, dd)
    count = count or int(L_(a, 6500, 9500)); ar = np.linalg.norm(np.cross(v[P.f[:, 1]] - v[P.f[:, 0]], v[P.f[:, 2]] - v[P.f[:, 0]]), axis=1); pf = ar * w[P.f].min(1) * (w[P.f].min(1) > .42) * (1 + 1.3 * (P.part[P.f[:, 0]] == 1)); i = rng.choice(len(P.f), count, p=pf / pf.sum()); b = rng.random((count, 2)); b[b.sum(1) > 1] = 1 - b[b.sum(1) > 1]; F3 = P.f[i]; p = v[F3[:, 0]] + (v[F3[:, 1]] - v[F3[:, 0]]) * b[:, :1] + (v[F3[:, 2]] - v[F3[:, 0]]) * b[:, 1:]; N = n[F3[:, 0]]; W = w[F3].mean(1); isH = P.part[F3[:, 0]] == 1
    sgn = np.sign(p[:, 0])[:, None]; flow = np.tile(V(0, -1, -.35), (count, 1)); flow[isH] = V(0, -.25, -1); flow[isH & (p[:, 1] > hd[1] + .20)] = V(0, .45, -1); m = p * np.concatenate([sgn, np.ones((count, 2))], 1)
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
    q = fur(P, count, seed, max(seg, 2), stones); n = count; r = q['v'].reshape(-1, n, 3); root = q['root']; N = P.n[P.tree.query(root)[1]]; mid1 = (r[3] + r[5]) / 2; T = mid1 - (r[0] + r[2]) / 2; T = unit_(T - (T * N).sum(1, keepdims=True) * N); rng = np.random.default_rng(seed + 1); a = P.a; J = P.J; hd = J['head']; m = root * V(1, 1, 1); m[:, 0] = np.abs(m[:, 0]); g = ape.HEAD(a); qh = (root - hd) / g
    ish = (qh[:, 1] > -.30) & (qh[:, 2] > -.12) & (np.abs(qh[:, 0]) < .32); t, d = along(m, J['forearm_L'], J['hand_L']); fore = (d < L_(ape.THICK(a), .19, .34)) & (t > .05); t, d = along(m, J['thigh_L'], J['shin_L']); leg = (m[:, 1] < J['hips'][1]) & ~fore; back = ~ish & (N[:, 2] < 0) & (root[:, 1] > J['hips'][1] - .1); tail = np.zeros(n, bool)
    if '_tail' in J: tail = np.min([along(root, A, B)[1] for A, B in zip(J['_tail'][1:-1], J['_tail'][2:])], 0) < .09
    reg = np.where(ish, L_(a, .50, .36) + .26 * (qh[:, 1] < -.06) + .12 * (qh[:, 1] > .24), np.where(fore, .62, np.where(leg, .80, np.where(back, .85, .55)))); reg = np.where(tail, .5, reg); base = L_(a, .105, .150); ln = base * reg * (.32 + 1.15 * rng.random(n) ** 1.25); hw = base * np.where(ish | tail, .55, .80) * (.165 + .10 * rng.random(n)) * L_(a, .46, .52) * (1 + .35 * (rng.random(n) < .2)); lift = .10 + .20 * rng.random(n) ** 2; lift[ish] *= L_(a, 1.0, .55); crest = ish & (qh[:, 1] > .20) & (np.abs(qh[:, 0]) < .09); lift[crest] = .30 + .30 * rng.random(crest.sum())
    side = np.cross(N, T); T = unit_(T + side * (rng.normal(size=n) * .20)[:, None]); B = np.cross(N, T); B = unit_(B + N * ((rng.random(n) - .5) * .5)[:, None]); var = rng.integers(0, nvar, n); flip = rng.random(n) < .5; v, uv, nn = [], [], []
    for k in range(seg + 1):
        u = k / seg; c = root - N * .008 + T * (ln * u)[:, None] + N * (ln * lift * u + .012 * np.sin(np.pi * u))[:, None] + V(0, -1, 0) * (ln * .16 * u * u)[:, None]; near = P.tree.query(c)[1]; dep = ((c - P.v[near]) * P.n[near]).sum(1); c = c + P.n[near] * np.maximum(0, (.006 + .012 * u) * (k > 0) - dep)[:, None] * (np.abs(dep) < .10)[:, None]; w = hw * (.9, 1.05, .50)[min(2, round(2 * u))]; Nk = unit_(N * .6 + P.n[near] * .4)
        for s in (-1, 1): v.append(c + B * (s * w)[:, None]); uv.append(np.stack([(var + np.where(flip, .5 - s * .47, .5 + s * .47)) / nvar, np.full(n, u)], 1)); nn.append(unit_(Nk + T * .15))
    v, uv, nn = (np.stack(x, 1) for x in (v, uv, nn)); o = np.arange(n)[:, None] * (2 * seg + 2); f = np.concatenate([np.stack([o[:, 0] + 2 * k + j for j in t], 1) for k in range(seg) for t in ((0, 1, 3), (0, 3, 2))]); v3 = v.reshape(-1, 3); c = np.cross(v3[f[:, 1]] - v3[f[:, 0]], v3[f[:, 2]] - v3[f[:, 0]]); fl = (c * N[f[:, 0] // (2 * seg + 2)]).sum(1) < 0; f[fl] = f[fl][:, ::-1]
    return dict(v=v3, f=f, vuv=uv.reshape(-1, 2), n=nn.reshape(-1, 3), root=np.repeat(root, 2 * seg + 2, 0), per=2 * seg + 2)
unit_ = lambda x: x / (np.linalg.norm(x, axis=1, keepdims=True) + 1e-12)
