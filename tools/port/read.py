import sys,os
import numpy as np
from PIL import Image,ImageFilter
# python3 -I tools/port/read.py <tag> [other tag]: for each place and monster dL (brightness of body less that behind it, CIE L*), dE (whole distance in colour, CIE76) and the share of the outline where the two sides cannot be told apart (dE < 8)
O='tools/dev/out/read/'; tags=sys.argv[1:]; SZ=['0.4','0.6','0.8','1.5','1.7','1.9','4','20','100']; PL=['shade','noon','dusk','night','wetnight','snow','rain','under']
def lab(p):
    a=np.asarray(p.convert('RGB'),float)/255; a=np.where(a<=.04045,a/12.92,((a+.055)/1.055)**2.4)@np.array([[.4124,.2126,.0193],[.3576,.7152,.1192],[.1805,.0722,.9505]])/np.array([.9505,1,1.089]); f=np.where(a>.008856,np.cbrt(a),7.787*a+16/116); return np.stack([116*f[...,1]-16,500*(f[...,0]-f[...,1]),200*(f[...,1]-f[...,2])],-1)
def hide(f):
    # the hide itself: middle brightness, that of its brightest tenth, strength of its colour, hue in degrees
    if not os.path.exists(f+'_mask.png'): return None
    k=np.asarray(Image.open(f+'_mask.png').convert('RGB')).astype(float)-np.asarray(Image.open(f+'.png').convert('RGB')).astype(float); m=(k[:,:,2]-k[:,:,1]>14)&((k[:,:,1]<-2)|(k[:,:,2]>6)); m=np.asarray(Image.fromarray((m*255).astype('uint8')).filter(ImageFilter.MedianFilter(5)).filter(ImageFilter.MinFilter(3)))>0
    if m.sum()<200: return None
    q=lab(Image.open(f+'.png').filter(ImageFilter.GaussianBlur(1.2)))[m]; a,b=q[:,1].mean(),q[:,2].mean(); return q[:,0].mean(),np.percentile(q[:,0],90),np.hypot(a,b),np.degrees(np.arctan2(b,a))%360
def pale(t):
    # A SMALL ONE MAY NOT BE PALER THAN THE SAME MONSTER AT R 4: at night and in rain DEEPMAW came out mint and white twice (light on the hide that suits one size is too much for another). FAIL: middle more than 6, brightest tenth more than 10 of 100 brighter, or DEEPMAW's colour weaker than 0.7 of what it has for its brightness or its hue 25 degrees off
    bad=n=0
    for p in ('noon','night','wetnight'):
        for i,who in enumerate(['DEEPMAW','FERROX','GORMAUL','SKRITCH']):
            r=hide(f'{O}{t}_4_{p}_{i}')
            if r is None: continue
            for s in SZ[:6]:
                h=hide(f'{O}{t}_{s}_{p}_{i}')
                if h is None: continue
                n+=1; w=[]
                if h[0]>r[0]+6: w.append('too bright')
                if h[1]>r[1]+10: w.append('white places')
                if i==0 and h[2]/h[0]<.7*r[2]/r[0]: w.append('colour washed out')
                if i==0 and abs((h[3]-r[3]+180)%360-180)>25: w.append('another hue')
                bad+=bool(w); print(f'{"FAIL" if w else "PASS"}  hide {who:8} {p:8} R {s:4} L {h[0]:3.0f} top {h[1]:3.0f} colour {h[2]:3.0f} hue {h[3]:3.0f}   at R 4: {r[0]:3.0f} {r[1]:3.0f} {r[2]:3.0f} {r[3]:3.0f}   {", ".join(w)}')
    if n: print(f'HIDE {n-bad} passed, {bad} failed')
    return bad
def one(f):
    if not os.path.exists(f+'_mask.png'): return None
    k=np.asarray(Image.open(f+'_mask.png').convert('RGB')).astype(float)-np.asarray(Image.open(f+'.png').convert('RGB')).astype(float); m=(k[:,:,2]-k[:,:,1]>14)&((k[:,:,1]<-2)|(k[:,:,2]>6)); mi=Image.fromarray((m*255).astype('uint8')).filter(ImageFilter.MedianFilter(5)); m=np.asarray(mi)>0
    if m.sum()<400: return None
    big=np.asarray(mi.filter(ImageFilter.MaxFilter(25)))>0; near=np.asarray(mi.filter(ImageFilter.MaxFilter(5)))>0; ring=big&~near; L=lab(Image.open(f+'.png').filter(ImageFilter.GaussianBlur(1.2))); a,b=L[m].mean(0),L[ring].mean(0)
    # along the outline: mean of a small patch inside against one outside
    inn=np.asarray(mi.filter(ImageFilter.MinFilter(9)))>0; skin=m&~inn; out=(np.asarray(mi.filter(ImageFilter.MaxFilter(11)))>0)&~near; T=16; lost=n=0
    for y in range(0,m.shape[0],T):
        for x in range(0,m.shape[1],T):
            s=skin[y:y+T,x:x+T]; o=out[y:y+T,x:x+T]
            if s.sum()<12 or o.sum()<12: continue
            q=L[y:y+T,x:x+T]; n+=1; lost+=np.linalg.norm(q[s].mean(0)-q[o].mean(0))<8
    return a[0]-b[0],np.linalg.norm(a-b),100*lost/max(n,1),a[0]
if __name__=='__main__':
    bad=0
    for t in tags:
        print(f'{t:8} dL / dE / outline lost %     '+'     '.join(['DEEPMAW','FERROX ','GORMAUL','SKRITCH']))
        S=[]
        for p in PL:
            for s in SZ:
                v=[one(f'{O}{t}_{s}_{p}_{i}') for i in range(4)]
                if any(v): S+= [(p,s,i,q) for i,q in enumerate(v) if q]; print(f'{p:8} R {s:4}  '+'   '.join('     none     ' if q is None else f'{q[0]:+4.0f} /{q[1]:3.0f} /{q[2]:3.0f} %' for q in v))
        if S:
            for i,n in enumerate(['DEEPMAW','FERROX','GORMAUL','SKRITCH']): q=[z[3] for z in S if z[2]==i]; print(f'{n}: mean dE {np.mean([z[1] for z in q]):.1f}, outline lost {np.mean([z[2] for z in q]):.0f} %, places with dE under 10: {sum(z[1]<10 for z in q)} of {len(q)}')
        bad+=pale(t)
    sys.exit(bad>0)
