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
