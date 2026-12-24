#!/bin/bash
# Plays the engine version from its title like a newcomer, with real key and mouse events, and saves a picture every so often: bash tools/port/play.sh <dir> <buttons> [--most=300 --every=20 --skip]
#   LIVE=1: real seconds (needed for Together). --pad: played with a gamepad. --unlock=spawn,beach,wanted: chapters already done. --mode=free --r=60: straight into a match. --win=960x540
#   bash tools/port/play.sh out/duel Hunt,Duel,start      out/ch1 Story,continue      Every run has a save and settings of its own, empty at the start.   T=900 seconds at most
. ~/.dmport/env.sh; D=$(realpath -m "$1"); G=$2; shift 2; mkdir -p "$D"; P="$(dirname "$0")/../../godot"; H=$(cd "$P/.." && git ls-files -s godot | grep -E '\.import$|\.(png|jpg|svg|ttf|webp|glb|hdr|ogg|wav)$' | md5sum)
[ "$(cat "$P/.godot/imported.md5" 2>/dev/null)" = "$H" ] || { "$GODOT" --headless --path "$P" --import >/dev/null 2>&1; echo "$H" > "$P/.godot/imported.md5"; }
export XDG_DATA_HOME=$(mktemp -d); timeout ${T:-900} xvfb-run -a -s "-screen 0 1280x720x24" "$GODOT" --path "$P" --audio-driver Dummy $([ -n "$LIVE" ] || echo --fixed-fps 60) res://demo/play.tscn -- --go=$G --out="$D" "$@" > "$D/log.txt" 2>&1; echo "exit $?" >> "$D/log.txt"; rm -rf "$XDG_DATA_HOME"
grep -E "^PLAY|ERROR|xception|^exit" "$D/log.txt" | cut -c1-220
#!/bin/bash
# Plays the engine version from its title like a newcomer, with real key and mouse events, and saves a picture every so often: bash tools/port/play.sh <dir> <buttons> [--most=300 --every=20 --skip]
#   LIVE=1: real seconds (needed for Together). --pad: played with a gamepad. --unlock=spawn,beach,wanted: chapters already done. --mode=free --r=60: straight into a match. --win=960x540
#   bash tools/port/play.sh out/duel Hunt,Duel,start      out/ch1 Story,continue      Every run has a save and settings of its own, empty at the start.   T=900 seconds at most
. ~/.dmport/env.sh; D=$(realpath -m "$1"); G=$2; shift 2; mkdir -p "$D"; touch "$D/.since"; P="$(dirname "$0")/../../godot"; H=$(cd "$P/.." && git ls-files -s godot | grep -E '\.import$|\.(png|jpg|svg|ttf|webp|glb|hdr|ogg|wav)$' | md5sum)
[ "$(cat "$P/.godot/imported.md5" 2>/dev/null)" = "$H" ] || { "$GODOT" --headless --path "$P" --import >/dev/null 2>&1; echo "$H" > "$P/.godot/imported.md5"; }
export XDG_DATA_HOME=$(mktemp -d); timeout ${T:-900} xvfb-run -a -s "-screen 0 1280x720x24" "$GODOT" --path "$P" --audio-driver Dummy $([ -n "$LIVE" ] || echo --fixed-fps 60) res://demo/play.tscn -- --go=$G --out="$D" "$@" > "$D/log.txt" 2>&1; echo "exit $?" >> "$D/log.txt"; rm -rf "$XDG_DATA_HOME"
grep -E "^PLAY|ERROR|xception|^exit" "$D/log.txt" | cut -c1-220
n=$(find "$D" \( -name "*.png" -o -name "*.jpg" \) -newer "$D/.since" | wc -l); rm -f "$D/.since"; [ $n -gt 0 ] && grep -q "^PLAY" "$D/log.txt" || { echo "FAIL nothing was played: $n pictures"; exit 1; }
