#!/bin/bash
# How the eye behaves in town: matches of a minute without a window, played by HumanPilot, the same every time but for the camera.
#   bash tools/port/camtown.sh OUT NAME          build first; environment variables of the shell reach the game, so a switch can be compared:
#   DM_X=1 bash tools/port/camtown.sh OUT new    then: python3 tools/port/camtown.py OUT now new
# SEEDS="5 6 7 8 9"  SIZES="4 8"  P=2 matches at a time (1 GB and one core each)  LEN=60 seconds
cd "$(dirname "$0")/../.." || exit 1; . ~/.dmport/env.sh; export OUT=$(realpath -m "$1") NAME=$2 LEN=${LEN:-60} GODOT
[ -n "$NAME" ] || { echo "usage: camtown.sh OUT NAME"; exit 1; }
one() { d=$OUT/${NAME}_$1_$2; mkdir -p "$d"; h=$(mktemp -d)
  XDG_DATA_HOME=$h MALLOC_ARENA_MAX=2 timeout 1200 nice -n 10 "$GODOT" --headless --path godot --audio-driver Dummy --fixed-fps 60 res://demo/play.tscn -- --go= --out="$d" --mode=free --quality=low --most=9999 --r=$1 --pilot=$2 --seed=$2 "--script=wait 1; at 0 60; play $LEN; end" > "$d/log.txt" 2>&1
  echo "$NAME R $1 seed $2: exit $?"; rm -rf "$h"; }
export -f one
for s in ${SEEDS:-5 6 7 8 9}; do for r in ${SIZES:-4 8}; do echo $r $s; done; done | xargs -P ${P:-2} -L 1 bash -c 'one $0 $1'
