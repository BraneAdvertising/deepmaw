#!/bin/bash
# Records the sixteen moments of demo/sound.tscn into docs/art/port/sound_<n>_<name>.ogg and prints what was counted and how loud it is.
#   bash tools/port/sound/samples.sh [moment...]      needs tools/port/setup.sh, ffmpeg and xvfb-run; three at a time
cd "$(dirname "$0")/../../../godot"; . ~/.dmport/env.sh; OUT=../docs/art/port; TMP=$(mktemp -d); N=(x beach steps ground roars ray fight collapse under giants dive storm siege voices feet tour score); mkdir -p $OUT
J=([13]=16 [14]=17 [15]=18 [16]=19)   # 13 to 15 are recordings of real matches (demo/sound_play.tscn)
one() { local i=$1 n=$2; xvfb-run -a "$GODOT" --path . --rendering-driver opengl3 --resolution 320x180 --fixed-fps 30 --write-movie "$TMP/$i.avi" demo/sound.tscn -- --moment=$i >"$TMP/$i.log" 2>&1
  grep -E "^MOMENT|^SOUND|ERROR|Exception|WARNING" "$TMP/$i.log" | sort -u | head -8; ffmpeg -v error -y -i "$TMP/$i.avi" -vn -map_metadata -1 -c:a libvorbis -q:a 5 "$OUT/sound_${J[$i]:-$i}_$n.ogg"
  ffmpeg -hide_banner -nostats -i "$OUT/sound_${J[$i]:-$i}_$n.ogg" -af ebur128=peak=true -f null - 2>&1 | awk -v n="$n" '/Summary/{s=1} s&&/I:/{i=$2} s&&/LRA:/{l=$2} s&&/Peak:/{p=$2} END{print "      " n ": " i " LUFS, range " l ", peak " p " dB"}'; }
for i in ${@:-1 2 3 4 5 6 7 8 9 10 11 12 13 14 15 16}; do one $i ${N[$i]} & while [ $(jobs -rp | wc -l) -ge 3 ]; do sleep 0.3; done; done; wait; rm -rf "$TMP"
#!/bin/bash
# Records the sixteen moments of demo/sound.tscn into docs/art/port/sound_<n>_<name>.ogg and prints what was counted and how loud it is.
#   bash tools/port/sound/samples.sh [moment...]      needs tools/port/setup.sh, ffmpeg and xvfb-run; three at a time
cd "$(dirname "$0")/../../../godot"; . ~/.dmport/env.sh; OUT=../docs/art/port; TMP=$(mktemp -d); touch $TMP/.since; N=(x beach steps ground roars ray fight collapse under giants dive storm siege voices feet tour score); mkdir -p $OUT
J=([13]=16 [14]=17 [15]=18 [16]=19)   # 13 to 15 are recordings of real matches (demo/sound_play.tscn)
one() { local i=$1 n=$2; xvfb-run -a "$GODOT" --path . --rendering-driver opengl3 --resolution 320x180 --fixed-fps 30 --write-movie "$TMP/$i.avi" demo/sound.tscn -- --moment=$i >"$TMP/$i.log" 2>&1
  grep -E "^MOMENT|^SOUND|ERROR|Exception|WARNING" "$TMP/$i.log" | sort -u | head -8; ffmpeg -v error -y -i "$TMP/$i.avi" -vn -map_metadata -1 -c:a libvorbis -q:a 5 "$OUT/sound_${J[$i]:-$i}_$n.ogg"
  ffmpeg -hide_banner -nostats -i "$OUT/sound_${J[$i]:-$i}_$n.ogg" -af ebur128=peak=true -f null - 2>&1 | awk -v n="$n" '/Summary/{s=1} s&&/I:/{i=$2} s&&/LRA:/{l=$2} s&&/Peak:/{p=$2} END{print "      " n ": " i " LUFS, range " l ", peak " p " dB"}'; }
for i in ${@:-1 2 3 4 5 6 7 8 9 10 11 12 13 14 15 16}; do one $i ${N[$i]} & while [ $(jobs -rp | wc -l) -ge 3 ]; do sleep 0.3; done; done; wait; bad=0; for i in ${@:-1 2 3 4 5 6 7 8 9 10 11 12 13 14 15 16}; do f=$OUT/sound_${J[$i]:-$i}_${N[$i]}.ogg; [ -s "$f" ] && [ "$f" -nt $TMP/.since ] || { echo "FAIL moment $i: no new sound"; bad=1; }; done; rm -rf "$TMP"; exit $bad
