#!/bin/bash
# What a picture of the Godot build costs at fixed places: bash tools/port/budget.sh [place ...]   (beach walk street houses town isles under fight rain clouds battle; without a name: all; from high up: over30 over60 sea60 sea100 sea150)
#   LEVEL=high SIZE=1920x1080 OUT=folder(pictures and raw lines) ; WRITE=1 puts the tables into docs/PORT_BUDGET.md between its marks. Needs tools/port/setup.sh once.
. ~/.dmport/env.sh; cd "$(dirname "$0")/../.."; O=${OUT:-tools/dev/out/budget}; mkdir -p "$O"; O=$(realpath "$O"); P=godot
(cd $P && dotnet build -v q 2>&1 | grep -E "error|rror\(s\)" | sort -u | head -5)
H=$(git ls-files -s godot | grep -E '\.import$|\.(png|jpg|svg|ttf|webp|glb|hdr|ogg|wav)$' | md5sum)   # as in shot.sh: what came with a merge is imported first
[ "$(cat "$P/.godot/imported.md5" 2>/dev/null)" = "$H" ] || { "$GODOT" --headless --path "$P" --import >/dev/null 2>&1; echo "$H" > "$P/.godot/imported.md5"; }
S="$*"; [ -n "$S" ] || S="beach walk street houses town isles giant under fight rain clouds battle"
for s in $S; do
  timeout ${T:-900} xvfb-run -a -s "-screen 0 1920x1080x24" "$GODOT" --path $P --audio-driver Dummy --fixed-fps 15 res://demo/budget.tscn -- --spot=$s --quality=${LEVEL:-high} --size=${SIZE:-1920x1080} --pic="$O/$s.jpg" --play=${PLAY:-20} >"$O/$s.log" 2>&1   # it ends itself with a kill: closing the engine takes long
  grep "^FAIL" "$O/$s.log"; grep -q "^TIME" "$O/$s.log" || { echo "FAIL $s: no result, see $O/$s.log"; grep -m3 -E "ERROR|Exception" "$O/$s.log"; }
done
python3 -I tools/port/budget_table.py "$O" ${WRITE:+docs/PORT_BUDGET.md}
#!/bin/bash
# What a picture of the Godot build costs at fixed places: bash tools/port/budget.sh [place ...]   (beach walk street houses town isles under fight rain clouds battle; without a name: all; from high up: over30 over60 sea60 sea100 sea150)
#   LEVEL=high SIZE=1920x1080 OUT=folder(pictures and raw lines) ; WRITE=1 puts the tables into docs/PORT_BUDGET.md between its marks. Needs tools/port/setup.sh once.
. ~/.dmport/env.sh; cd "$(dirname "$0")/../.."; O=${OUT:-tools/dev/out/budget}; mkdir -p "$O"; O=$(realpath "$O"); P=godot
(cd $P && dotnet build -v q 2>&1 | grep -E "error|rror\(s\)" | sort -u | head -5)
H=$(git ls-files -s godot | grep -E '\.import$|\.(png|jpg|svg|ttf|webp|glb|hdr|ogg|wav)$' | md5sum)   # as in shot.sh: what came with a merge is imported first
[ "$(cat "$P/.godot/imported.md5" 2>/dev/null)" = "$H" ] || { "$GODOT" --headless --path "$P" --import >/dev/null 2>&1; echo "$H" > "$P/.godot/imported.md5"; }
S="$*"; [ -n "$S" ] || S="beach walk street houses town isles giant under fight rain clouds battle"
for s in $S; do
  timeout ${T:-900} xvfb-run -a -s "-screen 0 1920x1080x24" "$GODOT" --path $P --audio-driver Dummy --fixed-fps 15 res://demo/budget.tscn -- --spot=$s --quality=${LEVEL:-high} --size=${SIZE:-1920x1080} --pic="$O/$s.jpg" --play=${PLAY:-20} >"$O/$s.log" 2>&1   # it ends itself with a kill: closing the engine takes long
  grep "^FAIL" "$O/$s.log" && bad=1; grep -q "^TIME" "$O/$s.log" || { echo "FAIL $s: no result, see $O/$s.log"; bad=1; grep -m3 -E "ERROR|Exception" "$O/$s.log"; }
done
python3 -I tools/port/budget_table.py "$O" ${WRITE:+docs/PORT_BUDGET.md} && [ -z "$bad" ]
