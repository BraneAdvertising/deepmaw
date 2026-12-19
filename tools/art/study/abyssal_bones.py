"""Render a fixed-scale orthographic inspection clip from a saved animated rig."""

from pathlib import Path
import sys

import bpy
import bmesh
from mathutils import Matrix, Vector

s = bpy.context.scene
rig = s.objects["Abyssal Rig"]
cam = s.camera
out = Path(sys.argv[sys.argv.index("--") + 1]).resolve()
out.mkdir(parents=True, exist_ok=False)

s.render.engine = "BLENDER_WORKBENCH"
s.render.resolution_x = 1280
s.render.resolution_y = 720
s.render.resolution_percentage = 100
s.render.use_compositing = False
s.view_settings.view_transform = "Standard"
s.view_settings.look = "None"
s.view_settings.exposure = 1.32
shade = s.display.shading
shade.light = "STUDIO"
shade.studio_light = "paint.sl"
shade.color_type = "OBJECT"
shade.show_shadows = True
shade.shadow_intensity = 0.52
shade.show_cavity = True
shade.cavity_type = "BOTH"
shade.cavity_ridge_factor = 0.35
shade.curvature_ridge_factor = 0.62
shade.show_specular_highlight = False
s.display.render_aa = "8"
s.world.color = (0.0021, 0.0044, 0.0072)
for o in s.objects:
    if o.type == "MESH":
        o.color = (0.038, 0.061, 0.084, 1)
        if o.name.startswith(("Upper fang", "Lower fang", "Swept lower", "Eye.")):
            o.color = (0.12, 0.19, 0.20, 1)
s.objects["Stage"].hide_render = True
cam.animation_data_clear()
cam.data.animation_data_clear()
cam.data.ortho_scale = 23.55
direction = Vector((0.36, -1, 0.104)).normalized()
cam.location = Vector((-0.635, 0.0, 4.20)) + 42 * direction
cam.rotation_euler = (-direction).to_track_quat("-Z", "Y").to_euler()
offset = Matrix.Translation(direction * 12)
pieces = {}


def link(name, span, radius, color):
    mesh = bpy.data.meshes.new(name)
    bm = bmesh.new()
    # Draw each link as a spindle and a ball at the joint.
    rot = Matrix.Rotation(1.570796327, 4, "X")

    def cone(y, length, a, b):
        m = Matrix.Translation((0, y + length / 2, 0)) @ rot
        bmesh.ops.create_cone(
            bm, cap_ends=True, cap_tris=False, segments=10, radius1=a, radius2=b, depth=length, matrix=m
        )

    cone(0, 0.21 * span, 0.022, radius)
    cone(0.21 * span, 0.79 * span, radius, 0.023)
    bmesh.ops.create_uvsphere(bm, u_segments=12, v_segments=8, radius=radius * 1.19)
    if name.startswith(("Foot.", "Jaw", "Skull", "Tail.28")):
        bmesh.ops.create_uvsphere(
            bm,
            u_segments=12,
            v_segments=8,
            radius=radius * 0.80,
            matrix=Matrix.Translation((0, span, 0)),
        )
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(name, mesh)
    s.collection.objects.link(obj)
    obj.color = (*color, 1)
    return obj


for b in rig.pose.bones:
    name = b.name
    if name == "Root":
        continue
    color = (0.98, 0.61, 0.19)
    r = 0.090
    if name.startswith("Tail"):
        r = 0.043
    if name.endswith(".R"):
        color = (0.053, 0.864, 1)
    if name.endswith(".L"):
        color = (0.42, 0.37, 1)
    pieces[name] = link(name, b.bone.length, r, color)

frames = [int(f) for f in sys.argv[sys.argv.index("--") + 2 :]]
for f in frames or range(s.frame_start, s.frame_end + 1):
    s.frame_set(f)
    for name, o in pieces.items():
        o.matrix_world = offset @ rig.matrix_world @ rig.pose.bones[name].matrix
    s.render.filepath = str(out / f"{f:04}.png")
    bpy.ops.render.render(write_still=True)
