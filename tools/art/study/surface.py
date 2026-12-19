"""Recover local sculpt relief on the UV mesh while preserving the study's proportions."""

import argparse
from pathlib import Path
import sys

import bpy
import bmesh
from mathutils.bvhtree import BVHTree
from mathutils import Matrix, Vector
import numpy as np


ROOT = Path("art/Abyssal-study/local/results")


def smooth(x, lo, hi):
    t = np.clip((x - lo) / (hi - lo), 0, 1)
    return t * t * (3 - 2 * t)


def read(data, prop="co"):
    values = np.empty(3 * len(data), "f")
    data.foreach_get(prop, values)
    return values.reshape(-1, 3)


def apply(o, pos):
    o.matrix_world = Matrix.Identity(4)
    o.data.vertices.foreach_set("co", np.ascontiguousarray(pos, "f").ravel())
    o.data.update()


def world(o):
    m = np.array(o.matrix_world)
    return read(o.data.vertices) @ m[:3, :3].T + m[:3, 3]


def field(mesh, name, v):
    att = mesh.attributes.new(name, "FLOAT" if v.ndim == 1 else "FLOAT_VECTOR", "POINT")
    att.data.foreach_set("value" if v.ndim == 1 else "vector", np.ascontiguousarray(v, "f").ravel())


def settle(body):
    # Relax only local folds found by surface intersection tests. The cut,
    # paws and untouched scales elsewhere keep their original connectivity.
    bm = bmesh.new()
    bm.from_mesh(body.data)
    bm.faces.ensure_lookup_table()
    active = set()
    for k in range(62):
        tree = BVHTree.FromBMesh(bm)
        bad = [
            (bm.faces[a], bm.faces[b])
            for a, b in tree.overlap(tree)
            if a < b and not set(bm.faces[a].verts).intersection(bm.faces[b].verts)
        ]
        if not bad:
            break
        vs = set(v for pair in bad for f in pair for v in f.verts)
        for _ in range(1 + (k > 7) + (k > 16) + (k > 28)):
            vs.update(e.other_vert(v) for v in list(vs) for e in v.link_edges)
        active.update(vs)
        bmesh.ops.smooth_vert(
            bm, verts=list(vs), factor=0.59, use_axis_x=True, use_axis_y=True, use_axis_z=True
        )
    print("RELAXED", len(active), "vertices in", k, "passes", flush=True)
    bm.normal_update()
    bm.to_mesh(body.data)
    body.data.update()
    bm.free()


def intersections(body):
    tree = BVHTree.FromObject(body, bpy.context.evaluated_depsgraph_get())
    faces = body.data.polygons
    return [
        (a, b)
        for a, b in tree.overlap(tree)
        if a < b and set(faces[a].vertices).isdisjoint(faces[b].vertices)
    ]


def smooth_patch(body, v, weights, step):
    ids = np.flatnonzero(weights > 0)
    edges = np.empty(len(body.data.edges) * 2, np.int32)
    body.data.edges.foreach_get("vertices", edges)
    a, b = edges.reshape(-1, 2).T
    left, right = weights[a] > 0, weights[b] > 0
    i = np.searchsorted(ids, np.r_[a[left], b[right]])
    j = np.r_[b[left], a[right]]
    amt = weights[ids, None] * 0.61
    deg = np.bincount(i)[:, None]
    for _ in range(3 * step):
        avg = np.column_stack([np.bincount(i, channel[j]) for channel in v.T]) / deg
        v[ids] += amt * (avg - v[ids])


def limit_folds(body, posed, offset, lo, hi, mean):
    """Attenuate displacement only around self-intersections under tight ridges."""
    weight = np.ones(len(posed), "f")
    pins = np.r_[posed.argmin(axis=0), posed.argmax(axis=0)]
    for step in range(20):
        final = np.clip(posed + offset * weight[:, None], lo, hi)
        apply(body, final)
        bad = intersections(body)
        print(
            "INTERSECTIONS", step, len(bad), "damped vertices", int((weight < 0.99).sum()), flush=True
        )
        if not bad:
            return final, weight
        faces = body.data.polygons
        hit = np.zeros_like(weight)
        for i, j in bad:
            hit[list(faces[i].vertices)] = 1.0
            hit[list(faces[j].vertices)] = 1.0
        if step > 1:
            # Remove residual creases on the limit surface of twisted cage quads.
            patch = hit
            for _ in range(min(6, step)):
                patch = np.maximum(patch, np.minimum(1.0, mean(patch) * 2.35))
            patch[pins] = 0
            smooth_patch(body, posed, patch, step)
        for _ in range(1 + min(step, 2)):
            hit = np.maximum(hit, np.minimum(1.0, mean(hit) * 3.5))
        weight *= 1.0 - hit * (0.84 if step == 0 else 1.0)
    raise ValueError("Unresolved folds on the subdivided mesh")


def scale_edges(mesh, mean, levels):
    """Extract only short-range differences along the painted scale pattern."""
    atlas = next(
        n.image
        for n in mesh.materials[0].node_tree.nodes
        if n.type == "TEX_IMAGE" and n.image.name.split(".")[0] == "base"
    )
    w, h = atlas.size
    pixels = np.empty(len(atlas.pixels), "f")
    atlas.pixels.foreach_get(pixels)
    light = (pixels.reshape(-1, 4)[:, 1] + 0.007) ** 0.45
    uv = np.empty(len(mesh.loops) * 2, "f")
    mesh.uv_layers.active.data.foreach_get("uv", uv)
    uv = uv.reshape(-1, 2)
    idx = np.empty(len(uv), np.int32)
    mesh.loops.foreach_get("vertex_index", idx)
    texel = np.clip((uv[:, 1] * h).astype(int), 0, h - 1) * w + np.clip(
        (uv[:, 0] * w).astype(int), 0, w - 1
    )
    v = (np.bincount(idx, light[texel]) / np.bincount(idx)).astype("f")
    v = 0.35 * v + 0.65 * mean(v)
    avg = v.copy()
    for _ in range(4 ** (levels - 1)):
        avg = mean(avg)
    return np.clip((v - avg) * 0.186, -0.014, 0.009)


def detail(body, rest, transform, levels, cut=False, source=ROOT / "sculpt1536/studio.blend"):
    """Project at rest before bending the relief with the posed surface."""
    bpy.ops.object.select_all(action="DESELECT")
    bpy.context.view_layer.objects.active = body
    body.select_set(True)
    field(body.data, "Rest", rest)
    if cut:
        boundary = np.zeros(len(rest), "f")
        for face in body.data.polygons:
            if face.material_index:
                boundary[list(face.vertices)] = 1.0
        field(body.data, "Lip", boundary)
    original = world(body)
    mod = body.modifiers.new("Surface sampling", "SUBSURF")
    mod.levels = mod.render_levels = levels
    mod.uv_smooth = "NONE"
    mod.subdivision_type = "SIMPLE"
    bpy.ops.object.modifier_apply(modifier=mod.name)
    m = body.data
    posed = read(m.vertices)
    xyz = read(m.attributes["Rest"].data, "vector")
    apply(body, xyz)
    n = read(m.vertices, "normal")
    with bpy.data.libraries.load(str(source.resolve()), link=False) as (src, dst):
        dst.meshes = ["geometry_0"]
    hi = bpy.data.objects.new("Projection target", dst.meshes[0])
    bpy.context.scene.collection.objects.link(hi)
    hi.matrix_world = transform
    bpy.context.view_layer.update()
    print("SOURCE", len(hi.data.polygons), "DENSE", len(m.polygons), flush=True)
    shrink = body.modifiers.new("Recover scales", "SHRINKWRAP")
    shrink.target = hi
    shrink.wrap_method = "NEAREST_SURFACEPOINT"
    bpy.ops.object.modifier_apply(modifier=shrink.name)
    bpy.data.objects.remove(hi, do_unlink=True)
    m = body.data
    snapped = read(m.vertices)
    delta = snapped - xyz
    amount = np.sum(n * delta, axis=1)
    dist = np.linalg.norm(delta, axis=1)
    x, y, z = xyz.T
    # Leave the silhouette extremities, ground contacts and eye seats intact.
    gate = (1.0 - smooth(dist, 0.071, 0.154)) * smooth(z, 0.105, 0.4)
    gate *= 1.0 - smooth(x, 9.35, 9.66) * smooth(z, 5.16, 5.36) * smooth(z, 5.89, 5.65)
    if cut:
        vals = np.empty(len(x), "f")
        m.attributes["Lip"].data.foreach_get("value", vals)
        gate *= 1.0 - smooth(vals, 0.0, 0.7)
        m.attributes.remove(m.attributes["Lip"])
    lo, hi = original.min(0), original.max(0)
    gate *= smooth(np.minimum(posed - lo, hi - posed).min(1), 0.0, 0.12)
    # Restrict projection to the normal component to avoid sliding UVs across scales.
    edges = np.empty(2 * len(m.edges), np.int32)
    m.edges.foreach_get("vertices", edges)
    i, j = edges.reshape(-1, 2).T
    deg = np.bincount(i, minlength=len(x)) + np.bincount(j, minlength=len(x))

    def mean(a):
        return ((np.bincount(i, a[j], len(x)) + np.bincount(j, a[i], len(x))) / deg).astype("f")

    d = np.clip(amount, -0.077, 0.077) * gate
    d = 0.76 * d + 0.24 * mean(d)
    if levels >= 2:
        d += gate * scale_edges(m, mean, levels)
    apply(body, posed)
    norm = read(m.vertices, "normal")
    for _ in range(2):
        norm = 0.28 * norm + 0.72 * np.column_stack([mean(v) for v in norm.T])
    average = np.column_stack([mean(c) for c in posed.T])
    # Round only faceting from the low cage at macro scale.
    correction = 0.44 * (average - posed)
    for _ in range(2):
        correction += 0.44 * (
            np.column_stack([mean(v) for v in (posed + correction).T]) - posed - correction
        )
    offset = (d[:, None] * norm + correction) * gate[:, None]
    final, strength = limit_folds(body, posed, offset, lo, hi, mean)
    d *= strength
    print(
        "TRANSFER percentiles",
        np.percentile(dist, [25, 50, 90, 99]),
        "height",
        np.percentile(d, [0.1, 50, 99.9]),
        flush=True,
    )
    print("EXTENTS", np.ptp(original, axis=0), np.ptp(final, axis=0), flush=True)
    assert np.allclose(np.ptp(original, axis=0), np.ptp(final, axis=0), atol=0.0003)
    m.polygons.foreach_set("use_smooth", np.ones(len(m.polygons), bool))
    # Local darkening at recessed scale edges, no baked lighting.
    contrast = d.copy()
    for _ in range(12):
        contrast = mean(contrast)
    field(m, "Recess", np.clip(0.81 + 15 * (d - contrast), 0.23, 1.07))
    # Tint the existing keratin tips in bind space. Do not extend the digits.
    f = np.interp(
        abs(y),
        [0.75, 1.17, 1.5, 1.71, 2.18, 2.52, 2.76, 3.07, 3.42, 3.72, 3.96],
        [7.05, 7.04, 7.21, 7.66, 7.81, 7.87, 7.75, 7.81, 7.65, 7.22, 7.14],
    )
    h = np.interp(
        abs(y),
        [0.92, 1.26, 1.56, 1.88, 2.18, 2.46, 2.87, 3.28, 3.6],
        [0.075, 0.17, 0.32, 0.45, 0.36, 0.31, 0.23, -0.09, -0.32],
    )
    tip = smooth(x, np.where(x > 3, f, h) - 0.048, np.where(x > 3, f, h) + 0.07) * smooth(z, 0.66, 0.43)
    field(m, "Keratin", tip)
    return m


def material(o):
    nt = o.active_material.node_tree
    bsdf = nt.nodes.get("Principled BSDF")
    bsdf.inputs["Emission Strength"].default_value = 3.4

    def node(kind, x, y):
        value = nt.nodes.new("ShaderNode" + kind)
        value.location = (x, y)
        return value

    def adjust(slot, mode, a, b, y):
        n = node("Math", -350, y)
        n.operation = mode
        inp = bsdf.inputs[slot]
        nt.links.new(inp.links[0].from_socket, n.inputs[0])
        n.inputs[1].default_value = a
        n.inputs[2].default_value = b
        nt.links.new(n.outputs[0], inp)

    # Preserve the painted pattern while bringing its response toward that of
    # the mineral surfaces in the mouth and claws.
    adjust("Metallic", "MULTIPLY_ADD", 0.55, 0.28, 960)
    adjust("Roughness", "MULTIPLY_ADD", 0.44, 0.188, 720)
    coords = node("Attribute", -1800, 1170)
    coords.attribute_name = "Rest"

    def noise(scale, y):
        n = node("TexNoise", -1520, y)
        n.inputs["Scale"].default_value = scale
        n.inputs["Detail"].default_value = 4.0
        n.inputs["Roughness"].default_value = 0.63
        n.inputs["Distortion"].default_value = 0.37
        nt.links.new(coords.outputs["Vector"], n.inputs[0])
        return n

    coarse, fine = noise(3.8, 1510), noise(32, 1040)
    warp = node("VectorMath", -1240, 1150)
    warp.operation = "MULTIPLY_ADD"
    warp.inputs[1].default_value = (0.131,) * 3
    nt.links.new(coarse.outputs["Color"], warp.inputs[0])
    nt.links.new(coords.outputs["Vector"], warp.inputs[2])
    vein = node("TexVoronoi", -985, 1270)
    vein.feature = "DISTANCE_TO_EDGE"
    vein.inputs["Scale"].default_value = 5.3
    nt.links.new(warp.outputs[0], vein.inputs["Vector"])
    ledge = node("ValToRGB", -735, 1250)
    ledge.color_ramp.elements[1].position = 0.046
    nt.links.new(vein.outputs["Distance"], ledge.inputs[0])
    normal = bsdf.inputs["Normal"]
    for j, (texture, dist, strength) in enumerate(
        [(fine, 0.029, 0.51), (coarse, 0.068, 0.46), (ledge, 0.015, 0.51)]
    ):
        bump = node("Bump", -970 + j * 220, 750)
        bump.inputs["Distance"].default_value = dist
        bump.inputs["Strength"].default_value = strength
        nt.links.new(texture.outputs[0], bump.inputs["Height"])
        nt.links.new(normal.links[0].from_socket, bump.inputs["Normal"])
        nt.links.new(bump.outputs["Normal"], normal)

    base = bsdf.inputs["Base Color"]
    ramp = node("ValToRGB", -1050, 1650)
    ramp.color_ramp.elements[0].position = 0.21
    ramp.color_ramp.elements[0].color = (0.011, 0.016, 0.022, 1)
    ramp.color_ramp.elements[1].position = 0.79
    ramp.color_ramp.elements[1].color = (0.178, 0.168, 0.151, 1)
    nt.links.new(coarse.outputs[0], ramp.inputs["Fac"])
    tint = node("MixRGB", -385, 1450)
    tint.inputs[0].default_value = 0.25
    nt.links.new(base.links[0].from_socket, tint.inputs[1])
    nt.links.new(ramp.outputs[0], tint.inputs[2])
    edge = node("Attribute", -1100, 1990)
    edge.attribute_name = "Recess"
    groove = node("MixRGB", -385, 1770)
    groove.blend_type = "MULTIPLY"
    groove.inputs[0].default_value = 0.76
    nt.links.new(tint.outputs[0], groove.inputs[1])
    nt.links.new(edge.outputs["Fac"], groove.inputs[2])
    horn = node("Attribute", -635, 2090)
    horn.attribute_name = "Keratin"
    tip = node("MixRGB", -160, 1670)
    tip.inputs[2].default_value = (0.165, 0.135, 0.108, 1)
    nt.links.new(horn.outputs["Fac"], tip.inputs[0])
    nt.links.new(groove.outputs[0], tip.inputs[1])
    nt.links.new(tip.outputs[0], base)
    nt.nodes.get("Normal Map").inputs["Strength"].default_value = 0.38
    emission = bsdf.inputs["Emission Color"]
    gamma = node("Gamma", -315, -420)
    gamma.inputs[1].default_value = 1.65
    nt.links.new(emission.links[0].from_socket, gamma.inputs[0])
    nt.links.new(gamma.outputs[0], emission)
    iris = bpy.data.materials["Blue iris"].node_tree.nodes.get("Principled BSDF")
    iris.inputs["Emission Strength"].default_value = 10.0


def channel(body, course):
    """Cut the bite behind the upper and lower lips. Keep the nose bridge closed."""
    m = body.data
    p = read(m.vertices)
    x, y, z = p.T
    ids = np.flatnonzero((x > 9.12) & (z > 4.62) & (z < 5.55))
    u, v, h = p[ids].T
    angle = np.arctan2(abs(v), u - 8.89)
    norm = np.column_stack([np.cos(angle), np.sin(angle) * np.sign(v)])
    distance = np.hypot(u - 8.89, v)
    arc = course[::-1] - [8.89, 0]
    radius = np.interp(angle, np.arctan2(arc[:, 1], arc[:, 0]), np.linalg.norm(arc, axis=1))
    r = radius * np.cos(angle) + 8.89
    t = smooth(r, 9.3, 10.56)
    dz = h - (5.18 - 0.17 * (r - 9.2))
    dr = distance - radius
    gap = np.where(dz > 0, 0.065 + 0.02 * t, 0.071 + 0.026 * t)
    along = smooth(angle, 0.073, 0.139) * smooth(angle, 1.309, 1.203)
    inside = smooth(dr, -0.48, -0.15)
    lip = 1.0 - smooth(np.abs(dz) / gap, 0.42, 1.19)
    width = lip * along * inside
    relief = np.maximum(0.0, 0.146 + 0.74 * dr - 0.19 * dz)
    p[ids, :2] -= norm * (width * relief)[:, None]
    shade = m.attributes["Recess"]
    c = np.empty(len(p), "f")
    shade.data.foreach_get("value", c)
    c[ids] *= 1.0 - 0.965 * smooth(width, 0.09, 0.68)
    shade.data.foreach_set("value", c)
    apply(body, p)
    for step in range(5):
        bad = intersections(body)
        if not bad:
            break
        hit = np.zeros(len(p), "f")
        for a, b in bad:
            for face in [m.polygons[a], m.polygons[b]]:
                hit[list(face.vertices)] = 1.0
        smooth_patch(body, p, hit, 1 + step)
        apply(body, p)
    assert not bad
    print("BITE", np.count_nonzero(width), "vertices in the lip channel", flush=True)


def dentition(body):
    """Small interlocking crowns seated on the existing closed tooth line."""
    mat = bpy.data.materials.new("Smoky ivory")
    mat.use_nodes = True
    nt = mat.node_tree
    p = nt.nodes.get("Principled BSDF")
    p.inputs["Metallic"].default_value = 0.35
    p.inputs["Roughness"].default_value = 0.425
    color = nt.nodes.new("ShaderNodeAttribute")
    color.attribute_name = "Enamel"
    color.location = (-560, 390)
    nt.links.new(color.outputs["Color"], p.inputs[0])
    n = nt.nodes.new("ShaderNodeTexNoise")
    n.inputs["Scale"].default_value = 42.0
    n.inputs["Detail"].default_value = 3.0
    n.location = (-720, -50)
    coord = nt.nodes.new("ShaderNodeTexCoord")
    coord.location = (-1000, 80)
    nt.links.new(coord.outputs["Object"], n.inputs[0])
    bump = nt.nodes.new("ShaderNodeBump")
    bump.inputs["Strength"].default_value = 0.42
    bump.inputs["Distance"].default_value = 0.015
    bump.location = (-410, -140)
    nt.links.new(n.outputs["Fac"], bump.inputs["Height"])
    nt.links.new(bump.outputs["Normal"], p.inputs["Normal"])
    course = np.array(
        [
            [9.27, 1.338],
            [9.45, 1.243],
            [9.62, 1.174],
            [9.80, 1.047],
            [10.01, 0.855],
            [10.19, 0.66],
            [10.34, 0.527],
            [10.45, 0.36],
            [10.57, 0.175],
        ]
    )
    channel(body, course)
    lengths = np.r_[0.0, np.cumsum(np.linalg.norm(np.diff(course, axis=0), axis=1))]
    for side, sgn in [("R", -1), ("L", 1)]:
        for lower in (False, True):
            vertices, faces, colors = [], [], []
            track = np.linspace(0.176, lengths[-1] - 0.096, 11)
            track += np.array(
                [-0.023, -0.02, -0.035, -0.055, -0.04, -0.03, -0.03, -0.029, -0.026, -0.01, 0]
            )
            if lower:
                track = (track[1:] + track[:-1]) / 2
            for j, station in enumerate(track):

                def along(t):
                    return np.array([np.interp(t, lengths, a) for a in course.T])

                x, y = along(station)
                norm = Vector((x - 8.89, sgn * y, 0)).normalized()
                forward = Vector((abs(norm.y), -sgn * norm.x, 0))
                center = Vector((x, sgn * y, 5.18 - 0.17 * (x - 9.2)))
                t = station / lengths[-1]
                sign = 1 if lower else -1
                radius = ((0.049 + 0.017 * t) * (1 + 0.088 * np.cos(j * 2.55))) * (
                    0.77 if lower else 1.0
                )
                tall = (0.222 + 0.078 * t) * (0.78 if lower else 1.0) * (1 + 0.061 * np.cos(j * 2.22))
                top = (0.148 if lower else 0.155) * (0.96 + 0.27 * t)
                rings = 15
                segments = 22
                start = len(vertices)
                for i, f in enumerate(np.linspace(0.0, 1.0, rings)):
                    arc = radius * (0.024 + np.sin(np.pi * f**0.59) ** 0.90 * (1.18 - 0.65 * f))
                    z = sign * (tall * f - top)
                    depth = 0.123 if lower else 0.076
                    depth += 0.011 * (1.0 - f) ** 2 + 0.009 * f**3
                    if not lower:
                        depth += (0.045 + 0.055 * (1.0 - smooth(t, 0.10, 0.36))) * smooth(
                            z, 0.018, 0.111
                        )
                        depth += 0.026 * (1.0 - smooth(t, 0.09, 0.24))
                    pos = center + Vector((0, 0, z)) + norm * (0.22 * t * z - depth)
                    pos -= forward * (0.025 * f**2)
                    brightness = (
                        (0.16 + 0.84 * smooth(f, 0.26, 0.87))
                        * (0.88 if lower else 1)
                        * (0.96 + 0.1 * np.cos(j * 1.73))
                    )
                    for a in range(segments):
                        u = a * np.pi * 2 / segments
                        vertices.append(
                            pos
                            + forward * float(arc * np.cos(u))
                            + norm * float(arc * np.sin(u) * 0.82)
                        )
                        colors.append(np.array([0.301, 0.251, 0.192]) * brightness)
                        if i:
                            b = start + i * segments
                            h = (a + 1) % segments
                            faces.append((b - segments + a, b - segments + h, b + h, b + a))
                faces.append(tuple(start + i for i in reversed(range(segments))))
                faces.append(tuple(start + (rings - 1) * segments + i for i in range(segments)))
            name = ("Dentary" if lower else "Maxillary") + "." + side
            mesh = bpy.data.meshes.new(name)
            mesh.from_pydata(vertices, [], faces)
            if sgn * sign < 0:
                mesh.flip_normals()
            mesh.materials.append(mat)
            mesh.polygons.foreach_set("use_smooth", np.ones(len(faces), bool))
            rgb = mesh.color_attributes.new(name="Enamel", type="FLOAT_COLOR", domain="POINT")
            rgb.data.foreach_set(
                "color", np.column_stack((colors, np.ones(len(colors)))).astype("f").ravel()
            )
            obj = bpy.data.objects.new(name, mesh)
            bpy.context.scene.collection.objects.link(obj)
            obj.parent = body


def portrait(sc):
    """Restore the original stage and save a close camera alongside the unaltered view."""
    with bpy.data.libraries.load(str(Path("art/Abyssal.blend").resolve()), link=False) as (src, dst):
        dst.objects = ["Stage"]
    stage = dst.objects[0]
    # The four soles of the source differ by 0.0254 scene units.
    stage.location.z += 0.026
    sc.collection.objects.link(stage)
    sc.render.film_transparent = False
    sc.use_nodes = True
    nt = sc.node_tree
    if not any(n.type == "GLARE" for n in nt.nodes):
        bloom = nt.nodes.new("CompositorNodeGlare")
        bloom.glare_type = "FOG_GLOW"
        bloom.quality = "HIGH"
        bloom.location = (0, 300)
        for name, value in [("Strength", 0.47), ("Threshold", 1.3), ("Size", 0.5)]:
            if bloom.inputs.get(name) is not None:
                bloom.inputs[name].default_value = value
        nt.links.new(next(n for n in nt.nodes if n.type == "R_LAYERS").outputs[0], bloom.inputs[0])
        nt.links.new(bloom.outputs[0], next(n for n in nt.nodes if n.type == "COMPOSITE").inputs[0])
    sc.view_settings.exposure = 0.36
    eye = sc.camera.copy()
    eye.name = "05  /  Eyes and enamel"
    eye.data = sc.camera.data.copy()
    sc.collection.objects.link(eye)
    target = Vector((8.18, 0.0, 5.19 if sc.objects.get("Abyssal • chin") else 5.62))
    eye.location = target + 42 * Vector((0.41, -1, 0.055)).normalized()
    eye.rotation_euler = (target - eye.location).to_track_quat("-Z", "Y").to_euler()
    eye.data.ortho_scale = 7.0
    return stage, eye


def output(sc, args, out):
    reference = sc.camera
    master = reference.copy()
    master.name = "06  /  Studio portrait"
    master.data = reference.data.copy()
    master.data.ortho_scale = 21.65
    master.location.z -= 0.68
    sc.collection.objects.link(master)
    sc.camera = master
    stage, eye = portrait(sc)
    edge = sc.objects["Steel edge"].data
    edge_power = edge.energy
    edge_color = tuple(edge.color)
    edge.energy = 5240
    edge.color = (0.31, 0.73, 1.0)
    rim = sc.objects["Rim"].data
    rim_power = rim.energy
    rim.energy = 2740
    bpy.data.orphans_purge(do_recursive=True)
    bpy.context.view_layer.update()
    sc.render.threads_mode = "FIXED"
    sc.render.threads = 8
    sc.render.filepath = "//renders/Study.png"
    sc.render.resolution_percentage = 100
    sc.render.resolution_x = args.width
    sc.render.resolution_y = round(args.width * 0.535)
    sc.cycles.samples = args.samples
    sc.cycles.use_denoising = True
    for area in bpy.context.screen.areas:
        if area.type == "VIEW_3D":
            sp = area.spaces.active
            sp.region_3d.view_perspective = "CAMERA"
            sp.region_3d.view_camera_zoom = 9
            sp.overlay.show_overlays = False
            sp.shading.color_type = "TEXTURE"
    if args.save:
        bpy.ops.wm.save_as_mainfile(filepath=str(out / "Study.blend"), copy=True, compress=True)
    for view in args.views:
        clear = view == "transparent"
        sc.render.film_transparent = clear
        stage.hide_render = clear
        sc.render.use_compositing = not clear
        sc.camera = reference if clear else eye if view == "face" else master
        edge.energy = edge_power if clear else 5240
        edge.color = edge_color if clear else (0.31, 0.73, 1.0)
        rim.energy = rim_power if clear else 2740
        sc.view_settings.exposure = 0.12 if clear else 0.36
        width = min(args.width, 2160) if view == "face" else args.width
        sc.render.resolution_x = width
        sc.render.resolution_y = round(
            width * {"Study": 0.535, "face": 0.71, "transparent": 0.57}[view]
        )
        sc.render.filepath = str(out / (view + ".png"))
        bpy.ops.render.render(write_still=True, scene=sc.name)


def run(args):
    out = args.output.resolve()
    out.mkdir(parents=True, exist_ok=False)
    bpy.ops.wm.open_mainfile(
        filepath=str((ROOT / "presentation/studio.blend").resolve()), load_ui=False, use_scripts=False
    )
    sc = bpy.context.scene
    sc.name = "ABYSSAL  /  Detailed study"
    body = max((o for o in sc.objects if o.type == "MESH"), key=lambda o: len(o.data.vertices))
    eyes = {o: o.matrix_world.copy() for o in body.children if o.name.startswith("Eye.")}
    assert len(eyes) == 6
    before = body.matrix_world.copy()
    rest = world(body)
    apply(body, rest)
    settle(body)
    assert np.allclose(np.ptp(rest, axis=0), np.ptp(world(body), axis=0), atol=0.0003)
    detail(body, world(body), before, args.levels)
    for eye, matrix in eyes.items():
        eye.matrix_parent_inverse = Matrix.Identity(4)
        eye.matrix_world = matrix
    bpy.context.view_layer.update()
    assert all(
        (eye.matrix_world.translation - matrix.translation).length < 0.00001
        for eye, matrix in eyes.items()
    )
    material(body)
    dentition(body)
    body.name = "Abyssal • Detailed study"
    output(sc, args, out)


if __name__ == "__main__":
    cli = argparse.ArgumentParser(description=__doc__)
    cli.add_argument("output", type=Path)
    cli.add_argument("--levels", type=int, default=3, choices=[1, 2, 3])
    cli.add_argument("--samples", type=int, default=40)
    cli.add_argument("--width", type=int, default=3200)
    cli.add_argument(
        "--views",
        nargs="+",
        default=["Study", "face", "transparent"],
        choices=["Study", "face", "transparent"],
    )
    cli.add_argument("--save", action="store_true")
    run(cli.parse_args(sys.argv[sys.argv.index("--") + 1 :]))
