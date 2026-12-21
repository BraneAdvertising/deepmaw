"""Symmetric quad remesh of the proxy. Keep the high source out of this operation."""

import bpy
import bmesh
import numpy as np
from pathlib import Path
import sys
from mathutils import Matrix

folder = Path(sys.argv[-1]).resolve()
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=str(folder / "proxy.glb"))
(low,) = bpy.context.scene.objects
low.name = "Mantle"
bpy.context.view_layer.objects.active = low
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
mesh = low.data
mesh.remesh_voxel_size = 6 / 365
bpy.ops.object.voxel_remesh()
mesh = low.data
# Resolve tiny voxel fragments and winding before the absolute edge length test.
bm = bmesh.new()
bm.from_mesh(mesh)
bmesh.ops.dissolve_degenerate(bm, edges=list(bm.edges), dist=0.00007)
bmesh.ops.recalc_face_normals(bm, faces=list(bm.faces))
print(
    "Proxy",
    len(bm.faces),
    "bad edges",
    sum(not e.is_contiguous for e in bm.edges),
    flush=True,
)
bm.to_mesh(mesh)
bm.free()
mesh.use_mirror_x = False
mesh.use_mirror_y = True
mesh.use_mirror_z = False
mesh.transform(Matrix.Scale(32, 4))
assert "FINISHED" in bpy.ops.object.quadriflow_remesh(
    use_mesh_symmetry=False,
    use_preserve_sharp=False,
    use_preserve_boundary=False,
    smooth_normals=True,
    mode="FACES",
    target_faces=19800,
    seed=2026,
)
mesh = low.data
mesh.transform(Matrix.Scale(1 / 32, 4))
# Bisect the finished quad shell. Solving on a half alone can leave a ragged border.
mirror = low.modifiers.new("Welded symmetry", "MIRROR")
mirror.use_axis = (False, True, False)
mirror.use_bisect_axis = (False, True, False)
mirror.merge_threshold = 0.0012
bpy.ops.object.modifier_apply(modifier=mirror.name)
mesh = low.data
bm = bmesh.new()
bm.from_mesh(mesh)
bmesh.ops.dissolve_degenerate(bm, edges=list(bm.edges), dist=0.00005)
bmesh.ops.recalc_face_normals(bm, faces=list(bm.faces))
# Keep the main skin island. Tiny disconnected scraps should not take space in the atlas.
main = set()
todo = [min(bm.verts, key=lambda v: v.co.x)]
while todo:
    v = todo.pop()
    if v in main:
        continue
    main.add(v)
    todo.extend(e.other_vert(v) for e in v.link_edges)
print(
    "Quad flow", len(bm.faces), "vertices", len(bm.verts), "main", len(main), flush=True
)
assert len(main) > 0.95 * len(bm.verts)
bmesh.ops.delete(bm, geom=[v for v in bm.verts if v not in main], context="VERTS")
print("Bad edges", sum(not e.is_contiguous for e in bm.edges))
assert all(e.is_contiguous for e in bm.edges)
for front in (True, False):
    feet = [v for v in bm.verts if (v.co.x > -0.65) == front and v.co.z < 0.32]
    dz = min(v.co.z for v in feet)
    for v in feet:
        v.co.z = max(0, v.co.z - dz * min(1, (0.32 - v.co.z) / 0.18))
bm.to_mesh(mesh)
bm.free()
# Project reconstruction dents out to the original relief before unwrapping and baking.
# Keep the intentional oral fill, which is the one surface absent from the sculpt.
bpy.ops.import_scene.gltf(filepath=str(folder / "high.glb"))
(high,) = [o for o in bpy.context.scene.objects if o != low]
bpy.context.view_layer.update()
moves = []
for v in mesh.vertices:
    x, y, z = v.co
    if 1.13 < x and 0.9 < z < 1.64 or z < 0.05:
        continue
    hit, point, normal, index = high.closest_point_on_mesh(v.co)
    if hit:
        distance = (point - v.co).length
        if distance > 0.024:
            moves.append((distance, tuple(v.co)))
        if abs(x + 0.37) < 0.18 and abs(z - 1.5) < 0.17 and abs(y) > 0.27:
            ok, pos, _, _ = high.ray_cast((x, np.sign(y) * 2, z), (0, -np.sign(y), 0))
            if ok:
                v.co = pos
        elif distance > 0.009:
            v.co = v.co.lerp(point, min(0.86, (distance - 0.009) * 46))
print("Projection", len(moves), sorted(moves, reverse=True)[:4])
bpy.data.objects.remove(high, do_unlink=True)
bpy.data.orphans_purge(do_recursive=True)
bpy.context.view_layer.objects.active = low
low.select_set(True)
mesh.update()

mesh.polygons.foreach_set("use_smooth", np.ones(len(mesh.polygons), bool))
bpy.ops.object.mode_set(mode="EDIT")
bpy.ops.mesh.select_all(action="SELECT")
bpy.ops.uv.smart_project(
    angle_limit=1.16, island_margin=0.005, area_weight=0.35, scale_to_bounds=True
)
bpy.ops.object.mode_set(mode="OBJECT")
bpy.context.preferences.filepaths.save_version = 0
bpy.ops.wm.save_as_mainfile(filepath=str(folder / "Quads.blend"), compress=True)
