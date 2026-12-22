"""Split and line the jaws. Fit the eyes, gill slits and caudal photophores to the skin."""

from pathlib import Path
import sys
import json
import bpy
import bmesh
from mathutils import Vector
from math import tau, cos, sin
import numpy as np

root = Path(sys.argv[-1]).resolve()
body = bpy.data.objects["Mantle"]
scene = bpy.context.scene
bpy.context.preferences.filepaths.save_version = 0


def smooth(x, a, b):
    u = np.clip((x - a) / (b - a), 0, 1)
    return u * u * (3 - 2 * u)


def material(name, rgb, rough=0.47, light=0):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    shader = m.node_tree.nodes.get("Principled BSDF")
    shader.inputs["Base Color"].default_value = (*rgb, 1)
    shader.inputs["Roughness"].default_value = rough
    if light:
        shader.inputs["Emission Color"].default_value = (*rgb, 1)
        shader.inputs["Emission Strength"].default_value = light
    m.diffuse_color = (*rgb, 1)
    return m


glow = material("Luminous", (0.016, 0.478, 0.635), 0.21, 0.79)


def cornea():
    # Bake a single radial iris texture shared by the six separately editable globes.
    size = 256
    v, u = (np.indices((size, size)) + 0.5) / size * 2 - 1
    r = np.hypot(u, v)
    angle = np.arctan2(v, u) + 0.03 * np.sin(17 * r)
    fibre = (
        0.13 * np.sin(angle * 49)
        + 0.11 * np.cos(angle * 83 - r * 5)
        + 0.08 * np.cos(angle * 177)
    )
    brightness = (
        (0.52 + 0.54 * np.exp(-(((r - 0.38) * 3) ** 2)) + fibre)
        * smooth(r, 0.99, 0.55)
        * (0.86 - 0.53 * v)
    )
    pupil = smooth(abs(u) * 7.3 + abs(v * 1.45) ** 1.6, 0.86, 1.005)
    color = (brightness * pupil)[:, :, None] * np.array(
        [0.015, 0.31, 0.403]
    ) + np.array([0.002, 0.008, 0.012])
    # Reflections on the upper cornea remain legible at gameplay distance.
    wet = np.exp(-(((u + 0.17) / 0.082) ** 2) - ((v - 0.37) / 0.072) ** 2)
    wet += 0.51 * np.exp(-(((u - 0.025) / 0.034) ** 2) - ((v - 0.27) / 0.058) ** 2)
    color += wet[:, :, None] * np.array([1.22, 1.52, 1.63])
    image = bpy.data.images.new("Iris", size, size, alpha=False)
    image.pixels.foreach_set(
        np.dstack((color, np.ones((size, size)))).astype("f").ravel()
    )
    image.filepath_raw = str(root / "Iris.png")
    image.file_format = "PNG"
    image.save()
    image.pack()
    m = material("Iris", (0.01, 0.34, 0.44), 0.207, 0.475)
    g = m.node_tree
    tex = g.nodes.new("ShaderNodeTexImage")
    tex.location = (-460, 120)
    tex.image = image
    for key in ("Base Color", "Emission Color"):
        g.links.new(tex.outputs[0], g.nodes.get("Principled BSDF").inputs[key])
    return m


iris = cornea()
black = material("Obsidian", (0.002, 0.002, 0.003), 0.71)
black.node_tree.nodes.get("Principled BSDF").inputs[
    "Specular IOR Level"
].default_value = 0.26
rim = material("Scute", (0.078, 0.106, 0.138), 0.4)
enamel = material("Enamel", (0.432, 0.36, 0.295), 0.31)
lining = material("Mucosa", (0.115, 0.037, 0.043), 0.34)
rose = material("Tongue", (0.172, 0.056, 0.062), 0.27)


def rigid(obj, joint):
    group = obj.vertex_groups.new(name=joint)
    group.add(list(range(len(obj.data.vertices))), 1, "REPLACE")
    return obj


def loft(name, sections, mats, bone):
    # Closed tubes with matching ring counts. Each row ends in a material index.
    n = len(sections[0][0])
    pts = []
    faces = []
    ids = []
    for r, (row, k) in enumerate(sections):
        pts.extend(row)
        if r:
            for j in range(n):
                u = r * n + j
                v = r * n + (j + 1) % n
                faces.append((u - n, v - n, v, u))
                ids.append(k)
    faces.extend([list(reversed(range(n))), list(range(len(pts) - n, len(pts)))])
    ids.extend([sections[0][1], sections[-1][1]])
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(pts, [], faces)
    for m in mats:
        mesh.materials.append(m)
    for f, k in zip(mesh.polygons, ids):
        f.material_index = k
        f.use_smooth = True
    bm = bmesh.new()
    bm.from_mesh(mesh)
    bmesh.ops.recalc_face_normals(bm, faces=list(bm.faces))
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(name, mesh)
    scene.collection.objects.link(obj)
    return rigid(obj, bone) if bone else obj


def ring(p, u, v, n):
    return [p + u * cos(tau * j / n) + v * sin(tau * j / n) for j in range(n)]


def surface(x, z, s):
    hit, p, normal, _ = body.ray_cast((x, s * 2, z), (0, -s, 0))
    assert hit, (x, z)
    return p


# The planes of the eyelids follow the cheek. The pupil remains vertical.
eyes = [(1.603, 1.654, 0.084), (1.421, 1.698, 0.068), (1.27, 1.735, 0.052)]
slate = body.data.materials[0]


def scales(obj, coords):
    # Reuse a patch of the flank for small overlapping plates.
    uv = obj.data.uv_layers.new(name=body.data.uv_layers.active.name)
    for loop in obj.data.loops:
        u, v = coords[loop.vertex_index]
        uv.data[loop.index].uv = (0.504 + 0.033 * u, 0.491 + 0.043 * v)
    return obj


def orbit(x, z, s, r, label):
    p = surface(x, z, s)
    normal = Vector((0.44 if x > 1.34 else 0.335, s, 0)).normalized()
    u = Vector((abs(normal.y), -s * normal.x, 0))
    v = Vector((0, 0, 1))

    def contour(w, h, depth):
        pts = []
        for j in range(16):
            a = tau * j / 16
            t = cos(a)
            y = sin(a)
            dz = h * y * (1 - 0.32 * t * t) - 0.495 * w * t
            d = depth - 0.17 * dz - 0.075 * (w * t) ** 2
            pts.append(p + r * (w * t * u + dz * v + d * normal))
        return pts

    globe = loft(
        "Eye." + label,
        [
            (contour(w, 0.674 * w, d), k)
            for w, d, k in [
                (0.16, 0.404, 0),
                (0.49, 0.36, 0),
                (0.81, 0.245, 0),
                (1.046, 0.104, 0),
                (0.85, -0.39, 1),
                (0.24, -0.77, 1),
            ]
        ],
        [iris, black],
        "head",
    )
    uv = globe.data.uv_layers.new(name=body.data.uv_layers.active.name)
    for loop in globe.data.loops:
        delta = (globe.data.vertices[loop.vertex_index].co - p) / r
        uv.data[loop.index].uv = (0.5 + delta.dot(u) / 2.0, 0.5 + delta.z / 1.49)

    # Recessed dark waterline with a fine fold below, tucked under the brow.
    sections = []
    coords = []
    for w, h, d, k in [
        (0.90, 0.58, 0.065, 0),
        (0.965, 0.643, 0.217, 0),
        (1.025, 0.712, 0.218, 1),
        (1.115, 0.794, 0.144, 2),
        (1.17, 0.871, 0.18, 2),
        (1.33, 1.11, -0.39, 2),
    ]:
        ring_pts = contour(w, h, d)
        sections.append((ring_pts, k))
        coords.extend(
            [((q - p).dot(u) / r * 0.65, (q.z - z) / r * 0.65) for q in ring_pts]
        )
    scales(loft("Socket." + label, sections, [black, rim, slate], "head"), coords)


def bridge(y, z):
    return 1.946 - 0.55 * (y - 0.134) - 0.447 * (z - 1.574)


def naris(s, side):
    # An elliptical inner wall returns into the hollow sculpted in the skin.
    sections = []
    coords = []
    for w, offset, k in [
        (0.15, -0.032, 0),
        (0.635, -0.007, 0),
        (0.817, 0.01, 0),
        (0.99, 0.013, 1),
        (1.15, 0.012, 1),
        (1.53, -0.061, 1),
    ]:
        pts = []
        for j in range(14):
            t = tau * j / 14
            h = w * sin(t)
            y = 0.134 + 0.038 * w * cos(t) + 0.006 * h
            z = 1.574 + 0.047 * h
            pts.append(Vector((bridge(y, z) + offset, s * y, z)))
            coords.append((w * cos(t) * 0.43, h * 0.42))
        sections.append((pts, k))
    scales(loft("Naris." + side, sections, [black, slate], "head"), coords)


def refine_skull():
    mesh = body.data
    bm = bmesh.new()
    bm.from_mesh(mesh)

    # Retain UVs around the nasal cavities while adding local depth resolution.
    def muzzle(p):
        return p.x > 1.864 and 0.032 < abs(p.y) < 0.242 and 1.486 < p.z < 1.692

    area = [e for e in bm.edges if all(muzzle(v.co) for v in e.verts)]
    bmesh.ops.subdivide_edges(bm, edges=area, cuts=2, use_grid_fill=True)

    def distance(p):
        h = (p.z - 1.574) / 0.047
        return np.hypot((abs(p.y) - 0.134 - 0.006 * h) / 0.038, h)

    for vert in bm.verts:
        p = vert.co
        x, y, z = p
        if muzzle(p):
            d = distance(p)
            plane = bridge(abs(y), z)
            blend = smooth(d, 2.21, 1.12)
            p.x += (
                (plane - x) * blend
                + 0.01 * np.exp(-(((d - 1.32) / 0.42) ** 2))
                - 0.064 * smooth(d, 1.13, 0.53)
            )
        # Tuck the rounded ends of the original scutes within their new tips.
        if z > 1.8 and abs(y) < 0.16:
            for cx, cz in [(0.724, 2.125), (0.198, 2.051), (-0.26, 1.886)]:
                if abs(x - cx) < 0.2 and abs(z - cz) < 0.17:
                    p.x += (
                        0.102
                        * smooth(x, cx + 0.127, cx - 0.08)
                        * smooth(z, cz - 0.057, cz + 0.03)
                        * smooth(abs(y), 0.16, 0.045)
                    )

        if x < 0.97 or x > 1.92 or z < 1.625 or abs(y) < 0.26:
            continue
        # A long temple point and a continuous low brow with three shallow arches.
        a = abs(y)
        sign = 1 if y > 0 else -1
        wing = (
            smooth(x, 1.335, 1.062) * smooth(a, 0.41, 0.567) * smooth(z, 1.791, 1.906)
        )
        p.x -= 0.211 * wing
        p.y += sign * 0.075 * wing
        p.z += 0.051 * wing
        height = 1.808 - 0.258 * (x - 1.267)
        edge = (
            np.exp(-(((z - height) / 0.078) ** 2))
            * smooth(x, 1.062, 1.218)
            * smooth(x, 1.91, 1.612)
        )
        ledge = smooth(a, 0.528 - 0.48 * (x - 1.267), 0.578 - 0.48 * (x - 1.267))
        arch = max(np.exp(-(((x - c) / r) ** 2)) for c, _, r in eyes)
        p.y += sign * edge * ledge * 0.032
        p.z -= edge * ledge * (0.045 - 0.032 * arch)
    bm.to_mesh(mesh)
    bm.free()
    mesh.update()
    bpy.context.view_layer.update()


def lips(p):
    x = p[:, 0]
    return (
        1.497
        + 0.046 * smooth(x, 1.066, 1.388)
        - 0.154 * smooth(x, 1.374, 1.929)
        + 0.015 * smooth(x, 1.832, 1.976)
    )


def hinge(obj):
    # The lip and chin must share the same falloff when the jaw opens.
    x = np.array([v.co.x for v in obj.data.vertices])
    fraction = smooth(x, 1.077, 1.435)
    for bone, weights in [("jaw", fraction), ("head", 1 - fraction)]:
        group = obj.vertex_groups.new(name=bone)
        for i, w in enumerate(weights):
            if w > 0:
                group.add([i], float(w), "REPLACE")


def labial_edge(border, lower):
    # A low fold follows each tooth row, with a thicker lip at the symphysis.
    cheek = np.array([(x, y, z) for x, y, z in border if x > 1.124 and y >= -1e-5])
    phi = np.arctan2(cheek[:, 1], cheek[:, 0] - 1.417)
    order = np.argsort(phi)
    angle = np.linspace(-phi.max(), phi.max(), 53)
    pts = np.array([np.interp(abs(angle), phi[order], col[order]) for col in cheek.T]).T
    pts[:, 1] *= np.sign(angle)
    pts[1:-1] = 0.2 * pts[:-2] + 0.6 * pts[1:-1] + 0.2 * pts[2:]
    rows = []
    uv = []
    for i, (x, y, z) in enumerate(pts):
        tangent = pts[min(i + 1, len(pts) - 1)] - pts[max(i - 1, 0)]
        norm = Vector((tangent[1], -tangent[0], 0)).normalized()
        w = (0.026 if lower else 0.021) * (0.35 + 0.65 * smooth(x, 1.12, 1.372))
        w *= 1 + 0.11 * cos(i * 2.83)
        shift = w * 0.59 if lower else w * 0.83
        center = Vector((x, y, z + (-shift if lower else shift))) - norm * w * 0.16
        if lower:
            root = np.exp(-(((x - 1.785) / 0.061) ** 2))
            center += norm * 0.015 * root
            center.z += 0.009 * root
            w *= 1 + 0.31 * root
        rows.append((ring(center, norm * w, Vector((0, 0, w)), 6), 0))
        uv.extend(
            [
                (0.83 * cos(i * 0.325), 0.42 * sin(j * tau / 6) + 0.32 * sin(i * 0.325))
                for j in range(6)
            ]
        )
    ob = scales(
        loft("Lip.Mandible" if lower else "Lip.Maxilla", rows, [slate], None), uv
    )
    if lower:
        hinge(ob)
    else:
        rigid(ob, "head")


def split(obj, lower):
    mesh = obj.data
    mesh.materials.append(lining)

    # Bend the plane down at the hinge. Signed distance also protects the feet underneath.
    def offset(p):
        x, y, z = p.T
        gap = 0.0025 + 0.072 * smooth(x, 1.265, 1.875)
        h = lips(p) + (-gap if lower else gap)
        return -1 + (h + 1) * smooth(x, 0.94, 1.122) * smooth(z, 0.41, 0.83)

    pts = np.array([v.co for v in mesh.vertices])
    # The intervening air below the head has no vertices. The foot stays on the upper side.
    off = offset(pts)
    bm = bmesh.new()
    bm.from_mesh(mesh)
    original = bm.verts.layers.float.new("lip")
    for v, d in zip(bm.verts, off):
        v[original] = float(d)
        v.co.z -= d
    bmesh.ops.bisect_plane(
        bm,
        geom=list(bm.verts) + list(bm.edges) + list(bm.faces),
        plane_co=(0, 0, 0),
        plane_no=(0, 0, 1),
        clear_outer=lower,
        clear_inner=not lower,
        dist=0.000001,
    )
    for v in bm.verts:
        v.co.z += v[original]
    bm.verts.layers.float.remove(original)
    bmesh.ops.dissolve_degenerate(bm, edges=list(bm.edges), dist=0.00025)
    border = [e for e in bm.edges if e.is_boundary]
    assert border
    print(
        "Lip",
        lower,
        len(border),
        "limits",
        min(v.co.x for e in border for v in e.verts),
        min(v.co.z for e in border for v in e.verts),
    )
    # Trace the edge before rolling it toward the gum.
    labial_edge([tuple(v.co) for e in border for v in e.verts], lower)
    for v in {v for e in border for v in e.verts}:
        q = v.co
        a = smooth(q.x, 1.13, 1.549)
        q.y *= 1 - 0.014 * a
        q.x -= 0.009 * smooth(q.x, 1.75, 1.95)
    # Roll the lips inward, then line the palate and the floor of the mouth.
    for step, (scale, height) in enumerate(
        [(0.965, 0.008), (0.735, 0.048), (0.24, 0.064)]
    ):
        verts = {v for e in border for v in e.verts}
        copy = {}
        for v in verts:
            q = v.co.copy()
            q.x = 1.51 + (q.x - 1.51) * scale
            q.y *= scale
            center = 1.446 if lower else 1.566
            q.z = center + (q.z - center) * scale + (-1 if lower else 1) * height * 0.35
            if not lower and step == 1:
                # Arch the palate clear of the tongue as the jaw bites shut.
                q.z = max(q.z, 1.565 - 0.098 * smooth(q.x, 1.514, 1.87))
            copy[v] = bm.verts.new(q)
        for e in border:
            a, b = e.verts
            face = bm.faces.new([a, b, copy[b], copy[a]])
            face.material_index = 1
            face.smooth = True
        border = [e for e in bm.edges if e.is_boundary]
    cap = bmesh.ops.triangle_fill(bm, edges=border, use_beauty=True)
    for f in cap["geom"]:
        if isinstance(f, bmesh.types.BMFace):
            f.material_index = 1
            f.smooth = True
    bmesh.ops.recalc_face_normals(bm, faces=list(bm.faces))
    assert all(e.is_contiguous for e in bm.edges)
    bm.to_mesh(mesh)
    bm.free()
    mesh.update()


# Soften the pointed chin, round off the cut lip margins and give the lower
# jaw a broad pad beneath each tusk.
for vertex in body.data.vertices:
    p = vertex.co
    x, y, z = p
    if x > 1.4 and z > 1.0:
        pad = np.exp(-(((x - 1.789) / 0.082) ** 2) - ((z - 1.308) / 0.07) ** 2)
        p.y += 0.029 * pad * smooth(abs(y), 0.106, 0.219) * (1 if y > 0 else -1)
        p.z += 0.077 * smooth(z, 1.306, 1.048) * smooth(x, 1.585, 1.825)
        p.x += 0.024 * np.exp(-(((z - 1.29) / 0.072) ** 2)) * smooth(x, 1.775, 1.903)
        p.x -= 0.033 * smooth(x, 1.81, 2.002) * smooth(z, 1.567, 1.467)
body.data.update()
jaw = body.copy()
jaw.data = body.data.copy()
jaw.name = "Mandible"
scene.collection.objects.link(jaw)
split(jaw, True)
hinge(jaw)
split(body, False)
refine_skull()
for side, s in [("R", -1), ("L", 1)]:
    naris(s, side)
    for e, (x, z, r) in enumerate(eyes):
        orbit(x, z, s, r, f"{e + 1}.{side}")


def tooth(label, p, sign, r, h, direction, big=False):
    axis = Vector((1, 0, 0))
    width = Vector((0, 1, 0))
    rows = []
    if big:
        # Keep the root inside the lower gum, then flare past the upper lip.
        path = [
            (0, 0.89, 0, 0),
            (0.24, 1, 0.017, 0.03),
            (0.39, 0.835, 0.033, 0.058),
            (0.58, 0.64, 0.055, 0.101),
            (0.86, 0.275, 0.071, 0.132),
            (1, 0.045, 0.077, 0.14),
        ]
    else:
        path = [
            (t, k, -0.258 * h * t * t, 0.003 * t)
            for t, k in [(0, 0.89), (0.24, 1), (0.58, 0.64), (1, 0.045)]
        ]
    for t, k, dx, dy in path:
        q = p + Vector((dx, sign * dy, direction * h * t))
        rows.append(
            (ring(q, axis * (r * k), width * (r * k * 0.83), 12 if big else 5), 0)
        )
    loft(label, rows, [enamel], "jaw" if direction == 1 else "head")


for side, s in [("R", -1), ("L", 1)]:
    tooth("Tusk." + side, Vector((1.769, 0.196 * s, 1.284)), s, 0.044, 0.181, 1, True)
    for top, positions in [
        (
            True,
            [
                (1.438, 0.396),
                (1.492, 0.367),
                (1.55, 0.335),
                (1.609, 0.299),
                (1.666, 0.272),
                (1.72, 0.238),
                (1.768, 0.204),
                (1.818, 0.173),
                (1.867, 0.135),
                (1.901, 0.087),
                (1.912, 0.031),
            ],
        ),
        (
            False,
            [
                (1.51, 0.295),
                (1.561, 0.265),
                (1.612, 0.237),
                (1.666, 0.205),
                (1.717, 0.178),
                (1.768, 0.146),
                (1.815, 0.111),
                (1.852, 0.068),
                (1.862, 0.023),
            ],
        ),
    ]:
        model = body if top else jaw
        roots = []
        for j, (x, w) in enumerate(positions):
            axis = -1 if top else 1
            mid = float(lips(np.array([[x, 0, 0]]))[0])
            hit, pt, _, _ = model.ray_cast((x, s * w, mid), (0, 0, -axis))
            assert hit, (model.name, x, w)
            roots.append(pt.copy())
            pt.z -= axis * 0.008
            variation = (
                0.96,
                0.78,
                1.12,
                0.87,
                1.05,
                0.82,
                1.1,
                0.93,
                1.15,
                0.86,
                1.0,
            )[j]
            size = (0.013 + 0.006 * smooth(x, 1.42, 1.72)) * variation
            length = (
                min(0.069, 0.039 + 0.091 * (x - 1.43))
                * variation
                * (1 if top else 0.754)
            )
            label = "Upper" if top else "Lower"
            tooth(f"{label}.{side}.{j + 1:02}", pt, s, size, length, axis)
        # A continuous gum ridge surrounds the tooth roots on each arch.
        row = []
        for i, p in enumerate(roots):
            tangent = roots[min(i + 1, len(roots) - 1)] - roots[max(i - 1, 0)]
            radial = Vector((-tangent.y, tangent.x, 0)).normalized()
            p = p + Vector((0, 0, -0.003 * axis))
            row.append((ring(p, 0.024 * radial, Vector((0, 0, 0.014)), 6), 0))
        loft("Gum." + label + "." + side, row, [lining], "head" if top else "jaw")

rows = []
for x, w, z, r in [
    (1.314, 0.13, 1.45, 0.038),
    (1.362, 0.216, 1.466, 0.04),
    (1.41, 0.237, 1.468, 0.044),
    (1.56, 0.181, 1.432, 0.044),
    (1.69, 0.142, 1.384, 0.044),
    (1.756, 0.111, 1.366, 0.042),
    (1.803, 0.079, 1.355, 0.035),
    (1.84, 0.021, 1.35, 0.015),
]:
    pts = ring(Vector((x, 0, z)), Vector((0, w, 0)), Vector((0, 0, r)), 16)
    for p in pts:
        if p.z > z:
            p.z -= 0.013 * np.exp(-((p.y / 0.024) ** 2))
    rows.append((pts, 0))
loft("Tongue", rows, [rose], "jaw")

# Blend the base of the throat from the upper skull into the mandibular arch.
rows = []
for x, w, z, r in [
    (1.114, 0.22, 1.37, 0.11),
    (1.185, 0.33, 1.394, 0.157),
    (1.27, 0.311, 1.434, 0.13),
    (1.325, 0.19, 1.459, 0.059),
]:
    rows.append((ring(Vector((x, 0, z)), Vector((0, w, 0)), Vector((0, 0, r)), 16), 0))
throat = loft("Pharynx", rows, [lining], None)

# Positions in artist coordinates. Convert once to the executable game's joint space.
bones = dict(
    hips=(-1.01, 0, 1.122),
    chest=(0.165, 0, 1.31),
    neck=(0.529, 0, 1.395),
    neck_upper=(0.77, 0, 1.475),
    head=(1.018, 0, 1.52),
    jaw=(1.216, 0, 1.47),
    anchor_mouth=(1.956, 0, 1.391),
    anchor_chest=(0.46, 0, 1.107),
)
for side, s in [("R", -1), ("L", 1)]:
    for name, (x, y, z) in dict(
        arm=(0.344, 0.583, 1.229),
        elbow=(0.216, 0.827, 0.764),
        hand=(0.698, 0.959, 0.29),
        thigh=(-1.23, 0.443, 1.116),
        shin=(-1.105, 0.602, 0.752),
        foot=(-1.677, 0.735, 0.253),
    ).items():
        bones[name + "_" + side] = (x, s * y, z)
tailx = np.linspace(-1.4, -3.76, 10)
for i, x in enumerate(tailx):
    z = np.interp(
        x,
        [-3.83, -3.56, -3.2, -2.7, -2.35, -1.86, -1.4],
        [1.062, 1.139, 1.101, 1.006, 0.93, 0.961, 1.024],
    )
    bones[f"tail_{i}"] = (x, 0, z)
(root / "landmarks.json").write_text(
    json.dumps({k: (y, z, x) for k, (x, y, z) in bones.items()}, indent=2)
)


def assign(ob, W):
    # Keep the four strongest channels and renormalize after smoothing.
    keys = list(W)
    weights = np.array(list(W.values())).T
    top = np.argsort(-weights, axis=1)[:, :4]
    strongest = np.take_along_axis(weights, top, axis=1)
    strongest /= strongest.sum(axis=1, keepdims=True)
    assert np.isfinite(strongest).all()
    groups = [ob.vertex_groups.new(name=k) for k in keys]
    for vi, (row, ws) in enumerate(zip(top, strongest)):
        for k, w in zip(row, ws):
            if w > 1e-6:
                groups[k].add([vi], float(w), "REPLACE")


def relax_folds(mesh, p, a, b, degree):
    # The projected quads double back at the joints and under two tail scales.
    # Relax only those pockets before binding, leaving the outer scales fixed.
    x, y, z = p.T
    d = abs(y)

    def pocket(cx, cy, cz, radius):
        r2 = (x - cx) ** 2 + (d - cy) ** 2 + (z - cz) ** 2
        return smooth(r2 / radius**2, 1, 0.26)

    hip = pocket(-1.29, 0.33, 1.23, 0.21)
    under = np.maximum.reduce(
        [
            pocket(0.12, 0.60, 0.90, 0.24),
            pocket(-0.77, 0.37, 0.85, 0.20),
            pocket(-1.00, 0.30, 0.74, 0.16),
            pocket(-3.985, 0, 0.835, 0.07),
            pocket(-3.35, 0.10, 1.12, 0.055),
        ]
    )
    for i in range(90):
        # The dense knot above the hip needs more passes than the broad folds.
        amount = 0.64 * (np.maximum(under, hip) if i < 5 else hip)
        for col in p.T:
            col += amount * (np.bincount(a, col[b]) / degree - col)
    mesh.vertices.foreach_set("co", p.astype("f").ravel())
    mesh.update()


def skin(obj):
    p = np.array([v.co for v in obj.data.vertices])
    if obj == body:
        edges = np.array([e.vertices[:] for e in obj.data.edges])
        a, b = np.concatenate((edges, edges[:, ::-1])).T
        degree = np.maximum(1, np.bincount(a))
        relax_folds(obj.data, p, a, b, degree)
    x, y, z = p.T
    d = abs(y)
    chain = [(f"tail_{i}", tx) for i, tx in reversed(list(enumerate(tailx)))]
    chain += [
        ("hips", -0.975),
        ("chest", 0.185),
        ("neck", 0.527),
        ("neck_upper", 0.784),
        ("head", 1.07),
    ]
    idx = np.interp(x, [t for k, t in chain], np.arange(len(chain)))
    fore = (
        smooth(x, -0.53, -0.06)
        * smooth(x, 1.03, 0.53)
        * smooth(d, 0.39, 0.685)
        * smooth(z, 1.472, 1.125)
    )
    rear = smooth(x, -0.49, -0.847) * smooth(d, 0.227, 0.457) * smooth(z, 1.38, 0.97)
    fore = np.maximum(
        fore, (x > -0.65) * smooth(z, 0.93, 0.735) * smooth(d, 0.495, 0.6)
    )
    rear = np.maximum(
        rear, (x < -0.65) * smooth(z, 0.85, 0.585) * smooth(d, 0.248, 0.376)
    )
    fore[(z < 0.406) & (x > -0.65)] = 1
    rear[(z < 0.406) & (x < -0.65)] = 1
    # Smooth across the skin's edge graph, avoiding transfer through empty armpits.
    if obj == body:
        release = 0.95 * smooth(z, 0.334, 0.677) * smooth(z, 1.499, 1.117)
        for target in (fore, rear):
            base = target.copy()
            for _ in range(19):
                target[:] = (
                    base * (1 - release) + release * np.bincount(a, target[b]) / degree
                )
        # Keep the tiny pleat above each hip together as the leg folds back.
        crease = np.sqrt((x + 1.32) ** 2 + (d - 0.39) ** 2 + (z - 1.18) ** 2)
        rear += (0.4 - rear) * smooth(crease, 0.095, 0.034)
    W = {
        key: np.maximum(0, 1 - abs(idx - k)) * np.maximum(0, 1 - fore - rear)
        for k, (key, t) in enumerate(chain)
    }
    for side, s in [("R", -1), ("L", 1)]:
        for mask, keys, slope in [
            (fore, ["arm", "elbow", "hand"], -0.46),
            (rear, ["thigh", "shin", "foot"], 0.76),
        ]:
            # Follow the crease through the pivot. A horizontal blend reaches
            # down the swept calf and pulls it into the thigh during flexion.
            pivot, _, height = bones[keys[1] + "_" + side]
            crease = z - height + slope * (x - pivot)
            upper = smooth(crease, -0.29, 0.29)
            ankle = bones[keys[2] + "_" + side][2]
            paw = smooth(z, ankle + 0.171, ankle - 0.061)
            upper *= 1 - paw
            for key, w in zip(keys, [upper, 1 - upper - paw, paw]):
                W[key + "_" + side] = w * mask * (y * s > 0)
    assign(obj, W)


skin(body)


def blade(name, x, y, z, length, height, width, splay=0, bone=None):
    # Turn the elliptical section as it narrows, so the very tip points aft.
    profile = [
        (-0.62, -0.10, 0.92, 0),
        (-0.16, 0, 1, 0.11),
        (0.34, 0.12, 0.81, 0.31),
        (0.71, 0.40, 0.59, 0.55),
        (0.96, 0.77, 0.245, 0.79),
        (1, 1, 0.026, 0.92),
    ]
    n = 12 if width > 0.08 else 8 if width > 0.04 else 6
    sections = []
    coords = []
    for h, back, scale, bend in profile:
        p = Vector((x - length * back, y + splay * back, z + h * height))
        pts = []
        for j in range(n):
            a = tau * j / n
            flute = scale * (1 + 0.096 * cos(4 * a))
            dx = 0.615 * length * flute * cos(a)
            dy = width * flute * sin(a)
            pts.append(p + Vector((dx * (1 - bend), dy, bend * 0.65 * dx)))
            coords.append(
                (flute * sin(a) * 0.87, h * 0.89 - 0.24 + flute * cos(a) * 0.29)
            )
        sections.append((pts, 0))
    part = scales(loft(name, sections, [slate], bone), coords)
    if not bone:
        skin(part)


blade("Crest.Nasal", 1.709, 0, 1.866, 0.21, 0.22, 0.102, bone="head")
for side, s in [("R", -1), ("L", 1)]:
    for i, (x, y, z, length, height, width) in enumerate(
        [
            (1.272, 0.376, 1.91, 0.157, 0.145, 0.059),
            (1.106, 0.235, 1.99, 0.171, 0.152, 0.069),
            (0.639, 0.244, 1.991, 0.166, 0.127, 0.062),
            (0.19, 0.232, 1.923, 0.144, 0.104, 0.053),
            (-0.438, 0.205, 1.686, 0.115, 0.089, 0.041),
        ]
    ):
        blade(
            f"Temple.{i + 1}.{side}",
            x,
            s * y,
            z,
            length,
            height,
            width,
            s * 0.061,
            "head" if i < 2 else None,
        )

for i, (x, z, length, height, width) in enumerate(
    [
        (0.866, 2.096, 0.346, 0.171, 0.092),
        (0.355, 2.015, 0.315, 0.187, 0.091),
        (-0.123, 1.88, 0.29, 0.162, 0.082),
        (-0.40, 1.723, 0.181, 0.126, 0.058),
        (-0.688, 1.648, 0.168, 0.121, 0.053),
        (-0.928, 1.597, 0.159, 0.11, 0.051),
        (-1.163, 1.535, 0.171, 0.129, 0.052),
        (-1.333, 1.466, 0.131, 0.105, 0.043),
        (-1.484, 1.413, 0.13, 0.107, 0.044),
        (-1.627, 1.362, 0.123, 0.096, 0.041),
        (-1.767, 1.287, 0.112, 0.089, 0.035),
        (-1.93, 1.221, 0.117, 0.087, 0.037),
        (-2.121, 1.172, 0.114, 0.086, 0.035),
        (-2.332, 1.151, 0.113, 0.079, 0.034),
    ]
):
    blade(f"Spine.{i + 1:02}", x, 0, z, length, height, width)
for i in range(9):
    x = -2.51 - 0.134 * i
    hit, p, _, _ = body.ray_cast((x, 0, 3), (0, 0, -1))
    assert hit
    size = 1 - 0.049 * i
    blade(
        f"Spine.{15 + i}",
        x,
        0,
        p.z - 0.033 * size,
        0.103 * size,
        0.063 * size,
        0.03 * size,
    )

w = smooth(np.array([v.co.z for v in throat.data.vertices]), 1.51, 1.366)
assign(throat, {"head": 1 - w, "jaw": w})
for side, s in [("R", -1), ("L", 1)]:
    for i in range(3):
        x = 0.644 + 0.118 * i
        rows = []
        for t in np.linspace(0, 1, 9):
            z = 1.76 - 0.034 * i - 0.338 * t
            q = surface(x - 0.058 * sin(t * np.pi) + 0.039 * t, z, s)
            q.y += s * 0.002
            r = 0.0086 * (0.15 + 0.85 * sin(t * np.pi) ** 0.43)
            rows.append((ring(q, Vector((r, 0, 0)), Vector((0, 0.009 * s, 0)), 6), 0))
        skin(loft(f"Gill.{i + 1}.{side}", rows, [glow], None))

# Centerline of the seam and the half-width of the tail at that height.
tail_path = np.array(
    [
        (-3.855, 0.993, 0.037),
        (-3.784, 1.04, 0.052),
        (-3.705, 1.086, 0.069),
        (-3.61, 1.121, 0.085),
        (-3.49, 1.141, 0.098),
        (-3.365, 1.144, 0.114),
        (-3.224, 1.131, 0.137),
        (-3.095, 1.106, 0.159),
        (-3.015, 1.086, 0.174),
    ]
)


def tail_surface(x, dz):
    xs, heights, radii = tail_path.T
    radius = np.interp(x, xs, radii)
    return np.interp(x, xs, heights) + dz, radius - 0.22 * dz - 0.64 * dz**2 / radius


openings = [
    (-3.712, 0.061, 0.78),
    (-3.60, 0.066, 0.91),
    (-3.468, 0.076, 1),
    (-3.326, 0.081, 0.99),
    (-3.17, 0.088, 1.09),
]


def recess():
    # Flatten the original knobs and sink the skin between the rows of plates.
    for v in body.data.vertices:
        x, y, z = v.co
        if not -3.846 < x < -3.024:
            continue
        mid, width = tail_surface(x, 0)
        dz = z - mid
        if abs(dz) > 0.09 or abs(y) < 0.2 * width:
            continue
        _, surface_width = tail_surface(x, dz)
        ends = smooth(x, -3.833, -3.773) * smooth(x, -3.051, -3.105)
        blend = ends * smooth(abs(dz), 0.08, 0.041) * smooth(abs(y) / width, 0.2, 0.55)
        dist = min(abs(x - cx) / span for cx, span, _ in openings)
        channel = (0.023 * smooth(dist, 0.96, 0.43)) * smooth(abs(dz), 0.047, 0.024)
        v.co.y = np.sign(y) * (abs(y) + blend * (surface_width - channel - abs(y)))
    body.data.update()
    bpy.context.view_layer.update()


def vent(side, s, index, x, span, size):
    # The only luminous faces span the bottom of the slit. Both scale edges
    # curl back over this membrane. Their outer roots sink into the mantle.
    rows = []
    uv = []
    for t, gap, lift in [
        (-1.11, 0, 0),
        (-0.598, 0.03, 0.78),
        (-0.356, 0.751, 1),
        (-0.021, 1, 1),
        (0.309, 0.731, 0.95),
        (0.555, 0.04, 0.57),
        (0.986, 0, 0),
    ]:
        opening = 0.012 * size * gap * (1 + 0.08 * cos(3 * index))
        margin = 0.0011 + opening
        root = 0.061 * size * (0.30 + 0.70 * lift)
        ridge = 0.0087 * size * lift - 0.008 * (1 - lift)
        profile = [
            (root, -0.02),
            (root * 0.52, ridge * 0.91 - 0.002),
            (margin, ridge),
            (0.00075 + opening * 1.14, -0.009),
            (-0.001 - opening * 1.12, -0.009),
            (-margin, ridge * 0.73),
            (-root * 0.47, ridge * 0.775 - 0.002),
            (-root * 0.93, -0.018),
        ]
        points = []
        for j, (height, depth) in enumerate(profile):
            # Skew the two rows a little to break up the line of the seam.
            dx = (
                span * t
                + height * (0.38 + 0.22 * cos(index * 2.7) - 0.23 * t)
                - 0.003 * gap
                + 0.009 * (height / root) ** 2
            )
            h = (
                height
                + 0.003 * (1 - t * t)
                + 0.004 * t * cos(index * 2.8)
                + 0.0016 * cos(index * 2.4) * gap
            )
            z, width = tail_surface(x + dx, h)
            if j in (0, 7):
                hit, skin_point, _, _ = body.ray_cast((x + dx, s, z), (0, -s, 0))
                if hit:
                    width = min(width, abs(skin_point.y) + 0.003)
            points.append(Vector((x + dx, s * (width + depth), z)))
            uv.append(
                (
                    (274 - height * 330 + index * 1.4) / 2048,
                    1 - (1950 - 361 * (x + dx + 3.71)) / 2048,
                )
            )
        rows.append((points, 0))
    ob = loft(f"Vent.{index + 1}.{side}", rows, [slate, rim, glow], None)
    for f in ob.data.polygons:
        if len(f.vertices) != 4:
            continue
        row = min(f.vertices) // 8
        edge = {i % 8 for i in f.vertices}
        if edge == {3, 4}:
            f.material_index = 2 if 1 <= row <= 4 else 1
            f.use_smooth = False
        elif edge in ({2, 3}, {4, 5}):
            f.material_index = 1
            f.use_smooth = False
    layer = ob.data.uv_layers.new(name=body.data.uv_layers.active.name)
    for loop in ob.data.loops:
        layer.data[loop.index].uv = uv[loop.vertex_index]
    skin(ob)


recess()
for side, sign in [("R", -1), ("L", 1)]:
    for i, (x, span, size) in enumerate(openings):
        vent(side, sign, i, x, span, size)
bpy.ops.wm.save_as_mainfile(filepath=str(root / "Anatomy.blend"), compress=True)
