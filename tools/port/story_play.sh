#!/bin/bash
# Starts the story as a player has it (no pictures), the test player plays: bash tools/port/story_play.sh <chapter> <seconds> [more words]. Prints READY, WARM and errors.
. ~/.dmport/env.sh; C=$1; N=$2; shift 2; timeout $N xvfb-run -a "$GODOT" --path "$(dirname "$0")/../../godot" --audio-driver Dummy res://demo/story.tscn -- --chapter=$C --size=320x180 --bot "$@" 2>&1 | grep -E "READY|WARM|rror|xcept|at Deepmaw" | sort | uniq -c | head -20
#!/bin/bash
# Starts the story as a player has it (no pictures), the test player plays: bash tools/port/story_play.sh <chapter> <seconds> [more words]. Prints READY, WARM and errors.
. ~/.dmport/env.sh; C=$1; N=$2; shift 2; L=$(mktemp); timeout $N xvfb-run -a "$GODOT" --path "$(dirname "$0")/../../godot" --audio-driver Dummy res://demo/story.tscn -- --chapter=$C --size=320x180 --bot "$@" > $L 2>&1; grep -E "READY|WARM|rror|xcept|at Deepmaw" $L | sort | uniq -c | head -20
w=$(grep -c "^WARM" $L); e=$(grep -cE "^ERROR|SCRIPT ERROR|xception" $L); [ $w -gt 0 ] || echo "FAIL chapter $C never said it had finished loading (WARM) in $N s"; rm -f $L; [ $w -gt 0 ] && [ $e = 0 ]
