#!/usr/bin/env python3
# python3 -I tools/port/houseeye.py <frames.csv of --script> ...   What the picture does that the mouse did not: tilts (more than 25 degrees a second over 0.1 s, each stretch once), distance of the eye by more than 20 % within a second, share and longest stretch in which a wall hides the hero.
import csv, sys, math
T = J = 0; F = 0.0; H = N = 0; L = 0.0; fast = 0; most = 0.0
for f in sys.argv[1:]:
    R = []
    for q in csv.DictReader(open(f)):
        try: R.append({k: float(q[k]) for k in ('t', 'r', 'eyeDist', 'pitch', 'lookPitch', 'lookYaw', 'hidden')})
        except (TypeError, ValueError, KeyError): pass
    R = R[210:]; n = len(R); t = j = 0; top = 0.0; last = -99; W = 6   # the cut from the entrance to the game lies in the first 3.5 s
    for i in range(n - W):
        a, b = R[i], R[i + W]; dt = b['t'] - a['t']
        if dt <= 0: continue
        w = abs(math.degrees((b['lookPitch'] - a['lookPitch'])) - 0) / dt; mouse = abs(math.degrees(b['pitch'] - a['pitch'])) / dt; own = max(0.0, w - mouse); top = max(top, own); fast += own > 60
        if own > 25:
            if i - last > 15: t += 1
            last = i
    i = 0
    while i < n - 60:
        k = [R[x]['eyeDist'] / R[x]['r'] / (R[i]['eyeDist'] / R[i]['r']) for x in range(i, i + 60)]
        x = next((x for x, v in enumerate(k) if v < 0.8 or v > 1.25), None)
        if x is None: i += 3
        else: j += 1; i += x + 30
    h = sum(q['hidden'] > 0 for q in R); run = best = 0
    for q in R: run = run + 1 if q['hidden'] > 0 else 0; best = max(best, run)
    m = n / 3600 or 1; print(f"  {f.split('/')[-2]}: R {R[0]['r']:.3g} to {R[-1]['r']:.3g}, {n / 60:.0f} s: tilts {t / m:.0f} a minute, fastest {top:.0f} degrees a second, jumps {j / m:.0f} a minute, hidden {100 * h / n:.1f} %, longest {best / 60:.1f} s")
    T += t; J += j; H += h; N += n; most = max(most, top); L = max(L, best / 60)
m = N / 3600; ok = T / m <= 4.5 and J / m <= 2.2 and H / N < 0.02 and most <= 60
print(f"{'PASS' if ok else 'FAIL'}  eye among houses: tilts {T / m:.1f} a minute, fastest {most:.0f} degrees a second ({fast} pictures over 60), jumps {J / m:.1f} a minute, hero hidden {100 * H / N:.1f} %, longest {L:.1f} s, in {m:.0f} minutes"); sys.exit(0 if ok else 1)
