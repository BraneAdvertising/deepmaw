import sys,json
for l in sys.stdin:
    l=l.strip()
    if not l.startswith('{'): print(l[:900]); continue
    r=json.loads(l); print(r['t'],r['R'],r['pct'],r.get('shown'),r['mon'],r.get('bm'),r['tgt'],'left n',r['left']['n'],'ne',r['left']['ne'],'big',r['left']['big'],r['left']['bigm'],'E' if r['end'] else '',r['cine'] or '', r.get('big',[])[:2], r.get('x',''))
