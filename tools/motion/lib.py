"""Shared tool of the clips (docs/MOTION.md, layer 1): key poses set by hand in one file a species, joined by Blender's curves, baked to godot/core/Body/Clips.<Species>.cs.
   Needs Python 3.13 with bpy (pip install bpy==5.2.6, a tool only: nothing of it is in the game).   python tools/motion/deepmaw.py | gormaul.py | ferrox.py | skritch.py   (--blend also saves the poses as a .blend beside it)
Angles in degrees and lengths in R, in the axes of the game: X + the left side, Y up, Z ahead. rx + bows down, ry + turns to the left, rz + lifts the left side.
A walk is one stride: the left foot lands at 0, the right one at 0.5. Start, stop and turn run once, 0 to 1. Legs (and forelegs that walk) are not in here: they stand where the ground is and reach from these hips and shoulders."""
import bpy, os, sys
ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..')
TAIL = [f'tail_{i}' for i in range(1, 11)]
BONES = ['hips', 'spine_1', 'spine_2', 'chest', 'neck_1', 'neck_2', 'head', 'jaw', 'upperarm_L', 'forearm_L', 'hand_L', 'upperarm_R', 'forearm_R', 'hand_R'] + TAIL
F = 64   # frames of a clip

def twice(keys): return [(t / 2, v) for t, v in keys] + [(0.5 + t / 2, v) for t, v in keys]           # the same for both steps
def sides(keys): return [(t / 2, v) for t, v in keys] + [(0.5 + t / 2, -v) for t, v in keys]         # mirrored in the second step
def late(keys, d): return sorted([((t + d) % 1, v) for t, v in keys])
def times(keys, k): return [(t, v * k) for t, v in keys]

def calm(c, nod, tail, up):
    """How strong the up and down of a clip is: everything from the hips to the head adds up, so little is much. nod: bowing of back, neck and head; tail: its whip; up: the way of the hips."""
    for (b, ch), keys in list(c.items()):
        if ch == 'rx' and 'arm' not in b and 'hand' not in b and b != 'jaw': c[b, ch] = times(keys, tail if b.startswith('tail') else nod)
        if ch == 'py': c[b, ch] = times(keys, up)
    return c

def once(c, bone, ch, *keys): c[bone, ch] = [(0.0, 0.0)] + list(keys) + [(1.0, 0.0)]
def bolder(c, hips, rest):
    """The whole clip larger: hips (way and turns) and all the rest"""
    return {(b, ch): times(k, hips if b == 'hips' else rest) for (b, ch), k in c.items()}

def hold(c, b, ch, t, v, over=1.2): c[b, ch] = [(0.0, 0.0), (t, v * over), (min(0.98, t + 0.25), v), (1.0, v)]

def beat(roll, surge, nod, arms, heave=0.02, yaw=0.0):
    """Swimming, one beat of the tail to the left and one to the right, laid over the wave of back and tail that Mover.Swim.cs works out: the body rolls over the side the tail pushes from, surges at every push, and the head answers last and least."""
    c = {('hips', 'pz'): twice([(0.15, -surge), (0.6, surge)]), ('hips', 'py'): twice([(0.1, -heave), (0.55, heave)]), ('hips', 'rz'): sides([(0.05, 0.0), (0.45, roll)]), ('hips', 'rx'): twice([(0.05, 0.35 * nod), (0.55, -0.35 * nod)])}
    for i, b in enumerate(('spine_1', 'spine_2', 'chest')): c[b, 'rz'] = late(sides([(0.05, 0.0), (0.45, -0.22 * roll)]), 0.03 * i); c[b, 'rx'] = late(twice([(0.05, 0.3 * nod), (0.55, -0.3 * nod)]), 0.03 + 0.03 * i); c[b, 'ry'] = late(sides([(0.0, yaw), (0.5, 0.0)]), 0.03 * i)
    c['neck_1', 'rx'] = late(twice([(0.1, nod), (0.6, -nod)]), 0.09); c['neck_2', 'rx'] = late(twice([(0.1, 0.5 * nod), (0.6, -0.5 * nod)]), 0.13); c['head', 'rx'] = late(twice([(0.1, -1.4 * nod), (0.6, 1.4 * nod)]), 0.09)
    c['neck_1', 'rz'] = late(sides([(0.05, 0.0), (0.45, -0.3 * roll)]), 0.08); c['head', 'rz'] = late(sides([(0.05, 0.0), (0.45, 0.12 * roll)]), 0.14); c['head', 'ry'] = late(sides([(0.0, -1.5 * yaw), (0.5, 0.0)]), 0.12); c['neck_1', 'ry'] = late(sides([(0.0, -1.5 * yaw), (0.5, 0.0)]), 0.08)
    for i, b in enumerate(TAIL): c[b, 'rz'] = late(sides([(0.0, 0.0), (0.4, 0.35 * roll)]), 0.05 * i); c[b, 'rx'] = late(twice([(0.1, -0.25 * nod), (0.6, 0.25 * nod)]), 0.05 * i)
    for s, d in (('L', 0.0), ('R', 0.5)): c['upperarm_' + s, 'rx'] = late([(0.0, -arms), (0.5, arms)], 0.1 + d); c['forearm_' + s, 'rx'] = late([(0.0, -0.8 * arms), (0.5, 0.8 * arms)], 0.17 + d); c['hand_' + s, 'rx'] = late([(0.0, -1.5 * arms), (0.5, 1.5 * arms)], 0.25 + d)
    return c

def duck(head, back, tail, arms):
    """It goes under: a breath drawn with the head thrown up, then the head is plunged, the back follows it over like a wheel, and last of all the tail stands out of the water and slides in."""
    c = {}; once(c, 'neck_1', 'rx', (0.13, -0.5 * head), (0.36, head), (0.66, 0.2 * head)); once(c, 'neck_2', 'rx', (0.15, -0.3 * head), (0.39, 0.7 * head), (0.69, 0.1 * head)); once(c, 'head', 'rx', (0.13, -0.3 * head), (0.36, 0.5 * head), (0.62, -0.1 * head)); once(c, 'jaw', 'rx', (0.13, 13.0), (0.28, 0.0))
    for i, b in enumerate(('chest', 'spine_2', 'spine_1')): d = 0.05 * i; once(c, b, 'rx', (0.16 + d, -0.35 * back), (0.42 + d, back), (0.72 + d, 0.0))
    once(c, 'hips', 'rx', (0.2, -0.4 * back), (0.55, 1.3 * back), (0.8, 0.0)); once(c, 'hips', 'py', (0.2, -0.03), (0.5, 0.10), (0.78, 0.0))
    for i, b in enumerate(TAIL): d = 0.022 * i; once(c, b, 'rx', (0.24 + d, -0.3 * tail), (0.56 + d, tail), (0.78 + d, -0.1 * tail))
    for s in 'LR': once(c, 'upperarm_' + s, 'rx', (0.16, -arms), (0.42, 1.2 * arms), (0.75, 0.0)); once(c, 'hand_' + s, 'rx', (0.22, -arms), (0.5, arms), (0.8, 0.0))
    return c

def rise(head, back, shake):
    """It breaks the surface: the head shoots up with the mouth open, falls back, and shakes the water off, twice."""
    c = {}; once(c, 'neck_1', 'rx', (0.18, -head), (0.42, 0.45 * head), (0.62, -0.1 * head)); once(c, 'neck_2', 'rx', (0.21, -0.6 * head), (0.45, 0.3 * head), (0.65, 0.0)); once(c, 'head', 'rx', (0.18, -0.5 * head), (0.42, 0.2 * head), (0.62, 0.0)); once(c, 'jaw', 'rx', (0.16, 18.0), (0.42, 4.0), (0.7, 7.0))
    for i, b in enumerate(('chest', 'spine_2', 'spine_1')): d = 0.03 * i; once(c, b, 'rx', (0.2 + d, -back), (0.46 + d, 0.4 * back), (0.7 + d, 0.0))
    once(c, 'head', 'rz', (0.46, 0.0), (0.54, shake), (0.62, -shake), (0.70, 0.7 * shake), (0.78, -0.4 * shake), (0.86, 0.0)); once(c, 'neck_1', 'rz', (0.47, 0.0), (0.55, 0.6 * shake), (0.63, -0.6 * shake), (0.71, 0.4 * shake), (0.80, 0.0)); once(c, 'hips', 'py', (0.2, 0.07), (0.45, -0.05), (0.7, 0.01))
    return c

def veer(head, back, roll, tail):
    """A turn to the left in the water, held at 1: the head goes round first and the back follows into a bow, the body lies over into the turn, the tail is swept out and holds against the water like a rudder."""
    c = {}; hold(c, 'head', 'ry', 0.14, head); hold(c, 'neck_2', 'ry', 0.18, 0.7 * head); hold(c, 'neck_1', 'ry', 0.22, 0.7 * head); hold(c, 'head', 'rz', 0.2, -0.4 * head)
    for i, b in enumerate(('chest', 'spine_2', 'spine_1')): hold(c, b, 'ry', 0.30 + 0.06 * i, back); hold(c, b, 'rz', 0.32 + 0.06 * i, -0.15 * roll)
    hold(c, 'hips', 'rz', 0.42, -roll)
    for i, b in enumerate(TAIL): hold(c, b, 'ry', min(0.72, 0.4 + 0.035 * i), tail, 1.6)
    return c

def bake(name, chans, loop, names=BONES, n=33, hard=False):
    ob = bpy.data.objects['rig']; ob.animation_data_clear(); axis = {'px': ('location', 0, 1), 'py': ('location', 2, 1), 'pz': ('location', 1, -1), 'rx': ('rotation_euler', 0, 1), 'ry': ('rotation_euler', 2, 1), 'rz': ('rotation_euler', 1, -1)}
    rad = 3.141592653589793 / 180
    for pb in ob.pose.bones: pb.location = (0, 0, 0); pb.rotation_euler = (0, 0, 0)
    for (b, ch), keys in chans.items():
        path, i, sign = axis[ch]; pb = ob.pose.bones.get(b);
        if pb is None: continue
        k = sign * (1 if ch[0] == 'p' else rad)
        for t, v in (keys if not loop or ch == 'pz' and b == 'step' else [(t + n, v) for n in (-1, 0, 1, 2) for t, v in keys]):
            q = getattr(pb, path); q[i] = v * k; pb.keyframe_insert(path, index=i, frame=t * F)
    for layer in ob.animation_data.action.layers:
        for strip in layer.strips:
            for bag in strip.channelbags:
                for fc in bag.fcurves:
                    for p in fc.keyframe_points: p.interpolation = 'BEZIER' if not hard else 'LINEAR'; p.handle_left_type = p.handle_right_type = 'AUTO_CLAMPED'
                    fc.update()
    out = []; sc = bpy.context.scene
    for s in range(n):
        x = s / (n - 1) * F; sc.frame_set(int(x), subframe=x - int(x)); row = []
        h = ob.pose.bones[names[0]]; row += [h.location[0], h.location[2], -h.location[1]]
        for b in names: pb = ob.pose.bones.get(b); e = pb.rotation_euler if pb else (0, 0, 0); row += [e[0], e[2], -e[1]]
        out.append(row)
    ob.animation_data.action.name = name; ob.animation_data.action.use_fake_user = True; return out

def rig(species):
    import json, struct
    with open(os.path.join(ROOT, 'godot/assets/kaiju/' + species + '_f2.glb'), 'rb') as f: f.read(12); n, _ = struct.unpack('<II', f.read(8)); j = json.loads(f.read(n))
    N = j['nodes']; up = {c: i for i, x in enumerate(N) for c in x.get('children', [])}; bpy.ops.wm.read_factory_settings(use_empty=True)
    arm = bpy.data.armatures.new('rig'); ob = bpy.data.objects.new('rig', arm); bpy.context.scene.collection.objects.link(ob); bpy.context.view_layer.objects.active = ob; bpy.ops.object.mode_set(mode='EDIT'); at = {}
    for i in j['skins'][0]['joints']:
        t = N[i].get('translation', [0, 0, 0]); p = at.get(up.get(i), (0, 0, 0)); at[i] = tuple(p[k] + t[k] for k in range(3)); name = N[i]['name']; name = name[2:] if name.startswith('x_tail_') else name; e = arm.edit_bones.new(name); x, y, z = at[i]; e.head = (x, -z, y); e.tail = (x, -z + 0.15, y)   # axes of the bone = axes of the model
        if up.get(i) in at: e.parent = arm.edit_bones[N[up[i]]['name'].replace('x_tail_', 'tail_')]
    e = arm.edit_bones.new('step'); e.head = (1, 0, 0); e.tail = (1, 0.15, 0)   # no bone of the model: it carries the curves of one foot's step
    bpy.ops.object.mode_set(mode='POSE')
    for pb in ob.pose.bones: pb.rotation_mode = 'XYZ'

def write(species, clips, seconds, steps=(), hard=()):
    """clips: (name, channels, loops); seconds: how long start, stop and turn take at house size; steps: (name, channels) of one foot; hard: names of clips with straight lines between the keys, for a machine"""
    rig(species); who = species.capitalize(); src = f'// written by tools/motion/{species}.py: change the key poses there, not here\nnamespace Deepmaw.Core.Body;\n\npublic static class Clips{who}\n{{\n    public static readonly string[] Bones = {{ ' + ', '.join(f'"{b}"' for b in BONES) + ' };\n    /* 33 rows; in a row the way of the hips in 1/1000 R, then every bone about X, Y, Z in 1/100 of a degree */\n'
    src += '    public const float StartTime = %gf, StopTime = %gf, TurnTime = %gf;\n' % tuple(seconds)
    for name, c, loop in clips:
        src += f'    public static readonly short[] {name} =\n    {{\n'
        for r in bake(name.lower(), c, loop, hard=name in hard): src += '        ' + ', '.join([str(round(v * 1000)) for v in r[:3]] + [str(round(v * 5729.5779513)) for v in r[3:]]) + ',\n'
        src += '    };\n'
    for name, c in steps:
        src += f'    /* one foot, 65 rows: out to the side 1/1000 R, height and way 1/1000, heel and toes 1/100 of a degree */\n    public static readonly short[] {name} =\n    {{\n'
        for r in bake(name.lower(), c, True, ['step'], 65, hard=name in hard): src += '        ' + ', '.join([str(round(v * 1000)) for v in r[:3]] + [str(round(v * 5729.5779513)) for v in r[3:5]]) + ',\n'
        src += '    };\n'
    open(os.path.join(ROOT, f'godot/core/Body/Clips.{who}.cs'), 'w').write(src + '}\n')
    if '--blend' in sys.argv: bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ROOT, f'tools/motion/{species}.blend'), compress=True)
    print(species, 'written')
