"""Render the original portraits and the animated sculpt on the same set, without saving the scenes."""

import argparse
import json
from pathlib import Path
import sys

import bpy
import numpy as np
from mathutils import Vector

ART = Path("art")
RIG = ART / "Abyssal-study/local/motion/Abyssal.blend"
# Orthographic eye direction, focus, width in scene units, output dimensions.
VIEWS = {
    "standing": ((0.52, -1, 0.105), (0, 0, 4.14), 21.95, (1800, 972)),
    "face": ((0.46, -1, 0.045), (9.12, 0, 5.2), 6.48, (1500, 1200)),
    "profile": ((0, -1, 0.026), (0, 0, 4.20), 23.2, (1800, 864)),
    "front": ((1, 0, 0.076), (0, 0, 3.78), 11.6, (1440, 1296)),
    "haunch": ((-0.19, -1, 0.085), (0.57, 0, 2.8), 8.32, (1500, 1240)),
    "roar": ((0.44, -1, 0.04), (0.34, 0, 4.32), 20.8, (1800, 1008)),
}
# All shots use five softboxes. No internal point sources.
LIGHTS = [
    ("Key", (4, -9, 13), (2, 0, 3.5), 8, 2530, (1, 0.89, 0.77)),
    ("Edge", (-4, 5, 10), (0, 0, 4), 6, 4320, (0.33, 0.73, 1)),
    ("Rim", (10, 5, 10), (7, 0, 5), 5, 3050, (1, 0.67, 0.45)),
    ("Fill", (11, -11, 4), (5, 0, 3.8), 7, 1490, (0.67, 0.82, 1)),
    ("Tail", (-7, -7, 6), (-4, 0, 3.6), 6, 1160, (0.58, 0.75, 1)),
]


def mesh_points(objects):
    deps = bpy.context.evaluated_depsgraph_get()
    out = []
    faces = 0
    farthest = (-np.inf, None)
    for obj in objects:
        part = obj.evaluated_get(deps)
        m = np.array(part.matrix_world)
        data = part.data
        p = np.empty(len(data.vertices) * 3, "f")
        data.vertices.foreach_get("co", p)
        world = p.reshape(-1, 3) @ m[:3, :3].T + m[:3, 3]
        out.append(world)
        farthest = max(farthest, (float(world[:, 0].max()), obj.name))
        faces += len(data.polygons)
    points = np.vstack(out)
    assert np.isfinite(points).all()
    return points, faces, farthest[1]


def aim(obj, loc, target):
    obj.location = loc
    obj.rotation_euler = (Vector(target) - obj.location).to_track_quat("-Z", "Y").to_euler()


def prepare(path, frame, clay, samples):
    bpy.ops.wm.open_mainfile(filepath=str(path.resolve()), load_ui=False, use_scripts=False)
    scene = bpy.context.scene
    scene.frame_set(frame)
    scene.view_layers[0].material_override = None
    for obj in scene.objects:
        if obj.type == "LIGHT":
            obj.hide_render = True
    meshes = [o for o in scene.objects if o.type == "MESH" and o.name != "Stage" and not o.hide_render]
    q, faces, leading = mesh_points(meshes)
    feet = q[q[:, 2] < 0.30]
    info = dict(
        source=str(path),
        frame=frame,
        objects=len(meshes),
        faces=faces,
        vertices=len(q),
        span=np.ptp(q, axis=0).tolist(),
        foot_width=float(np.ptp(feet[:, 1])),
        leading_mesh=leading,
        forward_from_hinge=float(q[:, 0].max() - scene.objects["Jaw pivot"].matrix_world.translation.x),
        leading_point=q[q[:, 0].argmax()].tolist(),
    )
    if clay:
        gray = bpy.data.materials.new("Neutral porcelain")
        gray.use_nodes = True
        shader = gray.node_tree.nodes["Principled BSDF"]
        occlusion = gray.node_tree.nodes.new("ShaderNodeAmbientOcclusion")
        occlusion.inputs["Distance"].default_value = 0.83
        occlusion.inputs["Color"].default_value = (0.25, 0.25, 0.25, 1)
        gray.node_tree.links.new(occlusion.outputs["Color"], shader.inputs["Base Color"])
        shader.inputs["Roughness"].default_value = 0.68
        for o in meshes:
            if not o.material_slots:
                o.data.materials.append(gray)
            for slot in o.material_slots:
                slot.link = "OBJECT"
                slot.material = gray
        assert all(slot.material == gray for o in meshes for slot in o.material_slots)
    floor = scene.objects["Stage"]
    floor.location.z = 0
    mat = bpy.data.materials.new("Slate set")
    mat.use_nodes = True
    p = mat.node_tree.nodes["Principled BSDF"]
    p.inputs["Base Color"].default_value = (0.035, 0.046, 0.061, 1)
    p.inputs["Roughness"].default_value = 0.71
    p.inputs["Emission Color"].default_value = (0.015, 0.022, 0.03, 1.0)
    p.inputs["Emission Strength"].default_value = 0.38
    floor.data.materials.clear()
    floor.data.materials.append(mat)
    world = scene.world = bpy.data.worlds.new("Studio background")
    world.use_nodes = True
    sky = world.node_tree.nodes["Background"]
    sky.inputs[0].default_value = (0.015, 0.022, 0.03, 1.0)
    sky.inputs[1].default_value = 0.47
    for label, pos, target, size, energy, color in LIGHTS:
        data = bpy.data.lights.new(label, "AREA")
        data.shape = "DISK"
        data.size = size
        data.energy = energy * (0.44 if clay and label in ("Tail", "Fill") else 1.0)
        data.color = (1, 1, 1) if clay else color
        source = bpy.data.objects.new(label, data)
        scene.collection.objects.link(source)
        aim(source, pos, target)
    cam = bpy.data.objects.new("Comparison", bpy.data.cameras.new("Orthographic"))
    scene.collection.objects.link(cam)
    cam.data.type = "ORTHO"
    scene.camera = cam
    r = scene.render
    r.engine = "BLENDER_EEVEE_NEXT"
    r.use_persistent_data = True
    r.use_compositing = False
    r.use_sequencer = False
    r.use_border = False
    r.film_transparent = False
    r.image_settings.file_format = "PNG"
    r.image_settings.color_mode = "RGB"
    r.image_settings.color_depth = "8"
    r.image_settings.compression = 15
    r.pixel_aspect_x = r.pixel_aspect_y = 1
    r.resolution_percentage = 100
    scene.eevee.taa_render_samples = samples
    scene.eevee.shadow_pool_size = "1024"
    scene.eevee.shadow_ray_count = 3
    scene.eevee.shadow_step_count = 8
    scene.view_settings.view_transform = "AgX"
    scene.view_settings.look = "AgX - Medium High Contrast"
    scene.view_settings.exposure = -0.46 if clay else 0.27
    return scene, cam, q, info


def render(args):
    args.output = args.output.resolve()
    args.output.mkdir(parents=True, exist_ok=False)
    records = {}
    for material in ("color", "clay"):
        for pose, views in [("stand", [v for v in VIEWS if v != "roar"]), ("roar", ["roar"])]:
            old = ART / ("Abyssal.blend" if pose == "stand" else "Abyssal-Roar.blend")
            for version, src, frame in [
                ("original", old, 1),
                ("rig", RIG, 1 if pose == "stand" else 128),
            ]:
                scene, cam, q, info = prepare(src, frame, material == "clay", args.samples)
                for view in views:
                    direction, target, width, size = VIEWS[view]
                    aim(cam, Vector(target) + Vector(direction).normalized() * 42, target)
                    cam.data.ortho_scale = width
                    scene.render.resolution_x, scene.render.resolution_y = [
                        int(n * args.percent / 100) for n in size
                    ]
                    bpy.context.view_layer.update()
                    m = np.array(cam.matrix_world.inverted())
                    plane = q @ m[:2, :3].T + m[:2, 3]
                    extent = width * np.array([1.0, size[1] / size[0]])
                    edge = float((np.abs(plane) / extent).max())
                    label = f"{view}-{material}-{version}"
                    setup = dict(
                        camera=np.array(cam.matrix_world).tolist(),
                        width=width,
                        size=[scene.render.resolution_x, scene.render.resolution_y],
                        lights=sorted(
                            (
                                o.location[:],
                                o.rotation_euler[:],
                                o.data.size,
                                o.data.energy,
                                o.data.color[:],
                            )
                            for o in scene.objects
                            if o.type == "LIGHT" and not o.hide_render
                        ),
                        exposure=scene.view_settings.exposure,
                    )
                    print(label, info, "coverage", 2 * edge, flush=True)
                    assert len(setup["lights"]) == 5
                    if version == "rig":
                        key = f"{view}-{material}-original"
                        assert setup == records[key]["setup"], label
                    if view not in ("face", "haunch"):
                        assert edge < 0.493, (view, edge)
                    records[label] = dict(**info, setup=setup, coverage=2 * edge)
                    scene.render.filepath = str(args.output / (label + ".png"))
                    bpy.ops.render.render(write_still=True)
    with (args.output / "measurements.json").open("x") as f:
        json.dump(records, f, indent=2)
    print("PASS", len(records) // 2, "matched pairs", flush=True)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("output", type=Path)
    parser.add_argument("--percent", type=int, default=100)
    parser.add_argument("--samples", type=int, default=36)
    render(parser.parse_args(sys.argv[sys.argv.index("--") + 1 :]))
