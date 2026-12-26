#!/bin/bash
# All rule tests of the Godot version with one command, before every merge:  bash tools/port/all.sh [names...]
#   names: only these parts (fight, modes, net_fights ...; `list` shows them). J=3: how many at a time (default: processors less one, at most 4). ENGINE=1: also builds the game and runs the interface's own checks in the engine.
# Needs dotnet: bash tools/port/setup.sh. One line for each part: PASS or FAIL, seconds, checks passed, what it is; under it every line that failed. Whole outputs: tools/port/out/<part>.txt
# Exit code 0: everything passed. A part fails if a check fails, it ends with an error, runs out of time (T=1500 s) or prints no check at all.
#   play and measure are measuring tools without checks (its numbers need eyes): it runs only when it is named, and then ends as "printed no check".
# The programs are found, not listed: every project below godot/test and every tools/port/*_test. A new one is in at once.
cd "$(dirname "$0")/../.."; ROOT=$PWD; [ -f ~/.dmport/env.sh ] && . ~/.dmport/env.sh; command -v dotnet >/dev/null || { echo "FAIL  no dotnet: bash tools/port/setup.sh"; exit 2; }
O=$ROOT/tools/port/out; mkdir -p "$O"; [ "$1" = list ] || rm -f "$O"/*.txt "$O"/*.res
C=$(nproc); J=${J:-$((C > 4 ? 4 : C > 1 ? C - 1 : 1))}; T=${T:-1500}
declare -A PROJ ARGS; NAMES=()
add() { NAMES+=("$1"); PROJ[$1]=$2; ARGS[$1]=$3; }
for p in $(find godot/test tools/port/*_test -name '*.csproj' -not -path '*/obj/*' -not -path '*/bin/*' | sort); do d=$(dirname $p); n=$(basename $d); [ "$d" = godot/test ] && n=core; n=${n%_test}; add $n $p ""
  # a program that has more checks behind a word: a part for each
  if [ $n = net ]; then for a in fights giants houses; do grep -q "args\[0\] == \"$a\"" $d/Program.cs && add net_$a $p $a; done; fi; [ $n = modes ] && add modes_phrases $p phrases; done
[ "$1" = list ] && { printf '%s\n' "${NAMES[@]}"; exit 0; }
if [ $# -gt 0 ]; then for w in "$@"; do [ -n "${PROJ[$w]}" ] || { echo "FAIL  no part called $w (bash tools/port/all.sh list)"; exit 2; }; done; NAMES=("$@"); else k=(); for w in "${NAMES[@]}"; do [ "$w" = play ] || [ "$w" = measure ] || k+=("$w"); done; NAMES=("${k[@]}"); fi
S0=$SECONDS
# 1. one build for all: core is built once, not by several at the same time
L=$(for n in "${NAMES[@]}"; do echo "$ROOT/${PROJ[$n]}"; done | sort -u | paste -sd';')
cat > "$O/all.proj" <<P
<Project><Target Name="All"><MSBuild Projects="$L" Targets="Restore" Properties="Configuration=Release;MSBuildRestoreSessionId=one" /><MSBuild Projects="$L" Targets="Build" Properties="Configuration=Release" BuildInParallel="true" /></Target></Project>
P
if ! dotnet msbuild "$O/all.proj" -t:All -m:$J -nologo -v:quiet -clp:ErrorsOnly > "$O/build.txt" 2>&1; then echo "FAIL  build  $((SECONDS - S0)) s"; grep -E "error" "$O/build.txt" | sort -u | head -20 | cut -c1-300; exit 1; fi
echo "PASS  build  $((SECONDS - S0)) s"
# 2. the parts
one() { local n=$1 p=$ROOT/${PROJ[$1]} s=$SECONDS f=$O/$1.txt r good bad; local dll=$(ls -t "$(dirname $p)"/bin/Release/net*/"$(basename $p .csproj)".dll 2>/dev/null | head -1)
  { ( cd "$ROOT" && exec timeout $T dotnet "$dll" ${ARGS[$n]} ) > "$f" 2>&1; r=$?; } 2>/dev/null; good=$(grep -cE '^ *(PASS|ok)\b' "$f"); bad=$(grep -cE '^ *FAIL|Unhandled exception' "$f"); local w=PASS why=""
  if [ $r = 124 ]; then w=FAIL; why="stopped after $T s"; elif [ $r != 0 ] || [ $bad != 0 ]; then w=FAIL; why="exit code $r"; elif [ $good = 0 ]; then w=FAIL; why="printed no check"; fi
  { printf '%s  %-12s %4d s  %3d passed  %s\n' $w $n $((SECONDS - s)) $good "$why"; [ $w = FAIL ] && grep -E '^ *FAIL|Unhandled exception' "$f" | head -12 | cut -c1-400 | sed 's/^/        /'; } > "$f.res"; cat "$f.res"; }
ALONE=" core perf scale "   # they measure time: one after the other, at the end
for n in "${NAMES[@]}"; do [[ "$ALONE" == *" $n "* ]] && continue; while [ $(jobs -rp | wc -l) -ge $J ]; do wait -n; done; one $n & done; wait
for n in "${NAMES[@]}"; do [[ "$ALONE" == *" $n "* ]] && one $n; done
if [ -n "$ENGINE" ]; then s=$SECONDS; f=$O/engine.txt; { dotnet build godot/DEEPMAW.csproj -nologo -v:quiet && { "$GODOT" --headless --path godot --import; timeout $T xvfb-run -a "$GODOT" --path godot --audio-driver Dummy res://demo/ui.tscn -- --test; }; } > "$f" 2>&1; r=$?; good=$(grep -cE '^ *(PASS|ok)\b' "$f"); if [ $r = 0 ] && [ $good -gt 0 ] && ! grep -qE '^ *FAIL|SCRIPT ERROR|Unhandled' "$f"; then w=PASS; else w=FAIL; fi; { printf '%s  %-12s %4d s  %3d passed  exit code %d\n' $w engine_ui $((SECONDS - s)) $good $r; [ $w = FAIL ] && grep -E '^ *FAIL|SCRIPT ERROR|error CS|Unhandled' "$f" | sort -u | head -12 | cut -c1-400 | sed 's/^/        /'; } > "$f.res"; cat "$f.res"; fi
B=$(cat "$O"/*.res | grep -c '^FAIL'); A=$(cat "$O"/*.res | grep -cE '^(PASS|FAIL)'); [ $A = ${#NAMES[@]} ] || [ -n "$ENGINE" -a $A -gt 0 ] || B=$((B + 1))   # a part without a result, or no part at all, is a failure
echo "$([ $B = 0 ] && echo PASS || echo FAIL)  all: $((A - B)) of $A parts, $((SECONDS - S0)) s, $(git rev-parse --short HEAD)$(git diff --quiet HEAD -- godot tools/port 2>/dev/null || echo ' with changes')"
[ $B = 0 ]
