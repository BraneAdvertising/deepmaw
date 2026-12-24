# before / after sheet with labels: python3 pairs.py out.jpg width before1 after1 before2 after2 ... (two pairs to a row)
import sys
from PIL import Image, ImageDraw
out,w=sys.argv[1],int(sys.argv[2]);f=sys.argv[3:];h=w*9//16;g=6
S=Image.new('RGB',(4*w+3*g,-(-len(f)//4)*(h+g)),(90,90,90));d=ImageDraw.Draw(S)
for i,k in enumerate(f):
    x,y=(i%4)*(w+g),(i//4)*(h+g);S.paste(Image.open(k).convert('RGB').resize((w,h),Image.LANCZOS),(x,y));d.rectangle((x,y,x+46,y+13),fill=(0,0,0));d.text((x+4,y+1),'AFTER' if i%2 else 'BEFORE',fill=(255,220,120))
for q in (84,76,68,60,50):
    S.save(out,quality=q)
    import os
    if os.path.getsize(out)<395000: break
print(os.path.getsize(out),q)
