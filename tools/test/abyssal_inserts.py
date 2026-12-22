"""Check the individual Abyssal glue-in plates, their STL exports and assembly."""

import json
from pathlib import Path
import sys
import xml.etree.ElementTree as ET
from zipfile import ZipFile

import lib3mf
import numpy as np

from abyssal_print import DEFAULT, check_fork, check_mesh, outer_shell


PLATES = [
    ("01-Black-Red-Body-A1", ["Black", "Red"], [1, 31], 1),
    ("02-White-Teeth-A1", ["Upper", "Lower"], [1, 1], 2),
    ("03-Black-Body-A1", ["Black"], [1], 1),
    ("04-Red-Panels-A1", ["Black", "Red"], [8, 31], 9),
]


def inspect(folder, archive, stem, labels, counts, pieces, *, paint=None):
    path = folder / (stem + ".3mf")
    model = lib3mf.get_wrapper().CreateModel()
    reader = model.QueryReader("3mf")
    reader.ReadFromFile(str(path))
    warnings = reader.GetWarningCount()
    if paint is None:
        assert warnings == 0
    else:
        # lib3mf 2.5 reports Bambu's per-face support attributes as unknown.
        assert warnings in (0, sum(paint))
        assert all(reader.GetWarning(i)[0] == 32935 for i in range(warnings))
    white = stem.startswith("02")
    with ZipFile(path) as file:
        assert file.testzip() is None
        if paint is not None:
            xml = file.read("3D/3dmodel.model")
            assert xml.count(b' paint_supports="8"') == paint[0]
            assert xml.count(b' paint_supports="4"') == paint[1]
        cfg = json.loads(file.read("Metadata/project_settings.config"))
        assert cfg["printer_settings_id"] == "Bambu Lab A1 0.4 nozzle"
        assert cfg["layer_height"] == ("0.12" if white else "0.16")
        assert cfg["enable_support"] == ("0" if white else "1")
        colors = {"White": "#FFFFFF", "Red": "#D01223", "Black": "#101012"}
        expected = ["White"] if white else labels
        assert cfg["filament_colour"] == [colors[name] for name in expected]
        if len(expected) == 1:
            assert cfg["enable_prime_tower"] == "0"
            assert cfg["flush_volumes_matrix"] == ["0"]
        parts = ET.fromstring(file.read("Metadata/model_settings.config")).findall(
            "object/part"
        )
    assert len(parts) == len(labels)
    meshes = []
    volume = 0
    for i, (label, part, count) in enumerate(zip(labels, parts, counts), 1):
        props = {e.get("key"): e.get("value") for e in part.findall("metadata")}
        assert props["extruder"] == str(1 if white else i)
        assert props["name"].startswith(label)
        mesh = model.GetMeshObjectByID(int(part.get("id")))
        assert mesh.IsManifoldAndOriented()
        v = np.array([p.Coordinates[:] for p in mesh.GetVertices()], "f")
        f = np.array([t.Indices[:] for t in mesh.GetTriangleIndices()], "i")
        stl = archive.read(f"{stem}/{label}.stl")
        assert int.from_bytes(stl[80:84], "little") == len(f)
        assert np.array_equal(
            np.frombuffer(stl, dtype="V12,(3,3)<f4,V2", offset=84)["f1"], v[f]
        )
        solid = check_mesh(v, f, count)
        meshes.append((v, f))
        volume += solid.volume()
        if white:
            assert solid.slice(0.1).area() > 100
            assert len(solid.slice(0.5).decompose()) == 1
    shell = (
        outer_shell(meshes, pieces, interfaces=not white) if len(meshes) > 1 else solid
    )
    assert abs(volume - shell.volume()) < 1e-4
    # Allow less than half a micron of mesh simplification error at the bed.
    # Verify the contact footprint of every piece at first-layer height below.
    assert abs(shell.bounding_box()[2]) < 0.0005
    if pieces == 1 and not stem.startswith("10-"):
        check_fork(shell, socketed=stem.startswith("03"))
        assert len(shell.slice(0.1).decompose()) == 4
    else:
        assert len(shell.slice(0.1).decompose()) == pieces
    print(
        "PASS",
        stem,
        shell.num_tri(),
        "exterior triangles,",
        pieces,
        "piece, exact STL match" if pieces == 1 else "pieces, exact STL match",
    )
    return shell


def seat_parts(plate, seats):
    """Undo the print layout, using the centers and rotations from the CAD build."""
    parts = plate.decompose()
    assert len(parts) == len(seats)
    assembled = []
    for name, seat in seats.items():
        xy = seat["plate_xy"]
        match = []
        for i, part in enumerate(parts):
            bounds = np.array(part.bounding_box()).reshape(2, 3)[:, :2]
            if np.all(bounds[0] < xy) and np.all(bounds[1] > xy):
                match.append(i)
        (index,) = match
        transform = np.array(seat["to_body"])
        assert abs(np.linalg.det(transform[:, :3]) - 1) < 1e-7
        assembled.append((name, parts.pop(index).transform(transform)))
    return assembled


def check_seats(body, pieces, *, individual=()):
    """Each insert should sit near its socket floor and clear its neighbors."""
    for i, (name, piece) in enumerate(pieces):
        gap = piece.min_gap(body, 0.5)
        if name in individual:
            assert 0.05 < gap < 0.06, (name, gap)
        else:
            assert 0.025 < gap < 0.045, (name, gap)
        assert (piece ^ body).is_empty(), name
        for other, fixed in pieces[:i]:
            assert piece.min_gap(fixed, 0.5) > 0.01, (name, other)
            assert (piece ^ fixed).is_empty(), (name, other)
    print("PASS", len(pieces), "seated inserts, no body or insert collisions")


def main(folder):
    with ZipFile(folder / "Abyssal-Glue-In-STL.zip") as archive:
        assert archive.testzip() is None
        body, white, mono, accents = [
            inspect(folder, archive, *spec) for spec in PLATES
        ]
    seats = json.loads(Path(__file__).with_name("abyssal_seats.json").read_text())
    rows = seat_parts(white, {key: seats.pop(key) for key in ("upper", "lower")})
    check_seats(body, rows)
    check_seats(mono, seat_parts(accents, seats) + rows)


if __name__ == "__main__":
    main(Path(sys.argv[1]) if len(sys.argv) > 1 else DEFAULT / "Glue-In")
