"""Build a fixed-length armature on the standing sculpt and key the standing-to-roar performance."""

import argparse
import json
from pathlib import Path
import sys

import bpy
import numpy as np
from mathutils import Matrix, Vector

sys.dont_write_bytecode = True
sys.path.insert(0, str(Path("tools/art/study").resolve()))
import pose  # noqa: E402
from pose import HIP, NECK, HINGE, smooth, surface, unit  # noqa: E402

PORTRAITS = Path("art/Abyssal-study/local/portraits/Final")
LINKS = json.loads((PORTRAITS / "Roar/joints.json").read_text())
STEPS = {
    # lift, contact, height at mid-stride, heading at contact
    "Hind.L": (9, 29, 0.58, -0.26),
    "Fore.R": (30, 46, 0.72, -1.02),
    "Hind.R": (47, 65, 0.55, -0.68),
    "Fore.L": (65, 76, 0.48, -0.14),
}
# Frame, pelvis xyz, absolute pitches in radians (chest, neck, head), gape degrees, head yaw.
KEYS = [
    (1, 0.18, 0, 4.46, 0, 0, 0, 54, 0),
    (7, 0.187, -0.045, 4.44, 0.002, 0.002, 0.014, 52.9, -0.016),
    (14, 0.018, -0.14, 4.235, 0.018, -0.017, -0.03, 50, -0.056),
    (24, -0.667, -0.08, 3.60, 0.044, 0.042, 0.032, 45, -0.08),
    (32, -1.063, 0.045, 3.14, 0.058, 0.074, 0.065, 43, -0.046),
    (39, -1.121, 0.137, 3.106, 0.086, 0.134, 0.065, 41, -0.015),
    (47, -1.205, -0.016, 2.96, 0.083, 0.079, -0.014, 39, -0.001),
    (53, -1.287, 0.016, 2.92, 0.109, 0.135, 0.046, 38, 0.008),
    (64, -1.368, -0.055, 2.627, 0.117, 0.19, 0.096, 42, -0.021),
    (70, -1.332, -0.122, 2.591, 0.135, 0.21, 0.12, 43, -0.06),
    (76, -1.305, -0.055, 2.473, 0.107, 0.087, -0.028, 39, -0.084),
    (79, -1.304, -0.02, 2.455, 0.107, 0.067, -0.082, 38, -0.088),
    (84, -1.286, 0.004, 2.547, 0.164, 0.372, 0.13, 43, -0.074),
    (90, -1.235, 0.002, 2.637, 0.192, 0.977, 0.868, 68, -0.013),
    (95, -1.212, 0.001, 2.64, 0.195, 1.206, 1.152, 80, 0.018),
    (101, -1.229, 0, 2.622, 0.189, 1.134, 1.08, 78, 0.005),
    (110, -1.248, 0, 2.638, 0.193, 1.177, 1.14, 79.5, -0.009),
    (119, -1.231, 0, 2.63, 0.191, 1.153, 1.108, 78.5, -0.003),
    (128, -1.23, 0, 2.64, 0.193, 1.161, 1.116, 79, 0),
]
LAST = KEYS[-1][0]
# Axis through the sculpt's tail, sampled from base to tip.
X = np.linspace(HIP[0], -10.656, 29)
Z = np.interp(
    X,
    [-10.656, -10.35, -9.65, -8.8, -7.8, -6.95, -6, -5, -4, -3, -2, -1, 0.18],
    [3.47, 3.69, 3.99, 4.04, 3.98, 3.89, 3.56, 3.48, 3.5, 3.69, 3.96, 4.16, 4.46],
)
AXIS = np.column_stack((X, np.zeros_like(X), Z))
TAIL = [f"Tail.{i:02}" for i in range(1, len(X))]


def turn(tilt, yaw=0):
    return pose.rotation(tilt, yaw).T


def coil(f):
    # Propagate curvature down the tail. All links keep their rest lengths.
    dx, _, dz = np.diff(AXIS, axis=0).T
    distance = np.hypot(dx, dz)
    u = np.cumsum(distance) - 0.5 * distance
    rest = np.arctan2(dz, -dx)
    goal = np.deg2rad(
        pose.spline(
            u,
            [
                (0, -14),
                (2, -10),
                (3.3, -4),
                (4.25, 11),
                (5.35, 51),
                (6.4, 102),
                (7.5, 148),
                (8.4, 171),
                (9.15, 151),
                (9.9, 92),
                (10.65, 22),
                (11.25, -34),
            ],
        )[:, 0]
    )
    curl = smooth(f, 44 - 2 * u, 92 + 0.6 * u)
    sway = np.sin((f - 4.5 * u) * 0.066) * smooth(f, 1, 40) * (1 - smooth(f, 77, 128))
    pitch = (
        rest
        + (goal - rest) * curl
        + 0.088 * sway
        + 0.12
        * smooth(u, 6.0, 10.0)
        * np.sin((f - 82) * 0.21)
        * smooth(f, 78, 99)
        * (1 - smooth(f, 96, 128))
    )
    yaw = 0.165 * sway + smooth(f, 45, 111) * np.interp(u, [0, 4, 7, 11], [0, 0.108, -0.065, 0.24])
    return {name: turn(-a, b) @ turn(-base).T for name, a, b, base in zip(TAIL, pitch, yaw, rest)}


def leg(label, f, hip, spine):
    first, last, lift, turn_to = STEPS[label]
    (a, b, c), (_, _, goal) = np.array(LINKS[label])
    side = np.sign(a[1])
    phase = np.clip((f - first) / (last - first), 0, 1)
    height = np.sin(np.pi * phase) ** 2
    stride = smooth(phase, 0.0, 1.0)
    ankle = c + stride * (goal - c) + height * np.array([0.0, side * 0.115, lift])
    # Maintain contact throughout each support interval. Only the raised paw may pitch.
    foot = turn(-0.145 * height * np.cos(np.pi * phase), turn_to * stride)
    u = hip + spine @ (a - HIP)
    axis = unit(ankle - u)
    span = np.linalg.norm(ankle - u)
    radius, shin = np.linalg.norm(b - a), np.linalg.norm(c - b)
    if not abs(radius - shin) < span < radius + shin:
        raise ValueError(f"{label} cannot reach at frame {f}, slack {radius + shin - span:.5f}")
    direction = unit(c - a)
    start = unit(b - a - direction * np.dot(direction, b - a))
    end = unit(np.array([-1, side * 0.36, 0.07] if label.startswith("Fore") else [0.56, side, -0.23]))
    bias = 0.35 * smooth(f, 6, 74) + 0.65 * smooth(f, first - 7, last + 5)
    pole = start + (end - start) * bias
    run = (radius**2 + span**2 - shin**2) / (2 * span)
    bend = unit(pole - axis * np.dot(pole, axis))
    joint = u + axis * run + bend * np.sqrt(radius**2 - run**2)
    upper = pose.align(b - a, joint - u).T
    twist = np.array(Matrix.Rotation(turn_to * stride * 0.58, 3, Vector(joint - ankle)))
    lower = twist @ pose.align(c - b, ankle - joint).T
    return upper, lower, foot


def motion(f):
    x, y, z, trunk, neck, head, gape, yaw = pose.spline(np.array([f]), KEYS)[0]
    hip = np.array([x, y, z])
    r = {
        "Root": np.eye(3),
        "Spine": turn(trunk),
        "Neck": turn(neck, 0.48 * yaw),
        "Skull": turn(head, yaw),
        "Jaw": turn(head + np.deg2rad(54 - gape), yaw),
    }
    for label in STEPS:
        for part, val in zip(("Upper", "Lower", "Foot"), leg(label, f, hip, r["Spine"])):
            r[part + "." + label] = val
    r.update(coil(f))
    return hip, r


def skeleton(scene, root):
    data = bpy.data.armatures.new("Abyssal")
    rig = bpy.data.objects.new("Abyssal Rig", data)
    scene.collection.objects.link(rig)
    rig.parent = root
    rig.show_in_front = True
    data.display_type = "STICK"
    bpy.ops.object.select_all(action="DESELECT")
    rig.select_set(True)
    bpy.context.view_layer.objects.active = rig
    bpy.ops.object.mode_set(mode="EDIT")

    def bone(name, head, tail, parent=None):
        b = data.edit_bones.new(name)
        b.head, b.tail = head, tail
        if parent:
            b.parent = data.edit_bones[parent]
            b.use_connect = (b.head - b.parent.tail).length < 1e-5
        b.use_deform = name != "Root"

    bone("Root", HIP, HIP + [0.0, 0.0, 0.98])
    bone("Spine", HIP, NECK, "Root")
    bone("Neck", NECK, HINGE, "Spine")
    bone("Skull", HINGE, [10.63, 0.0, 5.28], "Neck")
    bone("Jaw", HINGE, [9.30, 0.0, 3.31], "Skull")
    for label in STEPS:
        a, b, c = np.array(LINKS[label][0])
        bone("Upper." + label, a, b, "Spine")
        bone("Lower." + label, b, c, "Upper." + label)
        bone("Foot." + label, c, c + [1.15, 0.0, 0.18 - c[2]], "Lower." + label)
    for i, name in enumerate(TAIL):
        bone(name, AXIS[i], AXIS[i + 1], TAIL[i - 1] if i else "Root")
    bpy.ops.object.mode_set(mode="OBJECT")
    groups = {}
    for b in rig.pose.bones:
        name = b.name
        b.rotation_mode = "QUATERNION"
        b.lock_scale = (True,) * 3
        b.lock_location = (name != "Root",) * 3
        group, color = ("Core", "THEME04")
        if name in ("Skull", "Jaw", "Neck"):
            group, color = "Head", "THEME09"
        if name.startswith("Tail"):
            group, color = "Tail", "THEME06"
        if name.endswith((".R", ".L")):
            group, color = "Legs " + name[-1], "THEME03" if name[-1] == "L" else "THEME01"
        if group not in groups:
            groups[group] = data.collections.new(group)
        groups[group].assign(b.bone)
        b.bone.color.palette = color
    return rig


def key_rig(scene, rig):
    # Convert solved world rotations to local FK. The pelvis alone gets translation keys.
    bones = rig.pose.bones
    bases = {b.name: np.array(b.bone.matrix_local.to_3x3()) for b in bones}
    prev = {}
    for f in range(1, LAST + 1):
        hip, rots = motion(f)
        bones["Root"].location = bases["Root"].T @ (hip - HIP)
        bones["Root"].keyframe_insert("location", frame=f, group="Root")
        for b in bones:
            name = b.name
            if name == "Root":
                continue
            base = bases[name]
            rot = Matrix(base.T @ rots[b.parent.name].T @ rots[name] @ base).to_quaternion()
            if name in prev and prev[name].dot(rot) < 0:
                rot.negate()
            prev[name] = rot
            b.rotation_quaternion = rot
            b.keyframe_insert("rotation_quaternion", frame=f, group=name)
    action = rig.animation_data.action
    action.name = "Abyssal  /  Stand to roar"
    for fc in action.fcurves:
        for point in fc.keyframe_points:
            point.interpolation = "LINEAR"
    scene.frame_set(1)


def group(obj, name, w):
    # Group equal weights for batched assignment on the dense surface.
    g = obj.vertex_groups.new(name=name)
    raw = np.flatnonzero(w >= 0.5 / 2048)
    bins = np.rint(w[raw] * 2048).astype(np.int32)
    order = bins.argsort()
    indices = raw[order]
    steps = bins[order]
    cuts = np.r_[0, 1 + np.flatnonzero(np.diff(steps)), len(steps)]
    for a, b in zip(cuts, cuts[1:]):
        if b > a:
            g.add(indices[a:b].tolist(), float(steps[a]) / 2048, "REPLACE")


def deform(o, rig):
    skin = o.modifiers.new("Abyssal  /  Skin", type="ARMATURE")
    skin.object = rig
    skin.use_deform_preserve_volume = True


def bind_body(body, rig):
    p = surface.read(body.data.attributes["Rest"].data, "vector")
    x, y, z = p.T
    fore, hind = pose.weights(body.data, p)
    for label in STEPS:
        near = y < 0 if label.endswith(".R") else y >= 0
        if label.startswith("Fore"):
            mask = fore * near
            knee, ankle = smooth(z, 2.39, 4.07), smooth(z, 0.72, 1.89)
        else:
            mask = hind * near
            knee, ankle = smooth(z, 2.25, 3.69), smooth(z, 0.82, 1.98)
        group(body, "Upper." + label, mask * knee)
        group(body, "Lower." + label, mask * (ankle - knee))
        group(body, "Foot." + label, mask * (1 - ankle))
    core = 1 - fore - hind
    tail = smooth(x, 0.05, -2.23)
    upper = smooth(z, 5.45, 7.9)
    neck = smooth(x, 4.76, 7.53) * (1 - upper) + smooth(x, 3.2, 8.55) * upper
    skull = smooth(x, 6.7, 8.28)
    group(body, "Spine", core * (1 - tail) * (1 - neck) * (1 - skull))
    group(body, "Neck", core * neck * (1 - skull))
    group(body, "Skull", core * skull)
    u = np.clip((x - X[0]) / (X[1] - X[0]) - 0.5, 0, len(TAIL) - 1)
    for index, name in enumerate(TAIL):
        group(body, name, core * tail * np.maximum(1 - abs(u - index), 0))
    deform(body, rig)


def attach(o, rig, bone):
    world = o.matrix_world.copy()
    rest = rig.data.bones[bone]
    o.parent = rig
    o.parent_type = "BONE"
    o.parent_bone = bone
    o.matrix_parent_inverse = (
        rig.matrix_world @ rest.matrix_local @ Matrix.Translation((0, rest.length, 0))
    ).inverted()
    o.matrix_basis = world


def bind_head(scene, body, rig):
    pivot = scene.objects["Jaw pivot"]
    attach(pivot, rig, "Jaw")
    for o in list(scene.objects):
        if o.type != "MESH" or o == body or o.parent == pivot or o.name == "Stage":
            continue
        if o.name.startswith(("Buccal", "Throat", "Pharyngeal", "Bioluminescent")):
            x, _, z = surface.world(o).T
            w = smooth(z, 5.13, 4.49) * smooth(x, 8.63, 8.94)
            group(o, "Jaw", w)
            group(o, "Skull", 1 - w)
            deform(o, rig)
        else:
            attach(o, rig, "Skull")
    attach(scene.objects["Breath"], rig, "Skull")
    bpy.context.view_layer.update()


def tongue(scene):
    # The two tongues have matching loops. Transfer the curl in the lower jaw's rest frame.
    obj = scene.objects["Tongue"]
    with bpy.data.libraries.load(str((PORTRAITS / "Roar/Roar.blend").resolve())) as (_, dst):
        dst.objects = ["Tongue"]
    ref = dst.objects[0]
    scene.collection.objects.link(ref)
    bpy.context.view_layer.update()
    p = surface.world(ref)
    print("Tongue reference", p.min(0), p.max(0), flush=True)
    assert len(p) == len(obj.data.vertices)
    pivot = np.array(LINKS["Spine"][1][-1])
    assert np.linalg.norm(p.mean(0) - pivot) < 2
    target = (p - pivot) @ motion(LAST)[1]["Jaw"] + HINGE
    bpy.data.objects.remove(ref, do_unlink=True)
    obj.shape_key_add(name="Basis")
    key = obj.shape_key_add(name="Roar curl")
    m = np.array(obj.matrix_world.inverted())
    dest = target @ m[:3, :3].T + m[:3, 3]
    key.data.foreach_set("co", np.ascontiguousarray(dest, "f").ravel())
    for frame, value in [
        (1, 0),
        (84, 0),
        (90, 0.25),
        (97, 1),
        (104, 0.90),
        (113, 1),
        (119, 0.97),
        (128, 1),
    ]:
        key.value = value
        key.keyframe_insert("value", frame=frame)


def studio(scene):
    # One continuous orthographic shot, warm rim rising on the head.
    scene.name = "Abyssal  /  Stand to roar"
    floor = scene.objects["Stage"].active_material.node_tree
    diffuse = floor.nodes["Principled BSDF"].inputs["Base Color"]
    occlusion = floor.nodes.new("ShaderNodeAmbientOcclusion")
    occlusion.location = (-340, 180)
    occlusion.inputs["Color"].default_value = diffuse.default_value
    occlusion.inputs["Distance"].default_value = 1.25
    floor.links.new(occlusion.outputs["Color"], diffuse)
    s = scene.render
    s.engine = "BLENDER_EEVEE_NEXT"
    s.resolution_x = 1600
    s.resolution_y = 900
    s.resolution_percentage = 100
    s.fps = 24
    s.fps_base = 1.0
    s.use_persistent_data = True
    s.film_transparent = False
    s.image_settings.file_format = "PNG"
    s.image_settings.color_mode = "RGB"
    s.image_settings.color_depth = "8"
    s.image_settings.compression = 15
    s.filepath = "//frames/"
    scene.eevee.taa_render_samples = 24
    scene.eevee.shadow_ray_count = 3
    scene.eevee.shadow_step_count = 8
    scene.frame_start = 1
    scene.frame_end = LAST
    scene.timeline_markers.clear()
    for f, label in [
        (1, "Stand"),
        (29, "Step back"),
        (46, "Brace"),
        (65, "Sit back"),
        (79, "Gather"),
        (95, "Roar"),
        (128, "Hold"),
    ]:
        scene.timeline_markers.new(label, frame=f)
    cam = scene.camera
    cam.name = "06  /  Stand to roar"
    for f, x, z, yaw, high, width in [
        (1, 0, 4.15, 0.5, 0.09, 21.65),
        (35, -1.06, 3.68, 0.494, 0.08, 22.2),
        (58, -0.42, 3.63, 0.476, 0.067, 21.75),
        (75, 0.53, 3.55, 0.46, 0.052, 20.3),
        (96, 0.94, 4.24, 0.434, 0.038, 19.50),
        (128, 1.03, 4.20, 0.413, 0.036, 19.18),
    ]:
        direction = Vector((yaw, -1, high)).normalized()
        cam.location = Vector((x, 0, z)) + 42 * direction
        cam.rotation_euler = (-direction).to_track_quat("-Z", "Y").to_euler()
        cam.data.ortho_scale = width
        cam.keyframe_insert("location", frame=f)
        cam.keyframe_insert("rotation_euler", frame=f)
        cam.data.keyframe_insert("ortho_scale", frame=f)
    for label, energy, color in [
        ("Silk", 2150, (1, 0.845, 0.70)),
        ("Steel edge", 3920, (0.196, 0.592, 1)),
        ("Rim", 5200, (1, 0.411, 0.132)),
        ("Fill", 1140, (0.63, 0.809, 1)),
        ("Tail", 810, (0.49, 0.68, 1)),
    ]:
        light = scene.objects[label].data
        light.keyframe_insert("color", frame=12)
        light.keyframe_insert("energy", frame=12)
        light.color = color
        light.energy = energy
        light.keyframe_insert("color", frame=96)
        light.keyframe_insert("energy", frame=96)
    light = scene.objects["Breath"].data
    for f, e in [(1, 33), (44, 17), (78, 19), (89, 69), (95, 90), (104, 62), (113, 71), (128, 65)]:
        light.energy = e
        light.keyframe_insert("energy", frame=f)
    for area in bpy.context.screen.areas:
        if area.type == "VIEW_3D":
            sp = area.spaces.active
            sp.region_3d.view_perspective = "CAMERA"
            sp.region_3d.view_camera_zoom = 10
            sp.overlay.show_overlays = False
            sp.shading.color_type = "TEXTURE"


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("destination", type=Path)
    parser.add_argument("--proof", type=int, nargs="+")
    args = parser.parse_args(sys.argv[sys.argv.index("--") + 1 :])
    output = args.destination.resolve()
    output.mkdir(parents=True, exist_ok=False)
    scene = bpy.context.scene
    body = scene.objects["Abyssal • Open"]
    studio(scene)
    rig = skeleton(scene, body.parent)
    key_rig(scene, rig)
    bind_head(scene, body, rig)
    tongue(scene)
    print("Binding", len(body.data.vertices), "vertices", flush=True)
    bind_body(body, rig)
    scene.frame_set(1)
    bpy.data.orphans_purge(do_recursive=True)
    print("Bound", len(rig.data.bones), "bones", flush=True)
    if args.proof:
        scene.render.resolution_percentage = 60
        scene.eevee.taa_render_samples = 8
        scene.eevee.shadow_ray_count = 2
        for f in args.proof:
            scene.frame_set(f)
            scene.render.filepath = str(output / f"{f:04}.png")
            bpy.ops.render.render(write_still=True)
    else:
        bpy.ops.wm.save_as_mainfile(filepath=str(output / "Abyssal.blend"), compress=True)


if __name__ == "__main__":
    main()
