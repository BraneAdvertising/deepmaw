"""Measure the editable scene on every keyed frame. Run after the background export."""

import bpy
from mathutils.bvhtree import BVHTree
import numpy as np
import json
from pathlib import Path
import sys

sc = bpy.context.scene
juvenile = sc.get("stage") == "Juvenile"
rig = bpy.data.objects["Abyssal"]
skin = bpy.data.objects["Mantle"]
out = Path(sys.argv[-1])
record = json.loads((out / "motion.json").read_text())
eyes = [o for o in sc.objects if o.name.startswith("Eye.")]
teeth = [o for o in sc.objects if o.name.startswith(("Upper.", "Lower.", "Tusk."))]
assert len(eyes) == 6 and len(teeth) == 42
assert len(rig.data.bones) == 30 and len(record["clips"]) == 7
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
skin_faces = [f.vertices[:] for f in skin.data.polygons]
shell = BVHTree.FromPolygons(p, skin_faces)
spines = [o for o in sc.objects if o.name.startswith(("Spine.", "Temple.", "Crest."))]
assert len(spines) == 34
for ob in spines + eyes:
    surface = BVHTree.FromPolygons(
        coords(ob), [f.vertices[:] for f in ob.data.polygons]
    )
    assert shell.overlap(surface), ob.name + " detached in bind pose"
print("PASS 34 spine roots and 6 eye surfaces seated in the bind pose")
if juvenile:
    plates = [
        o
        for o in sc.objects
        if o.name.startswith(("Brow.", "Guard.", "MantlePlate.", "Cheek."))
    ]
    assert len(plates) == 20
    mandible = bpy.data.objects["Mandible"]
    plate_faces = {
        o: [f.vertices[:] for f in o.data.polygons] for o in plates + [mandible]
    }

    def check_plates(body_tree, graph=None):
        def surface(obj):
            mesh = obj.evaluated_get(graph) if graph is not None else obj
            return BVHTree.FromPolygons(coords(mesh), plate_faces[obj])

        jaw_tree = surface(mandible)
        for plate in plates:
            target = jaw_tree if plate.name.startswith("Cheek.") else body_tree
            assert target.overlap(surface(plate)), (plate.name, sc.frame_current)

    check_plates(shell)
    print("PASS 20 juvenile plates seated in bind pose")

# Follow the same tips from the hips to the tail through the gallop.
# The skin can bunch up here without ever intersecting itself.
ridge = [bpy.data.objects[f"Spine.{i:02}"] for i in range(6, 24)]
tip_indices = [coords(o)[:, 2].argmax() for o in ridge]


def spine_gaps(objects):
    points = [o.data.vertices[int(i)].co[:] for o, i in zip(objects, tip_indices)]
    return np.linalg.norm(np.diff(points, axis=0), axis=1)


rest_gaps = spine_gaps(ridge)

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


tail_surface = patch(3.19, 4.7) if juvenile else patch(2.94, 4.2)
tip = patch(4.24, 4.7) if juvenile else patch(3.80, 4.2)
shaft = patch(1.89, 3.34) if juvenile else patch(1.75, 3.08)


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
# Use the same vertex rings after growth, but measure them against the
# juvenile's own rest pose so the longer legs don't bias the test.
x, y, z = np.load(out / "basis.npy").T if juvenile else p.T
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


def collision_check(include):
    faces = [f.vertices[:] for f in skin.data.polygons if include(f.center)]
    neighbors = list(map(set, faces))

    def check(vertices):
        surface = BVHTree.FromPolygons(vertices, faces)
        for i, j in surface.overlap(surface):
            assert not neighbors[i].isdisjoint(neighbors[j]), (
                sc.frame_current,
                "intersecting skin faces",
                i,
                j,
            )

    return check


check_legs = collision_check(
    lambda c: abs(c.x) > 0.15 and -0.715 < c.y < 2 and c.z < 1.43
)
# Include the tail and the sides of the torso when the legs fold up.
check_body = collision_check(lambda c: c.y > (-0.98 if juvenile else -0.85) or c.z < 1)
swim_sections = [
    y < -1.7,  # snout
    (y > 1.35) & (y < 1.55) & (abs(x) < 0.21) & (z > 0.8),
    (y > 2.55) & (y < 2.78),
    y > 3.72,
]


stats = {}
for name, frames in record["clips"].items():
    rig.animation_data.action = bpy.data.actions[name]
    hits = []
    palate_hits = []
    depths = []
    ground = []
    tracks = []
    sweep = []
    fore_heights = []
    gap_ratios = []
    widths = []
    gape = []
    errors = []
    for f, sample in enumerate(frames):
        sc.frame_set(f)
        graph = bpy.context.evaluated_depsgraph_get()
        evaluated = coords(skin.evaluated_get(graph))
        if juvenile:
            check_plates(BVHTree.FromPolygons(evaluated, skin_faces), graph)
        if name in ("Walk", "Run"):
            widths.append(spans(evaluated) / rest_spans)
        if name == "Walk":
            check_legs(evaluated)
        if name == "Run":
            gaps = spine_gaps(o.evaluated_get(graph) for o in ridge)
            gap_ratios.append(gaps / rest_gaps)
            # Average the two shoulders to separate the drop from side-to-side roll.
            bones = rig.pose.bones
            shoulders = (bones["arm_L"].head.z + bones["arm_R"].head.z) / 2
            fore_heights.append((shoulders, bones["anchor_mouth"].head.z))
        if name in ("Swim", "Run"):
            check_body(evaluated)
            if f:
                sc.frame_set(f - 1, subframe=0.5)
                check_body(coords(skin.evaluated_get(graph)))
                sc.frame_set(f)
        if name == "Swim":
            sweep.append([evaluated[mask, 0].mean() for mask in swim_sections])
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
    if name == "Swim":
        # Measure the actual traveling wave and foot motion in model space.
        lateral = np.array(sweep[:-1])
        spans_x = np.ptp(lateral, axis=0)
        peaks = lateral.argmax(axis=0)[1:]
        results["lateralTravel"] = [round(float(v), 4) for v in spans_x]
        results["tailPeakFrames"] = peaks.tolist()
        results["pawBob"] = float(np.ptp(tracks[:, :, 2], axis=0).max())
        assert spans_x[0] < 0.1 < spans_x[1] < spans_x[2] < spans_x[3]
        assert spans_x[3] > 1.8 and np.all(np.diff(peaks) > 2)
        assert results["pawBob"] < 0.15
        for key, track in zip(feet, tracks.transpose(1, 0, 2)):
            assert np.max(abs(track[:, 0])) < 1.2, key
            assert track[:, 1].min() > (0.7 if key.startswith("hand") else 2.3), key
        print("PASS swim wave, tucked paws and limb clearance")
    if name in ("Walk", "Run"):
        # Subtract the forward travel the game supplies to an in-place stride.
        steps = np.diff(tracks, axis=0)
        distance = 2 * record["runStride"] if name == "Run" else record["stride"]
        steps[:, :, 1] -= distance / (len(frames) - 1)
        # Exclude first/last toe rolls when only the nail touches.
        planted = (dy[1:] < 0.001) & (dy[:-1] < 0.001)
        results["contactIntervals"] = planted.sum(axis=0).tolist()
        results["maxSlidePerFrame"] = float(
            np.linalg.norm(steps[planted], axis=1).max()
        )
        results["minPlanted"] = int((dy < 0.001).sum(axis=1).min())
        if name == "Run":
            results["spineGapRange"] = [
                float(np.min(gap_ratios)),
                float(np.max(gap_ratios)),
            ]
            assert np.min(gap_ratios) > 0.8 and np.max(gap_ratios) < 1.15
            # Include the loop seam. Keep a visible rise, then let the chest
            # settle through the second catch without snapping the snout down.
            heights = np.array(fore_heights[:-1])
            velocity = heights - np.roll(heights, 1, axis=0)
            acceleration = velocity - np.roll(velocity, 1, axis=0)
            results["maxDrop"] = (-velocity.min(axis=0)).round(4).tolist()
            results["maxAcceleration"] = abs(acceleration).max(axis=0).round(4).tolist()
            assert np.all(-velocity.min(axis=0) < [0.065, 0.09])
            assert np.all(abs(acceleration).max(axis=0) < [0.03, 0.04])
            for shoulders in np.split(heights[:, 0], 2):
                assert np.ptp(shoulders) > 0.25
                assert 3 <= shoulders.argmin() <= 5
                assert 12 <= shoulders.argmax() <= 14
            contacts = dy[:-1] < 0.001
            results["landings"] = {
                key: np.flatnonzero(row & ~np.roll(row, 1)).tolist()
                for key, row in zip(feet, contacts.T)
            }
            results["flight"] = np.flatnonzero(~contacts.any(axis=1)).tolist()
            results["clearance"] = [
                round(float(step.min(axis=1).max()), 4) for step in np.split(dy[:-1], 2)
            ]
            # Check the visible pads. A stagger in the keys alone can still
            # look like a simultaneous landing if the next sole skims the floor.
            results["followThrough"] = {}
            for key, contact in results["landings"].items():
                paw = list(feet).index(key)
                if key in ("hand_L", "foot_R"):
                    gap = dy[np.array(contact) - 3, paw]
                    assert gap.min() > (0.32 if key == "hand_L" else 0.1), (key, gap)
                if key.startswith("hand"):
                    # Blender +Y points back. Follow the paw after it leaves
                    # the ground, through the fold and into the next reach.
                    indices = np.add.outer(contact, np.arange(18)) % len(contacts)
                    swing = tracks[indices, paw, 1]
                    trail = swing[:, 7] - swing[:, 5]
                    assert np.all(swing.argmax(axis=1) == 7) and trail.min() > 0.35
                    assert np.ptp(swing, axis=1).min() > 1.5
                    results["followThrough"][key] = trail.round(4).tolist()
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
    if name in ("Idle", "Walk", "Run", "Swim"):
        assert results["closure"] < 0.00002
    if name != "Swim":
        assert results["minZ"] > -0.015, name
        if name != "Run":
            assert results["support"] < 0.02, name
    if name in ("Walk", "Run"):
        for key, (low, high) in results["spanRatios"].items():
            assert 0.94 <= low <= high <= 1.06, (name, key, low, high)
        assert results["maxSlidePerFrame"] < 0.0001
assert min(stats["Walk"]["lift"]) > 0.065
assert min(stats["Walk"]["contactIntervals"]) >= 16
assert stats["Walk"]["minPlanted"] >= 2
print("PASS stable calf and forearm sections, grounded walk and planted paw travel")
run = stats["Run"]
assert run["frames"] == 37 and record["fps"] == 30
assert run["landings"] == {
    "hand_R": [0, 18],
    "hand_L": [3, 21],
    "foot_L": [9, 27],
    "foot_R": [12, 30],
}
assert run["contactIntervals"] == [10, 10, 8, 8]
assert run["flight"] == [17, 35]
assert all(0.04 < h < 0.1 for h in run["clearance"])
assert min(run["lift"][:2]) > 0.35 and min(run["lift"][2:]) > 0.18
print(
    "PASS staggered gallop, gradual chest drop, wrist follow-through and one airborne frame per stride"
)
print("PASS 10 recessed tail openings and tail tip clearance on all frames")
print(
    "PASS",
    sum(len(v) for v in record["clips"].values()),
    "frames, 30 bones, 6 eyes, 40 teeth, 2 tusks, 3 packed maps",
)
