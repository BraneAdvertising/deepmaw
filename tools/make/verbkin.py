#!/usr/bin/env python3
"""Verbs nobody wrote down: each verb of WordNet 3.1 (npm package wordnet-db 3.1.14) goes up its tree to the nearest one that has a row in Verbs.txt.
usage: python3 -I tools/make/verbkin.py <package/dict> godot/core/Make/Verbs.txt godot/core/Make/Wide/VerbKin.txt   (notice: godot/LICENSES.md)"""
import sys, re
d, verbs, out = sys.argv[1:4]
syn, up = {}, {}
for line in open(d + '/data.verb', encoding='utf-8'):
    if line.startswith('  '): continue
    f = line.split('|')[0].split(); n = int(f[3], 16); syn[f[0]] = [f[4 + 2 * i].lower().replace('_', ' ') for i in range(n)]
    k = 4 + 2 * n; up[f[0]] = [f[k + 2 + 4 * i] for i in range(int(f[k])) if f[k + 1 + 4 * i] == '@']
index = {}
for line in open(d + '/index.verb', encoding='utf-8'):
    if line.startswith('  '): continue
    f = line.split(); index[f[0].replace('_', ' ')] = [q for q in f[4 + int(f[3]):] if len(q) == 8 and q in syn]
rows = {}
for line in open(verbs, encoding='utf-8'):
    line = line.split('#')[0]
    if ':' in line:
        for w in line.split(':')[0].split(','): rows[w.strip()] = 1
# which sense of a row is meant: the first, unless said here (the number in the order of the dictionary)
sense = {}
anchor = {}
for w in rows:
    for i, s in enumerate(index.get(w, [])[:2]):
        q = (i, len(anchor)); anchor.setdefault(s, w) if i == 0 else None
for w in rows:
    for s in index.get(w, [])[1:2]: anchor.setdefault(s, w)
# rows whose first sense is something else than what is meant here lead only by the word itself
for bad in ('rock', 'wave', 'step', 'pop', 'cover', 'charm', 'shock', 'fix', 'draw', 'hold', 'lead', 'shine', 'water', 'conga', 'stretch', 'paddle', 'divide', 'open', 'build', 'throw', 'carry', 'protect', 'clean', 'fade', 'split', 'grab', 'hit', 'pull', 'push'):
    for s in [s for s, w in anchor.items() if w == bad and index[bad][0] != s]: del anchor[s]
no = set('screw jazz around fool around cheat on cuckold practice bundling suck blow stalk abuse bomb gas rape molest ejaculate'.split()) | {'jazz around','fool around','cheat on','practice bundling','balkanize','carpet bomb'}
kin = {}
for w, senses in index.items():
    if w in rows or w in no or not re.fullmatch(r"[a-z][a-z ]{2,22}", w) or ' ' in w: continue   # phrasal verbs mean something else too often (wink at: tolerate)
    best = None
    for i, s in enumerate(senses[:4]):
        seen, line = {s}, [s]
        for depth in range(5):
            hit = [anchor[q] for q in line if q in anchor]
            if hit: c = depth + 1.6 * i; best = min(best or (99, ''), (c, hit[0])); break
            line = [u for q in line for u in up.get(q, []) if u not in seen]; seen.update(line)
    if best and best[0] <= 4.2: kin.setdefault(best[1], []).append(w)
with open(out, 'w', encoding='utf-8') as f:
    f.write("# Nearest kin of verbs: row of Verbs.txt: words. Drawn by tools/make/verbkin.py from WordNet 3.1; do not edit by hand (Verbs.txt is for that). Princeton University's notice stands at the head of Kin.txt and in godot/LICENSES.md.\n")
    for r in sorted(kin): f.write(r + ': ' + ', '.join(sorted(kin[r])) + '\n')
print(sum(map(len, kin.values())), 'verbs,', len(kin), 'rows')
