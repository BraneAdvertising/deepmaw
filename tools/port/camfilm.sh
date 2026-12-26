#!/bin/bash
# The camera judged by eye: bash tools/port/camfilm.sh OUT [R ...]   (build first). One start a size (0.5 8 20 400), each with four films as the player sees them: town (walking and eating by HumanPilot), wall (up to a house, then a turn by 180 degrees), duel, dive (down, up, out).
# THE SET IS FIXED (sizes, places, seed, player), and every film begins at its size again, so that two states can be judged side by side: do not change it. R 400 finds no water to dive in: there d_dive is a walk through the sea.
# Then OUT/R<size>.jpg, a sheet of all pictures, one film after the other. Medium, 640 x 360, two thirds of a second between two pictures (wall: a fifth).
cd "$(dirname "$0")/../.." || exit 1; O=$(realpath -m "${1:?OUT}"); shift; mkdir -p "$O"
for r in ${*:-0.5 8 20 400}; do
  case $r in 0.5) h="2 60";; 100|400) h="0.05 9";; *) h="2 9";; esac
  s="wait 1; at 0 60; play 1.5; roll a_town 12 40; play 8.5; size $r; at 0 60; walk 0; house $h 1.4; roll b_wall 12 12; walk 180; wait 2.6; size $r; at 0 420; powers 2; kin Gormaul; foe 0.95 5 1; roll c_duel 12 40; hunt 8.5; size $r; at deep 6; run on; wait 1; roll d_dive 12 40; key C on; wait 3; key C off; key Space on; wait 3.5; key Space off; wait 2; end"
  T=${T:-1500} MALLOC_ARENA_MAX=2 bash tools/port/play.sh "$O/R$r" "" --quality=medium --win=640x360 --most=9999 --lazy=1 --mode=free --r=$r --seed=7 --pilot=5 --truce=1 "--script=$s" < /dev/null | grep -vE "PLAY (picture|HOUSE|buttons)" | cut -c1-160
done
python3 -I - "$O" <<'P'
import sys, glob, os
from PIL import Image, ImageDraw
for d in sorted(glob.glob(sys.argv[1] + '/R*/')):
    f = sorted(glob.glob(d + '*.jpg')); 
    if not f: continue
    w, h, c = 480, 270, 4; rows = []; names = sorted({os.path.basename(x)[:-7] for x in f})
    for n in names: g = [x for x in f if os.path.basename(x)[:-7] == n]; rows += [g[i:i + c] for i in range(0, len(g), c)]
    S = Image.new('RGB', (c * w, len(rows) * h)); D = ImageDraw.Draw(S)
    for y, r in enumerate(rows):
        for x, p in enumerate(r): S.paste(Image.open(p).convert('RGB').resize((w, h), Image.LANCZOS), (x * w, y * h)); D.text((x * w + 4, y * h + h - 14), os.path.basename(p)[:-4], fill='yellow')
    S.save(d.rstrip('/') + '.jpg', quality=80)
P
