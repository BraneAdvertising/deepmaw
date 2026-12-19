"""Reopen the saved performance and check actual bone transforms, skin, contacts and framing."""

import json
from pathlib import Path

import bpy
import numpy as np
from mathutils.bvhtree import BVHTree

scene = bpy.context.scene
rig = scene.objects["Abyssal Rig"]
body = scene.objects["Abyssal • Open"]
jaw = scene.objects["Abyssal • chin"]
rest = body.data.vertices
links = json.loads(Path("art/Abyssal-study/local/portraits/Final/Roar/joints.json").read_text())
steps = {"Hind.L": (9, 29), "Fore.R": (30, 46), "Hind.R": (47, 65), "Fore.L": (65, 76)}
eyes = [o for o in scene.objects if o.name.startswith("Eye.")]
fangs = [
    o for o in scene.objects if o.name.startswith(("Upper fang", "Lower fang", "Swept lower tusk"))
]
assert len(eyes) == 6 and len(fangs) == 38
assert len(rig.pose.bones) == 45
assert not any(c.data_path.endswith("scale") for c in rig.animation_data.action.fcurves)
assert scene.frame_start == 1 and scene.frame_end == 128 and scene.render.fps == 24
assert all(i.packed_file for i in bpy.data.images if i.source == "FILE")
assert len(rest) == 1224834
assert len(jaw.data.polygons) == 39680
assert body.modifiers[0].object == rig and body.modifiers[0].use_deform_preserve_volume


def positions(vs):
    p = np.empty(3 * len(vs), "f")
    vs.foreach_get("co", p)
    return p.reshape((-1, 3))


def apply(p, mat):
    mat = np.array(mat)
    return p @ mat[:3, :3].T + mat[:3, 3]


def error(v):
    return float(np.linalg.norm(v, axis=-1).max())


def teeth(objects):
    points, faces = [], []
    for obj in objects:
        start = len(points)
        faces.extend(tuple(j + start for j in face.vertices) for face in obj.data.polygons)
        points.extend(obj.matrix_world @ v.co for v in obj.data.vertices)
    return np.array(points), faces


scene.frame_set(1)
upper, upper_faces = teeth(o for o in fangs if o.name.startswith("Upper fang"))
lower, lower_faces = teeth(o for o in fangs if not o.name.startswith("Upper fang"))
upper_tree = BVHTree.FromPolygons(upper, upper_faces)
gapes = []
p = positions(rest)
x, y, z = p.T
feet = {
    name: np.flatnonzero(
        ((x > 3) == name.startswith("Fore")) & ((y < 0) == name.endswith(".R")) & (z < 0.28)
    )
    for name in steps
}
assert all(len(ids) > 100 for ids in feet.values())
skull = np.flatnonzero((x > 8.48) & (z > 3.55))
expected = {o.name: o.matrix_world.copy() for o in eyes + fangs + [jaw]}
maximum = {}


def record(name, value):
    maximum[name] = max(maximum.get(name, 0.0), float(value))


planted = {}
previous = {}


def test(f):
    scene.frame_set(f)
    deps = bpy.context.evaluated_depsgraph_get()
    rig_eval = rig.evaluated_get(deps)
    bones = rig_eval.pose.bones
    assert np.allclose(rig_eval.matrix_world, np.eye(4), atol=1e-6)
    count = 0
    tail = 0
    for b in bones:
        record("scale", np.max(abs(np.array(b.scale) - 1)))
        record("length", abs(b.length - b.bone.length))
        if b.name != "Root":
            record("local translations", np.linalg.norm(b.location))
        if b.name.startswith("Tail."):
            tail += b.length - b.bone.length
        if b.name in previous:
            current = np.array(b.matrix.to_3x3())
            angle = np.arccos(np.clip((np.trace(current.T @ previous[b.name]) - 1) / 2, -1, 1))
            record("degrees/frame", np.rad2deg(angle))
        previous[b.name] = np.array(b.matrix.to_3x3())
    record("tail length", abs(tail))
    if f in (1, 128):
        side = int(f == 128)
        for name in steps:
            a = bones["Upper." + name]
            b = bones["Lower." + name]
            record("leg endpoints", error(np.array([a.head, a.tail, b.tail]) - links[name][side]))
        for idx, name in [(0, "Spine"), (2, "Neck"), (3, "Skull"), (3, "Jaw")]:
            record("axial endpoints", error(np.array(bones[name].head) - links["Spine"][side][idx]))
    rigid = {
        name: bones[name].matrix @ bones[name].bone.matrix_local.inverted() for name in ["Jaw", "Skull"]
    }
    # Compare opposing rows in the skull's rest frame. Tooth roots overlap their own gums by design.
    relative = rigid["Skull"].inverted() @ rigid["Jaw"]
    gapes.append(54 + np.rad2deg(relative.to_euler().y))
    lower_tree = BVHTree.FromPolygons(apply(lower, relative), lower_faces)
    assert not upper_tree.overlap(lower_tree), f"Tooth contact at {f}"
    for o in eyes + fangs + [jaw]:
        name = "Jaw" if o == jaw or o.name.startswith(("Lower fang", "Swept lower tusk")) else "Skull"
        record(
            "face attachments",
            np.abs(np.array(o.matrix_world) - np.array(rigid[name] @ expected[o.name])).max(),
        )
    q = positions(body.evaluated_get(deps).data.vertices)
    assert np.isfinite(q).all()
    if f == 1:
        record("standing", error(q - p))
    record("skull surface", error(q[skull] - apply(p[skull], rigid["Skull"])))
    for name, (start, end) in steps.items():
        foot = q[feet[name]]
        if f <= start or f >= end:
            count += 1
            lock = planted.setdefault((name, f >= end), foot.copy())
            record("foot slide", error(foot - lock))
            record("contact", abs(foot[:, 2].min() - scene.objects["Stage"].location.z))
        else:
            record("swing dip", p[feet[name], 2].min() - foot[:, 2].min())
    record("airborne", 4 - count)
    record("below floor origin", -q[:, 2].min())
    cam = scene.camera
    m = np.array(cam.matrix_world.inverted())
    extent = cam.data.ortho_scale * np.array([1, scene.render.resolution_y / scene.render.resolution_x])
    for cloud in (q, apply(positions(jaw.data.vertices), jaw.matrix_world)):
        for j in range(2):
            v = cloud[:, 0] * m[j, 0] + cloud[:, 1] * m[j, 1] + cloud[:, 2] * m[j, 2] + m[j, 3]
            record("frame coverage", 2 * np.max(np.abs(v)) / extent[j])


for f in range(1, 129):
    test(f)
assert len(planted) == 8 and abs(gapes[-1] - 79) < 0.0001
print("GAPE", min(gapes), max(gapes), gapes[-1])
print("RESULT", json.dumps(maximum, sort_keys=True), flush=True)
assert maximum["contact"] < 0.027 and maximum["frame coverage"] < 0.96 and maximum["airborne"] <= 1
assert maximum["degrees/frame"] < 14
for name, v in maximum.items():
    if name not in ("contact", "frame coverage", "degrees/frame", "airborne"):
        assert v < 0.0001, (name, v)
print("PASS 128 frames / 45 bones / 8 planted intervals / 6 eyes / 38 teeth and tusks / skin")
