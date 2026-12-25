#!/bin/bash
# Plays whole fights at R 17, 100 and 700,000 with the real camera, without drawing, and asks how much the eye jumps: bash tools/port/fightarm.sh [folder for the logs]. About 8 minutes: a match that is over does not close the game, the time limit does. Build the game first.
. ~/.dmport/env.sh; cd "$(dirname "$0")/../.."; D=${1:-$(mktemp -d)}; mkdir -p $D
one() { XDG_DATA_HOME=$D/home_$1 timeout -s KILL 500 "$GODOT" --path godot --headless --audio-driver Dummy --fixed-fps 60 -- --play --bot --mode=$2 --r=$1 --skill=0.6 --seed=5 --rivals=2 --truce=0 --rival=1 --quality=low --playfor=$3 --norehearsal --notranslate --eyelog=$D/$1.csv > $D/$1.log 2>&1; }
one 17 duel 150 & one 100 duel 150 & one 700000 free 240 & wait 2>/dev/null
python3 -I tools/port/fightarm.py $D/17.csv $D/100.csv $D/700000.csv
