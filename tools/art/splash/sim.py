# Our own splashes: a pool of water in Blender's liquid solver (FLIP), and a body that bursts out of it, strikes it flat, or ploughs through it.
# python sim.py crown|flat|trail RES OUT.npz   (pip install bpy==5.3.1, Python 3.13)
# Keeps the drops of each picture (place, speed) as numbers; film.py draws them.
import sys, os, math, shutil, time, tempfile
import bpy, numpy as np
A = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else sys.argv[1:]; kind, res, out = A[0], int(A[1]), A[2]
FRAMES = 40
bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene; sc.render.fps = 24; sc.frame_start = 1; sc.frame_end = FRAMES
def cube(name, loc, dim):
    bpy.ops.mesh.primitive_cube_add(size=1, location=loc); o = bpy.context.object; o.name = name; o.scale = dim; bpy.ops.object.transform_apply(location=False, rotation=False, scale=True); return o
W, H, POOL = 8.0, 6.0, 1.3
dom = cube('dom', (0, 0, H / 2), (W, W, H)); m = dom.modifiers.new('f', 'FLUID'); m.fluid_type = 'DOMAIN'; d = m.domain_settings
d.domain_type = 'LIQUID'; d.resolution_max = res; d.use_adaptive_timesteps = True; d.cfl_condition = 4; d.timesteps_max = 4; d.timesteps_min = 1; d.time_scale = 1.0
d.cache_directory = tempfile.mkdtemp(prefix='sim_' + kind, dir=os.path.dirname(os.path.abspath(out))); d.cache_frame_start = 1; d.cache_frame_end = FRAMES; d.cache_type = 'ALL'; d.use_mesh = False; d.flip_ratio = 0.98; d.particle_randomness = 0.6; d.particle_number = 3
for a in ('use_collision_border_front', 'use_collision_border_back', 'use_collision_border_left', 'use_collision_border_right', 'use_collision_border_top'): setattr(d, a, a != 'use_collision_border_top')
pool = cube('pool', (0, 0, POOL / 2), (W * 1.02, W * 1.02, POOL)); f = pool.modifiers.new('f', 'FLUID'); f.fluid_type = 'FLOW'; f.flow_settings.flow_type = 'LIQUID'; f.flow_settings.flow_behavior = 'GEOMETRY'
bpy.ops.mesh.primitive_uv_sphere_add(segments=40, ring_count=20, radius=1); b = bpy.context.object; b.name = 'body'
def key(fr, loc): b.location = loc; b.keyframe_insert('location', frame=fr)
# a rough body: a smooth one throws a ring as even as a crown of a king
for v in b.data.vertices: c = v.co; k = 1 + 0.16 * math.sin(5 * c.x + 3 * c.y) * math.sin(4 * c.y - 3 * c.z + 1) + 0.08 * math.sin(11 * c.x - 7 * c.z); v.co = c * k
if kind == 'crown': b.scale = (1.3, 1.1, 0.8); key(1, (0, 0, 0.2)); key(2, (0, 0, 0.3)); key(8, (0.1, 0, 2.45)); key(14, (0.3, 0, 12))   # up at 8.6 m a second, then out of the way
elif kind == 'flat': b.scale = (1.5, 1.05, 0.5); b.rotation_euler = (0.10, -0.12, 0.3); key(1, (0, 0, 4.3)); key(7, (0, 0, 1.3)); key(9, (0, 0, 0.35)); key(40, (0, 0, 0.3))   # down at 12 m a second
else: b.scale = (0.9, 0.75, 0.85); key(1, (-3.6, 0, 1.3)); key(11, (0.9, 0, 1.5)); key(18, (5.5, 0, 9))   # through it at 11 m a second, and off
for fc in b.animation_data.action.layers[0].strips[0].channelbags[0].fcurves:
    for k in fc.keyframe_points: k.interpolation = 'LINEAR'
e = b.modifiers.new('f', 'FLUID'); e.fluid_type = 'EFFECTOR'; e.effector_settings.effector_type = 'COLLISION'; e.effector_settings.subframes = 4
t = time.time(); bpy.context.view_layer.objects.active = dom; dom.select_set(True); print(bpy.ops.fluid.bake_all()); print('baked', time.time() - t)
keep = {}; dg = bpy.context.evaluated_depsgraph_get()
for fr in range(1, FRAMES + 1):
    sc.frame_set(fr); ps = dom.evaluated_get(bpy.context.evaluated_depsgraph_get()).particle_systems
    if not len(ps): print('no drops at', fr); continue
    p = ps[0].particles; n = len(p); a = np.empty(3 * n, np.float32); p.foreach_get('location', a); a = a.reshape(-1, 3); up = a[:, 2] > POOL - 0.02; keep[f'p{fr}'] = a[up]
    if fr % 8 == 0: print(fr, n, up.sum(), a[:, 2].max())
np.savez_compressed(out, **keep); shutil.rmtree(d.cache_directory, ignore_errors=True)
