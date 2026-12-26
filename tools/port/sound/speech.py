"""How well speech survives the plain voice and the radio: python3 -I tools/port/sound/speech.py OUTDIR      needs numpy, ffmpeg, dotnet
   Runs the four CC0 lines through core/Sound/Speaking.cs (test/sound speech) and compares the envelopes of 15 bands over 0.4 s with the original (after STOI, Taal et al. 2011; our own short version, the offset is looked for in every second,
   because the line makes up for lost time in the pauses). 1 is untouched; by that paper's curves about 0.7 and more is nearly always understood. No ears were asked.
   plain10, 35, 75: that many hundredths of its reach away; radio1, 4, 18: that many times the reach"""
import os,wave,subprocess,numpy as np,sys
def rd(f):
    w=wave.open(f); a=np.frombuffer(w.readframes(w.getnframes()),np.int16).reshape(-1,w.getnchannels())/32768; return a,w.getframerate()
def rs(x,a,b=10000): t=np.arange(int(len(x)*b/a))*a/b; return np.interp(t,np.arange(len(x)),np.convolve(x,np.sinc(np.arange(-24,25)*b/a)*np.hanning(49)*b/a,'same'))
def env(x):
    n=256; h=128; w=np.hanning(n); f=np.array([np.abs(np.fft.rfft(w*x[i:i+n]))**2 for i in range(0,len(x)-n,h)]); fr=np.fft.rfftfreq(n,1e-4); c=[150*2**(k/3) for k in range(15)]
    return np.sqrt(np.array([f[:,(fr>=q/2**(1/6))&(fr<q*2**(1/6))].sum(1) if ((fr>=q/2**(1/6))&(fr<q*2**(1/6))).any() else f[:,np.argmin(abs(fr-q))] for q in c]))
def stoi(X,Y,N=30):
    loud=X.sum(0); ok=loud>loud.max()*10**(-40/20); X=X[:,ok]; Y=Y[:,ok]; r=[]
    for m in range(N,X.shape[1]):
        a=X[:,m-N:m]; b=Y[:,m-N:m]; b=np.minimum(b*(np.linalg.norm(a,axis=1)/(np.linalg.norm(b,axis=1)+1e-9))[:,None],a*(1+10**(15/20))); a=a-a.mean(1,keepdims=True); b=b-b.mean(1,keepdims=True); r.append(((a*b).sum(1)/(np.linalg.norm(a,axis=1)*np.linalg.norm(b,axis=1)+1e-9)))
    return np.array(r)
H=os.path.dirname(os.path.abspath(__file__)); D=os.path.abspath(sys.argv[1]); R=os.path.join(H,'..','..','..'); T={}
for k in range(1,5):
    o=f'{D}/{k}'; os.makedirs(o,exist_ok=True); subprocess.run(['ffmpeg','-v','error','-y','-i',f'{R}/tools/snd_src/free/say_{k}.ogg','-ac','1','-ar','48000','-c:a','pcm_s16le',f'{o}/in.wav'],check=True); subprocess.run(['dotnet','run','--no-build','--project',f'{R}/godot/test/sound','speech',f'{o}/in.wav',o],check=True)
    x,sx=rd(f'{o}/in.wav'); X=env(rs(x[:,0],sx)); X=np.pad(X,((0,0),(0,8)))
    for n in ('plain10','plain35','plain75','radio1','radio4','radio18'):
        y,sy=rd(f'{o}/{n}.wav'); Ys=[np.pad(env(rs(np.concatenate([np.zeros(e),y[:,0]]),sy)),((0,0),(8,60))) for e in (0,77,154,231)]; q=[]   # quarters of a window
        for a in range(0,X.shape[1]-78,39):
            if X[:,a:a+78].max()<X.max()*.05: continue
            q.append(max(stoi(X[:,a:a+78],Y[:,b:b+78]).mean() for Y in Ys for b in range(a,min(a+50,Y.shape[1]-78))))
        z=y[:,0]; T.setdefault(n,[]).append((np.mean(q),20*np.log10(np.sqrt((z**2).mean())+1e-9),20*np.log10(abs(z).max()+1e-9)))
for n,v in T.items(): print(f'{n:9}'+'  '.join(f'{a:.2f}' for a,_,_ in v)+f'   mean {np.mean([a for a,_,_ in v]):.2f}   rms {np.mean([b for _,b,_ in v]):.0f} dBFS, peak {max(c for *_,c in v):.0f}')
