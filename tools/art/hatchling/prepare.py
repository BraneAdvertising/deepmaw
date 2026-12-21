"""Correct the stance, align the muzzle and build a closed proxy for retopology."""

import bpy
import numpy as np
from pathlib import Path
import sys


def smooth(x, a, b):
    u = np.clip((x - a) / (b - a), 0, 1)
    return u * u * (3 - 2 * u)


src, out = [Path(arg).resolve() for arg in sys.argv[sys.argv.index("--") + 1 :]]
out.mkdir(exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=str(src))
(body,) = bpy.context.scene.objects
bpy.context.view_layer.objects.active = body
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
mesh = body.data
p = np.empty((len(mesh.vertices), 3), "f")
mesh.vertices.foreach_get("co", p.ravel())
p = p[:, [1, 0, 2]].copy()
p[:, 0] *= -1
p = (p - [p[:, 0].max(), 0, p[:, 2].min()]) * 6 / np.ptp(p[:, 0]) + [2, 0, 0]
x, y, z = p.T
# Center the trunk on the sagittal plane and align the two paw pads to the ground.
y -= 0.5 * (y.min() + y.max())
for front in (False, True):
    for side in (-1, 1):
        foot = (x > -0.65 if front else x < -0.65) & (side * y > 0.36) & (z < 0.4)
        floor = np.percentile(z[foot], 0.5)
        z[foot] -= floor * smooth(z[foot], 0.4, 0.19)
        print("Paw offset", front, side, floor)
# Lift the belly slightly, flatten the last few millimetres of the sole, keep the tail low.
z[:] = np.maximum(z, 0) * 1.036 + 0.057 * smooth(z, 0, 0.73) * smooth(x, -2.5, -1.1)
z += 0.07 * smooth(x, 0.42, 1.75) * smooth(z, 0.62, 1.08)
# A compact, blunt snout and a little more volume between the temples.
y *= 1 + 0.075 * smooth(x, 0.75, 1.55) * smooth(z, 0.6, 1.1)
mesh.vertices.foreach_set("co", p.astype("f").ravel())
mesh.update()
mirror = body.modifiers.new("Bilateral anatomy", "MIRROR")
mirror.use_axis = (False, True, False)
mirror.use_bisect_axis = (False, True, False)
mirror.use_bisect_flip_axis = (False, True, False)
mirror.merge_threshold = 0.0001
bpy.ops.object.modifier_apply(modifier=mirror.name)
body.name = "Sculpt"
# Check winding independently for each imported surface before projecting colors or slopes.
mesh = body.data
centers = np.empty((len(mesh.polygons), 3), "f")
normals = np.empty_like(centers)
mesh.polygons.foreach_get("center", centers.ravel())
mesh.polygons.foreach_get("normal", normals.ravel())
areas = np.empty(len(centers), "f")
mesh.polygons.foreach_get("area", areas)
volume = np.sum((centers * normals).sum(axis=1) * areas) / 3
print("Signed volume", volume, flush=True)
if volume < 0:
    mesh.flip_normals()
    mesh.update()


# Blender's re-import restores the same +X facing scene.
def export(file):
    bpy.ops.export_scene.gltf(
        filepath=str(out / file),
        export_format="GLB",
        export_normals=False,
        export_animations=False,
    )


export("high.glb")
# The generated tusks bridge the lips. Fill the oral cavity only on a working copy.
# A continuous shell keeps remeshing away from the teeth. Cut both lips after baking.
verts = []
faces = []
for i, (a, b, h, r) in enumerate(
    [
        (1.12, 0.07, 1.56, 0.04),
        (1.3, 0.44, 1.56, 0.13),
        (1.45, 0.435, 1.54, 0.15),
        (1.6, 0.37, 1.49, 0.15),
        (1.72, 0.306, 1.44, 0.154),
        (1.82, 0.253, 1.417, 0.154),
        (1.895, 0.172, 1.398, 0.116),
        (1.94, 0.115, 1.408, 0.08),
        (1.966, 0.025, 1.412, 0.024),
    ]
):
    for j in range(32):
        a1 = np.pi * j / 16
        verts.append((a, b * np.cos(a1), h + r * np.sin(a1)))
        u = 32 * i + j
        v = 32 * i + (j + 1) % 32
        if i:
            faces.append((u - 32, v - 32, v, u))
faces += [tuple(reversed(range(32))), tuple(range(len(verts) - 32, len(verts)))]
plug = bpy.data.meshes.new("Temporary mouth fill")
plug.from_pydata(verts, [], faces)
obj = bpy.data.objects.new("Proxy", plug)
bpy.context.scene.collection.objects.link(obj)
bpy.ops.object.select_all(action="SELECT")
bpy.ops.object.join()
mesh = body.data
mesh.remesh_voxel_size = 6 / 450
mesh.remesh_voxel_adaptivity = 0
bpy.ops.object.voxel_remesh()
export("proxy.glb")
