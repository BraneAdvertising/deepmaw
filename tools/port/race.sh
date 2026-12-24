#!/bin/bash
# Does the collector's thread get in the way of the main thread? bash tools/port/race.sh [starts=4] [seconds=40]   Needs a package (tools/port/game.sh; EXE= another one). See game/Look/Race.cs. Any death or "Handle is not initialized" is a FAIL.
. ~/.dmport/env.sh; cd "$(dirname "$0")/../.."; X=${EXE:-$PWD/godot/out/build/linux/deepmaw.x86_64}; D=$(mktemp -d); bad=0
XDG_DATA_HOME=$D/all timeout 200 "$X" --headless --audio-driver Dummy -- --play --mode=free --bot --quality=low --playfor=1 >/dev/null 2>&1
for i in $(seq 1 ${1:-4}); do ( XDG_DATA_HOME=$D/all MALLOC_PERTURB_=221 timeout -s KILL ${2:-40} "$X" --headless --audio-driver Dummy -- --play --hammer --race --mode=free --bot --quality=low > $D/$i.log 2>&1; echo $? > $D/$i.exit ) & [ $((i % 4)) = 0 ] && wait; done 2>/dev/null; wait 2>/dev/null
for i in $(seq 1 ${1:-4}); do e=$(cat $D/$i.exit); n=$(grep -c "^ERROR" $D/$i.log); r=$(grep "^RACE" $D/$i.log | tail -1); echo "start $i: exit $e, $n errors, $r"; [ $e = 137 ] && [ $n = 0 ] && [ -n "$r" ] || bad=$((bad+1)); done; rm -rf $D; [ $bad = 0 ] && echo "RACE PASS" || { echo "RACE FAIL $bad"; exit 1; }
