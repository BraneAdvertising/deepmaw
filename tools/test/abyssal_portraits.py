"""Reopen the Blender studies and check saved meshes, placement and matched renders."""

import argparse
import json
from pathlib import Path
import sys

import bmesh
import bpy
from mathutils.bvhtree import BVHTree
import numpy as np

sys.dont_write_bytecode = True
sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "art/study"))
import surface  # noqa: E402


def open_scene(path):
    bpy.ops.wm.open_mainfile(filepath=str(path.resolve()), load_ui=False, use_scripts=False)
    sc = bpy.context.scene
    body = max((o for o in sc.objects if o.type == "MESH"), key=lambda o: len(o.data.vertices))
    eyes = sorted((o for o in sc.objects if o.name.startswith("Eye.")), key=lambda o: o.name)
    assert len(eyes) == 6
    return sc, body, np.vstack([surface.world(o) for o in eyes])


def reference(out, width, samples):
    """Match the clear render's camera, lighting, exposure, resolution and samples."""
    dest = out / "before.png"
    if dest.exists():
        raise FileExistsError(dest)
    sc, _, _ = open_scene(surface.ROOT / "presentation/studio.blend")
    sc.render.resolution_percentage = 100
    sc.render.resolution_x = width
    sc.render.resolution_y = round(0.57 * width)
    sc.render.film_transparent = True
    sc.render.use_compositing = False
    sc.view_settings.exposure = 0.12
    sc.render.threads_mode = "FIXED"
    sc.render.threads = 6
    sc.cycles.samples = samples
    sc.cycles.use_denoising = True
    sc.render.filepath = str(dest.resolve())
    bpy.ops.render.render(write_still=True, scene=sc.name)


def mask(path):
    src = bpy.data.images.load(str(path.resolve()), check_existing=False)
    values = np.empty(len(src.pixels), "f")
    src.pixels.foreach_get(values)
    w, h = src.size
    bpy.data.images.remove(src)
    return values[3::4].reshape(h, w) >= 0.5


def continuous(o):
    m = o.data
    edges = np.empty(len(m.loops), np.int32)
    m.loops.foreach_get("edge_index", edges)
    defects = np.count_nonzero(np.bincount(edges, minlength=len(m.edges)) != 2)
    bad = surface.intersections(o)
    print(
        o.name,
        len(m.polygons),
        "polygons",
        defects,
        "edge defects",
        len(bad),
        "self intersections",
        flush=True,
    )
    assert defects == 0 and not bad
    assert m.uv_layers.active and "Rest" in m.attributes


def inserts(sc, body):
    """Check connection to the character, allowing intentional embedded joints and sockets."""
    shell = BVHTree.FromObject(body, bpy.context.evaluated_depsgraph_get())
    surfaces = {body: shell}
    links = []
    teeth = 0
    for o in sc.objects:
        if o.type != "MESH" or o == body or o.name == "Stage":
            continue
        bm = bmesh.new()
        bm.from_mesh(o.data)
        bm.transform(o.matrix_world)
        tree = BVHTree.FromBMesh(bm)
        bm.free()
        for other, t in surfaces.items():
            hits = t.overlap(tree)
            if hits:
                links.append((other, o))
                pair = (other.name, o.name)
                assert not (
                    any(n.startswith("Maxillary.") for n in pair)
                    and any(n.startswith("Dentary.") for n in pair)
                ), pair
            if other == body:
                if o.name.startswith("Eye."):
                    assert hits, o.name
                if o.name.startswith(("Maxillary.", "Dentary.")):
                    # Each closed crown has 14 strips of 22 sides and two caps.
                    ids = {j // 310 for i, j in hits}
                    assert len(ids) == len(o.data.polygons) // 310
                    teeth += len(ids)
        surfaces[o] = tree
    attached = {body}
    while True:
        count = len(attached)
        for a, b in links:
            if a in attached or b in attached:
                attached.update((a, b))
        if len(attached) == count:
            break
    missing = [o.name for o in surfaces if o not in attached]
    print(
        "Attached", len(attached) - 1, "of", len(surfaces) - 1, "inserts, detached", missing, flush=True
    )
    assert not missing
    return teeth


def matches(p, q):
    """Fit one proper rotation and a translation to all six original eyes together."""
    a, b = p.mean(0), q.mean(0)
    u, _, vt = np.linalg.svd((p - a).T @ (q - b))
    rot = u @ vt
    error = np.linalg.norm((p - a) @ rot + b - q, axis=1).max()
    assert np.linalg.det(rot) > 0.99999 and error < 0.00001
    print("Eye fit maximum error", round(error, 8), flush=True)
    return rot, b - a @ rot


def measure(path, outline, source_eyes):
    sc, body, eyes = open_scene(path)
    rot, shift = matches(source_eyes, eyes)
    maps = [n.image for n in body.active_material.node_tree.nodes if n.type == "TEX_IMAGE"]
    assert len(maps) == 4 and all(im.packed_file and im.size[0] > 0 for im in maps)
    assert np.allclose(np.asarray(body.matrix_world), np.eye(4))
    continuous(body)
    crowns = inserts(sc, body)
    coords = surface.world(body)
    assert np.isfinite(coords).all()
    if path.stem == "Study":
        extent = np.ptp(coords, axis=0)
        assert np.allclose(outline, extent, atol=0.0003)
        assert np.allclose(source_eyes, eyes, atol=0.00001)
        print("Standing extent", extent.round(6))
        if "Abyssal • chin" not in sc.objects:
            assert crowns == 42
            print("Seated crowns", crowns)
            return
    continuous(sc.objects["Abyssal • chin"])
    fangs = [
        o for o in sc.objects if o.name.startswith(("Upper fang", "Lower fang", "Swept lower tusk"))
    ]
    assert len(fangs) == 38
    rest = surface.read(body.data.attributes["Rest"].data, "vector")
    x, y, z = rest.T
    skull = (x > 8.4) & (z > 5.34)
    err = np.linalg.norm(rest[skull] @ rot + shift - coords[skull], axis=1)
    print(
        "Skull surface displacement after rigid alignment (median, p95)",
        np.percentile(err, [50, 95]).round(6),
    )
    assert np.percentile(err, 95) < 0.08
    if path.stem == "Study":
        return
    soles = [
        coords[((x - 3) * end > 0) & (y * side > 0) & (z < 0.55), 2].min()
        for end in [-1, 1]
        for side in [-1, 1]
    ]
    assert np.max(np.abs(soles)) < 0.0001
    links = json.loads(path.with_name("joints.json").read_text())
    assert set(links) == {"Spine", "Fore.R", "Fore.L", "Hind.R", "Hind.L"}
    errors = []
    for a, b in links.values():
        before, after = [np.linalg.norm(np.diff(chain, axis=0), axis=1) for chain in (a, b)]
        errors.extend(abs(after - before))
    assert max(errors) < 2e-6
    print(
        "Soles",
        np.round(soles, 6),
        "links",
        len(errors),
        "max length error",
        round(max(errors), 8),
        flush=True,
    )


def run(args):
    out = args.output
    if args.baseline:
        reference(out, args.width, args.samples)
        return
    _, body, eyes = open_scene(surface.ROOT / "presentation/studio.blend")
    outline = np.ptp(surface.world(body), axis=0)
    for label, name in [
        ("Final/Open", "Study"),
        ("Detail", "Study"),
        ("Final/Stalk", "Stalk"),
        ("Final/Roar", "Roar"),
    ]:
        measure(out / label / (name + ".blend"), outline, eyes)
    _, first, _ = open_scene(out / "Final/Stalk/Stalk.blend")
    original = surface.world(first)
    _, second, _ = open_scene(out / "Final/Stalk/Dusk.blend")
    assert np.array_equal(original, surface.world(second))
    print("Stalk and Dusk body coordinates identical")
    if not args.mesh_only:
        a, b = map(mask, [out / "before.png", out / "Detail/transparent.png"])
        score = (a & b).sum() / (a | b).sum()
        print("Narrow bite mask intersection over union", round(score, 6))
        assert score > 0.985
        c = mask(out / "Final/Open/transparent.png")
        print("Open jaw mask intersection over union", round((a & c).sum() / (a | c).sum(), 6))
        # Ignore the moving jaw and compare the tail, legs, torso and dorsal plates.
        a, c = (image[:, : round(image.shape[1] * 0.75)] for image in [a, c])
        body_score = (a & c).sum() / (a | c).sum()
        print("Open jaw left 75% of frame", round(body_score, 6))
        assert body_score > 0.985
    print("PASS")


if __name__ == "__main__":
    cli = argparse.ArgumentParser(description=__doc__)
    cli.add_argument("output", type=Path)
    cli.add_argument("--mesh-only", action="store_true")
    cli.add_argument("--baseline", action="store_true")
    cli.add_argument("--width", type=int, default=2880)
    cli.add_argument("--samples", type=int, default=24)
    run(cli.parse_args(sys.argv[sys.argv.index("--") + 1 :]))
