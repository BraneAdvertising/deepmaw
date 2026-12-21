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
        (0.45 + 0.52 * np.exp(-(((r - 0.38) * 3) ** 2)) + fibre)
        * smooth(r, 0.99, 0.55)
        * (0.86 - 0.53 * v)
    )
    pupil = smooth(abs(u) * 7.3 + abs(v * 1.45) ** 1.6, 0.86, 1.005)
    color = (brightness * pupil)[:, :, None] * np.array(
        [0.013, 0.48, 0.585]
    ) + np.array([0.002, 0.008, 0.012])
    # Reflections on the upper cornea remain legible at gameplay distance.
    wet = np.exp(-(((u + 0.17) / 0.115) ** 2) - ((v - 0.37) / 0.098) ** 2)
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
    m = material("Iris", (0.01, 0.34, 0.44), 0.18, 0.69)
    g = m.node_tree
    tex = g.nodes.new("ShaderNodeTexImage")
    tex.location = (-460, 120)
    tex.image = image
    for key in ("Base Color", "Emission Color"):
        g.links.new(tex.outputs[0], g.nodes.get("Principled BSDF").inputs[key])
    return m


iris = cornea()
black = material("Obsidian", (0.002, 0.006, 0.009), 0.16)
rim = material("Scute", (0.078, 0.106, 0.138), 0.4)
enamel = material("Enamel", (0.59, 0.52, 0.402), 0.31)
lining = material("Mucosa", (0.077, 0.022, 0.026), 0.34)
rose = material("Tongue", (0.235, 0.073, 0.076), 0.27)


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


def orbit(x, z, s, r, label, nose=False):
    point = surface(x, z, s)

    def sample(dx, dz):
        return surface(x + dx, z + dz, s)

    u = (sample(0.035, 0) - sample(-0.035, 0)).normalized()
    v = (sample(0, 0.023) - sample(0, -0.023)).normalized()
    normal = u.cross(v).normalized() * (-s)
    if not nose:
        normal = (normal * 0.68 + Vector((0.54, 0.84 * s, 0.02)) * 0.32).normalized()
    v = Vector((0.245 if not nose else -0.36, 0, 1))
    u = v.cross(normal).normalized()
    v = normal.cross(u).normalized()
    rows = []
    if nose:
        profile = [
            (0.18, 0.18, 0.024, 0),
            (0.64, 0.64, 0.11, 0),
            (0.86, 0.85, 0.22, 1),
            (1, 1, 0.11, 1),
            (1.12, 1.12, -0.52, 1),
        ]
        mats = [black, rim]
    else:
        # Pupil, luminous iris, darker outer ring, a wet lid and a closed back.
        profile = [
            (0.034, 0.27, 0.51, 0),
            (0.102, 0.523, 0.49, 0),
            (0.27, 0.516, 0.466, 1),
            (0.412, 0.574, 0.397, 1),
            (0.692, 0.673, 0.261, 2),
            (0.8, 0.747, 0.19, 0),
            (0.85, 0.81, 0.273, 3),
            (0.996, 0.976, 0.285, 3),
            (1.18, 1.19, -0.145, 3),
            (0.79, 0.81, -0.64, 0),
            (0.21, 0.21, -0.88, 0),
        ]
        mats = [black, glow, iris, rim]
    for w, h, depth, k in profile:
        rows.append(
            (
                ring(
                    point + r * normal * depth,
                    u * w * r,
                    v * h * r * 0.695,
                    12 if nose else 20,
                ),
                k,
            )
        )
    if not nose:
        # Flatten the top lid under the brow and taper the two canthi.
        for row, slot in rows:
            for q in row:
                width = abs((q - point).dot(u)) / r
                h = (q - point).dot(v)
                q -= v * (h * 0.27 * width * width + 0.006 * max(h / r, 0))
    eye = loft(label, rows, mats, "head")
    if not nose:
        uv = eye.data.uv_layers.new(name=body.data.uv_layers.active.name)
        for f in eye.data.polygons:
            if f.material_index in (1, 2) or (
                f.material_index == 0 and max(f.vertices) < 40
            ):
                f.material_index = 2
        for loop in eye.data.loops:
            q = (eye.data.vertices[loop.vertex_index].co - point) / r
            uv.data[loop.index].uv = (0.5 + q.dot(u) / 1.44, 0.5 + q.dot(v) / 0.96)
    print(label, *[round(t, 4) for t in point], flush=True)


def lips(p):
    x = p[:, 0]
    return np.interp(
        x,
        [0.96, 1.22, 1.37, 1.53, 1.76, 1.96, 2.2],
        [1.47, 1.54, 1.572, 1.537, 1.435, 1.393, 1.37],
    )


def split(obj, lower):
    mesh = obj.data
    mesh.materials.append(lining)

    # Bend the plane down at the hinge. Signed distance also protects the feet underneath.
    def offset(p):
        x, y, z = p.T
        gap = 0.008 + 0.076 * smooth(x, 1.3, 1.9)
        h = lips(p) + (-gap if lower else gap)
        return -1 + (h + 1) * smooth(x, 1.017, 1.20) * smooth(z, 0.41, 0.83)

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
    # Roll the lips inward, then line the palate and the floor of the mouth.
    for step, (scale, height) in enumerate(
        [(0.955, 0.005), (0.72, 0.035), (0.24, 0.067)]
    ):
        verts = {v for e in border for v in e.verts}
        copy = {}
        for v in verts:
            q = v.co.copy()
            q.x = 1.51 + (q.x - 1.51) * scale
            q.y *= scale
            center = 1.446 if lower else 1.566
            q.z = center + (q.z - center) * scale + (-1 if lower else 1) * height * 0.35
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


jaw = body.copy()
jaw.data = body.data.copy()
jaw.name = "Mandible"
scene.collection.objects.link(jaw)
split(jaw, True)
# Keep the skin under the hinge continuous as the mandible drops.
chin = np.array([v.co for v in jaw.data.vertices])
amount = 0.035 + 0.965 * smooth(chin[:, 0], 1.15, 1.414)
for key, weights in [("jaw", amount), ("head", 1 - amount)]:
    g = jaw.vertex_groups.new(name=key)
    for i, w in enumerate(weights):
        if w > 0:
            g.add([i], float(w), "REPLACE")

split(body, False)
bpy.context.view_layer.update()
for side, s in [("R", -1), ("L", 1)]:
    for e, (x, z, r) in enumerate(
        [(1.65, 1.652, 0.105), (1.461, 1.716, 0.092), (1.273, 1.745, 0.076)]
    ):
        orbit(x, z, s, r, f"Eye.{e + 1}.{side}")
    orbit(1.93, 1.606, s, 0.056, "Naris." + side, True)


def tooth(label, p, sign, r, h, direction, big=False):
    axis = Vector((1, 0, 0))
    width = Vector((0, 1, 0))
    rows = []
    for t, k in [(0, 0.89), (0.24, 1), (0.58, 0.64), (0.86, 0.275), (1, 0.045)]:
        q = p + Vector(
            (
                (0.038 * t - 0.023 * t * t) if big else -0.3 * h * t * t,
                sign * ((0.152 * t - 0.016) if big else 0.004 * t),
                direction * h * t,
            )
        )
        rows.append(
            (ring(q, axis * (r * k), width * (r * k * 0.83), 12 if big else 6), 0)
        )
    loft(label, rows, [enamel], "jaw" if direction == 1 else "head")


for side, s in [("R", -1), ("L", 1)]:
    tooth("Tusk." + side, Vector((1.793, 0.192 * s, 1.246)), s, 0.041, 0.227, 1, True)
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
        for j, (x, w) in enumerate(positions):
            axis = -1 if top else 1
            mid = float(lips(np.array([[x, 0, 0]]))[0])
            hit, pt, _, _ = model.ray_cast((x, s * w, mid), (0, 0, -axis))
            assert hit, (model.name, x, w)
            pt.z -= axis * 0.017
            size = 0.012 + 0.008 * smooth(x, 1.42, 1.73)
            length = min(0.079, 0.041 + 0.113 * (x - 1.43)) * (1 if top else 0.82)
            label = "Upper" if top else "Lower"
            tooth(f"{label}.{side}.{j + 1:02}", pt, s, size, length, axis)

rows = []
for x, w, z, r in [
    (1.17, 0.13, 1.44, 0.066),
    (1.29, 0.235, 1.515, 0.053),
    (1.41, 0.244, 1.514, 0.048),
    (1.56, 0.204, 1.438, 0.052),
    (1.69, 0.152, 1.387, 0.041),
    (1.756, 0.111, 1.351, 0.038),
    (1.805, 0.076, 1.339, 0.032),
    (1.832, 0.036, 1.34, 0.02),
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
        arm=(0.25, 0.583, 1.229),
        elbow=(0.133, 0.827, 0.764),
        hand=(0.698, 0.959, 0.29),
        thigh=(-1.116, 0.443, 1.116),
        shin=(-0.99, 0.602, 0.752),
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


def skin(obj):
    p = np.array([v.co for v in obj.data.vertices])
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
        edges = np.array([e.vertices[:] for e in obj.data.edges])
        a, b = np.concatenate((edges, edges[:, ::-1])).T
        degree = np.maximum(1, np.bincount(a))
        release = 0.95 * smooth(z, 0.334, 0.677) * smooth(z, 1.499, 1.117)
        for target in (fore, rear):
            base = target.copy()
            for _ in range(19):
                target[:] = (
                    base * (1 - release) + release * np.bincount(a, target[b]) / degree
                )
    W = {
        key: np.maximum(0, 1 - abs(idx - k)) * np.maximum(0, 1 - fore - rear)
        for k, (key, t) in enumerate(chain)
    }
    for side, s in [("R", -1), ("L", 1)]:
        for mask, keys, knee, ankle in [
            (fore, ["arm", "elbow", "hand"], 0.756, 0.283),
            (rear, ["thigh", "shin", "foot"], 0.744, 0.259),
        ]:
            upper = smooth(z, knee - 0.176, knee + 0.176)
            paw = smooth(z, ankle + 0.156, ankle - 0.053)
            for key, w in zip(keys, [upper, 1 - upper - paw, paw]):
                W[key + "_" + side] = w * mask * (y * s > 0)
    assign(obj, W)


skin(body)
w = smooth(np.array([v.co.z for v in throat.data.vertices]), 1.51, 1.366)
assign(throat, {"head": 1 - w, "jaw": w})
for side, s in [("R", -1), ("L", 1)]:
    for i in range(3):
        x = 0.644 + 0.118 * i
        rows = []
        for t in np.linspace(0, 1, 11):
            z = 1.76 - 0.034 * i - 0.338 * t
            q = surface(x - 0.058 * sin(t * np.pi) + 0.039 * t, z, s)
            q.y += s * 0.002
            r = 0.0086 * (0.15 + 0.85 * sin(t * np.pi) ** 0.43)
            rows.append((ring(q, Vector((r, 0, 0)), Vector((0, 0.009 * s, 0)), 6), 0))
        skin(loft(f"Gill.{i + 1}.{side}", rows, [glow], None))
    for i, x in enumerate([-3.726, -3.608, -3.477, -3.332, -3.173]):
        z = np.interp(
            x, [-3.76, -3.61, -3.46, -3.31, -3.15], [1.115, 1.154, 1.161, 1.151, 1.137]
        )
        p = surface(x, z, s)
        normal = Vector((0, s, 0))
        rows = [
            (
                ring(
                    p + normal * h,
                    Vector((0.038 * k, 0, 0)),
                    Vector((0, 0, 0.016 * k)),
                    10,
                ),
                m,
            )
            for k, h, m in [
                (0.39, 0.009, 0),
                (0.94, 0.006, 0),
                (1.32, 0.002, 1),
                (1.36, -0.014, 1),
            ]
        ]
        skin(loft(f"Pearl.{i + 1}.{side}", rows, [glow, rim], None))
bpy.ops.wm.save_as_mainfile(filepath=str(root / "Anatomy.blend"), compress=True)
