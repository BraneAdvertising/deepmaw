"""Open the jaw on the standing sculpt or fit the character to the Stalk and Roar portraits."""

import argparse
import json
from pathlib import Path
import sys

import bpy
import bmesh
import numpy as np
from mathutils import Matrix, Vector
from mathutils.bvhtree import BVHTree

sys.dont_write_bytecode = True
sys.path.insert(0, str(Path(__file__).resolve().parent))
import surface  # noqa: E402
from surface import world as points, smooth  # noqa: E402


def unit(x):
    return x / np.maximum(np.linalg.norm(x, axis=-1, keepdims=True), 1e-8)


def mix(a, b, t):
    return a + (b - a) * t[:, None]


def spline(t, rows):
    """Evaluate a cubic for each column against the first column's landmarks."""
    ar = np.array(rows, float)
    k, v = ar[:, 0], ar[:, 1:]
    t = np.clip(t, k[0], k[-1])
    j = np.maximum(0, k.searchsorted(t) - 1)
    m = np.gradient(v, axis=0) / np.gradient(k)[:, None]
    d = (k[j + 1] - k[j])[:, None]
    s = (t - k[j])[:, None] / d
    return (
        v[j]
        + (3 - 2 * s) * s * s * (v[j + 1] - v[j])
        + s * (1 - s) * d * ((1 - s) * m[j] - s * m[j + 1])
    )


def ring_frames(o):
    # The guide's axial muscle was built in 590 successive 172-point hoops.
    # The first harmonic tracks how the local dorsal and lateral axes roll.
    p = points(o).reshape(590, 172, 3)
    phi = np.arange(172) * np.pi / 86
    center = p.mean(1)
    y = unit((p * np.cos(phi)[None, :, None]).mean(1) - center * np.cos(phi).mean())
    z = unit((p * np.sin(phi)[None, :, None]).mean(1) - center * np.sin(phi).mean())
    return center, y, z


# +X nose, +Y left, +Z up. Joint centers were measured on the textured study.
HIP = np.array([0.18, 0.0, 4.46])
SHOULDER = np.array([5.99, 0.0, 5.09])
NECK = np.array([6.12, 0.0, 5.15])
HINGE = np.array([8.686, 0.0, 5.083])


def rotation(tilt, yaw=0):
    return np.array(Matrix.Rotation(yaw, 3, "Z") @ Matrix.Rotation(-tilt, 3, "Y")).T


def place(p, source, destination, rot):
    return (p - source) @ rot + destination


def align(v, w):
    return np.array(Vector(v).rotation_difference(Vector(w)).to_matrix()).T


def solve(base, middle, end, to, goal, pole):
    """Two-link inverse kinematics. Move unreachable feet inward in the floor plane."""
    a, b = np.linalg.norm(middle - base), np.linalg.norm(end - middle)
    target = np.array(goal, float)
    target[2] = end[2]
    max_reach = np.sqrt((a + b - 0.027) ** 2 - (target[2] - to[2]) ** 2)
    delta = target[:2] - to[:2]
    if np.linalg.norm(delta) > max_reach:
        target[:2] = to[:2] + unit(delta) * max_reach
    axis = unit(target - to)
    span = np.linalg.norm(target - to)
    run = (span**2 + a**2 - b**2) / (2 * span)
    bend = np.sqrt(a * a - run * run)
    up = unit(pole - axis * np.dot(pole, axis))
    joint = to + axis * run + up * bend
    return joint, target


class Standing:
    pivot = HINGE
    head = np.eye(3)
    jaw = rotation(np.deg2rad(-54))

    def skull(self, p):
        return p


class Skeleton:
    def __init__(self, roar):
        self.roar = roar
        self.hip = np.array([-1.23, 0, 2.64]) if roar else np.array([0.12, 0.0, 4.07])
        self.trunk = rotation(0.193 if roar else -0.023)
        self.neck = rotation(1.161 if roar else 0.133, 0 if roar else 0.39)
        self.head = rotation(1.116 if roar else -0.257, 0 if roar else 1.061)
        self.throat = self.rib(NECK)
        self.pivot = place(HINGE, NECK, self.throat, self.neck)
        self.jaw = rotation(np.deg2rad(-79 if roar else -54)) @ self.head
        self.links = {}
        self.measure(
            "Spine",
            [HIP, SHOULDER, NECK, HINGE],
            [self.hip, self.rib(SHOULDER), self.throat, self.pivot],
        )

    def measure(self, name, start, finish):
        self.links[name] = (np.array(start).tolist(), np.array(finish).tolist())
        a, b = [np.linalg.norm(np.diff(path, axis=0), axis=1) for path in (start, finish)]
        assert np.max(abs(a - b)) < 2e-6
        print("LINKS", name, a.round(4), b.round(4), np.round(finish, 2), flush=True)

    def rib(self, p):
        return place(p, HIP, self.hip, self.trunk)

    def skull(self, p):
        return place(p, HINGE, self.pivot, self.head)

    def core(self, p, frames):
        x, y, z = p.T
        base = self.rib(p)
        throat = place(p, NECK, self.throat, self.neck)
        # Blend the neck at the base and behind the occiput only.
        t = smooth(x, 4.76, 7.53)
        if self.roar:
            # Leave room for the dorsal plates to fan back as the throat arches up.
            upper = smooth(z, 5.45, 7.9)
            t = t * (1 - upper) + smooth(x, 3.2, 8.55) * upper
        v = mix(base, throat, t)
        v = mix(v, self.skull(p), smooth(x, 6.7, 8.28))
        # Follow the roll of the reference tail. Keep the study's cross-section.
        r, h = spline(
            x,
            [
                (-10.656, 0, 3.47),
                (-10.35, 17, 3.69),
                (-9.65, 45, 3.99),
                (-8.8, 73, 4.04),
                (-7.8, 103, 3.98),
                (-6.95, 129, 3.79),
                (-6, 153, 3.56),
                (-5, 177, 3.48),
                (-4, 200, 3.5),
                (-3, 224, 3.69),
                (-2, 246, 3.96),
                (-1, 272, 4.16),
                (0, 300, 4.29),
                (1.6, 341, 4.56),
            ],
        ).T

        def sample(data):
            return np.column_stack([np.interp(r, np.arange(590), a) for a in data.T])

        center, lateral, up = map(sample, frames)
        trail = center + lateral * y[:, None] + up * (z - h)[:, None]
        if not self.roar:
            trail[:, 2] += 0.16 * np.exp(-(((x + 5.75) / 1.65) ** 2))
            trail[:, 1] += 0.30 * smooth(x, -2.3, -4.9)
        return mix(v, trail, smooth(x, 0.05, -2.23))

    def limb(self, p, sign, fore):
        x, y, z = p.T
        right = sign < 0
        if fore:
            a = SHOULDER + [0, sign * 1.91, 0]
            b = np.array([5.78, sign * 2.36, 3.29])
            c = np.array([6.72, sign * 2.22, 0.97])
            if self.roar:
                goal, turn = ((4.2, -5.06, 0), -1.02) if right else ((6.14, 4.12, 0), -0.14)
                pole = [-1.0, sign * 0.36, 0.07]
            else:
                goal, turn = ((3.29, -2.72, 0), 0.24) if right else ((5.92, 2.56, 0), -0.64)
                pole = [-1.0, sign * 0.36, 0]
            knee = smooth(z, 2.39, 4.07)
            ankle = smooth(z, 0.72, 1.89)
        else:
            a = HIP + [0.0, sign * 1.49, 0]
            b = np.array([0.60, sign * 1.73, 2.97])
            c = np.array([-0.74, sign * 1.88, 1.39])
            if self.roar:
                goal, turn = ((-4.04, -3.16, 0), -0.68) if right else ((-3.58, 2.81, 0), -0.26)
                pole = [0.56, sign * 1.0, -0.23]
            else:
                goal, turn = ((-2.28, -2.38, 0), -0.19) if right else ((0.61, 2.43, 0), 0.21)
                pole = [1.0, sign * 0.36, 0.13]
            knee = smooth(z, 2.25, 3.69)
            ankle = smooth(z, 0.82, 1.98)
        u = self.rib(a)
        w, t = solve(a, b, c, u, goal, np.array(pole))
        self.measure(("Fore" if fore else "Hind") + (".R" if right else ".L"), [a, b, c], [u, w, t])
        first = align(b - a, w - u)
        second = align(c - b, t - w)
        # Twist around the shin so the claws fan out without shearing the wrist.
        twist = np.array(Matrix.Rotation(turn * 0.58, 3, Vector(w - t))).T
        thigh = place(p, a, u, first)
        shin = place(p, b, w, second @ twist)
        foot = place(p, c, t, rotation(0.0, turn))
        return mix(foot, mix(shin, thigh, knee), ankle)


ARCADE = (
    "Throat",
    "Vault of mouth",
    "Bioluminescent throat fold",
    "Pharyngeal arch",
    "Pharyngeal web",
    "Gular light",
    "Buccal membrane",
    "Tongue",
    "Upper fang",
    "Lower fang",
    "Alveolar collar",
    "Dentary lip",
    "Upper gum",
    "Gumline",
    "Swept lower tusk",
    "Tusk socket",
    "Maxillary edge",
    "Jaw hinge",
)


def seat_teeth(o, p, rig):
    """Sink the roots and tooth collars into their own gum in the open pose."""
    if not o.name.startswith(
        ("Upper fang", "Lower fang", "Alveolar collar", "Swept lower tusk", "Tusk socket")
    ):
        return p
    lower = o.parent.name == "Jaw pivot"
    frame = rig.jaw if lower else rig.head
    x, y, _ = (p.mean(axis=0) - rig.pivot) @ frame.T
    # The sides of the arcade are flatter than the curve under the nose.
    radial = unit(np.array([max(x - 0.61, 0.0), 1.6 * y, 0.0]))
    inset = 0.036 if lower else 0.054
    step = -inset * radial
    step[2] = -0.009 if lower else 0.011
    return p + step @ frame


def fit_arcade(scene, rig, guide):
    """Fit only the pocket of soft tissue and the teeth into the study's native jaw."""
    pivot = bpy.data.objects["Jaw pivot"]
    hinge = np.array(pivot.matrix_world.translation)
    size = np.array([0.818, 0.90, 0.81])

    def adapt(p):
        return ((p - hinge) @ guide.T * size) @ rig.head + rig.pivot

    pending = []
    for o in scene.objects:
        if o.name == "Breath":
            o.location = adapt(np.array(o.matrix_world.translation))
            o.data.energy *= size[0] ** 2
            o.data.shadow_soft_size *= size[0]
        if o.type == "MESH" and o.name.startswith(ARCADE):
            pending.append((o, seat_teeth(o, adapt(points(o)), rig)))
    pivot.location = rig.pivot
    bpy.context.view_layer.update()
    for o, p in pending:
        dest = p.mean(0)
        o.matrix_world = Matrix.Translation(Vector(dest))
        o.data.vertices.foreach_set("co", np.ascontiguousarray(p - dest, "f").ravel())
        o.data.update()
    bpy.context.view_layer.update()


def weights(mesh, p):
    """Diffuse attachment masks over the actual edges, including the armpits."""
    x, y, z = p.T
    d = abs(y)
    front = (
        smooth(x, 4.42, 5.78) * smooth(x, 7.76, 6.73) * smooth(d, 0.94, 2.12) * smooth(z, 6.34, 4.78)
    )
    back = (
        smooth(x, -1.44, -0.55) * smooth(x, 1.94, 0.91) * smooth(d, 0.60, 1.54) * smooth(z, 5.47, 4.09)
    )
    front = np.maximum(front, ((x > 3) & (d > 1.0)) * smooth(z, 3.53, 2.87))
    back = np.maximum(back, ((x < 2) & (x > -1.45) & (d > 0.73)) * smooth(z, 3.26, 2.8))
    front[(z < 2.7) & (x > 3)] = 1.0
    back[(z < 2.52) & (x < 3)] = 1.0
    # Keep the inner skin of each limb attached to the same limb as the outer skin.
    front[(x > 4.75) & (x < 7.5) & (d > 1.68) & (z < 3.51)] = 1.0
    back[(x > -1.18) & (x < 1.32) & (d > 1.22) & (z < 3.38)] = 1.0
    anchor = np.column_stack((front, back))
    edges = np.empty(len(mesh.edges) * 2, np.int32)
    mesh.edges.foreach_get("vertices", edges)
    i, j = np.vstack((edges.reshape(-1, 2), edges.reshape(-1, 2)[:, ::-1])).T
    deg = np.bincount(i)
    out = anchor.copy()
    free = 0.93 * (smooth(z, 2.39, 3.7) * smooth(z, 6.28, 5.09))[:, None]
    for step in range(28):
        avg = np.column_stack([np.bincount(i, weights=channel[j]) / deg for channel in out.T])
        out = anchor * (1 - free) + free * avg
    return out.T


def pose_body(o, p, frames, rig):
    x, y, z = p.T
    q = rig.core(p, frames)
    fore, hind = weights(o.data, p)
    for side, sign in [("R", -1), ("L", 1)]:
        for name, w in [("Fore", fore), ("Hind", hind)]:
            w = w * (y * sign > 0)
            q = mix(q, rig.limb(p, sign, name == "Fore"), w)
            patch = (w > 0.95) & (z < 1.0)
            low = q[patch, 2].min()
            q[:, 2] -= low * w * (1 - smooth(z, 0.15, 0.75))
            print("FOOT", side, name, np.round(q[patch].mean(0), 3), q[patch, 2].min(), flush=True)
            g = o.vertex_groups.new(name=name + "." + side)
            for v in np.flatnonzero(w > 0.001):
                g.add([int(v)], float(w[v]), "REPLACE")
    return q


def split(o, lower=False):
    # Restrict the cut to the head, keeping the feet directly below it intact.
    m = o.data
    m.materials.append(bpy.data.objects["Throat"].active_material)
    v = points(o)
    feet = v[v[:, 2] < 2].copy()

    def height(p):
        x = p[:, 0]
        return np.minimum(5.242 - 0.158 * (x - 9.0), 4.1 + 5 * (x - 8.52))

    def offset(p):
        return (3 + height(p)) * smooth(p[:, 0], 8.31, 8.58) - 3

    # The plane follows the lip and turns down at the hinge. Offset only the
    # region in front of the longest claw, so foot coordinates stay bit exact.
    v[:, 2] -= np.where(v[:, 0] > 8.30, offset(v), 0)
    m.vertices.foreach_set("co", v.astype("f").ravel())
    bm = bmesh.new()
    bm.from_mesh(m)
    region = [e for e in bm.edges if min(p.co.x for p in e.verts) > 7.75]
    verts = set(v for e in region for v in e.verts)
    faces = set(f for e in region for f in e.link_faces)
    bmesh.ops.bisect_plane(
        bm,
        geom=list(verts) + region + list(faces),
        plane_co=(0, 0, -0.001),
        plane_no=(0, 0, 1),
        clear_inner=not lower,
        dist=1e-6,
    )
    if lower:
        bmesh.ops.delete(bm, geom=[v for v in bm.verts if v.co.z > -0.00099], context="VERTS")
    boundary = [e for e in bm.edges if e.is_boundary]
    assert boundary and all(e.verts[0].co.x > 8.33 for e in boundary)
    if lower:
        cap = bmesh.ops.triangle_fill(bm, edges=boundary, use_beauty=True)
        for face in cap["geom"]:
            if isinstance(face, bmesh.types.BMFace):
                face.material_index = 1
    vs = list(bm.verts)
    v = np.array([b.co for b in vs])
    v[:, 2] += np.where(v[:, 0] > 8.30, offset(v), 0)
    for vert, xyz in zip(vs, v):
        vert.co = xyz
    if not lower:
        center = bm.verts.new((9.53, 0, 5.54))
        for edge in boundary:
            a, b = edge.verts
            if edge.link_loops[0].vert == a:
                a, b = b, a
            face = bm.faces.new([a, b, center])
            face.material_index = 1
    bmesh.ops.recalc_face_normals(bm, faces=list(bm.faces))
    bm.normal_update()
    bm.to_mesh(m)
    bm.free()
    m.update()
    check = points(o)
    if lower:
        assert np.min(check[:, 0]) > 8.30
        return
    assert np.array_equal(feet, check[check[:, 2] < 2])
    print("UNCHANGED FEET", len(feet), "PALATE", len(boundary), flush=True)


def check_body(o):
    bm = bmesh.new()
    bm.from_mesh(o.data)
    bm.faces.ensure_lookup_table()
    tree = BVHTree.FromBMesh(bm)
    bad = [
        (a, b)
        for a, b in tree.overlap(tree)
        if a < b and not (set(bm.faces[a].verts) & set(bm.faces[b].verts))
    ]
    print(
        "MANIFOLD",
        sum(not e.is_manifold for e in bm.edges),
        "VOL",
        bm.calc_volume(signed=True),
        "OVERLAPS",
        len(bad),
        flush=True,
    )
    assert all(e.is_manifold for e in bm.edges)
    if bad:
        print(
            "COLLISIONS",
            np.round(
                [bm.faces[a].calc_center_median()[:] for a, b in bad[:: max(1, len(bad) // 12)]], 2
            ),
        )
    bm.free()
    assert not bad


def caudal_details(scene, body, centers, roar):
    """Seat the original tail ornaments on the curl of the extended study tail."""
    for o in list(scene.objects):
        if o.name.startswith("Ventral socket"):
            lamp = scene.objects[o.name.replace("socket", "photophore")]
            side = Vector((0.0, 1.0 if lamp.location.y > o.location.y else -1.0, 0.0))
            ok, hit, _, _ = body.ray_cast(o.location + side * 0.65, -side, distance=1.45)
            assert ok
            delta = side * ((hit - o.location).dot(side) - 0.025)
            lamp.location += delta
            o.location += delta
        elif o.name.startswith("Caudal thorn"):
            base = points(o)[:24].mean(0)
            station = np.linalg.norm(centers - base, axis=1).argmin()
            if roar and station > 116:
                bpy.data.objects.remove(o, do_unlink=True)
                continue
            radial = Vector(unit(base - centers[station]))
            root = Vector(centers[station])
            if not roar:
                x = np.interp(
                    station, [45, 73, 103, 129, 153, 177, 200], [-9.65, -8.8, -7.8, -6.95, -6, -5, -4]
                )
                root.y += 0.30 * smooth(x, -2.3, -4.9)
                root.z += 0.16 * np.exp(-(((x + 5.75) / 1.65) ** 2))
            ok, hit, _, _ = body.ray_cast(root, radial, distance=1.6)
            assert ok
            o.location += root.lerp(hit, 0.65) - Vector(base)
    bpy.context.view_layer.update()


def build(args):
    roar = args.pose == "Roar"
    out = args.output.resolve()
    out.mkdir(parents=True, exist_ok=False)
    standing = args.pose == "Open"
    if standing:
        bpy.ops.wm.open_mainfile(filepath=str(args.source.resolve()), load_ui=False, use_scripts=False)
        sc = bpy.context.scene
        sc.name = "ABYSSAL  /  Open jaw"
        col = sc.collection
        objects = [o for o in sc.objects if o.name.startswith(("Abyssal · color study", "Eye."))]
        with bpy.data.libraries.load(str(Path("art/Abyssal-Stalk.blend").resolve()), link=False) as (
            src,
            dst,
        ):
            dst.objects = [
                n
                for n in src.objects
                if n.startswith(ARCADE) or n in ("Breath", "Jaw pivot", "ABYSSAL  /  move creature")
            ]
        for obj in dst.objects:
            col.objects.link(obj)
        bpy.context.view_layer.update()
        guide = rotation(-0.257, 1.061)
        rig = Standing()
        fit_arcade(sc, rig, guide)
    else:
        bpy.ops.wm.open_mainfile(
            filepath=str(Path("art/Abyssal-" + args.pose + ".blend").resolve()),
            load_ui=False,
            use_scripts=False,
        )
        sc = bpy.context.scene
        guides = ring_frames(bpy.data.objects["Axial musculature"])
        col = bpy.data.objects["Axial musculature"].users_collection[0]
        rig = Skeleton(roar)
        for o in list(sc.objects):
            if o.type != "MESH" or o.name == "Stage" or o.name.startswith(ARCADE):
                continue
            if o.name.startswith(
                (
                    "Caudal thorn",
                    "Return crest",
                    "Return scute",
                    "Edge scute",
                    "Ventral photophore",
                    "Ventral socket",
                )
            ):
                continue
            bpy.data.objects.remove(o, do_unlink=True)
        fit_arcade(sc, rig, rig.head)
        with bpy.data.libraries.load(str(args.source.resolve()), link=False) as (library, new):
            new.objects = [
                n for n in library.objects if n.startswith(("Abyssal · color study", "Eye."))
            ]
        assert len(new.objects) == 7
        for obj in new.objects:
            col.objects.link(obj)
        objects = new.objects
    bpy.context.view_layer.update()
    root = bpy.data.objects["Jaw pivot"].parent
    body = max(objects, key=lambda o: len(o.data.vertices))
    eyes = {o: points(o) for o in objects if o != body}
    transform = body.matrix_world.copy()
    surface.apply(body, points(body))
    jaw = body.copy()
    jaw.data = body.data.copy()
    col.objects.link(jaw)
    jaw.name = "Abyssal • chin"
    split(jaw, True)
    split(body)
    p = points(body)
    jp = points(jaw)
    q = p if standing else pose_body(body, p, guides, rig)
    print("RANGE", q.min(0), q.max(0))
    assert np.isfinite(q).all()
    surface.apply(body, q)
    surface.apply(jaw, place(jp, HINGE, rig.pivot, rig.jaw))
    surface.settle(body)
    surface.settle(jaw)
    for part, rest in [(body, p), (jaw, jp)]:
        check_body(part)
        if args.levels:
            surface.detail(part, rest, transform, args.levels, cut=True)
        else:
            surface.field(part.data, "Recess", np.ones(len(rest)))
            surface.field(part.data, "Rest", rest)
    if not standing:
        caudal_details(sc, body, guides[0], roar)
    surface.material(body)
    jaw.parent = bpy.data.objects["Jaw pivot"]
    jaw.matrix_parent_inverse = jaw.parent.matrix_world.inverted()
    body.parent = root
    body.name = "Abyssal • " + args.pose
    for o, pos in eyes.items():
        o.parent = None
        o.matrix_parent_inverse = Matrix.Identity(4)
        surface.apply(o, rig.skull(pos))
        o.parent = root
    if standing:
        assert np.allclose(np.ptp(points(body), axis=0), np.ptp(p, axis=0), atol=0.0003)
        args.width = round(2400 * args.percent / 100)
        if "02" in args.views:
            raise ValueError("Use 01 (portrait), 03 (mouth) or 04 (clear background) when standing.")
        args.views = [{"01": "Study", "03": "face", "04": "transparent"}[name] for name in args.views]
        surface.output(sc, args, out)
        return
    (out / "joints.json").write_text(json.dumps(rig.links, indent=2) + "\n")
    bpy.data.orphans_purge(do_recursive=True)
    bpy.context.view_layer.update()
    bpy.ops.object.select_all(action="DESELECT")
    body.select_set(True)
    bpy.context.view_layer.objects.active = body
    # Give the ends of the extended tail a margin in the original portrait.
    sc.camera.data.ortho_scale *= 1.016 if roar else 1.045
    sc.objects["Fill"].data.energy *= 1.16
    for scene in bpy.data.scenes:
        label = args.pose if scene == sc else args.pose + " in clay"
        scene.name = "ABYSSAL  /  " + label
        scene.render.filepath = "//renders/" + label + ".png"
        scene.render.threads_mode = "FIXED"
        scene.render.threads = 8
        scene.render.resolution_percentage = 100
        scene.cycles.samples = args.samples
        scene.view_settings.exposure += 0.26 if scene == sc else 0
        scene.cycles.use_denoising = True
    anchor = next(o for o in sc.objects if o.type == "CAMERA" and o.name.startswith("03"))
    aim = Vector(rig.pivot + np.array([0.96, 0, 0.1]) @ rig.head)
    aim.z -= 0.56 if roar else -0.14
    anchor.location = aim + 42 * (anchor.matrix_world.to_3x3() @ Vector((0, 0, 1)))
    anchor.data.ortho_scale = 8.65 if roar else 7.64
    for area in bpy.context.screen.areas:
        if area.type == "VIEW_3D":
            sp = area.spaces.active
            sp.region_3d.view_perspective = "CAMERA"
            sp.region_3d.view_camera_zoom = 9
            sp.overlay.show_overlays = False
            sp.shading.color_type = "TEXTURE"
    if args.save:
        bpy.ops.wm.save_as_mainfile(
            filepath=str(out / (args.pose + ".blend")), copy=True, compress=True
        )
    for view in args.views:
        sc.camera = next(o for o in sc.objects if o.type == "CAMERA" and o.name.startswith(view))
        sc.render.resolution_percentage = args.percent
        label = args.pose if view == "01" else args.pose + "-" + view
        sc.render.filepath = str(out / (label + ".png"))
        bpy.ops.render.render(write_still=True, scene=sc.name)


if __name__ == "__main__":
    cli = argparse.ArgumentParser(description=__doc__)
    cli.add_argument("pose", choices=["Stalk", "Roar", "Open"])
    cli.add_argument("output", type=Path)
    cli.add_argument(
        "--source", type=Path, default=Path("art/Abyssal-study/local/results/presentation/studio.blend")
    )
    cli.add_argument("--levels", type=int, default=3, choices=[0, 1, 2, 3])
    cli.add_argument("--samples", type=int, default=40)
    cli.add_argument("--percent", type=int, default=100)
    cli.add_argument("--views", nargs="+", default=["01"], choices=["01", "02", "03", "04"])
    cli.add_argument("--save", action="store_true")
    build(cli.parse_args(sys.argv[sys.argv.index("--") + 1 :]))
