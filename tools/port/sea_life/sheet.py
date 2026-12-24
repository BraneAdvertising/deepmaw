#!/usr/bin/env python3
"""Contact sheet of finished models, drawn with Blender in under-water light.   python -I sheet.py out.jpg [--cols 3] [--cell 560x330] [--view side|three|top|lods] [--lod 0] [--phase .3] name ..."""
import bpy, math, os, sys
from mathutils import Vector
from PIL import Image, ImageDraw, ImageFont
HERE = os.path.dirname(os.path.abspath(__file__)); DIR = os.environ.get('SEA_OUT') or os.path.join(HERE, '../../../godot/assets/sea_life'); A = sys.argv[1:]; O = dict(cols='3', cell='560x330', view='three', lod='0', phase='.3', samples='12')
out = A.pop(0); names = []
while A:
    a = A.pop(0)
    if a.startswith('--'): O[a[2:]] = A.pop(0)
    else: names.append(a)
W, H = map(int, O['cell'].split('x')); cols = int(O['cols']); rows = -(-len(names) // cols); sheet = Image.new('RGB', (W * cols, H * rows)); D = ImageDraw.Draw(sheet)


def shot(name, W, H, view, lod, phase, clipname='swim', head=0):
    bpy.ops.wm.read_factory_settings(use_empty=True); import addon_utils; addon_utils.enable('cycles'); bpy.ops.import_scene.gltf(filepath=os.path.join(DIR, name.split(':')[0] + '.glb')); sc = bpy.context.scene; sc.render.engine = 'CYCLES'; sc.render.threads_mode = 'FIXED'; sc.render.threads = int(os.environ.get('SEA_THREADS', 3)); sc.cycles.samples = int(O['samples']); sc.cycles.use_denoising = True; sc.cycles.max_bounces = 4; sc.view_settings.view_transform = 'AgX'; sc.view_settings.look = 'AgX - Medium High Contrast'
    M = [o for o in sc.objects if o.type == 'MESH' and '_LOD' in o.name]; n = {}
    for o in M:          # the vertex colours of the plants steer their swaying, they are no paint
        for a in o.data.color_attributes: a.data.foreach_set('color', [1.] * (4 * len(a.data)))
        k = int(o.name.split('_LOD')[1][0]); n[k] = n.get(k, 0) + sum(len(p.vertices) - 2 for p in o.data.polygons)
        if k != lod: o.hide_render = True
    for o in sc.objects:
        if o.type == 'ARMATURE' and o.animation_data:
            o.animation_data.action = None; T = o.animation_data.nla_tracks
            for i, t in enumerate(T): t.mute = t.name != clipname
            a = next((t.strips[0] for t in T if t.name == clipname), None); sc.frame_set(int(1 + phase * ((a.frame_end - a.frame_start) if a else 24)))
    dg = bpy.context.evaluated_depsgraph_get(); P = []
    for o in M:
        if o.hide_render: continue
        e = o.evaluated_get(dg); m = e.to_mesh(); P += [e.matrix_world @ v.co for v in m.vertices]; e.to_mesh_clear()
    if head: top = max(p.y for p in P); ln = top - min(p.y for p in P); P = [p for p in P if p.y > top - ln * head]
    v = {'side': (1, 0.0, .06), 'three': (1, .62, .28), 'top': (.12, .1, 1), 'front': (.35, 1, .1), 'below': (.8, .6, -.6)}[view]; v = Vector(v).normalized(); q = (-v).to_track_quat('-Z', 'Y'); r = q @ Vector((1, 0, 0)); u = q @ Vector((0, 1, 0)); xs = [p.dot(r) for p in P]; ys = [p.dot(u) for p in P]; zs = [p.dot(v) for p in P]; w, h = max(xs) - min(xs), max(ys) - min(ys); s = max(w * 1.16, h * 1.2 * W / H, 1e-4) + (max(zs) - min(zs)) * .22
    cam = bpy.data.objects.new('c', bpy.data.cameras.new('c')); cam.data.lens = 85; dist = s * 85 / 36; cam.location = r * (max(xs) + min(xs)) / 2 + u * (max(ys) + min(ys)) / 2 + v * (dist + (max(zs) + min(zs)) / 2); cam.rotation_euler = q.to_euler(); cam.data.clip_end = dist * 9; cam.data.clip_start = dist * .01; sc.collection.objects.link(cam); sc.camera = cam
    w = bpy.data.worlds.new('w'); w.use_nodes = True; nt = w.node_tree; g = nt.nodes['Background']; c = nt.nodes.new('ShaderNodeTexCoord'); x = nt.nodes.new('ShaderNodeSeparateXYZ'); m = nt.nodes.new('ShaderNodeMapRange'); m.inputs[1].default_value = -1; nt.links.new(c.outputs['Generated'], x.inputs[0]); nt.links.new(x.outputs[2], m.inputs[0]); k = nt.nodes.new('ShaderNodeValToRGB'); k.color_ramp.elements[0].color = (.008, .035, .06, 1); k.color_ramp.elements[1].color = (.55, .95, 1.1, 1); e = k.color_ramp.elements.new(.52); e.color = (.045, .17, .25, 1); nt.links.new(m.outputs[0], k.inputs[0]); nt.links.new(k.outputs[0], g.inputs[0]); g.inputs[1].default_value = 1.15; sc.world = w
    for rot, en, col, an in (((.35, .35, 0), 3.4, (1, .97, .88), .12), ((1.15, 0, 1.1), .7, (.75, .9, 1), .6)):
        l = bpy.data.objects.new('s', bpy.data.lights.new('s', 'SUN')); l.data.energy = en; l.data.color = col; l.data.angle = an; l.rotation_euler = rot; sc.collection.objects.link(l)
    sc.render.resolution_x = W; sc.render.resolution_y = H; f = os.path.join(bpy.app.tempdir, 'c.png'); sc.render.filepath = f; bpy.ops.render.render(write_still=True); return Image.open(f).convert('RGB'), n


F = ImageFont.load_default(15)
for i, n in enumerate(names):
    k, *o = n.split(':'); cl = 'swim'; hd = 0; view = O['view']; lod = int(O['lod']); ph = float(O['phase'])
    for z in o:
        if z.startswith('l'): lod = int(z[1:])
        elif z.startswith('p'): ph = float(z[1:])
        elif z.startswith('h.'): hd = float(z[1:])
        elif z.startswith('c='): cl = z[2:]
        else: view = z
    im, t = shot(k, W, H, view, lod, ph, cl, hd); x, y = i % cols * W, i // cols * H; sheet.paste(im, (x, y)); D.text((x + 8, y + 6), '%s   %s' % (k.replace('_', ' '), ('LOD%d %d tri' % (lod, t[lod])) if any(z.startswith('l') for z in o) else ' / '.join(str(t[q]) for q in sorted(t)) + ' tri'), fill=(235, 245, 250), font=F); sheet.save(out if out.endswith('png') else out, quality=int(O.get('q', 84))); print(k, flush=True)
