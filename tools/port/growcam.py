#!/usr/bin/env python3
# python3 -I tools/port/growcam.py <files of --eyelog> ...   Is the hero as large in the picture as a moment ago, while he grows? (docs/FEEDBACK37.md, 7, 10 and 13)
# size = 1 / (dist * tan(fov / 2)): his height on the screen, without the shaking of the ground and where he stands in the picture. For each file: the fastest change, by how much it changes within one second and within ten, how often it swings to and fro, and what did it.
import csv, sys, math
V = [a for a in sys.argv[1:] if a == '-v']; bad = 0
for f in [a for a in sys.argv[1:] if a != '-v']:
    R = []
    for q in csv.DictReader(open(f)):
        try: R.append({k: float(v) for k, v in q.items()})
        except (TypeError, ValueError): pass
    R = [q for q in R[240:] if q['zoom'] == R[240]['zoom']]   # the entrance is over
    if len(R) < 1200: print(f'FAIL {f}: only {len(R)} pictures'); bad = 1; continue
    s = [-math.log(q['dist'] * math.tan(math.radians(q['fov'] / 2))) for q in R]; n = len(R); W = 60; one = []; i = 0
    for i in range(n - W): one.append(s[i + W] - s[i])
    jump = max(range(n - 1), key=lambda i: abs(s[i + 1] - s[i])); sec = max(range(n - W), key=lambda i: abs(one[i]))
    span = max(max(s[i:i + 600]) - min(s[i:i + 600]) for i in range(0, max(1, n - 600), 30))
    # turns: how often it goes 4 % one way and then 4 % the other
    turns = 0; lo = hi = s[0]; way = 0
    for v in s:
        lo = min(lo, v); hi = max(hi, v)
        if way >= 0 and hi - v > 0.04: turns += way == 1; way = -1; lo = v
        elif way <= 0 and v - lo > 0.04: turns += way == -1; way = 1; hi = v
        if way == 1: lo = v if v > lo and hi == v else lo
        if way == -1: hi = v if v < hi and lo == v else hi
    a, b = R[sec], R[sec + W]; m = n / 3600; g = max((R[i + W]['r'] / R[i]['r'] - 1) for i in range(n - W))
    ok = abs(s[jump + 1] - s[jump]) < 0.006 and abs(one[sec]) < 0.08 and turns / m <= 3; bad |= not ok
    print(f"{'PASS' if ok else 'FAIL'} {f.split('/')[-1]}: R {R[0]['r']:.0f} to {R[-1]['r']:.0f} in {n / 60:.0f} s (up to {100 * g:.1f} % a second); size in the picture: {100 * abs(s[jump + 1] - s[jump]):.2f} % in one picture (R {R[jump]['r']:.0f}), {100 * abs(one[sec]):.1f} % in a second (R {a['r']:.0f}, t {a['t']:.0f}), {100 * span:.0f} % in ten, to and fro {turns / m:.1f} a minute")
    if V:
        i = 0
        while i < n - W:
            if abs(one[i]) > 0.05:
                j = i
                while j < n - W - 1 and abs(one[j]) > 0.05: j += 1
                a, b = R[i], R[min(n - 1, j + W)]; d = [f"{k} {a[k]:.2f}>{b[k]:.2f}" for k in ('arm', 'far', 'close', 'burst', 'room', 'swing', 'lift', 'depth', 'y', 'ray', 'slid', 'air', 'held', 'near', 'fov', 'ball', 'ey') if abs(a[k] - b[k]) > 0.02 * max(1, abs(a[k]))]
                print(f"    t {a['t']:.1f} to {b['t']:.1f}, R {a['r']:.0f} to {b['r']:.0f}: size x{math.exp(s[min(n - 1, j + W)] - s[i]):.3f}; " + ', '.join(d)); i = j + W
            else: i += 1
sys.exit(1 if bad else 0)
