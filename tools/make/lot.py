#!/usr/bin/env python3
"""lot.py <seed> [words=100] [pairs=40]: draws words and pairs from the words lane's lists, so that nobody picks the easy ones. Prints: word, what it stands for, all that share its line.
Left out: weapons (there are none) and the things judged before (street, animals that walk). A word is any name that a player can type, not only the first of its line."""
import os, random, re, subprocess, sys
R = os.path.join(os.path.dirname(os.path.abspath(__file__)), "../.."); seed = int(sys.argv[1]); nw = int(sys.argv[2]) if len(sys.argv) > 2 else 100; np = int(sys.argv[3]) if len(sys.argv) > 3 else 40
before = {l.split("\t")[0] for l in open(os.path.join(R, "tools/make/results/2/list.tsv")) for l in [l.split("\t")[1].split(":")[-1]]}
lines = []
for l in open(os.path.join(R, "godot/core/Make/Wide/Names.txt")):
    l = l.strip()
    if not l or l[0] == "#": continue
    head, _, rest = l.partition(":"); names = [head.strip()] + [p.split(">")[0].strip() for p in rest.split(",") if p.strip()]
    if head.strip() not in before: lines.append(names)
src = open(os.path.join(R, "godot/core/Make/Words.cs")).read(); adj = {}
for m in re.finditer(r"static readonly Dictionary<string, [^=]*?> (\w+) = new\(\) \{(.*?)\};", src):
    if m.group(1) in ("sizes", "shapes", "stuffs", "colours", "ages", "glows", "styles", "patterns"): adj[m.group(1)] = re.findall(r'\["([a-z\- ]+)"\]', m.group(2))
r = random.Random(seed); pick = r.sample(lines, nw); print(f"# lot {seed}: {nw} of {len(lines)} lines; adjectives " + ", ".join(f"{k} {len(v)}" for k, v in adj.items()))
for n in pick: w = r.choice(n); print("word", w, n[0], "|".join(n), sep="\t")
flat = [(a, k) for k, v in adj.items() for a in v]
for n in r.sample(lines, np): a, k = r.choice(flat); w = r.choice(n); print("pair", f"{a} {w}", n[0], k, "|".join(n), sep="\t")
