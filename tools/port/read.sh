#!/bin/bash
# Is the hero read at once? bash tools/port/read.sh <tag> [--only=shade,night] [--sizes=4,20]   (Q=--quality=low)   -> tools/dev/out/read/<tag>_<R>_<place>_<monster>.png and a table (tools/port/read.py): distance in colour of the body from what is behind it, and how much of its outline is lost
cd "$(dirname "$0")/../.."; . ~/.dmport/env.sh; O=$PWD/tools/dev/out/read; T=$1; shift; mkdir -p $O
timeout ${LIMIT:-1500} xvfb-run -a "$GODOT" --path godot --audio-driver Dummy --fixed-fps 12 res://demo/night.tscn -- --read --out=$O/$T ${Q:---quality=high} --size=640x360 --hide=CrowdView "$@" > $O/$T.log 2>&1; grep -E "SHADER|xception|error CS" $O/$T.log | sort | uniq -c | head -5; python3 -I tools/port/read.py $T
