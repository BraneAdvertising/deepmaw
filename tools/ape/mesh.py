"""The game mesh of one form: skin (head and body from one closed surface), stones, teeth, gums, tongue, eyes, lids, fur cards; three levels of detail and one atlas.
python mesh.py <form> <out.npz>"""
import sys, numpy as np, bpy, bmesh, time, pickle
sys.path.insert(0, __file__.rsplit('/', 1)[0]); import ape, sdf, parts, os
from sdf import *
from scipy.spatial import cKDTree
V = lambda *p: np.array(p, float)
FUR_V = .1875      # the strip of the atlas (its top in glTF coordinates) that holds the hair

def to_bl(name, v, f, uv=None):
    m = bpy.data.meshes.new(name); m.from_pydata([tuple(map(float, q)) for q in v], [], [tuple(map(int, q)) for q in f]); m.polygons.foreach_set('use_smooth', np.ones(len(m.polygons), bool)); o = bpy.data.objects.new(name, m); bpy.context.collection.objects.link(o)
    if uv is not None: m.uv_layers.new(name='uv').data.foreach_set('uv', np.asarray(uv, np.float32).ravel())
    return o
def tri(o, uv=False):
    d = o.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh(); d.calc_loop_triangles(); v = np.empty(len(d.vertices) * 3, np.float32); d.vertices.foreach_get('co', v); f = np.empty(len(d.loop_triangles) * 3, np.int32); d.loop_triangles.foreach_get('vertices', f); out = [v.reshape(-1, 3), f.reshape(-1, 3)]
    if uv: l = np.empty(len(f), np.int32); d.loop_triangles.foreach_get('loops', l); u = np.empty(len(d.loops) * 2, np.float32); d.uv_layers[0].data.foreach_get('uv', u); out.append(u.reshape(-1, 2)[l].reshape(-1, 3, 2))
    return out
def fewer(v, f, n, keep=None, uv=None):
    """decimate to n triangles; keep (0 .. 1 per vertex): where the detail stays"""
    if len(f) <= n: return [v, f] + ([uv] if uv is not None else [])
    o = to_bl('t', v, f, uv); m = o.modifiers.new('d', 'DECIMATE'); m.ratio = n / len(f)
    if keep is not None:
        g = o.vertex_groups.new(name='w'); q = np.round(1 - keep, 1)
        for x in np.unique(q): g.add([int(i) for i in np.where(q == x)[0]], float(x), 'REPLACE')
        m.vertex_group = 'w'; m.vertex_group_factor = 1.0
    r = tri(o, uv is not None); bpy.data.objects.remove(o); return r
def vnorm(v, f):
    n = np.zeros_like(v, float); c = np.cross(v[f[:, 1]] - v[f[:, 0]], v[f[:, 2]] - v[f[:, 0]])
    for i in range(3): np.add.at(n, f[:, i], c)
    return n / (np.linalg.norm(n, axis=1, keepdims=True) + 1e-12)
def sphere(c, r, nu, nv, z0=0.0, z1=np.pi, front=(0, 0, 1)):
    """grid of a ball round its viewing axis; z0 .. z1 the polar angles used"""
    X = frame(front); t, p = np.meshgrid(np.linspace(z0, z1, nv), np.linspace(0, 2 * np.pi, nu, endpoint=False), indexing='ij'); q = np.stack([np.sin(t) * np.cos(p), np.sin(t) * np.sin(p), np.cos(t)], -1).reshape(-1, 3) @ X; f = []
    for i in range(nv - 1):
        for k in range(nu): a, b = i * nu + k, i * nu + (k + 1) % nu; f += [(a, a + nu, b + nu), (a, b + nu, b)]
    f = np.array(f); v = c + q * r; ar = np.linalg.norm(np.cross(v[f[:, 1]] - v[f[:, 0]], v[f[:, 2]] - v[f[:, 0]]), axis=1); return v, f[ar > 1e-9]
def lid(c, r, fwd, a0, a1, n=9, m=5):
    """an eyelid: a strip of a ball between two pitch angles (radians above the line of sight), hinged at the corners of the eye"""
    X = frame(fwd); v, f = [], []
    for i in range(m):
        p = a0 + (a1 - a0) * i / (m - 1)
        for k in range(n): y = np.radians(-88 + 176 * k / (n - 1)); q = V(np.sin(y), np.cos(y) * np.sin(p), np.cos(y) * np.cos(p)); v.append(c + (q @ X) * r)
    for i in range(m - 1):
        for k in range(n - 1): a = i * n + k; f += [(a, a + 1, a + n + 1), (a, a + n + 1, a + n)]
    v, f = np.array(v), np.array(f); s = np.sign((np.cross(v[f[:, 1]] - v[f[:, 0]], v[f[:, 2]] - v[f[:, 0]]) * (v[f[:, 0]] - c)).sum()); return v, f if s > 0 else f[:, ::-1]

BUDGET = {'skin': ([9000, 9400, 15500, 16500], [3300, 3400, 5600, 6000], [850, 850, 900, 950]), 'cards': ([3800, 3800, 7800, 8200], [700, 700, 1350, 1500], [0, 0, 0, 0])}
# the engine version: up to 60k triangles near for the titans, half of that for the young
BIG = {'skin': ([11500, 11800, 25000, 25500], [6000, 6200, 8600, 9000], [1100, 1100, 1300, 1400]), 'cards': ([9200, 9200, 12400, 12600], [1500, 1500, 3000, 3200], [0, 0, 0, 0])}
if os.environ.get('APE_BIG'): BUDGET = BIG
def make(i, log=print):
    a = ape.AGE[i]; t0 = time.time(); J, F = ape.whole(a, 12.0, .0070); hv, hf = F.mesh(); hd = J['head']; g = ape.HEAD(a); log('sculpt', len(hf), round(time.time() - t0, 1))
    bpy.ops.wm.read_factory_settings(use_empty=True)
    q = (hv - hd) / g; face = np.exp(-(((q - V(0, .03, .27)) / V(.17, .17, .16)) ** 2).sum(1) * .9); hand = np.exp(-(np.linalg.norm(np.abs(hv * V(1, 1, 1)) * V(1, 1, 1) - np.abs(J['claws_L']), axis=1) / .17) ** 2); foot = .6 * np.exp(-(np.linalg.norm(np.abs(hv) * V(1, 1, 0) - np.abs(J['toe_L']) * V(1, 1, 0), axis=1) / .16) ** 2); keep = np.clip(np.maximum.reduce([face, .55 * hand, foot * (hv[:, 1] < .2)]), 0, .92)
    v, f = fewer(hv, hf, BUDGET['skin'][0][i], keep); log('skin', len(f), round(time.time() - t0, 1))
    tail = None
    if hasattr(F, 'tail'):
        TF = Field((-.55, -.1, -1.6), (.75, 1.3, .2), .010, mirror=False); TF.chain(list(F.tail[0]), list(F.tail[1]), .02); tail = TF.mesh()
    # the parts; head: faces cut from the same surface, so that no seam shows
    c = v[f].mean(1); qc = (c - hd) / g; ishead = (qc[:, 1] > -.27 - .5 * np.minimum(0, qc[:, 2] - .02)) & (qc[:, 2] > -.27) & (np.abs(qc[:, 0]) < .33) & (qc[:, 1] + .9 * qc[:, 2] > -.27); N = vnorm(v, f); P = []
    def add(name, mat, v, f, bone=None, uvs=1.0, n=None, **k): P.append(dict(name=name, mat=mat, v=np.asarray(v, float), f=np.asarray(f), bone=bone, uvs=uvs, n=n, **k))
    def cut(m): u = np.unique(f[m]); mp = np.zeros(len(v), int); mp[u] = np.arange(len(u)); return v[u], mp[f[m]], N[u], u
    vb, fb, nb, ub = cut(~ishead); vh, fh, nh, uh = cut(ishead); add('body_skin', 'skin', vb, fb, n=nb, src=ub); add('head_skin', 'skin', vh, fh, n=nh, src=uh, uvs=1.75)
    S = parts.Skin([(hv, hf)] + ([tail] if tail else []), J, a); bodyn = len(hv); hv = S.v; qh = (hv - hd) / g; S.part = ((qh[:, 1] > -.27) & (qh[:, 2] > -.10) & (np.abs(qh[:, 0]) < .30) & (qh[:, 1] + .9 * qh[:, 2] > -.12)).astype(int); S.free[:] = True
    if '_tail' in J:
        S.part[bodyn:] = 2; tv, tf = fewer(tail[0], tail[1], 420); add('tail', 'skin', tv, tf, n=vnorm(tv, tf), tail=True, uvs=.8)
    RK = parts.rocks(S); log('stones', len(RK), sum(len(r['f']) for r in RK)); BRK = {'cap': 'brk_crag', 'vent': 'brk_cinder', 'ulna': 'brk_spur'}; group = {}
    for r in RK:
        side = r['bone'][-2:] if r['bone'][-2] == '_' else ''; group.setdefault((BRK[r['name']] + side) if r['horn'] and r['name'] in BRK else {'cap': 'mantle', 'vent': 'ridge', 'ulna': 'bracer', 'fist': 'knuckles', 'brow': 'brow'}[r['name']] + side, []).append(r)
    for n, L in group.items():
        o = np.cumsum([0] + [len(r['v']) for r in L]); vv = np.concatenate([r['v'] for r in L]); ff = np.concatenate([r['f'] + o[k] for k, r in enumerate(L)]); sid = np.concatenate([np.full(len(r['v']), k) for k, r in enumerate(L)]); cc = np.array([r['c'] for r in L]); nn = np.array([r['n'] for r in L])
        add(n, 'hard', vv, ff, L[0]['bone'], .9, sid=sid, sc=cc, sn=nn)
        if n.startswith('brk'):      # the broken state: stumps with a slanted break
            h = ((vv - cc[sid]) * nn[sid]).sum(1); lim = np.array([np.percentile(h[sid == k], 100) for k in range(len(L))]) * .30; v2 = vv - nn[sid] * np.maximum(0, h - lim[sid] * (1 + .35 * vnoise(vv * 14, 3)))[:, None]; add(n + '_broken', 'hard', v2, ff, L[0]['bone'], .5, sid=sid, sc=cc, sn=nn)
    T = {}
    for n, b, tv, tf in ape.mouth(a, 12.0): T.setdefault('teeth' if n[:2] in ('to', 'ca') and n != 'tongue' else n, []).append((b, tv, tf))
    for n, L in T.items():
        if n != 'teeth': tv, tf = fewer(np.asarray(L[0][1], float), L[0][2], {'tongue': 420}.get(n, 460) // (1 if i > 1 else 2)); add(n, 'mouth', tv, tf, L[0][0], 1.0); continue
        o = np.cumsum([0] + [len(x[1]) for x in L]); add('teeth', 'hard', np.concatenate([x[1] for x in L]), np.concatenate([x[2] + o[k] for k, x in enumerate(L)]), [x[0] for x in L for _ in x[1]], 1.5)
    r = ape.EYE(a)[1] * g; ev, ef, lv, lf, side = [], [], [], [], []
    for s, S_ in ((1, 'L'), (-1, 'R')):
        e = J['eye_' + S_]; x, y = sphere(e, r, 14 if i > 1 else 12, 7 if i > 1 else 6, 0, np.pi * .62, unit(V(s * .16, -.02, 1))); add('eye_' + S_, 'eye', x, y, 'eye_' + S_, 2.6)
        for up in (1, -1): x, y = lid(e, r * 1.10, unit(V(s * .22, 0, 1)), np.radians(100 * up), np.radians((16 if up > 0 else -34)), 7, 3); add('lid_%s%s' % ('u' if up > 0 else 'd', S_), 'skin', x, y, 'head', 1.2, lid=(e, r * 1.10, s, up))
    # ---- one atlas
    lay(P); log('uv', round(time.time() - t0, 1))
    FC = parts.cards(S, RK, BUDGET['cards'][0][i], seg=1); FC['mat'] = 'fur'; FC['name'] = 'fur'; log('tris', {p['name']: len(p['f']) for p in P}, len(FC['f']), 'total', sum(len(p['f']) for p in P if '_broken' not in p['name']) + len(FC['f']), round(time.time() - t0, 1))
    return dict(form=i, a=a, J=J, whole=(v, f), parts=P, fur=FC, stones=RK, field=dict(lo=F.lo, h=F.h, d=F.d), hv=hv, furry=parts.furry(S))
def lay(P):
    o = np.cumsum([0] + [len(p['v']) for p in P]); v = np.concatenate([p['v'] for p in P]); f = np.concatenate([p['f'] + o[k] for k, p in enumerate(P)]); s = np.repeat([p['uvs'] for p in P], [len(p['f']) for p in P]); ob = to_bl('all', v, f); bpy.context.view_layer.objects.active = ob; ob.select_set(True); ob.data.uv_layers.new(name='uv')
    bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.smart_project(angle_limit=np.radians(68), island_margin=.001, area_weight=.4, correct_aspect=False); bpy.ops.uv.select_all(action='SELECT'); bpy.ops.uv.average_islands_scale(); bpy.ops.object.mode_set(mode='OBJECT')
    L = ob.data.uv_layers[0].data; u = np.empty(len(L) * 2, np.float32); L.foreach_get('uv', u); u = u.reshape(-1, 3, 2) * s[:, None, None]; L.foreach_set('uv', u.astype(np.float32).ravel())
    bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.select_all(action='SELECT'); bpy.ops.uv.pack_islands(rotate=True, scale=True, margin_method='FRACTION', margin=.0016, shape_method='CONCAVE'); bpy.ops.object.mode_set(mode='OBJECT'); L = ob.data.uv_layers[0].data; u = np.empty(len(L) * 2, np.float32); L.foreach_get('uv', u); u = u.reshape(-1, 3, 2); k = 0
    u[..., 1] *= 1 - FUR_V            # Blender's v runs up: the hair takes the top strip
    for p in P: p['uv'] = u[k:k + len(p['f'])]; k += len(p['f'])
    bpy.data.objects.remove(ob)
if __name__ == '__main__': import rig; pickle.dump(rig.rig(make(int(sys.argv[1]))), open(sys.argv[2], 'wb'))
