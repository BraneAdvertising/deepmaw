#!/bin/bash
# Is anything freed while the engine still uses it, on the way into a match with friends? bash tools/port/hammer_net.sh [starts=8] [seconds=90] [pair|alone]      PAR=2: how many at once
# Like hammer.sh, but for the working copy: a host and a guest (pair), or Free Play by oneself (alone), without drawing, while the garbage collector runs all the time (--hammer) and freed memory is overwritten.
# Loading takes a guest 40 s and more under the hammer with two pairs at once: below 90 seconds many never play.
# "Leaked unsafe reference" is said by the repaired library when the game closes, not counted here.
# The engine's own C# library shows "Handle is not initialized" here; a packed game has the repaired one (tools/port/keepalive). To test that one: copy the engine's folder, repair GodotSharp/Api/*/GodotSharp.dll in the copy, and give the copy's program as EXE.
. ~/.dmport/env.sh; cd "$(dirname "$0")/../.."; X=${EXE:-$GODOT}; D=$(mktemp -d); N=${1:-8}; T=${2:-90}; W=${3:-pair}; B=$((40000 + RANDOM % 9000)); export MALLOC_PERTURB_=221
run() { XDG_DATA_HOME=$D/data_$1 timeout -k 5 $((T + 90)) "$X" --headless --path godot --audio-driver Dummy --max-fps 60 "${@:2}" --hammer --bot > $D/$1.log 2>&1; echo $? > $D/$1.exit; }
one() {
  if [ $W = alone ]; then run $1.alone -- --play --mode=free --quality=low --playfor=15; return; fi
  O="demo/online_game.tscn -- --auto --port=$((B + $1)) --secs=$T"; run $1.host $O --host --mode=free --players=2 & run $1.guest $O --join=127.0.0.1; wait; }
for i in $(seq $N); do one $i & [ $((i % ${PAR:-2})) = 0 ] && wait; done; wait; bad=0; all=0
for f in $D/*.exit; do n=$(basename $f .exit); L=$D/$n.log; e=$(cat $f); h=$(grep -c "Handle is not" $L); r=$(grep -E "^ERROR|SCRIPT ERROR|Failed loading" $L | grep -vcE "Handle is not|leaked at exit|resources still in use|Leaked unsafe reference"); all=$((all+1)); case $n in *alone) p=$(grep -c "^WARM" $L);; *) p=$(grep -c "^ONLINE.* Play," $L);; esac
  if [ $e != 0 ] || [ $h != 0 ] || [ $r != 0 ] || [ $p = 0 ]; then bad=$((bad+1)); echo "$n: exit $e, broken handles $h, other errors $r$([ $p = 0 ] && echo ", NEVER PLAYED: proves nothing"); $(grep -E "^ERROR|SCRIPT ERROR" $L | grep -vE "eaked at exit|Leaked unsafe" | head -1 | cut -c1-150)"; mkdir -p tools/dev/out/hammer_net; cp $L tools/dev/out/hammer_net/$n.log; fi; done
rm -rf $D; [ $bad = 0 ] && echo "HAMMER NET PASS $all starts ($W)" || echo "HAMMER NET FAIL $bad of $all ($W)"; exit $((bad > 0))
