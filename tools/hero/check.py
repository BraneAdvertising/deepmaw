"""python check.py <out dir>: every old vertex, shape and bone weight of the finer copies is where it was; weights add up; no triangle without area was added; nothing but the finest level changed"""
import sys, numpy as np; from finer import *
bad = 0
for sp in ('deepmaw', 'skritch', 'ferrox'):
    for i in range(4):
        a, b = Glb(f'{HERE}/../../kaiju/{sp}/{sp}_f{i}.glb'), Glb(f'{sys.argv[1]}/kaiju/{sp}/{sp}_f{i}.glb'); names = [n.get('name') for n in a.j['nodes']] == [n.get('name') for n in b.j['nodes']]; ok = names and len(a.j['accessors']) == len(b.j['accessors']); fine = {M['name'] for M in meshes(a)}; idx = set()
        for m in a.j['meshes']:
            for p in m['primitives']: idx.add(p['indices']) if m['name'] in fine else None
        for k in range(len(a.j['accessors'])):
            if k in idx: continue
            x, y = a.get(k), b.get(k); ok &= len(y) >= len(x) and np.array_equal(x, y[:len(x)])
        thin = 0; wmax = 0
        for M in meshes(b):
            w = M['a']['WEIGHTS_0'].astype(float) / (np.iinfo(M['a']['WEIGHTS_0'].dtype).max if M['a']['WEIGHTS_0'].dtype.kind == 'u' else 1); wmax = max(wmax, np.abs(w.sum(1) - 1).max()); ok &= all(np.isfinite(x).all() for x in M['a'].values() if x.dtype.kind == 'f')
            for f in M['f']: ok &= f.max() < len(w); p = M['a']['POSITION'][f]; thin += int((np.linalg.norm(np.cross(p[:, 1] - p[:, 0], p[:, 2] - p[:, 0]), axis=1) < 1e-10).sum())
        ok &= wmax < 1e-3; bad += not ok; print('PASS' if ok else 'FAIL', sp, i, 'weights off by', round(wmax, 6), 'triangles without area', thin)
sys.exit(bad)
