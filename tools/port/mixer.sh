#!/bin/bash
# The crash of the engine's mixing thread, without the game: bash tools/port/mixer.sh [starts=24] [at once=12] [seconds=20]   First without the guard of game/Audio/SoundView.cs, then with it. FAIL: a death with the guard.
# Freed memory is overwritten (MALLOC_PERTURB_), so that reading it shows. No death without the guard: the machine was not busy enough, the run says nothing; then more at once. ENG="" FPS=60: at the speed of a player. EXE: another engine.
. ~/.dmport/env.sh; cd "$(dirname "$0")/mixer"; n=${1:-24}; p=${2:-12}; export S=${3:-20} X=${EXE:-$GODOT} E="${ENG---fixed-fps 60}" F=${FPS:-0} D=$(mktemp -d); bad=0
one() { MALLOC_PERTURB_=221 XDG_DATA_HOME="$D/home" timeout -s KILL $((S * 4 + 60)) "$X" --headless --audio-driver Dummy $E --path . -- --secs="$S" --guard="$1" --fps="$F" > "$D/$1.$2" 2>&1; }; export -f one
for g in 0 1; do seq "$n" | xargs -P "$p" -I{} bash -c "one $g {}" 2> /dev/null; dead=$(grep -l "signal 11\|signal 6" "$D/$g".* | wc -l); echo "$([ $g = 1 ] && echo with || echo without) the guard: $dead of $n died, $(cat "$D/$g".* | grep -c DONE) came to the end; $(cat "$D/$g".* | grep DONE | head -1)"; [ $g = 1 ] && bad=$((n - $(cat "$D/$g".* | grep -c DONE))); done   # with the guard every start must come to its end: with a wrong EXE none ran and it still said OK
[ "$bad" = 0 ] && echo "MIXER OK" || { echo "MIXER FAIL"; exit 1; }
