"""Check the six reinforced joins, their sockets and the new trial blocks."""

import json
from pathlib import Path
import sys
from zipfile import ZipFile

from shapely import LineString, Polygon, union_all

from abyssal_continuous import check_assembly
from abyssal_inserts import PLATES, inspect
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
            paint=(73262, 1),
        )
        red = inspect(folder, archive, "17-Reinforced-Inlays-A1", ["Red"], [36], 36)
        sample = inspect(
            folder,
            archive,
            "18-Reinforced-Samples-A1",
            ["Black"],
            [3],
            3,
            paint=(8964, 0),
        )
    check_widths(red)
    trial = json.loads(Path(__file__).with_name("abyssal_reinforced.json").read_text())
    check_assembly(white, body, [], red, sample, inlays=True, trial=trial)


if __name__ == "__main__":
    main(Path(sys.argv[1]) if len(sys.argv) > 1 else DEFAULT / "Glue-In")
