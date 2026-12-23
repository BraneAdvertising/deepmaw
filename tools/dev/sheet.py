import sys,os
from PIL import Image
out,cols,w=sys.argv[1],int(sys.argv[2]),int(sys.argv[3]);f=sys.argv[4:];h=w*9//16
S=Image.new('RGB',(cols*w,-(-len(f)//cols)*h))
for i,k in enumerate(f):
    if not os.path.exists(k): print('missing',k); continue
    S.paste(Image.open(k).convert('RGB').resize((w,h)),((i%cols)*w,(i//cols)*h))
S.save(out,quality=int(os.environ.get('JQ','88')))
