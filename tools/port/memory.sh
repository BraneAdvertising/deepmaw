#!/bin/bash
# What lies on the card and beside it: bash tools/port/memory.sh <name> [seconds] [arguments of the game ...]     e.g. low 60 --quality=low --mode=free --r=1     (without --mode: the title)
#   Draws with the software card at 1280 x 720 (SIZE=1920x1080 for another): it needs 5 to 11 GB of main memory, so one at a time and nothing beside it. "card" and its parts are the same on a real one; "driver" is what this one takes for itself.
. ~/.dmport/env.sh; cd "$(dirname "$0")/../.."; O=tools/dev/out/memory; mkdir -p $O; N=$1; T=${2:-60}; shift 2; H=$(git ls-files -s godot | grep -E '\.import$|\.(png|jpg|svg|ttf|webp|glb|hdr|ogg|wav)$' | md5sum)
[ "$(cat godot/.godot/imported.md5 2>/dev/null)" = "$H" ] || { "$GODOT" --headless --path godot --import >/dev/null 2>&1; echo "$H" > godot/.godot/imported.md5; }
XDG_DATA_HOME=$(mktemp -d) timeout -k 5 $T xvfb-run -a -s "-screen 0 ${SIZE:-1280x720}x24" "$GODOT" --path godot --audio-driver Dummy --resolution ${SIZE:-1280x720} --extra-gpu-memory-tracking -- --size=${SIZE:-1280x720} --memory=5 "$@" > $O/$N.log 2>&1
grep -E "^MEM|^CARDLIST|^  (group|large)|^READY [0-9]|ERROR|xception" $O/$N.log | cut -c1-230
