# one picture out of several strips, one under the other: stack.py out.jpg width in...
import sys
from PIL import Image
w=int(sys.argv[2]);I=[Image.open(f).convert('RGB') for f in sys.argv[3:]];h=[i.height*w//i.width for i in I];S=Image.new('RGB',(w,sum(h)));y=0
for i,k in zip(I,h): S.paste(i.resize((w,k),Image.LANCZOS),(0,y));y+=k
S.save(sys.argv[1],quality=84,optimize=True)
