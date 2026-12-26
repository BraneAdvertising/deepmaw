#!/usr/bin/env python3
"""Draws godot/core/Make/Wide/Real.txt from WordNet 3.1: words of English that occur in its counted texts, by what they are: n noun, v verb, a adjective, r adverb, the commonest use first.
  python3 tools/make/speech.py package/dict"""
import sys, os, re, collections
D = sys.argv[1]; HERE = os.path.dirname(os.path.abspath(__file__)); count = collections.defaultdict(collections.Counter)
for l in open(D + '/index.sense'):
    f = l.split(); w, _, k = f[0].partition('%'); count[w]['nvara'[int(k[0]) - 1]] += int(f[3])
groups = collections.defaultdict(list)
for w, c in count.items():
    n = sum(c.values())
    if n == 0 or not re.fullmatch('[a-z]{2,}', w): continue
    kinds = ''.join(k for k, m in c.most_common() if m >= 0.12 * n)
    groups[kinds].append(w)
with open(HERE + '/../../godot/core/Make/Wide/Real.txt', 'w') as f:
    f.write('# Words of English that occur in the counted texts of WordNet 3.1, by what they are: n noun, v verb, a adjective, r adverb, the commonest first. Drawn by tools/make/speech.py.\n')
    for k in sorted(groups):
        line = k + ':'
        for w in sorted(groups[k]):
            if len(line) + len(w) > 240: f.write(line + '\n'); line = k + ':'
            line += ' ' + w
        f.write(line + '\n')
print(sum(map(len, groups.values())), 'words')
