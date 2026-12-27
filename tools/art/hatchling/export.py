"""Bind the edited meshes and write an editable scene plus single-skin delivery copies."""

from pathlib import Path
import sys
import json
import bpy
from mathutils import Vector, Matrix

sys.dont_write_bytecode = True
sys.path.insert(0, str(Path(__file__).parent))
import studio  # noqa: E402

root = Path(sys.argv[sys.argv.index("--") + 1]).resolve()
dest = root / "Delivery"
dest.mkdir(exist_ok=True)
scene = bpy.context.scene
asset = "Juvenile" if scene.get("stage") == "Juvenile" else "Hatchling"
scene.render.fps = 30
bpy.context.preferences.filepaths.save_version = 0
body = bpy.data.objects["Mantle"]
parts = list(scene.objects)
data = json.loads((root / "motion.json").read_text())
scene.render.fps = data["fps"]
joints = data["skeleton"]


def native(p):
    return Vector((p[0], -p[2], p[1]))


# Local bone axes are +X left, +Y up and +Z forward, just as they are on the adult.
armature = bpy.data.armatures.new("Abyssal")
rig = bpy.data.objects.new("Abyssal", armature)
scene.collection.objects.link(rig)
bpy.context.view_layer.objects.active = rig
bpy.ops.object.mode_set(mode="EDIT")
for name, j in joints.items():
    b = armature.edit_bones.new(name)
    b.head = native(j["world"])
    b.tail = b.head + Vector((0, 0, 0.085))
    if j.get("parent"):
        b.parent = armature.edit_bones[j["parent"]]
bpy.ops.object.mode_set(mode="OBJECT")
armature.display_type = "STICK"
rig.show_in_front = True

for obj in parts:
    assert obj.type == "MESH" and obj.vertex_groups
    obj.data.transform(Matrix.Rotation(-1.5707963267948966, 4, "Z"))
    obj.parent = rig
    obj.modifiers.new("Abyssal", "ARMATURE").object = rig

rig.animation_data_create()
for name, frames in data["clips"].items():
    action = bpy.data.actions.new(name)
    action.use_fake_user = True
    rig.animation_data.action = action
    for f, pose in enumerate(frames):
        for id, p in pose.items():
            b = rig.pose.bones[id]
            b.rotation_mode = "QUATERNION"
            b.rotation_quaternion = (p[6], *p[3:6])
            b.location = Vector(p[:3]) - Vector(joints[id]["local"])
            b.keyframe_insert(data_path="rotation_quaternion", frame=f, group=id)
            # Swim rolls the toes around the heel. Key the rest offset in
            # the other actions too so a clip switch resets both ankles.
            if id in ("hips", "chest", "neck", "anchor_mouth", "foot_L", "foot_R"):
                b.keyframe_insert(data_path="location", frame=f, group=id)
    action.use_frame_range = True
    action.frame_start = 0
    action.frame_end = len(frames) - 1
    action.use_cyclic = name in ("Walk", "Run", "Idle", "Swim")
    if name == "Run":
        # Match the game interpolation at the sharp change from reach to contact.
        for curve in action.fcurves:
            for key in curve.keyframe_points:
                key.interpolation = "LINEAR"
rig.animation_data.action = bpy.data.actions["Idle"]
scene.frame_start = 0
scene.frame_end = len(data["clips"]["Idle"]) - 1
scene.frame_set(0)

studio.studio(scene)
studio.camera(scene, "Quarter", 1920)
for screen in bpy.data.screens:
    for area in screen.areas:
        if area.type == "VIEW_3D":
            space = area.spaces.active
            space.overlay.show_overlays = False
            space.shading.type = "MATERIAL"
            space.region_3d.view_perspective = "CAMERA"
            space.region_3d.view_camera_zoom = 6
bpy.ops.object.select_all(action="DESELECT")
rig.select_set(True)
bpy.ops.wm.save_as_mainfile(filepath=str(dest / f"{asset}.blend"), compress=True)

# Keep the parts individually editable above. Batch the export copies by material.
bpy.ops.object.select_all(action="DESELECT")
for obj in parts:
    obj.select_set(True)
bpy.context.view_layer.objects.active = body
bpy.ops.object.join()
# Triangulate caps on export copies only so MikkTSpace can calculate tangents.
mod = body.modifiers.new("Caps", "TRIANGULATE")
mod.min_vertices = 5
bpy.ops.object.modifier_move_to_index(modifier=mod.name, index=0)
bpy.ops.object.modifier_apply(modifier=mod.name)
body.data.calc_loop_triangles()
print(
    "Triangles",
    len(body.data.loop_triangles),
    "materials",
    len(body.material_slots),
    flush=True,
)
rig.select_set(True)
bpy.context.view_layer.objects.active = rig
bpy.ops.export_scene.fbx(
    filepath=str(dest / f"{asset}.fbx"),
    use_selection=True,
    add_leaf_bones=False,
    axis_forward="-Z",
    axis_up="Y",
    bake_anim=True,
    bake_anim_use_nla_strips=False,
    bake_anim_use_all_actions=True,
    bake_anim_simplify_factor=0.05,
    path_mode="STRIP",
    use_mesh_modifiers=False,
    mesh_smooth_type="FACE",
    use_tspace=False,
    apply_scale_options="FBX_SCALE_UNITS",
    use_armature_deform_only=False,
)


# Real-time fill lighting reaches through the cheeks. Fade the oral lining
# toward the throat using vertex colors on the browser copy only.
def oral_shading(mesh):
    pigment = mesh.color_attributes.new(
        name="Depth", type="BYTE_COLOR", domain="CORNER"
    )
    mesh.color_attributes.active_color = pigment
    for f in mesh.polygons:
        material = mesh.materials[f.material_index].name
        for index in f.loop_indices:
            value = 1
            if material in ("Mucosa", "Tongue", "Enamel"):
                side, back, _ = mesh.vertices[mesh.loops[index].vertex_index].co
                forward = max(0, min(1, (-back - 1.32) / 0.566))
                if material == "Mucosa":
                    value = 0.043 + 0.56 * forward**2 + 0.23 * abs(side)
                elif material == "Tongue":
                    value = 0.08 + 0.85 * forward**1.55
                else:
                    value = 0.51 + 0.49 * forward
            pigment.data[index].color = (value, value, value, 1)


oral_shading(body.data)
bpy.ops.export_scene.gltf(
    filepath=str(dest / f"{asset}.glb"),
    export_format="GLB",
    export_tangents=True,
    export_vertex_color="ACTIVE",
    export_animations=True,
    export_animation_mode="ACTIONS",
    export_frame_range=False,
    export_force_sampling=True,
    export_optimize_animation_size=True,
    export_def_bones=False,
    use_selection=True,
    export_yup=True,
)
