"""Check the continuous head and tail, individual inlays and sample sockets."""

import json
from pathlib import Path
import sys
from zipfile import ZipFile

import manifold3d as md
import numpy as np

from abyssal_covers import check_pair
from abyssal_inserts import PLATES, check_seats, inspect, seat_parts
from abyssal_print import DEFAULT

PROJECTS = [
    PLATES[1],
    ("07-Continuous-Scales-A1", ["Black"], [1], 1),
    ("08-Neck-And-Side-Covers-A1", ["Black"], [4], 4),
    ("09-Red-Spots-And-Stripes-A1", ["Red"], [24], 24),
    ("10-Optional-Fit-Check-A1", ["Black"], [1], 1),
]


def check_entry(piece, seat, body, travel=15):
    normal = np.array(seat["to_body"])[:, 2]
    # Crop to the swept volume with a margin larger than the search radius.
    lo, hi = np.array(piece.bounding_box()).reshape(2, 3)
    lo += np.minimum(normal * travel, 0) - 1
    hi += np.maximum(normal * travel, 0) + 1
    region = body ^ md.Manifold.cube(hi - lo).translate(lo)
    # After lifting clear of the floor, the closest surface is the socket wall.
    return min(
        region.min_gap(piece.translate(normal * height), 0.5)
        for height in np.linspace(0.25, travel, travel * 4)
    )


def main(folder, *, inlays=False):
    if inlays:
        projects = [
            PROJECTS[0],
            ("11-Unbroken-Scales-A1", ["Black"], [1], 1),
            ("12-All-Red-Inlays-A1", ["Red"], [36], 36),
            ("13-Optional-Socket-Samples-A1", ["Black"], [3], 3),
        ]
        kit = "All-Inlays"
    else:
        projects = PROJECTS
        kit = "Continuous-Scales"
    with ZipFile(folder / f"Abyssal-{kit}-STL.zip") as archive:
        assert archive.testzip() is None
        white, body, *covers, red, sample = [
            inspect(folder, archive, *spec) for spec in projects
        ]

    check_assembly(white, body, covers, red, sample, inlays=inlays)


def check_assembly(white, body, covers, red, sample, *, inlays, trial=None):
    seats = json.loads(Path(__file__).with_name("abyssal_seats.json").read_text())
    dots = json.loads(Path(__file__).with_name("abyssal_spots.json").read_text())
    rows = seat_parts(white, {key: seats[key] for key in ("upper", "lower")})
    if inlays:
        stripes = json.loads(
            Path(__file__).with_name("abyssal_stripes.json").read_text()
        )
    else:
        stripes = {k: v for k, v in seats.items() if k.startswith(("neck-", "flank-"))}
    # The new sample moves the eye and tail block to make room for two more.
    placements = {**dots, **stripes, "tongue": seats["tongue"]}
    if trial is not None:
        placements.update(trial)
    red_parts = dict(seat_parts(red, placements))
    pairs = [
        (key, check_pair(key, stripes[key], cover, red_parts.pop(key)))
        for plate in covers
        for key, cover in seat_parts(plate, stripes)
    ]
    tongue = red_parts.pop("tongue")
    spares = {key for key in placements if key.startswith(("test-", "spare-"))}
    assert len(spares) == (5 if inlays else 3)
    for key in sorted(spares):
        spare = red_parts.pop(key)
        check_seats(sample, [(key, spare)], individual={key})
        assert check_entry(spare, placements[key], sample) > 0.19

    pieces = rows + pairs + [("tongue", tongue)] + list(red_parts.items())
    assert len(pieces) == (33 if inlays else 23)
    check_seats(body, pieces, individual=red_parts)
    groups = [("eyes", 3), ("tail", 5)]
    if inlays:
        groups.extend([("neck", 4), ("flank", 3)])
    for kind, count in groups:
        stripe = kind in ("neck", "flank")
        for side in ("left", "right"):
            gaps = []
            for index in range(1, count + 1):
                key = f"{kind}-{side}-{index}"
                gaps.append(
                    check_entry(
                        red_parts[key],
                        placements[key],
                        body,
                        travel=32 if stripe else 15,
                    )
                )
            lo, hi = (0.20, 0.285) if stripe else (0.19, 0.25)
            assert min(gaps) > lo and max(gaps) < hi, gaps
            print("PASS", kind, side, count, "inserts, min", round(min(gaps), 4), "mm")


if __name__ == "__main__":
    directory = Path(sys.argv[1]) if len(sys.argv) > 1 else DEFAULT / "Glue-In"
    main(directory, inlays=True)
    main(directory)
