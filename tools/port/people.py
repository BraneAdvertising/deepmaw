"""Builds the people of the street: two scanned bodies (Blender Studio, CC0) dressed by this script, with a skeleton, in three levels of detail, and their movements as a picture.
   python -I tools/port/people.py <human_base_meshes_bundle.blend> <out folder> [preview.png]
   Needs Blender as a module (pip install bpy==5.3.1 numpy). Out: people.bin (meshes), people_moves.bin (movements). See godot/LICENSES.md."""
import sys, struct, math, bpy, numpy as np
from mathutils import Vector
SRC, OUT = sys.argv[1], sys.argv[2]; rng = np.random.default_rng(33)

# ---- the bodies. x to the left hand, y up, z forward (as in Godot)
bpy.context.preferences.filepaths.use_scripts_auto_execute = False
bpy.ops.wm.open_mainfile(filepath=SRC, load_ui=False, use_scripts=False)
def body(name):
    o = bpy.data.objects[name]; m = o.data; v = np.empty(len(m.vertices) * 3, np.float32); m.vertices.foreach_get('co', v); v = v.reshape(-1, 3)
    fs = np.empty(len(m.polygons), np.int32); m.attributes['.sculpt_face_set'].data.foreach_get('value', fs); f = [tuple(p.vertices) for p in m.polygons]
    eyes = []
    for e in '.L', '.R':
        q = bpy.data.objects[name + '.eye' + e]; c = np.array(q.matrix_world.translation) - np.array(o.matrix_world.translation); eyes.append((c[0], c[2], -c[1]))
    v = np.stack([v[:, 0], v[:, 2], -v[:, 1]], 1); v[:, 1] -= v[:, 1].min(); return dict(v=v.astype(np.float64), f=f, set=fs, eyes=np.array(eyes))
HEAD, NOSE, LIPS, EARS, LIDS, MOUTH = {17, 7, 8, 22, 2, 3, 4, 5}, {7}, {8}, {4, 5}, {2, 3}, {22}
UPARM, FOREARM, THIGH, SHIN, CHEST, BELLY, PELVIS = {20, 21}, {11, 12}, {23, 24}, {15, 16}, {1}, {19}, {18}
FEET = set(range(25, 64)) | {13, 14}; HANDS = {9, 10} | set(range(64, 104)); TORSO = CHEST | BELLY | PELVIS
BONES = ['hips', 'spine', 'chest', 'neck', 'head', 'armL', 'foreL', 'handL', 'armR', 'foreR', 'handR', 'thighL', 'shinL', 'footL', 'thighR', 'shinR', 'footR']
PARENT = [-1, 0, 1, 2, 3, 2, 5, 6, 2, 8, 9, 0, 11, 12, 0, 14, 15]

def verts_of(b, sets): return np.unique([i for f, s in zip(b['f'], b['set']) if s in sets for i in f])
def joints(b):
    """where the joints are: the middle of the seam between two parts"""
    v = b['v']; mid = lambda a, c, side=0: (lambda q: q.mean(0))(v[[i for i in np.intersect1d(verts_of(b, a), verts_of(b, c)) if side == 0 or v[i, 0] * side > 0]])
    J = np.zeros((17, 3)); pelvis = v[verts_of(b, PELVIS)]; J[0] = (0, pelvis[:, 1].min() + 0.13, 0.0); J[1] = mid(PELVIS, BELLY) * (0, 1, 1); J[2] = mid(BELLY, CHEST) * (0, 1, 1) + (0, 0.02, 0)
    top = v[verts_of(b, HEAD)]; J[3] = mid(CHEST, HEAD) * (0, 1, 1) + (0, 0.0, -0.01); J[4] = J[3] + (0, 0.075, 0.015)
    for s, a, l in (1, 5, 11), (-1, 8, 14):
        sh = mid(UPARM, CHEST, s); el = mid(UPARM, FOREARM, s); wr = mid(FOREARM, HANDS, s); J[a] = (sh[0] + 0.005 * s, sh[1] + 0.02, sh[2]); J[a + 1] = el; J[a + 2] = wr
        kn = mid(THIGH, SHIN, s); an = mid(SHIN, FEET, s); J[l] = (0.092 * s, J[0][1] - 0.02, 0.0); J[l + 1] = kn; J[l + 2] = an
    return J

def normals(v, f):
    n = np.zeros_like(v); q = np.array([(a[0], a[1], a[2], a[3] if len(a) > 3 else a[2]) for a in f]); c = np.cross(v[q[:, 2]] - v[q[:, 0]], v[q[:, 3]] - v[q[:, 1]] if q.shape[1] > 3 else 0); tri = q[:, 3] == q[:, 2]
    c[tri] = np.cross(v[q[tri, 1]] - v[q[tri, 0]], v[q[tri, 2]] - v[q[tri, 0]])
    for k in range(4): np.add.at(n, q[:, k], c)
    return n / np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-9)
def neighbours(n, f):
    a = np.array([(f_[i], f_[(i + 1) % len(f_)]) for f_ in f for i in range(len(f_))]); a = np.unique(np.sort(a, 1), axis=0); return a
def smooth(v, f, it, k=0.5, hold=None):
    e = neighbours(len(v), f); v = v.copy(); cnt = np.zeros(len(v)); np.add.at(cnt, e[:, 0], 1); np.add.at(cnt, e[:, 1], 1)
    for _ in range(it):
        s = np.zeros_like(v); np.add.at(s, e[:, 0], v[e[:, 1]]); np.add.at(s, e[:, 1], v[e[:, 0]]); w = v + k * (s / np.maximum(cnt, 1)[:, None] - v); v = w if hold is None else np.where(hold[:, None], v, w)
    return v
def noise(p, s, seed=0):
    r = np.random.default_rng(seed); out = 0
    for _ in range(5): d = r.normal(size=3); out = out + np.sin(p @ (d / np.linalg.norm(d)) * s * r.uniform(0.7, 1.4) + r.uniform(0, 6.28))
    return out / 5

# ---- weights: Blender's bone heat on the naked body, kept to four bones
def weigh(b, J):
    me = bpy.data.meshes.new('w'); me.from_pydata([(p[0], -p[2], p[1]) for p in b['v']], [], b['f']); ob = bpy.data.objects.new('w', me); bpy.context.scene.collection.objects.link(ob)
    ar = bpy.data.armatures.new('a'); ao = bpy.data.objects.new('a', ar); bpy.context.scene.collection.objects.link(ao); bpy.context.view_layer.objects.active = ao; ao.select_set(True); bpy.ops.object.mode_set(mode='EDIT')
    B = lambda p: Vector((p[0], -p[2], p[1])); ends = {4: J[4] + (0, 0.16, 0.02), 7: J[7] + (J[7] - J[6]) * 0.45, 10: J[10] + (J[10] - J[9]) * 0.45, 13: J[13] + (0.02, -0.06, 0.16), 16: J[16] + (-0.02, -0.06, 0.16)}; first = {0: 1, 1: 2, 2: 3, 3: 4, 5: 6, 6: 7, 8: 9, 9: 10, 11: 12, 12: 13, 14: 15, 15: 16}
    for i, n in enumerate(BONES): eb = ar.edit_bones.new(n); eb.head = B(J[i]); eb.tail = B(ends[i] if i in ends else J[first[i]])
    for i, n in enumerate(BONES):
        if PARENT[i] >= 0: ar.edit_bones[n].parent = ar.edit_bones[BONES[PARENT[i]]]
    bpy.ops.object.mode_set(mode='OBJECT'); bpy.ops.object.select_all(action='DESELECT'); ob.select_set(True); ao.select_set(True); bpy.context.view_layer.objects.active = ao; bpy.ops.object.parent_set(type='ARMATURE_AUTO')
    W = np.zeros((len(b['v']), 17)); gi = {g.index: BONES.index(g.name) for g in ob.vertex_groups}
    for vt in me.vertices:
        for g in vt.groups: W[vt.index, gi[g.group]] = g.weight
    none = W.sum(1) < 1e-4; print('without weight', none.sum())
    if none.any(): d = np.linalg.norm(b['v'][none][:, None] - J[None], axis=2); W[np.nonzero(none)[0], d.argmin(1)] = 1
    h = verts_of(b, HEAD); up = b['v'][h, 1] > J[4][1] + 0.03; W[h[up]] = 0; W[h[up], 4] = 1   # the skull is stiff
    W = np.where(W < np.sort(W, 1)[:, -4:-3], 0, W); bpy.data.objects.remove(ob); bpy.data.objects.remove(ao); return W / W.sum(1, keepdims=True)

# ---- a figure is a list of parts: points, faces, weights, colour (rgb a factor or a colour of its own), kind
SKIN, TOP, LEGS, SHOE, HAIR, OWN, SECOND = range(7)
class Fig:
    def __init__(s, name, b, J, W): s.name, s.b, s.J, s.W, s.parts = name, b, J, W, []
    def add(s, v, f, w, kind, col=None, share=1.0): c = np.ones((len(v), 3)) if col is None else np.broadcast_to(np.asarray(col, float), (len(v), 3)).copy(); s.parts.append(dict(v=np.asarray(v, float), f=list(f), w=w, kind=kind, c=c, share=share)); return s.parts[-1]
    def keep(s, sets=None, test=None):
        """a piece of the body: faces of these sets whose every point passes the test; returns its points as indices of the body, and the faces in its own numbers"""
        fs = [f for f, q in zip(s.b['f'], s.b['set']) if (sets is None or q in sets) and (test is None or all(test[i] for i in f))]; ix = np.unique([i for f in fs for i in f]); m = {int(i): k for k, i in enumerate(ix)}; return ix, [tuple(m[int(i)] for i in f) for f in fs]
    def cloth(s, sets, test, loose, kind, col=None, it=6, hang=None, share=1.0, wrinkle=0.004, seed=1):
        """cloth: the body under it, pushed out along its normals, smoothed until it no longer shows the muscles, with folds; its hems are turned in to the body"""
        ix, f = s.keep(sets, test); bv = s.b['v'][ix]; n = normals(s.b['v'], s.b['f'])[ix]; L = loose(bv) if callable(loose) else np.full(len(ix), loose); v = smooth(bv, f, it) ; nn = smooth(n, f, 6); nn /= np.linalg.norm(nn, axis=1, keepdims=True)
        out = np.maximum(((bv - v) * nn).sum(1), 0) + 0.004; v = v + nn * (np.maximum(L, 0) + out + wrinkle * noise(bv * (1, 0.55, 1), 34, seed) * np.clip(L / 0.012, 0, 1.6))[:, None]
        if hang is not None: v = hang(bv, v)
        e = {}; [e.__setitem__(tuple(sorted((q[i], q[(i + 1) % len(q)]))), e.get(tuple(sorted((q[i], q[(i + 1) % len(q)]))), []) + [(q[i], q[(i + 1) % len(q)])]) for q in f for i in range(len(q))]
        rim = [d[0] for d in e.values() if len(d) == 1]
        if rim:   # the edge follows the squares of the body in steps: drawn smooth along its own line, and the cloth next to it with it
            q = np.array(rim); on = np.unique(q); cn = np.zeros(len(v)); np.add.at(cn, q.ravel(), 1); v0 = v.copy()
            for _ in range(14): t = np.zeros_like(v); np.add.at(t, q[:, 0], v[q[:, 1]]); np.add.at(t, q[:, 1], v[q[:, 0]]); v[on] = v[on] * 0.45 + 0.55 * t[on] / cn[on][:, None]
            hold = np.zeros(len(v), bool); hold[on] = True; near = np.zeros(len(v)); near[on] = 1; ed = neighbours(len(v), f)
            for _ in range(3): m = near.copy(); np.maximum.at(m, ed[:, 0], near[ed[:, 1]] * 0.7); np.maximum.at(m, ed[:, 1], near[ed[:, 0]] * 0.7); near = m
            w = smooth(v, f, 4, 0.6, hold); v = np.where(hold[:, None], v, v + (w - v) * near[:, None])
        ids = sorted({i for r in rim for i in r}); k = {i: len(v) + n_ for n_, i in enumerate(ids)}; v = np.vstack([v, v[ids] - nn[ids] * (np.maximum(((v[ids] - bv[ids]) * nn[ids]).sum(1), 0) + 0.010)[:, None]]);   # straight in from the smooth edge, not back to the steps of the body: those stood out as teeth
        f = f + [(b_, a_, k[a_], k[b_]) for a_, b_ in rim]; p = s.add(v, f, np.vstack([s.W[ix], s.W[ix[ids]]]), kind, col, share); p['body'] = np.vstack([bv, bv[ids]]); return p
    def ring(s, levels, kind, col=None, w=None, n=28, cap=(False, True), share=1.0):
        """a tube of ellipses: (y, x half width, z half depth, z middle)"""
        v, f = [], []
        for y, a, d, z0 in levels:
            for i in range(n): t = i / n * 2 * math.pi; v.append((a * math.cos(t), y, z0 + d * math.sin(t)))
        for k in range(len(levels) - 1): f += [(k * n + i, (k + 1) * n + i, (k + 1) * n + (i + 1) % n, k * n + (i + 1) % n) for i in range(n)]
        if cap[0]: f.append(tuple(range(n)))
        if cap[1]: f.append(tuple((len(levels) - 1) * n + n - 1 - i for i in range(n)))
        v = np.array(v); c = v.mean(0); nn = normals(v, f); f = f if (nn * ((v - c) * (1, 0.3, 1))).sum() > 0 else [q[::-1] for q in f]   # outside is outside (the shader draws both sides)
        return s.add(v, f, w(v) if callable(w) else np.tile(np.eye(17)[w], (len(v), 1)), kind, col, share)


# ---- heads: the calm ones of the typed people (core/Make/Life/Figure.cs), written by tools/port/people_heads (dotnet run --project tools/port/people_heads -- tools/port/people_heads/heads.bin)
def read_heads(path):
    b = open(path, 'rb').read(); assert b[:4] == b'DMH1'; at = 4; out = []
    def I(n=1): nonlocal at; r = struct.unpack_from('<%di' % n, b, at); at += 4 * n; return r
    for _ in range(I()[0]):
        parts = []
        for _ in range(I()[0]):
            n = I()[0]; name = b[at:at + n].decode(); at += n; base = I()[0] & 0xffffff; nv, nt = I(2); v = np.frombuffer(b, '<f4', nv * 3, at).reshape(-1, 3).astype(float); at += 12 * nv; c = np.frombuffer(b, '<u4', nv, at); at += 4 * nv; f = np.frombuffer(b, '<i4', nt * 3, at).reshape(-1, 3); at += 12 * nt
            _, one, to_ = np.unique(np.c_[np.round(v, 5), c], axis=0, return_index=True, return_inverse=True); v, c, f = v[one], c[one], to_.ravel()[f]; f = f[(f[:, 0] != f[:, 1]) & (f[:, 1] != f[:, 2]) & (f[:, 0] != f[:, 2])]   # points that lie on each other are one
            lin = lambda u: np.stack([(u >> k & 255) / 255 for k in (16, 8, 0)], -1) ** 2.2; fn = np.cross(v[f[:, 1]] - v[f[:, 0]], v[f[:, 2]] - v[f[:, 0]]); mid = v[f].mean(1) - v.mean(0); f = f if (fn * mid).sum() > 0 else f[:, ::-1]
            parts.append(dict(name=name, v=v, f=[tuple(int(i) for i in t) for t in f], c=lin(c.astype(np.int64)), base=lin(np.array(base))))
        out.append(parts)
    return out
import os
HEADS = read_heads(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'people_heads', 'heads.bin')); SHORT, LONG = [0, 1, 2, 3, 7, 9, 10, 11], [4, 5, 6, 8]

# ---- who wears what
def dress(name, sex, look):
    b = {k: (v.copy() if hasattr(v, 'copy') else v) for k, v in BODY[sex].items()}; J = JOINT[sex].copy(); W = WEIGHT[sex]; v = b['v']; g = look.get; wide = g('wide', 1.0)
    if wide != 1:   # heavier or thinner: the trunk most, the limbs less, head and hands not at all
        core = W[:, 0] + W[:, 1] + 0.7 * W[:, 2]; limb = W[:, [5, 6, 8, 9, 11, 12, 14, 15]].sum(1); k = 1 + (wide - 1) * core; v[:, 0] *= 1 + (wide - 1) * 0.7 * core; v[:, 2] = np.where(v[:, 2] > 0, v[:, 2] * (k + (wide - 1) * 0.9 * np.exp(-((v[:, 1] - J[1][1]) / 0.13) ** 2) * core), v[:, 2] * k)
        for h, t in (5, 6), (6, 7), (8, 9), (9, 10), (11, 12), (12, 13), (14, 15), (15, 16): d = (J[t] - J[h]) / np.linalg.norm(J[t] - J[h]); q = v - J[h]; ax = (q @ d)[:, None] * d; v += (q - ax) * (W[:, h] * limb * (wide - 1) * 0.55)[:, None]
        shift = (wide - 1) * 0.10; v[:, 0] += np.sign(v[:, 0]) * shift * W[:, [5, 6, 7, 8, 9, 10]].sum(1); [J.__setitem__((i, 0), J[i, 0] + (shift if i < 8 else -shift)) for i in range(5, 11)]
    F = Fig(name, b, J, W); y, z = v[:, 1], v[:, 2]; ank, waist, hipy, chin = J[13][1], J[1][1] + 0.0, J[0][1], v[verts_of(b, LIPS), 1].min(); ey = b['eyes'][0][1]; ear = v[verts_of(b, EARS)]; earz = ear[:, 2].mean(); crown = y.max(); wrist = J[7][1]
    neck_y = J[3][1]
    # a friendlier face than the scan's: the corners of the mouth and the inner ends of the brows a little up
    lp = v[verts_of(b, LIPS)]; mx = np.abs(lp[:, 0]).max(); my = lp[np.abs(lp[:, 0]) > 0.85 * mx, 1].mean(); ax_ = np.abs(v[:, 0]); front_ = z > 0.045
    v[:, 1] += front_ * (0.0040 * np.exp(-((ax_ - mx) / 0.011) ** 2 - ((y - my) / 0.013) ** 2) + 0.0036 * np.exp(-((ax_ - 0.014) / 0.013) ** 2 - ((y - ey - 0.022) / 0.011) ** 2)); y = v[:, 1]
    sleeve = g('sleeve', 'long'); leg = g('legs', 'trousers')
    # skin that shows: head and throat, hands, and what the clothes leave free
    arm = np.array([(p - J[5 if p[0] > 0 else 8]) @ (J[7 if p[0] > 0 else 10] - J[5 if p[0] > 0 else 8]) / np.linalg.norm(J[7] - J[5]) ** 2 for p in v]); onarm = W[:, 5:11].sum(1); arm = np.where(onarm > 0.35, arm, np.minimum(arm, 0.02)); cut = {'long': 1.09, 'short': 0.36, 'none': 0.06, 'half': 0.55}[sleeve]
    c = np.ones((len(v), 3)); lips = verts_of(b, LIPS); c[lips] = g('lips', (0.86, 0.62, 0.6)); e = np.abs(np.abs(v[:, 0]) - 0.034); br = (e < 0.023) & (np.abs(y - (ey + 0.0245 - 0.10 * np.maximum(np.abs(v[:, 0]) - 0.040, 0))) < 0.0040) & (z > 0.06); c[br] = 0.28
    c[verts_of(b, LIDS)] *= (0.93, 0.86, 0.85); lash = np.min(np.linalg.norm(v[:, None] - b['eyes'][None], axis=2), 1); c[(lash < 0.0148) & (y > ey + 0.002)] = 0.3
    if g('beard'): q = (y < v[verts_of(b, NOSE), 1].min() + 0.004) & (y > chin - 0.055) & (z > earz + 0.012); q[lips] = False; c[q] = c[q] * (1 - g('beard')) + np.array((0.2, 0.15, 0.12)) * g('beard')
    cheek = np.exp(-(((np.abs(v[:, 0]) - 0.042) / 0.018) ** 2 + ((y - ey + 0.042) / 0.02) ** 2)) * (z > 0.05); c *= 1 - cheek[:, None] * (0.0, 0.1, 0.09)
    ix, f = F.keep(HEAD | CHEST, lambda_test(lambda i: neck_y - g('open', 0.075) < y[i] < neck_y - 0.004)); F.add(v[ix], f, W[ix], SKIN, c[ix], 1.25)
    ix, f = F.keep(HANDS | FOREARM | UPARM | (CHEST if sleeve == 'none' else set()), lambda_test(lambda i: arm[i] > cut - 0.26 or (sleeve == 'none' and y[i] > J[5][1] - 0.13))); F.add(v[ix], f, W[ix], SKIN, c[ix], 0.7)
    if leg in ('skirt', 'shorts', 'dress'): ix, f = F.keep(THIGH | SHIN | FEET, lambda_test(lambda i: y[i] < hipy - 0.2)); F.add(v[ix], f, W[ix], SKIN, c[ix], 0.8)
    # the head: from the chin down its neck goes into the scan's own
    hair = g('hair', 'short'); pool = LONG if hair in ('long', 'bob') else SHORT; H_ = HEADS[pool[g('face', 0) % len(pool)]]; big = 1.02 if sex == 'm' else 0.955; to = np.array((0, neck_y + 0.068, J[4][2] - 0.012)); from_ = np.array((0, 1.555, 0.0)); put = lambda p: (p - from_) * big + to
    def hold(p): t = np.clip((p[:, 1] - neck_y - 0.005) / 0.075, 0, 1)[:, None]; e_ = np.eye(17); return e_[4] * t + (0.75 * e_[3] + 0.25 * e_[2]) * (1 - t)
    for q in H_:
        pv = put(q['v']); n_ = q['name']; rel = q['c'] / np.maximum(q['base'], 1e-3); own_ = np.tile(np.eye(17)[4], (len(pv), 1))
        if n_ == 'head':
            y_, x_, z_ = q['v'][:, 1], q['v'][:, 0], q['v'][:, 2]; rel = np.clip(rel, 0, 1.6)
            if g('beard'): m_ = np.clip((1.606 - y_) / 0.010, 0, 1) * np.clip((z_ - 0.012) / 0.02, 0, 1) * np.clip((y_ - 1.535) / 0.01, 0, 1) * (1 - np.exp(-((y_ - 1.586) / 0.008) ** 2 - (x_ / 0.024) ** 4)); rel = rel * (1 - 0.75 * g('beard') * m_[:, None])
            F.add(pv, q['f'], hold(pv), SKIN, rel, 1.5); hp = pv
        elif n_ == 'mouth': F.add(pv, q['f'], own_, SKIN, rel * (0.30, 0.17, 0.17) if sex == 'm' else rel * (0.62, 0.16, 0.18), 3)
        elif n_ == 'brow': F.add(pv, q['f'], own_, HAIR, 0.8, 3)
        elif n_ == 'hair':
            if hair not in ('bald', 'rim'): k_ = 1.10 if hair == 'curly' else 1.0; top_ = np.array((0, to[1] + 0.115 * big, to[2])); F.add((pv - top_) * k_ + top_, q['f'], hold(pv) if pool is LONG else own_, HAIR, np.clip(rel, 0.5, 1.5), 1.3)
        else: F.add(pv, q['f'], own_, OWN, np.clip(q['c'], 0, 0.75) * (1.0 if n_ != 'eye' else 0.72), 4 if n_ != 'glint' else 8)
    ey, earz, crown = put(np.array((0, 1.648, 0)))[1], put(np.array((0, 0, -0.010)))[2], put(np.array((0, 1.765, 0)))[1]
    # legs
    if leg in ('trousers', 'jeans', 'shorts'):
        low = hipy - 0.36 if leg == 'shorts' else ank - 0.005; k = 0.45 if g('top') == 'coat' else 0.95 if leg == 'trousers' else 0.60   # under a coat they lie close, or they come through it
       
        F.cloth(PELVIS | BELLY | THIGH | SHIN, lambda_test(lambda i: low < y[i] < waist + 0.035), lambda p: k * (0.015 + 0.020 * np.clip((hipy - p[:, 1]) / 0.8, 0, 1) + (0.018 if leg == 'shorts' else 0)), LEGS, None, 18, None, 1.5, 0.008, 5)
    def swing(p): t = np.clip((hipy + 0.03 - p[:, 1]) / 0.26, 0, 1)[:, None]; l = 1 / (1 + np.exp(-p[:, 0] / 0.03))[:, None]; H = np.eye(17); return H[0] * (1 - t) + t * (l * H[11] + (1 - l) * H[14])
    if leg in ('skirt', 'dress'):
        hw, hd = np.abs(v[verts_of(b, PELVIS), 0]).max(), 0.115 * wide; n = g('length', 0.5); lv = [(waist + 0.03, hw * 0.80, hd * 0.98, -0.005), (waist - 0.06, hw * 0.99, hd * 1.12, -0.012), (hipy, hw * 1.1, hd * 1.25, -0.012)] + [(hipy - n * q, hw * (1.1 + 0.22 * q), hd * (1.25 + 0.5 * q), -0.012) for q in (0.25, 0.5, 0.75, 1.0)]
        p = F.ring(lv, TOP if leg == 'dress' else LEGS, None, swing, 40, (False, False), 1.0); a = np.arctan2(p['v'][:, 2], p['v'][:, 0]); t = np.clip((hipy - p['v'][:, 1]) / n, 0, 1); p['v'][:, [0, 2]] *= (1 + 0.055 * t * np.sin(a * 9 + 1))[:, None]
    # shoes
    white = g('sneakers'); q = F.cloth(FEET | SHIN, lambda_test(lambda i: y[i] < ank + (0.10 if g('boots') else 0.004)), 0.005, SHOE, None, 14, None, 0.9, 0); h = q['v'][:, 1]; q['v'][:, 1] = np.maximum(h, 0.001); q['v'][:, 2] += 0.012 * (q['v'][:, 2] > 0.03); sole = q['v'][:, 1] < 0.021; q['c'][:] = 1; q['c'][sole] = 3.0 if white else 0.35
    # the upper half
    top = g('top', 'shirt'); hem = {'shirt': hipy + 0.02, 'tucked': waist - 0.05, 'tee': hipy + 0.0, 'hoodie': hipy - 0.02, 'jacket': hipy - 0.10, 'coat': hipy - 0.01, 'dress': waist - 0.01}[top]; T = lambda i: y[i] > hem and arm[i] < cut and y[i] < neck_y + (0.02 if top in ('hoodie', 'jacket', 'coat') else -0.004 if top in ('tee', 'dress') else 0.012) - (0.03 if top in ('tee', 'dress') else 0.0) * (z[i] > 0.0) * max(0, 1 - abs(v[i, 0]) / 0.09)
    base = {'shirt': 0.018, 'tucked': 0.009, 'tee': 0.016, 'hoodie': 0.026, 'jacket': 0.024, 'coat': 0.028, 'dress': 0.008}[top]; sag = {'shirt': 0.020, 'tucked': 0.0, 'dress': 0}.get(top, 0.018)
    trunk = lambda p: np.abs(p[:, 0]) < np.abs(J[5][0]) + 0.02 + 0.25 * np.clip(J[5][1] - 0.12 - p[:, 1], 0, 0.1)
    L = lambda p: np.where(trunk(p), base + sag * np.clip((J[2][1] + 0.08 - p[:, 1]) / 0.25, 0, 1), base * (0.42 if top in ('jacket', 'coat') else 0.40))
    sets = TORSO | UPARM | FOREARM | HEAD | (HANDS if sleeve == 'long' else set())   # long sleeves reach over the wrist
   
    if top in ('jacket', 'coat'):
        vy0 = J[2][1] + (0.03 if top == 'jacket' else 0.1); vee = lambda i: z[i] > 0 and y[i] > vy0 and abs(v[i, 0]) < 0.012 + 0.17 * (y[i] - vy0)
        F.cloth(CHEST | HEAD | BELLY, lambda_test(lambda i: vy0 - 0.08 < y[i] < neck_y + 0.018 and z[i] > -0.02 - 0.3 * (neck_y - y[i] < 0.03) and abs(v[i, 0]) < 0.13), 0.008, SECOND, None, 6, None, 0.6, 0.002)
        F.cloth(sets, lambda_test(lambda i: T(i) and not vee(i)), L, TOP, None, 30, None, 1.6, 0.006)
        if g('tie'): ty = np.linspace(neck_y - 0.012, vy0 - 0.03, 9); fr = [v[(np.abs(v[:, 0]) < 0.02) & (np.abs(y - q) < 0.02) & (z > 0), 2].max() + 0.030 for q in ty]; ww = [0.016, 0.012, 0.014, 0.018, 0.021, 0.024, 0.027, 0.03, 0.03]; pv = [(s * w_, q, r - 0.004 * abs(s)) for q, r, w_ in zip(ty, fr, ww) for s in (-1, 0, 1)]; F.add(pv, [(k * 3 + i, (k + 1) * 3 + i, (k + 1) * 3 + i + 1, k * 3 + i + 1) for k in range(8) for i in range(2)], np.tile(np.eye(17)[2] * 0.7 + np.eye(17)[1] * 0.3, (27, 1)), OWN, g('tie'), 0.5)
    else: F.cloth(sets, lambda_test(T), L, TOP, None, {'hoodie': 30, 'shirt': 28, 'tucked': 26, 'dress': 18}.get(top, 26) + (12 if sex == 'f' else 0), None, 1.6, 0.006 if top != 'dress' else 0.002)
    if top == 'coat': hw = np.abs(v[verts_of(b, PELVIS), 0]).max(); F.ring([(hipy + 0.06, hw * 1.10, 0.150 * wide, -0.004), (hipy - 0.04, hw * 1.20, 0.172 * wide, -0.006), (hipy - 0.2, hw * 1.24, 0.178 * wide, -0.01), (hipy - 0.36, hw * 1.28, 0.186 * wide, -0.012), (hipy - 0.48, hw * 1.3, 0.19 * wide, -0.014)], TOP, None, swing, 36, (False, False), 0.8)
    if top in ('shirt', 'tucked', 'jacket'):   # a collar that stands round the neck and is open in front
        near = (np.abs(y - neck_y - 0.012) < 0.012) & (onarm < 0.2); a_, zf, zb = np.abs(v[near, 0]).max(), z[near].max(), z[near].min(); zm, hz_ = (zf + zb) / 2, (zf - zb) / 2; n = 21; pv = []
        for dy, out in ((-0.012, 0.012), (0.026, 0.007), (0.027, 0.012), (-0.004, 0.026)):
            for i in range(n): t = math.radians(112 + 316 * i / (n - 1)); front = max(0, math.sin(t)); pv.append(((a_ + out) * math.cos(t), neck_y + 0.004 + dy - 0.030 * front, zm + (hz_ + out + 0.004) * math.sin(t)))
        pv = np.array(pv); pv = pv * (1, 1, 1); f_ = [(k_ * n + i, k_ * n + i + 1, (k_ + 1) * n + i + 1, (k_ + 1) * n + i) for k_ in range(3) for i in range(n - 1)]; F.add(pv, f_, np.tile(np.eye(17)[3] * 0.5 + np.eye(17)[2] * 0.5, (len(pv), 1)), SECOND if top == 'jacket' else TOP, None if top == 'jacket' else (0.9, 0.9, 0.9), 0.5)
    if top == 'hoodie': q = F.ring([(neck_y - 0.03, 0.085, 0.075, -0.055), (neck_y - 0.005, 0.105, 0.085, -0.062), (neck_y + 0.028, 0.095, 0.075, -0.06), (neck_y + 0.03, 0.07, 0.05, -0.05), (neck_y + 0.0, 0.055, 0.04, -0.045)], TOP, None, 2, 20, (False, False), 0.5)
    if g('vest'):   # a warning vest: orange or yellow with silver bands
        q = F.cloth(TORSO | HEAD | UPARM, lambda_test(lambda i: y[i] > hipy - 0.0 and arm[i] < 0.10 and y[i] < neck_y + 0.004 and not (z[i] > 0 and abs(v[i, 0]) < 0.3 * (y[i] - J[3][1] + 0.12))), lambda p: L(p) + 0.012, OWN, g('vest'), 10, None, 2.6, 0.004); print('silver bands at', round(waist + 0.03, 3), round(J[2][1] + 0.03, 3))   # drawn by shaders/street/person.gdshader, sharp however few points there are
    if leg in ('trousers', 'jeans') and top == 'tucked': q = F.ring([(waist + 0.0 + d, np.abs(v[(np.abs(y - waist) < 0.02) & (arm < 0.05) & (np.abs(v[:, 0]) < 0.25), 0]).max() * 1.0 + 0.021, 0, 0) for d in (0,)], OWN) if False else None
    # hair
    def ball(c_, r_, kind=HAIR, w=4, col=None, sh=0.4): F.ring([(c_[1] - r_[1] * math.cos(a), r_[0] * math.sin(a) + 1e-4, r_[2] * math.sin(a) + 1e-4, c_[2]) for a in np.linspace(0, math.pi, 7)], kind, col, w, 12, (False, False), sh)
    if hair == 'bun': ball((0, crown - 0.035, earz - 0.085), (0.036, 0.034, 0.034))
    if hair == 'tail': F.ring([(crown - 0.05, 0.016, 0.014, earz - 0.105), (crown - 0.07, 0.026, 0.022, earz - 0.128), (crown - 0.14, 0.03, 0.022, earz - 0.138), (crown - 0.22, 0.024, 0.018, earz - 0.13), (crown - 0.28, 0.008, 0.006, earz - 0.12)], HAIR, None, 4, 12, (True, True), 0.5)
    hat = g('hat')
    if hat:
        hx = 0.080 * big; hz = 0; hd = 0.098; cy = ey + 0.052; k = 1.12 if hat == 'helmet' else 1.06; H = 0.125 if hat == 'helmet' else 0.108; kind = OWN if g('hatcol') else TOP
        F.ring([(cy + H * math.sin(a), (hx + 0.012) * k * math.cos(a) ** 0.7 + 1e-4, hd * 1.12 * k * math.cos(a) ** 0.7 + 1e-4, earz - 0.012 + 0.012) for a in np.linspace(0, math.pi / 2 - 0.03, 8)], kind, g('hatcol'), 4, 24, (False, True), 0.6)
        a = np.linspace(0.32, math.pi - 0.32, 13) if hat != 'helmet' else np.linspace(0, math.tau, 25); out = 0.062 if hat != 'helmet' else 0.022; pv = [((hx + 0.012) * k * math.cos(t) * (1 + r * 0.25 * (hat == 'helmet')), cy + 0.004 - r * 0.014 + dy, earz + hd * 1.12 * k * math.sin(t) + r * out * (math.sin(t) if hat != 'helmet' else math.sin(t) + 0.3)) for dy in (0, -0.005) for r in (0, 1) for t in a]; n = len(a)
        F.add(pv, [q for i in range(n - 1) for q in ((i, n + i, n + i + 1, i + 1), (2 * n + i + 1, 3 * n + i + 1, 3 * n + i, 2 * n + i), (n + i, 3 * n + i, 3 * n + i + 1, n + i + 1))], np.tile(np.eye(17)[4], (4 * n, 1)), kind, g('hatcol'), 0.4)
    if g('pack'): F.ring([(J[2][1] - 0.13, 0.11, 0.05, -0.165 * wide), (J[2][1] - 0.12, 0.145, 0.075, -0.175 * wide), (J[2][1] + 0.05, 0.15, 0.085, -0.18 * wide), (J[2][1] + 0.17, 0.135, 0.07, -0.17 * wide), (J[2][1] + 0.2, 0.09, 0.04, -0.16 * wide)], OWN, g('pack'), 2, 16, (True, True), 0.5)
    if g('bag'): h = J[7] + (J[7] - J[6]) * 0.35; q = F.ring([(h[1] - 0.34, 0.035, 0.15, h[2]), (h[1] - 0.33, 0.045, 0.165, h[2]), (h[1] - 0.13, 0.04, 0.155, h[2]), (h[1] - 0.11, 0.03, 0.14, h[2])], OWN, g('bag'), 7, 16, (True, True), 0.4); q['v'][:, 0] += h[0] + 0.0
    k = g('small')
    if k:   # a child: smaller, with a larger head and shorter legs
        for p in F.parts:
            q = p['v']; hd_ = p['w'][:, [3, 4]].sum(1)[:, None]; q[:] = q * k; q[:] = q + hd_ * (q - J[3] * k) * 0.34 * (q[:, 1:2] > J[3][1] * k - 0.02)
        J4 = J[4].copy(); J[:] = J * k; J[4] = J4 * k + (J4 - J[3] / k) * k * 0.34
    F.J = J; F.height = max(p['v'][:, 1].max() for p in F.parts); return F
def lambda_test(fn):
    class T:
        def __getitem__(s, i): return fn(int(i))
    return T()

WARDROBE = [   # name, body, what is worn
    ('suit', 'm', dict(face=0, top='jacket', legs='trousers', hair='side', tie=(0.28, 0.03, 0.04), bag=(0.06, 0.035, 0.02))),
    ('tee', 'm', dict(face=1, top='tee', sleeve='short', legs='jeans', hair='short', beard=0.45, sneakers=1)),
    ('hoodie', 'm', dict(face=2, top='hoodie', legs='jeans', hair='curly', sneakers=1, wide=0.95, pack=(0.05, 0.07, 0.11))),
    ('worker', 'm', dict(face=3, top='shirt', legs='trousers', hair='crop', hat='helmet', hatcol=(0.85, 0.55, 0.02), vest=(0.95, 0.28, 0.02), boots=1, beard=0.25, wide=1.08)),
    ('elder', 'm', dict(face=4, top='tucked', sleeve='short', legs='trousers', hair='rim', wide=1.28)),
    ('dress', 'f', dict(face=0, top='dress', legs='dress', sleeve='short', hair='long', lips=(0.8, 0.32, 0.32), open=0.09)),
    ('office', 'f', dict(face=5, top='tucked', legs='skirt', length=0.42, hair='bun', bag=(0.2, 0.04, 0.04), lips=(0.82, 0.4, 0.4))),
    ('coat', 'f', dict(face=1, top='coat', legs='trousers', hair='bob', boots=1)),
    ('casual', 'f', dict(face=6, top='tee', sleeve='short', legs='jeans', hair='tail', sneakers=1, wide=1.05)),
    ('runner', 'f', dict(face=7, top='tee', sleeve='none', legs='shorts', hair='tail', sneakers=1, wide=0.95)),
    ('coat2', 'f', dict(face=2, top='coat', legs='trousers', hair='bob', boots=1)),
    ('office2', 'f', dict(face=3, top='tucked', legs='skirt', length=0.42, hair='bun', bag=(0.2, 0.04, 0.04), lips=(0.82, 0.4, 0.4))),
    ('police', 'm', dict(face=2, top='shirt', legs='trousers', hair='crop', hat='cap', hatcol=(0.012, 0.016, 0.035), boots=1, wide=1.06)),
    ('fire', 'm', dict(face=5, top='jacket', legs='trousers', hair='crop', hat='helmet', hatcol=(0.5, 0.02, 0.01), vest=(0.22, 0.17, 0.07), boots=1, wide=1.12)),
]

# ---- three levels of detail: Blender thins each part out; weights and colours go along
TRIS = (9000, 1700, 420)
def thin(p, ratio):
    me = bpy.data.meshes.new('p'); me.from_pydata([(q[0], -q[2], q[1]) for q in p['v']], [], [q for q in p['f']]); me.validate(); ob = bpy.data.objects.new('p', me); bpy.context.scene.collection.objects.link(ob)
    for i, n in enumerate(BONES):
        g = ob.vertex_groups.new(name=n)
        for j in np.nonzero(p['w'][:, i] > 0.004)[0]: g.add([int(j)], float(p['w'][j, i]), 'REPLACE')
    a = me.attributes.new('col', 'FLOAT_VECTOR', 'POINT'); a.data.foreach_set('vector', p['c'].astype(np.float32).ravel()); t = ob.modifiers.new('t', 'TRIANGULATE')
    if ratio < 1: m = ob.modifiers.new('d', 'DECIMATE'); m.ratio = ratio
    e = ob.evaluated_get(bpy.context.evaluated_depsgraph_get()); q = e.to_mesh(); n = len(q.vertices); v = np.empty(n * 3, np.float32); q.vertices.foreach_get('co', v); v = v.reshape(-1, 3); c = np.empty(n * 3, np.float32); q.attributes['col'].data.foreach_get('vector', c); w = np.zeros((n, 17))
    for vt in q.vertices:
        for g in vt.groups: w[vt.index, g.group] = g.weight
    nn = np.empty(n * 3, np.float32); q.vertices.foreach_get('normal', nn); nn = nn.reshape(-1, 3); t = np.array([tuple(f.vertices) for f in q.polygons], np.int32).reshape(-1, 3); e.to_mesh_clear(); bpy.data.objects.remove(ob); bpy.data.meshes.remove(me)
    return np.stack([v[:, 0], v[:, 2], -v[:, 1]], 1), np.stack([nn[:, 0], nn[:, 2], -nn[:, 1]], 1), t, c.reshape(-1, 3), w
def level(F, tris):
    cnt = [sum(len(q) - 2 for q in p['f']) for p in F.parts]; want = [c * p['share'] for c, p in zip(cnt, F.parts)]; k = tris / sum(want); V, N, T, C, W, K = [], [], [], [], [], []; o = 0
    for p, c in zip(F.parts, cnt):
        r = min(1, k * p['share'])
        if c * r < 6 or tris < 600 and p['share'] >= 3 or tris < 3000 and p['share'] >= 8: continue   # eyes, brows, mouth: from afar nobody sees them
        v, n, t, col, w = thin(p, r); V.append(v); N.append(n); T.append(t + o); C.append(col); W.append(w); K.append(np.full(len(v), p['kind'])); o += len(v)
    V, N, T, C, W, K = map(np.concatenate, (V, N, T, C, W, K)); order = np.argsort(-W, 1)[:, :4]; w4 = np.take_along_axis(W, order, 1); w4 /= np.maximum(w4.sum(1, keepdims=True), 1e-9); return V, N, T, C, K, order, w4

# ---- movements. Angles in degrees; pitch < 0 swings a hanging limb forward. Every clip has FR pictures; the lowest foot stands on the ground unless a clip says otherwise
FR = 32; u = np.arange(FR) / FR; two = 2 * np.pi
def curve(*pts):
    """a smooth periodic curve through (time, value)"""
    t = np.array([p[0] for p in pts]); a = np.array([p[1] for p in pts], float); q = np.linspace(0, 1, 256, endpoint=False); y = np.interp(q, np.append(t, 1 + t[0]), np.append(a, a[0]), period=None) if t[0] == 0 else np.interp(q, t, a, period=1); k = np.hanning(33); k /= k.sum(); y = np.convolve(np.concatenate([y[-32:], y, y[:32]]), k, 'same')[32:-32]; return np.interp(u, q, y)
def once(*pts): t = np.arange(FR) / (FR - 1); q = [p[0] for p in pts]; s = np.interp(t, q, [p[1] for p in pts]); k = np.array([1, 2, 3, 2, 1.]) / 9; return np.convolve(np.pad(s, 2, mode='edge'), k, 'valid')
half = lambda a: np.roll(a, FR // 2)
def clips():
    C = {}; Z = np.zeros(FR); down = 15   # an arm that hangs straight down has 22
    def clip(name, **k): d = {b: [Z, Z, Z] for b in BONES}; d['armL'] = [Z, Z, Z - down]; d['armR'] = [Z, Z, Z + down]; d['foreL'] = [Z - 12, Z, Z - 8]; d['foreR'] = [Z - 12, Z, Z + 8]; d['ground'] = True; d['lift'] = Z; d['fwd'] = Z; [d.__setitem__(a, b) for a, b in k.items()]; C[name] = d
    s, c = np.sin(two * u), np.cos(two * u)
    clip('idle', spine=[1.2 * s, 1.5 * s, Z], chest=[-1.5 * s, Z, Z], head=[2 * np.sin(two * u + 1), 14 * np.sin(two * u), Z], armL=[2 * s, Z, Z - down], armR=[-2 * s, Z, Z + down], thighL=[Z - 2, Z, Z + 2], thighR=[Z + 2, Z, Z - 2], hips=[Z, Z, 1.2 * s])
    hip = curve((0, -26), (0.12, -22), (0.5, 14), (0.6, 8), (0.85, -30)); knee = curve((0, 4), (0.14, 17), (0.4, 5), (0.55, 28), (0.72, 62), (0.92, 8)); foot = curve((0, -8), (0.1, 4), (0.4, -10), (0.6, 22), (0.78, 0), (0.95, -10))
    clip('walk', thighL=[hip, Z, Z], thighR=[half(hip), Z, Z], shinL=[knee, Z, Z], shinR=[half(knee), Z, Z], footL=[foot, Z, Z], footR=[half(foot), Z, Z], hips=[Z + 1, 5 * c, 2.2 * s], spine=[Z + 1, -4 * c, -1.5 * s], chest=[Z, -5 * c, Z], head=[Z, 4 * c, Z], armL=[24 * c + 4, Z, Z - down], armR=[-24 * c + 4, Z, Z + down], foreL=[-18 + 10 * c, Z, Z - 8], foreR=[-18 - 10 * c, Z, Z + 8])
    rh = curve((0, -38), (0.2, 2), (0.36, 26), (0.5, 8), (0.75, -56), (0.9, -52)); rk = curve((0, 22), (0.12, 40), (0.34, 16), (0.5, 80), (0.62, 105), (0.8, 60), (0.93, 18)); rf = curve((0, -4), (0.15, -14), (0.36, 32), (0.6, 14), (0.9, -4)); air = 0.05 * np.maximum(0, np.cos(2 * two * (u - 0.44)))
    run = dict(thighL=[rh, Z, Z], thighR=[half(rh), Z, Z], shinL=[rk, Z, Z], shinR=[half(rk), Z, Z], footL=[rf, Z, Z], footR=[half(rf), Z, Z], hips=[Z + 7, 8 * c, 2 * s], spine=[Z + 5, -7 * c, Z], chest=[Z + 3, -8 * c, Z], head=[Z - 10, 6 * c, Z], lift=air)
    clip('run', **run, armL=[42 * c + 8, Z, Z - down + 2], armR=[-42 * c + 8, Z, Z + down - 2], foreL=[-82 + 12 * c, Z, Z - 14], foreR=[-82 - 12 * c, Z, Z + 14])
    clip('panic', **run, armL=[-150 + 22 * s, Z, Z + 6 + 10 * c], armR=[-150 - 22 * s, Z, Z - 6 + 10 * c], foreL=[-34 + 26 * np.sin(2 * two * u), Z, Z], foreR=[-34 - 26 * np.sin(2 * two * u), Z, Z])
    clip('stare', chest=[-6 + s, Z, Z], spine=[Z - 5, Z, Z], neck=[Z - 10, Z, Z], head=[-22 + 2 * s, 5 * np.sin(two * u + 2), Z], thighL=[Z - 6, Z, Z + 3], thighR=[Z + 7, Z, Z - 3], armL=[Z - 8, Z, Z - down + 14], armR=[Z - 6, Z, Z + down - 14], foreL=[Z - 30, Z, Z], foreR=[Z - 30, Z, Z])
    clip('film', chest=[-4 + s, Z, Z], neck=[Z - 6, Z, Z], head=[-10 + s, Z, Z], armR=[-78 + 2 * s, Z - 8, Z + 24], foreR=[-62 + s, Z, Z + 16], armL=[-66 + 2 * s, Z + 18, Z - 22], foreL=[-78 + s, Z, Z - 22], thighL=[Z - 4, Z, Z + 2], thighR=[Z + 4, Z, Z - 2])
    clip('point', chest=[Z - 3, 10 + 2 * s, Z], head=[Z - 12, 12 * np.sin(two * u), Z], neck=[Z - 5, Z, Z], armR=[-112 + 4 * s, Z, Z + 8], foreR=[Z - 6, Z, Z + 10], armL=[-20 + 3 * s, Z, Z - 14], foreL=[Z - 70, Z, Z - 20], thighL=[Z - 8, Z, Z + 3], thighR=[Z + 6, Z, Z - 2])
    clip('cower', hips=[Z + 18, Z, Z], spine=[Z + 22, Z, 1.5 * np.sin(3 * two * u)], chest=[Z + 20, Z, Z], neck=[Z + 12, Z, Z], head=[Z + 14, 3 * np.sin(4 * two * u), Z], thighL=[Z - 112, Z, Z + 10], thighR=[Z - 100, Z, Z - 10], shinL=[Z + 128, Z, Z], shinR=[Z + 122, Z, Z], footL=[Z - 24, Z, Z], footR=[Z - 30, Z, Z], armL=[-142 + 3 * np.sin(4 * two * u), Z, Z + 2], armR=[-142 - 3 * np.sin(4 * two * u), Z, Z - 2], foreL=[Z - 108, Z, Z - 36], foreR=[Z - 108, Z, Z + 36])
    t1 = once((0, 0), (0.35, 0.35), (0.6, 1), (1, 1)); kn = once((0, 10), (0.3, 70), (0.6, 40), (1, 8))
    clip('fall', hips=[82 * t1, 6 * t1, Z], spine=[once((0, 5), (0.4, 14), (1, 2)), Z, Z], chest=[once((0, 5), (0.4, 10), (1, -4)), Z, Z], head=[once((0, 0), (0.5, -30), (1, -8)), 34 * t1, Z], thighL=[once((0, -20), (0.3, -50), (1, 2)), Z, Z + 4], thighR=[once((0, 20), (0.3, -20), (1, -14)), Z, Z - 8], shinL=[kn, Z, Z], shinR=[once((0, 30), (0.4, 80), (1, 34)), Z, Z], footL=[once((0, 0), (1, 38)), Z, Z], footR=[once((0, 0), (1, 38)), Z, Z], armL=[once((0, -20), (0.4, -120), (1, -150)), Z, once((0, -10), (1, 26))], armR=[once((0, -40), (0.4, -110), (1, -60)), Z, once((0, 10), (1, -30))], foreL=[once((0, -30), (0.5, -20), (1, -60)), Z, Z], foreR=[once((0, -30), (0.5, -30), (1, -74)), Z, Z], body=True)
    q = 6 * np.sin(two * u)
    clip('fly', hips=[Z, Z, Z], spine=[-14 + q, 8 * s, Z], chest=[-10 + q, Z, 6 * c], head=[-16 + 2 * q, Z, 8 * s], armL=[-70 + 34 * s, Z, Z + 34], armR=[-50 - 34 * c, Z, Z - 40], foreL=[-34 + 20 * c, Z, Z], foreR=[-44 + 20 * s, Z, Z], thighL=[-34 + 26 * s, Z, Z + 14], thighR=[4 - 26 * c, Z, Z - 14], shinL=[52 + 24 * c, Z, Z], shinR=[40 + 24 * s, Z, Z], ground=False)
    clip('sit', hips=[Z - 4, Z, Z], spine=[Z + 6, Z, Z], head=[Z + 3 * s, 16 * np.sin(two * u), Z], thighL=[Z - 84, Z, Z + 5], thighR=[Z - 86, Z, Z - 5], shinL=[Z + 84, Z, Z], shinR=[Z + 88, Z, Z], armL=[Z - 26, Z, Z - 14], armR=[-26 + 3 * s, Z, Z + 14], foreL=[Z - 52, Z, Z - 14], foreR=[Z - 52, Z, Z + 14])
    clip('talk', chest=[1.5 * s, 4 * s, Z], head=[4 * np.sin(3 * two * u), 6 * s, Z], armR=[-26 + 8 * np.sin(2 * two * u), Z, Z + 16], foreR=[-78 + 16 * np.sin(3 * two * u), Z, Z - 6], armL=[Z - 6, Z, Z - 16], foreL=[-30 + 6 * s, Z, Z - 10], thighL=[Z - 4, Z, Z + 3], thighR=[Z + 5, Z, Z - 3])
    clip('drive', hips=[Z - 14, Z, Z], spine=[Z + 4, Z, Z], head=[Z + 8, 8 * s, Z], thighL=[Z - 72, Z, Z + 4], thighR=[Z - 72, Z, Z - 4], shinL=[Z + 58, Z, Z], shinR=[Z + 58, Z, Z], armL=[Z - 52, Z, Z - 16], armR=[Z - 52, Z, Z + 16], foreL=[Z - 40, Z, Z - 10], foreR=[Z - 40, Z, Z + 10])
    # somebody who hides: on one knee, looking about; and stooped, on bent legs (Survival)
    clip('crouch', hips=[Z + 6, Z, Z], spine=[Z + 16, Z, Z], chest=[14 + s, Z, Z], neck=[Z - 8, Z, Z], head=[Z - 16, 24 * np.sin(two * u), Z], thighL=[Z - 102, Z, Z + 8], thighR=[Z - 24, Z, Z - 5], shinL=[Z + 98, Z, Z], shinR=[Z + 112, Z, Z], footL=[Z - 2, Z, Z], footR=[Z + 34, Z, Z], armL=[-44 + s, Z, Z - 14], foreL=[Z - 58, Z, Z - 14], armR=[-22 + s, Z, Z + 12], foreR=[Z - 36, Z, Z + 6])
    ch, ck = 0.75 * hip - 44, 0.7 * knee + 50
    clip('creep', thighL=[ch, Z, Z + 3], thighR=[half(ch), Z, Z - 3], shinL=[ck, Z, Z], shinR=[half(ck), Z, Z], footL=[0.6 * foot - 8, Z, Z], footR=[0.6 * half(foot) - 8, Z, Z], hips=[Z + 12, 6 * c, 2 * s], spine=[Z + 20, -5 * c, Z], chest=[Z + 14, -5 * c, Z], neck=[Z - 10, Z, Z], head=[Z - 24, 4 * c, Z], armL=[14 * c - 22, Z, Z - 16], armR=[-14 * c - 22, Z, Z + 16], foreL=[Z - 62, Z, Z - 14], foreR=[Z - 62, Z, Z + 14])
    return C
def rot(x, y, z):
    x, y, z = np.radians(x), np.radians(y), np.radians(z); X = np.array([[1, 0, 0], [0, math.cos(x), -math.sin(x)], [0, math.sin(x), math.cos(x)]]); Y = np.array([[math.cos(y), 0, math.sin(y)], [0, 1, 0], [-math.sin(y), 0, math.cos(y)]]); Zm = np.array([[math.cos(z), -math.sin(z), 0], [math.sin(z), math.cos(z), 0], [0, 0, 1]]); return Y @ X @ Zm
CYCLE = {'walk': 1.25, 'run': 3.2, 'panic': 3.2}   # metres a whole cycle takes in the game: core/Street/Crowd.cs and game/Street/Guests.cs say the same
def bake(F, C):
    """17 matrices of 3 rows for every picture of every clip: rows of the picture = clip * FR + frame"""
    J = F.J; out = np.zeros((len(C) * FR, 17, 3, 4), np.float32); V, _, _, _, _, bi, bw = F.levels[2]; stride = {}
    lean = lambda a, b: math.degrees(math.atan2(J[b][0] - J[a][0], J[a][1] - J[b][1])); hang = {5: 22 - lean(5, 7), 8: -22 - lean(8, 10), 11: -lean(11, 13), 14: -lean(14, 16)}   # the scans stand with arms and legs apart
    def pose(d):
        out_ = np.zeros((FR, 17, 4, 4))
        for k in range(FR):
            M = np.zeros((17, 4, 4))
            for i, b in enumerate(BONES): R = np.eye(4); R[:3, :3] = rot(*(a[k] for a in d[b])) @ rot(0, 0, hang.get(i, 0)); R[:3, 3] = J[i] - R[:3, :3] @ J[i]; M[i] = R if i == 0 else M[PARENT[i]] @ R
            if d['ground']: P = np.einsum('vb,vbij,vj->vi', bw, M[bi], np.c_[V, np.ones(len(V))]); M[:, 1, 3] += d['lift'][k] - P[:, 1].min()
            out_[k] = M
        return out_
    def planted(M, flies, who=False):
        """How far the sole that stands goes back from each picture to the next, and whether anything stands at all. A foot on its way forward does not stand, even if its toes come lower."""
        spots = np.stack([(M[:, f] @ np.array([J[f][0], 0.02, J[f][2] + dz, 1.0]))[:, 1:3] for f in (13, 16) for dz in (-0.04, 0.03, 0.10, 0.16)], 1); on = np.roll(spots, -1, 0); low = (spots[..., 0] + on[..., 0] + 9 * (on[..., 1] > spots[..., 1])).argmin(1); r = np.arange(FR)
        res = (on - spots)[r, low, 1], np.maximum(spots[r, low, 0], on[r, low, 0]) < (0.045 if flies else 9)   # one who walks always has a foot on the ground
        return (*res, np.where(low < 4, 13, 16)) if who else res
    for ci, (name, d) in enumerate(C.items()):
        M = pose(d)
        if name in CYCLE:   # no gliding: the swing of the legs is made as wide as the way the game walks in a cycle, what is left is taken up by the body going a little faster and slower
            want = -CYCLE[name] / FR; wide = 1.0
            for _ in range(7):
                go, on = planted(M, name != 'walk'); wide *= float(np.clip(want / go[on].mean(), 0.8, 1.25)); e = dict(d)
                for b in ('thighL', 'thighR'): h = d[b][0]; e[b] = [h.mean() + (h - h.mean()) * wide, d[b][1], d[b][2]]
                M = pose(e)
            flies = name != 'walk'; turn = {13: np.zeros(FR), 16: np.zeros(FR)}; r = np.arange(FR)
            for _ in range(10):   # the leg that stands turns at the hip until its sole keeps to the ground; on the way forward it comes back to its own swing
                go, on, foot = planted(M, flies, True)
                for f in turn:
                    stand = on & (foot == f); err = np.zeros(FR); known = np.zeros(FR, bool)
                    for k0 in r[stand & ~np.roll(stand, 1)]:
                        k, run, sum_ = k0, [k0], [0.0]
                        while stand[k % FR] and len(run) < FR: sum_.append(sum_[-1] + go[k % FR] - want); k += 1; run.append(k)
                        if len(run) < 4: continue
                        sum_ = np.array(sum_) - np.mean(sum_); err[np.array(run) % FR] = sum_; known[np.array(run) % FR] = True
                    if known.any(): at = r[known]; err = np.interp(r, np.r_[at - FR, at, at + FR], np.tile(err[known], 3))
                    turn[f] += np.degrees(err / 0.85) * 0.8
                t = dict(e); [t.__setitem__(b, [e[b][0] + turn[f], e[b][1], e[b][2]]) for b, f in (('thighL', 13), ('thighR', 16))]; M = pose(t)
            shift = np.abs(np.r_[turn[13], turn[16]]).max()
            slip = np.abs(planted(M, name != 'walk')[0][on] - want).max() * 1000; print(F.name, name, 'swing x%.2f, hips turn by up to %.1f degrees more, sole slips at most %.1f mm a picture, stands in %d of %d' % (wide, shift, slip, on.sum(), FR))
        out[ci * FR:ci * FR + FR] = M[:, :, :3]; stride[name] = CYCLE.get(name, 0.0)
    return out, stride

def main():
    global BODY, JOINT, WEIGHT
    BODY = {'m': body('GEO-body_male_realistic'), 'f': body('GEO-body_female_realistic')}; [bpy.data.objects.remove(o) for o in list(bpy.data.objects)]; JOINT = {k: joints(b) for k, b in BODY.items()}
    for k in JOINT: print(k, {b: tuple(float(x) for x in JOINT[k][i].round(3)) for i, b in enumerate(BONES)})
    WEIGHT = {k: weigh(BODY[k], JOINT[k]) for k in BODY}; C = clips(); figs = []
    for name, sex, look in WARDROBE: F = dress(name, sex, look); F.levels = [level(F, t) for t in TRIS]; F.moves, F.stride = bake(F, C); figs.append(F); print(name, 'height %.2f' % F.height, 'triangles', [len(l[2]) for l in F.levels], 'points', [len(l[0]) for l in F.levels], 'stride walk %.2f run %.2f' % (F.stride['walk'], F.stride['run']))
    with open(OUT + '/people.bin', 'wb') as o:   # 'DMP1', figures, levels, then per figure: name, height, walk and run stride, and per level: points, triangles, arrays
        o.write(b'DMP1' + struct.pack('<ii', len(figs), 3))
        for F in figs:
            n = F.name.encode(); o.write(struct.pack('<i', len(n)) + n + struct.pack('<fff', F.height, F.stride['walk'], F.stride['run']))
            for V, N, T, c, K, bi, bw in F.levels:
                w8 = np.round(bw * 255).astype(int); w8[:, 0] += 255 - w8.sum(1); col = np.c_[np.clip(np.sqrt(np.clip(c, 0, 4) / 4) * 255, 0, 255), K * 16 + 8]   # colours: square root of a quarter
                o.write(struct.pack('<ii', len(V), len(T))); [o.write(a.tobytes()) for a in (V.astype('<f4'), N.astype('<f4'), col.astype(np.uint8), bi.astype(np.uint8), w8.astype(np.uint8), T[:, ::-1].astype('<i4'))]   # Godot's front is clockwise
    m = np.stack([F.moves for F in figs]); m.astype('<f2').tofile(OUT + '/people_moves.bin'); print('moves', m.shape, list(C)); open(OUT + '/people.txt', 'w').write('clips ' + ' '.join(C) + '\nframes %d bones 17\nfigures ' % FR + ' '.join(F.name for F in figs) + '\n')
    if len(sys.argv) > 3: preview(figs, C, sys.argv[3])

def preview(figs, C, path):
    sc = bpy.context.scene; bpy.context.scene.view_settings.exposure = 0.0; sc.render.engine = 'CYCLES'; sc.cycles.samples = 24; sc.cycles.use_denoising = False; tint = {SKIN: (0.62, 0.4, 0.3), TOP: (0.12, 0.22, 0.4), LEGS: (0.06, 0.08, 0.14), SHOE: (0.09, 0.07, 0.06), HAIR: (0.07, 0.04, 0.025), OWN: (1, 1, 1), SECOND: (0.75, 0.75, 0.75)}; order = list(C); pose = sys.argv[4].split(',') if len(sys.argv) > 4 else ['walk']; lod = int(sys.argv[5]) if len(sys.argv) > 5 else 0
    for i, F in enumerate(figs):
        V, N, T, c, K, bi, bw = F.levels[lod]; k = order.index(pose[i % len(pose)]) * FR + (i * 5 + 3) % FR; P = np.einsum('vb,vbij,vj->vi', bw, F.moves[k][bi], np.c_[V, np.ones(len(V))]); me = bpy.data.meshes.new(F.name); me.from_pydata([(p[0] + i * 0.85, -p[2], p[1]) for p in P], [], T.tolist()); me.shade_smooth(); a = me.color_attributes.new('c', 'FLOAT_COLOR', 'POINT'); col = np.array([tint[q] for q in K]) * c; a.data.foreach_set('color', np.c_[np.clip(col, 0, 1), np.ones(len(V))].astype(np.float32).ravel()); ob = bpy.data.objects.new(F.name, me); sc.collection.objects.link(ob)
        mt = bpy.data.materials.new(F.name); mt.use_nodes = True; n = mt.node_tree.nodes.new('ShaderNodeVertexColor'); n.layer_name = 'c'; mt.node_tree.links.new(n.outputs[0], mt.node_tree.nodes['Principled BSDF'].inputs['Base Color']); me.materials.append(mt)
    w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (0.5, 0.6, 0.75, 1); L = bpy.data.lights.new('s', 'SUN'); L.energy = 3; lo = bpy.data.objects.new('s', L); lo.rotation_euler = (0.8, 0.25, 0.5); sc.collection.objects.link(lo); n = len(figs); cam = bpy.data.cameras.new('c'); cam.type = 'ORTHO'; cam.ortho_scale = n * 0.85; co = bpy.data.objects.new('c', cam); co.location = ((n - 1) * 0.425, -6, 0.92); co.rotation_euler = (math.pi / 2, 0, 0); sc.collection.objects.link(co); sc.camera = co; sc.render.resolution_x = 2000; sc.render.resolution_y = int(2000 / (n * 0.85) * 2.1); sc.render.filepath = path; sc.view_settings.view_transform = 'Standard'; bpy.ops.render.render(write_still=True)
main()
