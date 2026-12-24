#!/usr/bin/env python3
"""Writes one line for each source we use into godot/LICENSES.md (between two marks), from sources.json (filled by fetch.py, which read the licence at its source) and recipes.py."""
import sys; sys.dont_write_bytecode = True
import json, os, re, types
HERE = os.path.dirname(os.path.abspath(__file__)); S = json.load(open(os.path.join(HERE, 'sources.json'))); F = os.path.join(HERE, '../../../godot/LICENSES.md')
from recipes import R
use = {}
for n, r in R.items():
    for k in ([r.get('src', n)] + list(r.get('also', ()))) if r.get('src', n) else []: use.setdefault(k, []).append(n)
rows = []
for k in sorted(use):
    s = S[k]; assert s.get('licence') in ('CC0 1.0', 'CC-BY 4.0'), (k, s.get('licence')); t = re.sub(r'[|\n]', ' ', re.sub(r'^\W*(CC0)?\W*', '', s['title'])).strip() or s['title']
    rows.append('| %s | %s | %s | %s | read %s | %s | one mesh, new UV, colours adjusted, fewer triangles in three levels, new skeleton and swimming clip |' % (t, s['author'], s['link'], s['licence'], s['read'], ', '.join('assets/sea_life/%s.glb' % n for n in use[k])))
A, B = '<!-- sea life: made by tools/port/sea_life/credits.py -->\n', '<!-- end of sea life -->\n'; T = open(F).read()
if A in T: T = T[:T.index(A)] + T[T.index(B) + len(B):]
head = '| item | author | source | licence | version / date | our files | changes |\n|---|---|---|---|---|---|---|\n'
open(F, 'w').write(T.rstrip('\n') + '\n\n' + A + '\n## Sea life\n\nThe files come from the public Objaverse collection, which keeps models of Sketchfab under their own licence; each licence was read again on the page of the model.\n\n' + head + '\n'.join(rows) + '\n' + B); print(len(rows), 'sources')
