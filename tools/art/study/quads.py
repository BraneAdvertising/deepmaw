"""Explore quad topology and a selected-to-active tangent normal bake on a disposable copy."""
import argparse
import json
from pathlib import Path
import sys

import bpy
import bmesh
from mathutils import Matrix
import numpy as np

parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument("source", type=Path)
parser.add_argument("output", type=Path)
parser.add_argument("--faces", type=int, default=18000)
parser.add_argument("--size", type=int, default=2048)
parser.add_argument("--voxel", type=int, help="Rebuild the working shell at this many cells along its length")
parser.add_argument("--sharp", action="store_true", help="Preserve more of the silhouette on bony plates")
parser.add_argument("--tight", action="store_true", help="Widen UV gutters and halve the projection distances")
args = parser.parse_args(sys.argv[sys.argv.index("--") + 1:])
out = args.output.resolve()
out.mkdir(exist_ok=False, parents=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
scene.render.engine = "CYCLES"
scene.cycles.device = "CPU"
scene.cycles.samples = 2
scene.render.threads_mode = "FIXED"
scene.render.threads = 5
bpy.ops.import_scene.gltf(filepath=str(args.source.resolve()))
meshes = [o for o in scene.objects if o.type == "MESH"]
assert len(meshes) == 1
high = meshes[0]
high.name = "Source"
high.data.polygons.foreach_set("use_smooth", np.ones(len(high.data.polygons), dtype=bool))
low = high.copy()
low.data = high.data.copy()
low.name = "Abyssal · quad test"
scene.collection.objects.link(low)
bpy.ops.object.select_all(action="DESELECT")
low.select_set(True)
bpy.context.view_layer.objects.active = low
original = len(high.data.polygons)
if args.voxel:
    for grid in [args.voxel, round(.85*args.voxel), round(.70*args.voxel), round(.55*args.voxel)]:
        if grid != args.voxel:
            tmp = low.data
            low.data = high.data.copy()
            bpy.data.meshes.remove(tmp)
        low.data.remesh_voxel_size = max(high.dimensions) / grid
        low.data.remesh_voxel_adaptivity = 0
        assert "FINISHED" in bpy.ops.object.voxel_remesh()
        bm = bmesh.new()
        bm.from_mesh(low.data)
        short = sum(max(map(abs, e.verts[0].co-e.verts[1].co)) <= 1e-4 for e in bm.edges)
        bmesh.ops.dissolve_degenerate(bm, edges=list(bm.edges), dist=max(high.dimensions)*2e-6)
        bmesh.ops.recalc_face_normals(bm, faces=list(bm.faces))
        bad = sum(not v.is_manifold for v in bm.verts)
        seams = sum(not e.is_contiguous for e in bm.edges)
        print("Grid", grid, "bad vertices", bad, "inconsistent edges", seams, "short edges", short, flush=True)
        bm.to_mesh(low.data)
        bm.free()
        if not bad and not seams:
            args.voxel = grid
            break
elif original > 180000:
    decimate = low.modifiers.new(name="Working reduction", type="DECIMATE")
    decimate.ratio = 180000/original
    bpy.ops.object.modifier_apply(modifier=decimate.name)
print("Working faces", len(low.data.polygons), flush=True)
# The Blender 4.5 operator treats endpoints within 1e-4 object units as coincident.
# Give the temporary working mesh room for short edges, then restore original units before baking.
factor = 128 / max(high.dimensions)
low.data.transform(Matrix.Scale(factor, 4))
result = bpy.ops.object.quadriflow_remesh(use_mesh_symmetry=False, use_preserve_sharp=args.sharp,
                                        use_preserve_boundary=False, smooth_normals=True,
                                        mode="FACES", target_faces=args.faces, seed=2026)
if "FINISHED" not in result:
    raise RuntimeError(str(result))
low.data.transform(Matrix.Scale(1/factor, 4))
bm = bmesh.new()
bm.from_mesh(low.data)
stats = dict(source=str(args.source), source_triangles=original, requested=args.faces, voxel=args.voxel,
             sharp=args.sharp, tight=args.tight,
             polygons=len(bm.faces), quads=sum(len(f.verts) == 4 for f in bm.faces),
             poles=sum(len(v.link_edges) != 4 for v in bm.verts),
             nonmanifold=sum(not e.is_manifold for e in bm.edges), seed=2026)
bm.free()
if stats["quads"] < .95*stats["polygons"]:
    raise RuntimeError("Remesher did not produce quads")
print("Quad pass", stats, flush=True)
low.data.materials.clear()
mat = bpy.data.materials.new("Clay with projected normals")
mat.use_nodes = True
low.data.materials.append(mat)
bpy.ops.object.mode_set(mode="EDIT")
bpy.ops.mesh.select_all(action="SELECT")
bpy.ops.uv.smart_project(angle_limit=1.1, island_margin=.004 if args.tight else .002,
                         area_weight=.25, scale_to_bounds=True)
bpy.ops.object.mode_set(mode="OBJECT")
assert low.data.uv_layers.active
bpy.ops.wm.save_as_mainfile(filepath=str(out/"before-bake.blend"), copy=True, compress=True)
nodes = mat.node_tree.nodes
links = mat.node_tree.links
image = bpy.data.images.new("Baked relief", width=args.size, height=args.size, alpha=False)
image.colorspace_settings.name = "Non-Color"
tex = nodes.new("ShaderNodeTexImage")
tex.image = image
tex.location = (-620, 60)
nodes.active = tex
high.select_set(True)
length = max(high.dimensions)
result = bpy.ops.object.bake(type="NORMAL", normal_space="TANGENT", use_selected_to_active=True,
                             margin=6, cage_extrusion=(.003 if args.tight else .006)*length,
                             max_ray_distance=(.009 if args.tight else .018)*length,
                             use_clear=True)
assert "FINISHED" in result
image.filepath_raw = str(out/"normal.png")
image.file_format = "PNG"
image.save()
image.pack()
normal = nodes.new("ShaderNodeNormalMap")
normal.location = (-300, 60)
shader = nodes.get("Principled BSDF")
shader.inputs["Roughness"].default_value = .65
links.new(tex.outputs["Color"], normal.inputs["Color"])
links.new(normal.outputs["Normal"], shader.inputs["Normal"])
stats.update(normal_size=args.size, uv_sets=len(low.data.uv_layers), bake=list(result))
(out/"run.json").write_text(json.dumps(stats, indent=2))
high.select_set(False)
bpy.data.objects.remove(high, do_unlink=True)
bpy.data.orphans_purge(do_recursive=True)
bpy.ops.wm.save_as_mainfile(filepath=str(out/"quads.blend"), copy=True, compress=True)
bpy.ops.export_scene.gltf(filepath=str(out/"model.glb"), export_format="GLB",
                         export_tangents=True, export_animations=False)
print("Baked quad copy", stats, flush=True)
