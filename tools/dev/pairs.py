# before / after sheet of gait.js strips: pairs.py out.jpg width oldtag newtag R act...   (every species: old strip, new strip)
import sys,os
from PIL import Image,ImageDraw
out,w,a,b,R=sys.argv[1],int(sys.argv[2]),*sys.argv[3:6];D=os.path.dirname(os.path.abspath(__file__))+'/out/';I=[]
for act in sys.argv[6:]:
    for s in ('deepmaw','ferrox','gormaul','skritch'):
        for t,n in ((a,'before'),(b,'after')):
            f=f'{D}gait_{t}_R{R}_{act}_{s}.jpg'
            if not os.path.exists(f): continue
            i=Image.open(f).convert('RGB');i=i.resize((w,i.height*w//i.width),Image.LANCZOS);ImageDraw.Draw(i).text((6,4),f'{act} {s} R {R} {n}',fill=(255,60,30) if t==a else (20,20,20));I.append(i)
S=Image.new('RGB',(w,sum(i.height for i in I)));y=0
for i in I: S.paste(i,(0,y));y+=i.height
S.save(out,quality=70,optimize=True);print(out,os.path.getsize(out)//1024,'KB')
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
