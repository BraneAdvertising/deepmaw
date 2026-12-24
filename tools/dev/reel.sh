#!/bin/bash
# moves filmed in the running game through the player's camera: tools/dev/reel.sh NAME "gormaul 3 walk,run,jump,eat [more options]" ...  -> tools/dev/out/r_NAME_1.jpg ... (acts and options: godot/game/Scale/Reel.cs); Q=high|low another quality; J films at once (one takes 5 to 8 GB of memory here)
cd "$(dirname "$0")/../.."; . ~/.dmport/env.sh; O=$(pwd)/tools/dev/out; mkdir -p $O; T=$1; shift; rm -f $O/r_${T}_*; dotnet build godot/DEEPMAW.csproj -v q 2>&1 | grep -E " error " && exit 1
H=$(git ls-files -s godot | grep -E '\.import$|\.(png|jpg|svg|ttf|webp|glb|hdr|ogg|wav)$' | md5sum); [ "$(cat godot/.godot/imported.md5 2>/dev/null)" = "$H" ] || { "$GODOT" --headless --path godot --import >/dev/null 2>&1; echo "$H" > godot/.godot/imported.md5; }
exec 9>"$O/.one"; flock 9   # one game at a time, whoever films
i=0; for a in "$@"; do i=$((i+1)); echo "$i $a"; done | xargs -P ${J:-1} -L 1 bash -c 'timeout ${L:-600} xvfb-run -a "$GODOT" --path godot --audio-driver Dummy -- --quality='${Q:-medium}' --reel='$O/r_${T}_'$0.png --size=960x540 --who=$1 --r=$2 --acts=$3 ${@:4} > '$O/r_${T}_'$0.log 2>&1; grep -hE "rror|REEL" '$O/r_${T}_'$0.log | sort | uniq -c | head -12'
python3 - $O/r_${T}_*.png <<'P'
import sys
from PIL import Image
for f in sys.argv[1:]: Image.open(f).convert('RGB').resize((1920, int(Image.open(f).height*1920/Image.open(f).width)), Image.LANCZOS).save(f[:-3]+'jpg', quality=84)
P
