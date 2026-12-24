# before/after sheet: ba.py out.jpg "label|a.jpg,b.jpg,..[|x0,y0,x1,y1]" ...   each row a strip; crop in 0..1
import sys
from PIL import Image, ImageDraw
rows=[r.split('|') for r in sys.argv[2:]];w=380;h=238;n=max(len(r[1].split(',')) for r in rows)
S=Image.new('RGB',(n*w,len(rows)*h));d=ImageDraw.Draw(S)
for j,r in enumerate(rows):
    for i,f in enumerate(r[1].split(',')):
        im=Image.open(f).convert('RGB')
        if len(r)>2:
            c=[float(v) for v in r[2].split(',')];im=im.crop((int(c[0]*im.width),int(c[1]*im.height),int(c[2]*im.width),int(c[3]*im.height)))
        S.paste(im.resize((w,h)),(i*w,j*h))
    d.rectangle((0,j*h,8+7*len(r[0]),j*h+15),fill=(0,0,0));d.text((4,j*h+2),r[0],fill=(255,255,255))
q=88
while True:
    S.save(sys.argv[1],quality=q)
    import os
    if os.path.getsize(sys.argv[1])<395000 or q<50: break
    q-=6
