#!/bin/bash
# fights in the running game with town, sea and HUD, as a row of pictures: tools/dev/fgame.sh three|pair|sea|shallows|giant|end [--from=4 --every=0.5 --n=8 ...]   -> tools/dev/out/g_<scene>.jpg
cd "$(dirname "$0")/../.."; . ~/.dmport/env.sh; O=$(pwd)/tools/dev/out; mkdir -p $O; S=$1; shift; rm -f $O/g_${S}_*.png; if dotnet build godot/DEEPMAW.csproj -v q 2>&1 | grep -E " error "; then exit 1; fi
H=$(git ls-files -s godot | grep -E '\.import$|\.(png|jpg|svg|ttf|webp|glb|hdr|ogg|wav)$' | md5sum); [ "$(cat godot/.godot/imported.md5 2>/dev/null)" = "$H" ] || { "$GODOT" --headless --path godot --import >/dev/null 2>&1; echo "$H" > godot/.godot/imported.md5; }
timeout ${T:-560} xvfb-run -a -s "-screen 0 1280x720x24" "$GODOT" --path godot --audio-driver Dummy res://game/start.tscn -- --mode=${MODE:-free} --company=$S --out=$O/g_$S --size=960x540 --bot --norehearsal --notranslate "$@" > $O/g_$S.log 2>&1; grep -E "^AHEAD|^PIC|ERROR|xception" $O/g_$S.log | cut -c1-330 | head -20
python3 - $O/g_$S <<'P'
import sys,glob
from PIL import Image
f=sorted(glob.glob(sys.argv[1]+'_*.png')); p=[Image.open(x).convert('RGB').resize((800,450)) for x in f]
if p:
    c=2; S=Image.new('RGB',(800*c,450*((len(p)+c-1)//c)))
    for i,q in enumerate(p): S.paste(q,(800*(i%c),450*(i//c)))
    S.save(sys.argv[1]+'.jpg',quality=82); print(sys.argv[1]+'.jpg',len(p))
P
