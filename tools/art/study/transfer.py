"""Transfer the predicted surface colors and material response to a UV-unwrapped Blender quad body."""
import argparse
import json
import sys
from pathlib import Path

import bpy
from mathutils import Matrix, Vector

parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument("painted", type=Path)
parser.add_argument("sculpt", type=Path, help="Original body and six separate eye inserts")
parser.add_argument("output", type=Path)
parser.add_argument("--size", type=int, default=2048)
parser.add_argument("--tint", type=float, nargs=3, default=(1, 1, 1), help="Linear base color multipliers")
parser.add_argument("--deep", action="store_true", help="Wider bake cage for deep overlapping armor plates")
args = parser.parse_args(sys.argv[sys.argv.index("--")+1:])
folder = args.output.resolve()
folder.mkdir(parents=True)
scene = bpy.context.scene
scene.render.engine = "CYCLES"
scene.cycles.device = "CPU"
scene.cycles.samples = 2
scene.render.threads_mode = "FIXED"
scene.render.threads = 6
low, = [obj for obj in scene.objects if obj.type == "MESH"]
assert all(len(face.vertices) == 4 for face in low.data.polygons)


def meshes(file):
    before = set(scene.objects)
    bpy.ops.import_scene.gltf(filepath=str(file.resolve()))
    bpy.context.view_layer.update()
    return [obj for obj in scene.objects if obj not in before and obj.type == "MESH"]


sculpt = meshes(args.sculpt)
eyes = [o for o in sculpt if o.name.startswith("Eye.")]
assert len(eyes) == 6
ref, = [o for o in sculpt if o not in eyes]
length = max(ref.dimensions)
center = sum((ref.matrix_world @ Vector(p) for p in ref.bound_box), Vector()) / 8
bpy.data.objects.remove(ref, do_unlink=True)
high, = meshes(args.painted)
# The material pipeline translates the input box to the origin and scales its length to .99999.
high.matrix_world = Matrix.Translation(center) @ Matrix.Scale(length/.99999, 4) @ high.matrix_world
bpy.context.view_layer.update()
assert abs(max(high.dimensions)/max(low.dimensions) - 1) < .05
src, dst = high.active_material.node_tree, low.active_material.node_tree
images = [n.image for n in src.nodes if n.type == "TEX_IMAGE"]
base, = [im for im in images if im.colorspace_settings.name == "sRGB"]
normals = [n for n in src.nodes if n.type == "NORMAL_MAP"]
normal_source = normals[0].inputs["Color"].links[0].from_node.image
mr, = [im for im in images if im not in (normal_source, base)]
emission = src.nodes.new("ShaderNodeEmission")
sample = src.nodes.new("ShaderNodeTexImage")
src.links.new(sample.outputs["Color"], emission.inputs["Color"])
src.links.new(emission.outputs[0], next(n for n in src.nodes if n.type == "OUTPUT_MATERIAL").inputs["Surface"])
bsdf = next(n for n in dst.nodes if n.type == "BSDF_PRINCIPLED")
strength = .58 if args.deep else .72
next(n for n in dst.nodes if n.type == "NORMAL_MAP").inputs["Strength"].default_value = strength
bpy.ops.object.select_all(action="DESELECT")
low.select_set(True)
high.select_set(True)
bpy.context.view_layer.objects.active = low


def bake(original, name, height):
    sample.image = original
    if original == base:
        mix = src.nodes.new("ShaderNodeVectorMath")
        mix.operation = "MULTIPLY"
        mix.inputs[1].default_value = args.tint
        src.links.new(sample.outputs["Color"], mix.inputs[0])
        src.links.new(mix.outputs["Vector"], emission.inputs["Color"])
    else:
        src.links.new(sample.outputs["Color"], emission.inputs["Color"])
    target = bpy.data.images.new(name, width=args.size, height=args.size, alpha=False)
    target.colorspace_settings.name = original.colorspace_settings.name
    tex = dst.nodes.new("ShaderNodeTexImage")
    tex.image = target
    tex.location = (-640, height)
    dst.nodes.active = tex
    if args.deep:
        target.generated_color = (.042, .043, .046, 1) if original == base else (0, .58, .12, 1)
    result = bpy.ops.object.bake(type="EMIT", use_selected_to_active=True, margin=6, use_clear=not args.deep,
                                 cage_extrusion=(.009 if args.deep else .0045)*length,
                                 max_ray_distance=(.032 if args.deep else .014)*length)
    assert "FINISHED" in result
    target.filepath_raw = str(folder/(name+".png"))
    target.file_format = "PNG"
    target.save()
    target.pack()
    print("Baked", name, target.colorspace_settings.name, flush=True)
    return tex.outputs["Color"]


dst.links.new(bake(base, "base", 730), bsdf.inputs["Base Color"])
split = dst.nodes.new("ShaderNodeSeparateColor")
split.location = (-275, 355)
dst.links.new(bake(mr, "metal-rough", 395), split.inputs[0])
dst.links.new(split.outputs[1], bsdf.inputs["Roughness"])
dst.links.new(split.outputs[2], bsdf.inputs["Metallic"])
bpy.data.objects.remove(high, do_unlink=True)
bpy.data.orphans_purge(do_recursive=True)
low.name = "Abyssal · color study"
low.data.materials[0].name = "Armor"
low.select_set(True)
for eye in eyes:
    # Snap the insert origin back onto the retopologized skin.
    inv = low.matrix_world.inverted()
    location = eye.matrix_world.translation.copy()
    hit, pt, _, _ = low.closest_point_on_mesh(inv @ location)
    assert hit
    shift = (low.matrix_world @ pt) - location
    if shift.length > .012*length:
        raise ValueError(f"Eye no longer near the orbit {eye.name}")
    eye.location += shift
    print(eye.name, "snap", round(shift.length / length, 6))
    eye.parent = low
    eye.matrix_parent_inverse = low.matrix_world.inverted()
bpy.context.view_layer.update()
stats = dict(painted=str(args.painted), reference=str(args.sculpt), quads=len(low.data.polygons),
             strength=strength, deep=args.deep,
             tint=list(args.tint),
             eyes=len(eyes), atlas=args.size, packed=[im.name for im in bpy.data.images if im.packed_file])
(folder/"run.json").write_text(json.dumps(stats, indent=2))
bpy.ops.wm.save_as_mainfile(filepath=str(folder/"character.blend"), copy=True, compress=True)
bpy.ops.export_scene.gltf(filepath=str(folder/"model.glb"), export_format="GLB",
                         export_tangents=True, export_animations=False)
print(stats)
