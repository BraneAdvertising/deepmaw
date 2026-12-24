#!/bin/bash
# One picture from the Godot build: bash tools/port/shot.sh <file.png> [--r=8 --after=4 --bot --walk=yaw --hour=17 ] ; SIZE=1600x900 for a larger one ; SCENE=res://demo/x.tscn for another scene
. ~/.dmport/env.sh; F=$(realpath -m "$1"); shift; mkdir -p "$(dirname "$F")"
P="$(dirname "$0")/../../godot"; H=$(cd "$P/.." && git ls-files -s godot | grep -E '\.import$|\.(png|jpg|svg|ttf|webp|glb|hdr|ogg|wav)$' | md5sum)   # fonts, pictures and models that came with a merge are imported first
[ "$(cat "$P/.godot/imported.md5" 2>/dev/null)" = "$H" ] || { "$GODOT" --headless --path "$P" --import >/dev/null 2>&1; echo "$H" > "$P/.godot/imported.md5"; }
P="$(dirname "$0")/../../godot"; H=$(cd "$P/.." && git ls-files -s godot | grep -E '\.import$|\.(png|jpg|svg|ttf|webp|glb|hdr|ogg|wav)$' | md5sum)   # fonts, pictures and models that came with a merge are imported first
[ "$(cat "$P/.godot/imported.md5" 2>/dev/null)" = "$H" ] || { "$GODOT" --headless --path "$P" --import >/dev/null 2>&1; echo "$H" > "$P/.godot/imported.md5"; }
rm -f "$F"; timeout ${T:-90} xvfb-run -a "$GODOT" --path "$(dirname "$0")/../../godot" --audio-driver Dummy $SCENE -- --shot="$F" --size=${SIZE:-960x540} "$@" 2>&1 | grep -vE "^$|Godot Engine|^ +at:" | grep -E "SHOT|FELL|READY|ERROR|rror|WARN|Vulkan" | sort | uniq -c | sort -rn | head -${L:-12}
[ -s "$F" ] || { echo "FAIL no picture came: $F"; exit 1; }
