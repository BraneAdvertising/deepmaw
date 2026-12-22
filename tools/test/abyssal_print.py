"""Check the Abyssal A1 projects and their matching multicolor STL archives."""

import json
from pathlib import Path
import sys
import xml.etree.ElementTree as ET
from zipfile import ZipFile

import lib3mf
import manifold3d as md
import meshlib.mrmeshnumpy as mn
import meshlib.mrmeshpy as mr
import numpy as np

DEFAULT = Path("art/Abyssal-study/local/print/Delivery")
COLORS = ["Black", "Red", "White"]


def check_mesh(vertices, faces, components):
    mesh = mn.meshFromFacesVerts(faces.astype("i"), vertices)
    assert mesh.topology.numValidFaces() == len(faces)
    assert mesh.topology.numValidVerts() == len(vertices)
    assert mesh.topology.findNumHoles() == 0
    assert not mr.findSelfCollidingTriangles(mesh)
    solid = md.Manifold(md.Mesh(vertices, faces.astype("I")))
    assert solid.status() == md.Error.NoError
    assert len(solid.decompose()) == components
    assert solid.volume() > 0
    return solid


def outer_shell(parts, expected=1, *, interfaces=True):
    """Cancel coincident interface triangles and count finished solids."""
    vertices, ids = np.unique(
        np.vstack([v for v, _ in parts]), axis=0, return_inverse=True
    )
    offsets = np.cumsum([0] + [len(v) for v, _ in parts[:-1]])
    faces = np.vstack([ids[start + f] for start, (_, f) in zip(offsets, parts)])
    key = np.sort(faces, axis=1)
    _, first, counts = np.unique(key, axis=0, return_index=True, return_counts=True)
    assert counts.max() == (2 if interfaces else 1)
    outer = faces[first[counts == 1]]
    used, dense = np.unique(outer, return_inverse=True)
    return check_mesh(vertices[used], dense.reshape(-1, 3), expected)


def check_fork(shell, *, socketed=False):
    """The raised fork should have a solid root and two distinct prongs."""

    def tail_at(z):
        return sorted(
            (p for p in shell.slice(z).decompose() if p.bounds()[0] < -40),
            key=lambda p: p.bounds()[0],
        )

    areas = []
    for z in np.arange(71, 76, 0.25):
        (root,) = tail_at(z)
        areas.append(root.area())
    if socketed:
        # Before gluing, two opposing recesses extend into the fork base.
        # Verify the solid web at each opening and near the end of the slot.
        assert min(areas) > 40 and max(abs(np.diff(areas))) < 6
        for x, z in [(-89, 56), (-81, 61), (-72, 63), (-64, 65), (-57, 69), (-54, 72)]:
            a, b = shell.ray_cast([x, -14, z], [x, 8, z])
            assert b.position[1] - a.position[1] >= 1.45
    else:
        # A tight collar on the early fork dropped to 41 mm² in this interval.
        assert min(areas) > 70 and max(abs(np.diff(areas))) < 4
    inner, outer = tail_at(84)
    assert outer.bounds()[0] - inner.bounds()[2] > 5
    assert min(inner.area(), outer.area()) > 12
    assert len(tail_at(94)) == 1


def check_project(folder, *, two_color=False):
    stem = "Abyssal-Roar-Black-Spikes"
    if two_color:
        stem += "-2Color"
    count_colors = 2 if two_color else 3
    project = folder / f"{stem}-A1.3mf"
    model = lib3mf.get_wrapper().CreateModel()
    reader = model.QueryReader("3mf")
    reader.ReadFromFile(str(project))
    assert reader.GetWarningCount() == 0
    with ZipFile(project) as file:
        assert file.testzip() is None
        cfg = json.loads(file.read("Metadata/project_settings.config"))
        assert cfg["printer_settings_id"] == "Bambu Lab A1 0.4 nozzle"
        assert cfg["enable_support"] == "1" and cfg["support_type"] == "tree(auto)"
        assert cfg["layer_height"] == "0.16"
        assert [s.upper() for s in cfg["filament_colour"]] == [
            "#101012",
            "#D01223",
            "#FFFFFF",
        ][:count_colors]
        settings = ET.fromstring(file.read("Metadata/model_settings.config"))
        parts = settings.findall("object/part")
        assert len(parts) == count_colors
    meshes = []
    volumes = []
    regions = [1, 35] if two_color else [1, 31, 4]
    with ZipFile(folder / f"{stem}-STL.zip") as stls:
        assert stls.testzip() is None
        for i, (part, color, count) in enumerate(zip(parts, COLORS, regions), 1):
            meta = {
                tag.get("key"): tag.get("value") for tag in part.findall("metadata")
            }
            assert meta["extruder"] == str(i) and meta["name"].startswith(color)
            mesh = model.GetMeshObjectByID(int(part.get("id")))
            assert mesh.IsManifoldAndOriented()
            vertices = np.array([v.Coordinates[:] for v in mesh.GetVertices()], "f")
            faces = np.array([f.Indices[:] for f in mesh.GetTriangleIndices()], "i")
            data = stls.read(f"{stem}-{color}.stl")
            assert int.from_bytes(data[80:84], "little") == len(faces)
            facets = np.frombuffer(data, dtype="V12,(3,3)<f4,V2", offset=84)
            assert np.array_equal(vertices[faces], facets["f1"]), color
            solid = check_mesh(vertices, faces, count)
            if color == "Red":
                # The only red behind the hips is inside the five pairs of openings.
                tail = [
                    m.bounding_box()
                    for m in solid.decompose()
                    if m.bounding_box()[0] < 0
                ]
                assert len(tail) == 10 and max(b[5] for b in tail) < 72.4
                # The curled tail runs along y = -4 mm in the project frame.
                assert sum((b[1] + b[4]) / 2 < -4 for b in tail) == 5
            if color == "White":
                assert vertices[:, 0].min() > 0
            volumes.append(solid.volume())
            meshes.append((vertices, faces))
            print(color, len(faces), "triangles,", count, "regions, exact STL match")
    shell = outer_shell(meshes)
    assert abs(sum(volumes) - shell.volume()) < 1e-4
    bounds = np.array(shell.bounding_box()).reshape(2, 3)
    assert bounds[0, 2] == 0
    assert np.allclose(bounds[1] - bounds[0], [209.92, 170.71, 121.37], atol=0.01)
    assert len(shell.slice(0.1).decompose()) == 4
    check_fork(shell)
    print(
        f"PASS black spikes, {count_colors} colors, {shell.num_tri()} exterior triangles, "
        f"{shell.volume():.3f} mm³, four contacts, two distinct prongs"
    )
    return meshes


if __name__ == "__main__":
    root = Path(sys.argv[1]) if len(sys.argv) > 1 else DEFAULT
    a = check_project(root)
    duo = check_project(root, two_color=True)
    assert all(np.array_equal(x, y) for x, y in zip(a[0], duo[0]))
    assert np.array_equal(duo[1][0], np.vstack([a[1][0], a[2][0]]))
    assert np.array_equal(duo[1][1], np.vstack([a[1][1], a[2][1] + len(a[1][0])]))
    print("PASS two-color option changes only the tooth and tusk filament")
