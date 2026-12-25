#!/usr/bin/env python3
# How much the eye jumps in a fight: python3 -I tools/port/fightarm.py <files of --eyelog>. Largest change of its distance to the hero, and of the arm, within one second (60 pictures), stretches with a wall in the way aside.
# The true distance, not the depth in the picture: when the view only turns (heat ray over the shoulder) the depth falls by 15 % and nothing comes nearer.
# FAIL: nearer by more than 6 %, farther by more than 12 %, or less than 10 s of fight in the file.
import csv, sys
bad = 0
for f in sys.argv[1:]:
    rows = []
    for q in csv.DictReader(open(f)):
        try: rows.append({k: float(v) for k, v in q.items()})
        except (TypeError, ValueError): pass   # the last line may be half written
    W = 60; low = high = arm = by = 0.0; at = up = 0.0; fight = sum(q['far'] != 1 or q['close'] > 0 for q in rows) / 60
    for i in range(120, len(rows) - W):
        a, b = rows[i], rows[i + W]
        if b['t'] - a['t'] > 1.2: continue
        k = b['dist'] * b['r'] / (a['dist'] * a['r']) - 1; wall = any(q.get('slid', 0) > 0 for q in rows[i:i + W + 1])
        if wall: by = max(by, abs(k)); continue
        rooms = [q['room'] for q in rows[max(0, i - W):i + W + 1]]
        if min(rooms) < max(rooms) - 0.02: continue
        x = b['dist'] * b['r'] / (a['dist'] * a['r']) - 1; y = b['arm'] * b['r'] / (a['arm'] * a['r']) - 1
        if x < low: low, at = x, a['t']
        if x > high: high, up = x, a['t']
        arm = min(arm, y)
    seen = [q['foe'] for q in rows if q.get('foe', 0) > 0]; out = 100 * sum(v > 1 for v in seen) / max(1, len(seen))
    ok = low > -0.06 and high < 0.12 and fight > 10; bad += not ok
    print(f"{'PASS' if ok else 'FAIL'}  {f.split('/')[-1]}: R {rows[0]['r']:.3g} to {rows[-1]['r']:.3g}, {fight:.0f} s of fight: nearer {-100 * low:.0f} % (at {at:.0f} s; the arm alone {-100 * arm:.0f} %), farther {100 * high:.0f} % (at {up:.0f} s) in a second; beside houses, not judged here (towneye.sh does): {100 * by:.0f} %; the other one out of the picture {out:.0f} % of {len(seen) / 60:.0f} s")
sys.exit(bad)
