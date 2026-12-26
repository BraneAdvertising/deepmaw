#!/bin/bash
# Compiles every shader of the game once and fails if one does not compile: bash tools/port/all_shaders.sh   (all_shaders.gd alone says "odd 0" even then: the engine reports the error, not the script)
. ~/.dmport/env.sh; D=$(cd "$(dirname "$0")/../.." && pwd); L=$(timeout ${T:-200} xvfb-run -a "$GODOT" --path "$D/godot" --audio-driver Dummy --script "$D/tools/port/all_shaders.gd" 2>&1)
n=$(grep -c "SHADER ERROR" <<< "$L"); grep "SHADER ERROR" <<< "$L" | sort | uniq -c; grep -E "^LOOK|^SHADERS" <<< "$L"; [ $n = 0 ] && grep -q "odd 0" <<< "$L" && echo PASS || { echo "FAIL $n errors"; exit 1; }
