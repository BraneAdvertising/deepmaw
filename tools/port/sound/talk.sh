#!/bin/bash
# Somebody of the own team talks, walks off, calls by radio and comes back, in a real match: bash tools/port/sound/talk.sh OUTDIR [more options of the scene: --other --fight --r=20]      needs ffmpeg
# The four spoken lines are CC0 (snd/LICENSES.md, tools/snd_src/free/say_*); they are not in the game.
O=$(realpath -m "${1:-/tmp/dm_talk}"); shift; mkdir -p "$O"; cd "$(dirname "$0")/../../../godot"; . ~/.dmport/env.sh
for i in 1 2 3 4; do ffmpeg -v error -y -i ../tools/snd_src/free/say_$i.ogg -ac 1 -ar 48000 -c:a pcm_s16le "$O/$i.wav"; done
timeout 90 "$GODOT" --headless --path . demo/sound_play.tscn -- --scene=talk --say="$O" --noreef --soundlog --soundfor=${SECS:-30} --soundrec="$O/talk.wav" "$@" > "$O/talk.log" 2>&1; echo "exit $?"
grep -E "^TALK|^SOUND|Exception|ERROR" "$O/talk.log" | cut -c1-160
