import sys,os
from PIL import Image,ImageDraw,ImageFont
# A sheet with a word in every picture: python3 -I tools/port/sheet_words.py out.jpg <columns> <width of one> "file|words" ...
out,cols,w=sys.argv[1],int(sys.argv[2]),int(sys.argv[3]);f=[a.split('|',1) for a in sys.argv[4:]];h=w*9//16;S=Image.new('RGB',(cols*w,-(-len(f)//cols)*h));d=ImageDraw.Draw(S);font=ImageFont.load_default(max(14,w//36))
for i,(k,t) in enumerate(f):
    x,y=i%cols*w,i//cols*h
    if os.path.exists(k): S.paste(Image.open(k).convert('RGB').resize((w,h)),(x,y))
    else: t+=' (missing)'; print('missing',k)
    d.text((x+w//60,y+w//80),t,fill='white',font=font,stroke_width=2,stroke_fill='black')
S.save(out,quality=int(os.environ.get('JQ','76')))
