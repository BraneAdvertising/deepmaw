#!/bin/bash
# Proof that no drawing program is built in play: bash tools/port/programs.sh [--mode=free --r=1.1 --seconds=480 --hour=16 --quality=high]   prints one line for each picture that built one, and RESULT PASS or FAIL
. ~/.dmport/env.sh; cd "$(dirname "$0")/../.."; O=tools/dev/out; mkdir -p $O; L=$O/programs${NAME:+_$NAME}.log
A="$*"; [[ "$A" == *--mode* ]] || A="--mode=free $A"; [[ "$A" == *--quality* ]] || A="--quality=high $A"
timeout ${T:-3600} xvfb-run -a "$GODOT" --path godot --audio-driver Dummy --fixed-fps ${FPS:-12} res://demo/programs.tscn -- --bot --size=320x180 $A > $L 2>&1; grep -E "^(START|BUILT|AT|RESULT)|SCRIPT ERROR|Exception" $L | cut -c1-400
grep -q "^RESULT PASS" $L
