#!/bin/bash
# Is anything freed while the engine still uses it? bash tools/port/hammer.sh [starts=6] [seconds=40] [mode=free]   Needs a package (tools/port/game.sh): only optimised code shows such faults.
# The packed Linux twin plays without drawing while the garbage collector runs all the time and freed memory is overwritten. Any death is a FAIL.
. ~/.dmport/env.sh; cd "$(dirname "$0")/../.."; X=${EXE:-$PWD/godot/out/build/linux/deepmaw.x86_64}; D=$(mktemp -d); bad=0
grep -rn "\.AddSurfaceFromArrays(" godot/game --include=*.cs | grep -v MeshTools.cs && { echo "FAIL a mesh is made without MeshTools.Surface"; bad=1; }
one() { XDG_DATA_HOME=$D/$1 MALLOC_PERTURB_=221 timeout -s KILL $2 "$X" --headless --audio-driver Dummy -- --play --hammer --mode=$3 --bot --quality=low > $D/$1.log 2>&1; echo $? > $D/$1.exit; }
for i in $(seq 1 ${1:-6}); do one $i ${2:-40} ${3:-free} & [ $((i % ${PAR:-3})) = 0 ] && wait; done 2>/dev/null; wait 2>/dev/null
for i in $(seq 1 ${1:-6}); do e=$(cat $D/$i.exit); if [ $e != 137 ] && [ $e != 0 ] || grep -q "^ERROR" $D/$i.log; then bad=$((bad+1)); echo "start $i: exit $e, $(grep -m1 -A1 '^ERROR' $D/$i.log | tr '\n' ' ' | cut -c1-200)"; cp $D/$i.log godot/out/hammer_$i.log; fi; done; grep -h "WARM" $D/1.log | cut -c1-60; rm -rf $D
[ $bad = 0 ] && echo "HAMMER PASS ${1:-6} starts" || echo "HAMMER FAIL $bad of ${1:-6}"; exit $((bad > 0))
