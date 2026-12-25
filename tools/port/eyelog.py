#!/usr/bin/env python3
# Where the world seems to rush away: python3 -I tools/port/eyelog.py <file of --eyelog> [share of a second=0.12]
# Lists every stretch in which the eye's distance in metres grows by more than that share within a second (the player sees everything shrink), and what did it; and every picture in which R jumps by more than 0.5 % or eye / R by more than 2 %.
import csv, sys
rows = [{k: float(v) for k, v in r.items()} for r in csv.DictReader(open(sys.argv[1])) if r['pr'] and None not in r.values()];   # the last line may be half written
most = float(sys.argv[2]) if len(sys.argv) > 2 else 0.12
print(f'{len(rows)} pictures, {rows[-1]["t"]:.0f} s, R {rows[0]["r"]:.2f} to {max(r["r"] for r in rows):.4g}')
W = 60; i = 0; n = 0; causes = {}
def why(a, b):
    c = []; rate = lambda k: b[k] - a[k]
    if b['r'] / a['r'] > 1 + most / 3: c.append(f'R x{b["r"]/a["r"]:.3f}')
    if rate('room') > 0.04: c.append(f'walls let go: room {a["room"]:.2f}>{b["room"]:.2f}')
    if rate('burst') > 0.04: c.append(f'leap: burst {a["burst"]:.2f}>{b["burst"]:.2f}')
    if rate('far') > 0.02: c.append(f'fight far {a["far"]:.2f}>{b["far"]:.2f}')
    if rate('close') < -0.05: c.append('heavy hit ends')
    if abs(rate('zoom')) > 0.01: c.append('zoom key')
    if b['arm'] / a['arm'] > 1 + most / 3 and not c: c.append(f'arm {a["arm"]:.2f}>{b["arm"]:.2f}')
    if a['hidden'] != b['hidden'] or abs(rate('depth')) > 0.5: c.append(f'water: depth {a["depth"]:.1f}>{b["depth"]:.1f}')
    if abs(rate('lift')) > 0.08 or abs(rate('swing')) > 0.15: c.append('eye goes round')
    return c or ['?']
while i + W < len(rows):
    a = rows[i]; b = rows[i + W]
    if b['t'] - a['t'] < 1.2 and b['eye'] * b['r'] > (1 + most) * a['eye'] * a['r']:
        j = i
        while j + W < len(rows) - 1 and rows[j + W]['eye'] * rows[j + W]['r'] < rows[j + W + 1]['eye'] * rows[j + W + 1]['r']: j += 1
        b = rows[j + W]; w = why(a, b); n += 1
        for c in w: k = c.split(':')[0].split(' x')[0].split(' 0.')[0].split(' 1.')[0]; causes[k] = causes.get(k, 0) + 1
        if n <= 60: print(f'  {a["t"]:8.1f} s  R {a["r"]:10.4g}  world x{b["eye"]*b["r"]/(a["eye"]*a["r"]):.2f} smaller in {b["t"]-a["t"]:.1f} s   {"; ".join(w)}')
        i = j + W
    else: i += 6
print(f'{n} rushes', dict(sorted(causes.items(), key=lambda q: -q[1])))
jr = je = 0
for a, b in zip(rows, rows[1:]):
    if abs(b['r'] / a['r'] - 1) > 0.005: jr += 1; (jr <= 12) and print(f'  R jumps at {b["t"]:.2f} s: {a["r"]:.5g} > {b["r"]:.5g}, stomach {a["stomach"]:.2f}, stage {int(a["stage"])}')
    if abs(b['eye'] / a['eye'] - 1) > 0.02: je += 1; (je <= 12) and print(f'  eye / R jumps at {b["t"]:.2f} s, R {b["r"]:.4g}: {a["eye"]:.3f} > {b["eye"]:.3f}, room {a["room"]:.2f}>{b["room"]:.2f}, burst {b["burst"]:.2f}')
print(f'{jr} jumps of R, {je} of eye / R')
