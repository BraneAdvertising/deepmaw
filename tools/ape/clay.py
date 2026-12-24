"""Clay turntable: python clay.py <age index> <gape> <out prefix>"""
import sys, numpy as np, bpy, math, time
sys.path.insert(0, __file__.rsplit('/', 1)[0]); import ape, sdf
def obj(name, v, f, col=(.42, .40, .38, 1), rough=.75, smooth=True):
    m = bpy.data.meshes.new(name); m.vertices.add(len(v)); m.vertices.foreach_set('co', np.stack([v[:, 0], -v[:, 2], v[:, 1]], 1).ravel()); m.loops.add(len(f) * 3); m.loops.foreach_set('vertex_index', f.ravel()); m.polygons.add(len(f)); m.polygons.foreach_set('loop_start', np.arange(0, len(f) * 3, 3)); m.polygons.foreach_set('use_smooth', np.full(len(f), smooth)); m.update(); m.validate()
    o = bpy.data.objects.new(name, m); bpy.context.collection.objects.link(o); M = bpy.data.materials.new(name); M.use_nodes = True; b = M.node_tree.nodes['Principled BSDF']; b.inputs['Base Color'].default_value = col; b.inputs['Roughness'].default_value = rough; m.materials.append(M); return o
def stage(res=(700, 700), spp=24, black=False):
    s = bpy.context.scene; s.render.engine = 'CYCLES'; s.cycles.samples = spp; s.cycles.use_denoising = not black; s.render.resolution_x, s.render.resolution_y = res; s.view_settings.view_transform = 'Standard'; w = s.world or bpy.data.worlds.new('w'); s.world = w; w.use_nodes = True; bg = w.node_tree.nodes['Background']; bg.inputs[0].default_value = (.36, .38, .42, 1); bg.inputs[1].default_value = .55
    for n, (x, y, z), e, sz in (('key', (-3, -4, 5), 420, 2), ('rim', (3.5, 3.5, 4), 380, 1.5), ('fill', (4, -3, 1.5), 60, 3)):
        l = bpy.data.lights.new(n, 'AREA'); l.energy = e; l.size = sz; o = bpy.data.objects.new(n, l); o.location = (x, y, z); bpy.context.collection.objects.link(o); d = -o.location; d.z += 1.1; o.rotation_euler = d.to_track_quat('-Z', 'Y').to_euler()
def shot(path, az, el=6, dist=7.2, at=(0, 0, 1.15), fov=26):
    from mathutils import Vector
    s = bpy.context.scene; c = s.camera
    if not c: c = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); bpy.context.collection.objects.link(c); s.camera = c
    c.data.angle = math.radians(fov); a, e = math.radians(az), math.radians(el); at = Vector(at); p = at + Vector((math.sin(a) * math.cos(e), -math.cos(a) * math.cos(e), math.sin(e))) * dist; c.location = p; c.rotation_euler = (at - p).to_track_quat('-Z', 'Y').to_euler(); s.render.filepath = path; bpy.ops.render.render(write_still=True)
if __name__ == '__main__':
    i, gape, out = int(sys.argv[1]), float(sys.argv[2]), sys.argv[3]; a = ape.AGE[i]; bpy.ops.wm.read_factory_settings(use_empty=True); t = time.time()
    J, B = ape.body(a); v, f = B.mesh(); obj('body', v, f); J, Hd = ape.head(a, gape); v2, f2 = Hd.mesh(); obj('head', v2, f2)
    S = [(v, f), (v2, f2)]
    if '_tail' in J:
        from scipy.interpolate import CubicSpline
        K = np.array(J['_tail']); C = CubicSpline(np.arange(len(K)), K)(np.linspace(0, len(K) - 1, 28)); T = sdf.Field((-.4, 0, -1.4), (.8, 1.2, 0), .010, mirror=False); T.chain(list(C), list(np.linspace(.056, .034, 28)), .02); S.append(T.mesh()); obj('tail', *S[2])
    import parts; P = parts.Skin(S, J, a)
    RK = parts.rocks(P)
    for q in RK: obj(q['name'], q['v'], q['f'], (.30, .28, .27, 1), .8, False)
    if 'bald' not in sys.argv: q = parts.fur(P, stones=RK); obj('fur', q['v'], q['f'], (.33, .30, .28, 1), .9)
    for n, b, tv, tf in ape.mouth(a, gape): obj(n, tv, tf, (.62, .55, .42, 1) if 'to' in n[:2] and n != 'tongue' or 'can' in n else (.30, .10, .10, 1), .35)
    e = J['eye_L']; r = ape.EYE(a)[1] * ape.HEAD(a)
    for s in (1, -1): bpy.ops.mesh.primitive_uv_sphere_add(radius=r, location=(s * e[0], -e[2], e[1]), segments=32, ring_count=16); o = bpy.context.object; M = bpy.data.materials.new('eye'); M.use_nodes = True; M.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = (.8, .3, .03, 1); o.data.materials.append(M)
    print('sculpt', round(time.time() - t, 1), 's', len(f), len(f2), 'top', v2[:, 1].max(), v[:, 1].max()); stage()
    hy = J['head'][1]; hz = J['head'][2]
    for n, az in (('front', 0), ('three', 38), ('side', 90), ('back', 205)): shot(out + '_' + n + '.png', az)
    shot(out + '_face.png', 28, 2, 2.6, (0, -(hz + .18), hy + .06), 26); 
    if 'sil' in sys.argv:
        s = bpy.context.scene; s.cycles.samples = 4; s.cycles.use_denoising = False; M = bpy.data.materials.new('k'); M.use_nodes = True; M.node_tree.nodes.clear(); e = M.node_tree.nodes.new('ShaderNodeEmission'); e.inputs[0].default_value = (0, 0, 0, 1); o_ = M.node_tree.nodes.new('ShaderNodeOutputMaterial'); M.node_tree.links.new(e.outputs[0], o_.inputs[0]); s.world.node_tree.nodes['Background'].inputs[0].default_value = (1, 1, 1, 1); s.world.node_tree.nodes['Background'].inputs[1].default_value = 1; s.view_layers[0].material_override = M
        for i in range(6): shot(out + '_sil%d.png' % i, i * 60)
    print('all', round(time.time() - t, 1))
