"""Grow Reef Stalker from the unrigged, UV-mapped hatchling anatomy."""

import sys
from pathlib import Path
import json
import shutil
import math
import bmesh
import bpy
import numpy as np
from mathutils import Vector
from mathutils.kdtree import KDTree

root = Path(sys.argv[-1]).resolve()
source = Path(bpy.data.filepath).resolve().parent
assert root != source and source.name == "final"
(root / "Delivery").mkdir(parents=True, exist_ok=True)
scene = bpy.context.scene
body = bpy.data.objects["Mantle"]
slate = bpy.data.materials["Slate"]
bpy.context.preferences.filepaths.save_version = 0


def points(o):
    return np.array([v.co[:] for v in o.data.vertices])


def ease(x, a, b):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def grow(p):
    # In the sculpt +X faces forward. Lengthen the ribcage between the two
    # girdles, keeping the paw pads and the hinge of the jaw in their own frames.
    x, y, z = p.T
    d = abs(y)
    back = ease(x, -0.15, -0.93)
    tail = ease(-x, 1.6, 2.42)
    face = ease(x, 0.58, 1.06) * ease(z, 0.71, 1.04)
    waist = np.exp(-(((x + 0.59) / 0.47) ** 2))
    leg = ease(d, 0.32, 0.56) * ease(z, 1.05, 0.69)
    front = ease(x, -0.85, -0.27)
    shoulder = np.exp(-(((x - 0.22) / 0.4) ** 2) - ((z - 1.4) / 0.59) ** 2)
    heel = np.where(front > 0.5, 0.81, -1.54)
    px = x + 0.123 - 0.246 * back + 0.15 * np.minimum(0, x + 1.69)
    px += 0.068 * face + 0.068 * ease(x, 1.55, 1.96)
    px -= 0.113 * leg * ease(z, 0.59, 0.24) * (x - heel)
    py = y * (1 - 0.09 * waist * (1 - leg) - 0.098 * face - 0.049 * tail)
    py -= np.sign(y) * leg * 0.06 * (d - np.where(front > 0.5, 0.94, 0.72))
    # Raised shoulders, tucked abdomen and a slight dip into the stalk.
    height = 0.146 - 0.032 * back - 0.087 * tail
    pz = z + height * ease(z, 0.29, 1.12)
    pz += 0.12 * waist * ease(z, 1.33, 0.66) * (1 - leg) * ease(z, 0.28, 0.48)
    pz += 0.045 * shoulder * ease(z, 1.52, 2.1)
    pz -= face * (0.087 + 0.082 * (z - 1.54) + 0.042 * (x - 1.12))
    return np.column_stack([px, py, pz])


def reshape(obj):
    p = points(obj)
    x, y, z = p.T
    name = obj.name
    if name.startswith(("Spine.", "Temple.", "Crest.")):
        # Grow only the exposed rows of each horn. The buried collar stays
        # seated even when the skin rolls around the shoulders.
        sections = p.reshape(6, -1, 3)
        center = sections[1].mean(axis=0)
        t = np.repeat([0.0, 0.0, 0.185, 0.54, 0.85, 1.0], len(sections[0]))
        if name.startswith("Spine."):
            i = int(name.split(".")[1]) - 1
            lift = [
                0.218,
                0.262,
                0.198,
                0.104,
                0.074,
                0.053,
                0.032,
                0.024,
                0.018,
                0.017,
            ]
            amount = lift[i] if i < len(lift) else 0.014
            x -= amount * (1.22 * t - 0.39 * t * (1 - t))
            z += amount * t**0.78
            y *= 1 + min(0.43, amount * 2.7) * np.repeat(
                [0, 0.42, 1, 1, 0.81, 0.35], len(sections[0])
            )
        elif name == "Crest.Nasal":
            z += 0.155 * t**0.65
            x += 0.061 * t - 0.207 * t**2.5
            y *= 1 + 0.39 * t
        else:
            i = int(name.split(".")[1])
            x -= (0.188 if i < 4 else 0.133) * t
            y += np.sign(center[1]) * 0.052 * t
            z += (0.067 if i < 4 else 0.098) * t**0.87
    if name.startswith("Tusk."):
        t = ease(z, z.min() + 0.021, z.max())
        # The tusks pass outside the upper lip as the lower jaw closes.
        x += 0.046 * t * t
        y += np.sign(y) * (0.052 + 0.068 * t)
        z += 0.099 * t
    if name.startswith("Gill."):
        y += 0.002 * np.sign(y)
    q = grow(p)
    if obj == body:
        # Relax the narrow crease behind each shoulder where the longer
        # forearm rolls into the ribs. Keep all other scale positions fixed.
        edges = np.array([e.vertices[:] for e in body.data.edges])
        a, b = np.concatenate((edges, edges[:, ::-1])).T
        degree = np.bincount(a)
        radius = np.sqrt((x + 0.055) ** 2 + (abs(y) - 0.585) ** 2 + (z - 1.302) ** 2)
        for _ in range(5):
            for axis in q.T:
                axis += (
                    0.53
                    * ease(radius, 0.125, 0.04)
                    * (np.bincount(a, axis[b]) / degree - axis)
                )
    obj.data.vertices.foreach_set("co", q.astype("f").ravel())
    obj.data.update()


original = points(body)
np.save(root / "basis.npy", original[:, [1, 0, 2]] * [1, -1, 1])
for obj in list(scene.objects):
    reshape(obj)
labels = json.loads((source / "landmarks.json").read_text())
for name, (y, z, x) in labels.items():
    a, b, c = grow(np.array([[x, y, z]]))[0]
    labels[name] = [b, c, a]
(root / "landmarks.json").write_text(json.dumps(labels, indent=2))

# Keep the new plates editable and skin their collars to the underlying
# surface. The tips follow the collar instead of smearing across two joints.
surface = KDTree(len(original))
for i, p in enumerate(original):
    surface.insert(p, i)
surface.balance()


def bind(ob, point, joint):
    if joint:
        weights = {joint: 1.0}
    else:
        vi = surface.find(Vector(point))[1]
        weights = {
            body.vertex_groups[g.group].name: g.weight
            for g in body.data.vertices[vi].groups
        }
    for name, w in weights.items():
        ob.vertex_groups.new(name=name).add(
            list(range(len(ob.data.vertices))), w, "REPLACE"
        )


def loft(name, rows, mat, joint, anchor):
    n = len(rows[0])
    faces = []
    for r in range(len(rows) - 1):
        for i in range(n):
            a, b = n * r + i, n * r + (i + 1) % n
            faces.append([a, b, b + n, a + n])
    faces.extend(
        [list(range(n - 1, -1, -1)), list(range(len(rows) * n - n, len(rows) * n))]
    )
    m = bpy.data.meshes.new(name)
    v = grow(np.array(rows).reshape(-1, 3))
    m.from_pydata(v, [], faces)
    m.materials.append(mat)
    bm = bmesh.new()
    bm.from_mesh(m)
    bmesh.ops.recalc_face_normals(bm, faces=list(bm.faces))
    bm.to_mesh(m)
    bm.free()
    m.polygons.foreach_set("use_smooth", np.ones(len(m.polygons), bool))
    uv = m.uv_layers.new(name=body.data.uv_layers.active.name)
    for loop in m.loops:
        r, i = divmod(loop.vertex_index, n)
        t = r / (len(rows) - 1)
        uv.data[loop.index].uv = (
            0.504 + 0.028 * math.cos(i * math.tau / n),
            0.47 + 0.069 * t + 0.009 * math.sin(i * math.tau / n),
        )
    ob = bpy.data.objects.new(name, m)
    scene.collection.objects.link(ob)
    bind(ob, anchor, joint)
    return ob


def plate(name, anchor, vector, width, depth, joint=None):
    # Fluted lance sections with an arched leading edge and a swept point.
    rootp = Vector(anchor)
    direction = Vector(vector)
    normal = Vector((0, 1, 0))
    edge = direction.cross(normal).normalized()
    side = direction.normalized().cross(edge).normalized()
    rows = []
    for t, r in [
        (-0.23, 0.63),
        (-0.02, 1),
        (0.20, 0.96),
        (0.46, 0.73),
        (0.70, 0.46),
        (0.9, 0.19),
        (1, 0.018),
    ]:
        center = rootp + direction * t + edge * (width * 0.69 * t * (1 - t))
        row = []
        for i in range(12):
            a = i * math.tau / 12
            f = r * (1 + 0.115 * math.cos(4 * a))
            row.append(
                tuple(
                    center
                    + edge * (f * width * math.cos(a))
                    + side * (f * depth * math.sin(a))
                )
            )
        rows.append(row)
    loft(name, rows, slate, joint, anchor)


for side, sign in [("R", -1), ("L", 1)]:
    plate(
        "Brow." + side,
        (1.33, sign * 0.467, 1.834),
        (-0.475, sign * 0.188, 0.11),
        0.076,
        0.074,
        "head",
    )
    plate(
        "Brow.Ridge." + side,
        (1.28, sign * 0.437, 1.895),
        (-0.308, sign * 0.155, 0.139),
        0.059,
        0.065,
        "head",
    )
    for i in range(3):
        plate(
            f"Cheek.{i}.{side}",
            (1.38 + i * 0.035, sign * (0.526 - i * 0.046), 1.435 - i * 0.048),
            (-0.319 + i * 0.028, sign * 0.131, 0.043 - i * 0.017),
            0.052,
            0.049,
            "jaw",
        )
    plate(
        "Guard." + side,
        (0.181, sign * 0.893, 0.673),
        (-0.332, sign * 0.121, 0.322),
        0.119,
        0.077,
        "elbow_" + side,
    )
    plate(
        "Guard.Low." + side,
        (0.342, sign * 0.924, 0.512),
        (-0.232, sign * 0.092, 0.215),
        0.092,
        0.071,
        "elbow_" + side,
    )
    for i, (x, d, h) in enumerate(
        [(0.41, 0.32, 1.84), (-0.074, 0.32, 1.764), (-0.438, 0.274, 1.615)]
    ):
        plate(
            f"MantlePlate.{i}.{side}",
            (x, sign * d, h),
            (-0.407 + 0.056 * i, sign * 0.126, 0.199 - 0.023 * i),
            0.114 - 0.012 * i,
            0.078,
        )


# Renew the packed maps in the new folder. A vertex mask baked in the
# original UV layout darkens the dorsal surface and breaks up the flanks.
def pigment():
    x, y, z = original.T
    d = abs(y)
    dorsal = ease(z - 0.19 * np.clip(x, -2, 1), 0.78, 1.77)
    band = np.cos(11 * x + 4 * z + 1.24 * np.sin(7 * z) + 0.88 * np.cos(12 * d))
    stripes = ease(band, 0.12, 0.96) * ease(z, 0.56, 1.32) * ease(x, 0.74, 0.11)
    color = np.ones((len(x), 3))
    color -= dorsal[:, None] * np.array([0.66, 0.52, 0.385])
    color -= stripes[:, None] * np.array([0.19, 0.21, 0.21])
    color -= (
        ease(z, 0.85, 0.47)[:, None]
        * ease(d, 0.38, 0.78)[:, None]
        * np.array([0.19, 0.145, 0.12])
    )
    color += ease(z, 0.28, 0.11)[:, None] * np.array([0.14, 0.085, 0.03])
    mask = body.data.color_attributes.new("Dorsal", "FLOAT_COLOR", "POINT")
    mask.data.foreach_set(
        "color", np.column_stack((color, np.ones(len(color)))).astype("f").ravel()
    )
    scene.render.engine = "CYCLES"
    scene.cycles.samples = 1
    scene.cycles.device = "CPU"
    tex = bpy.data.images.new("Tint", 2048, 2048, float_buffer=True)
    tex.generated_color = (0.58, 0.7, 0.79, 1)
    material = bpy.data.materials.new("Growth")
    material.use_nodes = True
    graph = material.node_tree
    color = graph.nodes.new("ShaderNodeVertexColor")
    color.layer_name = "Dorsal"
    emit = graph.nodes.new("ShaderNodeEmission")
    graph.links.new(color.outputs[0], emit.inputs[0])
    graph.links.new(emit.outputs[0], graph.nodes.get("Material Output").inputs[0])
    active = graph.nodes.new("ShaderNodeTexImage")
    active.image = tex
    graph.nodes.active = active
    saved = list(body.data.materials)
    for i in range(len(saved)):
        body.data.materials[i] = material
    bpy.ops.object.select_all(action="DESELECT")
    bpy.context.view_layer.objects.active = body
    body.select_set(True)
    bpy.ops.object.bake(
        type="EMIT", margin=9, use_selected_to_active=False, use_clear=False
    )
    for i, m in enumerate(saved):
        body.data.materials[i] = m
    body.data.color_attributes.remove(mask)
    albedo = bpy.data.images["Albedo"]
    rgba = np.empty((2048 * 2048, 4), "f")
    amount = np.empty_like(rgba)
    albedo.pixels.foreach_get(rgba.ravel())
    tex.pixels.foreach_get(amount.ravel())
    rgba[:, :3] *= np.clip(amount[:, :3], 0.12, 1.15) ** 1.35
    albedo.pixels.foreach_set(rgba.ravel())
    albedo.filepath_raw = str(root / "Albedo.png")
    albedo.file_format = "PNG"
    albedo.save()
    albedo.pack()
    bpy.data.materials.remove(material)
    bpy.data.images.remove(tex)


pigment()
for name in ["Normal", "Iris"]:
    path = root / (name + ".png")
    shutil.copyfile(source / path.name, path)
    bpy.data.images[name].filepath = str(path)
for name in ["Normal", "Iris", "Albedo"]:
    shutil.copyfile(root / (name + ".png"), root / "Delivery" / (name + ".png"))
scene["stage"] = "Juvenile"
scene["species"] = "Abyssal"
bpy.ops.wm.save_as_mainfile(filepath=str(root / "Anatomy.blend"), compress=True)
