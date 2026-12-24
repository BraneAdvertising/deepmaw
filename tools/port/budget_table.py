"""Turns the lines of godot/game/Look/BudgetDemo.cs into tables: budget_table.py <folder with *.log> [file.md to write them into, between <!-- measured --> and <!-- /measured -->]"""
import os, sys
ORDER = ["beach", "walk", "street", "houses", "town", "isles", "giant", "under", "fight", "rain", "clouds", "battle", "over30", "over60", "sea60", "sea100", "sea150"]; GOAL_T, GOAL_C = 2_000_000, 400
def k(n): n = int(n); return f"{n/1e6:.2f} M" if n >= 1e6 else f"{n/1e3:.0f} k" if n >= 1000 else str(n)
rows, views, times, parts = [], [], [], []; LEVELS = set()
for s in ORDER:
    f = os.path.join(sys.argv[1], s + ".log")
    if not os.path.exists(f): continue
    d, v, p = {}, [], []
    for l in open(f, errors="replace"):
        q = l.strip().split("|")
        if q[0] in ("PLACE", "ALL", "MEMORY", "REST", "TIME"): d[q[0]] = q[1:]
        elif q[0] == "VIEW": v.append(q[1:])
        elif q[0] == "PART": p.append(q[1:])
    if "TIME" not in d: continue
    LEVELS.add(d["PLACE"][2] + " at " + d["PLACE"][3])
    t, c, st, sc = map(int, d["ALL"]); name = d["PLACE"][1]
    rows.append(f"| {name} | {k(t)}{' !' if t > GOAL_T else ''} | {c}{' !' if c > GOAL_C else ''} | {k(st)} | {sc} | {d['MEMORY'][0]} MB ({d['MEMORY'][1]} textures, {d['MEMORY'][2]} buffers) |")
    views.append(f"| {name} | " + ", ".join(f"{n} {k(a)} / {b} (shadow {k(x)} / {y})" for n, a, b, x, y in v if int(a) > 3000 or int(b) > 4) + " |")
    m = d["TIME"]; times.append(f"| {name} | {m[0]} | {m[1]} | {m[2]} | {m[3]} | {int(m[6])/1024:.1f} KB | {m[7]}/{m[8]}/{m[9]} |")
    parts.append(f"| {name} | " + ", ".join(f"{a} {b} (worst {c}, {int(e)/1024:.1f} KB)" for a, b, c, e in p[:9]) + " |")
o = [f"Level read back from the game while measuring: {chr(44).join(sorted(LEVELS))}.", "", "Whole picture (! = over the goal):", "", "| place | triangles | draw calls | shadow triangles | shadow calls | video memory |", "|---|---|---|---|---|---|", *rows, "", "Share of each view (triangles / calls, found by hiding it):", "", "| place | views |", "|---|---|", *views, "",
     "Work of our own code in one picture, milliseconds, on the test machine with drawing off (garbage: of the main thread; the last column: collections of generation 0/1/2 in the time played):", "", "| place | mean | median | 99 % | longest | garbage | collections |", "|---|---|---|---|---|---|---|", *times, "", "By part:", "", "| place | parts |", "|---|---|", *parts]
o = "\n".join(o); print(o)
if len(sys.argv) > 2:
    a, b = "<!-- measured -->", "<!-- /measured -->"; s = open(sys.argv[2]).read(); i, j = s.index(a) + len(a), s.index(b); open(sys.argv[2], "w").write(s[:i] + "\n" + o + "\n" + s[j:])
