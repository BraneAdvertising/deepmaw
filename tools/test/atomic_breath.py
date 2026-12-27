"""Check Atomic Breath and heat-ray alignment with a built Godot .NET project and FFmpeg.

GODOT=/path/to/Godot python3 tools/test/atomic_breath.py
For saved captures use --frames DIR --log FILE --mode normal|calm|steady|ray.
"""

import argparse
import os
from pathlib import Path
import re
import subprocess
from tempfile import TemporaryDirectory

from space_finale import ROOT, check

TIMES = (-2.3, -0.2, 0.067, 0.25, 0.6, 1.3, 1.7, 5, 20.7)
MODES = {
    "normal": [],
    "calm": ["--calm"],
    "steady": ["--steady"],
    "ray": [
        "--scene=water",
        "--hero=Skritch",
        "--r=22",
        "--turn=0.47",
        "--calm",
        "--times=0.35,1",
    ],
}


def pixels(frame):
    raw = subprocess.check_output(
        [
            os.environ.get("FFMPEG", "ffmpeg"),
            "-v",
            "error",
            "-i",
            str(frame),
            "-vf",
            "scale=128:72:flags=area",
            "-pix_fmt",
            "rgb24",
            "-f",
            "rawvideo",
            "-",
        ]
    )
    return list(zip(raw[::3], raw[1::3], raw[2::3]))


def brightness(rgb):
    return sum(map(sum, rgb)) / (3 * len(rgb))


def verify(folder, log, mode):
    print("Heat ray (Skritch)" if mode == "ray" else f"Atomic Breath ({mode})")
    check("ERROR:" not in log and "Exception" not in log, "no engine or shader errors")
    if mode == "ray":
        # The simulated source is well above Skritch's crouching head. Look for
        # the green stroke just in front of the jaw, before it forks over the water.
        shots = re.findall(r"SHOT .*f_(\d+)\.png ([\d.]+) s after", log)
        for t in (0.35, 1):
            index = next((i for i, time in shots if abs(float(time) - t) < 0.035), None)
            if index is None:
                raise SystemExit(f"FAIL  missing heat-ray frame at {t} s")
            light = sum(
                g > 205 and r > 160 and g > b + 34
                for i, (r, g, b) in enumerate(pixels(folder / f"f_{index}.png"))
                if 55 <= i % 128 <= 63 and 43 <= i // 128 <= 50
            )
            check(light > 6, f"light at Skritch's jaw at {t} s")
        return
    shots = re.findall(r"BREATH (\d+) at ([-\d.]+) s, programs (\d+), draw (\d+)", log)
    frames = {}
    for t in TIMES:
        shot = next((s for s in shots if abs(float(s[1]) - t) < 0.02), None)
        if shot is None:
            raise SystemExit(f"FAIL  missing frame at {t} s")
        frames[t] = pixels(folder / f"f_{shot[0]}.png")
    check(
        len({s[3] for s in shots}) == 1,
        "no pipelines compiled on draw during the attack",
    )
    check(
        brightness(frames[-2.3]) > brightness(frames[-0.2]) + 4,
        "light falls during the final hold",
    )

    # The strip above Earth sees the full-screen flash without the bright beam.
    sky = [brightness(frames[t][: 128 * 9]) for t in (0.067, 0.25, 0.6)]
    check(
        {
            "normal": sky[0] > 120 and sky[0] > sky[1] > sky[2],
            "calm": max(sky) < 15,
            "steady": sky[0] < sky[1] < 90 and sky[2] < sky[1],
        }[mode],
        "sky at release and during recovery " + ", ".join(f"{s:.0f}/255" for s in sky),
    )

    def cyan(t):
        return sum(b > 200 and g > 175 and b > r * 1.13 for r, g, b in frames[t])

    check(cyan(0.6) > cyan(1.7) + 60, "visible cyan beam recedes after firing")
    # Sample between the jaw and the cloud. A blown-out ray turns the entire
    # patch white. With a fixed camera the head stays in front of this patch.
    shaft = [
        rgb
        for i, rgb in enumerate(frames[0.6])
        if 46 < i % 128 < 58 and 29 < i // 128 < 44
    ]
    core = sum(min(rgb) > 212 for rgb in shaft)
    edge = sum(b > 170 and b > r + 90 and b > g + 28 for r, g, b in shaft)
    if mode == "steady":
        check(core < 8, "reduced motion leaves the camera behind the hero")
    else:
        check(core > 8 and edge > 6, "shoulder view shows a white core with blue edges")
    check(
        sum(r > 170 and r > g * 1.13 and r > b * 1.35 for r, g, b in frames[1.3]) > 35,
        "a hot impact remains when the beam ends",
    )

    def plume(t):
        return sum(min(rgb) > 71 for rgb in frames[t][: 128 * 27])

    check(
        plume(5) > 120 and plume(20.7) < 55, "cloud rises above the horizon and clears"
    )


def run(mode):
    with TemporaryDirectory() as directory:
        folder = Path(directory)
        command = [
            os.environ.get("GODOT", "godot"),
            "--path",
            str(ROOT / "godot"),
            "--audio-driver",
            "Dummy",
            "--windowed",
            "--resolution",
            "640x360",
            "res://demo/fx_game.tscn",
            "--",
            "--quality=low",
            "--noreef",
            "--nolife",
            "--nosound",
            "--norehearsal",
            "--size=640x360",
            f"--pic={folder}/f.png",
            *MODES[mode],
        ]
        if mode != "ray":
            command += [
                "--scene=breath",
                "--r=100000",
                "--times=" + ",".join(map(str, TIMES)),
            ]
        log = subprocess.check_output(
            command, stderr=subprocess.STDOUT, text=True, timeout=240
        )
        verify(folder, log, mode)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--frames", type=Path)
    parser.add_argument("--log", type=Path)
    parser.add_argument("--mode", choices=MODES)
    args = parser.parse_args()
    if args.frames and args.log:
        verify(args.frames, args.log.read_text(), args.mode or "normal")
    elif args.frames or args.log:
        parser.error("Pass --frames and --log together for a saved capture.")
    else:
        for option in [args.mode] if args.mode else MODES:
            run(option)
