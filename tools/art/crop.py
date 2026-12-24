import sys
from PIL import Image, ImageChops
src,dst,out=sys.argv[1],sys.argv[2],int(sys.argv[3])
im=Image.open(src).convert('RGB'); bg=Image.new('RGB',im.size,(255,255,255))
d=ImageChops.difference(im,bg).convert('L').point(lambda v:255 if v>10 else 0); b=d.getbbox()
c=im.crop(b); w,h=c.size; side=int(max(w,h)*1.16)
sq=Image.new('RGB',(side,side),(255,255,255)); sq.paste(c,((side-w)//2,(side-h)//2))
sq.resize((out,out),Image.LANCZOS).save(dst); print(dst,b,side)
