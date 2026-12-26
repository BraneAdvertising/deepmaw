#!/bin/bash
# The standing round of the play lane, one command:   bash tools/port/round.sh OUT [FILM ...]        (builds and imports by itself; no FILM: all of tools/port/round.txt)
# Films one after the other (each program takes 8 to 12 GB), then numbers two at a time, then OUT/round.jpg, the whole round on ONE sheet, and OUT/pairs/FILM.jpg: this state above, docs/art/port/round (the last state) below.
#   SHORT=1: eight films, for every new state (under 45 minutes is the aim); all of them once or twice a day.
#   ONLY=films|numbers|pairs does one part.   KEEP=1 makes this state the one to compare with next time (copies the strips to docs/art/port/round).   Interrupted? Start it again: finished films are skipped.
cd "$(dirname "$0")/../.." || exit 1; . ~/.dmport/env.sh; O=$(realpath -m "${1:?OUT}"); shift; mkdir -p "$O"; P=${ONLY:-films numbers pairs}; [ -n "$SHORT" ] && [ $# = 0 ] && set -- first town4 town20 duel_Deepmaw meal swim4 isles night; trim() { echo "$1" | sed 's/^ *//;s/ *$//'; }
[ "$ONLY" = pairs ] || (cd godot && dotnet build DEEPMAW.csproj 2>&1 | grep -E " error |Error\(s\)" | sort -u | head -5); [ -f "$O/state" ] || git log -1 --format='%h %cd' --date=format:'%d.%m. %H:%M' > "$O/state"
export MESA_SHADER_CACHE_DIR=${MESA_SHADER_CACHE_DIR:-$HOME/.cache/mesa_$(grep -m1 "model name" /proc/cpuinfo | md5sum | cut -c1-8)}; mkdir -p "$MESA_SHADER_CACHE_DIR"   # machine code of one processor kills the program on another
if [[ $P == *films* ]]; then while IFS='|' read -r n c a s <&3; do
  n=$(trim "$n"); [ -z "$n" ] || [ "${n:0:1}" = "#" ] && continue; [ $# = 0 ] || [[ " $* " == *" $n "* ]] || continue; grep -q "^exit 0" "$O/$n/log.txt" 2>/dev/null && continue
  a=$(trim "$a"); s=$(trim "$s"); go=""; [[ $a == --go=* ]] && { go=${a%% *}; go=${go#--go=}; a=${a#* }; }; rm -rf "${O:?}/$n"; b=$(date +%s); echo "$c" > "$O/$n.cols"
  T=${T:-1500} MALLOC_ARENA_MAX=2 bash tools/port/play.sh "$O/$n" "$go" $a --quality=medium --win=768x432 $([ -n "$s" ] && echo --most=9999) ${s:+"--script=$s"} < /dev/null | grep -vE "PLAY (picture|HOUSE|buttons)|leaked" | cut -c1-200 | tail -4; echo "== $n $(($(date +%s) - b)) s"
done 3< tools/port/round.txt; fi
if [[ $P == *numbers* ]]; then
  W="wait 1; walk 0; wait 4; run on; wait 3.5; end"
  move() { mkdir -p "$O/n/move_$1_$2"; h=$(mktemp -d); XDG_DATA_HOME=$h timeout 600 "$GODOT" --headless --path godot --audio-driver Dummy --fixed-fps 60 res://demo/play.tscn -- --go= --out="$O/n/move_$1_$2" --mode=free --quality=low --most=9999 --who=$1 --r=$2 "--script=$W" > "$O/n/move_$1_$2/log.txt" 2>&1; rm -rf "$h"; }
  export -f move; export O W GODOT; for w in Deepmaw Ferrox Gormaul Skritch; do for r in 0.4 4; do echo $w $r; done; done | xargs -P 2 -L 1 bash -c 'move $0 $1'
  bash tools/port/camtown.sh "$O/n" cam; { cat "$O/state"; python3 tools/port/camtown.py "$O/n" cam; python3 tools/port/round.py feet "$O/n"; } | tee "$O/numbers.txt"
fi
[[ $P == *pairs* ]] && python3 tools/port/round.py pairs "$O" ${KEEP:+keep}; grep -lE "xception|SCRIPT ERROR|^ERROR" "$O"/*/log.txt | sed 's/^/errors in /'; grep -L "^exit 0" "$O"/*/log.txt | sed 's/^/did not end well: /'; true
