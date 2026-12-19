"""Separate, editable paired eye inserts. Supply three face-view landmarks for a specific sculpt."""
import argparse
import json
from math import cos, sin, tau
from pathlib import Path
import sys

import bpy
from mathutils import Matrix, Vector
import numpy as np

cli = argparse.ArgumentParser(description=__doc__)
cli.add_argument("model", type=Path)
cli.add_argument("guide", type=Path, help="Directory of the matched face and reverse camera files")
cli.add_argument("output", type=Path)
cli.add_argument("--points", type=float, nargs=9, required=True, help="Three x y radius triples on a 780px face view")
args = cli.parse_args(sys.argv[sys.argv.index("--") + 1:])
if args.output.exists():
    raise FileExistsError(args.output)
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=str(args.model.resolve()))
scene = bpy.context.scene
body = [o for o in scene.objects if o.type == "MESH"]
assert len(body) == 1
shell = body[0]
if not shell.data.uv_layers:
    shell.data.polygons.foreach_set("use_smooth", np.ones(len(shell.data.polygons), dtype=bool))
world = shell.matrix_world.copy()
inverse = world.inverted()
box = [world @ Vector(p) for p in shell.bound_box]
center = sum(box, Vector()) / 8
center.z = min(p.z for p in box)
unit = (max(p.y for p in box) - min(p.y for p in box)) / 21.312


def native(vec):
    return Vector((vec.y, -vec.x, vec.z))


def surface(cam, x, y):
    m = Matrix(cam["camera"])
    pixel = cam["width"]/780
    origin = center + unit*native(m @ Vector(((x-390)*pixel, (370.5-y)*pixel, 0)))
    direction = native(m.to_3x3() @ Vector((0, 0, -1)))
    ok, point, _, _ = shell.ray_cast(inverse @ origin, inverse.to_3x3() @ direction)
    if not ok:
        raise ValueError(f"Cannot locate eye at {x} {y}")
    return world @ point


def material(name, color, metal, rough, glow=0):
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    shader = mat.node_tree.nodes.get("Principled BSDF")
    shader.inputs["Base Color"].default_value = (*color, 1)
    shader.inputs["Metallic"].default_value = metal
    shader.inputs["Roughness"].default_value = rough
    if glow:
        shader.inputs["Emission Color"].default_value = (*color, 1)
        shader.inputs["Emission Strength"].default_value = glow
    return mat


mats = [material("Blue iris", (.002, .64, .95), .1, .23, 2.2),
        material("Obsidian", (.004, .009, .016), .3, .21),
        material("Orbital rim", (.060, .066, .076), .64, .4)]


def eye(name, cam, px, py, radius, side):
    p = surface(cam, px, py)
    # Estimate a local tangent from the actual orbit instead of relying on one triangle normal.
    horizontal = surface(cam, px+5, py) - surface(cam, px-5, py)
    vertical = surface(cam, px, py-3) - surface(cam, px, py+3)
    normal = horizontal.cross(vertical).normalized()
    if side*normal.x < 0:
        normal.negate()
    u = native(Vector((1, 0, -.29)))
    u = (u - normal * normal.dot(u)).normalized()
    v = normal.cross(u)
    size = radius * unit * cam["width"] / 780
    # Profile from lens center, across the socket lip, into the head. The cap closes the back.
    profile = [(.25, .42, 0), (.39, .365, 0), (.52, .29, 1), (.64, .145, 1),
               (.72, .12, 1), (.78, .20, 2), (.88, .255, 2), (.99, .12, 2), (1.06, -.36, 2)]
    points = [normal * (.45*size)]
    faces, slots = [], []
    segments = 36
    for i, (r, z, slot) in enumerate(profile):
        offset = len(points)
        for j in range(segments):
            a = tau*j/segments
            points.append(size*(r*cos(a)*u + .57*r*sin(a)*v + z*normal))
            a0, a1 = offset+j, offset+(j+1)%segments
            faces.append((a0-segments, a0, a1, a1-segments) if i else (0, a0, a1))
            slots.append(slot)
    end = len(points)
    points.append(normal*(-.4*size))
    for j in range(segments):
        faces.append((end, offset+(j+1)%segments, offset+j))
        slots.append(2)
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(points, [], faces)
    for mat in mats:
        mesh.materials.append(mat)
    for face, slot in zip(mesh.polygons, slots):
        face.material_index = slot
        face.use_smooth = True
    obj = bpy.data.objects.new(name, mesh)
    scene.collection.objects.link(obj)
    obj.location = p
    return list(p)


pose = {}
for view, side, label in [("face", -1, "R"), ("reverse", 1, "L")]:
    camera = json.loads((args.guide / (view + ".json")).read_text())
    for index in range(3):
        x, y, r = args.points[index*3:index*3+3]
        name = f"Eye.{index+1:02d}.{label}"
        pose[name] = eye(name, camera, x if side == -1 else 780-x, y, r, side)
args.output.mkdir(parents=True)
with (args.output / "placement.json").open("x") as stream:
    json.dump(dict(source=str(args.model), landmarks=args.points, blender_positions=pose), stream, indent=2)
bpy.ops.export_scene.gltf(filepath=str((args.output/"model.glb").resolve()), export_format="GLB",
                         export_tangents=bool(shell.data.uv_layers), export_animations=False)
print("Eye centers", pose)
