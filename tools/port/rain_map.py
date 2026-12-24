# The map of falling drops: python3 tools/port/rain_map.py -> godot/assets/sky/drops.png. Tiles. For every point the drop it belongs to: r 1 in the middle .. 0 at the edge, g b the way outwards, a when it falls.
import numpy as np
from PIL import Image
N=256; rnd=np.random.default_rng(11); pts=[]
for _ in range(6000):   # discs that do not overlap, round the edges too
    r=rnd.uniform(.035,.085); p=rnd.random(2)
    if all(np.hypot(*(np.abs(p-q[:2])-np.round(np.abs(p-q[:2]))))>r+q[2] for q in pts): pts.append((*p,r,rnd.random()))
y,x=np.mgrid[0:N,0:N]; x=(x+.5)/N; y=(y+.5)/N; o=np.zeros((N,N,4)); o[...,1:3]=.5
for px,py,r,t in pts:
    dx=x-px; dx-=np.round(dx); dy=y-py; dy-=np.round(dy); d=np.hypot(dx,dy); m=d<r
    o[m]=np.stack([1-d/r,dx/np.maximum(d,1e-6)*.5+.5,dy/np.maximum(d,1e-6)*.5+.5,np.full_like(d,t)],-1)[m]
Image.fromarray((o*255+.5).astype('uint8')).save('godot/assets/sky/drops.png'); print(len(pts),'drops')
