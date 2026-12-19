"""Project the reference's paired luminous seams onto a temporary subdivided UV body and bake emission."""
import argparse
import json
from pathlib import Path
import sys

import bpy
import numpy as np

cli = argparse.ArgumentParser(description=__doc__)
cli.add_argument("output", type=Path)
cli.add_argument("--gain", type=float, default=1.45)
cli.add_argument("--source", type=Path, help="Optional painted display GLB with eye inserts")
args = cli.parse_args(sys.argv[sys.argv.index("--")+1:])
out = args.output.resolve()
out.mkdir(parents=True)
if args.source:
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=str(args.source.resolve()))
scene = bpy.context.scene
scene.render.engine = "CYCLES"
scene.cycles.samples = 3
scene.render.threads_mode = "FIXED"
scene.render.threads = 6
body, = [o for o in scene.objects if o.type == "MESH" and not o.name.startswith("Eye.")]
work = body.copy()
work.data = body.data.copy()
scene.collection.objects.link(work)
bpy.ops.object.select_all(action="DESELECT")
work.select_set(True)
bpy.context.view_layer.objects.active = work
mod = work.modifiers.new("Projection density", "SUBSURF")
mod.subdivision_type = "SIMPLE"
mod.levels = 2 if args.source else 3
mod.uv_smooth = "NONE"
bpy.ops.object.modifier_apply(modifier=mod.name)
mesh = work.data
v = np.empty(len(mesh.vertices)*3, np.float32)
mesh.vertices.foreach_get("co", v)
v = v.reshape(-1, 3)
low, high = v.min(0), v.max(0)
scale = 21.312 / (high[1] - low[1])
# Positions are in the matched right orthographic view at 1150 px. The design
# repeats on the other flank. Fade the signal near the dorsal and ventral midline.
u = 575 - (v[:, 1] - (high[1]+low[1])/2)*scale*1150/23.5
y = 316.25 + (4.55 - (v[:, 2]-low[2])*scale)*1150/23.5
glow = np.zeros(len(v), np.float32)


def line(points, width, power):
    global glow
    x0, y0 = np.min(points, 0) - width*5
    x1, y1 = np.max(points, 0) + width*5
    region = (u>x0) & (u<x1) & (y>y0) & (y<y1)
    x, z = u[region], y[region]
    d = np.full(len(x), 1e5, np.float32)
    for (a, b), (c, e) in zip(points, points[1:]):
        dx, dz = c-a, e-b
        t = np.clip(((x-a)*dx + (z-b)*dz)/(dx*dx+dz*dz), 0, 1)
        d = np.minimum(d, ((x-a-t*dx)**2+(z-b-t*dz)**2)/width**2)
    glow[region] = np.maximum(glow[region], power*(.84*np.exp(-d) + .16*np.exp(-d/7)))


# Spaced tail lights, light behind the three shoulder plates, and the gill slits.
for x, z, r in [(117,341,3.8), (146,340,4.4), (177,342,4.4), (208,346,4.1), (237,350,3.2)]:
    line([(x-r,z-.4), (x,z), (x+r,z+.5)], 1.45, .95)
for path in [
    [(739,261),(750,265),(759,271),(762,278),(765,289)],
    [(758,247),(775,252),(784,258),(789,267),(790,282),(795,298)],
    [(791,240),(806,246),(816,255),(819,264),(813,279),(811,295)],
]:
    line(path, 1.3, .74)
    line(path[2:4], 2.25, .96)
for x, z in [(940,266), (954,270), (969,274), (983,275)]:
    line([(x-4,z-4), (x,z+1), (x-1,z+9), (x+2,z+17)], .86, .52)
line([(987,276),(994,278),(1002,276),(1008,281),(1018,284)], .96, .45)
glow *= np.clip((np.abs(v[:, 0])*scale - .07)/.22, 0, 1)
attr = mesh.attributes.new("LightAccent", "FLOAT", "POINT")
attr.data.foreach_set("value", glow)
work.data.materials.clear()
mat = bpy.data.materials.new("Temporary projection")
mat.use_nodes = True
work.data.materials.append(mat)
nt = mat.node_tree
nodes = nt.nodes
mask = nodes.new("ShaderNodeAttribute")
mask.attribute_name = "LightAccent"
lamp = nodes.new("ShaderNodeEmission")
lamp.inputs["Color"].default_value = (0.0, .72, 1., 1.)
nt.links.new(mask.outputs["Fac"], lamp.inputs["Strength"])
nt.links.new(lamp.outputs[0], nodes.get("Material Output").inputs["Surface"])
tex = nodes.new("ShaderNodeTexImage")
atlas = bpy.data.images.new("Luminous seams", width=2048, height=2048, alpha=False)
tex.image = atlas
nodes.active = tex
assert "FINISHED" in bpy.ops.object.bake(type="EMIT", margin=5, use_clear=True, use_selected_to_active=False)
atlas.filepath_raw = str(out/"emissive.png")
atlas.file_format = "PNG"
atlas.save()
atlas.pack()
dst = body.active_material.node_tree
tex = dst.nodes.new("ShaderNodeTexImage")
tex.location = (-640, -325)
tex.image = atlas
bsdf = next(n for n in dst.nodes if n.type == "BSDF_PRINCIPLED")
dst.links.new(tex.outputs["Color"], bsdf.inputs["Emission Color"])
bsdf.inputs["Emission Strength"].default_value = args.gain
bpy.data.objects.remove(work, do_unlink=True)
bpy.data.orphans_purge(do_recursive=True)
body.select_set(True)
bpy.context.view_layer.objects.active = body
stats = dict(gain=args.gain, projection_vertices=len(glow), lit=int((glow > .05).sum()),
             body_polygons=len(body.data.polygons))
assert stats["lit"] > 0
(out/"accents.json").write_text(json.dumps(stats, indent=2))
bpy.ops.wm.save_as_mainfile(filepath=str(out/"character.blend"), copy=True, compress=True)
bpy.ops.export_scene.gltf(filepath=str(out/"model.glb"), export_format="GLB",
                         export_tangents=True, export_animations=False)
print(stats)
