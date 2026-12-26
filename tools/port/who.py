import sys,collections
g=collections.Counter(); st=collections.Counter(); tot=0
for l in open(sys.argv[1]):
    f=l.split(' ',1); w=float(f[0]); tot+=w; fr=[x for x in f[1].split() if not x.startswith('who.so')]
    libs=[]; 
    for x in fr:
        b=x.split(':')[0]
        if not libs or libs[-1]!=b: libs.append(b)
    g[' < '.join(libs[:4])]+=w; st[' < '.join(fr[:9])]+=w
print(f'live {tot/1048576:.0f} MB sampled')
import signal; signal.signal(signal.SIGPIPE, signal.SIG_DFL)
for k,v in g.most_common(14): print(f'{v/1048576:7.0f}  {k}')
print()
for k,v in st.most_common(12): print(f'{v/1048576:7.0f}  {k[:900]}')
