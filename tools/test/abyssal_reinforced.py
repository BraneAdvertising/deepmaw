"""Check the six reinforced joins, their sockets and the new trial blocks."""

import json
from pathlib import Path
import sys
from zipfile import ZipFile

import numpy as np
from shapely import LineString, Polygon, box, union_all

from abyssal_continuous import check_assembly, check_entry
from abyssal_inserts import PLATES, check_seats, inspect
from abyssal_print import DEFAULT


# Sections transverse to the original pinches in the saved plate coordinates.
# Use the same section at three heights to reject a thin web above a thick base.
SECTIONS = {
    "flank-left-1": [(-52.6487, 11.124), (-54.8233, 16.716)],
    "flank-right-1": [(-56.2345, -15.7671), (-52.1235, -11.3969)],
    "neck-left-3": [(9.0536, 9.5606), (13.5124, 13.5754)],
    "neck-left-4": [(12.6824, 1.9359), (14.4616, 7.6661)],
    "neck-right-1": [(7.9875, -28.2708), (10.5705, -22.8552)],
    "neck-right-3": [(15.2986, -15.558), (16.1854, -9.624)],
}


def check_widths(red):
    for z in (0.1, 0.6, 1.08):
        layer = union_all([Polygon(ring) for ring in red.slice(z).to_polygons()])
        for name, endpoints in SECTIONS.items():
            section = layer.intersection(LineString(endpoints))
            assert isinstance(section, LineString), (name, z)
            minimum = 1.6 if name.startswith("flank") else 1.3
            assert section.length >= minimum, (name, z, section.length)
        print("PASS", len(SECTIONS), "reinforced sections at", z, "mm")


def check_trial(folder, red, small, sample, body, trial):
    # Copy the original five spares into socket order without rotating them.
    positions = {
        "test-flank": -17,
        "test-neck": 3,
        "test-tail": 17.5,
        "test-eye": 26.5,
        "spare-eye": 33.5,
    }
    seats = json.loads(Path(__file__).with_name("abyssal_stripes.json").read_text())
    seats.update(trial)
    seated = []
    originals = red.decompose()
    copies = sorted(small.decompose(), key=lambda m: m.bounding_box()[0])
    assert len(copies) == len(positions)
    for (tag, x), piece in zip(positions.items(), copies):
        seat = seats[tag]
        xy = np.array(seat["plate_xy"])
        (orig,) = (
            m
            for m in originals
            if np.all(np.array(m.bounding_box()[:2]) < xy)
            and np.all(np.array(m.bounding_box()[3:5]) > xy)
        )
        moved = piece.translate([xy[0] - x, xy[1], 0])
        assert orig.num_tri() == moved.num_tri()
        assert (orig - moved).volume() + (moved - orig).volume() < 0.001, tag
        placed = moved.transform(np.array(seat["to_body"]))
        assert check_entry(placed, seat, sample) > 0.19
        if tag == "spare-eye":
            check_seats(sample, [(tag, placed)], individual=positions)
        else:
            seated.append((tag, placed))
    check_seats(sample, seated, individual=positions)
    with (
        ZipFile(folder / "17-Reinforced-Inlays-A1.3mf") as full,
        ZipFile(folder / "19-Red-Fit-Check-A1.3mf") as compact,
    ):
        cfg = "Metadata/project_settings.config"
        assert json.loads(full.read(cfg)) == json.loads(compact.read(cfg))
    print("PASS five matching trial pieces and unchanged red profile")

    # At these slice centers the original left S1 surface and rim produced
    # isolated extrusion dots. Check the same locations in both layouts.
    def clear(mesh, z, x, y, half):
        region = box(x - half, y - half, x + half, y + half)
        assert all(
            not region.intersects(Polygon(ring)) for ring in mesh.slice(z).to_polygons()
        )

    for plate, x, y in [(small, -17, 0), (red, -53, 15), (red, 67, 23)]:
        clear(plate, 6.52, x - 0.93, y - 1.70, 0.09)
    clear(sample, 11.64, -11.8, -4.02, 0.24)
    clear(body, 60.28, 23.15, 27.87, 0.24)
    print("PASS isolated left S1 peak and rim removed from trial and full kit")


def main(folder):
    with ZipFile(folder / "Abyssal-Reinforced-Inlays-STL.zip") as archive:
        assert archive.testzip() is None
        white = inspect(folder, archive, *PLATES[1])
        body = inspect(
            folder,
            archive,
            "16-Reinforced-Slots-A1",
            ["Black"],
            [1],
            1,
            paint=(72958, 1),
        )
        red = inspect(folder, archive, "17-Reinforced-Inlays-A1", ["Red"], [36], 36)
        sample = inspect(
            folder,
            archive,
            "18-Reinforced-Samples-A1",
            ["Black"],
            [3],
            3,
            paint=(8660, 0),
        )
        small = inspect(folder, archive, "19-Red-Fit-Check-A1", ["Red"], [5], 5)
    check_widths(red)
    trial = json.loads(Path(__file__).with_name("abyssal_reinforced.json").read_text())
    check_trial(folder, red, small, sample, body, trial)
    check_assembly(white, body, [], red, sample, inlays=True, trial=trial)


if __name__ == "__main__":
    main(Path(sys.argv[1]) if len(sys.argv) > 1 else DEFAULT / "Glue-In")
