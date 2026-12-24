"""Bones, skin weights and face shapes. The bones carry the names and parents of the pack; only their places are new."""
import numpy as np, ape
from sdf import *
from scipy.spatial import cKDTree
V = lambda *p: np.array(p, float)
ss = lambda a, b, x: (lambda t: t * t * (3 - 2 * t))(np.clip((x - a) / (b - a), 0, 1))
PARENT = dict(root=None, hips='root', spine_1='hips', spine_2='spine_1', chest='spine_2', neck_1='chest', neck_2='neck_1', head='neck_2', jaw='head', eye_L='head', eye_R='head', tongue_1='jaw', tongue_2='tongue_1', tongue_3='tongue_2', tongue_4='tongue_3')
for s in 'LR': PARENT.update({'thigh_' + s: 'hips', 'shin_' + s: 'thigh_' + s, 'foot_' + s: 'shin_' + s, 'toe_' + s: 'foot_' + s, 'upperarm_' + s: 'chest', 'forearm_' + s: 'upperarm_' + s, 'hand_' + s: 'forearm_' + s, 'claws_' + s: 'hand_' + s})
for s in 'LR': PARENT.update({'x_chg_fist_' + s: 'hand_' + s, 'x_chg_ulna_' + s: 'forearm_' + s, 'x_chg_cap_' + s: 'chest', 'x_chg_vent_' + s: 'chest'})
def digits(J, a):
    """three finger chains per hand: where they leave the palm and their first joint (left side), after ape.hand"""
    L = lambda x, y: float(x + (y - x) * ape.THICK(a)); g = L(.74, 1.24); kn = J['claws_L']; k = lambda i: kn + V((-.138 + .096 * i) * g, .055 * g, .035 * g); return dict(x_thumb=(J['hand_L'] + V(-.085 * g, -.06 * g, .05 * g), kn + V(-.235 * g, .03 * g, .05 * g)), x_finger_1=((k(0) + k(1)) / 2, (k(0) + k(1)) / 2 + V(-.01 * g, -.10 * g, .10)), x_finger_2=((k(2) + k(3)) / 2, (k(2) + k(3)) / 2 + V(.01 * g, -.10 * g, .09)))
def bones(J):
    P = dict(PARENT); Q = {k: np.asarray(J[k], float) for k in P}; a = J['_a']
    for n, (p, e) in digits(J, a).items():
        for s, m in (('L', 1), ('R', -1)): P[f'{n}_{s}'] = 'claws_' + s if 'finger' in n else 'hand_' + s; Q[f'{n}_{s}'] = p * V(m, 1, 1)
    if '_tail' in J:
        K = J['_tail'][1:]
        for i, k in enumerate(K[:-1]): P['x_tail_%d' % (i + 1)] = 'x_tail_%d' % i if i else 'hips'; Q['x_tail_%d' % (i + 1)] = np.asarray(k, float)
    return P, Q
def heat(v, f, J, P, Q):
    """Blender's bone heat; it sometimes finds nothing at all on a sound mesh, and does on the same one larger or shaken by a hair"""
    for k, shake in ((1, 0), (10, 0), (10, 2e-4), (100, 5e-4)):
        try: return heat_(v * k + np.random.default_rng(3).normal(size=v.shape) * shake * k, f, {n: (j if n == '_a' else [np.asarray(x, float) * k for x in j] if n == '_tail' else np.asarray(j, float) * k) for n, j in J.items()}, P, {n: np.asarray(x, float) * k for n, x in Q.items()}, k)
        except RuntimeError as e: print('heat:', e, 'at scale', k, 'shaken by', shake, flush=True)
    raise RuntimeError('no weights at any scale')
def heat_(v, f, J, P, Q, big):
    import bpy; from mesh import to_bl
    hd, g = J['head'], None; seg = {}
    ends = dict(hips=J['hips'] + V(0, -.08, .10) * big, spine_1='spine_2', spine_2='chest', chest='neck_1', neck_1='neck_2', neck_2='head', head=J['head'] + V(0, .22, .02) * big)
    for s, m in (('L', 1), ('R', -1)): ends.update({'thigh_' + s: 'shin_' + s, 'shin_' + s: 'foot_' + s, 'foot_' + s: 'toe_' + s, 'toe_' + s: J['toe_' + s] + V(0, -.01, .14) * big, 'upperarm_' + s: 'forearm_' + s, 'forearm_' + s: 'hand_' + s, 'hand_' + s: 'claws_' + s, 'claws_' + s: J['claws_' + s] + V(0, -.12, .10) * big})
    n = 1
    while 'x_tail_%d' % n in P: ends['x_tail_%d' % n] = 'x_tail_%d' % (n + 1) if 'x_tail_%d' % (n + 1) in P else np.asarray(J['_tail'][-1]); n += 1
    for o in bpy.data.objects: o.select_set(False)
    o = to_bl('w', v, f); A = bpy.data.armatures.new('A'); ar = bpy.data.objects.new('A', A); bpy.context.collection.objects.link(ar); bpy.context.view_layer.objects.active = ar; bpy.ops.object.mode_set(mode='EDIT')
    for b, e in ends.items(): k = A.edit_bones.new(b); k.head = Q[b].tolist(); k.tail = (Q[e] if isinstance(e, str) else e).tolist()
    bpy.ops.object.mode_set(mode='OBJECT'); o.select_set(True); ar.select_set(True); bpy.context.view_layer.objects.active = ar; bpy.ops.object.parent_set(type='ARMATURE_AUTO'); W = np.zeros((len(v), len(ends))); nm = list(ends); gi = {g.index: nm.index(g.name) for g in o.vertex_groups}
    for x in o.data.vertices:
        for q in x.groups: W[x.index, gi[q.group]] = q.weight
    bad = W.sum(1) < .01; print('heat: without weight', bad.sum(), 'of', len(v))
    if bad.all(): bpy.data.objects.remove(o); bpy.data.objects.remove(ar); raise RuntimeError('no weights')
    if bad.any(): W[bad] = W[~bad][cKDTree(v[~bad]).query(v[bad])[1]]
    bpy.data.objects.remove(o); bpy.data.objects.remove(ar); return nm, W / W.sum(1, keepdims=True)
def relax(v, f, W, n=2):
    import scipy.sparse as sp
    e = np.concatenate([f[:, [0, 1]], f[:, [1, 2]], f[:, [2, 0]]]); A = sp.coo_matrix((np.ones(len(e)), (e[:, 0], e[:, 1])), (len(v),) * 2).tocsr(); A = ((A + A.T) > 0).astype(float); D = sp.diags(1 / np.maximum(A.sum(1).A1 if hasattr(A.sum(1), 'A1') else np.asarray(A.sum(1)).ravel(), 1)); B = D @ A
    for _ in range(n): W = .5 * W + .5 * (B @ W)
    return W
def jawmask(v, J, a):
    """how much of the head's skin follows the jaw"""
    g = ape.HEAD(a); q = (v - J['head']) / g; x, y, z = np.abs(q[:, 0]), q[:, 1], q[:, 2]; ym = -.086 + .015 * np.clip((.31 - z) / .24, 0, 1); front = ss(.13, .25, z) * ss(.170, .130, x); band = .060 + (.004 - .060) * front
    S = lambda P: np.min([np.linalg.norm(np.stack([x, y, z], 1) - A - np.clip(((np.stack([x, y, z], 1) - A) @ (B - A)) / ((B - A) @ (B - A)), 0, 1)[:, None] * (B - A), axis=1) for A, B in zip(P[:-1], P[1:])], 0); h_ = ape.short; lu = S([h_(0, -.066, .364), h_(.062, -.064, .342), h_(.108, -.062, .284)]) - .025; ll = S([h_(0, -.112, .354), h_(.056, -.110, .334), h_(.104, -.104, .268)]) - .021; y = np.where((front > .5) & (np.minimum(lu, ll) < .02), ym + np.clip(ll - lu, -1, 1), y)      # on the lips: whichever lip is nearer
    return ss(ym + band, ym - band, y) * ss(-.02, .10, z) * ss(-.34, -.23, y + .35 * np.minimum(0, z - .12))
def top4(W, names, order):
    k = np.argsort(-W, 1)[:, :4]; w = np.take_along_axis(W, k, 1); w[w < .004] = 0; w /= w.sum(1, keepdims=True); m = np.array([order.index(n) for n in names]); return m[k] * (w > 0), w
def pose(P, Q, R):
    """bone matrices (skinning) for rotations {bone: (x, y, z) degrees} and moves {bone: ('t', x, y, z)}"""
    M, S = {}, {}
    for b in P:
        r = R.get(b, (0, 0, 0)); T = np.eye(4); T[:3, 3] = Q[b] - (Q[P[b]] if P[b] else 0); rx, ry, rz = np.radians(r[:3]); c, s = np.cos, np.sin; X = np.array([[1, 0, 0], [0, c(rx), -s(rx)], [0, s(rx), c(rx)]]); Y = np.array([[c(ry), 0, s(ry)], [0, 1, 0], [-s(ry), 0, c(ry)]]); Z = np.array([[c(rz), -s(rz), 0], [s(rz), c(rz), 0], [0, 0, 1]]); T[:3, :3] = X @ Y @ Z; M[b] = (M[P[b]] if P[b] else np.eye(4)) @ T; O = np.eye(4); O[:3, 3] = -Q[b]; S[b] = M[b] @ O
    return np.stack([S[b] for b in P])
def shapes(v, n, J, a, part):
    """face shapes and swellings: {name: offsets}. Written as pushes round landmarks of the skull; q: head units"""
    g = ape.HEAD(a); q = (v - J['head']) / g; sx = np.sign(q[:, 0] + 1e-9); x, y, z = np.abs(q[:, 0]), q[:, 1], q[:, 2]; O = {}; L = lambda p, r: float(p + (r - p) * a)
    B = lambda c, r: np.exp(-(((np.stack([x, y, z], 1) - V(*c)) / V(*r)) ** 2).sum(1)); up = lambda k, dx, dy, dz: np.stack([sx * dx * k, dy * k, dz * k], 1) * g; jm = jawmask(v, J, a)
    if part == 'head_skin':
        ul = B((.05, -.056, .325), (.125, .030, .07)) * (1 - jm); ll = B((.05, -.115, .310), (.125, .035, .07)) * jm; co = B((.155, -.075, .21), (.045, .050, .07)); br = B((.070, .180, .315), (.085, .045, .07)); ck = B((.135, -.02, .19), (.05, .07, .08)); no = B((.072, .044, .318), (.035, .035, .05))
        O['jaw_open_fix'] = up(co, -.012, .0, .020) + up(B((.15, -.05, .10), (.05, .07, .07)), .016, 0, 0); O['lip_upper_up'] = up(ul, 0, .030, .006); O['lip_lower_down'] = up(ll, 0, -.028, .006); L_ = (sx > 0)
        sn = up(ul * ss(.0, .05, x), .004, .036, .004) + up(B((.092, .045, .285), (.04, .04, .05)), .0, .016, .010) + up(co, .010, .012, -.004)
        for s, m in (('L', L_), ('R', ~L_)): O['snarl_' + s] = sn * m[:, None]
        O['mouth_wide'] = up(co, .022, .004, -.012) + up(ul + ll, .006, 0, -.006); O['mouth_funnel'] = up(co, -.026, 0, .020) + up(ul + ll, -.004, 0, .026); O['cheek_puff'] = up(ck, .036, 0, .006); O['nostril_flare'] = up(no, .014, .005, .004); O['brow_angry'] = up(br, -.004, -.022, .010); O['brow_pain'] = up(B((.02, .18, .32), (.04, .04, .06)), 0, .022, .004) - up(B((.13, .19, .27), (.04, .04, .06)), 0, .014, 0); O['squint'] = up(B((.09, .085, .30), (.05, .022, .05)), 0, .014, .004) + up(B((.09, .165, .31), (.05, .022, .05)), 0, -.010, .004)
        for s, m in (('L', L_), ('R', ~L_)): O['wound_eye_' + s] = (up(B((.09, .160, .30), (.045, .03, .05)), 0, -.014, .010) + up(B((.09, .090, .30), (.045, .025, .05)), 0, .012, .010)) * m[:, None]
        O['chg_4'] = up(B((0, -.24, .10), (.16, .09, .16)), .03, -.02, .035)
    c = J['chest']; hd = J['head']
    if part in ('head_skin', 'body_skin'):
        for i, t in enumerate((.12, .45, .85)): p = hd + V(0, -.23, .10) * g; e = c + V(0, .02, .32 + .10 * a); m = p + (e - p) * t; k = np.exp(-(np.linalg.norm((v - m) / V(1.2, .8, 1.1), axis=1) / (.12 + .05 * a)) ** 2) * ss(-.1, .4, n[:, 2]); O['gulp_%d' % (i + 1)] = n * (k * (.045 + .035 * a))[:, None]
    if part == 'body_skin': d = np.linalg.norm((v - c - V(0, -.05, .28 + .1 * a)) / V(1.3, 1, 1), axis=1); O['chg_4'] = n * (np.exp(-(d / (.22 + .10 * a)) ** 2) * (.025 + .03 * a))[:, None]
    return {k: np.where(np.linalg.norm(o, axis=1, keepdims=True) > 4e-4, o, 0) for k, o in O.items()}
def rig(M):
    J, a = M['J'], M['a']; P, Q = bones(J); order = list(P); v, f = M['whole']; nm, W = heat(v, f, J, P, Q); W = relax(v, f, W, 2); W /= W.sum(1, keepdims=True); jm = jawmask(v, J, a); hi = nm.index('head'); hk = np.clip(W[:, hi] + W[:, nm.index('neck_2')] * ss(.0, .5, jm), 0, 1)
    g = ape.HEAD(a); q = (v - J['head']) / g; solid = ss(-.02, .10, q[:, 2]) * ss(-.30, -.16, q[:, 1]) * (np.abs(q[:, 0]) < .3); solid = np.maximum(solid, ss(.02, .12, q[:, 1]) * (np.abs(q[:, 0]) < .3) * (q[:, 2] > -.25)); W = W * (1 - solid)[:, None]; W[:, hi] += solid; jw = W[:, hi] * jm; W[:, hi] -= jw; W = np.concatenate([W, jw[:, None]], 1); nm = nm + ['jaw']; D_ = digits(J, a); G_ = (.74 + .50 * ape.THICK(a)); add = []
    for s, m in (('L', 1), ('R', -1)):      # what lies past the knuckles belongs to its fingers, not to the palm
        z = v * V(m, 1, 1); c0 = nm.index('claws_' + s); h0 = nm.index('hand_' + s); own = W[:, c0] + W[:, h0]; kn = J['claws_L']; dx = (z[:, 0] - kn[0]) / G_; fwd = np.maximum(ss(.045, .085, (z[:, 2] - kn[2]) / G_), ss(.02, -.05, (z[:, 1] - kn[1]) / G_)); CH, TH = [], None; g_ = G_
        for k in range(4): b_ = kn + V((-.125 + .086 * k) * g_, (.055 + (.0, .012, .006, -.012)[k]) * g_, .035 * g_); l_ = (.95, 1.05, 1.0, .85)[k] * g_; k1 = V(b_[0] + (k - 1.5) * .016 * g_, .115 * g_ + .005, b_[2] + .105 * l_); k2 = V(k1[0], .052 * g_, k1[2] - .045 * l_); CH.append((b_, k1, k2, V(k2[0], .040 * g_, k2[2] - .10 * l_)))
        t0 = J['hand_L'] + V(-.085 * g_, -.06 * g_, .05 * g_); t1 = kn + V(-.235 * g_, .03 * g_, .05 * g_); t2 = V(t1[0] - .01 * g_, max(.05 * g_, t1[1] - .11 * g_), t1[2] + .075 * g_); sg_ = lambda A, B_: np.linalg.norm(z - A - np.clip(((z - A) @ (B_ - A)) / ((B_ - A) @ (B_ - A)), 0, 1)[:, None] * (B_ - A), axis=1)
        dc = np.stack([np.min([sg_(p, q) for p, q in zip(c[:-1], c[1:])], 0) for c in CH] + [np.minimum(sg_(t0, t1), sg_(t1, t2))], 1); who = np.argmin(dc, 1); th = (who == 4) * ss(.25, .60, ((z - t0) @ (t1 - t0)) / ((t1 - t0) @ (t1 - t0))); f1 = fwd * (who < 2); f2 = fwd * ((who == 2) | (who == 3))      # the nearest finger 
        for n, k in (('x_thumb', th), ('x_finger_1', f1), ('x_finger_2', f2)): add.append((f'{n}_{s}', own * k))
        rest = 1 - th - f1 - f2; W[:, c0] *= rest; W[:, h0] *= rest
    W = np.concatenate([W] + [x[:, None] for _, x in add], 1); nm = nm + [n for n, _ in add]; I, w = top4(W, nm, order); tree = cKDTree(v); M['bones'] = (P, Q)
    for p in M['parts']:
        n = len(p['v']); b = p['bone']; p['morph'] = {}
        if 'src' in p: p['ji'], p['jw'] = I[p['src']], w[p['src']]; p['morph'] = shapes(p['v'], p['n'], J, a, p['name']); continue
        if 'tail' in p:
            K = np.array([Q['x_tail_%d' % (i + 1)] for i in range(5)] + [J['_tail'][-1]]); T = np.array([np.linalg.norm(p['v'] - k, axis=1) for k in K[:-1]]) ** -4.; T = T / T.sum(0); k = np.argsort(-T, 0)[:4]; x = np.take_along_axis(T, k, 0); p['ji'] = np.array([order.index('x_tail_%d' % (i + 1)) for i in range(5)])[k].T; p['jw'] = (x / x.sum(0)).T; rt = ss(.16, .04, np.linalg.norm(p['v'] - J['_tail'][0], axis=1)); p['jw'] *= (1 - rt)[:, None]; p['ji'][:, 3] = order.index('hips'); p['jw'][:, 3] = rt; p['jw'] /= p['jw'].sum(1, keepdims=True); continue
        if isinstance(b, list): p['ji'] = np.zeros((n, 4), int); p['ji'][:, 0] = [order.index(x) for x in b]; p['jw'] = np.tile(V(1, 0, 0, 0), (n, 1)); continue
        p['ji'] = np.zeros((n, 4), int); p['ji'][:, 0] = order.index(b); p['jw'] = np.tile(V(1, 0, 0, 0), (n, 1))
        if 'sid' in p and b != 'head':      # a stone moves as one piece, with the flesh it sits on
            own, par = order.index(b), P[b]; at = tree.query(p['sc'][p['sid']])[1]
            if 'cap' in b or 'fist' in b or 'vent' in b:
                o_ = 'upperarm_' + b[-1] if 'cap' in b else 'claws_' + b[-1] if 'fist' in b else 'spine_2'; share = np.minimum(.75, (w[at] * (I[at] == order.index(o_))).sum(1)); p['ji'][:, 1] = order.index(o_); p['jw'][:, 1] = share; p['jw'][:, 0] = 1 - share
        if p['name'] == 'tongue':
            z = (p['v'][:, 2] - J['tongue_1'][2]) / (J['tongue_4'][2] - J['tongue_1'][2]) * 3; k = np.clip(np.floor(z), 0, 2).astype(int); t = np.clip(z - k, 0, 1); base = np.clip(-z, 0, 1); p['ji'][:, 0] = [order.index('tongue_%d' % (i + 1)) for i in k]; p['ji'][:, 1] = [order.index('tongue_%d' % (i + 2)) for i in k]; p['jw'][:, 0] = 1 - t; p['jw'][:, 1] = t; p['morph']['tongue_out'] = np.stack([0 * t, -.05 * ss(.5, 3.5, z), .13 * ss(-.3, 3, z)], 1) * g
        if 'lid' in p:      # lids sweep over the ball
            c, r, s, u = p['lid']; X = frame(unit(V(s * .22, 0, 1))); d = (p['v'] - c) @ X.T / r; pit = np.degrees(np.arctan2(d[:, 1], d[:, 2])); cy = np.sqrt(np.clip(1 - d[:, 0] ** 2, 0, 1)); a0, a1 = (100, 16) if u > 0 else (-100, -34); goal = -6; tt = (pit - a0) / (a1 - a0); pn = np.radians(np.where(tt < .02, a0, a0 + (goal - a0) * tt)); dn = np.stack([d[:, 0], cy * np.sin(pn), cy * np.cos(pn)], 1); o = (dn - d) @ X * r * 1.0; S_ = 'L' if s > 0 else 'R'; p['morph'] = {'blink_' + S_: o, 'wound_eye_' + S_: o * .8, 'squint': o * .38, 'brow_angry': o * (.22 if u > 0 else 0)}
    q = M['fur']; at = tree.query(q['root'])[1]; q['ji'], q['jw'] = I[at], w[at]
    for p in M['parts']:
        if 'tail' in p: d, k = cKDTree(p['v']).query(q['root']); m = d < tree.query(q['root'])[0]; q['ji'][m], q['jw'][m] = p['ji'][k[m]], p['jw'][k[m]]
    return M
