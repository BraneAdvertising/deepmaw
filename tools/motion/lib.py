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
