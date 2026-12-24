#!/bin/bash
# Pictures of the story in Godot: bash tools/port/story_shots.sh <dir> <chapter> <marks> [more words for the demo]      marks: newsreel:3,opening:2,play:20 (see game/Story/StoryGame.cs)
. ~/.dmport/env.sh; D=$(realpath -m "$1"); C=$2; M=$3; shift 3; mkdir -p "$D"
timeout ${T:-110} xvfb-run -a "$GODOT" --path "$(dirname "$0")/../../godot" --audio-driver Dummy res://demo/story.tscn -- --shots="$D" --chapter=$C --marks=$M --size=${S:-960x540} "$@" 2>&1 | grep -E "SHOT|READY|ERROR|rror|WARN|Vulkan|   at" | sort | uniq -c | sort -rn | head -${L:-24}
#!/bin/bash
# Pictures of the story in Godot: bash tools/port/story_shots.sh <dir> <chapter> <marks> [more words for the demo]      marks: newsreel:3,opening:2,play:20 (see game/Story/StoryGame.cs)
. ~/.dmport/env.sh; D=$(realpath -m "$1"); C=$2; M=$3; shift 3; mkdir -p "$D"; touch "$D/.since"
timeout ${T:-110} xvfb-run -a "$GODOT" --path "$(dirname "$0")/../../godot" --audio-driver Dummy res://demo/story.tscn -- --shots="$D" --chapter=$C --marks=$M --size=${S:-960x540} "$@" 2>&1 | grep -E "SHOT|READY|ERROR|rror|WARN|Vulkan|   at" | sort | uniq -c | sort -rn | head -${L:-24}
n=$(find "$D" -name "*.png" -newer "$D/.since" | wc -l); w=$(echo "$M" | tr "," "\n" | grep -c .); rm -f "$D/.since"; [ $n -ge $w ] && [ $w -gt 0 ] || { echo "FAIL $n of $w pictures came"; exit 1; }
