#!/bin/bash
# Is anything freed while the engine still uses it? bash tools/port/hammer.sh [starts=6] [seconds=40] [mode=free]   Needs a package (tools/port/game.sh): only optimised code shows such faults.
# The packed Linux twin plays without drawing while the garbage collector runs all the time and freed memory is overwritten. Any death is a FAIL.
. ~/.dmport/env.sh; cd "$(dirname "$0")/../.."; X=${EXE:-$PWD/godot/out/build/linux/deepmaw.x86_64}; D=$(mktemp -d); bad=0
bash tools/port/loose.sh || bad=1
# the engine's mixing thread and the guard against it (mixer.sh; about 1 minute), and that the game still has that guard in every picture
bash tools/port/mixer.sh 24 12 15 || bad=1; grep -q 'if (!bare) { long l0 = .*AudioServer.Lock(); AudioServer.Unlock();' godot/game/Audio/SoundView.cs || { echo "FAIL: the guard for the mixer is gone from SoundView.cs"; bad=1; }
one() { H=$D/all; [ -n "$FRESH" ] && H=$D/$1; XDG_DATA_HOME=$H MALLOC_PERTURB_=221 timeout -s KILL $2 "$X" --headless --audio-driver Dummy -- --play --hammer $([ $3 = story ] && echo --story=${CH:-spawn} || echo --mode=$3) --bot --quality=low > $D/$1.log 2>&1; echo $? > $D/$1.exit; }
# the pictures of the monsters are prepared once for all starts; FRESH=1: anew in each (about 40 s of the time)
[ -n "$FRESH" ] || { XDG_DATA_HOME=$D/all timeout 200 "$X" --headless --audio-driver Dummy -- --play --mode=free --bot --quality=low --playfor=1 >/dev/null 2>&1; }
for i in $(seq 1 ${1:-6}); do one $i ${2:-40} ${3:-free} & [ $((i % ${PAR:-3})) = 0 ] && wait; done 2>/dev/null; wait 2>/dev/null
for i in $(seq 1 ${1:-6}); do e=$(cat $D/$i.exit); if [ $e != 137 ] && [ $e != 0 ] || grep -q "^ERROR" $D/$i.log; then bad=$((bad+1)); echo "start $i: exit $e, $(grep -m1 -A1 '^ERROR' $D/$i.log | tr '\n' ' ' | cut -c1-200)"; cp $D/$i.log godot/out/hammer_$i.log; fi; done; w=$(cat $D/*.log | grep -c "^WARM"); echo "$w of ${1:-6} finished loading"; s=$(cat $D/*.log | grep -cE "^READY [0-9]+ ms, chapter"); rm -rf $D
# a start that never finished loading has proved nothing (24 December: 21 of Survival counted as good and nobody knew whether they played)
[ $w -ge ${1:-6} ] || bad=$((bad+1))
# "--mode=story" is no mode of the game: it opened Free Play and these starts proved nothing about the story (found 27 December); a chapter says its number when it is ready
[ ${3:-free} != story ] || { echo "$s of ${1:-6} were a chapter of the story"; [ $s -ge ${1:-6} ] || bad=$((bad+1)); }
[ $bad = 0 ] && echo "HAMMER PASS ${1:-6} starts" || echo "HAMMER FAIL $bad of ${1:-6}"; exit $((bad > 0))
