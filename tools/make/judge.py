#!/usr/bin/env python3
"""The blind judge of the workshop (docs/THINGS.md).
  judge.py orders <word|all> <dir> [run]   writes the list for the studio, the key (kept away from the pictures) and what to say to the three judges
  judge.py score <dir>                     reads <dir>/answers_1.txt .. _3.txt (a line for each picture: code: answer) and says exact / kind / wrong
Every run shuffles anew and mixes in six simple things that everybody knows and six that are broken on purpose: a judge that misses the first or names the second is worth nothing."""
import os, random, re, subprocess, sys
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
    a = re.sub(r"\(.*?\)", " ", a.lower()); a = re.sub(r"[^a-z\- ]", " ", a); a = re.sub(r"\s+", " ", a).strip(); return re.sub(r"^(a|an|the) ", "", a)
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
        if word.startswith("broken:"): r = ["named" if rate(word[7:], x, t) != "wrong" else "not named" for x in a]; g = "broken"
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

if len(sys.argv) > 3 and sys.argv[1] == "orders": orders(sys.argv[2], sys.argv[3], int(sys.argv[4]) if len(sys.argv) > 4 else 1)
elif len(sys.argv) > 2 and sys.argv[1] == "score": score(sys.argv[2])
else: sys.exit(__doc__)
