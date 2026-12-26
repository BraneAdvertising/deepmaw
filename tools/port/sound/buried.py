"""Pools what --soundmask printed: python3 -I tools/port/sound/buried.py DIR...   (DIR: *.log of demo/sound_play.tscn -- --scene=town --soundlog --soundmask, one run each of --r=12, 20, 32, 60: the same r gives the same fight)"""
import sys,re,glob
from collections import Counter
for d in sys.argv[1:]:
    T={};by={}
    for f in glob.glob(d+'/*.log'):
        for m in re.finditer(r'^MASK (\S+) (\d+) median (\S+) .*?under -3: (\d+)(?:, mostly by (.*))?',open(f,errors='replace').read(),re.M):
            v=T.setdefault(m[1],[0,0,0]); n=int(m[2]); v[0]+=n; v[1]+=int(m[4]); v[2]+=n*float(m[3]); c=by.setdefault(m[1],Counter())
            for q in (m[5] or '').split(', '):
                if ' ' in q: c[q.split()[0]]+=int(q.split()[1])
    print(d)
    for k in('step.own','bite','chomp','hit','tear'):
        if k in T: v=T[k]; print('  ',k,v[0],f'{100*v[1]/v[0]:.0f}%',f'median {v[2]/v[0]:.1f}',by[k].most_common(9))
