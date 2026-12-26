# How large each shader becomes when every function is written out where it is called, as Godot keeps it in main memory for every variant (docs/PORT_SPEED.md): python3 tools/port/shadersize.py [name]
#   Words of the text, not bytes: for the order and for before against after. With a name: the functions of that shader that weigh most (own words x places).
import re, sys, os, glob
R = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../godot/')
def text(p, seen, defs):
    if p in seen: return ''
    seen.add(p); s = open(p, encoding='utf8').read(); s = re.sub(r'/\*.*?\*/', ' ', s, flags=re.S); s = re.sub(r'//[^\n]*', '', s).replace('\\\n', ' '); out = []; on = [True]
    for l in s.split('\n'):
        t = l.strip()
        if m := re.match(r'#include\s+"([^"]+)"', t):
            if all(on): q = m[1]; q = R + q[6:] if q.startswith('res://') else os.path.join(os.path.dirname(p), q); out.append(text(q, seen, defs))
        elif m := re.match(r'#define\s+(\w+)(\(([^)]*)\))?\s*(.*)', t):
            if all(on): defs[m[1]] = (None if m[2] is None else [a.strip() for a in m[3].split(',')], m[4])
        elif m := re.match(r'#ifdef\s+(\w+)', t): on.append(m[1] in defs)
        elif m := re.match(r'#ifndef\s+(\w+)', t): on.append(m[1] not in defs)
        elif t.startswith('#if'): on.append(True)
        elif t.startswith(('#else', '#elif')): on[-1] = not on[-1]
        elif t.startswith('#endif'): on.pop()
        elif t.startswith('#'): pass
        elif all(on): out.append(l)
    return '\n'.join(out)
def spread(s, defs, deep=0):
    if deep > 5: return s
    for k, (a, b) in defs.items():
        if a is None: s = re.sub(r'\b' + k + r'\b', lambda m: b, s) if b else s
        else: s = re.sub(r'\b' + k + r'\(([^()]*(?:\([^()]*\)[^()]*)*)\)', lambda m: ' ' + b + ' ' + m[1] + ' ', s)
    return s
W = re.compile(r'[A-Za-z_]\w*|\d[\w.]*|[-+*/%<>=!&|?]+')
def size(p):
    defs = {}; s = spread(spread(text(p, set(), defs), defs), defs); f = {}
    for m in re.finditer(r'\b(?:void|float|int|uint|bool|[iub]?vec[234]|mat[234])\s+(\w+)\s*\([^;{}]*\)\s*\{', s):
        i = m.end(); d = 1
        while d and i < len(s): d += {'{': 1, '}': -1}.get(s[i], 0); i += 1
        f.setdefault(m[1], []).append(s[m.end():i - 1])
    body = {k: W.findall(' '.join(v)) for k, v in f.items()}; memo = {}
    def cost(k, path=()):
        if k in path: return 0
        if k not in memo: memo[k] = len(body[k]) + sum(cost(w, path + (k,)) for w in body[k] if w in body and w != k)
        return memo[k]
    places = {}
    def walk(k, path=()):
        if k in path: return
        places[k] = places.get(k, 0) + 1
        for w in body[k]:
            if w in body and w != k: walk(w, path + (k,))
    top = [k for k in ('vertex', 'fragment', 'light') if k in body]
    if len(sys.argv) > 1 and sum(cost(k) for k in top) < 3e6:
        for k in top: walk(k)
    return {k: cost(k) for k in top}, sorted(((len(body[k]) * n, n, len(body[k]), k) for k, n in places.items()), reverse=True)
r = []
for p in glob.glob(R + 'shaders/**/*.gdshader', recursive=True):
    n = os.path.relpath(p, R + 'shaders')
    if len(sys.argv) > 1 and sys.argv[1] not in n: continue
    c, parts = size(p); r.append((sum(c.values()), n, c, parts))
r.sort(reverse=True); t = sum(x[0] for x in r); print(f'{len(r)} shaders, {t} words written out')
for a, n, c, parts in r[:40]:
    print(f'{a:8} {100 * a / t:5.1f} %  {n}  ' + ', '.join(f'{k} {v}' for k, v in c.items()))
    if len(sys.argv) > 1: print('\n'.join(f'            {w:7} = {m} places x {o}  {k}' for w, m, o, k in parts[:14]))
