"""Matched clay views. Run in Blender 4.5 with art/Abyssal.blend open in background mode."""
import argparse
import json
import sys
from math import radians
from pathlib import Path

import bpy
import numpy as np
from mathutils import Matrix, Vector

parser = argparse.ArgumentParser()
parser.add_argument("output", type=Path)
parser.add_argument("--mesh", type=Path, help="Unscaled, Y-up PLY/GLB or the editable character blend")
parser.add_argument("--yaw", type=float, default=0, help="Rotation about Z to point the nose along +X")
parser.add_argument("--size", type=int, default=1440)
parser.add_argument("--samples", type=int, default=8)
parser.add_argument("--painted", action="store_true", help="Keep imported PBR for a separate review")
parser.add_argument("--exposure", type=float, default=0, help="Optional exposure offset for a separate portrait")
parser.add_argument("--save", action="store_true", help="Also save an isolated copy of the imported subject")
parser.add_argument("--views", nargs="+", default=["front", "rear", "left", "right", "overhead"])
args = parser.parse_args(sys.argv[sys.argv.index("--") + 1:])
out = args.output.resolve()
out.mkdir(parents=True, exist_ok=True)
scene = next(s for s in bpy.data.scenes if "clay study" in s.name)
bpy.context.window.scene = scene
assert scene.view_layers[0].material_override
bpy.data.objects["Stage"].hide_render = True
camera = scene.camera
camera.data.type = "ORTHO"
scene.render.film_transparent = True
scene.render.image_settings.file_format = "PNG"
scene.render.image_settings.color_mode = "RGBA"
scene.render.resolution_percentage = 100
scene.cycles.samples = args.samples
scene.cycles.seed = 7
scene.cycles.use_denoising = True
scene.render.threads_mode = "FIXED"
scene.render.threads = 8
scene.view_settings.exposure += args.exposure

# Keep the source scene, material override and all five lights. Only replace the subject in memory.
if args.mesh:
    for obj in scene.objects:
        if obj.type not in ("CAMERA", "LIGHT"):
            obj.hide_render = True
    before = set(bpy.data.objects)
    path = str(args.mesh.resolve())
    if args.mesh.suffix.lower() == ".ply":
        bpy.ops.wm.ply_import(filepath=path, forward_axis="NEGATIVE_Z", up_axis="Y")
    elif args.mesh.suffix.lower() == ".glb":
        bpy.ops.import_scene.gltf(filepath=path)
    elif args.mesh.suffix.lower() == ".blend":
        with bpy.data.libraries.load(path, link=False) as (library, target):
            target.objects = list(library.objects)
        for obj in target.objects:
            if obj.type == "MESH":
                scene.collection.objects.link(obj)
        bpy.context.view_layer.update()
    else:
        raise ValueError("Expected a PLY, GLB or character blend")
    imported = set(bpy.data.objects) - before
    meshes = [o for o in imported if o.type == "MESH"]
    for obj in imported:
        if obj.type == "LIGHT":
            obj.hide_render = True
    assert meshes
    rotate = Matrix.Rotation(radians(args.yaw), 4, "Z")
    vertices = []
    for obj in meshes:
        co = np.empty(len(obj.data.vertices) * 3, np.float32)
        obj.data.vertices.foreach_get("co", co)
        m = np.array(rotate @ obj.matrix_world)
        vertices.append(co.reshape(-1, 3) @ m[:3, :3].T + m[:3, 3])
        obj.data.polygons.foreach_set("use_smooth", np.ones(len(obj.data.polygons), dtype=bool))
        if not obj.data.materials:
            obj.data.materials.append(scene.view_layers[0].material_override)
    points = np.vstack(vertices)
    assert np.isfinite(points).all()
    low, high = points.min(axis=0), points.max(axis=0)
    center = (low + high) / 2
    center[2] = low[2]
    # One uniform scale. No reshaping the feet, body or crest to fit a view.
    scale = 21.312 / (high[0] - low[0])
    transform = Matrix.Scale(scale, 4) @ Matrix.Translation(-Vector(center)) @ rotate
    for obj in imported:
        if obj.parent not in imported:
            obj.matrix_world = transform @ obj.matrix_world
    print("Bounds in studio", (high - low) * scale, "faces", sum(len(m.data.polygons) for m in meshes))
    del vertices, points
    if args.painted:
        scene.view_layers[0].material_override = None
    if args.save:
        # Remove the old subject only from this background process, never from its source file.
        for other in list(bpy.data.scenes):
            if other != scene:
                bpy.data.scenes.remove(other)
        for obj in list(scene.objects):
            if obj not in imported and obj.type not in ("LIGHT", "CAMERA"):
                bpy.data.objects.remove(obj, do_unlink=True)
        bpy.data.orphans_purge(do_recursive=True)
        subject = max(meshes, key=lambda obj: len(obj.data.polygons))
        bpy.ops.object.select_all(action="DESELECT")
        subject.select_set(True)
        bpy.context.view_layer.objects.active = subject
        scene.name = "Abyssal  /  " + ("Material test" if args.painted else "High resolution clay")
elif args.painted or args.save:
    parser.error("--painted and --save need an imported asset")

# Animal left is +Y. Camera positions are relative to the aim point.
full = (0, 0, 4.55)
head = (8.2, 0, 5.4)
views = {
    "front": ((1, 0, 0), full, 12.8, 1),
    "rear": ((-1, 0, 0), full, 12.8, 1),
    "left": ((0, 1, 0), full, 23.5, .55),
    "right": ((0, -1, 0), full, 23.5, .55),
    "overhead": ((0, 0, 1), (0, 0, 4), 23.5, .55),
    "quarter": ((.54, -1, .115), full, 22.5, .57),
    "face": ((.35, -1, .02), head, 7.65, .95),
    "reverse": ((.35, 1, .02), head, 7.65, .95),
    "brow": ((.35, -1, .02), (9.45, 0, 5.45), 3.85, .65),
    "brow_left": ((.35, 1, .02), (9.45, 0, 5.45), 3.85, .65),
    "haunches": ((-.53, -1, .06), (-2.85, 0, 3), 10.8, .78),
}
for name in args.views:
    direction, target, width, aspect = views[name]
    dest = out / (name + ".png")
    if dest.exists():
        raise FileExistsError(dest)
    camera.location = Vector(target) + 42 * Vector(direction).normalized()
    camera.rotation_euler = ((Vector(target) - camera.location).to_track_quat("-Z", "Y").to_euler()
                             if name != "overhead" else (0, 0, 0))
    camera.data.ortho_scale = width
    scene.render.resolution_x = args.size
    scene.render.resolution_y = round(aspect * args.size)
    scene.render.filepath = str(dest)
    bpy.ops.render.render(write_still=True, scene=scene.name)
    with dest.with_suffix(".json").open("x") as stream:
        json.dump(dict(subject=args.mesh.name if args.mesh else "Studio", yaw=args.yaw,
                       camera=list(map(list, camera.matrix_world)), width=width,
                       samples=args.samples, seed=scene.cycles.seed,
                       exposure=scene.view_settings.exposure,
                       material="PBR" if args.painted else "clay"), stream, indent=2)

if args.save:
    dest = out / "studio.blend"
    if dest.exists():
        raise FileExistsError(dest)
    scene.render.filepath = "//preview-"
    for area in bpy.context.screen.areas:
        if area.type == "VIEW_3D":
            space = area.spaces.active
            space.region_3d.view_perspective = "CAMERA"
            space.region_3d.view_camera_zoom = 12
            space.overlay.show_overlays = False
            if args.painted:
                space.shading.color_type = "TEXTURE"
    bpy.ops.wm.save_as_mainfile(filepath=str(dest), copy=True, compress=True)
