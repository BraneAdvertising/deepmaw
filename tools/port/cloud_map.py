# Makes godot/assets/sky/cloud_map.png, the tiling map of fair-weather clouds seen from above (own work, no source): r cover, g fine lumps. python3 tools/port/cloud_map.py
import numpy as np
from PIL import Image
N=512; rng=np.random.default_rng(12)
def noise(p):   # periodic gradient noise, p cells a side
    a=rng.random((p,p))*2*np.pi; gx,gy=np.cos(a),np.sin(a); t=np.arange(N)/N*p; x,y=np.meshgrid(t,t); i=x.astype(int); j=y.astype(int); fx,fy=x-i,y-j
    def g(di,dj): ii,jj=(i+di)%p,(j+dj)%p; return gx[jj,ii]*(fx-di)+gy[jj,ii]*(fy-dj)
    u=fx**3*(fx*(fx*6-15)+10); v=fy**3*(fy*(fy*6-15)+10); return (g(0,0)*(1-u)+g(1,0)*u)*(1-v)+(g(0,1)*(1-u)+g(1,1)*u)*v
def puff(p,o):   # rounded lumps
    s=0; k=1; w=0
    for i in range(o): s=s+(1-np.abs(noise(p*2**i))*2.2)*k; w+=k; k*=.5
    return s/w
field=noise(3)+.5*noise(6); body=puff(9,5)-.75; r=body*1.5+field*1.1
r=(np.argsort(np.argsort(r.ravel())).reshape(N,N)/(N*N-1.))   # evenly spread: the share covered is the threshold itself
g=puff(24,4); g=(g-g.min())/(g.max()-g.min())
Image.fromarray((np.dstack([r,g,np.zeros_like(r)])*255).astype('uint8')).save('godot/assets/sky/cloud_map.png',optimize=True)
