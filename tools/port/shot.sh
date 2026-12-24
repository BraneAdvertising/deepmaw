#!/bin/bash
# One picture from the Godot build: bash tools/port/shot.sh <file.png> [--r=8 --after=4 --bot --walk=yaw --hour=17 --size=960x540] ; SCENE=res://demo/x.tscn for another scene
. ~/.dmport/env.sh; F=$(realpath -m "$1"); shift; mkdir -p "$(dirname "$F")"
timeout ${T:-90} xvfb-run -a "$GODOT" --path "$(dirname "$0")/../../godot" --audio-driver Dummy $SCENE -- --shot="$F" --size=960x540 "$@" 2>&1 | grep -vE "^$|Godot Engine|^ +at:" | grep -E "SHOT|READY|ERROR|rror|WARN|Vulkan" | sort | uniq -c | sort -rn | head -${L:-12}
