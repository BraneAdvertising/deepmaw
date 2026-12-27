"""Neutral studio, sized in game units. Also render the two reconstruction stages for fitting."""

import sys
from pathlib import Path
import bpy
from mathutils import Vector, Matrix


def aim(o, target):
    o.rotation_euler = (Vector(target) - o.location).to_track_quat("-Z", "Y").to_euler()


def studio(scene):
    scene.render.engine = "CYCLES"
    scene.cycles.samples = 24
    scene.cycles.use_denoising = True
    scene.render.image_settings.file_format = "PNG"
    scene.view_settings.view_transform = "AgX"
    scene.view_settings.look = "AgX - Medium High Contrast"
    scene.world = bpy.data.worlds.new("Overcast")
    scene.world.color = (0.34, 0.37, 0.41)
    scene.render.resolution_percentage = 100
    studio = bpy.data.collections.new("Studio")
    scene.collection.children.link(studio)

    def add(data, point):
        ob = bpy.data.objects.new(data.name, data)
        studio.objects.link(ob)
        ob.location = point
        return ob

    scene.camera = add(bpy.data.cameras.new("Portrait"), (0, 0, 0))
    for name, xyz, size, power, rgb in [
        ("Softbox", (-4, -5, 7), 5, 760, (1, 0.91, 0.82)),
        ("Rim", (2, 1, 5), 3, 960, (0.62, 0.83, 1)),
        ("Strip", (-1, 5, 3), 3, 355, (1, 0.86, 0.77)),
        ("Catchlight", (-4, 1, 2), 1.5, 100, (0.68, 0.86, 1)),
    ]:
        lamp = bpy.data.lights.new(name, "AREA")
        lamp.energy = power
        lamp.size = size
        lamp.color = rgb
        aim(add(lamp, xyz), (0, 0, 1))
    m = bpy.data.meshes.new("Sweep")
    m.from_pydata(
        [(-100, -100, 0), (100, -100, 0), (100, 100, 0), (-100, 100, 0)],
        [],
        [(0, 1, 2, 3)],
    )
    floor = add(m, (0, 0, -0.003))
    floor.data.materials.append(bpy.data.materials.new("Pewter"))
    floor.active_material.diffuse_color = (0.215, 0.211, 0.214, 1)
    return studio


def camera(scene, name, width):
    # Target coordinates expressed as forward, lateral, height.
    (x, y, z), (a, b, c), w, h = {
        "Quarter": ((-0.72, 0, 1.16), (0.59, -1, 0.125), 6.26, 0.563),
        "Profile": ((-0.96, 0, 1.2), (0, -1, 0.002), 6.47, 0.48),
        "Overhead": ((-0.96, 0, 1.2), (0, -0.001, 1), 6.47, 0.55),
        "Front": ((0.8, 0, 1.2), (1, 0, 0.035), 4, 0.76),
        "Head": ((1.3, 0, 1.57), (0.54, -1, 0.09), 2.54, 0.75),
        "Tail": ((-3.43, 0, 1.055), (0.36, -1, 0.32), 1.26, 0.56),
        "Other": ((1.3, 0, 1.57), (0.55, 1, 0.09), 2.54, 0.75),
    }[name]
    if scene.get("stage") == "Juvenile":
        if name in ("Head", "Other"):
            x, z, w = 1.44, 1.64, 2.79
        elif name == "Tail":
            x, z, w = -3.83, 1.1, 1.49
        else:
            x, z, w = x - 0.08, 1.32, w * 1.12
    cam = scene.camera
    cam.data.type = "ORTHO"
    cam.data.ortho_scale = w
    target = Vector((y, -x, z))
    cam.location = target + Vector((b, -a, c)).normalized() * 14
    aim(cam, target)
    scene.render.resolution_x = width
    scene.render.resolution_y = round(width * h)


def render(out, scene, name, size, samples, suffix=""):
    camera(scene, name, size)
    scene.cycles.samples = samples
    scene.render.filepath = str(out / (name + suffix + ".png"))
    bpy.ops.render.render(write_still=True)


if __name__ == "__main__":
    args = sys.argv[sys.argv.index("--") + 1 :]
    out = Path(args[0]).resolve()
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    bpy.ops.import_scene.gltf(filepath=str(out / "model.glb"))
    (body,) = scene.objects
    pts = [body.matrix_world @ Vector(p) for p in body.bound_box]
    lo = Vector(map(min, zip(*pts)))
    hi = Vector(map(max, zip(*pts)))
    rate = 6 / (hi.y - lo.y)
    body.matrix_world = (
        Matrix.Translation((0, -2, 0))
        @ Matrix.Scale(rate, 4)
        @ Matrix.Translation((-(hi.x + lo.x) * 0.5, -lo.y, -lo.z))
        @ body.matrix_world
    )
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    print("Extents", tuple(body.dimensions), flush=True)
    bpy.ops.object.shade_smooth()
    studio(scene)
    for name in args[1:]:
        render(out, scene, name, 880, 3)
