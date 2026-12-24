"""A finer engine copy of a monster that already exists: python finer.py <species> <form> <out dir that holds kaiju/>     then: python tools/port/kaiju_maps.py <out dir>
Every vertex he has stays where it is, bones, names, shapes (morphs) and maps too. New are vertices in the middle of edges whose surface curves away from the straight line (rounder outline, never across a hard edge, never in the mouth),
and pictures of twice the size with what the small ones have no room for: pores, fine wrinkles, scratches, worn rims and darker seams of the scales, uneven wetness. That detail is laid in the space of the body, so it has no seams."""
import sys, os, io, json, struct, shutil, time, numpy as np
from concurrent.futures import ProcessPoolExecutor
from PIL import Image
from scipy.ndimage import gaussian_filter, distance_transform_edt
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE + '/../ape'); from sdf import vnoise
Image.MAX_IMAGE_PIXELS = None; CT = {5120: np.int8, 5121: np.uint8, 5122: np.int16, 5123: np.uint16, 5125: np.uint32, 5126: np.float32}; NC = dict(SCALAR=1, VEC2=2, VEC3=3, VEC4=4, MAT4=16); BUDGET = 58500
unitv = lambda x: x / (np.linalg.norm(x, axis=-1, keepdims=True) + 1e-20); ss = lambda a, b, x: (lambda t: t * t * (3 - 2 * t))(np.clip((x - a) / (b - a), 0, 1))
class Glb:
    def __init__(s, f):
        b = open(f, 'rb').read(); n = struct.unpack('<I', b[12:16])[0]; s.j = json.loads(b[20:20 + n]); s.d = b[28 + n:]; s.new = {}
    def view(s, i): v = s.j['bufferViews'][i]; return s.d[v.get('byteOffset', 0):][:v['byteLength']]
    def get(s, i):
        if i in s.new: return s.new[i]
        a = s.j['accessors'][i]; t, c, n = CT[a['componentType']], NC[a['type']], a['count']; x = np.zeros((n, c), t)
        if 'bufferView' in a:
            v = s.j['bufferViews'][a['bufferView']]; st = v.get('byteStride', 0) or c * t().itemsize; o = v.get('byteOffset', 0) + a.get('byteOffset', 0); x = np.ndarray((n, c), t, s.d, o, (st, t().itemsize)).copy()
        if 'sparse' in a:
            q = a['sparse']; k = np.frombuffer(s.view(q['indices']['bufferView']), CT[q['indices']['componentType']], q['count'], q['indices'].get('byteOffset', 0)); x[k] = np.frombuffer(s.view(q['values']['bufferView']), t, q['count'] * c, q['values'].get('byteOffset', 0)).reshape(-1, c)
        return x
    def set(s, i, x): s.new[i] = x
    def write(s, f, images):
        """changed accessors get views of their own; all others keep theirs; a view nobody uses any more is dropped"""
        j = s.j; out, views = bytearray(), []; to = {}
        def put(b, **k):
            while len(out) % 4: out.append(0)
            views.append(dict(buffer=0, byteOffset=len(out), byteLength=len(b), **k)); out.extend(b); return len(views) - 1
        def old(i):
            if i not in to: to[i] = put(s.view(i), **{k: v for k, v in j['bufferViews'][i].items() if k in ('byteStride', 'target')})
            return to[i]
        for i, a in enumerate(j['accessors']):
            if i in s.new:
                x = s.new[i]
                if a['type'] == 'SCALAR' and a['componentType'] == 5123 and x.max() > 65534: x = x.astype(np.uint32); a['componentType'] = 5125
                [a.pop(k, None) for k in ('sparse', 'byteOffset')]; a['count'] = len(x); nz = np.where(np.any(x != 0, 1))[0]
                if a['type'] == 'VEC3' and a.get('_shape') and len(nz) < .6 * len(x):
                    a.pop('bufferView', None)
                    if not len(nz): nz = np.array([0])
                    a['sparse'] = dict(count=len(nz), indices=dict(bufferView=put(nz.astype(np.uint32).tobytes()), componentType=5125), values=dict(bufferView=put(x[nz].tobytes())))
                else: a['bufferView'] = put(x.tobytes())
                if 'min' in a: a['min'], a['max'] = x.min(0).tolist(), x.max(0).tolist()
            else:
                if 'bufferView' in a: a['bufferView'] = old(a['bufferView'])
                if 'sparse' in a: a['sparse']['indices']['bufferView'] = old(a['sparse']['indices']['bufferView']); a['sparse']['values']['bufferView'] = old(a['sparse']['values']['bufferView'])
            a.pop('_shape', None)
        for i in j.get('images', []): i['bufferView'] = put(images[i['name']]) if i['name'] in images else old(i['bufferView'])
        while len(out) % 4: out.append(0)
        j['bufferViews'] = views; j['buffers'] = [dict(byteLength=len(out))]; t = json.dumps(j, separators=(',', ':')).encode(); t += b' ' * (-len(t) % 4)
        open(f, 'wb').write(struct.pack('<4sII', b'glTF', 2, 28 + len(t) + len(out)) + struct.pack('<I4s', len(t), b'JSON') + t + struct.pack('<I4s', len(out), b'BIN\0') + out)

def meshes(g):
    """the finest level: per mesh its attributes, shapes and triangles by material"""
    L = []
    for m in g.j['meshes']:
        if not m.get('name', '').endswith('_LOD0') or '_broken' in m['name']: continue
        P = m['primitives']; A = P[0]['attributes']; assert all(p['attributes'] == A and p.get('targets') == P[0].get('targets') for p in P), m['name']
        L.append(dict(name=m['name'], A=A, T=P[0].get('targets', []), prim=P, a={k: g.get(i) for k, i in A.items()}, t=[{k: g.get(i) for k, i in t.items()} for t in P[0].get('targets', [])], f=[g.get(p['indices']).reshape(-1, 3).astype(np.int64) for p in P], mat=[g.j['materials'][p['material']]['name'] for p in P]))
    return L
def edges(M):
    """the edges of a mesh with the way their middle has to go to lie on the curve"""
    p, n = M['a']['POSITION'].astype(float), unitv(M['a']['NORMAL'].astype(float)); _, w = np.unique(np.round(p, 5), axis=0, return_inverse=True); w = w.ravel(); N = np.zeros((w.max() + 1, 3)); np.add.at(N, w, n); N = unitv(N); hard = np.zeros(len(N), bool); hard[w[(n * N[w]).sum(1) < .94]] = True
    for f, m in zip(M['f'], M['mat']):
        if m in ('mouth', 'throat_glow', 'eye'): hard[w[f.ravel()]] = True
    F = np.concatenate(M['f']); E = np.unique(np.sort(np.concatenate([F[:, [0, 1]], F[:, [1, 2]], F[:, [2, 0]]]), 1), axis=0); a, b = E.T; d = p[b] - p[a]; na, nb = N[w[a]], N[w[b]]
    q = -((d * na).sum(1, keepdims=True) * na - (d * nb).sum(1, keepdims=True) * nb) / 8; ln = np.linalg.norm(d, axis=1, keepdims=True); q *= np.minimum(1, .14 * ln / (np.linalg.norm(q, axis=1, keepdims=True) + 1e-12)); q[hard[w[a]] | hard[w[b]]] = 0; q[(na * nb).sum(1) < .2] = 0
    return E, q, w
def split(M, E, q, lim):
    s = np.linalg.norm(q, axis=1) * (1.6 if M['name'].startswith('head') else 1) > lim
    if not s.any(): return 0
    n0 = len(M['a']['POSITION']); a, b = E[s].T; key = {(int(x), int(y)): n0 + i for i, (x, y) in enumerate(E[s])}
    for k, x in M['a'].items():
        if k == 'JOINTS_0': continue
        if k == 'WEIGHTS_0':
            J = M['a']['JOINTS_0']; scale = np.iinfo(x.dtype).max if x.dtype.kind == 'u' else 1.0; nj, nw = np.zeros((len(a), 4), J.dtype), np.zeros((len(a), 4))
            for i, (u, v) in enumerate(zip(a, b)):
                d = {}
                for r in (u, v):
                    for jj, ww in zip(J[r], x[r]): d[int(jj)] = d.get(int(jj), 0) + float(ww) / scale / 2
                top = sorted(d.items(), key=lambda t: (-t[1], t[0]))[:4]; tot = sum(t[1] for t in top) or 1
                for c, (jj, ww) in enumerate(top): nj[i, c] = jj; nw[i, c] = ww / tot
            if scale != 1: nw = np.round(nw * scale); nw[:, 0] += scale - nw.sum(1)
            M['a']['JOINTS_0'] = np.concatenate([J, nj]); M['a'][k] = np.concatenate([x, nw.astype(x.dtype)]); continue
        y = (x[a].astype(float) + x[b]) / 2
        if k == 'POSITION': y += q[s]
        if k == 'NORMAL': y = unitv(y)
        if k == 'TANGENT': y = np.concatenate([unitv(y[:, :3]), x[a][:, 3:]], 1)
        M['a'][k] = np.concatenate([x, (np.round(y) if x.dtype.kind in 'ui' else y).astype(x.dtype)])
    for t in M['t']:
        for k, x in t.items(): t[k] = np.concatenate([x, ((x[a] + x[b]) / 2).astype(x.dtype)])
    add = 0; P = M['a']['POSITION']
    for i, f in enumerate(M['f']):
        out = []
        for t in f.tolist():
            m = [key.get((min(t[c], t[(c + 1) % 3]), max(t[c], t[(c + 1) % 3]))) for c in range(3)]; k = sum(x is not None for x in m)
            if k == 0: out.append(t)
            elif k == 3: out += [[t[0], m[0], m[2]], [m[0], t[1], m[1]], [m[2], m[1], t[2]], m]
            elif k == 1: c = next(c for c in range(3) if m[c] is not None); u, v, w = t[c], t[(c + 1) % 3], t[(c + 2) % 3]; out += [[u, m[c], w], [m[c], v, w]]
            else:
                c = next(c for c in range(3) if m[c] is None); u, v, w = t[c], t[(c + 1) % 3], t[(c + 2) % 3]; x, y = m[(c + 1) % 3], m[(c + 2) % 3]; out.append([x, w, y])
                out += [[u, v, x], [u, x, y]] if np.linalg.norm(P[u] - P[x]) < np.linalg.norm(P[v] - P[y]) else [[u, v, y], [v, x, y]]
        add += len(out) - len(f); M['f'][i] = np.array(out, np.int64)
    return add
def rounder(L, extra):
    """two rounds; in each the edges that lie furthest from their curve first, as many as the triangles left allow"""
    import copy
    n0 = extra
    for part in (.62, 1.0):
        E = [edges(M) for M in L]; lo, hi = 0.0, max(float(np.linalg.norm(q, axis=1).max(initial=0)) for _, q, _ in E) * 1.6; want = extra * part
        count = lambda lim: 2 * sum(int((np.linalg.norm(q, axis=1) * (1.6 if M['name'].startswith('head') else 1) > lim).sum()) for M, (_, q, _) in zip(L, E))
        for _ in range(40): mid = (lo + hi) / 2; lo, hi = (mid, hi) if count(mid) > want else (lo, mid)
        got = sum(split(M, e, q, hi) for M, (e, q, _) in zip(L, E)); extra -= got; print('edges further from their curve than', round(hi * 1000, 3), 'thousandths: +', got, 'triangles', flush=True)
    return n0 - extra

def raster(L, R):
    """texel -> triangle and barycentric weights (rows run down, as in the picture)"""
    uv = np.concatenate([(M['a']['TEXCOORD_0'] / (65535.0 if M['a']['TEXCOORD_0'].dtype == np.uint16 else 1.0))[np.concatenate(M['f'])] for M in L]) * R - .5; tid = np.full((R, R), -1, np.int32); bar = np.zeros((R, R, 2), np.float32)
    for k, (a, b, c) in enumerate(uv):
        lo = np.maximum(np.floor(np.minimum(np.minimum(a, b), c)).astype(int), 0); hi = np.minimum(np.ceil(np.maximum(np.maximum(a, b), c)).astype(int), R - 1); d = (b[0] - a[0]) * (c[1] - a[1]) - (c[0] - a[0]) * (b[1] - a[1])
        if abs(d) < 1e-9 or np.any(hi < lo): continue
        x = np.arange(lo[0], hi[0] + 1)[None]; y = np.arange(lo[1], hi[1] + 1)[:, None]; w1 = ((x - a[0]) * (c[1] - a[1]) - (c[0] - a[0]) * (y - a[1])) / d; w2 = ((b[0] - a[0]) * (y - a[1]) - (x - a[0]) * (b[1] - a[1])) / d; m = (w1 >= -1e-4) & (w2 >= -1e-4) & (w1 + w2 <= 1.0001); q = np.s_[lo[1]:hi[1] + 1, lo[0]:hi[0] + 1]; tid[q][m] = k; bar[q][m] = np.stack([w1, w2], -1)[m]
    return tid, bar
def height(p, s):
    """fine relief in units of a texel: crossing wrinkles, pores, a grain; p in texels"""
    w = .6 * vnoise(p / 23, 5)[:, None]; r1 = 1 - np.abs(vnoise(p / V3(17, 11, 17) + w, 11)); r2 = 1 - np.abs(vnoise(p / V3(8, 8, 6) + 1.3 * w, 12)); return s[:, 0] * (-.95 * ss(.80, 1.0, r1) - .50 * ss(.74, 1.0, r2)) + s[:, 1] * (.42 * vnoise(p / 5.2, 13) + .16 * vnoise(p / 2.6, 14)) + s[:, 2] * -1.0 * ss(.93, 1.0, 1 - np.abs(vnoise(p / V3(9, 120, 30) + .5 * w, 15)))
V3 = lambda *a: np.array(a, float)
def chunk(a):
    p, t, b, s = a; h0 = height(p, s); e = .8; return np.stack([(height(p + t * e, s) - h0) / e, (height(p + b * e, s) - h0) / e], 1).astype(np.float32), h0.astype(np.float32), (vnoise(p / 90, 21) + .5 * vnoise(p / 37, 22)).astype(np.float32), vnoise(p / 3.1, 23).astype(np.float32)

def main(sp, i, out):
    t0 = time.time(); f = f'{HERE}/../../kaiju/{sp}/{sp}_f{i}.glb'; g = Glb(f); L = meshes(g); n = sum(len(x) for M in L for x in M['f']); old = [len(M['a']['POSITION']) for M in L]
    for a in {i for M in L for t in M['T'] for i in t.values()}: g.j['accessors'][a]['_shape'] = 1
    if i > 1: rounder(L, BUDGET - n)
    else: rounder(L, 30000 - n)
    print(sp, i, 'triangles', n, '->', sum(len(x) for M in L for x in M['f']), round(time.time() - t0, 1), flush=True)
    im = {x['name']: Image.open(io.BytesIO(g.view(x['bufferView']))).convert('RGB') for x in g.j['images']}; R0 = im['normal'].size[0]; R = 2 * R0; tid, bar = raster(L, R); I = np.where(tid >= 0); T = tid[I]; b = bar[I]; b = np.stack([1 - b.sum(1), b[:, 0], b[:, 1]], 1)
    o = np.cumsum([0] + [len(M['a']['POSITION']) for M in L]); F = np.concatenate([np.concatenate(M['f']) + o[k] for k, M in enumerate(L)])[T]; at = lambda k: np.concatenate([M['a'][k][:, :4].astype(np.float32) for M in L]); mix = lambda x: (x[F] * b[..., None]).sum(1); P, N, G = at('POSITION'), at('NORMAL'), at('TANGENT'); mat = np.concatenate([np.repeat(M['mat'], [len(x) for x in M['f']]) for M in L])[T]
    UV = np.concatenate([M['a']['TEXCOORD_0'] / (65535.0 if M['a']['TEXCOORD_0'].dtype == np.uint16 else 1.0) for M in L]); tri = np.concatenate([np.concatenate(M['f']) + o[k] for k, M in enumerate(L)]); c = lambda u, v: np.linalg.norm(np.cross(u, v), axis=1) if u.shape[1] == 3 else np.abs(u[:, 0] * v[:, 1] - u[:, 1] * v[:, 0]); den = c(UV[tri[:, 1]] - UV[tri[:, 0]], UV[tri[:, 2]] - UV[tri[:, 0]]); are = c(P[tri[:, 1]] - P[tri[:, 0]], P[tri[:, 2]] - P[tri[:, 0]])
    tex = float(np.median(np.sqrt(are / np.maximum(den, 1e-12))[T[::97]])) / R; print('a texel is', round(tex * 1000, 2), 'thousandths; painted', round(len(T) / R / R, 2), flush=True)
    p = mix(P) / tex; nn = unitv(mix(N)); tg = mix(G); w = np.sign(tg[:, 3:]); tt = unitv(tg[:, :3] - (tg[:, :3] * nn).sum(1, keepdims=True) * nn); bb = np.cross(nn, tt) * w
    amt = {'skin': (1.0, .8, .35), 'hard': (.25, .8, 1.1), 'mouth': (.45, .5, 0), 'throat_glow': (.3, .3, 0)} if sp != 'ferrox' else {m: (0, .22, .9) for m in ('skin', 'hard', 'armor')}      # metal has scratches and grain, no pores
    s = np.zeros((len(T), 3), np.float32)
    for k, x in amt.items(): s[mat == k] = x
    with ProcessPoolExecutor(4) as ex: q = list(ex.map(chunk, ((p[k:k + 400000], tt[k:k + 400000], bb[k:k + 400000], s[k:k + 400000]) for k in range(0, len(T), 400000))))
    dh, h, blot, grain = (np.concatenate(x) for x in zip(*q)); print('detail', round(time.time() - t0, 1), flush=True)
    up = lambda k, m=Image.LANCZOS: np.asarray(im[k].resize((R, R), m), np.float32) / 255
    # the relief: the old one, a little crisper, with the fine one laid over it
    nm = up('normal') * 2 - 1; nm[..., :2] += .45 * (nm[..., :2] - gaussian_filter(nm[..., :2], (1.6, 1.6, 0))); xy = nm[I][:, :2] / np.maximum(nm[I][:, 2:], .25) - .62 * dh * (s.max(1, keepdims=True) > 0); z = 1 / np.sqrt(1 + (xy ** 2).sum(1)); nm = unitv(nm); nm[I] = np.stack([xy[:, 0] * z, xy[:, 1] * z, z], 1)
    # rims and seams: how the surface bends, read from the relief (its y runs down the picture, like the rows)
    old_n = up('normal') * 2 - 1; div = np.gradient(gaussian_filter(old_n[..., 0], 1.5), axis=1) + np.gradient(gaussian_filter(old_n[..., 1], 1.5), axis=0); div /= np.percentile(np.abs(div[I]), 95); rim, seam = np.clip(div, 0, 1)[I], np.clip(-div, 0, 1)[I]; k = (np.isin(mat, ('skin', 'hard', 'armor'))).astype(np.float32)
    C = up('basecolor'); lin = C[I] ** 2.2; fine = np.clip(h, -1.6, .6); lin = lin * (1 + k * (.34 * rim - .34 * seam) + k * .20 * fine + (.05 * grain + .10 * k * blot))[:, None]; lum = lin.mean(1, keepdims=True); lin = lin + (k * rim * .10)[:, None] * (lum * np.array([.92, 1.0, 1.02]) * 1.4 - lin); C[I] = np.clip(lin, 0, 1) ** (1 / 2.2)
    # wetness: smooth on the crown of a scale, dull in the seam, in patches wet and dry
    O = up('orm'); ro = O[I][:, 1]; wet = ss(-.35, .55, blot); ro = ro + k * (.10 * seam - .06 * rim - .15 * wet + .07 * (1 - wet) + .05 * grain - .06 * np.minimum(fine, 0)); O[I + (np.full(len(T), 1),)] = np.clip(ro, .16, 1); O[I + (np.full(len(T), 0),)] = np.clip(O[I][:, 0] * (1 - .22 * k * seam), 0, 1)
    ok = tid >= 0; idx = distance_transform_edt(~ok, return_distances=False, return_indices=True); near = distance_transform_edt(~ok) < 12
    small = sp != 'deepmaw' and R > 2048      # only the hero is stored at 4096; the others are painted at that size and stored at half of it
    def webp(x, q): x = np.where((near & ~ok)[..., None], x[tuple(idx)], x); fo = io.BytesIO(); o_ = Image.fromarray(np.clip(x * 255 + .5, 0, 255).astype(np.uint8)); (o_.resize((R // 2, R // 2), Image.BOX) if small else o_).save(fo, 'WEBP', quality=q, method=5); return fo.getvalue()
    half = np.asarray(Image.fromarray((np.clip(O, 0, 1) * 255 + .5).astype(np.uint8)).resize((R0, R0), Image.BOX), np.float32) / 255; ok2 = ok
    fo = io.BytesIO(); Image.fromarray((half * 255 + .5).astype(np.uint8)).save(fo, 'WEBP', quality=88, method=5); pics = dict(basecolor=webp(C, 86), normal=webp(nm * .5 + .5, 88), orm=fo.getvalue())
    for M in L:
        for k, a in M['A'].items(): g.set(a, M['a'][k])
        for t, x in zip(M['T'], M['t']): [g.set(a, x[k]) for k, a in t.items()]
        for q_, x in zip(M['prim'], M['f']): g.set(q_['indices'], x.reshape(-1, 1).astype(CT[g.j['accessors'][q_['indices']]['componentType']] if len(M['a']['POSITION']) < 65535 else np.uint32))
    d = f'{out}/kaiju/{sp}'; os.makedirs(d, exist_ok=True); g.write(f'{d}/{sp}_f{i}.glb', pics); shutil.copy(f.replace('.glb', '_maps.webp'), d); print(sp, i, 'MB', round(os.path.getsize(f'{d}/{sp}_f{i}.glb') / 1e6, 1), {k: len(v) // 1000 for k, v in pics.items()}, round(time.time() - t0, 1), flush=True)
if __name__ == '__main__': main(sys.argv[1], int(sys.argv[2]), sys.argv[3])
