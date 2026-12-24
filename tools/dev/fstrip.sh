#!/bin/bash
# blows as strips, eight pictures each, through the player's camera: tools/dev/fstrip.sh NAME "deepmaw:gormaul:1:chomp,skritch:ferrox:2:sweep:v" [--r=8]   -> tools/dev/out/f_NAME.jpg with time, phase, health and push written on every picture
cd "$(dirname "$0")/../.."; . ~/.dmport/env.sh; O=$(pwd)/tools/dev/out; mkdir -p $O; rm -f $O/f_$1_*.png $O/f_$1.jpg; if dotnet build godot/DEEPMAW.csproj -v q 2>&1 | grep -E " error "; then exit 1; fi; H=$(git ls-files -s godot | grep -E '\.import$|\.(png|jpg|svg|ttf|webp|glb|hdr|ogg|wav)$' | md5sum); [ "$(cat godot/.godot/imported.md5 2>/dev/null)" = "$H" ] || { "$GODOT" --headless --path godot --import >/dev/null 2>&1; echo "$H" > godot/.godot/imported.md5; }
N=$1; L=$2; shift 2
timeout ${T:-500} xvfb-run -a "$GODOT" --path godot --audio-driver Dummy res://demo/fight.tscn -- --list="$L" --out="$O/f_$N" "$@" > $O/f_$N.log 2>&1; grep -E "ERROR|xception|rror:" $O/f_$N.log | sort | uniq -c | head -5; python3 - "$O/f_$N" <<'P'
import sys,re
from PIL import Image,ImageDraw
rows=[l.strip() for l in open(sys.argv[1]+'.log') if l.startswith('STRIP')]; pics=[]
for l in rows:
    p=l.split(';'); h=p[0].split(' ',2); im=Image.open(h[1]).convert('RGB'); d=ImageDraw.Draw(im); w=im.width//(len(p)-2)
    for i,t in enumerate(p[1:-1]):
        for k,s in enumerate(t.split(' | ')): d.text((i*w+5,(im.height-28)+13*k),s,fill=(255,255,120),stroke_width=2,stroke_fill=(0,0,0))
    d.text((5,3),h[2],fill=(255,255,255),stroke_width=2,stroke_fill=(0,0,0)); pics.append(im)
if pics:
    S=Image.new('RGB',(pics[0].width,sum(i.height for i in pics))); y=0
    for i in pics: S.paste(i,(0,y)); y+=i.height
    S=S.resize((int(S.width*0.62),int(S.height*0.62)),Image.LANCZOS); S.save(sys.argv[1]+'.jpg',quality=85); print(sys.argv[1]+'.jpg',len(pics),'rows')
P
