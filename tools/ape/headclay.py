"""The bare head in clay, closed and open, from the front and three quarters: python headclay.py <form> <out prefix> [size]"""
import sys, numpy as np, bpy
sys.path.insert(0, __file__.rsplit('/', 1)[0]); import ape, clay, parts, sdf
i, out = int(sys.argv[1]), sys.argv[2]; size = int(sys.argv[3]) if len(sys.argv) > 3 else 500; a = ape.AGE[i]
for tag, gape in (('shut', 5), ('open', 52)):
    bpy.ops.wm.read_factory_settings(use_empty=True); J, F = ape.head(a, gape); v, f = F.mesh(); clay.obj('h', v, f, (.40, .37, .35, 1), .6); P = parts.Skin([(v, f)], J, a); P.part[:] = 1; P.free[:] = True
    for q in parts.rocks(P) if tag else (): q['name'] == 'brow' and clay.obj('b', q['v'], q['f'], (.62, .56, .46, 1), .7, False)
    for n, b, tv, tf in ape.mouth(a, gape): clay.obj(n, tv, tf, (.62, .55, .42, 1) if 'to' in n[:2] and n != 'tongue' or 'can' in n else (.28, .10, .10, 1), .35)
    e, r = J['eye_L'], ape.EYE(a)[1] * ape.HEAD(a)
    for s in (1, -1): bpy.ops.mesh.primitive_uv_sphere_add(radius=r, location=(s * e[0], -e[2], e[1])); m = bpy.data.materials.new('e'); m.use_nodes = True; m.node_tree.nodes['Principled BSDF'].inputs[0].default_value = (.85, .3, .03, 1); bpy.context.object.data.materials.append(m)
    clay.stage((size, size), 20); h = J['head']
    for w, az in (('front', 0), ('three', 35), ('side', 90)): clay.shot(f'{out}_{tag}_{w}.png', az, 0, 2.5, (0, -(h[2] + .14), h[1] + .06), 24)
