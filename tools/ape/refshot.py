"""The ape in the pose, camera and light of a reference picture: python refshot.py <dir with m<form>.pkl and maps> <form> <out.png> [head]
Form 3: half risen in the sea by night, one fist before the chest, the other arm reaching down; form 0: crouching in a wet street."""
import sys, pickle, math, numpy as np, bpy
sys.path.insert(0, __file__.rsplit('/', 1)[0]); import clay, look, rig, mesh
from mathutils import Vector
d, i, out = sys.argv[1], int(sys.argv[2]), sys.argv[3]; head = len(sys.argv) > 4; M = pickle.load(open(f'{d}/m{i}.pkl', 'rb')); bpy.ops.wm.read_factory_settings(use_empty=True); J = M['J']
A, B = (look.material(n, d, f'gormaul_f{i}', c) for n, c in (('all', 0), ('fur', 1)))
P = dict(jaw=(38, 0, 0), head=(-4, 10, 0), neck_2=(-6, 6, 0), neck_1=(-4, 4, 0), chest=(4, -6, 4), spine_2=(4, 0, 0), hips=(8, 0, 0),
  upperarm_R=(-46, 34, -46), forearm_R=(-88, 0, 0), hand_R=(0, 0, 0), upperarm_L=(-34, 0, 34), forearm_L=(-6, 0, 0), hand_L=(-8, 0, 0), x_finger_1_R=(62, 0, 0), x_finger_2_R=(62, 0, 0), x_thumb_R=(20, 0, -30), x_finger_1_L=(-22, 0, 0), x_finger_2_L=(-30, 0, 0), x_thumb_L=(0, 0, -20), thigh_L=(-20, 0, 10), shin_L=(22, 0, 0), thigh_R=(6, 0, -10), shin_R=(8, 0, 0))
from scipy.optimize import minimize
Pb, Qb = M['bones']; od = list(Pb)
def solve(side, claw, elbow, x0):
    def f(q): T = rig.pose(Pb, Qb, dict(P, **{'upperarm_' + side: q[:3], 'forearm_' + side: (q[3], 0, q[4] * .3)})); c = (T[od.index('hand_' + side)] @ np.append(Qb['claws_' + side], 1))[:3]; e = (T[od.index('forearm_' + side)] @ np.append(Qb['forearm_' + side], 1))[:3]; return ((c - claw) ** 2).sum() * 30 + ((e - elbow) ** 2).sum() * 12 + max(0, q[3] - 5) ** 2 * .01 + max(0, -q[3] - 125) ** 2 * .01 + (np.array(q) ** 2).sum() * 2e-6
    b = min((minimize(f, x, method='Nelder-Mead', options=dict(maxiter=3000)) for x in x0), key=lambda z: z.fun); P['upperarm_' + side], P['forearm_' + side] = tuple(b.x[:3]), (b.x[3], 0, b.x[4] * .3); print(side, b.x.round(), round(b.fun, 3))
k_ = J['chest'][1] / 1.42; solve('R', np.array([-.62, .74, 1.10]) * k_, np.array([-1.40, .92, .30]) * k_, ((0, 30, -20, -80, 0), (-20, 60, -30, -90, 0), (20, 0, -40, -100, 0))); solve('L', np.array([1.30, .50, 1.02]) * k_, np.array([1.25, 1.02, .42]) * k_, ((-20, 0, 15, -10, 0), (0, 0, 0, -20, 0)))
Sx = rig.pose(*M['bones'], P); mo = dict(snarl_L=1, snarl_R=1, brow_angry=1, jaw_open_fix=.6, nostril_flare=.8, lip_upper_up=.5, lip_lower_down=.6)
for p in M['parts']:
    if '_broken' not in p['name']: look.put(p['name'], look.posed(M, p, p['rv'], Sx, mo), A)
q = M['fur']; uv = q['vuv'].copy(); uv[:, 1] = 1 - mesh.FUR_V + uv[:, 1] * mesh.FUR_V * .995 + .0004; look.put('fur', look.posed(M, q, dict(v=q['v'], f=q['f'], n=q['n'], uv=uv), Sx), B)
s = bpy.context.scene; s.render.engine = 'CYCLES'; s.cycles.samples = 48; s.cycles.use_denoising = True; s.cycles.transparent_max_bounces = 24; s.render.resolution_x, s.render.resolution_y = (700, 700) if head else (1000, 760); s.view_settings.view_transform = 'AgX'; s.view_settings.look = 'AgX - Medium High Contrast'; w = bpy.data.worlds.new('w'); s.world = w; w.use_nodes = True; bg = w.node_tree.nodes['Background']; bg.inputs[0].default_value = (.10, .15, .19, 1); bg.inputs[1].default_value = .9
h = rig.pose(*M['bones'], P)[list(M['bones'][0]).index('head')] @ np.append(M['bones'][1]['head'], 1); hc = Vector((h[0], -h[2], h[1]))
def lamp(loc, col, e, size, at): l = bpy.data.lights.new('l', 'AREA'); l.energy = e; l.size = size; l.color = col; o = bpy.data.objects.new('l', l); o.location = loc; bpy.context.collection.objects.link(o); o.rotation_euler = (Vector(at) - o.location).to_track_quat('-Z', 'Y').to_euler()
lamp((-3.2, -4.2, 5.2), (.92, .96, 1.0), 760, 2.0, hc); lamp((3.5, 3.0, 4.6), (.70, .86, 1.0), 620, 2.0, hc); lamp((-4, 2.5, 3.5), (.75, .88, 1.0), 380, 2.0, hc); lamp((3.6, -3.4, .1), (1.0, .62, .38), 60, 1.6, (0, 0, 1.2))
az, el, dist, at, fov = (-30, -3, 2.55, hc + Vector((0, -.12, .02)), 26) if head else (-30, -4, 6.6, Vector((.05, -.1, 1.22 if i == 3 else .92)), 27 if i == 3 else 24)
if head and sys.argv[4] == 'hand': g_ = Sx[od.index('claws_L')] @ np.append(Qb['claws_L'], 1); az, el, dist, at, fov = -20, 12, 2.2, Vector((g_[0], -g_[2], g_[1])), 26
clay.shot(out, az, el, dist, at, fov)
