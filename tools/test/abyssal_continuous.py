"""Check the continuous head and tail, individual inlays and sample sockets."""

import json
from pathlib import Path
import sys
from zipfile import ZipFile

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


def check_entry(piece, seat, body):
    normal = np.array(seat["to_body"])[:, 2]
    # After lifting clear of the floor, the closest surface is the socket wall.
    return min(
        body.min_gap(piece.translate(normal * height), 0.5)
        for height in np.linspace(0.25, 15, 60)
    )


def main(folder):
    with ZipFile(folder / "Abyssal-Continuous-Scales-STL.zip") as archive:
        assert archive.testzip() is None
        white, body, black, red, sample = [
            inspect(folder, archive, *spec) for spec in PROJECTS
        ]

    seats = json.loads(Path(__file__).with_name("abyssal_seats.json").read_text())
    dots = json.loads(Path(__file__).with_name("abyssal_spots.json").read_text())
    rows = seat_parts(white, {key: seats[key] for key in ("upper", "lower")})
    panels = {k: v for k, v in seats.items() if k.startswith(("neck-", "flank-"))}
    red_parts = dict(seat_parts(red, {**panels, "tongue": seats["tongue"], **dots}))
    pairs = [
        (key, check_pair(key, panels[key], cover, red_parts.pop(key)))
        for key, cover in seat_parts(black, panels)
    ]
    tongue = red_parts.pop("tongue")
    for key in ("test-eye", "spare-eye", "test-tail"):
        spare = red_parts.pop(key)
        check_seats(sample, [(key, spare)], individual={key})
        assert check_entry(spare, dots[key], sample) > 0.19

    pieces = rows + pairs + [("tongue", tongue)] + list(red_parts.items())
    assert len(pieces) == 23
    check_seats(body, pieces, individual=red_parts)
    for kind, count in (("eyes", 3), ("tail", 5)):
        for side in ("left", "right"):
            gaps = []
            for index in range(1, count + 1):
                key = f"{kind}-{side}-{index}"
                gaps.append(check_entry(red_parts[key], dots[key], body))
            assert min(gaps) > 0.19 and max(gaps) < 0.25, gaps
            print("PASS", kind, side, count, "inserts, min", round(min(gaps), 4), "mm")


if __name__ == "__main__":
    main(Path(sys.argv[1]) if len(sys.argv) > 1 else DEFAULT / "Glue-In")
