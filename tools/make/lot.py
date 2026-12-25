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
if "visible" in sys.argv:
    # lot.py <seed> 0 40 visible: only adjectives that an eye could see at all, chosen before the draw; nouns by how often they are said (wordfreq 3, English; a tool from outside, its numbers are not kept here: PYTHONPATH=...), and all materials
    from wordfreq import word_frequency
    out = {"ages": "new brand-new shiny clean fresh modern vintage antique".split(), "glows": ["bright", "magic", "magical", "lit", "shining"], "styles": ["plain", "simple", "fancy", "elegant", "royal", "ornate"], "stuffs": ["tin", "aluminium", "aluminum", "sand", "bone", "ivory", "metal", "metallic", "fur"], "colours": []}
    r = random.Random(seed); nouns = [(w, n[0], n) for n in lines for w in n]; weight = [word_frequency(w, "en") ** 0.5 for w, *_ in nouns]; done = set(); print(f"# lot {seed}, visible: nouns weighed by the square root of how often they are said; left out: " + "; ".join(f"{k}: {' '.join(v)}" for k, v in out.items() if v))
    share = {"sizes": 8, "shapes": 8, "stuffs": 9, "colours": 6, "ages": 4, "glows": 3, "styles": 2}
    for k, m in share.items():
        for a in r.sample([a for a in adj[k] if a not in out.get(k, [])], m):
            while True:
                w, head, n = r.choices(nouns, weight)[0]
                own = {"top hat": "black", "crow": "black jet", "snowman": "white snow snowy", "swan": "white", "polar bear": "white", "banana": "yellow", "lemon": "yellow", "orange": "orange", "tomato": "red", "strawberry": "red", "cherry": "red", "frog": "green", "cactus": "green", "flamingo": "pink rosy", "gold bar": "golden gold", "ghost": "white", "pig": "pink rosy", "wooden chair": "wooden wood oaken", "crate": "wooden wood oaken", "barrel": "wooden wood oaken", "igloo": "snow snowy ice icy frozen"}.get(head, "").split()   # what it has anyway cannot be seen as special
                if head not in done and a not in own: done.add(head); break
            print("pair", f"{a} {w}", head, k, "|".join(n), sep="\t")
    src2 = dict(re.findall(r'\["([a-z\- ]+)"\] = "([a-z]+)"', re.search(r"> stuffs = new\(\) \{(.*?)\};", src, re.S).group(1))); one = {}
    for a, m in src2.items():
        if a not in out["stuffs"]: one.setdefault(m, a)
    for a in list(one.values())[:30]: print("stuff", a + " ball", "ball", one and src2[a], sep="\t")
    sys.exit()
r = random.Random(seed); pick = r.sample(lines, nw); print(f"# lot {seed}: {nw} of {len(lines)} lines; adjectives " + ", ".join(f"{k} {len(v)}" for k, v in adj.items()))
for n in pick: w = r.choice(n); print("word", w, n[0], "|".join(n), sep="\t")
flat = [(a, k) for k, v in adj.items() for a in v]
for n in r.sample(lines, np): a, k = r.choice(flat); w = r.choice(n); print("pair", f"{a} {w}", n[0], k, "|".join(n), sep="\t")
