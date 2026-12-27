"""Film the editable scenes under the same lights, framing each by body length."""

import bpy
from mathutils import Vector
from pathlib import Path
import sys

args = sys.argv[sys.argv.index("--") + 1 :]
base, out = map(Path, args[:2])
width, quality = map(int, args[2:4])
studio = out.parent / "studio"
studio.mkdir(exist_ok=True)
paths = {
    "Hatchling": base / "Delivery/Hatchling.blend",
    "Reef Stalker": out / "Juvenile.blend",
    "Adult": Path("art/Abyssal.blend"),
}
for age in args[4:]:
    bpy.ops.wm.open_mainfile(
        filepath=str(paths[age].resolve()), load_ui=False, use_scripts=False
    )
    sc = bpy.context.scene
    adult = age == "Adult"
    if not adult:
        bpy.data.objects["Abyssal"].animation_data.action = bpy.data.actions["Idle"]
    sc.frame_set(1 if adult else 0)
    for o in sc.objects:
        if o.type == "LIGHT":
            o.hide_render = True
    floor = sc.objects["Stage" if adult else "Sweep"]
    floor.location.z = -0.005
    floor.data.materials.clear()
    mat = bpy.data.materials.new("Basalt")
    mat.use_nodes = True
    shader = mat.node_tree.nodes.get("Principled BSDF")
    shader.inputs["Base Color"].default_value = (0.045, 0.059, 0.078, 1)
    shader.inputs["Roughness"].default_value = 0.68
    shader.inputs["Emission Color"].default_value = (0.017, 0.027, 0.044, 1)
    shader.inputs["Emission Strength"].default_value = 0.37
    floor.data.materials.append(mat)
    sky = sc.world = bpy.data.worlds.new("Blue hour")
    sky.use_nodes = True
    sky.node_tree.nodes["Background"].inputs[0].default_value = (0.015, 0.022, 0.036, 1)
    sky.node_tree.nodes["Background"].inputs[1].default_value = 0.5
    length, offset = {
        "Hatchling": (5.97, -0.987),
        "Reef Stalker": (6.70, -1.09),
        "Adult": (21.31, 0),
    }[age]

    # Coordinates in fractions of the body length, from nose to tail.
    def point(a, b, c):
        x, y, z = a * length + offset, b * length, c * length
        return Vector((x, y, z) if adult else (y, -x, z))

    def look(obj, position, target):
        obj.location = position
        obj.rotation_euler = (target - position).to_track_quat("-Z", "Y").to_euler()

    for key, position, radius, power, color in [
        ("Key", (0.23, -0.55, 0.72), 0.47, 7.4, (1, 0.88, 0.76)),
        ("Edge", (-0.24, 0.24, 0.49), 0.31, 8.3, (0.32, 0.71, 1)),
        ("Top", (0.46, 0.3, 0.49), 0.32, 6.1, (1, 0.74, 0.54)),
        ("Fill", (0.55, -0.47, 0.19), 0.33, 3.7, (0.58, 0.79, 1)),
        ("Tail", (-0.42, -0.25, 0.34), 0.31, 2.22, (0.51, 0.74, 1)),
    ]:
        data = bpy.data.lights.new(key, "AREA")
        data.shape = "DISK"
        data.size = radius * length
        data.energy = power * length**2
        data.color = color
        obj = bpy.data.objects.new(key, data)
        sc.collection.objects.link(obj)
        look(obj, point(*position), point(0.13, 0, 0.155))
    cam = bpy.data.objects.new("Growth", bpy.data.cameras.new("Growth"))
    sc.collection.objects.link(cam)
    sc.camera = cam
    cam.data.type = "ORTHO"
    r = sc.render
    r.engine = "CYCLES"
    r.resolution_percentage = 100
    r.use_border = False
    r.use_compositing = False
    r.film_transparent = False
    r.image_settings.file_format = "PNG"
    r.image_settings.color_mode = "RGB"
    r.image_settings.color_depth = "8"
    sc.cycles.samples = quality
    sc.cycles.max_bounces = 5
    sc.cycles.use_denoising = True
    sc.view_settings.view_transform = "AgX"
    sc.view_settings.look = "AgX - Medium High Contrast"
    sc.view_settings.exposure = 0.18

    def shoot(file, center, eye, size, ratio, scale=1):
        location = point(*eye) - point(0, 0, 0) + point(*center)
        look(cam, location, point(*center))
        cam.data.ortho_scale = length * size
        r.resolution_x = round(width * scale)
        r.resolution_y = round(width * scale * ratio)
        r.filepath = str(file)
        bpy.ops.render.render(write_still=True)

    if age == "Reef Stalker":
        shoot(out / "Quarter.png", (0.035, 0, 0.197), (1.21, -2, 0.26), 1.015, 0.5625)
        shoot(out / "Head.png", (0.395, 0, 0.253), (0.77, -2, 0.16), 0.387, 0.7, 0.78)
    shoot(
        out / "Profile.png" if age == "Reef Stalker" else studio / (age + ".png"),
        (0, 0, 0.199),
        (0.012, -2, 0.087),
        1.085,
        0.465,
        0.8,
    )
