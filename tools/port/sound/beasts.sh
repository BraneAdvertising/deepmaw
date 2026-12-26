#!/bin/bash
# The same spoken line as six monsters, one after the other: bash tools/port/sound/beasts.sh OUTDIR   -> docs/art/port/sound_45_monster_voices.ogg and .txt
cd "$(dirname "$0")/../../.."; . ~/.dmport/env.sh; O=$(realpath -m "${1:-/tmp/dm_beasts}"); mkdir -p "$O"; dotnet build godot/test/sound >/dev/null
ffmpeg -v error -y -i tools/snd_src/free/say_1.ogg -ac 1 -ar 48000 -c:a pcm_s16le "$O/in.wav"; dotnet run --no-build --project godot/test/sound speech "$O/in.wav" "$O"
F=docs/art/port/sound_45_monster_voices; : > "$O/l"; echo "The same line, said by six monsters (game/Audio, core/Sound/BeastVoice.cs); worked out live, no recordings but the line itself (CC0, snd/LICENSES.md, say_1)." > $F.txt; t=0
while read n s; do echo "file '$O/$n.wav'" >> "$O/l"; d=$(ffprobe -v error -show_entries format=duration -of csv=p=0 "$O/$n.wav"); printf '%4.1f s  %s\n' $t "$s" >> $F.txt; t=$(python3 -c "print($t+$d)"); done <<'L'
ferrox4 FERROX, R 4 (about 9 m tall)
skritch0.4 SKRITCH, R 0.4 (as high as a table)
deepmaw1 DEEPMAW, R 1 (a little taller than a person)
deepmaw20 DEEPMAW, R 20 (above the roofs; the town begins to answer)
deepmaw100 DEEPMAW, R 100 (above the towers; the town answers late)
gormaul20 GORMAUL, R 20
L
ffmpeg -v error -y -f concat -safe 0 -i "$O/l" -map_metadata -1 -ar 48000 -c:a libvorbis -q:a 5 $F.ogg; cat $F.txt; ffmpeg -nostats -hide_banner -i $F.ogg -af ebur128=peak=true:framelog=quiet -f null - 2>&1 | grep -E " I:|Peak:|Duration"
