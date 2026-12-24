#!/bin/bash
# Starts the story as a player has it (no pictures), the test player plays: bash tools/port/story_play.sh <chapter> <seconds> [more words]. Prints READY, WARM and errors.
. ~/.dmport/env.sh; C=$1; N=$2; shift 2; timeout $N xvfb-run -a "$GODOT" --path "$(dirname "$0")/../../godot" --audio-driver Dummy res://demo/story.tscn -- --chapter=$C --size=320x180 --bot "$@" 2>&1 | grep -E "READY|WARM|rror|xcept|at Deepmaw" | sort | uniq -c | head -20
