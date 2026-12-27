#!/bin/bash
# The Atomic Breath from the first moment of the charge, at several sizes, through the player's own camera: bash tools/port/breath.sh <dir> [sizes "40 400 10000 100000"] [seconds from the stroke] [scene]   A=more words for the game (--sea, --quality=low ...). One picture each: <dir>/r<size>_<n>.png
. ~/.dmport/env.sh; D=$(realpath -m "$1"); mkdir -p "$D"; T=${3:--2,-0.9,-0.12,0.07,0.25,0.7,1.6,3.2,6,11}; cd "$(dirname "$0")/../.."
for R in ${2:-40 400 10000 100000}; do timeout ${LIMIT:-280} xvfb-run -a "$GODOT" --path godot --audio-driver Dummy res://demo/fx_game.tscn -- --scene=${4:-breath} --r=$R --pic="$D/r$R.png" "--times=$T" --quality=${Q:-high} --size=${S:-480x270} --hour=${H:-15} $A > "$D/r$R.log" 2>&1 & (( ++n % ${JOBS:-2} )) || wait; done; wait
grep -hE "SCRIPT ERROR|SHADER ERROR|Exception|^ERROR|^CHARGE" "$D"/r*.log | sort | uniq -c | head -${L:-12}; ls "$D"/*.png | wc -l
