#!/bin/bash
# The eye while the hero grows from R 30 to 200, at once and three times the growth, in whole matches of Free Play with the real camera, without drawing: bash tools/port/growcam.sh [folder for the logs]. SECS of play each (60). Build the game and import it first. About one minute, four at a time.
. ~/.dmport/env.sh; cd "$(dirname "$0")/../.."; export D=$(realpath -m "${1:-$(mktemp -d)}"); mkdir -p "$D"
one() { n=x$3_r$1_$2; XDG_DATA_HOME=$D/home_$n timeout -s KILL ${LIMIT:-170} "$GODOT" --path godot --headless --audio-driver Dummy --fixed-fps 60 -- --play --bot --mode=free --r=$1 --seed=$2 --growth=$3 --skill=0.6 --rivals=2 --quality=low --playfor=${SECS:-60} --norehearsal --notranslate --eyelog="$D/$n.csv" 2>&1 | head -c 2000000 > "$D/$n.log"; }; export -f one
if [ -n "$RUNS" ]; then echo "$RUNS" | tr , "\n"; else printf '%s\n' "30 5 3" "60 7 3" "60 5 1" "100 5 1"; fi | xargs -P 4 -L 1 bash -c 'one $0 $1 $2' 2> /dev/null
python3 -I tools/port/growcam.py $V "$D"/*.csv
