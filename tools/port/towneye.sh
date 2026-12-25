#!/bin/bash
# The eye among houses (docs/PLAY_9.md, 9 and 13): bash tools/port/towneye.sh [folder for the logs]. Six matches of three minutes in the real program, without drawing, from R 2 to 12 on; the test player walks, turns, fights and eats houses. Build the game first. About 6 minutes.
. ~/.dmport/env.sh; cd "$(dirname "$0")/../.."; export D=${1:-$(mktemp -d)}; mkdir -p "$D"
one() { XDG_DATA_HOME=$D/home_$1_$2 timeout -s KILL 400 "$GODOT" --path godot --headless --audio-driver Dummy --fixed-fps 60 -- --play --bot --mode=free --r=$1 --seed=$2 --skill=0.6 --rivals=2 --quality=low --playfor=${SECS:-180} --norehearsal --notranslate --eyelog="$D/$1_$2.csv" > "$D/$1_$2.log" 2>&1; }; export -f one
printf '%s\n' "2 5" "4 7" "4 5" "6 8" "8 7" "12 5" | xargs -P 4 -L 1 bash -c 'one $0 $1' 2> /dev/null
python3 -I tools/port/towneye.py "$D"/*_*.csv
