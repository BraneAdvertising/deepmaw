#!/bin/bash
# What a whole match costs the processor with everything running: bash tools/port/match.sh [mode:R ...]   (without a name: free:0.4 free:8 duel:5, two at a time)
#   With DOTNET_TC_QuickJitForLoops=0, which is what DEEPMAW.csproj sets in the exported game.
#   MORE=--handles counts, part by part, what is left for the finalizers.
#   PLAY=120 seconds of the match, SEED=7. Raw output in tools/dev/out/match. Runs without a window: the engine's work for the card is not in it (tools/port/budget.sh has that).
. ~/.dmport/env.sh; cd "$(dirname "$0")/../.."; O=tools/dev/out/match; mkdir -p "$O"
E=$(cd godot && dotnet build -v q -p:Optimize=true 2>&1 | grep -E "error [A-Z]+[0-9]+" | sort -u | head -5); [ -z "$E" ] || { echo "$E"; echo "FAIL: it does not build"; exit 1; }   # or the old build would be measured
H=$(git ls-files -s godot | grep -E '\.import$|\.(png|jpg|svg|ttf|webp|glb|hdr|ogg|wav)$' | md5sum)   # as in shot.sh: what came with a merge is imported first
[ "$(cat godot/.godot/imported.md5 2>/dev/null)" = "$H" ] || { "$GODOT" --headless --path godot --import >/dev/null 2>&1; echo "$H" > godot/.godot/imported.md5; }
one() { local m=${1%:*} r=${1#*:} f=$O/$1.log; DOTNET_TC_QuickJitForLoops=0 timeout ${T:-240} "$GODOT" --headless --path godot --audio-driver Dummy res://demo/match.tscn -- --bot --mode=$m --r=$r --seed=${SEED:-7} --play=${PLAY:-120} $MORE >"$f" 2>&1; grep -qE "^MATCH" "$f" || echo "FAIL $1: no result, see $f"; }
S="$*"; [ -n "$S" ] || S="free:0.4 free:8 duel:5"; k=0
for s in $S; do one $s & k=$((k+1)); [ $((k%2)) = 0 ] && wait; done; wait
for s in $S; do echo; grep -E "^MATCH|^  |FAIL|ERROR|Exception" "$O/$s.log" | head -40; done
#!/bin/bash
# What a whole match costs the processor with everything running: bash tools/port/match.sh [mode:R ...]   (without a name: free:0.4 free:8 duel:5, two at a time)
#   With DOTNET_TC_QuickJitForLoops=0, which is what DEEPMAW.csproj sets in the exported game.
#   MORE=--handles counts, part by part, what is left for the finalizers.
#   PLAY=120 seconds of the match, SEED=7. Raw output in tools/dev/out/match. Runs without a window: the engine's work for the card is not in it (tools/port/budget.sh has that).
. ~/.dmport/env.sh; cd "$(dirname "$0")/../.."; O=tools/dev/out/match; mkdir -p "$O"
E=$(cd godot && dotnet build -v q -p:Optimize=true 2>&1 | grep -E "error [A-Z]+[0-9]+" | sort -u | head -5); [ -z "$E" ] || { echo "$E"; echo "FAIL: it does not build"; exit 1; }   # or the old build would be measured
H=$(git ls-files -s godot | grep -E '\.import$|\.(png|jpg|svg|ttf|webp|glb|hdr|ogg|wav)$' | md5sum)   # as in shot.sh: what came with a merge is imported first
[ "$(cat godot/.godot/imported.md5 2>/dev/null)" = "$H" ] || { "$GODOT" --headless --path godot --import >/dev/null 2>&1; echo "$H" > godot/.godot/imported.md5; }
one() { local m=${1%:*} r=${1#*:} f=$O/$1.log; DOTNET_TC_QuickJitForLoops=0 timeout ${T:-240} "$GODOT" --headless --path godot --audio-driver Dummy res://demo/match.tscn -- --bot --mode=$m --r=$r --seed=${SEED:-7} --play=${PLAY:-120} $MORE >"$f" 2>&1; grep -qE "^MATCH" "$f" || echo "FAIL $1: no result, see $f"; }
S="$*"; [ -n "$S" ] || S="free:0.4 free:8 duel:5"; k=0
for s in $S; do one $s & k=$((k+1)); [ $((k%2)) = 0 ] && wait; done; wait
for s in $S; do echo; grep -E "^MATCH|^  |FAIL|ERROR|Exception" "$O/$s.log" | head -40; grep -qE "^MATCH" "$O/$s.log" || bad=1; done; [ -z "$bad" ]
