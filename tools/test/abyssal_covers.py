"""Verify the four single-filament projects and their separate red backings."""

import json
from pathlib import Path
import sys
from zipfile import ZipFile

import numpy as np

from abyssal_inserts import PLATES, check_seats, inspect, seat_parts
from abyssal_print import DEFAULT

SINGLE = [
    PLATES[1],  # existing white tooth rows
    PLATES[2],  # existing black body
    ("05-Black-Covers-A1", ["Black"], [8], 8),
    ("06-Red-Inserts-A1", ["Red"], [9], 9),
]
PATTERNS = {"eyes": 3, "neck": 4, "flank": 3, "tail": 5}
# The red backing is 0.68 mm high. Leave a 0.06 mm allowance for adhesive.
OFFSET = 0.74


def check_pair(name, seat, cover, backing):
    normal = np.array(seat["to_body"])[:, 2]
    origin = np.array(seat["to_body"])[:, 3]
    count = PATTERNS[name.split("-")[0]]
    assert cover.genus() == count, name
    plane = np.dot(origin, normal) + 0.73
    posts = backing.trim_by_plane(normal, plane)
    assert len(posts.decompose()) == count, name

    # Move the cover outwards along the local print axis. All raised marks
    # must enter together, even on the two sharply curved flank panels.
    fitted = cover.translate(normal * OFFSET)
    assert 0.055 < backing.min_gap(fitted, 0.5) < 0.065, name
    assert (backing ^ fitted).is_empty(), name
    clearance = min(
        posts.min_gap(fitted.translate(normal * distance), 0.5)
        for distance in np.linspace(0, 16, 65)
    )
    assert 0.20 < clearance < 0.24, (name, clearance)
    print("PASS", name, count, "openings, minimum clearance", round(clearance, 4), "mm")
    return backing + fitted


def main(folder):
    with ZipFile(folder / "Abyssal-Single-Color-STL.zip") as archive:
        assert archive.testzip() is None
        white, body, black, red = [inspect(folder, archive, *spec) for spec in SINGLE]
    seats = json.loads(Path(__file__).with_name("abyssal_seats.json").read_text())
    rows = seat_parts(white, {key: seats.pop(key) for key in ("upper", "lower")})
    inserts = dict(seat_parts(red, seats))
    tongue = inserts.pop("tongue")
    seats.pop("tongue")
    panels = [
        (name, check_pair(name, seats[name], cover, inserts[name]))
        for name, cover in seat_parts(black, seats)
    ]
    check_seats(body, panels + [("tongue", tongue)] + rows)


if __name__ == "__main__":
    main(Path(sys.argv[1]) if len(sys.argv) > 1 else DEFAULT / "Glue-In")
