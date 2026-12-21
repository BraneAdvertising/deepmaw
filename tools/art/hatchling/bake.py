"""Project relief and blue-grey pigmentation from the high sculpt to the continuous quad shell."""

from pathlib import Path
import sys
import bpy
import numpy as np

out = Path(sys.argv[-1]).resolve()
scene = bpy.context.scene
scene.render.engine = "CYCLES"
scene.cycles.samples = 2
scene.cycles.device = "CPU"
low = bpy.data.objects["Mantle"]
bpy.ops.import_scene.gltf(filepath=str(out / "high.glb"))
(high,) = [o for o in scene.objects if o != low]
mesh = high.data
mesh.polygons.foreach_set("use_smooth", np.ones(len(mesh.polygons), bool))
n = len(mesh.vertices)
co = np.empty((n, 3), "f")
normals = np.empty_like(co)
mesh.vertices.foreach_get("co", co.ravel())
mesh.vertices.foreach_get("normal", normals.ravel())
x, y, z = co.T
d = abs(y)
# Signed curvature at two scales. Preserve dark grooves where the plates overlap.
edges = np.empty((len(mesh.edges), 2), np.int32)
mesh.edges.foreach_get("vertices", edges.ravel())
i, j = edges.T
degree = np.maximum(1, np.bincount(edges.ravel(), minlength=n))


def blur(value):
    return (
        np.bincount(i, value[j], minlength=n) + np.bincount(j, value[i], minlength=n)
    ) / degree


def smooth(v, a, b):
    u = np.clip((v - a) / (b - a), 0, 1)
    return u * u * (3 - 2 * u)


curvature = np.zeros(n)
for a, b in zip(co.T, normals.T):
    curvature += b * (a - blur(a))
curvature = np.clip(curvature * 460, -0.86, 0.45)
wide = curvature
for _ in range(5):
    wide = blur(wide)
veins = (
    np.sin(8 * x + 13 * z + np.sin(d * 21))
    + np.sin(14 * d + 9 * z - 3 * x)
    + np.sin(23 * x - 9 * z)
)
freckle = np.cos(65 * x - 79 * d + np.cos(z * 105)) * np.sin(89 * z + 54 * x)
belly = (
    smooth(-normals[:, 2] + veins * 0.085, 0.12, 0.85)
    * smooth(d, 0.58, 0.19)
    * smooth(z, 1.47, 0.9)
)
ridge = smooth(z - 0.23 * x, 1.72, 2.12)
armor = smooth(z, 1.76, 1.99) * smooth(x, 0.58, 1.13)
nail = smooth(0.26 - z, 0.02, 0.14) * smooth(
    abs(normals[:, 0]) + 0.42 * abs(normals[:, 1]), 0.3, 0.82
)
nail *= np.maximum(
    smooth(x, 0.91, 1.18), smooth(x, -1.66, -1.34) * smooth(x, -0.8, -1.14)
)
color = np.empty((n, 3), "f")
color[:] = [0.065, 0.086, 0.107]
for a, tint in [
    (belly, [0.218, 0.205, 0.189]),
    (0.6 * ridge, [0.113, 0.121, 0.14]),
    (armor, [0.107, 0.098, 0.104]),
    (nail, [0.42, 0.352, 0.292]),
]:
    color += (tint - color) * a[:, None]
pigment = (1 + 0.068 * veins + 0.065 * freckle) * np.clip(
    1 + 0.95 * curvature + 1.48 * wide, 0.18, 1.68
)


# Give smooth or occluded parts of the reconstruction finer pebbled scales.
# A staggered cellular field in object space is continuous across UV seams.
def scutes():
    u = (x + 0.019 * np.sin(21 * z + 6 * d)) / 0.061
    v = (d + 0.009 * np.sin(18 * x + 11 * z)) / 0.052
    w = (z + 0.013 * np.sin(12 * x + 9 * d)) / 0.046
    i, j, k = [np.rint(a).astype("i") for a in (u, v, w)]
    first = np.full(n, 10.0, "f")
    second = first.copy()
    tone = np.zeros(n, "f")
    jitter = np.random.default_rng(39).uniform(-0.24, 0.24, (4096, 4)).astype("f")
    for dz in (-1, 0, 1):
        for dy in (-1, 0, 1):
            for dx in (-1, 0, 1):
                idx = ((i + dx) * 731 + (j + dy) * 1747 + (k + dz) * 3119) % 4096
                a, b, c, t = jitter[idx].T
                r = (
                    (i + dx - u + a + 0.23 * ((k + dz) % 2)) ** 2
                    + (j + dy - v + b) ** 2
                    + (k + dz - w + c) ** 2
                )
                second = np.minimum(second, np.maximum(first, r))
                tone = np.where(r < first, t, tone)
                first = np.minimum(first, r)
    gap = second - first
    plate = 1 - np.exp(-gap * 10)
    strength = 0.91 - 0.5 * smooth(x, 0.8, 1.4) - 0.36 * smooth(z, 0.75, 0.37)
    strength *= 1 - 0.8 * nail
    pigment[:] *= 1 + strength * (0.45 * tone + 0.42 * (plate - 0.78) - 0.13 * first)
    displacement = strength * (plate - 0.6 - 0.35 * first) * 0.0056
    mesh.vertices.foreach_set(
        "co", (co + normals * displacement[:, None]).astype("f").ravel()
    )
    mesh.update()


scutes()

color *= pigment[:, None]
attr = mesh.color_attributes.new("Pigment", "FLOAT_COLOR", "POINT")
attr.data.foreach_set("color", np.column_stack((color, np.ones(n, "f"))).ravel())
source = bpy.data.materials.new("Source")
source.use_nodes = True
mesh.materials.clear()
mesh.materials.append(source)
g = source.node_tree
emit = g.nodes.new("ShaderNodeEmission")
attribute = g.nodes.new("ShaderNodeVertexColor")
attribute.layer_name = "Pigment"
g.links.new(attribute.outputs[0], emit.inputs[0])
g.links.new(emit.outputs[0], g.nodes.get("Material Output").inputs[0])

mat = bpy.data.materials.new("Slate")
mat.use_nodes = True
low.data.materials.clear()
low.data.materials.append(mat)
graph = mat.node_tree
shader = graph.nodes.get("Principled BSDF")
shader.inputs["Roughness"].default_value = 0.47
bpy.ops.object.select_all(action="SELECT")
bpy.context.view_layer.objects.active = low


def bake(name, typ, dist, y):
    target = bpy.data.images.new(name, 2048, 2048, alpha=False)
    if typ == "NORMAL":
        target.colorspace_settings.name = "Non-Color"
        target.generated_color = (0.5, 0.5, 1, 1)
    else:
        target.generated_color = (0.074, 0.095, 0.12, 1)
    node = graph.nodes.new("ShaderNodeTexImage")
    node.image = target
    node.location = (-680, y)
    graph.nodes.active = node
    assert "FINISHED" in bpy.ops.object.bake(
        type=typ,
        normal_space="TANGENT",
        use_selected_to_active=True,
        margin=6,
        cage_extrusion=dist,
        max_ray_distance=dist * 3.6,
        use_clear=False,
    )
    target.filepath_raw = str(out / (name + ".png"))
    target.file_format = "PNG"
    target.save()
    target.pack()
    return node.outputs[0]


normal = bake("Normal", "NORMAL", 0.021, -90)
albedo = bake("Albedo", "EMIT", 0.048, 330)
nmap = graph.nodes.new("ShaderNodeNormalMap")
nmap.location = (-340, -70)
nmap.inputs["Strength"].default_value = 0.82
graph.links.new(normal, nmap.inputs["Color"])
graph.links.new(nmap.outputs[0], shader.inputs["Normal"])
graph.links.new(albedo, shader.inputs["Base Color"])
bpy.data.objects.remove(high, do_unlink=True)
bpy.data.orphans_purge(do_recursive=True)
bpy.context.preferences.filepaths.save_version = 0
bpy.ops.wm.save_as_mainfile(filepath=str(out / "Skin.blend"), compress=True)
print("BAKED", n, len(low.data.polygons))
