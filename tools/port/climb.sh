#!/bin/bash
# The climb as one strip: bash tools/port/climb.sh <out.jpg> [hour]   twelve sizes from R 2,000 to 60,000 (R="..." for others, up to 600,000 where one leaves the Earth) from the player's camera, size and camera height written in. About 15 minutes in software.
cd "$(dirname "$0")/../.."; OUT=$1; H=${2:-15}; F=""; for r in ${R:-2000 2700 3700 5000 7000 9500 13000 17500 24000 32000 44000 60000}; do SIZE=640x360 LIMIT=240 L=3 bash tools/port/look.sh climb "$r|--hour=$H --r=$r" | cut -c1-70; F="$F $r"; done
python3 -I - "$OUT" $F <<'P'
import sys
from PIL import Image, ImageDraw, ImageFont
out,rs=sys.argv[1],[int(x) for x in sys.argv[2:]]; w,h=560,315; S=Image.new('RGB',(3*w,-(-len(rs)//3)*h)); d=ImageDraw.Draw(S); f=ImageFont.load_default(20)
for i,r in enumerate(rs):
    x,y=i%3*w,i//3*h
    try: S.paste(Image.open(f'tools/dev/out/climb_{r}.png').convert('RGB').resize((w,h)),(x,y))
    except FileNotFoundError: pass
    d.text((x+10,y+8),f'R {r:,} m   eye {2.36*r/1000:.0f} km',fill='white',font=f,stroke_width=2,stroke_fill='black')
S.save(out,quality=76)
P
#!/bin/bash
# The climb as one strip: bash tools/port/climb.sh <out.jpg> [hour]   twelve sizes from R 2,000 to 60,000 from the player's camera, size and camera height written in. About 15 minutes in software.
cd "$(dirname "$0")/../.."; OUT=$1; H=${2:-15}; F=""; for r in 2000 2700 3700 5000 7000 9500 13000 17500 24000 32000 44000 60000; do SIZE=640x360 LIMIT=240 L=3 bash tools/port/look.sh climb "$r|--hour=$H --r=$r" | cut -c1-70; F="$F $r"; done
python3 -I - "$OUT" $F <<'P'
import sys
from PIL import Image, ImageDraw, ImageFont
out,rs=sys.argv[1],[int(x) for x in sys.argv[2:]]; gone=0; w,h=560,315; S=Image.new('RGB',(3*w,4*h)); d=ImageDraw.Draw(S); f=ImageFont.load_default(20)
for i,r in enumerate(rs):
    x,y=i%3*w,i//3*h
    try: S.paste(Image.open(f'tools/dev/out/climb_{r}.png').convert('RGB').resize((w,h)),(x,y))
    except FileNotFoundError: print(f'FAIL R {r}: no picture'); gone=1
    d.text((x+10,y+8),f'R {r:,} m   eye {2.36*r/1000:.0f} km',fill='white',font=f,stroke_width=2,stroke_fill='black')
S.save(out,quality=76); sys.exit(gone)
P
