"""Reopen the packed delivery file and render its actual deformed skin."""

import bpy
from pathlib import Path
import sys

sys.dont_write_bytecode = True
sys.path.insert(0, str(Path(__file__).parent))
import studio  # noqa: E402

scene = bpy.context.scene
args = sys.argv[sys.argv.index("--") + 1 :]
out = Path(args[0]).resolve()
rig = bpy.data.objects["Abyssal"]
size, samples = map(int, args[1:3])
for name in args[3:]:
    pose, view, frame = name.split("-")
    rig.animation_data.action = bpy.data.actions[pose]
    scene.frame_set(int(frame))
    studio.render(out, scene, view, size, samples, "" if pose == "Idle" else "-" + pose)
