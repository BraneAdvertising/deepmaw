"""Render the Stalk scene against transparency with the quieter glow of the small original reference."""

from pathlib import Path
import sys
import bpy
from mathutils import Vector

scene = bpy.context.scene
output, width, samples = sys.argv[sys.argv.index("--") + 1 :]
out = Path(output).resolve()
if out.exists() or out.with_suffix(".blend").exists():
    raise FileExistsError(out)

# Keep the sculpture intact, lowering the viewpoint and letting the metal read in the key light.
cam = scene.camera
center = cam.location + cam.matrix_world.to_3x3() @ Vector((0, 0, -42))
center.z -= 0.09
cam.location = center + 42 * Vector((-0.68, 0.735, 0.041)).normalized()
cam.rotation_euler = (center - cam.location).to_track_quat("-Z", "Y").to_euler()
cam.data.ortho_scale *= 0.955
for name, factor, color in [
    ("Silk", 1.14, (0.93, 0.92, 0.82)),
    ("Tail", 0.72, (0.40, 0.64, 0.77)),
    ("Fill", 0.94, (0.58, 0.76, 0.78)),
    ("Rim", 0.52, (0.44, 0.60, 0.64)),
    ("Steel edge", 0.42, (0.35, 0.52, 0.58)),
    ("Breath", 0.75, (0.021, 0.58, 0.98)),
]:
    lamp = scene.objects[name].data
    lamp.energy *= factor
    lamp.color = color
# A broad low reflection keeps the toes readable on a dark page.
data = bpy.data.lights.new("Low bounce", "AREA")
data.energy = 485
data.size = 7.8
data.color = (0.44, 0.6, 0.68)
bounce = bpy.data.objects.new("Low bounce", data)
scene.collection.objects.link(bounce)
bounce.location = (-3.5, 5.6, 1.8)
bounce.rotation_euler = (Vector((2, 0, 1.1)) - bounce.location).to_track_quat("-Z", "Y").to_euler()


def emission(mat, level):
    mat.node_tree.nodes["Principled BSDF"].inputs["Emission Strength"].default_value = level


emission(scene.objects["Abyssal • Stalk"].active_material, 0.25)
emission(bpy.data.materials["Blue iris"], 1.36)
scene.objects["Stage"].visible_camera = False
scene.render.use_compositing = False
scene.view_settings.exposure = -0.09
scene.render.film_transparent = True
scene.render.image_settings.file_format = "PNG"
scene.render.image_settings.color_mode = "RGBA"
scene.render.resolution_x = int(width)
scene.render.resolution_y = round(int(width) * 0.63)
scene.render.resolution_percentage = 100
scene.cycles.samples = int(samples)
scene.name = "ABYSSAL  /  Stalk at dusk"
scene.render.filepath = "//renders/Dusk.png"
bpy.ops.wm.save_as_mainfile(filepath=str(out.with_suffix(".blend")), copy=True, compress=True)
scene.render.filepath = str(out)
bpy.ops.render.render(write_still=True)
