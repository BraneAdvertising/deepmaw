#!/usr/bin/env python3
"""The shape of the bodies for the rules: capsules on the bones, fitted into the finest mesh of every form (needs numpy).
python3 tools/port/shape.py   writes godot/core/Body/ShapeData.cs. Run it again after a new model."""
import json, struct, os, sys, numpy as np
ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'godot'); SPECIES = ['deepmaw', 'ferrox', 'gormaul', 'skritch']
G = np.random.default_rng(7); D = G.normal(size=(220, 3)); D = np.concatenate([D / np.linalg.norm(D, axis=1)[:, None], np.eye(3), -np.eye(3)])
KEEP = {'head', 'jaw', 'hips', 'spine_1', 'spine_2', 'chest', 'neck_1', 'neck_2'}
def main(n): return n in KEEP or n.split('_')[0] in ('thigh', 'shin', 'foot', 'upperarm', 'forearm', 'hand') or n.startswith('tail_') or n.startswith('x_tail_')

def load(path):
    b = open(path, 'rb').read(); n = struct.unpack('<I', b[12:16])[0]; j = json.loads(b[20:20 + n]); bin = 28 + n; N, A, V = j['nodes'], j['accessors'], j['bufferViews']; J = j['skins'][0]['joints']; up = {c: i for i, x in enumerate(N) for c in x.get('children', [])}
    def depth(i): return 1 + depth(up[i]) if i in up else 0
    order = sorted(J, key=depth)
    def read(a, t, k): v = V[A[a]['bufferView']]; o = bin + v.get('byteOffset', 0) + A[a].get('byteOffset', 0); s = v.get('byteStride', 0) or np.dtype(t).itemsize * k; return np.ndarray((A[a]['count'], k), t, b, o, (s, np.dtype(t).itemsize)).copy()
    P, B, seen = [], [], set()
    for x in N:
        e = x.get('extras', {})
        if 'mesh' not in x or e.get('lod') != 0 or not e.get('initiallyVisible', True): continue
        for p in j['meshes'][x['mesh']]['primitives']:
            q = p['attributes']
            if q['POSITION'] in seen: continue
            seen.add(q['POSITION']); P.append(read(q['POSITION'], '<f4', 3)); w = read(q['WEIGHTS_0'], '<u2', 4); B.append(read(q['JOINTS_0'], 'u1', 4)[np.arange(len(w)), w.argmax(1)])
    t = lambda i: np.array(N[i].get('translation', [0, 0, 0]), float)
    names = [N[i]['name'] for i in order]; par = [order.index(up[i]) if i in up and up[i] in order else -1 for i in order]; rest = [t(i) for i in order]; at = []
    for i, r in enumerate(rest): at.append(r + (at[par[i]] if par[i] >= 0 else 0))
    mouth = next(t(i) for i, x in enumerate(N) if x.get('name') == 'anchor_mouth'); return names, par, rest, np.array(at), mouth, np.concatenate(P).astype(float), np.array([order.index(J[k]) for k in np.concatenate(B)])

def away(v, a, b):
    d = b - a; t = np.clip((v - a) @ d / max(d @ d, 1e-9), 0, 1); return np.linalg.norm(v - a - t[:, None] * d, axis=1)
def fit(v, most):
    if len(v) > 900: v = v[G.choice(len(v), 900, replace=False)]
    top = (v @ D.T).max(0); far = np.full(len(v), 9.0); out = []; lo, hi = v.min(0), v.max(0)
    def room(a, b): return min((top - D @ a).min(), (top - D @ b).min())
    def cost(a, b):
        r = room(a, b)
        return (9e9, 0) if r < 0.004 else ((np.minimum(far, np.maximum(0, away(v, a, b) - r)) ** 2).mean() - 2e-5 * r, r)
    while len(out) < most:
        best = (9e9, None, None, 0)
        for start in range(90):
            a, b = (v[G.integers(len(v))] * 0.7 + v.mean(0) * 0.3 for _ in range(2)); c, r = cost(a, b)
            if c < best[0]: best = (c, a, b, r)
        size = 0.25 * np.linalg.norm(hi - lo)
        for k in range(700):
            s = size * 0.995 ** k; a, b = best[1] + G.normal(size=3) * s * (k % 3 != 1), best[2] + G.normal(size=3) * s * (k % 3 != 2); c, r = cost(a, b)
            if c < best[0]: best = (c, a, b, r)
        _, a, b, r = best; out.append((a, b, r)); far = np.minimum(far, np.maximum(0, away(v, a, b) - r))
        if np.quantile(far, 0.97) < 0.03: break
    return out, float(np.quantile(far, 0.99))

def slim(P, a, b, r, wide=0.13, slack=0.025):
    # the fit works with the convex hull of a bone's part: where the mesh is hollow (between crest and jaw, along an arm) the capsule must not stand out of it. In every direction there has to be mesh at least as far out as its skin
    least = r
    for t in np.linspace(0, 1, 5):
        v = P - (a + (b - a) * t); v = v[(v * v).sum(1) < (r + 0.3) ** 2]
        for n in D[:120]:
            h = v @ n; near = h[(v * v).sum(1) - h * h < wide ** 2]; least = min(least, max(near.max() if len(near) else 0, 0.4 * r) + slack)
    return least

def form(s, f):
    names, par, rest, at, mouth, P, B = load(f'{ROOT}/assets/kaiju/{s}_f{f}.glb'); own = []
    for i, n in enumerate(names):
        k = i
        while k >= 0 and not main(names[k]): k = par[k]
        own.append(k)
    # a lure hangs loose, fingers curl: neither is where the resting pose has it
    lure = {i for i, n in enumerate(names) if n.startswith(('x_lure', 'x_finger', 'x_thumb'))}; own = np.array(own); P, B = P[~np.isin(B, list(lure))], B[~np.isin(B, list(lure))]; O = own[B]; caps, worst = [], []
    for i, n in enumerate(names):
        if n.endswith('_R') or not main(n): continue
        v = P[O == i]
        if len(v) < 12: continue
        got, left = fit(v, 4 if n in ('head', 'chest', 'hips', 'spine_1', 'spine_2') else 2 if 'tail' not in n else 1); worst.append((round(left, 3), n))
        for a, b, r in got:
            r = slim(P, a, b, r, *((0.1, 0.01) if n.startswith('forearm') else ()))
            caps.append((i, a - at[i], b - at[i], r))
            if n.endswith('_L'): m = np.array([-1, 1, 1]); caps.append((names.index(n[:-2] + '_R'), (a - at[i]) * m, (b - at[i]) * m, r))
    use = [i for i, n in enumerate(names) if main(n) or n == 'root' or n.split('_')[0] in ('toe', 'claws') or n in ('x_ear_L', 'x_ear_R') or n.startswith('x_lure')]; use = [i for i in use]; assert all(par[i] in use or par[i] < 0 for i in use), [names[i] for i in use if par[i] >= 0 and par[i] not in use]
    num = lambda x: ('%.3f' % x).rstrip('0').rstrip('.').replace('-0.', '-.').lstrip('0') or '0'; text = lambda v: ' '.join('0' if num(x) in ('-', '') else num(x) for x in v)
    print(f'{s}_f{f}: {len(use)} bones, {len(caps)} capsules, mesh left outside up to', sorted(worst)[-4:], flush=True)
    return '|'.join([' '.join(names[i] for i in use), ' '.join(str(use.index(par[i]) if par[i] >= 0 else -1) for i in use), text(np.concatenate([rest[i] for i in use])), text(mouth), ' '.join(str(use.index(c[0])) for c in caps), text(np.concatenate([np.concatenate([c[1], c[2], [c[3]]]) for c in caps]))])

out = ['// Made by tools/port/shape.py from the meshes in assets/kaiju; do not edit.', 'namespace Deepmaw.Core.Body;', '', '/// <summary>Bones and capsules of every form, species after species, four forms each: names | parents | places | mouth | bone of each capsule | its two ends from that bone and its radius (radii of the monster).</summary>', 'static class ShapeData', '{', '    public static readonly string[] Forms =', '    {']
for s in SPECIES:
    for f in range(4): out.append(f'        "{form(s, f)}",')
open(f'{ROOT}/core/Body/ShapeData.cs', 'w').write('\n'.join(out + ['    };', '}']) + '\n')
