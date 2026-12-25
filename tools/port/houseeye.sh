#!/bin/bash
# The eye among houses for a player with a mouse (play lane's method): bash tools/port/houseeye.sh [folder]   Five seeds at R 4 and 8, one minute each, begun in five streets of the town, without drawing (--script="play 60"). SECS, SEEDS, SIZES. Build the game first. About 6 minutes.
. ~/.dmport/env.sh; cd "$(dirname "$0")/../.."; export D=$(realpath -m "${1:-$(mktemp -d)}"); mkdir -p "$D"
one() { AT=(0,60 60,-40 -80,20 40,140 -60,-120); d="$D/$1_$2"; mkdir -p "$d"; XDG_DATA_HOME=$d/home timeout -s KILL 500 "$GODOT" --path godot --headless --audio-driver Dummy --fixed-fps 60 res://demo/play.tscn -- --go=x --out="$d" --mode=free --r=$1 --seed=$2 --at=${AT[$(($2 % 5))]} --quality=low --norehearsal --notranslate --most=100000 --windows=1 "--script=wait 1; play ${SECS:-60}; end" > "$d/log.txt" 2>&1; }; export -f one
for r in ${SIZES:-4 8}; do for s in ${SEEDS:-3 5 7 11 13}; do echo "$r $s"; done; done | xargs -P 4 -L 1 bash -c 'one $0 $1' 2> /dev/null
python3 -I tools/port/houseeye.py "$D"/*_*/frames.csv
