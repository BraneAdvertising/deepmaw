"""Reads what camtown.sh wrote: python3 tools/port/camtown.py OUT NAME [NAME ...]   (-v: every match)
steep   share of time with the view more than 55 degrees up or down
tilts   how often, and what share of time, the view tilts by more than 25 degrees a second (over a quarter second), and the fastest
jumps   the eye's distance, in R, changes by more than 20 % within a second
hidden  a house stands between eye and hero: share, longest, and how often for more than 0.5, 1, 1.5 and 2 s
inside  pictures with the eye in a house. The first 1.5 s of a match do not count."""
import csv, glob, math, re, sys
a = [x for x in sys.argv[1:] if x != '-v']; each = '-v' in sys.argv
if len(a) < 2: sys.exit(__doc__)
def runs(flags):
    n = 0
    for x in list(flags) + [0]:
        if x: n += 1
        elif n: yield n; n = 0
def read(f):
    R = [{k: float(v) for k, v in r.items()} for r in csv.DictReader(open(f))][90:]; n = len(R)
    p = [math.degrees(r['lookPitch']) for r in R]; q = [r['eyeDist'] / r['r'] for r in R]
    t = [abs(p[i + 15] - p[i]) * 4 for i in range(n - 15)]; ev = 0; last = -99
    for i, x in enumerate(t):
        if x > 25:
            ev += i - last > 15; last = i
    j = 0; last = -99
    for i in range(n - 60):
        x = q[i + 60] / q[i]
        if max(x, 1 / x) > 1.2 and i - last > 90: j += 1; last = i
    return dict(n=n, steep=sum(abs(x) > 55 for x in p), ev=ev, tilt=sum(x > 25 for x in t), fast=max(t), jump=j, hid=[k / 60 for k in runs(r['hidden'] for r in R)], ins=sum(r['inside'] for r in R))
def say(name, L):
    n = sum(x['n'] for x in L); s = lambda k: sum(x[k] for x in L); h = [y for x in L for y in x['hid']]
    print(f"{name:16} {n/3600:4.1f} min | steep {100*s('steep')/n:4.1f} % | tilts {s('ev'):3d}, {100*s('tilt')/n:4.1f} %, fastest {max(x['fast'] for x in L):3.0f} | jumps {s('jump'):3d} | hidden {100*60*sum(h)/n:4.1f} %, longest {max(h, default=0):.1f} s, >0.5/1/1.5/2 s: {'/'.join(str(sum(y > k for y in h)) for k in (.5, 1, 1.5, 2))} | inside {s('ins'):.0f}")
for name in a[1:]:
    by = {}
    for f in glob.glob(f'{a[0]}/{name}_*/frames.csv'):
        m = re.search(r'_([\d.]+)_(\d+)/frames.csv$', f)
        if m and f.split('/')[-2] == f'{name}_{m[1]}_{m[2]}': by.setdefault(float(m[1]), []).append((int(m[2]), read(f)))
    for r in sorted(by):
        if each:
            for s, x in sorted(by[r]): say(f'  {name} R{r:g} s{s}', [x])
        say(f'{name} R{r:g}', [x for _, x in by[r]])
