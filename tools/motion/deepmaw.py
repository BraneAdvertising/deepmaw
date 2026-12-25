"""Key poses of DEEPMAW, set by hand and joined by Blender's curves (docs/MOTION.md, layer 1).
   python3 with bpy (pip install bpy==5.2.6, needs Python 3.13):  python tools/motion/deepmaw.py   -> godot/core/Body/Clips.Deepmaw.cs (and tools/motion/deepmaw.blend with --blend)
Angles in degrees and lengths in R, in the axes of the game: X + the left side, Y up, Z ahead. rx + bows down, ry + turns to the left, rz + lifts the left side.
A walk is one stride: the left foot lands at 0, the right one at 0.5. Start, stop and turn run once, 0 to 1. Legs are not in here: they stand where the ground is (Mover.Step) and reach from these hips."""
import bpy, os, sys
ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..')
TAIL = [f'tail_{i}' for i in range(1, 11)]
BONES = ['hips', 'spine_1', 'spine_2', 'chest', 'neck_1', 'neck_2', 'head', 'jaw', 'upperarm_L', 'forearm_L', 'hand_L', 'upperarm_R', 'forearm_R', 'hand_R'] + TAIL
F = 64   # frames of a clip

def twice(keys): return [(t / 2, v) for t, v in keys] + [(0.5 + t / 2, v) for t, v in keys]           # the same for both steps
def sides(keys): return [(t / 2, v) for t, v in keys] + [(0.5 + t / 2, -v) for t, v in keys]         # mirrored in the second step
def late(keys, d): return sorted([((t + d) % 1, v) for t, v in keys])
def times(keys, k): return [(t, v * k) for t, v in keys]

def heavy():
    """A giant: it falls onto each foot, the weight goes over it, the breast sinks after the hips, the head after the breast, and the tail tells the step to its tip last of all."""
    c = {('hips', 'px'): sides([(0.08, 0.0), (0.42, 0.115), (0.7, 0.10)]), ('hips', 'py'): twice([(0.0, 0.0), (0.22, -0.055), (0.62, 0.035), (0.85, 0.03)]), ('hips', 'pz'): twice([(0.1, 0.03), (0.6, -0.03)]),
         ('hips', 'rx'): twice([(0.02, 0.0), (0.24, 4.5), (0.7, -2.5)]), ('hips', 'ry'): sides([(0.0, -10), (0.5, -1.5)]), ('hips', 'rz'): sides([(0.05, -1.5), (0.32, 7.5), (0.72, 4.0)])}
    yaw, sink, roll = sides([(0.06, 5.5), (0.55, 1.0)]), twice([(0.0, -1.0), (0.3, 3.0), (0.75, -2.2)]), sides([(0.05, 1.0), (0.32, -3.0), (0.72, -1.6)])
    for i, b in enumerate(('spine_1', 'spine_2', 'chest')): c[b, 'ry'] = late(yaw, 0.02 * i); c[b, 'rx'] = late(times(sink, 0.6 + 0.3 * i), 0.02 + 0.02 * i); c[b, 'rz'] = late(roll, 0.015 * i)
    nod = twice([(0.02, -2.0), (0.4, 8.5), (0.82, -5.5)])   # the head is heavy: it goes on down when the body has already stopped, and is thrown up again
    c['neck_1', 'rx'] = late(nod, 0.05); c['neck_2', 'rx'] = late(times(nod, 0.6), 0.075); c['head', 'rx'] = late(times(nod, -0.75), 0.045)
    c['neck_1', 'ry'] = late(times(yaw, -0.9), 0.07); c['neck_2', 'ry'] = late(times(yaw, -0.5), 0.10); c['head', 'ry'] = late(times(yaw, -0.5), 0.12); c['neck_1', 'rz'] = late(times(roll, -0.6), 0.06); c['head', 'rz'] = late(sides([(0.3, 4.0), (0.7, 2.0)]), 0.10)
    c['jaw', 'rx'] = late(twice([(0.0, 0.5), (0.3, 4.0), (0.6, 0.8)]), 0.05)
    for i, b in enumerate(TAIL): c[b, 'ry'] = late(sides([(0.02, 6.5 if i == 0 else 3.2 + 0.35 * i), (0.5, 0.8)]), 0.045 * i); c[b, 'rx'] = late(times(twice([(0.02, 0.5), (0.35, -1.0), (0.8, 0.9)]), 0.8 + 0.28 * i), 0.04 + 0.028 * i)
    arms(c, 1.0); return c

def arms(c, k):
    swing = sides([(0.1, 9.0), (0.55, 1.0)])
    for s, g in (('L', 1), ('R', -1)):
        c['upperarm_' + s, 'rx'] = late(times(swing, g * k), 0.06); c['forearm_' + s, 'rx'] = late(twice([(0.05, -4.0 * k), (0.4, 7.0 * k), (0.8, -5.0 * k)]), 0.05); c['hand_' + s, 'rx'] = late(twice([(0.05, -6.0 * k), (0.45, 13.0 * k), (0.85, -9.0 * k)]), 0.085)

def light():
    """A young one runs: the body pitches over the standing leg and stretches out in the air, the tail whips up and down behind it."""
    c = {('hips', 'px'): sides([(0.05, 0.0), (0.4, 0.05)]), ('hips', 'py'): twice([(0.0, 0.0), (0.25, -0.035), (0.75, 0.03)]), ('hips', 'rx'): twice([(0.0, -1.0), (0.25, 5.5), (0.72, -5.0)]), ('hips', 'ry'): sides([(0.0, -12), (0.5, -2)]), ('hips', 'rz'): sides([(0.05, 0), (0.3, 7), (0.7, 3)])}
    yaw, sink = sides([(0.05, 6), (0.55, 1)]), twice([(0.0, -1.5), (0.3, 3.0), (0.78, -3.2)])
    for i, b in enumerate(('spine_1', 'spine_2', 'chest')): c[b, 'ry'] = late(yaw, 0.02 * i); c[b, 'rx'] = late(sink, 0.03 * i); c[b, 'rz'] = late(sides([(0.3, -2.5), (0.7, -1)]), 0.02 * i)
    nod = twice([(0.05, -3), (0.42, 6.5), (0.85, -6)]); c['neck_1', 'rx'] = late(nod, 0.06); c['neck_2', 'rx'] = late(times(nod, 0.5), 0.09); c['head', 'rx'] = late(times(nod, -1.0), 0.05)
    c['neck_1', 'ry'] = late(times(yaw, -0.9), 0.06); c['neck_2', 'ry'] = late(times(yaw, -0.5), 0.09); c['head', 'ry'] = late(times(yaw, -0.6), 0.11); c['jaw', 'rx'] = late(twice([(0.0, 0.5), (0.35, 5), (0.7, 1)]), 0.05)
    for i, b in enumerate(TAIL): c[b, 'ry'] = late(sides([(0.02, 8 if i == 0 else 3 + 0.3 * i), (0.5, 1)]), 0.05 * i); c[b, 'rx'] = late(times(twice([(0.0, 0.8), (0.35, -1.5), (0.82, 1.6)]), 0.8 + 0.25 * i), 0.05 + 0.03 * i)
    arms(c, 1.4); return c

def calm(c, nod, tail, up):
    """How strong the up and down of a clip is: everything from the hips to the head adds up, so little is much. nod: bowing of back, neck and head; tail: its whip; up: the way of the hips."""
    for (b, ch), keys in list(c.items()):
        if ch == 'rx' and 'arm' not in b and 'hand' not in b and b != 'jaw': c[b, ch] = times(keys, tail if b.startswith('tail') else nod)
        if ch == 'py': c[b, ch] = times(keys, up)
    return c

def once(c, bone, ch, *keys): c[bone, ch] = [(0.0, 0.0)] + list(keys) + [(1.0, 0.0)]
def start():
    """It gathers itself: back and down onto the hind legs, then the breast is thrown ahead, the neck reaches out and the tail comes up to balance it."""
    c = {}; once(c, 'hips', 'pz', (0.16, -0.10), (0.42, 0.07), (0.7, -0.01)); once(c, 'hips', 'py', (0.17, -0.10), (0.42, 0.03), (0.7, -0.01)); once(c, 'hips', 'rx', (0.16, -4.5), (0.40, 8.0), (0.68, -1.5))
    for i, b in enumerate(('spine_1', 'spine_2', 'chest')): d = 0.025 * i; once(c, b, 'rx', (0.15 + d, -2.0), (0.38 + d, 4.0), (0.68 + d, -1.0))
    once(c, 'neck_1', 'rx', (0.20, 9.0), (0.47, -9.0), (0.74, 2.0)); once(c, 'neck_2', 'rx', (0.23, 6.0), (0.5, -6.0), (0.77, 1.5)); once(c, 'head', 'rx', (0.18, -7.0), (0.47, 6.0), (0.75, -1.5)); once(c, 'jaw', 'rx', (0.42, 6.0), (0.7, 1.0))
    for i, b in enumerate(TAIL): d = 0.02 * i; once(c, b, 'rx', (0.16 + d, -1.6), (0.42 + d, 3.2), (0.70 + d, -0.8))
    for s in 'LR': once(c, 'upperarm_' + s, 'rx', (0.2, 14), (0.48, -16), (0.75, 4)); once(c, 'hand_' + s, 'rx', (0.26, -10), (0.54, 16), (0.8, -4))
    return c
def stop():
    """The mass goes on: hips and breast run up against the forward leg, the head swings down, the tail flies up behind; then everything rocks back and settles, the tip of the tail last."""
    c = {}; once(c, 'hips', 'pz', (0.17, 0.075), (0.46, -0.05), (0.74, 0.01)); once(c, 'hips', 'py', (0.2, -0.09), (0.46, 0.0), (0.74, -0.01)); once(c, 'hips', 'rx', (0.17, 7.5), (0.46, -5.0), (0.74, 1.2))
    for i, b in enumerate(('spine_1', 'spine_2', 'chest')): d = 0.025 * i; once(c, b, 'rx', (0.17 + d, 3.5), (0.46 + d, -3.0), (0.74 + d, 0.8))
    once(c, 'neck_1', 'rx', (0.24, 11.0), (0.53, -8.0), (0.8, 2.0)); once(c, 'neck_2', 'rx', (0.27, 6.0), (0.56, -5.0), (0.82, 1.2)); once(c, 'head', 'rx', (0.22, -6.0), (0.55, 6.0), (0.82, -1.5)); once(c, 'jaw', 'rx', (0.28, 7.0), (0.6, 1.0))
    for i, b in enumerate(TAIL): d = 0.022 * i; once(c, b, 'rx', (0.17 + d, 3.4), (0.46 + d, -2.4), (0.72 + d, 0.8))
    for s in 'LR': once(c, 'upperarm_' + s, 'rx', (0.22, -20), (0.52, 10), (0.8, -3)); once(c, 'hand_' + s, 'rx', (0.28, 18), (0.58, -10), (0.84, 3))
    return c
def turn():
    """To the left, held at 1 for as long as it turns: the head looks first, neck and breast follow, the hips lean in last, the tail is left outside and comes after."""
    c = {}
    def hold(b, ch, t, v, over=1.2): c[b, ch] = [(0.0, 0.0), (t, v * over), (min(0.98, t + 0.25), v), (1.0, v)]
    hold('head', 'ry', 0.16, 11); hold('head', 'rz', 0.2, -5); hold('neck_2', 'ry', 0.22, 9); hold('neck_1', 'ry', 0.28, 9); hold('chest', 'ry', 0.36, 6); hold('spine_2', 'ry', 0.42, 6); hold('spine_1', 'ry', 0.48, 5)
    hold('chest', 'rz', 0.4, -3); hold('spine_1', 'rz', 0.45, -2); hold('hips', 'rz', 0.5, -5); hold('hips', 'px', 0.45, 0.07); hold('hips', 'py', 0.3, -0.05); hold('neck_1', 'rx', 0.25, 4); hold('head', 'rx', 0.25, -3)
    for i, b in enumerate(TAIL): hold(b, 'ry', min(0.72, 0.3 + 0.045 * i), 1.6 + 0.25 * i, 1.5)
    return c

def bake(name, chans, loop):
    ob = bpy.data.objects['deepmaw']; ob.animation_data_clear(); axis = {'px': ('location', 0, 1), 'py': ('location', 2, 1), 'pz': ('location', 1, -1), 'rx': ('rotation_euler', 0, 1), 'ry': ('rotation_euler', 2, 1), 'rz': ('rotation_euler', 1, -1)}
    rad = 3.141592653589793 / 180
    for pb in ob.pose.bones: pb.location = (0, 0, 0); pb.rotation_euler = (0, 0, 0)
    for (b, ch), keys in chans.items():
        path, i, sign = axis[ch]; pb = ob.pose.bones[b]; k = sign * (1 if ch[0] == 'p' else rad)
        for t, v in (keys if not loop else [(t + n, v) for n in (-1, 0, 1, 2) for t, v in keys]):
            q = getattr(pb, path); q[i] = v * k; pb.keyframe_insert(path, index=i, frame=t * F)
    for layer in ob.animation_data.action.layers:
        for strip in layer.strips:
            for bag in strip.channelbags:
                for fc in bag.fcurves:
                    for p in fc.keyframe_points: p.interpolation = 'BEZIER'; p.handle_left_type = p.handle_right_type = 'AUTO_CLAMPED'
                    fc.update()
    n = 33; out = []; sc = bpy.context.scene
    for s in range(n):
        x = s / (n - 1) * F; sc.frame_set(int(x), subframe=x - int(x)); row = []
        h = ob.pose.bones['hips']; row += [h.location[0], h.location[2], -h.location[1]]
        for b in BONES: e = ob.pose.bones[b].rotation_euler; row += [e[0], e[2], -e[1]]
        out.append(row)
    ob.animation_data.action.name = name; ob.animation_data.action.use_fake_user = True; return out

def rig():
    import json, struct
    with open(os.path.join(ROOT, 'godot/assets/kaiju/deepmaw_f2.glb'), 'rb') as f: f.read(12); n, _ = struct.unpack('<II', f.read(8)); j = json.loads(f.read(n))
    N = j['nodes']; up = {c: i for i, x in enumerate(N) for c in x.get('children', [])}; bpy.ops.wm.read_factory_settings(use_empty=True)
    arm = bpy.data.armatures.new('deepmaw'); ob = bpy.data.objects.new('deepmaw', arm); bpy.context.scene.collection.objects.link(ob); bpy.context.view_layer.objects.active = ob; bpy.ops.object.mode_set(mode='EDIT'); at = {}
    for i in j['skins'][0]['joints']:
        t = N[i].get('translation', [0, 0, 0]); p = at.get(up.get(i), (0, 0, 0)); at[i] = tuple(p[k] + t[k] for k in range(3)); e = arm.edit_bones.new(N[i]['name']); x, y, z = at[i]; e.head = (x, -z, y); e.tail = (x, -z + 0.15, y)   # axes of the bone = axes of the model
        if up.get(i) in at: e.parent = arm.edit_bones[N[up[i]]['name']]
    bpy.ops.object.mode_set(mode='POSE')
    for pb in ob.pose.bones: pb.rotation_mode = 'XYZ'

rig(); clips = [('Heavy', calm(heavy(), 0.5, 0.65, 0.5), True), ('Light', calm(light(), 0.3, 0.35, 0.3), True), ('Start', calm(start(), 0.85, 0.8, 0.8), False), ('Stop', calm(stop(), 0.85, 0.8, 0.8), False), ('Turn', turn(), False)]
src = '// written by tools/motion/deepmaw.py: change the key poses there, not here\nnamespace Deepmaw.Core.Body;\n\npublic static class ClipsDeepmaw\n{\n    public static readonly string[] Bones = { ' + ', '.join(f'"{b}"' for b in BONES) + ' };\n    /* 33 rows; in a row the way of the hips in 1/1000 R, then every bone about X, Y, Z in 1/100 of a degree */\n'
for name, c, loop in clips:
    rows = bake(name.lower(), c, loop); src += f'    public static readonly short[] {name} =\n    {{\n'
    for r in rows: src += '        ' + ', '.join([str(round(v * 1000)) for v in r[:3]] + [str(round(v * 5729.5779513)) for v in r[3:]]) + ',\n'
    src += '    };\n'
open(os.path.join(ROOT, 'godot/core/Body/Clips.Deepmaw.cs'), 'w').write(src + '}\n')
if '--blend' in sys.argv: bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ROOT, 'tools/motion/deepmaw.blend'), compress=True)
print('clips written')
