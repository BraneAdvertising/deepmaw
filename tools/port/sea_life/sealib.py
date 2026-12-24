"""Makes game models of sea life out of free scans and models: one mesh with one material, three levels of detail on one skeleton, a swimming clip, sizes in metres.
Axes in Blender: nose +Y, up +Z, right side +X; that is nose -Z, up +Y in the GLB, the way Godot looks.
Steps: load -> weld, drop loose bits -> turn, scale, straighten -> reduce to LOD0 -> new UV -> colour, normal and position pictures taken from the fine model -> colours of a living animal -> skeleton + clip -> LOD1, LOD2 -> GLB."""
import bpy, math, os, sys, time
import numpy as np
from mathutils import Matrix, Vector, Quaternion

AX = {'+X': (1, 0, 0), '-X': (-1, 0, 0), '+Y': (0, 1, 0), '-Y': (0, -1, 0), '+Z': (0, 0, 1), '-Z': (0, 0, -1)}


def say(*a): print('   ', *a, flush=True)


def reset(threads=3):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    import addon_utils; addon_utils.enable('cycles'); addon_utils.enable('io_scene_gltf2')
    s = bpy.context.scene; s.render.engine = 'CYCLES'; s.render.threads_mode = 'FIXED'; s.render.threads = threads; s.view_settings.view_transform = 'Standard'; s.render.fps = 24; return s


def pick(o):
    bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active = o


def load(path, skip=(), frame=None):
    """Everything in the file as one mesh object in world space, in the pose the model was built in (or in the given frame of its own clip)."""
    bpy.ops.import_scene.gltf(filepath=path); sc = bpy.context.scene
    for o in sc.objects:
        if o.type == 'ARMATURE' and frame is None: o.data.pose_position = 'REST'
    if frame is not None: sc.frame_set(int(frame), subframe=frame % 1)
    dg = bpy.context.evaluated_depsgraph_get(); out = []
    for o in list(sc.objects):
        if o.type != 'MESH' or o.name.startswith('Icosphere') or any(s.lower() in o.name.lower() for s in skip) or any(m and any(s.lower() in m.name.lower() for s in skip) for m in o.data.materials): continue
        me = bpy.data.meshes.new_from_object(o.evaluated_get(dg), preserve_all_data_layers=True, depsgraph=dg); me.transform(o.matrix_world)
        if o.matrix_world.determinant() < 0: me.flip_normals()
        while len(me.uv_layers) > 1: me.uv_layers.remove(me.uv_layers[-1])
        if me.uv_layers: me.uv_layers[0].name = 'src'
        out.append(bpy.data.objects.new('src', me))
    for o in list(sc.objects): bpy.data.objects.remove(o)
    for a in list(bpy.data.actions): bpy.data.actions.remove(a)
    for o in out: sc.collection.objects.link(o); o.select_set(True)
    bpy.context.view_layer.objects.active = out[0]
    if len(out) > 1: bpy.ops.object.join()
    return bpy.context.view_layer.objects.active


def co(me):
    a = np.empty(len(me.vertices) * 3, np.float32); me.vertices.foreach_get('co', a); return a.reshape(-1, 3)


def put(me, a): me.vertices.foreach_set('co', np.ascontiguousarray(a, np.float32).ravel()); me.update()


def clean(o, parts=.01, weld=2e-5):
    """Welds the seams of a scan and drops loose bits (colour cubes, dust): keeps every piece with at least `parts` of the faces."""
    import bmesh
    from scipy.sparse import coo_matrix
    from scipy.sparse.csgraph import connected_components
    me = o.data; v = co(me); size = float((v.max(0) - v.min(0)).max()); q = np.round(v / (size * weld)).astype(np.int64); _, inv = np.unique(q, axis=0, return_inverse=True); inv = inv.ravel()
    e = np.empty(len(me.edges) * 2, np.int32); me.edges.foreach_get('vertices', e); e = inv[e].reshape(-1, 2); n = inv.max() + 1
    k, lab = connected_components(coo_matrix((np.ones(len(e), np.int8), (e[:, 0], e[:, 1])), shape=(n, n)), directed=False); vl = lab[inv]; cnt = np.bincount(vl, minlength=k); keep = cnt >= max(3, parts * len(v)); bad = ~keep[vl]
    bm = bmesh.new(); bm.from_mesh(me)
    if bad.any(): bm.verts.ensure_lookup_table(); bmesh.ops.delete(bm, geom=[bm.verts[i] for i in np.nonzero(bad)[0]], context='VERTS')
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=size * weld); bmesh.ops.dissolve_degenerate(bm, edges=bm.edges, dist=size * 1e-6); bm.to_mesh(me); bm.free(); say('pieces', k, 'kept', int(keep.sum()), 'faces', len(me.polygons))


def place(o, nose='-X', up='+Z', length=1., rot=(0, 0, 0), straight=0, span=None, straight_z=0):
    """Turns the model to nose +Y / up +Z, straightens a bent body, scales it to its length in metres; the origin lies in the middle of the body."""
    f = Vector(AX[nose]); u = Vector(AX[up]); r = f.cross(u); M = Matrix((r, f, u)); E = Matrix.Rotation(math.radians(rot[2]), 3, 'Z') @ Matrix.Rotation(math.radians(rot[1]), 3, 'Y') @ Matrix.Rotation(math.radians(rot[0]), 3, 'X')
    v = co(o.data) @ np.array(E @ M, np.float32).T; lo, hi = v.min(0), v.max(0); s = length / (span and max(hi - lo) or (hi[1] - lo[1])); v = (v - (lo + hi) / 2) * s
    for ax, deg in ((0, straight), (2, straight_z)):
        if not deg: continue
        y = v[:, 1]; b = np.linspace(y.min(), y.max(), 41); m = np.array([(.5 * (b[i] + b[i + 1]), np.median(v[(y >= b[i]) & (y < b[i + 1])][:, ax])) for i in range(40) if ((y >= b[i]) & (y < b[i + 1])).sum() > 20]); c = np.polyfit(m[:, 0], m[:, 1], int(deg)); v[:, ax] -= np.polyval(c, y); say('straightened by up to %.3f m' % np.abs(np.polyval(c, m[:, 0])).max())
    put(o.data, v); return s


def delete(o, bad):
    import bmesh
    bm = bmesh.new(); bm.from_mesh(o.data); bm.verts.ensure_lookup_table(); bmesh.ops.delete(bm, geom=[bm.verts[i] for i in np.nonzero(bad)[0]], context='VERTS'); bm.to_mesh(o.data); bm.free()


def base(o, sink=.02):
    """For what grows on the bottom: the origin at its foot, `sink` of its height under the ground."""
    v = co(o.data); z0 = np.quantile(v[:, 2], .01); v[:, 2] -= z0 + sink * (v[:, 2].max() - z0); v[:, :2] -= (v[:, :2].min(0) + v[:, :2].max(0)) / 2; put(o.data, v)


def lay_flat(o, L):
    """Turns a dish shaped thing so that it lies flat, the round side up; L across."""
    v = co(o.data); v = v - v.mean(0); _, _, V = np.linalg.svd(v[::max(1, len(v) // 20000)], full_matrices=False); V = V * np.sign(np.linalg.det(V)); v = v @ V.T; r = np.hypot(v[:, 0], v[:, 1]); mid = v[r < np.quantile(r, .3), 2].mean(); rim = v[r > np.quantile(r, .9), 2].mean()
    if mid < rim: v = v * [1, -1, -1]
    put(o.data, (v * L / np.ptp(v[:, 0])).astype(np.float32))


def thicket(o, L, n=8, spread=.2, tilt=30, size=(.6, 1.), seed=1, limit=36000):
    """A colony out of one branch: copies that lean outwards from one foot; L across."""
    import bpy
    rng = np.random.default_rng(seed); cut(o, limit); base(o, 0); v = co(o.data); foot = v[v[:, 2] < .06 * v[:, 2].max()].mean(0); v[:, :2] -= foot[:2]; out = []
    for i in range(n):
        q = dup(o, 'branch%d' % i); r = (i / n) ** .5; a = i * 2.39996; k = size[1] - (size[1] - size[0]) * r * rng.random(); t = math.radians(tilt) * r * (.7 + .5 * rng.random()); M = Matrix.Translation((math.cos(a) * r * spread * L, math.sin(a) * r * spread * L, 0)) @ Matrix.Rotation(a, 4, 'Z') @ Matrix.Rotation(t, 4, 'Y') @ Matrix.Rotation(rng.random() * 6.283, 4, 'Z') @ Matrix.Scale(k, 4); A = np.array(M); put(q.data, (v @ A[:3, :3].T + A[:3, 3]).astype(np.float32)); out.append(q)
    bpy.data.objects.remove(o); o = join(out); v = co(o.data); v[:, :2] -= (v[:, :2].min(0) + v[:, :2].max(0)) / 2; put(o.data, v * L / np.ptp(v[:, :2], axis=0).max()); return o


def subdivide(o, n=1):
    """Rounds a coarse model."""
    pick(o); m = o.modifiers.new('s', 'SUBSURF'); m.levels = m.render_levels = n; m.uv_smooth = 'PRESERVE_BOUNDARIES'; bpy.ops.object.modifier_apply(modifier=m.name)


def join(objs):
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs: o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]; bpy.ops.object.join(); return objs[0]


def grid(name, P, color=(.5, .5, .5), close=False):
    """A surface from rows of points P (rows, columns, 3); color one linear colour, or one for each point."""
    P = np.asarray(P, np.float32); r, c = P.shape[:2]; f = []
    for i in range(r - 1):
        for j in range(c if close else c - 1): k = (j + 1) % c; f.append((i * c + j, i * c + k, (i + 1) * c + k, (i + 1) * c + j))
    me = bpy.data.meshes.new(name); me.from_pydata(P.reshape(-1, 3).tolist(), [], f); o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o); m = bpy.data.materials.new(name); m.use_nodes = True; b = next(n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'); C = np.broadcast_to(np.asarray(color, np.float32), (r * c, 3)) if np.ndim(color) == 1 else np.asarray(color, np.float32).reshape(-1, 3)
    a = me.color_attributes.new('c', 'FLOAT_COLOR', 'POINT'); a.data.foreach_set('color', np.concatenate([C, np.ones((r * c, 1), np.float32)], 1).astype(np.float32).ravel()); n = m.node_tree.nodes.new('ShaderNodeVertexColor'); n.layer_name = 'c'; m.node_tree.links.new(n.outputs[0], b.inputs['Base Color']); me.materials.append(m); me.uv_layers.new(name='src'); return o


def tube(name, path, rad, color, sides=10, flat=1.):
    """A tube along `path` (n, 3) with radii `rad`; flat < 1 squeezes it from top to bottom."""
    path = np.asarray(path, np.float64); t = np.gradient(path, axis=0); t /= np.linalg.norm(t, axis=1, keepdims=True); up = np.array([0, 0, 1.]); r = np.cross(t, up); r /= np.maximum(np.linalg.norm(r, axis=1, keepdims=True), 1e-9); u = np.cross(r, t); a = np.linspace(0, 2 * np.pi, sides, endpoint=False); flat = np.broadcast_to(flat, len(path)); rad = np.asarray(rad)
    P = path[:, None] + (r[:, None] * np.cos(a)[None, :, None] + u[:, None] * (np.sin(a)[None] * flat[:, None])[..., None]) * rad[:, None, None]; C = np.asarray(color, np.float32); C = np.repeat(C[:, None], sides, 1) if C.ndim == 2 else C; return grid(name, P, C, close=True)


def close_up(o):
    """Fills the open ends of a tube or grid and turns all its faces outwards."""
    import bmesh
    bm = bmesh.new(); bm.from_mesh(o.data); e = [q for q in bm.edges if q.is_boundary]; bmesh.ops.holes_fill(bm, edges=e, sides=0) if e else None; bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.to_mesh(o.data); bm.free(); return o


def fewer(o, keep, small=60, seed=3):
    """Leaves only a part `keep` of the small loose sheets (tentacles, frills); big pieces stay."""
    from scipy.sparse import coo_matrix
    from scipy.sparse.csgraph import connected_components
    me = o.data; n = len(me.vertices); e = np.empty(len(me.edges) * 2, np.int32); me.edges.foreach_get('vertices', e); e = e.reshape(-1, 2); k, lab = connected_components(coo_matrix((np.ones(len(e), np.int8), (e[:, 0], e[:, 1])), shape=(n, n)), directed=False); c = np.bincount(lab, minlength=k); bad = (c < small) & (np.random.default_rng(seed).random(k) > keep); delete(o, bad[lab]); return o


def dup(o, name):
    p = o.copy(); p.data = o.data.copy(); p.name = name; p.data.name = name; bpy.context.scene.collection.objects.link(p); return p


def tris(o): return sum(len(p.vertices) - 2 for p in o.data.polygons)


def cut(o, n):
    """Reduces to about n triangles."""
    t = tris(o)
    if t <= n * 1.05: return o
    pick(o); m = o.modifiers.new('d', 'DECIMATE'); m.ratio = n / t; m.use_collapse_triangulate = True; bpy.ops.object.modifier_apply(modifier=m.name); return o


def remesh(o, voxel):
    """One closed skin around everything (for scans full of holes and overlapping sheets)."""
    pick(o); m = o.modifiers.new('r', 'REMESH'); m.mode = 'VOXEL'; m.voxel_size = voxel; bpy.ops.object.modifier_apply(modifier=m.name); return o


def smooth(o):
    o.data.polygons.foreach_set('use_smooth', np.ones(len(o.data.polygons), bool)); o.data.update()


def unwrap(o, angle=66, margin=.004):
    while o.data.uv_layers: o.data.uv_layers.remove(o.data.uv_layers[0])
    o.data.uv_layers.new(name='UVMap'); pick(o); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.uv.smart_project(angle_limit=math.radians(angle), island_margin=margin, area_weight=0., correct_aspect=True, scale_to_bounds=False); bpy.ops.object.mode_set(mode='OBJECT')


def base_input(mat):
    """(socket or value of the colour, socket of the alpha) of an imported material."""
    if not mat or not mat.node_tree: return None, None
    b = next((n for n in mat.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'), None)
    if b:
        c = b.inputs['Base Color']; a = b.inputs['Alpha']; e = b.inputs['Emission Color']
        if not c.is_linked and e.is_linked and max(c.default_value[:3]) < .02: c = e
        return (c.links[0].from_socket if c.is_linked else tuple(c.default_value)), (a.links[0].from_socket if a.is_linked else float(a.default_value))
    e = next((n for n in mat.node_tree.nodes if n.type == 'EMISSION'), None); t = next((n for n in mat.node_tree.nodes if n.type == 'TEX_IMAGE'), None)
    if e and e.inputs['Color'].is_linked: return e.inputs['Color'].links[0].from_socket, t.outputs['Alpha'] if t else 1.
    return (t.outputs['Color'], t.outputs['Alpha']) if t else ((.5, .5, .5, 1), 1.)


def as_emission(o, what):
    """Lets every material of the fine model shine its own colour (or alpha), so that a bake takes the bare colour."""
    if not o.data.materials: o.data.materials.append(bpy.data.materials.new('plain'))
    for i, m in enumerate(o.data.materials):
        if m is None: m = o.data.materials[i] = bpy.data.materials.new('plain')
        c, a = base_input(m)
        if m.node_tree is None: m.use_nodes = True
        nt = m.node_tree; em = nt.nodes.get('SL_E') or nt.nodes.new('ShaderNodeEmission'); em.name = 'SL_E'
        if 'SL_c' not in m: m['SL_c'] = 1
        s = c if what == 'color' else a
        for l in list(em.inputs['Color'].links): nt.links.remove(l)
        if s is None: em.inputs['Color'].default_value = (.5, .5, .5, 1) if what == 'color' else (1, 1, 1, 1)
        elif isinstance(s, (tuple, float)): em.inputs['Color'].default_value = s if isinstance(s, tuple) else (s, s, s, 1)
        else: nt.links.new(s, em.inputs['Color'])
        out = next(n for n in nt.nodes if n.type == 'OUTPUT_MATERIAL')
        if 'SL_s' not in nt.nodes.keys():
            r = nt.nodes.new('NodeReroute'); r.name = 'SL_s'
            if out.inputs[0].is_linked: nt.links.new(out.inputs[0].links[0].from_socket, r.inputs[0])
        nt.links.new(em.outputs[0], out.inputs[0])


def as_surface(o):
    for m in o.data.materials:
        nt = m.node_tree; r = nt.nodes['SL_s']; out = next(n for n in nt.nodes if n.type == 'OUTPUT_MATERIAL')
        if r.inputs[0].is_linked: nt.links.new(r.inputs[0].links[0].from_socket, out.inputs[0])


def bake(low, high, size, kind, ext, samples=1, margin=6):
    """One picture for `low`, taken from `high` (or from itself). kind: color, alpha, normal, pos (metres), dir (where the skin looks). Returns (h, w, 4) floats, row 0 at the bottom."""
    sc = bpy.context.scene; sc.cycles.samples = samples; sc.cycles.use_denoising = False; img = bpy.data.images.new('b_' + kind, size, size, alpha=False, float_buffer=True, is_data=True); img.colorspace_settings.name = 'Non-Color'
    m = bpy.data.materials.new('bk'); m.use_nodes = True; nt = m.node_tree; t = nt.nodes.new('ShaderNodeTexImage'); t.image = img; nt.nodes.active = t; low.data.materials.clear(); low.data.materials.append(m)
    if kind == 'thin':
        g = nt.nodes.new('ShaderNodeVertexColor'); g.layer_name = 'thin'; e = nt.nodes.new('ShaderNodeEmission'); nt.links.new(g.outputs[0], e.inputs[0]); nt.links.new(e.outputs[0], next(n for n in nt.nodes if n.type == 'OUTPUT_MATERIAL').inputs[0]); pick(low); bpy.ops.object.bake(type='EMIT', use_selected_to_active=False, margin=margin)
    elif kind in ('pos', 'dir'):
        g = nt.nodes.new('ShaderNodeNewGeometry'); e = nt.nodes.new('ShaderNodeEmission'); nt.links.new(e.outputs[0], next(n for n in nt.nodes if n.type == 'OUTPUT_MATERIAL').inputs[0])
        pick(low); a = nt.nodes.new('ShaderNodeVectorMath'); a.operation = 'ADD'; a.inputs[1].default_value = (50, 50, 50); nt.links.new(g.outputs['Position' if kind == 'pos' else 'Normal'], a.inputs[0]); nt.links.new(a.outputs[0], e.inputs[0]); bpy.ops.object.bake(type='EMIT', use_selected_to_active=False, margin=margin)
    else:
        if kind in ('color', 'alpha'): as_emission(high, kind)
        else: as_surface(high)
        bpy.ops.object.select_all(action='DESELECT'); high.select_set(True); low.select_set(True); bpy.context.view_layer.objects.active = low
        kw = dict(use_selected_to_active=True, cage_extrusion=ext, max_ray_distance=ext * 3, margin=margin, margin_type='EXTEND')
        if kind == 'ao': bpy.context.scene.world = bpy.data.worlds.new('w'); bpy.context.scene.world.light_settings.distance = max(low.dimensions) * .06; bpy.ops.object.bake(type='AO', **kw)
        elif kind == 'normal': bpy.ops.object.bake(type='NORMAL', normal_space='TANGENT', **kw)
        else: bpy.ops.object.bake(type='EMIT', **kw)
    a = np.empty(size * size * 4, np.float32); img.pixels.foreach_get(a); a = a.reshape(size, size, 4); bpy.data.images.remove(img); low.data.materials.clear(); bpy.data.materials.remove(m)
    if kind in ('pos', 'dir'): a = a - 50
    return a


def thickness(o, L):
    """How thin the animal is at each vertex, 1 thin (a fin) .. 0 thick, as a colour layer of the mesh."""
    from mathutils.bvhtree import BVHTree
    b = BVHTree.FromPolygons([v.co for v in o.data.vertices], [p.vertices[:] for p in o.data.polygons]); w = np.zeros(len(o.data.vertices), np.float32)
    for i, v in enumerate(o.data.vertices):
        h = b.ray_cast(v.co - v.normal * L * .0008, -v.normal, L * .2); w[i] = 1 - float(ss(.016, .036, (h[3] or L * .2) / L)) if h[0] is not None else .5
    e = np.empty(len(o.data.edges) * 2, np.int32); o.data.edges.foreach_get('vertices', e); e = e.reshape(-1, 2)
    for _ in range(2):
        s = w.copy(); n = np.ones_like(w)
        for a, c in ((0, 1), (1, 0)): np.add.at(s, e[:, a], w[e[:, c]]); np.add.at(n, e[:, a], 1)
        w = s / n
    a = o.data.color_attributes.new('thin', 'FLOAT_COLOR', 'POINT'); a.data.foreach_set('color', np.stack([w, w, w, np.ones_like(w)], 1).astype(np.float32).ravel())


def fill(a, miss):
    """Gives the texels whose ray hit nothing the value of the nearest one that did."""
    from scipy.ndimage import distance_transform_edt
    if not miss.any() or miss.all(): return a
    i = distance_transform_edt(miss, return_distances=False, return_indices=True); return a[i[0], i[1]]


def srgb(x): x = np.clip(x, 0, 1); return np.where(x <= .0031308, x * 12.92, 1.055 * np.power(x, 1 / 2.4) - .055)
def linear(x): x = np.asarray(x, np.float32); return np.where(x <= .04045, x / 12.92, ((x + .055) / 1.055) ** 2.4)
def ss(a, b, x): t = np.clip((x - a) / (b - a + 1e-9), 0, 1); return t * t * (3 - 2 * t)


def noise(p, seed=0, octaves=4):
    """Smooth value noise at the points p (any shape, last axis 3), 0..1."""
    rng = np.random.default_rng(seed); tab = rng.random((32, 32, 32), dtype=np.float32); out = np.zeros(p.shape[:-1], np.float32); amp = .5; tot = 0
    for k in range(octaves):
        q = p * (2 ** k) + 7.3 * k; i = np.floor(q).astype(np.int32); f = (q - i).astype(np.float32); f = f * f * (3 - 2 * f); r = 0
        for dx in (0, 1):
            for dy in (0, 1):
                for dz in (0, 1):
                    r = r + tab[(i[..., 0] + dx) & 31, (i[..., 1] + dy) & 31, (i[..., 2] + dz) & 31] * (f[..., 0] if dx else 1 - f[..., 0]) * (f[..., 1] if dy else 1 - f[..., 1]) * (f[..., 2] if dz else 1 - f[..., 2])
        out += amp * r; tot += amp; amp *= .5
    return out / tot


def alive(c, pos, nrm, L, T):
    """From the colours of a scan to those of a living animal. c linear colour, pos metres, nrm the direction of the skin, L length. T: list of steps [name, ...]."""
    lum = lambda q: (q * (.25, .65, .1)).sum(-1, keepdims=True); med = lambda l: max(1e-3, float(np.median(l[l > 1e-4]))) if (l > 1e-4).any() else 1.
    for s in T:
        k, a = s[0], s[1:]
        if k == 'gain': c = c * np.array(a if len(a) == 3 else [a[0]] * 3, np.float32)
        elif k == 'gamma': c = np.power(np.clip(c, 0, None), a[0])
        elif k == 'sat': l = lum(c); c = np.clip(l + (c - l) * a[0], 0, None)
        elif k == 'contrast': l = med(lum(c)); c = l * np.power(np.clip(c / l, 1e-4, None), a[0])
        elif k == 'unred':   # bruises and blood under the skin of a dead animal
            r = np.clip((c[..., :1] - np.maximum(c[..., 1:2], c[..., 2:3])) / (c[..., :1] + 1e-4) * 2.4, 0, 1) * a[0]; g = c[..., 1:2]; c = c * (1 - r) + np.concatenate([g * 1.03, g, g * .97], -1) * 1.12 * r
        elif k == 'tint': l = lum(c); t = linear(np.array(a[:3], np.float32)); c = c * (1 - a[3]) + t * l / max(1e-4, float(lum(t[None])[0, 0])) * a[3]
        elif k == 'back': w = (ss(a[4], a[5], nrm[..., 2:3]) * a[3]); t = linear(np.array(a[:3], np.float32)); l = lum(c); m = med(l); c = c * (1 - w) + t * np.power(np.clip(l / m, .2, 3), .7) * w       # r g b amount from to: where the skin looks up
        elif k == 'belly': w = (ss(a[4], a[5], -nrm[..., 2:3]) * a[3]); t = linear(np.array(a[:3], np.float32)); l = lum(c); m = med(l); c = c * (1 - w) + t * np.power(np.clip(l / m, .3, 2), .35) * w     # where it looks down
        elif k == 'dark_top': c = c * (1 - a[0] * ss(-.2, .9, nrm[..., 2:3]))
        elif k == 'mottle': n = noise(pos / L * a[1], 3)[..., None]; c = c * (1 + a[0] * (n - .5) * 2)
        elif k == 'floor': l = lum(c); c = c * np.maximum(1, a[0] / np.maximum(l, 1e-4)) ** .7
        elif k == 'cap': l = lum(c); c = c * np.minimum(1, a[0] / np.maximum(l, 1e-4)) ** .8
        else: raise SystemExit('unknown colour step ' + k)
    return c


def image(name, a, data=False, fmt='JPEG', q=90, alpha=False):
    """Writes the picture to a file and packs it, so that the exporter takes these very bytes."""
    from PIL import Image as P
    d = np.clip(a[::-1] * 255 + .5, 0, 255).astype(np.uint8); f = os.path.join(bpy.app.tempdir, name + ('.webp' if alpha else '.png' if fmt == 'PNG' else '.jpg')); P.fromarray(d, 'RGBA' if alpha else 'RGB').save(f, **({} if f.endswith('png') else dict(quality=q, subsampling=0 if data else 2)))
    i = bpy.data.images.load(f); i.name = name; i.colorspace_settings.name = 'Non-Color' if data else 'sRGB'; i.pack(); return i


def material(name, col, nor, rough=.4, orm=None, alpha=False, double=False, spec=.5, emit=None):
    m = bpy.data.materials.new(name); m.use_nodes = True; nt = m.node_tree; b = next(n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED'); t = nt.nodes.new('ShaderNodeTexImage'); t.image = col; nt.links.new(t.outputs[0], b.inputs['Base Color'])
    if alpha == 'blend': nt.links.new(t.outputs[1], b.inputs['Alpha']); m.surface_render_method = 'BLENDED'
    elif alpha: g = nt.nodes.new('ShaderNodeMath'); g.operation = 'GREATER_THAN'; g.inputs[1].default_value = .5; nt.links.new(t.outputs[1], g.inputs[0]); nt.links.new(g.outputs[0], b.inputs['Alpha'])
    if nor: u = nt.nodes.new('ShaderNodeTexImage'); u.image = nor; n = nt.nodes.new('ShaderNodeNormalMap'); nt.links.new(u.outputs[0], n.inputs['Color']); nt.links.new(n.outputs[0], b.inputs['Normal'])
    if orm: u = nt.nodes.new('ShaderNodeTexImage'); u.image = orm; s = nt.nodes.new('ShaderNodeSeparateColor'); nt.links.new(u.outputs[0], s.inputs[0]); nt.links.new(s.outputs[1], b.inputs['Roughness']); nt.links.new(s.outputs[2], b.inputs['Metallic'])
    else: b.inputs['Roughness'].default_value = rough
    if emit: nt.links.new(t.outputs[0], b.inputs['Emission Color']); b.inputs['Emission Strength'].default_value = emit
    m.use_backface_culling = not double; return m


def keep_skins(o, name, look, L, size=1024, k=1., b=0., rough=.12, glow=None):
    """For clear animals made of many sheets and cards: their own UV and pictures stay, only smaller and in our colours."""
    def find(m, sock):
        q = [l.from_node for l in sock.links]; seen = set()
        while q:
            n = q.pop(0)
            if n.type == 'TEX_IMAGE' and n.image: return n.image
            if n not in seen: seen.add(n); q += [l.from_node for i in n.inputs for l in i.links]
    def read(im):
        w, h = im.size
        if max(w, h) > size: im.scale(max(1, w * size // max(w, h)), max(1, h * size // max(w, h))); w, h = im.size
        a = np.empty(w * h * 4, np.float32); im.pixels.foreach_get(a); return a.reshape(h, w, 4)
    o.data.uv_layers[0].name = 'UVMap'; o.data.uv_layers['UVMap'].active_render = True; out = []
    for i, m in enumerate(o.data.materials):
        p = next((n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'), None); c = n = None; f = np.ones(3); al = 1.
        if p: c = find(m, p.inputs['Base Color']) or find(m, p.inputs['Emission Color']); n = find(m, p.inputs['Normal']); f = np.array(p.inputs['Base Color'].default_value[:3]); al = float(p.inputs['Alpha'].default_value)
        else: c = next((q.image for q in m.node_tree.nodes if q.type == 'TEX_IMAGE' and q.image), None)          # a material without light
        a = read(c) if c else np.ones((8, 8, 4), np.float32) * np.append(f, al)
        rgb = alive(linear(a[..., :3]) if c else a[..., :3], None, None, L, look); im = image('%s_%d_color' % (name, i), np.concatenate([srgb(rgb), np.clip(a[..., 3:] * k + b * (a[..., 3:] > .004), 0, 1)], -1), alpha=True, q=88); nm = image('%s_%d_normal' % (name, i), read(n)[..., :3], data=True, q=86) if n else None; say('skin', i, m.name, c and c.name, 'alpha %.2f..%.2f' % (a[..., 3].min(), a[..., 3].max())); out.append(material('%s_%d' % (name, i), im, nm, rough, alpha='blend', double=True, emit=glow))
    for i, m in enumerate(out): o.data.materials[i] = m


# ---------------------------------------------------------------- skeletons and clips
def armature(name, bones):
    """bones: [(name, head, tail, parent or None)]"""
    a = bpy.data.armatures.new(name); o = bpy.data.objects.new(name, a); bpy.context.scene.collection.objects.link(o); pick(o); bpy.ops.object.mode_set(mode='EDIT'); E = {}
    for n, h, t, p in bones:
        b = a.edit_bones.new(n); b.head = h; b.tail = t; b.roll = 0; E[n] = b
        if p: b.parent = E[p]
    bpy.ops.object.mode_set(mode='OBJECT'); return o


def weights(o, arm, W):
    """W: {bone: array of weights per vertex}; at most four per vertex, sum 1."""
    names = list(W); A = np.stack([W[n] for n in names], 1); k = np.argsort(-A, 1)[:, :4]; B = np.zeros_like(A); np.put_along_axis(B, k, np.take_along_axis(A, k, 1), 1); B /= np.maximum(B.sum(1, keepdims=True), 1e-9); o.vertex_groups.clear()
    for j, n in enumerate(names):
        g = o.vertex_groups.new(name=n); q = np.round(B[:, j], 3)
        for w in np.unique(q[q > .004]): g.add(np.nonzero(q == w)[0].tolist(), float(w), 'REPLACE')
    m = o.modifiers.new('rig', 'ARMATURE'); m.object = arm; o.parent = arm


def chain_w(s, cuts):
    """Weights along a chain: s position of the vertices, cuts the joints; blends smoothly over the length of a bone."""
    c = [(cuts[i] + cuts[i + 1]) / 2 for i in range(len(cuts) - 1)]; W = [np.zeros_like(s) for _ in c]; i = np.clip(np.searchsorted(c, s) - 1, 0, max(0, len(c) - 2))
    if len(c) == 1: return [np.ones_like(s)]
    ca = np.array(c); f = np.clip((s - ca[i]) / (ca[i + 1] - ca[i]), 0, 1); f = f * f * (3 - 2 * f)
    for k in range(len(c)): W[k] = np.where(i == k, 1 - f, 0) + np.where(i + 1 == k, f, 0)
    return W


def turn(arm, bone, axis, ang):
    """Rotation of a bone about an axis given in the space of the model, as the bone's own quaternion."""
    r = arm.data.bones[bone].matrix_local.to_3x3(); return (r.inverted() @ Matrix.Rotation(ang, 3, Vector(axis)) @ r).to_quaternion()


def clip(arm, name, seconds, fn, steps=16, fps=24):
    """fn(phase 0..1) -> {bone: Quaternion | (Quaternion, location, scale)}. A loop of `seconds`."""
    a = bpy.data.actions.new(name); arm.animation_data_create(); arm.animation_data.action = a; N = seconds * fps
    for p in arm.pose.bones: p.rotation_mode = 'QUATERNION'
    last = {}
    for i in range(steps + 1):
        for b, r in fn((i % steps) / steps).items():
            P = arm.pose.bones[b]; q, l, s = r if isinstance(r, tuple) else (r, None, None)
            if b in last and last[b].dot(q) < 0: q = -q
            last[b] = q.copy(); P.rotation_quaternion = q; P.keyframe_insert('rotation_quaternion', frame=1 + i * N / steps)
            if l is not None: P.location = l; P.keyframe_insert('location', frame=1 + i * N / steps)
            if s is not None: P.scale = s; P.keyframe_insert('scale', frame=1 + i * N / steps)
    t = arm.animation_data.nla_tracks.new(); t.name = name; t.strips.new(name, 1, a); arm.animation_data.action = None
    for p in arm.pose.bones: p.rotation_quaternion = (1, 0, 0, 0); p.location = (0, 0, 0); p.scale = (1, 1, 1)


def spine(L, n=7, root=.32, z=0.):
    """Joints of a body: `head` forward from the root, `s1`..`sn` back to the tail."""
    y = lambda s: L * (.5 - s); B = [('head', (0, y(root), z), (0, y(0.), z), None)]; c = [root + (1 - root) * i / n for i in range(n + 1)]
    for i in range(n): B.append(('s%d' % (i + 1), (0, y(c[i]), z), (0, y(c[i + 1]), z), 's%d' % i if i else None))
    return B, c


def rig_swim(objs, L, kind='side', n=7, root=.32, amp=.09, wave=1.1, seconds=1.2, head=.25, wings=None, z=0., jaw=None):
    """A body that swims by bending: side (fish, sharks) or updown (whales). amp: swing of the tail tip as a part of the length; wings: flippers (parts of the length: x joint, s place along the body, z, tip (x, s, z), from s0 to s1) get a bone each. jaw: dict(s, z: the hinge; s1, z1: middle of the opening at the lips; open: degrees) adds a lower jaw and a clip `bite`."""
    B, c = spine(L, n, root, z); B = [('root', (0, 0, z), (0, L * .1, z), None)] + [(a, b, d, p or 'root') for a, b, d, p in B]; fin = []
    if jaw: B.append(('jaw', (0, L * (.5 - jaw['s']), jaw['z'] * L), (0, L * (.5 - jaw['s1']), (jaw['z1'] - .02) * L), 'head'))
    if wings:
        w = wings; q = lambda x, sx, zz: (x * L, L * (.5 - sx), zz * L)
        for sd, x in (('L', -1), ('R', 1)): B.append(('fin' + sd, q(x * w['x'], w['s'], w['z']), q(x * w['tip'][0], w['tip'][1], w['tip'][2]), 'root')); fin.append('fin' + sd)
    arm = armature('rig', B)
    for o in objs:
        v = co(o.data); s = .5 - v[:, 1] / L; cuts = [root - (c[1] - c[0]) * 1.6] + c; w = chain_w(s, cuts); W = {'head': w[0]}; W.update({'s%d' % (i + 1): w[i + 1] for i in range(n)})
        if jaw:
            u = (s - jaw['s']) / (jaw['s1'] - jaw['s']); line = (jaw['z'] + (jaw['z1'] - jaw['z']) * u) * L; a = ss(-.12, .22, u) * ss(-.0015 * L, .0015 * L, line - v[:, 2]) * (s < jaw['s'] + .03); W['jaw'] = W['head'] * a; W['head'] = W['head'] * (1 - a)
        for f, x in zip(fin, (-1, 1)):
            u = v[:, 0] * x / L; k = wings.get('soft', .025); a = ss(wings['x'] - k * .5, wings['x'] + k, u) * (s > wings['s0']) * (s < wings['s1']); zm = wings.get('zmax'); a = a if zm is None else a * ss(zm + .006, zm - .006, v[:, 2] / L)
            for k in W: W[k] = W[k] * (1 - a) if k not in fin else W[k]
            W[f] = a
        weights(o, arm, W)
    ax = (0, 0, 1) if kind == 'side' else (1, 0, 0)
    env = lambda s: amp * (head * .35 + (1 - head * .35) * max(0, (s - .22) / .78) ** 1.6) if s > .22 else amp * head * .35 * (1 + (.22 - s) * 2)
    def slope(s, p, d=.03): g = lambda q: env(q) * math.sin(2 * math.pi * (wave * q - p)); return (g(s + d) - g(s - d)) / (2 * d)
    def pose(p):
        R = {}; m = [(c[i] + c[i + 1]) / 2 for i in range(n)]; sg = 1 if kind == 'side' else 1
        R['head'] = turn(arm, 'head', ax, sg * math.atan(slope(root * .5, p)) * .8); prev = 0
        for i in range(n): a = math.atan(slope(m[i], p)); R['s%d' % (i + 1)] = turn(arm, 's%d' % (i + 1), ax, sg * (a - prev)); prev = a
        for f, x in zip(fin, (-1, 1)): R[f] = turn(arm, f, (0, 1, 0), x * math.radians(wings.get('flap', 7)) * math.sin(2 * math.pi * p + 1.2))
        return R
    clip(arm, 'swim', seconds, pose)
    if jaw:
        def bite(p):          # opens and throws the head up, snaps shut, tears to both sides
            R = pose((p * max(1, round(.9 / seconds * 2)) + 0) % 1 if seconds < 1.8 else p); o = ss(0, .26, p) * (1 - ss(.36, .46, p)); o += .35 * ss(.52, .6, p) * (1 - ss(.66, .74, p)); sh = math.sin(p * 6 * math.pi) * ss(.42, .5, p) * (1 - ss(.85, 1., p)); A = math.radians(jaw.get('open', 30)); o = float(o)
            R['jaw'] = turn(arm, 'jaw', (1, 0, 0), -A * o * .72); R['head'] = turn(arm, 'head', (1, 0, 0), A * .28 * o) @ turn(arm, 'head', (0, 0, 1), .16 * float(sh)) @ R['head']; return R
        clip(arm, 'bite', max(.9, min(1.6, seconds * .7)), bite, steps=24)
    return arm


def rig_wings(objs, L, half, y0=.0, n=4, amp=28, wave=.22, seconds=2.4, tail=5, x0=.12, root=.5, lag=.1, tailamp=.06, z=0.):
    """Rays: a chain of bones in each wing and one in the tail."""
    B = [('root', (0, 0, z), (0, L * .1, z), None)]; xs = [half * (x0 + (1 - x0) * i / n) for i in range(n + 1)]
    for sd, x in (('L', -1), ('R', 1)):
        for i in range(n): B.append(('w%s%d' % (sd, i + 1), (x * xs[i], y0, z), (x * xs[i + 1], y0, z), 'w%s%d' % (sd, i) if i else 'root'))
    T = [root + (1 - root) * i / tail for i in range(tail + 1)]
    for i in range(tail): B.append(('s%d' % (i + 1), (0, L * (.5 - T[i]), z), (0, L * (.5 - T[i + 1]), z), 's%d' % i if i else 'root'))
    arm = armature('rig', B)
    for o in objs:
        v = co(o.data); W = {}; s = .5 - v[:, 1] / L; st = ss(root - .06, root + .06, s) * ss(half * .5, half * .2, np.abs(v[:, 0])); w = chain_w(s, [root - (T[1] - T[0])] + T); W['root'] = w[0] * st
        for i in range(tail): W['s%d' % (i + 1)] = w[i + 1] * st
        for sd, x in (('L', -1), ('R', 1)):
            u = v[:, 0] * x; w = chain_w(u, [-xs[1] + 2 * xs[0]] + xs); on = (u >= 0) * (1 - st); W['root'] = W['root'] + w[0] * on
            for i in range(n): W['w%s%d' % (sd, i + 1)] = w[i + 1] * on
        weights(o, arm, W)
    def pose(p):
        R = {}
        for sd, x in (('L', -1), ('R', 1)):
            prev = 0
            for i in range(n):
                f = (i + 1) / n; a = math.radians(amp) * (f ** .8) * math.sin(2 * math.pi * (p - lag * i)) + math.radians(amp) * .12
                R['w%s%d' % (sd, i + 1)] = turn(arm, 'w%s%d' % (sd, i + 1), (0, 1, 0), -x * (a - prev)); prev = a
        for i in range(tail): R['s%d' % (i + 1)] = turn(arm, 's%d' % (i + 1), (0, 0, 1), tailamp * math.sin(2 * math.pi * (p - .13 * i)))
        h = -math.sin(2 * math.pi * p - .5) * half * .05; R['root'] = (Quaternion(), Vector((0, 0, 0)) + arm.data.bones['root'].matrix_local.to_3x3().inverted() @ Vector((0, 0, h)), None); return R
    clip(arm, 'swim', seconds, pose, steps=24); return arm


def export(path, arm, objs, fmt='AUTO'):
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs + ([arm] if arm else []): o.select_set(True)
    os.makedirs(os.path.dirname(path), exist_ok=True)
    bpy.ops.export_scene.gltf(filepath=path, export_format='GLB', use_selection=True, export_yup=True, export_apply=False, export_animations=bool(arm), export_animation_mode='NLA_TRACKS', export_force_sampling=True, export_frame_step=2, export_optimize_animation_size=True, export_skins=bool(arm), export_tangents=False, export_materials='EXPORT', export_image_format=fmt, export_vertex_color='ACTIVE' if objs[0].data.color_attributes and objs[0].data.color_attributes[0].name == 'Color' else 'NONE', export_attributes=False, export_def_bones=False, export_morph=False, export_extras=False, export_cameras=False, export_lights=False)


def seg_w(v, a, b, r0, r1):
    """(place along a-b 0..1, 1 inside radius r0 .. 0 beyond r1) for the points v."""
    a, b = np.array(a, np.float32), np.array(b, np.float32); d = b - a; t = np.clip(((v - a) @ d) / (d @ d), 0, 1); return t, 1 - ss(r0, r1, np.linalg.norm(v - a - t[:, None] * d, axis=1))


def rig_paddle(objs, L, front, hind, seconds=2.6, amp=38, headjoint=.2, headx=.12, keep=None):
    """Turtles: big front flippers that beat like wings (two bones each), small hind ones that steer, a head. front, hind: dict(a, b, c: joints as parts of L (x, s, z), r: (inner, outer) radius around them)."""
    q = lambda p, x=1: (x * p[0] * L, L * (.5 - p[1]), p[2] * L); B = [('root', (0, 0, 0), (0, L * .1, 0), None), ('head', q((0, headjoint, 0)), q((0, 0, 0)), 'root')]
    for sd, x in (('L', -1), ('R', 1)): B += [('f%s1' % sd, q(front['a'], x), q(front['b'], x), 'root'), ('f%s2' % sd, q(front['b'], x), q(front['c'], x), 'f%s1' % sd), ('h' + sd, q(hind['a'], x), q(hind['c'], x), 'root')]
    arm = armature('rig', B)
    for o in objs:
        v = co(o.data); s = .5 - v[:, 1] / L; W = {}; free = np.ones(len(v), np.float32); W['head'] = (1 - ss(headjoint - .05, headjoint + .03, s)) * (np.abs(v[:, 0]) < headx * L); free = 1 - W['head']; ok = keep(v / L, s) if keep else 1.
        for sd, x in (('L', -1), ('R', 1)):
            on = (v[:, 0] * x > 0); a, b, c = (q(front[k], x) for k in 'abc'); t1, w1 = seg_w(v, a, b, front['r'][0] * L, front['r'][1] * L); t2, w2 = seg_w(v, b, c, front['r'][0] * L, front['r'][1] * L); w = np.maximum(w1 * ss(0, .5, t1), w2 * (t1 > .5)) * on * free * ok; k = ss(0, .35, t2); W['f%s1' % sd] = w * (1 - k); W['f%s2' % sd] = w * k; free = free * (1 - w)
            t, w = seg_w(v, q(hind['a'], x), q(hind['c'], x), hind['r'][0] * L, hind['r'][1] * L); w = w * ss(0, .4, t) * on * free * ok; W['h' + sd] = w; free = free * (1 - w)
        W['root'] = free; weights(o, arm, W)
    def pose(p):
        R = {}; u = 2 * math.pi * p; f = math.sin(u) - .25 * math.sin(2 * u)          # down stroke faster than up stroke
        for sd, x in (('L', -1), ('R', 1)):
            A = math.radians(amp); R['f%s1' % sd] = turn(arm, 'f%s1' % sd, (0, 1, 0), -x * (A * f * .8 - .12)) @ turn(arm, 'f%s1' % sd, (1, 0, 0), .35 * math.cos(u)) @ turn(arm, 'f%s1' % sd, (0, 0, 1), x * .22 * math.cos(u)); R['f%s2' % sd] = turn(arm, 'f%s2' % sd, (0, 1, 0), -x * A * .7 * math.sin(u - .9)); R['h' + sd] = turn(arm, 'h' + sd, (0, 1, 0), -x * .16 * math.sin(u + 2))
        R['head'] = turn(arm, 'head', (1, 0, 0), .05 * math.sin(u + .6)); z = -.012 * L * math.cos(u); R['root'] = (turn(arm, 'root', (1, 0, 0), .03 * math.sin(u)), arm.data.bones['root'].matrix_local.to_3x3().inverted() @ Vector((0, 0, z)), None); return R
    clip(arm, 'swim', seconds, pose, steps=24); return arm


def rig_arms(objs, L, body=.6, head=.72, n=6, seconds=2.2, spread=.2, wave=.16, pulse=.07, fins=None, split=.02):
    """Squid and octopus: they swim with the tip of the body in front (nose +Y) and trail their arms. The body draws together with each stroke, the arms (a left and a right bundle, n joints) close and then stream out."""
    y = lambda s: L * (.5 - s); B = [('root', (0, y(head), 0), (0, y(body), 0), None), ('mantle', (0, y(body), 0), (0, y(0), 0), 'root')]; c = [head + (1 - head) * i / n for i in range(n + 1)]
    for sd, x in (('L', -1), ('R', 1)):
        for i in range(n): B.append(('a%s%d' % (sd, i + 1), (x * .01 * L, y(c[i]), 0), (x * .01 * L, y(c[i + 1]), 0), 'a%s%d' % (sd, i) if i else 'root'))
        if fins: B.append(('fin' + sd, (x * fins['x'] * L, y(fins['s0']), 0), (x * fins['x'] * L, y(fins['s1']), 0), 'mantle'))
    arm = armature('rig', B)
    for o in objs:
        v = co(o.data); s = .5 - v[:, 1] / L; m = 1 - ss(body - .03, body + .03, s); W = {'mantle': m}; ch = chain_w(s, [head - (c[1] - c[0])] + c); r = ss(-split * L, split * L, v[:, 0]); W['root'] = ch[0] * (1 - m)
        for sd, x, f in (('L', -1, 1 - r), ('R', 1, r)):
            for i in range(n): W['a%s%d' % (sd, i + 1)] = ch[i + 1] * f * (1 - m)
            if fins: k = ss(fins['x'] * .9, fins['x'] * 1.7, v[:, 0] * x / L) * (s > fins['s0'] - .05) * (s < fins['s1'] + .02) * m; W['mantle'] = W['mantle'] * (1 - k); W['fin' + sd] = k
        weights(o, arm, W)
    def pose(p):
        u = 2 * math.pi * p; jet = max(0, math.sin(u)) ** 1.5; R = {'mantle': (Quaternion(), None, Vector((1 + pulse * (.4 - jet), 1 + pulse * .5 * jet, 1 + pulse * (.4 - jet))))}
        for sd, x in (('L', -1), ('R', 1)):
            pa = 0; pb = 0
            for i in range(n):
                f = (i + 1) / n; a = spread * (1 - f * .9) * (.5 - .9 * math.sin(u - .35 * i)) * (1 if i < 3 else .4) + wave * f * math.sin(u - 1.0 * i) * .5; b = wave * f * math.sin(u - .9 * i + (.6 if x > 0 else 0)); k = 'a%s%d' % (sd, i + 1); R[k] = turn(arm, k, (0, 0, 1), x * (a - pa)) @ turn(arm, k, (1, 0, 0), b - pb); pa, pb = a, b
            if fins: R['fin' + sd] = turn(arm, 'fin' + sd, (0, 1, 0), -x * fins.get('amp', .45) * math.sin(u + .8))
        return R
    clip(arm, 'swim', seconds, pose, steps=24); return arm


def rig_bell(objs, L, rim=.4, n=5, seconds=2.4, squeeze=.24, wave=.16, bell0=.05):
    """Jellies: nose +Y is the top of the bell, the way they swim. The rim draws together fast and opens slowly, the arms and threads stream after it."""
    y = lambda s: L * (.5 - s); c = [rim + (1 - rim) * i / n for i in range(n + 1)]; B = [('root', (0, y(0), 0), (0, y(rim * .5), 0), None), ('rim', (0, y(rim * .5), 0), (0, y(rim), 0), 'root')] + [('t%d' % (i + 1), (0, y(c[i]), 0), (0, y(c[i + 1]), 0), 't%d' % i if i else 'rim') for i in range(n)]; arm = armature('rig', B)
    for o in objs:
        v = co(o.data); s = .5 - v[:, 1] / L; a = ss(bell0, rim, s); w = chain_w(s, [rim - (c[1] - c[0])] + c); W = {'root': 1 - a, 'rim': a * w[0]}
        for i in range(n): W['t%d' % (i + 1)] = a * w[i + 1]
        weights(o, arm, W)
    def pose(p):
        k = math.sin(math.pi * p / .32) ** 2 if p < .32 else 0; k2 = .5 - .5 * math.cos(2 * math.pi * p); g = squeeze * (k * .75 + .25 * k2); R = {'rim': (Quaternion(), Vector((0, -L * .02 * k, 0)), Vector((1 - g, 1 + g * .5, 1 - g))), 'root': (Quaternion(), Vector((0, L * .035 * (k2 - .5), 0)), None)}; pa = pb = 0
        for i in range(n):
            f = (i + 1) / n; a = wave * f * math.sin(2 * math.pi * (p - .16 * i)); b = wave * f * .8 * math.cos(2 * math.pi * (p - .13 * i)); R['t%d' % (i + 1)] = turn(arm, 't%d' % (i + 1), (0, 0, 1), a - pa) @ turn(arm, 't%d' % (i + 1), (1, 0, 0), b - pb); pa, pb = a, b
        return R
    clip(arm, 'swim', seconds, pose, steps=24); return arm
