#!/bin/bash
# The same as wobble.sh with real pictures: bash tools/port/wobble_pics.sh R FOLDER   needs some minutes; the pictures stay in FOLDER (older ones there are written over)
. ~/.dmport/env.sh; cd "$(dirname "$0")/../.."; O=$(realpath -m "$2"); mkdir -p "$O"
timeout ${T:-900} xvfb-run -a -s "-screen 0 1920x1080x24" "$GODOT" --path godot --audio-driver Dummy --fixed-fps ${FPS:-60} res://demo/wobble.tscn -- --r=$1 --walk=${WALK:-1.2} --yaw=1.2 --quality=${LEVEL:-high} --size=${SIZE:-1280x720} --nosound --secs=${SECS:-0.4} --pics="$O" --dump="$O/table.tsv" $A > "$O/log.txt" 2>&1; grep -E "^(WALK|PICTURES|NOTE|RESULT)|SCRIPT ERROR" "$O/log.txt"
python3 -I tools/port/wobble_pics.py "$O"
