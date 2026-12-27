"""Render and check both endings with a built Godot .NET project and FFmpeg.

GODOT=/path/to/Godot python3 tools/test/space_finale.py
Or check a capture from demo/space.tscn with --frames DIR --log FILE [--calm].
"""

import argparse
import os
from pathlib import Path
import re
import subprocess
from tempfile import TemporaryDirectory

ROOT = Path(__file__).resolve().parents[2]
TIMES = (0.5, 5.5, 6.8, 7.1, 8.8, 15, 20, 21.5, 21.6)


def check(condition, message):
    if not condition:
        raise SystemExit(f"FAIL  {message}")
    print(f"PASS  {message}")


def measure(frame):
    # Average a small centre disc and a surrounding annulus independently.
    pixels = subprocess.check_output(
        [
            os.environ.get("FFMPEG", "ffmpeg"),
            "-v",
            "error",
            "-i",
            str(frame),
            "-vf",
            "scale=96:54:flags=area",
            "-pix_fmt",
            "gray",
            "-f",
            "rawvideo",
            "-",
        ]
    )
    centre, rim = [], []
    for i, value in enumerate(pixels):
        d2 = (i % 96 - 48) ** 2 + (i // 96 - 27) ** 2
        if d2 < 12:
            centre.append(value)
        elif 66 < d2 < 213:
            rim.append(value)
    return sum(pixels) / len(pixels), sum(centre) / len(centre), sum(rim) / len(rim)


def verify(folder, log, calm):
    check("ERROR:" not in log and "Exception" not in log, "no rendering errors")
    shots = re.findall(r"SHOT (\d+) at ([\d.]+) s, programs (\d+), ending (\w+)", log)
    samples = {}
    for time in TIMES:
        shot = next((s for s in shots if abs(float(s[1]) - time) < 0.02), None)
        if shot is None:
            raise SystemExit(f"FAIL  missing frame at {time} s")
        samples[time] = measure(folder / f"{shot[0]}.png")
    check(shots[-1][3] == "Won", "victory at the end of the fade")
    check(
        len({s[2] for s in shots if float(s[1]) >= 0.5}) == 1,
        "no new graphics programs during the burst or collapse",
    )
    check(
        samples[5.5][2] > samples[0.5][2] + 60
        and samples[6.8][2] < samples[5.5][2] - 30,
        "star swells and contracts before the burst",
    )
    flash = samples[7.1][0]
    check(
        flash < 120 if calm else flash > 225,
        f"flash level {flash:.0f}/255, calm={calm}",
    )
    check(samples[8.8][0] > 80, "expanding shell lights the scene")
    _, core, disc = samples[15]
    check(core + 60 < disc, "a dark centre is visible inside the bright disc")
    check(
        samples[20][0] > 20 and samples[21.5][0] < 3,
        "light remains at 20 s and fades before victory",
    )


def run(calm):
    with TemporaryDirectory() as folder:
        command = [
            os.environ.get("GODOT", "godot"),
            "--path",
            str(ROOT / "godot"),
            "--audio-driver",
            "Dummy",
            "--windowed",
            "--resolution",
            "640x360",
            "res://demo/space.tscn",
            "--",
            "--space-only",
            f"--finale={folder}",
            "--times=" + ",".join(map(str, TIMES)),
        ]
        command += (
            ["--quality=low", "--calm", "--who=Abyssal"] if calm else ["--quality=high"]
        )
        log = subprocess.check_output(
            command, stderr=subprocess.STDOUT, text=True, timeout=180
        )
        verify(Path(folder), log, calm)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--frames", type=Path)
    parser.add_argument("--log", type=Path)
    parser.add_argument("--calm", action="store_true")
    args = parser.parse_args()
    if args.frames and args.log:
        verify(args.frames, args.log.read_text(), args.calm)
    elif args.frames or args.log or args.calm:
        parser.error("Use --frames and --log together when checking a saved capture.")
    else:
        run(False)
        run(True)
