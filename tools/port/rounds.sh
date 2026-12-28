#!/bin/bash
# Does it ever stand still for good? bash tools/port/rounds.sh [starts=4] [cores="1 2 4"]   Title, set-up page, START at once, back to the title, four matches in one start, without drawing, on so many processor cores.
# EXE=<packed Linux twin> plays the package, otherwise the editor's build. Standing still for 240 s (SECS) or any error is a FAIL. Every start prepares the models anew (that is the first start of a player).
. ~/.dmport/env.sh; cd "$(dirname "$0")/../.."; D=$(mktemp -d); bad=0; n=${1:-4}; [ -n "$EXE" ] && X=("$EXE") || X=("$GODOT" --path godot)
for c in ${2:-1 2 4}; do for i in $(seq 1 $n); do
  XDG_DATA_HOME=$D/$c.$i timeout -s KILL ${SECS:-240} taskset -c 0-$((c - 1)) "${X[@]}" --headless --audio-driver Dummy -- --rounds=4 --quality=low > $D/log 2>&1; e=$?
  # every match has to give its models back: version 13 did not, and after five or six matches a typed word had no room and the game crawled (28 December)
  k=$(grep -oE "^READY things from recipes: .* [0-9]+ KB" $D/log | grep -oE "[0-9]+ KB" | awk 'NR==1{a=$1} {b=$1} END{print (NR>1 && b>1.5*a) ? "grows from " a " to " b " KB" : ""}'); [ -z "$k" ] || { echo "FAIL: the store of models $k"; e=9; }
  if [ $e = 0 ] && grep -q "^ROUNDS PASS" $D/log && ! grep -qE "^(ERROR|SCRIPT ERROR)" $D/log; then echo "$c cores, start $i: $(grep '^ROUNDS' $D/log)"; else bad=$((bad + 1)); mkdir -p godot/out; cp $D/log godot/out/rounds_$c.$i.log; echo "$c cores, start $i: FAIL, exit $e, last: $(grep -E '^ROUND|ERROR' $D/log | tail -1 | cut -c1-200)"; fi; rm -rf $D/$c.$i
done; done; rm -rf $D; [ $bad = 0 ] && echo "ROUNDS OK" || { echo "ROUNDS FAIL $bad"; exit 1; }
