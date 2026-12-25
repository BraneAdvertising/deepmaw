#!/usr/bin/env python3
"""The blind judge of the workshop (docs/THINGS.md).
  judge.py orders <word|all> <dir> [run]   writes the list for the studio, the key (kept away from the pictures) and what to say to the three judges
  judge.py table <dir>                     the table of measures of docs/THINGS.md from the last checks and answers in <dir>
  judge.py score <dir>                     reads <dir>/answers_1.txt .. _3.txt (a line for each picture: code: answer) and says exact / kind / wrong
Every run shuffles anew and mixes in six simple things that everybody knows and six that are broken on purpose: a judge that misses the first or names the second is worth nothing."""
import os, random, re, subprocess, sys, unicodedata
HERE = os.path.dirname(os.path.abspath(__file__)); GOOD = ["table", "ladder", "snowman", "hammer", "mug", "mushroom"]; BROKEN = ["bicycle", "chair", "street lamp", "hydrant", "trolley", "kiosk"]
SAY = """You are shown pictures and say what is in them. Nothing else is asked, and there is no trick question.

For each picture below: open it with the Read tool, look at it, and decide what the thing is, before you open the next one. Each picture is one sheet with seven views of ONE thing: front, slanted, side, back, other side, from above, and next to a grey figure of a person 1.80 m tall that only shows the size. Writing on things is not drawn. Pictures have nothing to do with each other.

Rules: use no tool but Read, and open no file but these pictures. Do not look for names, lists or other files, and do not guess from the file names (they are random). Say in one or two words what a passer-by would call the thing. If you cannot tell, or if it is only a heap of parts, say: unclear.

The pictures, in this order:
%s

Your whole answer: one line for each picture, "code: answer" (the code is the file name without .png), nothing else."""

def table():
    t = {}
    for l in open(os.path.join(HERE, "answers.tsv")):
        if l.startswith("#") or not l.strip(): continue
        c = l.rstrip("\n").split("\t"); t[c[0]] = ([a.strip() for a in c[1].split("|")], [a.strip() for a in (c[2] if len(c) > 2 else "").split("|") if a.strip()])
    return t
def plain(a):
    a = unicodedata.normalize("NFKD", a).encode("ascii", "ignore").decode(); a = re.sub(r"\(.*?\)", " ", a.lower()); a = re.sub(r"[^a-z\- ]", " ", a); a = re.sub(r"\s+", " ", a).strip(); return re.sub(r"^(a|an|the) ", "", a)
def forms(a): return {a, a.replace("-", " "), a.replace("-", ""), a[:-1] if a.endswith("s") else a, a + "s"}
def rate(word, answer, t):
    a = forms(plain(answer)); exact, kind = t[word]
    return "exact" if any(a & forms(e) for e in exact) else "kind" if any(a & forms(k) for k in kind) else "wrong"

def orders(what, d, run):
    names = subprocess.run(["dotnet", "run", "-c", "Release", "--no-build", "--project", os.path.join(HERE, "../../godot/test/make"), "--", "names"], capture_output=True, text=True).stdout.split("\n"); names = [n for n in names if n.strip()]
    if what != "all": names = [n for n in names if n == what]
    if not names: sys.exit(f"no recipe called '{what}'")
    r = random.Random(run); rows = [(n, r.randint(1, 9999), r.choice([0, .25, .5]), round(r.random(), 2)) for n in names] + [("control " + g, 1, 0.1, 0.5) for g in GOOD] + [("broken:" + b, r.randint(1, 9999), 0.2, 0.5) for b in BROKEN]; r.shuffle(rows)
    codes = r.sample([a + b + c + str(k) for a in "bdfgkmprtv" for b in "aeiou" for c in "lnrsx" for k in range(2, 10)], len(rows)); pics = os.path.join(d, "p"); os.makedirs(pics, exist_ok=True); os.makedirs(os.path.join(d, "key"), exist_ok=True)
    with open(os.path.join(d, "key", "list.tsv"), "w") as f:
        for c, (w, s, a, st) in zip(codes, rows): f.write(f"{c}\t{w}\t{s}\t{a}\t{st}\n")
    for j in (1, 2, 3):
        mine = codes[:]; r.shuffle(mine); open(os.path.join(d, f"say_{j}.txt"), "w").write(SAY % "\n".join(os.path.join(pics, c + ".png") for c in mine))
    print(f"{len(rows)} orders in {d}")

def score(d):
    t = table(); key = [l.rstrip("\n").split("\t") for l in open(os.path.join(d, "key", "list.tsv"))]; said = []
    for j in (1, 2, 3):
        p = os.path.join(d, f"answers_{j}.txt")
        if os.path.exists(p): said.append({m.group(1): m.group(2).strip() for m in re.finditer(r"^\W*([a-z]{3}\d)(?:\.png)?\W*:\W*(.+)$", open(p).read(), re.M)})
    if not said: sys.exit("no answers yet"); 
    groups = {"things": [], "known good": [], "broken": []}
    for code, word, *_ in sorted(key, key=lambda k: k[1]):
        a = [s.get(code, "(no answer)") for s in said]
        if word.startswith("broken:"): r = ["named" if rate(word[7:], x, t) != "wrong" or any(re.search(rf"\b{re.escape(e)}\b", plain(x)) for e in t[word[7:]][0]) else "not named" for x in a]; g = "broken"
        else: r = [rate(word, x, t) for x in a]; g = "known good" if word.startswith("control ") else "things"
        groups[g].append((word, code, a, r))
    out = ["group\tword\tcode\t" + "\t".join(f"judge {i+1}\tis" for i in range(len(said)))]
    for g, rows in groups.items():
        if not rows: continue
        n = sum(len(r) for *_, r in rows); c = lambda x: sum(r.count(x) for *_, r in rows)
        if g == "broken": print(f"{g}: {c('named')} of {n} answers still name the thing (a good judge: few)")
        else:
            m = lambda ok: sum(1 for *_, r in rows if sum(x in ok for x in r) * 2 > len(r))
            print(f"{g}: {len(rows)} words, {n} answers: exact {c('exact')} ({100*c('exact')/n:.0f} %), kind {c('kind')} ({100*c('kind')/n:.0f} %), wrong {c('wrong')} ({100*c('wrong')/n:.0f} %); most judges exact: {m(['exact'])} of {len(rows)}, exact or kind: {m(['exact','kind'])} of {len(rows)}")
        for w, code, a, r in rows:
            out.append(f"{g}\t{w}\t{code}\t" + "\t".join(f"{x}\t{y}" for x, y in zip(a, r)))
            if g == "broken" or set(r) != {"exact"}: print(f"   {w:22} " + " | ".join(f"{x} [{y}]" for x, y in zip(a, r)))
    open(os.path.join(d, "result.tsv"), "w").write("\n".join(out) + "\n")

def measures(d):
    """What was measured, and in plain words what was not."""
    m = [dict(zip(h, l.rstrip("\n").split("\t"))) for f in [open(os.path.join(d, "key", "measures.tsv"))] for h in [f.readline().rstrip("\n").split("\t")] for l in f]; p = os.path.join(d, "result.tsv"); blind = "not measured"
    if os.path.exists(p):
        rows = [l.rstrip("\n").split("\t") for l in open(p)][1:]; t = [r[4::2] for r in rows if r[0] == "things"]; a = [x for r in t for x in r]; good = [x for r in rows if r[0] == "known good" for x in r[4::2]]; bad = [x for r in rows if r[0] == "broken" for x in r[4::2]]
        blind = f"{100 * sum(x != 'wrong' for x in a) / len(a):.0f} % (exact {100 * a.count('exact') / len(a):.0f} %) of {len(a)} answers on {len(t)} words; the judge named {sum(x != 'wrong' for x in good)} of {len(good)} known good and {bad.count('named')} of {len(bad)} broken ones"
    kb = [float(r["kb"]) for r in m]; ms = [float(r["ms"]) for r in m]; over = sorted((r for r in m if float(r["kb"]) > 100), key=lambda r: -float(r["kb"]))
    for a, b in [("measure", "now"), ("---", "---"), ("words with a maker of their own", len(m)), ("words without a fault in the hard checks", f"{sum(r['faults'] == '0' for r in m)} of {len(m)} ({m[0]['seeds']} seeds each)"), ("adjectives and relations", "0: there are none to test"), ("recognised blind, first answer or its kind", blind), ("random pairs adjective + noun", "not measured: no adjectives yet"), ("word to coarse thing in the picture", "not measured: nothing asks for a thing in the running game yet"),
        ("word to full detail", f"{sum(ms) / len(ms):.1f} ms mean, {max(float(r['ms most']) for r in m):.1f} ms most (three meshes on the CPU; upload and drawing not measured)"), ("memory per kind", f"{sum(kb) / len(kb):.0f} KB mean, {max(kb):.0f} KB most; over 100 KB: " + (", ".join(f"{r['word']} {r['kb']}" for r in over) or "none") + " (reckoned from points and indices, 24 bytes a point)"), ("300 different things in view", "not measured: the game does not draw them yet")]: print(f"| {a} | {b} |")

if len(sys.argv) > 2 and sys.argv[1] == "table": measures(sys.argv[2])
elif len(sys.argv) > 3 and sys.argv[1] == "orders": orders(sys.argv[2], sys.argv[3], int(sys.argv[4]) if len(sys.argv) > 4 else 1)
elif len(sys.argv) > 2 and sys.argv[1] == "score": score(sys.argv[2])
else: sys.exit(__doc__)
