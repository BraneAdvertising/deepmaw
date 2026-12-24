"""Writes one form as GLB (plain glTF 2.0; EXT_texture_webp only) with its side maps, and its entry for game.json / manifest.json.
python glb.py <dir with m<form>.pkl and maps> <form> <kaiju dir>"""
import sys, os, json, struct, pickle, hashlib, io, numpy as np
sys.path.insert(0, __file__.rsplit('/', 1)[0]); import mesh, rig, ape
from scipy.spatial import cKDTree
from PIL import Image
FUR_V = mesh.FUR_V
def anchors(J, a, k):
    g = ape.HEAD(a); hd, c = J['head'], J['chest']; L = lambda x, y: float(x + (y - x) * a); V = lambda *p: np.array(p, float)
    return {k_: (b, p) for k_, b, p in [('anchor_chest', 'chest', c + V(0, -.04, L(.33, .50))), ('anchor_back', 'chest', c + V(0, L(.20, .34), L(-.24, -.34))), ('anchor_mouth', 'head', hd + V(0, -.085, .385) * g), ('anchor_throat', 'head', hd + V(0, -.07, .12) * g), ('anchor_eye_L', 'head', J['eye_L'] + V(0, 0, .03)), ('anchor_eye_R', 'head', J['eye_R'] + V(0, 0, .03)), ('anchor_foot_L', 'foot_L', J['toe_L'] * V(1, 0, 1) + V(0, 0, -.05)), ('anchor_foot_R', 'foot_R', J['toe_R'] * V(1, 0, 1) + V(0, 0, -.05)), ('anchor_hand_L', 'hand_L', J['claws_L'] * V(1, 0, 1) + V(0, .02, .05)), ('anchor_hand_R', 'hand_R', J['claws_R'] * V(1, 0, 1) + V(0, .02, .05)), ('anchor_vent_1', 'x_chg_vent_L', J['x_chg_vent_L'] + V(0, .06, -.12)), ('anchor_vent_2', 'x_chg_vent_R', J['x_chg_vent_R'] + V(0, .06, -.12))]}
class Bin:
    def __init__(s): s.b = bytearray(); s.views, s.acc = [], []
    def view(s, d, target=None):
        while len(s.b) % 4: s.b.append(0)
        v = dict(buffer=0, byteOffset=len(s.b), byteLength=len(d)); s.b += d
        if target: v['target'] = target
        s.views.append(v); return len(s.views) - 1
    def add(s, A, ct, ty, target=None, mm=False, norm=False):
        A = np.ascontiguousarray(A); q = dict(bufferView=s.view(A.tobytes(), target), componentType=ct, count=len(A), type=ty)
        if norm: q['normalized'] = True
        if mm: q['min'] = [float(x) for x in np.atleast_1d(A.min(0))]; q['max'] = [float(x) for x in np.atleast_1d(A.max(0))]
        s.acc.append(q); return len(s.acc) - 1
    def sparse(s, D):
        D = D.astype(np.float32); i = np.where(np.any(D != 0, 1))[0]; q = dict(componentType=5126, count=len(D), type='VEC3', min=[float(x) for x in D.min(0)], max=[float(x) for x in D.max(0)])
        if len(i): q['sparse'] = dict(count=len(i), indices=dict(bufferView=s.view(i.astype(np.uint16).tobytes()), componentType=5123), values=dict(bufferView=s.view(D[i].tobytes())))
        s.acc.append(q); return len(s.acc) - 1
def lods(M):
    """render meshes per level: list of (name, lod, material, dict v n t uv f ji jw morph)"""
    i = M['form']; out = []; import paint
    def level(p, n, keep=None):
        v, f, uv = mesh.fewer(p['v'], p['f'], n, keep, p['uv']); N = mesh.vnorm(v, f); at = cKDTree(p['v']).query(v)[1]; q = dict(p, v=v, f=f, uv=uv, n=p['n'][at] if p['mat'] == 'skin' else N); r = paint.bakeframe(q, q['n']); s = at[r['src']]; return r, s
    B1, B2 = mesh.BUDGET['skin'][1][i], mesh.BUDGET['skin'][2][i]; tot = sum(len(p['f']) for p in M['parts'] if p['name'] in ('head_skin', 'body_skin'))
    for p in M['parts']:
        nm, mat = p['name'], p['mat']; brk = nm.startswith('brk'); mo = p.get('morph', {})
        def put(l, r, s, morph=True): out.append((nm, l, mat, dict(r, ji=p['ji'][s], jw=p['jw'][s], morph={k: d[s] for k, d in mo.items()} if morph else {})))
        put(0, p['rv'], p['rv']['src'])
        if nm in ('head_skin', 'body_skin'):
            put(1, *level(p, int(B1 * (.47 if nm == 'head_skin' else .57)), None)); put(2, *level(p, int(len(p['f']) / tot * B2), None), False)
        elif nm.startswith('lid'): put(1, p['rv'], p['rv']['src'])
        elif 'sid' in p:
            put(1, *level(p, max(12, int(len(p['f']) * .55))))
            if not nm.endswith('_broken') and not brk and nm[:5] != 'brow': put(2, *level(p, max(12, int(len(p['f']) * .10))), False)
        else: put(1, *level(p, max(40, int(len(p['f']) * (.5 if nm == 'teeth' else .45)))));  nm.startswith('eye') and put(2, *level(p, 24), False)
    q = M['fur']; uv = q['vuv'].copy(); uv[:, 1] = 1 - FUR_V + uv[:, 1] * FUR_V * .995 + .0004; per = q['per']; nc = len(q['v']) // per; T = np.zeros((len(q['v']), 4)); a = q['v'].reshape(nc, per, 3); t = a[:, 1] - a[:, 0]; t *= np.sign(uv.reshape(nc, per, 2)[:, 1, 0] - uv.reshape(nc, per, 2)[:, 0, 0])[:, None]; t = np.repeat(t, per, 0); t -= (t * q['n']).sum(1, keepdims=True) * q['n']; T[:, :3] = t / (np.linalg.norm(t, axis=1, keepdims=True) + 1e-9); up = np.repeat(a[:, 2] - a[:, 0], per, 0); T[:, 3] = np.where((np.cross(q['n'], T[:, :3]) * up).sum(1) < 0, -1, 1)
    for l in (0, 1):
        n = nc if l == 0 else mesh.BUDGET['cards'][1][i]; w = 1.0 if l == 0 else (nc / n) ** .36; v = q['v'].reshape(nc, per, 3)[:n].copy(); c = (v[:, 0::2] + v[:, 1::2]) / 2; v[:, 0::2] = c + (v[:, 0::2] - c) * w; v[:, 1::2] = c + (v[:, 1::2] - c) * w
        fc = q['f'][q['f'][:, 0] < n * per]; keep = slice(0, n * per)
        if l:      # one straight strip per card on the lighter level
            o = np.arange(n)[:, None] * per; f2 = np.concatenate([np.stack([o[:, 0] + j for j in t_], 1) for t_ in ((0, 1, per - 1), (0, per - 1, per - 2))]); cr = np.cross(v.reshape(-1, 3)[f2[:, 1]] - v.reshape(-1, 3)[f2[:, 0]], v.reshape(-1, 3)[f2[:, 2]] - v.reshape(-1, 3)[f2[:, 0]]); fl = (cr * q['n'][f2[:, 0]]).sum(1) < 0; f2[fl] = f2[fl][:, ::-1]; fc = f2
        out.append(('fur', l, 'fur', dict(v=v.reshape(-1, 3), n=q['n'][keep], t=T[keep], uv=uv[keep], f=fc, ji=q['ji'][keep], jw=q['jw'][keep], morph={})))
    return out
JOIN = {'mantle_L': 'mantle', 'mantle_R': 'mantle', 'ridge_L': 'ridge', 'ridge_R': 'ridge', 'bracer_L': 'bracers', 'bracer_R': 'bracers', 'knuckles_L': 'knuckles', 'knuckles_R': 'knuckles', 'gum_upper': 'gums', 'gum_lower': 'gums', 'eye_L': 'eyes', 'eye_R': 'eyes', 'brow': 'ridge', 'tail': 'body_skin'}
def join(L):
    G = {}
    for n, l, m, r in L: n = 'head_skin' if n.startswith('lid') else JOIN.get(n, n); G.setdefault((n, l, m), []).append(r)
    out = []
    for (n, l, m), rs in G.items():
        o = np.cumsum([0] + [len(r['v']) for r in rs]); ks = sorted({k for r in rs for k in r['morph']}); q = {k: np.concatenate([r[k] for r in rs]) for k in ('v', 'n', 't', 'uv', 'ji', 'jw')}; q['f'] = np.concatenate([r['f'] + o[i] for i, r in enumerate(rs)]); q['morph'] = {k: np.concatenate([r['morph'].get(k, np.zeros((len(r['v']), 3))) for r in rs]) for k in ks}; out.append((n, l, m, q))
    return out
def sane(n, t, v, f):
    """no normal or tangent without length: one such corner makes an invalid pixel, and the bloom makes a white square of it"""
    n, t = np.array(n, float), np.array(t, float); g = np.zeros_like(n); c = np.cross(v[f[:, 1]] - v[f[:, 0]], v[f[:, 2]] - v[f[:, 0]])
    for i in range(3): np.add.at(g, f[:, i], c)
    unit = lambda x: x / (np.linalg.norm(x, axis=1, keepdims=True) + 1e-30); bad = ~(np.linalg.norm(n, axis=1) > .5); g[np.linalg.norm(g, axis=1) < 1e-16] = (0, 1, 0); n[bad] = unit(g)[bad]; n = unit(n)
    tt = t[:, :3] - (t[:, :3] * n).sum(1, keepdims=True) * n; bad = ~(np.linalg.norm(tt, axis=1) > .05); side = np.where(np.abs(n[:, :1]) < .8, [[1., 0, 0]], [[0, 1., 0]]); tt[bad] = np.cross(n, side)[bad]; t[:, :3] = unit(tt); t[:, 3] = np.where(t[:, 3] < 0, -1, 1); return n, t
def write(M, L, maps, path, K, clip, minlod=0, cutoff=.42):
    P, Q = M['bones']; order = list(P); a = M['a']; B = Bin(); nodes = [dict(name='gormaul_f%d' % M['form'], children=[])]; idx = {}
    for b in P: idx[b] = len(nodes); nodes.append(dict(name=b, translation=[float(x) for x in np.round((Q[b] - (Q[P[b]] if P[b] else 0)) * K, 7)]))
    for b in P: nodes[idx[P[b]] if P[b] else 0].setdefault('children', []).append(idx[b])
    for n, (b, p) in anchors(M['J'], a, K).items(): nodes[idx[b]].setdefault('children', []).append(len(nodes)); nodes.append(dict(name=n, translation=[float(x) for x in np.round((p - Q[b]) * K, 7)]))
    ib = np.tile(np.eye(4, dtype=np.float32), (len(P), 1, 1)); 
    for i, b in enumerate(P): ib[i, 3, :3] = -np.round(Q[b] * K, 7)
    skin = dict(joints=[idx[b] for b in P], skeleton=idx['root'], inverseBindMatrices=B.add(ib.reshape(-1, 16), 5126, 'MAT4')); MN = ['skin', 'hard', 'mouth', 'eye', 'fur']; meshes = []; tri = [0, 0, 0]; T = {}
    for n, l, m, r in L:
        if l < minlod: continue
        r['n'], r['t'] = sane(r['n'], r['t'], r['v'], r['f'])
        if '_broken' not in n: tri[l] += len(r['f'])
        w = np.round(r['jw'] * 65535).astype(int); w[np.arange(len(w)), np.argmax(w, 1)] += 65535 - w.sum(1); at = dict(POSITION=B.add((r['v'] * K).astype(np.float32), 5126, 'VEC3', 34962, True), NORMAL=B.add(r['n'].astype(np.float32), 5126, 'VEC3', 34962), TANGENT=B.add(r['t'].astype(np.float32), 5126, 'VEC4', 34962), TEXCOORD_0=B.add(np.stack([r['uv'][:, 0], 1 - r['uv'][:, 1]], 1).astype(np.float32), 5126, 'VEC2', 34962), JOINTS_0=B.add(np.where(w > 0, r['ji'], 0).astype(np.uint8), 5121, 'VEC4', 34962), WEIGHTS_0=B.add(w.astype(np.uint16), 5123, 'VEC4', 34962, norm=True)); pr = dict(attributes=at, indices=B.add(r['f'].astype(np.uint16).reshape(-1), 5123, 'SCALAR', 34963), material=MN.index(m)); nm = f'{n}_LOD{l}'; me = dict(name=nm, primitives=[pr])
        assert len(r['v']) < 65536
        if r['morph']: ks = list(r['morph']); pr['targets'] = [dict(POSITION=B.sparse(r['morph'][k] * K)) for k in ks]; me['weights'] = [0.0] * len(ks); me['extras'] = dict(targetNames=ks); T[nm] = ks
        meshes.append(me); nodes[0]['children'].append(len(nodes)); nodes.append(dict(name=nm, mesh=len(meshes) - 1, skin=0, extras=dict(lod=l, initiallyVisible=bool(l == minlod and '_broken' not in n))))
    img = [B.view(maps[k]) for k in ('basecolor', 'normal', 'orm', 'emissive')]; mats = []
    for m in MN:
        q = dict(name=m, pbrMetallicRoughness=dict(baseColorTexture=dict(index=0), metallicRoughnessTexture=dict(index=2)), normalTexture=dict(index=1), occlusionTexture=dict(index=2), emissiveTexture=dict(index=3), emissiveFactor=[1, 1, 1])
        if m == 'fur': q.update(alphaMode='MASK', alphaCutoff=cutoff, doubleSided=True)
        mats.append(q)
    an = dict(name='rom_test', samplers=[], channels=[]); ti = B.add(np.arange(len(clip['keys']), dtype=np.float32) * clip['secondsPerKey'], 5126, 'SCALAR', None, True); used = sorted({b for p in clip['poses'].values() for b in p if b in idx})
    for b in used:
        qs = []
        for k in clip['keys']: r = clip['poses'].get(k, {}).get(b); qs.append(quat(r))
        an['samplers'].append(dict(input=ti, output=B.add(np.array(qs, np.float32), 5126, 'VEC4'), interpolation='LINEAR')); an['channels'].append(dict(sampler=len(an['samplers']) - 1, target=dict(node=idx[b], path='rotation')))
    g = dict(asset=dict(version='2.0', generator='tools/ape'), scene=0, scenes=[dict(nodes=[0])], extensionsUsed=['EXT_texture_webp'], extensionsRequired=['EXT_texture_webp'], nodes=nodes, skins=[skin], meshes=meshes, materials=mats, textures=[dict(sampler=0, extensions=dict(EXT_texture_webp=dict(source=i))) for i in range(4)], samplers=[dict(magFilter=9729, minFilter=9987, wrapS=10497, wrapT=10497)], images=[dict(name=n, mimeType='image/webp', bufferView=v) for n, v in zip(('basecolor', 'normal', 'orm', 'emissive'), img)], animations=[an], accessors=B.acc, bufferViews=B.views, buffers=[dict(byteLength=len(B.b) + (-len(B.b)) % 4)])
    B.b += b'\0' * ((-len(B.b)) % 4); j = json.dumps(g, separators=(',', ':')).encode(); j += b' ' * ((-len(j)) % 4); d = struct.pack('<III', 0x46546C67, 2, 28 + len(j) + len(B.b)) + struct.pack('<II', len(j), 0x4E4F534A) + j + struct.pack('<II', len(B.b), 0x004E4942) + bytes(B.b); open(path, 'wb').write(d); return tri, T
def quat(r):
    if not r: return [0, 0, 0, 1]
    A = r[1] if r[0] == 'XYZ' else [r[1] * (r[0] == c) for c in 'xyz']; q = np.array([0, 0, 0, 1.])
    for i, d in enumerate(A): h = np.radians(d) / 2; b = np.array([np.sin(h) * (i == k) for k in range(3)] + [np.cos(h)]); q = np.array([*(q[3] * b[:3] + b[3] * q[:3] + np.cross(q[:3], b[:3])), q[3] * b[3] - q[:3] @ b[:3]])      # X, then Y, then Z in the turned frame
    return list(q)
NAMES = ['wounded_basecolor', 'wounded_normal', 'wounded_orm', 'wounded_emissive', 'charge_emissive', 'order']
def shrink(d, stem, R, q, qn):
    o = {}
    for k in ['basecolor', 'normal', 'orm', 'emissive'] + NAMES:
        im = Image.open(f'{d}/{stem}_{k}.png')
        if im.size[0] != R: im = im.resize((R, R), Image.LANCZOS)
        f = io.BytesIO(); im.save(f, 'WEBP', quality=qn if 'normal' in k else q, method=5, exact=True); o[k] = f.getvalue()
    return o
def main(d, i, kd):
    M = pickle.load(open(f'{d}/m{i}.pkl', 'rb')); stem = 'gormaul_f%d' % i; L = join(lods(M)); vs = np.concatenate([p['v'] for p in M['parts'] if p['mat'] == 'skin']); K = 2.3 / vs[:, 1].max(); low = vs[:, 1].min() * K; game, man = (json.load(open(f'{kd}/{f}')) for f in ('game.json', 'manifest.json')); G, F = game['characters']['gormaul']['forms'][i], man['characters']['gormaul']['forms'][i]; P, Q = M['bones']
    clip = dict(F['rom_test']); R = 1024 if i < 2 else 2048; mp = shrink(d, stem, R, 74, 78); tri, T = write(M, L, mp, f'{kd}/gormaul/{stem}.glb', K, clip); size = {stem + '.glb': os.path.getsize(f'{kd}/gormaul/{stem}.glb')}
    row = lambda m: b''.join(m[k] for k in NAMES)      # one file per form, js/kaijuAssets.js cuts it
    for k in NAMES: assert len(mp[k]) % 2 == 0 and 8 + struct.unpack('<I', mp[k][4:8])[0] == len(mp[k]); size[f'{stem}_{k}.webp'] = len(mp[k])
    open(f'{kd}/gormaul/{stem}_maps.webp', 'wb').write(row(mp))
    r2 = R // 2; ml = shrink(d, stem, r2, 72, 76); write(M, L, ml, f'{kd}/gormaul/{stem}_lo.glb', K, clip, 1); lo = os.path.getsize(f'{kd}/gormaul/{stem}_lo.glb')
    open(f'{kd}/gormaul/{stem}_lo_maps.webp', 'wb').write(row(ml)); lo += sum(len(ml[k]) for k in NAMES)
    rd = lambda p: [round(float(x), 7) for x in p]; B = {b: dict(parent=P[b], translation=rd((Q[b] - (Q[P[b]] if P[b] else 0)) * K), rotation=[0, 0, 0, 1], position=rd(Q[b] * K)) for b in P}; A = {n: dict(parent=b, position=rd(p * K), translation=rd((p - Q[b]) * K)) for n, (b, p) in anchors(M['J'], M['a'], K).items()}; mo = sorted({k for v in T.values() for k in v})
    allv = np.concatenate([r['v'] for n, l, m, r in L if l == 0]) * K; me = dict(lowest=round(float(low), 7), height=2.3, bodyLength=round(float((vs[:, 2].max() - vs[:, 2].min()) * K), 7)); have = {n + '_LOD%d' % l for n, l, *_ in L}
    for f in (G, F):
        f.update(triangles=tri, measurements=me, bones=B, anchors=A, morphTargets=mo, atlasResolution=R, totalBytes=sum(size.values()))
        for n, b in f['breakables'].items(): b['nodes'] = [x for x in (n + '_LOD0', n + '_LOD1') if x in have]; b['brokenNodes'] = [x for x in (n + '_broken_LOD0', n + '_broken_LOD1') if x in have]; assert b['nodes'] and b['brokenNodes'], n
    for f in (G, F):      # the crust opens along the new surfaces
        for st, (part, ax, d) in zip((0, 1, 2, 4), (('fist', 'tz', .026), ('ulna', 'tx', .050), ('cap', 'ty', .070), ('vent', 'ty', .090))): f['charge'][st]['bones'] = {'x_chg_%s_%s' % (part, s): [ax, d * (.55 + .45 * M['a']) * (m if ax == 'tx' else 1)] for s, m in (('L', 1), ('R', -1))}
    G['lo'].update(atlasResolution=r2, totalBytes=lo); F['targetsByMesh'] = T; F['bytes'] = size; F['sha256'] = {n: hashlib.sha256(mp[n[len(stem) + 1:-5]] if n.endswith('.webp') else open(f'{kd}/gormaul/{n}', 'rb').read()).hexdigest() for n in size}; F['bake'] = dict(source='Sculpted in code (tools/ape), maps computed per texel from the volume'); F['extraBones'].update({b: 'Tail of the young forms' if 'tail' in b else 'Thumb' if 'thumb' in b else 'Two fingers' for b in P if 'tail' in b or 'thumb' in b or 'finger' in b}); F['omittedMorphs'] = ['chg_2', 'chg_5', 'wound_open']
    for k in ('browserPreview', 'checks', 'validation'): F.pop(k, None)
    F['limitations'] = ['Surface clearance of the new model has not been swept; the figures of the old model do not apply.', 'Overlapping sections at attachment sites. Bind tangents retained on morphs.', 'Shared UV layout across LODs.']; F['rom_test'].pop('sampledClearance', None)
    for f, x in (('game.json', game), ('manifest.json', man)): json.dump(x, open(f'{kd}/{f}', 'w'), separators=(',', ':') if f == 'game.json' else None, indent=None if f == 'game.json' else 1)
    print(stem, 'tris', tri, 'bytes', size[stem + '.glb'], 'all', sum(size.values()), 'phone', lo, 'draws', [sum(1 for n, l, *_ in L if l == k and '_broken' not in n) for k in (0, 1, 2)], 'K', K)
if __name__ == '__main__': main(sys.argv[1], int(sys.argv[2]), sys.argv[3])
