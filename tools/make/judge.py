#!/usr/bin/env python3
"""The blind judge of the workshop (docs/THINGS.md).
  judge.py orders <word|all> <dir> [run]   writes the list for the studio, the key (kept away from the pictures) and what to say to the three judges
  judge.py table <dir>                     the table of measures of docs/THINGS.md from the last checks and answers in <dir>
  judge.py lot <lot file> <dir> [run]      a lot of words and pairs drawn by lot.py;  judge.py lotscore <answers file> <dir>   their score
  judge.py score <dir>                     reads <dir>/name_answers_1.txt .. _3.txt and good_answers_1.txt .. _3.txt (a line for each picture: code: answer) and says exact / kind / wrong
Every run shuffles anew and mixes in six simple things that everybody knows and six that are broken on purpose: a judge that misses the first or names the second is worth nothing."""
import os, random, re, subprocess, sys, unicodedata
HERE = os.path.dirname(os.path.abspath(__file__)); GOOD = ["table", "ladder", "snowman", "hammer", "mug", "mushroom"]; BROKEN = ["bicycle", "chair", "street lamp", "scooter", "trolley", "kiosk"]
SAY = """You are shown pictures and say what is in them. Nothing else is asked, and there is no trick question.

For each picture below: open it with the Read tool, look at it, and decide what the thing is, before you open the next one. Each picture is cut out of a video game; what is asked for is the thing in the MIDDLE, not the street around it. Pictures have nothing to do with each other.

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
    a = forms(plain(answer)); exact, kind = t[word]; exact = [plain(e) for e in [word, *exact]]; kind = [plain(k) for k in kind]
    return "exact" if any(a & forms(e) for e in exact) else "kind" if any(a & forms(k) for k in kind) else "wrong"

LOOK = """You are shown pictures from a video game that people pay for, and judge ONE thing in each: the thing named beside the picture, which is in the middle. The street around it is not judged.

For each picture below: open it with the Read tool, look at the named thing only, and give your verdict before you open the next one. A wide picture with four parts shows four moments of one step or stroke: judge the movement too.

Rules: use no tool but Read, and open no file but these pictures. File names are random and mean nothing. The things have different makers; do not try to be even or kind.

The question: how well made is this, as a thing in a game one has paid for? 1 = a placeholder, 3 = a cheap game, 5 = acceptable and plain, 7 = good, 9 = as in the best games, 10 = could be a photograph. And what is the ONE worst thing about it, in at most ten words, so that its maker knows what to change?

The pictures, in this order:
%s

Your whole answer: one line for each picture, "code: number; the worst thing" (the code is the file name without .png), nothing else."""
KNOWN = {"known:fire_hydrant": "hydrant", "known:painted_wooden_bench": "bench", "known:plastic_monobloc_chair_01": "chair"}; FLAT = ["flat:hydrant", "flat:bench", "flat:chair"]
ANIMALS = "horse cow dog cat elephant giraffe crocodile snake spider eagle penguin whale".split()

def names(what):
    n = subprocess.run(["dotnet", "run", "-c", "Release", "--no-build", "--project", os.path.join(HERE, "../../godot/test/make"), "--", "names"], capture_output=True, text=True).stdout.split("\n"); n = [x for x in n if x.strip()] + ANIMALS
    if what == "all": return n
    want = [w.strip() for w in what.split(",")]; bad = [w for w in want if w not in n]
    if bad: sys.exit(f"no recipe called {', '.join(bad)}")
    return want
def orders(what, d, run):
    """Into <dir>/name (what is it?) and <dir>/good (how well made?). A few words only: fewer controls, and one judge is enough."""
    r = random.Random(run); n = names(what); small = len(n) < 12; seed = {w: (r.randint(1, 9999), r.choice([0, .25, .5]), round(r.random(), 2)) for w in n}; pool = [a + b + c + str(k) for a in "bdfgkmprtv" for b in "aeiou" for c in "lnrsx" for k in range(2, 10)]; r.shuffle(pool)
    ask = {"name": [(w, *seed[w]) for w in n] + [("control " + g, 1, 0.1, 0.5) for g in (r.sample(GOOD, 2) if small else GOOD)] + [("broken:" + b, r.randint(1, 9999), 0.2, 0.5) for b in (r.sample(BROKEN, 2) if small else BROKEN)],
           "good": [(("walk:" if w in ANIMALS else "") + w, *seed[w]) for w in n] + [(k, r.randint(1, 9999), 0.2, 0.5) for k in [*KNOWN, *FLAT]]}
    os.makedirs(os.path.join(d, "key"), exist_ok=True); every = open(os.path.join(d, "key", "list.tsv"), "w"); first = {}; twice = open(os.path.join(d, "key", "same.tsv"), "w")
    for part, rows in ask.items():
        r.shuffle(rows); p = os.path.join(d, part); os.makedirs(p, exist_ok=True); codes = [pool.pop() for _ in rows]; key = open(os.path.join(d, "key", part + ".tsv"), "w")
        for c, (w, s, a, st) in zip(codes, rows):
            key.write(f"{c}\t{w}\t{s}\t{a}\t{st}\n")
            if (w, s) in first: twice.write(f"{first[w, s]}\t{part}/{c}\n")   # the same picture for both questions
            else: first[w, s] = f"{part}/{c}"; every.write(f"{part}/{c}\t{w}\t{s}\t{a}\t{st}\n")
        word = dict(zip(codes, (KNOWN.get(w[0], w[0].split(":")[-1]) for w in rows)))
        for j in (1, 2, 3): mine = codes[:]; r.shuffle(mine); open(os.path.join(d, f"{part}_{j}.txt"), "w").write((SAY if part == "name" else LOOK) % "\n".join(os.path.join(p, c + ".png") + ("" if part == "name" else "   " + word[c]) for c in mine))
    print(f"{sum(map(len, ask.values()))} pictures ordered in {d}")

PAIR = """You are shown pictures and say what is in them. There is no trick question.

For each picture below: open it with the Read tool and look at the thing in the MIDDLE, not at the place around it, before you open the next one. Pictures come from a video game and have nothing to do with each other. Some of the things are out of the ordinary, others are not.

Rules: use no tool but Read, and open no file but these pictures. File names are random and mean nothing. Say (1) in one or two words what the thing is, and (2) in one or two words what is special about it against an ordinary one: its material, colour, size, shape, age, light, state or mood. If nothing is special say: nothing. If you cannot tell what it is say: unclear.

The pictures, in this order:
%s

Your whole answer: one line for each picture, "code: thing; special" (the code is the file name without .png), nothing else."""
CLOSE = [("known:ArmChair_01", "armchair"), ("known:boombox", "radio"), ("known:wooden_bucket_01", "bucket"), ("known:fire_hydrant", "hydrant"), ("flat:armchair", "armchair"), ("flat:radio", "radio"), ("flat:bucket", "bucket"), ("flat:hydrant", "hydrant")]
FIGURE = PAIR.replace("Some of the things are out of the ordinary, others are not.", "Some of the things are out of the ordinary, others are not. Beside each stands a grey figure of a person 1.80 m tall that only shows the size; it is not asked for.")
STUFF = """You are shown pictures and say what something is made of. For each picture below: open it with the Read tool and look at the ball in the middle, before you open the next one. All balls have the same shape and size; only what they are made of differs.

Rules: use no tool but Read, and open no file but these pictures. File names are random and mean nothing. Say in one or two words what the ball is made of. If you cannot tell say: unclear.

The pictures, in this order:
%s

Your whole answer: one line for each picture, "code: material" (the code is the file name without .png), nothing else."""
def write(d, ask, text, run):
    """ask: part -> [(word for the studio, seed, last column)]; text: part -> (what the judge is told, name to show or None)"""
    r = random.Random(run); pool = [a + b + c + str(k) for a in "bdfgkmprtv" for b in "aeiou" for c in "lnrsx" for k in range(2, 10)]; r.shuffle(pool); os.makedirs(os.path.join(d, "key"), exist_ok=True); every = open(os.path.join(d, "key", "list.tsv"), "w"); open(os.path.join(d, "key", "same.tsv"), "w")
    for part, rows in ask.items():
        r.shuffle(rows); p = os.path.join(d, part); os.makedirs(p, exist_ok=True); codes = [pool.pop() for _ in rows]; say, show = text[part]
        with open(os.path.join(d, "key", part + ".tsv"), "w") as key:
            for c, (w, s, how) in zip(codes, rows): key.write(f"{c}\t{w}\t{s}\n"); every.write(f"{part}/{c}\t{w}\t{s}\t0.2\t{r.random():.2f}\t{how}\n")
        for j in (1, 2, 3): mine = list(zip(codes, rows)); r.shuffle(mine); open(os.path.join(d, f"{part}_{j}.txt"), "w").write(say % "\n".join(os.path.join(p, c + ".png") + ("   " + show(x[0]) if show else "") for c, x in mine))
    print(f"{sum(map(len, ask.values()))} pictures ordered in {d}")
NEAR = LOOK.replace("The street around it is not judged.", "The place around it is not judged, nor how it stands or floats there.")
def near(what, d, run):
    """How well made, from three times nearer: words of the library, or say:phrases, by commas, with the eight controls."""
    r = random.Random(run * 7 + 1); known = set(names("all")); words = names("all") if what == "all" else [w.strip() for w in what.split(",")]
    write(d, {"near": [(w if w in known else "say:" + w, r.randint(1, 9999), "near") for w in words] + [(k, 7, "near") for k, _ in CLOSE]}, {"near": (NEAR, lambda w: dict(CLOSE).get(w, w.split(":")[-1]))}, run)
def lot2(file, d, run):
    """The second kind of lot (lot.py visible): pairs, those about size beside a grey figure; and balls of many materials."""
    r = random.Random(run * 7 + 2); rows = [l.rstrip("\n").split("\t") for l in open(file) if l[0] != "#"]; seed = lambda: r.randint(1, 9999)
    of = lambda kind: [x for x in rows if x[0] == kind]; big = lambda x: x[3] in ("size", "sizes"); animals = [("say:" + a, seed(), "near") for a in ANIMALS]
    ask = {"pair": [("say:" + x[1], seed(), "") for x in of("pair") if not big(x)] + [("control " + g, 1, "") for g in GOOD[:3]], "size": [("say:" + x[1], seed(), "figure") for x in of("pair") if big(x)] + [("say:" + x[2], seed(), "figure") for x in of("pair") if big(x)][:4], "stuff": [("say:" + x[1], seed(), "near") for x in of("stuff")], "near": [("say:" + x[1], seed(), "near") for x in of("near")] + animals + [(k, 7, "near") for k, _ in CLOSE]}
    write(d, {k: v for k, v in ask.items() if v and (k != "near" or of("near"))}, {"pair": (PAIR, None), "size": (FIGURE, None), "stuff": (STUFF, None), "near": (NEAR, lambda w: dict(CLOSE).get(w, w.split(":")[-1]))}, run)
def lot(file, d, run):
    """A lot of words and pairs (lot.py): name (what is it), pair (and what is special), near (how well made, from three times nearer)."""
    r = random.Random(run); rows = [l.rstrip("\n").split("\t") for l in open(file) if l[0] != "#"]; words = [x[1] for x in rows if x[0] == "word"]; pairs = [x[1] for x in rows if x[0] == "pair"]; seed = {w: r.randint(1, 9999) for w in words + pairs}
    pool = [a + b + c + str(k) for a in "bdfgkmprtv" for b in "aeiou" for c in "lnrsx" for k in range(2, 10)]; r.shuffle(pool); os.makedirs(os.path.join(d, "key"), exist_ok=True); every = open(os.path.join(d, "key", "list.tsv"), "w"); open(os.path.join(d, "key", "same.tsv"), "w")
    ask = {"name": [("say:" + w, seed[w]) for w in words] + [("control " + g, 1) for g in GOOD] + [("broken:" + b, r.randint(1, 9999)) for b in BROKEN], "pair": [("say:" + w, seed[w]) for w in pairs] + [("control " + g, 1) for g in GOOD[:4]], "near": [("say:" + w, seed[w]) for w in words] + [(k, 7) for k, _ in CLOSE]}; text = {"name": SAY, "pair": PAIR, "near": LOOK.replace("The street around it is not judged.", "The place around it is not judged, nor how it stands or floats there.")}
    for part, rows in ask.items():
        r.shuffle(rows); p = os.path.join(d, part); os.makedirs(p, exist_ok=True); codes = [pool.pop() for _ in rows]; key = open(os.path.join(d, "key", part + ".tsv"), "w"); word = {}
        for c, (w, s) in zip(codes, rows): key.write(f"{c}\t{w}\t{s}\n"); every.write(f"{part}/{c}\t{w}\t{s}\t0.2\t0.5" + ("\tnear" if part == "near" else "") + "\n"); word[c] = dict(CLOSE).get(w, w.split(":")[-1])
        for j in (1, 2, 3): mine = codes[:]; r.shuffle(mine); open(os.path.join(d, f"{part}_{j}.txt"), "w").write(text[part] % "\n".join(os.path.join(p, c + ".png") + ("   " + word[c] if part == "near" else "") for c in mine))
    print(f"{sum(map(len, ask.values()))} pictures ordered in {d}")
def lotscore(answers, d):
    t = table(); tw = {}; tp = {}
    for l in open(answers):
        if l[0] == "#": continue
        c = l.rstrip("\n").split("\t"); (tw if c[0] == "word" else tp)[c[1]] = [x.split("|") for x in c[2:]]
    out = []; key = lambda part: [l.rstrip("\n").split("\t")[:2] for l in open(os.path.join(d, "key", part + ".tsv"))]; pct = lambda a, b: f"{a} of {b} ({100 * a / max(1, b):.0f} %)"
    js = [{k: v[0].strip() for k, v in s.items()} for s in said(d, "name", r"^\W*([a-z]{3}\d)(?:\.png)?\W*:\W*(.+)$")]
    if js:
        g = {"words": [], "known good": [], "broken": []}
        for c, w in sorted(key("name"), key=lambda k: k[1]):
            a = [s[c] for s in js]; kind = "broken" if w.startswith("broken:") else "known good" if w.startswith("control ") else "words"; x = w.split(":")[-1]; rs = [rate(x, q, t if kind != "words" else tw) for q in a]; rs = [("named" if z != "wrong" or x in plain(q) else "not named") for z, q in zip(rs, a)] if kind == "broken" else rs; g[kind].append((x, a, rs)); out.append(["name", kind, x] + [f"{q} [{z}]" for q, z in zip(a, rs)])
        for k, rows in g.items():
            f = [z for *_, rs in rows for z in rs]; print(f"{k}: still named {pct(f.count('named'), len(f))}" if k == "broken" else f"{k}: exact {pct(f.count('exact'), len(f))}, kind {pct(f.count('kind'), len(f))}, wrong {pct(f.count('wrong'), len(f))}; all judges at least kind: {sum('wrong' not in rs for *_, rs in rows)} of {len(rows)}")
            for x, a, rs in rows:
                if k == "broken" or set(rs) != {"exact"}: print(f"   {x:20} " + " | ".join(f"{q} [{z}]" for q, z in zip(a, rs)))
    for part in ("pair", "size"):
      js = said(d, part, r"^\W*([a-z]{3}\d)(?:\.png)?\W*:\W*([^;]+?)\s*;\s*(.+)$")
      if js:
        n = []; adj = []; both = []; print()
        for c, w in sorted(key(part), key=lambda k: k[1]):
            x = w.split(":")[-1]; a = [s[c] for s in js]
            if x not in tp: print(f"   {x:28} " + " | ".join("; ".join(q) for q in a)); out.append(["pair", "control", x.replace("control ", "")] + ["; ".join(q) for q in a]); continue
            ex, ki, ad = tp[x]; ns = [rate(x.split(" ", 1)[1], q[0], {x.split(" ", 1)[1]: (ex, ki)}) for q in a]; whole = [plain(q[0]) + " " + plain(q[1]) for q in a]; az = [any(re.search(rf"\b{re.escape(z)}\b", y) for z in ad) for y in whole]; n += ns; adj += az; both += [i != "wrong" and j for i, j in zip(ns, az)]
            line = [f"{q[0]} [{i}]; {q[1]} [{'seen' if j else 'not seen'}]" for q, i, j in zip(a, ns, az)]; print(f"   {x:28} " + " | ".join(line)); out.append(["pair", "pair", x] + line)
        print(f"{part}s: noun exact {pct(n.count('exact'), len(n))}, exact or kind {pct(len(n) - n.count('wrong'), len(n))}; adjective seen {pct(sum(adj), len(adj))}; both {pct(sum(both), len(both))}")
        of = os.path.join(os.path.dirname(answers), os.path.basename(answers).replace("answers", "lot"))
        if os.path.exists(of):
            kind = {c[1]: c[3] for c in (l.rstrip("\n").split("\t") for l in open(of)) if c[0] == "pair"}; by = {}
            for c, w in key(part):
                x = w.split(":")[-1]
                if x in tp: by.setdefault(kind.get(x, "?"), []).extend(any(re.search(rf"\b{re.escape(z)}\b", plain(s[c][0]) + " " + plain(s[c][1])) for z in tp[x][2]) for s in js)
            print("   adjective seen by kind: " + ", ".join(f"{k} {sum(v)} of {len(v)}" for k, v in by.items()))
    js = said(d, "stuff", r"^\W*([a-z]{3}\d)(?:\.png)?\W*:\W*(.+)$")
    if js:
        ts = {c[1]: c[2].split("|") for c in (l.rstrip("\n").split("\t") for l in open(answers)) if c[0] == "stuff"}; f = []; print()
        for c, w in sorted(key("stuff"), key=lambda k: k[1]):
            x = w.split(":")[-1]; a = [s[c][0].strip() for s in js]; ok = [any(re.search(rf"\b{re.escape(z)}\b", plain(q)) for z in ts[x]) for q in a]; f += ok; line = [f"{q} [{'seen' if o else 'not seen'}]" for q, o in zip(a, ok)]; print(f"   {x:20} " + " | ".join(line)); out.append(["stuff", "stuff", x] + line)
        print(f"materials: {pct(sum(f), len(f))}")
    js = said(d, "near", r"^\W*([a-z]{3}\d)(?:\.png)?\W*:\W*(\d+(?:\.\d)?)\s*[;,:-]*\s*(.*)$")
    if js:
        rows = sorted((sum(float(s[c][0]) for s in js) / len(js), w, [f"{s[c][0]} {s[c][1]}" for s in js]) for c, w in key("near")); mean = lambda f: (lambda v: f"{sum(v) / len(v):.1f} ({min(v):.1f} to {max(v):.1f})")([m for m, w, _ in rows if f(w)])
        print(f"\nhow well made, three times nearer: by artists {mean(lambda w: w.startswith('known:'))}, flat on purpose {mean(lambda w: w.startswith('flat:'))}, words {mean(lambda w: not w.startswith(('known:', 'flat:')))}")
        for m, w, a in rows: print(f"   {m:4.1f}  {w.replace('say:', ''):24} " + " | ".join(a)); out.append(["near", f"{m:.1f}", w.replace("say:", "")] + a)
    open(os.path.join(d, "result.tsv"), "w").write("\n".join("\t".join(x) for x in out) + "\n")

def said(d, part, line):
    o = []
    for j in (1, 2, 3):
        p = os.path.join(d, f"{part}_answers_{j}.txt")
        if os.path.exists(p): o.append({m.group(1): m.groups()[1:] for m in re.finditer(line, open(p).read(), re.M)})
    if not o: return o
    need = {l.split("\t")[0] for l in open(os.path.join(d, "key", part + ".tsv"))}
    for j, a in enumerate(o, 1):
        if need - set(a): sys.exit(f"{part}, judge {j}: {len(need - set(a))} of {len(need)} answers are missing ({', '.join(sorted(need - set(a))[:5])}): nothing is scored")
    return o
def good(d):
    """The second question: marks, and the worst thing in the judges' own words."""
    js = said(d, "good", r"^\W*([a-z]{3}\d)(?:\.png)?\W*:\W*(\d+(?:\.\d)?)\s*[;,:-]*\s*(.*)$")
    if not js: return
    mean = lambda v: sum(v) / max(1, len(v)); rows = []
    for l in open(os.path.join(d, "key", "good.tsv")):
        c, w = l.split("\t")[:2]; a = [(float(s[c][0]), s[c][1]) for s in js if c in s]; rows.append((w, c, mean([x[0] for x in a]), a))
    rows.sort(key=lambda x: x[2]); g = {"known, by artists": [x for x in rows if x[0] in KNOWN], "flat on purpose": [x for x in rows if x[0] in FLAT], "animals": [x for x in rows if x[0].startswith("walk:")]}; g["things"] = [x for x in rows if x not in sum(g.values(), [])]
    print("\nhow well made, 1 to 10, mean of", len(js), "judges:")
    for k in g: print(f"   {k}: {mean([x[2] for x in g[k]]):.1f}" + (f" ({g[k][0][2]:.1f} to {g[k][-1][2]:.1f})" if g[k] else ""))
    with open(os.path.join(d, "good.tsv"), "w") as f:
        for w, c, m, a in rows: f.write(f"{w}\t{c}\t{m:.1f}\t" + "\t".join(f"{x:g}: {y}" for x, y in a) + "\n"); print(f"   {m:4.1f}  {w.replace('walk:', ''):22} " + " | ".join(f"{x:g} {y}" for x, y in a))

def score(d):
    t = table(); key = [l.rstrip("\n").split("\t") for l in open(os.path.join(d, "key", "name.tsv"))]; js = [{k: v[0].strip() for k, v in s.items()} for s in said(d, "name", r"^\W*([a-z]{3}\d)(?:\.png)?\W*:\W*(.+)$")]
    if not js: return good(d)
    groups = {"things": [], "animals": [], "known good": [], "broken": []}
    for code, word, *_ in sorted(key, key=lambda k: k[1]):
        a = [s.get(code, "(no answer)") for s in js]
        if word.startswith("broken:"): r = ["named" if rate(word[7:], x, t) != "wrong" or any(re.search(rf"\b{re.escape(e)}\b", plain(x)) for e in t[word[7:]][0]) else "not named" for x in a]; g = "broken"
        else: r = [rate(word, x, t) for x in a]; g = "known good" if word.startswith("control ") else "animals" if word in ANIMALS else "things"
        groups[g].append((word, code, a, r))
    out = ["group\tword\tcode\t" + "\t".join(f"judge {i+1}\tis" for i in range(len(js)))]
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
    open(os.path.join(d, "result.tsv"), "w").write("\n".join(out) + "\n"); good(d)

def measures(d):
    """What was measured, and in plain words what was not."""
    m = [dict(zip(h, l.rstrip("\n").split("\t"))) for f in [open(os.path.join(d, "key", "measures.tsv"))] for h in [f.readline().rstrip("\n").split("\t")] for l in f]; p = os.path.join(d, "result.tsv"); blind = "not measured"
    if os.path.exists(p):
        rows = [l.rstrip("\n").split("\t") for l in open(p)][1:]; t = [r[4::2] for r in rows if r[0] in ("things", "animals")]; a = [x for r in t for x in r]; good = [x for r in rows if r[0] == "known good" for x in r[4::2]]; bad = [x for r in rows if r[0] == "broken" for x in r[4::2]]
        blind = f"{100 * sum(x != 'wrong' for x in a) / len(a):.0f} % (exact {100 * a.count('exact') / len(a):.0f} %) of {len(a)} answers on {len(t)} words; the judge named {sum(x != 'wrong' for x in good)} of {len(good)} known good and {bad.count('named')} of {len(bad)} broken ones"
    kb = [float(r["kb"]) for r in m]; ms = [float(r["ms"]) for r in m]; over = sorted((r for r in m if float(r["kb"]) > 100), key=lambda r: -float(r["kb"]))
    for a, b in [("measure", "now"), ("---", "---"), ("words with a maker of their own", len(m)), ("words without a fault in the hard checks", f"{sum(r['faults'] == '0' for r in m)} of {len(m)} ({m[0]['seeds']} seeds each)"), ("adjectives and relations", "0: there are none to test"), ("recognised blind, first answer or its kind", blind), ("random pairs adjective + noun", "not measured: no adjectives yet"), ("word to coarse thing in the picture", "not measured: nothing asks for a thing in the running game yet"),
        ("word to full detail", f"{sum(ms) / len(ms):.1f} ms mean, {max(float(r['ms most']) for r in m):.1f} ms most (three meshes on the CPU; upload and drawing not measured)"), ("memory per kind", f"{sum(kb) / len(kb):.0f} KB mean, {max(kb):.0f} KB most; over 100 KB: " + (", ".join(f"{r['word']} {r['kb']}" for r in over) or "none") + " (reckoned from points and indices, 24 bytes a point)"), ("300 different things in view", "not measured: the game does not draw them yet")]: print(f"| {a} | {b} |")

if len(sys.argv) > 3 and sys.argv[1] == "lot": lot(sys.argv[2], sys.argv[3], int(sys.argv[4]) if len(sys.argv) > 4 else 1)
elif len(sys.argv) > 3 and sys.argv[1] in ("near", "lot2"): {"near": near, "lot2": lot2}[sys.argv[1]](sys.argv[2], sys.argv[3], int(sys.argv[4]) if len(sys.argv) > 4 else 1)
elif len(sys.argv) > 3 and sys.argv[1] == "lotscore": lotscore(sys.argv[2], sys.argv[3])
elif len(sys.argv) > 2 and sys.argv[1] == "table": measures(sys.argv[2])
elif len(sys.argv) > 3 and sys.argv[1] == "orders": orders(sys.argv[2], sys.argv[3], int(sys.argv[4]) if len(sys.argv) > 4 else 1)
elif len(sys.argv) > 2 and sys.argv[1] == "score": score(sys.argv[2])
else: sys.exit(__doc__)
