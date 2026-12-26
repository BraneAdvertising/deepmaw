#!/usr/bin/env python3
# The eye among houses (cut: more than 0.77 R, which was 0.6 before the arm grew by EyeArm.Tele, beside the hero from one picture to the next): python3 -I tools/port/towneye.py <files of --eyelog>. Per file and together: how often the eye comes nearer or goes farther by more than 20 % within a second (each stretch once), pictures with the eye inside a house, share of the time in which a wall hides the hero's middle.
import csv, sys
J = I = P = H = C = 0
for f in sys.argv[1:]:
    rows = []
    for q in csv.DictReader(open(f)):
        try: rows.append({k: float(v) for k, v in q.items()})
        except (TypeError, ValueError): pass
    W = 60; i = 120; jumps = []
    while i < len(rows) - W:
        a = rows[i]; hit = None
        for j in range(i + 1, i + W + 1):
            b = rows[j]; k = b['dist'] / a['dist']
            if k < 0.8 or k > 1.25: hit = (a, b, k); break
        if hit and hit[1]['t'] - a['t'] < 1.2: jumps.append(hit); i = j + 30   # half a second later a new one may begin
        else: i += 3
    step = [((b['ex'] - a['ex']) ** 2 + (b['ey'] - a['ey']) ** 2 + (b['ez'] - a['ez']) ** 2) ** 0.5 for a, b in zip(rows[120:], rows[121:])]; cuts = sum(v > 0.77 for v in step); C += cuts
    ins = sum(q['within'] for q in rows[120:]); hid = sum(q['hid'] for q in rows[120:]); n = max(1, len(rows) - 120); J += len(jumps); I += ins; P += n; H += hid
    print(f"  {f.split('/')[-1]}: R {rows[0]['r']:.3g} to {rows[-1]['r']:.3g}, {n / 60:.0f} s: {len(jumps)} jumps, {cuts} cuts (largest step {max(step):.2f} R), {ins:.0f} pictures inside a house, hidden {100 * hid / n:.1f} %   " + ' '.join(f"{a['t']:.0f}s:x{k:.2f}(room {a['room']:.2f}>{b['room']:.2f})" for a, b, k in jumps[:9]))
m = P / 3600; still = sum(1 for f in sys.argv[1:] if (lambda r: float(r[-2]['r']) < 1.05 * float(r[0]['r']))(list(csv.DictReader(open(f)))))
if still: print(f'FAIL  the hero did not play in {still} of the files'); sys.exit(1)
print(f"{'PASS' if J / m < 0.5 and I / P < 0.01 else 'FAIL'}  town eye: {J} jumps of over 20 % in {m:.0f} minutes ({4 * J / m:.1f} in four), {C} cuts, {I:.0f} pictures inside a house without a window, hidden {100 * H / P:.1f} % of the time")
sys.exit(0 if J / m < 0.5 and I / P < 0.01 else 1)
