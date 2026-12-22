"""Measure the editable scene on every keyed frame. Run after the background export."""

import bpy
from mathutils.bvhtree import BVHTree
import numpy as np
import json
from pathlib import Path
import sys

sc = bpy.context.scene
rig = bpy.data.objects["Abyssal"]
skin = bpy.data.objects["Mantle"]
out = Path(sys.argv[-1])
record = json.loads((out / "motion.json").read_text())
eyes = [o for o in sc.objects if o.name.startswith("Eye.")]
teeth = [o for o in sc.objects if o.name.startswith(("Upper.", "Lower.", "Tusk."))]
assert len(eyes) == 6 and len(teeth) == 42
assert len(rig.data.bones) == 30 and len(record["clips"]) == 6
assert all(
    (b.parent.name if b.parent else None) == record["skeleton"][b.name].get("parent")
    for b in rig.data.bones
)
assert {i.name for i in bpy.data.images if i.packed_file} == {
    "Albedo",
    "Normal",
    "Iris",
}
for o in sc.objects:
    if o.type != "MESH" or o.parent != rig:
        continue
    assert all(
        1 <= len(v.groups) <= 4 and abs(sum(g.weight for g in v.groups) - 1) < 0.00001
        for v in o.data.vertices
    ), o.name


def coords(obj):
    p = np.empty((len(obj.data.vertices), 3), "f")
    obj.data.vertices.foreach_get("co", p.ravel())
    return p


def group(prefix):
    points = []
    faces = []
    for ob in sc.objects:
        if ob.name.startswith(prefix):
            shift = len(points)
            faces.extend([[i + shift for i in f.vertices] for f in ob.data.polygons])
            points.extend(coords(ob))
    return np.array(points), faces


upper, uf = group("Upper")
lower, lf = group(("Lower", "Tusk"))
bvh = BVHTree.FromPolygons(upper, uf)
mouth, mf = group(("Tusk.", "Lower.", "Tongue"))
palate, pf = group(("Mantle", "Lip.Maxilla", "Upper."))
roof = BVHTree.FromPolygons(palate, pf)
p = coords(skin)
shell = BVHTree.FromPolygons(p, [f.vertices[:] for f in skin.data.polygons])
spines = [o for o in sc.objects if o.name.startswith(("Spine.", "Temple.", "Crest."))]
assert len(spines) == 34
for ob in spines + eyes:
    surface = BVHTree.FromPolygons(
        coords(ob), [f.vertices[:] for f in ob.data.polygons]
    )
    assert shell.overlap(surface), ob.name + " detached in bind pose"
print("PASS 34 spine roots and 6 eye surfaces seated in the bind pose")

# Each vent has seven cross sections. Test the center of the slit against the
# two overhanging edges and against the actual tail, including the full curl.
vents = [obj for obj in sc.objects if obj.name.startswith("Vent.")]
assert len(vents) == 10 and not any(o.name.startswith("Pearl.") for o in sc.objects)
for vent in vents:
    lit = [
        f
        for f in vent.data.polygons
        if vent.data.materials[f.material_index].name == "Luminous"
    ]
    assert len(lit) == 4 and all({v % 8 for v in f.vertices} == {3, 4} for f in lit)


def patch(lo, hi):
    faces = [f.vertices[:] for f in skin.data.polygons if lo < f.center.y < hi]
    indices, remap = np.unique(np.concatenate(faces), return_inverse=True)
    faces = np.split(remap, np.cumsum(list(map(len, faces)))[:-1])
    return lambda vertices: BVHTree.FromPolygons(vertices[indices], faces)


tail_surface = patch(2.94, 4.2)
tip = patch(3.80, 4.2)
shaft = patch(1.75, 3.08)


def check_vents(graph, evaluated):
    surface = tail_surface(evaluated)
    assert not tip(evaluated).overlap(shaft(evaluated)), (
        sc.frame_current,
        "tail tip crosses shaft",
    )
    depth = []
    for vent in vents:
        mesh = vent.evaluated_get(graph).data
        v = mesh.vertices
        # Sample halfway between the upper and lower scales in the widest row.
        inside = (v[27].co + v[28].co) / 2
        edge = (v[26].co + v[29].co) / 2
        outward = (edge - inside).normalized()
        depth.append((edge - inside).length)
        assert surface.ray_cast(inside, outward, 0.04)[0] is None, (
            vent.name,
            "blocked",
        )
        assert surface.ray_cast(inside, -outward, 0.04)[0] is not None, (
            vent.name,
            "detached",
        )
    return min(depth)


feet = {
    name + "_" + suffix: (p[:, 2] < 0.217)
    & (p[:, 0] * sign > 0.3)
    & ((p[:, 1] < 0.6) == (name == "hand"))
    for name in ["hand", "foot"]
    for suffix, sign in [("L", 1), ("R", -1)]
}
assert min(m.sum() for m in feet.values()) > 20

# Track the same rings of skin as they move. The two principal spans of each
# cross section ignore rigid motion but catch pinching even at fixed bone length.
x, y, z = p.T
sections = {}
for side, sign in [("L", 1), ("R", -1)]:
    for center in (1.425, 1.525):
        sections[f"calf_{side}_{center}"] = (
            (x * sign > 0.4)
            & (z > 0.4)
            & (z < 0.99)
            & (abs(y - center - 0.49 * (z - 0.69)) < 0.035)
        )
    sections["forearm_" + side] = (
        (x * sign > 0.578)
        & (z > 0.4)
        & (z < 0.85)
        & (abs(y + 0.46 + 0.72 * (z - 0.625)) < 0.035)
    )
assert all(m.sum() >= 30 for m in sections.values())


def spans(vertices):
    result = []
    for mask in sections.values():
        ring = vertices[mask]
        result.append(np.linalg.svd(ring - ring.mean(0), compute_uv=False)[:2])
    return np.array(result)


rest_spans = spans(p)
leg_faces = [
    f.vertices[:]
    for f in skin.data.polygons
    if abs(f.center.x) > 0.15 and -0.715 < f.center.y < 2 and f.center.z < 1.43
]
neighbors = list(map(set, leg_faces))


def check_legs(vertices):
    surface = BVHTree.FromPolygons(vertices, leg_faces)
    for i, j in surface.overlap(surface):
        assert not neighbors[i].isdisjoint(neighbors[j]), (
            sc.frame_current,
            "intersecting leg faces",
            i,
            j,
        )


stats = {}
for name, frames in record["clips"].items():
    rig.animation_data.action = bpy.data.actions[name]
    hits = []
    palate_hits = []
    depths = []
    ground = []
    tracks = []
    widths = []
    gape = []
    errors = []
    for f, sample in enumerate(frames):
        sc.frame_set(f)
        graph = bpy.context.evaluated_depsgraph_get()
        evaluated = coords(skin.evaluated_get(graph))
        if name == "Walk":
            widths.append(spans(evaluated) / rest_spans)
            check_legs(evaluated)
        assert np.isfinite(evaluated).all()
        depths.append(check_vents(graph, evaluated))
        if f == 0:
            first = evaluated
        ground.append([float(evaluated[mask, 2].min()) for mask in feet.values()])
        tracks.append([evaluated[mask].mean(0) for mask in feet.values()])
        jaw = rig.pose.bones["jaw"]
        head = rig.pose.bones["head"]
        relative = (
            head.bone.matrix_local
            @ head.matrix.inverted()
            @ jaw.matrix
            @ jaw.bone.matrix_local.inverted()
        )
        matrix = np.array(relative)
        moved = lower @ matrix[:3, :3].T + matrix[:3, 3]
        if bvh.overlap(BVHTree.FromPolygons(moved, lf)):
            hits.append(f)
        # In skull space the upper lip and palate are fixed. The tongue,
        # lower teeth and tusks move as a unit with the jaw.
        axis = mouth @ matrix[:3, :3].T + matrix[:3, 3]
        if roof.overlap(BVHTree.FromPolygons(axis, mf)):
            palate_hits.append(f)
        gape.append(float(np.rad2deg(2 * np.arcsin(jaw.rotation_quaternion.x))))
        for b in rig.pose.bones:
            assert abs(b.scale.length_squared - 3) < 0.00001
            q = b.rotation_quaternion
            errors.append(
                max(
                    abs(a - b) for a, b in zip((q.x, q.y, q.z, q.w), sample[b.name][3:])
                )
            )
    dy = np.array(ground)
    tracks = np.array(tracks)
    results = dict(
        frames=len(frames),
        minZ=float(dy.min()),
        support=float(dy.min(axis=1).max()),
        lift=dy.max(axis=0).round(4).tolist(),
        intersections=hits,
        palateIntersections=palate_hits,
        minVentDepth=min(depths),
        jawDegrees=[round(min(gape), 2), round(max(gape), 2)],
        maxRotationError=max(errors),
        closure=float(np.max(abs(first - evaluated))),
    )
    if name == "Walk":
        # Subtract the forward travel the game supplies to an in-place stride.
        steps = np.diff(tracks, axis=0)
        steps[:, :, 1] -= record["stride"] / record["fps"]
        # Exclude first/last toe rolls when only the nail touches.
        planted = (dy[1:] < 0.001) & (dy[:-1] < 0.001)
        results["contactIntervals"] = planted.sum(axis=0).tolist()
        results["maxSlidePerFrame"] = float(
            np.linalg.norm(steps[planted], axis=1).max()
        )
        results["minPlanted"] = int((dy < 0.001).sum(axis=1).min())
        results["spanRatios"] = {
            key: [round(float(r.min()), 4), round(float(r.max()), 4)]
            for key, r in zip(sections, np.array(widths).transpose(1, 0, 2))
        }
    stats[name] = results
    print(name, results, flush=True)
(out / "deformation.json").write_text(json.dumps(stats, indent=2))
for name, results in stats.items():
    assert not results["intersections"], name
    assert not results["palateIntersections"], name
    assert results["minVentDepth"] > 0.008, name
    assert results["maxRotationError"] < 0.00001
    if name in ("Idle", "Walk", "Swim"):
        assert results["closure"] < 0.00002
    if name != "Swim":
        assert results["minZ"] > -0.015 and results["support"] < 0.02, name
assert min(stats["Walk"]["lift"]) > 0.065
for key, (low, high) in stats["Walk"]["spanRatios"].items():
    assert 0.94 <= low <= high <= 1.06, (key, low, high)
assert min(stats["Walk"]["contactIntervals"]) >= 16
assert stats["Walk"]["minPlanted"] >= 2
assert stats["Walk"]["maxSlidePerFrame"] < 0.0001
print("PASS stable calf and forearm sections, grounded walk and planted paw travel")
print("PASS 10 recessed tail openings and tail tip clearance on all frames")
print(
    "PASS",
    sum(len(v) for v in record["clips"].values()),
    "frames, 30 bones, 6 eyes, 40 teeth, 2 tusks, 3 packed maps",
)
