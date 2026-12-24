# before / after sheet: python3 tools/dev/ba.py out.jpg width before1 after1 before2 after2 ...   left before, right after
import sys
from PIL import Image
o,w=sys.argv[1],int(sys.argv[2]);f=sys.argv[3:];h=w*9//16;S=Image.new('RGB',(2*w+4,len(f)//2*(h+4)-4),(255,255,255))
for i,k in enumerate(f):S.paste(Image.open(k).convert('RGB').resize((w,h),Image.LANCZOS),((i%2)*(w+4),(i//2)*(h+4)))
q=88
while 1:
    S.save(o,quality=q);import os
    if os.path.getsize(o)<390000 or q<50:break
    q-=4
print(o,S.size,q,os.path.getsize(o))
