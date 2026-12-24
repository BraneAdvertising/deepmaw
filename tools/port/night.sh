#!/bin/bash
# Can one read the monsters at night? bash tools/port/night.sh <tag> [--hour=23]   (Q=--quality=low for another level)   -> tools/dev/out/<tag>_<R>_<sky>_old|_new|_mask.png, and for each monster: mean brightness (0..255) of the body, of what is round it, and the darkest tenth
cd "$(dirname "$0")/../.."; . ~/.dmport/env.sh; O=$PWD/tools/dev/out; T=$1; shift; mkdir -p $O; rm -f $O/${T}_*_mask.png
timeout ${LIMIT:-500} xvfb-run -a "$GODOT" --path godot --audio-driver Dummy res://demo/night.tscn -- --out=$O/$T ${Q:---quality=high} --hide=CrowdView,HeadLamps "$@" > $O/$T.log 2>&1; grep -E "ERROR|SHADER|xception" $O/$T.log | sort | uniq -c | head -5
python3 -I - $O/$T <<'P'
import sys,os
from PIL import Image, ImageFilter
import numpy as np
t=sys.argv[1]; names=['DEEPMAW','FERROX','GORMAUL','SKRITCH']; print('R    sky       '+'  '.join(f'{n:>22}' for n in names)+'     body / round it / share of black body')
for r in ('0.4','1.4','8','40'):
    for s in ('clear','rain'):
        f=f'{t}_{r}_{s}'
        if not os.path.exists(f+'_mask.png'): print(r,s,'missing'); continue
        m=np.asarray(Image.open(f+'_mask.png').convert('RGB')).astype(float); m=(m[:,:,0]>110)&(m[:,:,2]>110)&(m[:,:,1]<m[:,:,0]*.72); m=np.asarray(Image.fromarray((m*255).astype('uint8')).filter(ImageFilter.MedianFilter(5)))>0
        ring=(np.asarray(Image.fromarray((m*255).astype('uint8')).filter(ImageFilter.MaxFilter(31)))>0)&~(np.asarray(Image.fromarray((m*255).astype('uint8')).filter(ImageFilter.MaxFilter(5)))>0); w=m.shape[1]; c=[w/2+(i-1.5)*2.35/7.6*w/2/np.tan(np.radians(20))/(16/9) for i in range(4)]; own=np.argmin([abs(np.arange(w)-q) for q in c],0)
        for v in ('old','new'):
            L=np.asarray(Image.open(f'{f}_{v}.png').convert('RGB')).astype(float)@[.2126,.7152,.0722]; out=[]
            for i in range(4): b=m&(own==i)[None,:]; g=ring&(own==i)[None,:]; out.append(f'{L[b].mean():6.0f} /{L[g].mean():4.0f} /{(L[b]<14).mean()*100:3.0f} %' if b.sum()>50 else '      none')
            print(f'{r:4} {s:6}{v} '+'  '.join(f'{q:>22}' for q in out))
P
#!/bin/bash
# Can one read the monsters at night? bash tools/port/night.sh <tag> [--hour=23]   (Q=--quality=low for another level)   -> tools/dev/out/<tag>_<R>_<sky>_old|_new|_mask.png, and for each monster: mean brightness (0..255) of the body, of what is round it, and the darkest tenth
cd "$(dirname "$0")/../.."; . ~/.dmport/env.sh; O=$PWD/tools/dev/out; T=$1; shift; mkdir -p $O; rm -f $O/${T}_*_mask.png
timeout ${LIMIT:-500} xvfb-run -a "$GODOT" --path godot --audio-driver Dummy res://demo/night.tscn -- --out=$O/$T ${Q:---quality=high} --hide=CrowdView,HeadLamps "$@" > $O/$T.log 2>&1; grep -E "ERROR|SHADER|xception" $O/$T.log | sort | uniq -c | head -5
python3 -I - $O/$T <<'P'
import sys,os
from PIL import Image, ImageFilter
import numpy as np
t=sys.argv[1]; gone=0; names=['DEEPMAW','FERROX','GORMAUL','SKRITCH']; print('R    sky       '+'  '.join(f'{n:>22}' for n in names)+'     body / round it / share of black body')
for r in ('0.4','1.4','8','40'):
    for s in ('clear','rain'):
        f=f'{t}_{r}_{s}'
        if not os.path.exists(f+'_mask.png'): print('FAIL',r,s,'missing'); gone=1; continue
        m=np.asarray(Image.open(f+'_mask.png').convert('RGB')).astype(float); m=(m[:,:,0]>110)&(m[:,:,2]>110)&(m[:,:,1]<m[:,:,0]*.72); m=np.asarray(Image.fromarray((m*255).astype('uint8')).filter(ImageFilter.MedianFilter(5)))>0
        ring=(np.asarray(Image.fromarray((m*255).astype('uint8')).filter(ImageFilter.MaxFilter(31)))>0)&~(np.asarray(Image.fromarray((m*255).astype('uint8')).filter(ImageFilter.MaxFilter(5)))>0); w=m.shape[1]; c=[w/2+(i-1.5)*2.35/7.6*w/2/np.tan(np.radians(20))/(16/9) for i in range(4)]; own=np.argmin([abs(np.arange(w)-q) for q in c],0)
        for v in ('old','new'):
            L=np.asarray(Image.open(f'{f}_{v}.png').convert('RGB')).astype(float)@[.2126,.7152,.0722]; out=[]
            for i in range(4): b=m&(own==i)[None,:]; g=ring&(own==i)[None,:]; out.append(f'{L[b].mean():6.0f} /{L[g].mean():4.0f} /{(L[b]<14).mean()*100:3.0f} %' if b.sum()>50 else '      none')
            print(f'{r:4} {s:6}{v} '+'  '.join(f'{q:>22}' for q in out))
sys.exit(gone)
P
