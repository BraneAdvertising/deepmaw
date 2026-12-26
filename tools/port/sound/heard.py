"""How well speech is understood in a recorded match: python3 -I tools/port/sound/heard.py DIR      (DIR of talk.sh)
   As speech.py, but against the whole mix: every second of each line is looked for by itself, within 0.2 s of where the line begins, because the voice makes up for lost time in the pauses.
   To look for the best place flatters a little: compare with a recording without voices (talk.sh DIR --mute=Voices), the floor of this ruler."""
import wave,numpy as np,sys
D=sys.argv[1]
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
a,sr=rd(D+'/talk.wav'); m=a[:,np.argmax((a**2).sum(0))]; h=sr//2
print('rms/peak per 0.5 s:',' '.join(f'{20*np.log10(np.sqrt((m[i:i+h]**2).mean())+1e-6):.0f}/{20*np.log10(abs(m[i:i+h]).max()+1e-6):.0f}' for i in range(0,len(m)-h,h)))
Ys=[env(rs(np.concatenate([np.zeros(e),m]),sr)) for e in (0,int(sr*.0032),int(sr*.0064),int(sr*.0096))]; Y=Ys[0]
for k in range(1,5):
    x,s2=rd(f'{D}/{k}.wav'); X=env(rs(x[:,0],s2)); L=X.shape[1]; c=int([8.6,11.9,15.9,22.2][k-1]/.0128)
    def part(a,lo,hi): return max(((stoi(X[:,a:a+78],V[:,b:b+78]).mean(),b) for V in Ys for b in range(max(0,lo),min(hi,V.shape[1]-78),1)),default=(0,0))
    best=-1; starts=[a for a in range(0,L-78,39) if (X[:,a:a+78].sum(0)>X.sum(0).max()*.04).mean()>.5]   # seconds that are mostly pause are left out
    for o in range(c-150,c+70,4):   # one offset for the line, then each second near it
        q=np.mean([stoi(X[:,a:a+78],Y[:,o+a:o+a+78]).mean() for a in starts if o+a+78<Y.shape[1]] or [0])
        if q>best: best,at=q,o
    v=[part(a,at+a-16,at+a+17)[0] for a in starts]; print(f'line {k}: at {at*.0128:.2f} s, {np.mean(v):.2f}   by the second '+' '.join(f'{z:.2f}' for z in v))
