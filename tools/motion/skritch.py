"""SKRITCH: a rat, quick, low and nervous. The spine works like a bow, the nose is first everywhere, the tail is a whip. How it works: lib.py."""
from lib import *

def start():
    """It coils: hips under the body, back humped, nose to the ground; then the whole spine snaps straight and throws it ahead."""
    c = {}; once(c, 'hips', 'pz', (0.22, 0.08), (0.48, -0.03), (0.75, 0.01)); once(c, 'hips', 'py', (0.22, -0.05), (0.46, 0.02), (0.75, 0.0)); once(c, 'hips', 'rx', (0.22, -7.0), (0.46, 5.0), (0.72, -1.5))
    once(c, 'spine_1', 'rx', (0.22, 6.0), (0.47, -3.5), (0.74, 1.0)); once(c, 'spine_2', 'rx', (0.23, 3.5), (0.49, -3.0), (0.76, 1.0)); once(c, 'chest', 'rx', (0.24, 0.5), (0.5, -1.5), (0.78, 0.5))
    once(c, 'neck_1', 'rx', (0.18, -3.0), (0.46, -7.0), (0.74, 2.0)); once(c, 'neck_2', 'rx', (0.2, -2.0), (0.48, -4.0), (0.76, 1.0)); once(c, 'head', 'rx', (0.18, -5.0), (0.46, 8.0), (0.74, -2.0))
    for i, b in enumerate(TAIL): d = 0.02 * i; once(c, b, 'rx', (0.2 + d, 0.5), (0.46 + d, 2.6), (0.68 + d, -1.0)); once(c, b, 'ry', (0.25 + d, 3.5), (0.5 + d, -4.0), (0.74 + d, 1.5))
    return c
def stop():
    """It skids in low with the rump up, then the head shoots up and it is still but for the nose: two quick sniffs, one to each side; the tail lashes once more."""
    c = {}; once(c, 'hips', 'pz', (0.14, 0.07), (0.32, -0.03), (0.5, 0.0)); once(c, 'hips', 'py', (0.14, 0.01), (0.32, -0.03), (0.55, -0.015), (0.85, -0.015)); once(c, 'hips', 'rx', (0.14, 3.0), (0.32, -2.5), (0.55, -2.0), (0.85, -2.0))
    for i, b in enumerate(('spine_1', 'spine_2', 'chest')): d = 0.02 * i; once(c, b, 'rx', (0.14 + d, 0.3), (0.33 + d, -1.0), (0.85, -0.8))
    once(c, 'neck_1', 'rx', (0.16, -4.0), (0.36, -12.0), (0.5, -10.0), (0.86, -10.0)); once(c, 'neck_2', 'rx', (0.18, -2.0), (0.38, -8.0), (0.5, -7.0), (0.86, -7.0)); once(c, 'head', 'rx', (0.15, -5.0), (0.36, 6.0), (0.44, 2.0), (0.49, 8.0), (0.54, 2.0), (0.59, 8.0), (0.66, 4.0), (0.72, 9.0), (0.77, 4.0), (0.88, 4.0))
    once(c, 'head', 'ry', (0.38, 0.0), (0.46, 9.0), (0.60, 9.0), (0.68, -9.0), (0.84, -8.0)); once(c, 'jaw', 'rx', (0.2, 4.0), (0.4, 1.0))
    for i, b in enumerate(TAIL): d = 0.022 * i; once(c, b, 'rx', (0.14 + d, 2.6), (0.36 + d, -1.2), (0.6 + d, 0.3)); once(c, b, 'ry', (0.18 + d, -4.5), (0.4 + d, 4.5), (0.62 + d, -2.0))
    return c
def turn():
    """The nose darts round and the spine follows vertebra by vertebra, until the whole rat is a bow; the tail is flung to the outside."""
    c = {}; hold(c, 'head', 'ry', 0.10, 14); hold(c, 'neck_2', 'ry', 0.14, 9); hold(c, 'neck_1', 'ry', 0.18, 9); hold(c, 'chest', 'ry', 0.25, 6); hold(c, 'spine_2', 'ry', 0.32, 7); hold(c, 'spine_1', 'ry', 0.38, 7)
    hold(c, 'head', 'rz', 0.14, -7); hold(c, 'chest', 'rz', 0.3, -2); hold(c, 'hips', 'rz', 0.4, -2); hold(c, 'neck_1', 'rx', 0.12, -6); hold(c, 'neck_2', 'rx', 0.12, -3); hold(c, 'head', 'rx', 0.12, 6); hold(c, 'chest', 'rx', 0.2, -2)
    for i, b in enumerate(TAIL): hold(c, b, 'ry', min(0.72, 0.25 + 0.05 * i), 2.4 + 0.3 * i, 1.8)
    return c

def heavy():
    """A walking rat: the back is a wave that runs from the rump to the nose with every step, side to side like a lizard's, up and down as the hind leg comes under; low, the head held still and the nose going."""
    c = {('hips', 'px'): sides([(0.08, 0.0), (0.42, 0.04), (0.7, 0.03)]), ('hips', 'py'): twice([(0.0, 0.0), (0.3, -0.012), (0.7, 0.01)]), ('hips', 'rx'): twice([(0.0, -1.0), (0.5, 0.8)]), ('hips', 'ry'): sides([(0.0, -11), (0.5, -1.5)]), ('hips', 'rz'): sides([(0.05, -1), (0.32, 5), (0.72, 2.5)])}
    yaw = sides([(0.02, 6.0), (0.5, 0.0), (0.9, -5.0)])
    for i, b in enumerate(('spine_1', 'spine_2', 'chest')): d = 0.05 * i; c[b, 'ry'] = late(times(yaw, 1.1 - 0.15 * i), d); c[b, 'rx'] = late(twice([(0.0, 0.9), (0.5, -0.8)]), d); c[b, 'rz'] = late(sides([(0.3, -2.0), (0.75, -1.0)]), d)
    nod = twice([(0.35, -2.5), (0.85, 2.0)]); c['neck_1', 'rx'] = [(t, v - 3.0) for t, v in late(nod, 0.03)]; c['neck_2', 'rx'] = [(t, v - 2.0) for t, v in late(times(nod, 0.6), 0.06)]; c['head', 'rx'] = [(t, v + 3.0) for t, v in late(times(nod, -1.1), 0.05)]
    c['neck_1', 'ry'] = late(times(yaw, -0.6), 0.16); c['neck_2', 'ry'] = late(times(yaw, -0.6), 0.19); c['head', 'ry'] = late(times(yaw, -0.7), 0.21); c['head', 'rz'] = late(sides([(0.3, 2.5), (0.75, 1.0)]), 0.15)
    for b, lift in (('hips', -3.5), ('spine_1', -2.5), ('spine_2', -2.0), ('chest', -1.0), ('neck_1', 3.0), ('neck_2', 2.0), ('head', 3.0)): c[b, 'rx'] = [(t, v + lift) for t, v in c[b, 'rx']]   # the breast is carried clear of the ground
    for i, b in enumerate(TAIL): c[b, 'ry'] = late(sides([(0.02, 9 if i == 0 else 3.6 + 0.3 * i), (0.5, 1.0)]), 0.06 * i); c[b, 'rx'] = late(times(twice([(0.0, 0.6), (0.4, -0.8), (0.8, 0.6)]), 0.6 + 0.12 * i), 0.05 * i)
    return c

def light():
    """A young one scurries: the back works harder, bending and stretching, the tail lashes."""
    c = heavy(); return {(b, ch): (times(k, 1.5) if ch == 'rx' and b.startswith('spine') else times(k, 1.15) if ch == 'ry' else k) for (b, ch), k in c.items()}

def gallop():
    """The bound of a small one, once a stride: both hind feet push at 0, the whole back is stretched out in the air at 0.3, the hands take the ground at 0.5, the back humps up and the hind legs are pulled through under it at 0.85."""
    c = {('hips', 'py'): [(0.08, -0.03), (0.34, 0.05), (0.58, -0.01), (0.84, 0.05)], ('hips', 'pz'): [(0.05, -0.03), (0.35, 0.05), (0.85, -0.04)], ('hips', 'rx'): [(0.06, -10.0), (0.34, 1.0), (0.58, 2.5), (0.86, -11.0)]}
    back = [(0.04, 5.0), (0.32, -6.0), (0.58, -2.0), (0.86, 9.0)]
    for i, b in enumerate(('spine_1', 'spine_2', 'chest')): c[b, 'rx'] = late(times(back, (1.0, 0.9, 0.4)[i]), 0.025 * i)
    c['chest', 'rx'] = [(t, v - 3.0) for t, v in c['chest', 'rx']]
    c['neck_1', 'rx'] = [(0.08, 1.0), (0.36, 1.0), (0.62, -9.0), (0.9, -9.0)]; c['neck_2', 'rx'] = [(0.1, 2.0), (0.38, 1.0), (0.64, -6.0), (0.92, -4.0)]; c['head', 'rx'] = [(0.08, 0.0), (0.36, 2.0), (0.62, 6.0), (0.9, 1.0)]
    for i, b in enumerate(TAIL): c[b, 'rx'] = late([(0.1, 1.6), (0.4, -1.6), (0.7, 1.4), (0.92, -1.2)], 0.045 * i); c[b, 'ry'] = late([(0.0, 2.0), (0.5, -2.0)], 0.06 * i)
    return c

def foot(k):
    """A long hind foot, set down flat and quickly, peeled off over the toes and snatched up under the belly."""
    return {('step', 'rx'): [(0.0, -8), (0.05, 0.0), (0.20, 0.0), (0.33, 20), (0.44, 46 * k), (0.5, 58 * k), (0.58, 74 * k), (0.72, 40), (0.85, 0), (0.94, -9)], ('step', 'ry'): [(0.0, -6), (0.06, 0.0), (0.42, 0.0), (0.53, 8), (0.63, 34), (0.78, 12), (0.92, -10)],
            ('step', 'px'): [(0.0, 0.0), (0.5, 0.0), (0.68, 0.04), (0.9, 0.0)], ('step', 'py'): [(0.0, 0.0), (0.5, 0.0), (0.56, 0.45), (0.66, 1.0), (0.8, 0.75), (0.91, 0.32), (0.97, 0.08)], ('step', 'pz'): [(0.0, 0.0), (0.5, 0.0), (0.57, 0.06), (0.66, 0.28), (0.76, 0.64), (0.86, 0.93), (0.93, 1.0), (1.0, 1.0)]}
def paw(k):
    """The hand: laid down with the fingers spread, rolled over the finger tips, tucked up limp against the breast and stretched out again."""
    return {('step', 'rx'): [(0.0, -10 * k), (0.07, 0.0), (0.24, 0.0), (0.38, 20), (0.5, 48 * k), (0.60, 72 * k), (0.74, 45), (0.87, -4), (0.95, -12 * k)], ('step', 'ry'): [(0.0, -8), (0.1, 0.0), (0.4, 0.0), (0.52, 10), (0.66, 40), (0.82, 5), (0.93, -14)],
            ('step', 'px'): [(0.0, 0.0), (0.5, 0.0), (0.7, 0.03), (0.92, 0.0)], ('step', 'py'): [(0.0, 0.0), (0.5, 0.0), (0.57, 0.5), (0.69, 1.0), (0.82, 0.72), (0.92, 0.28), (0.97, 0.06)], ('step', 'pz'): [(0.0, 0.0), (0.5, 0.0), (0.57, 0.06), (0.67, 0.29), (0.78, 0.68), (0.88, 0.95), (0.94, 1.0), (1.0, 1.0)]}

write('skritch', [('Heavy', heavy(), True), ('Light', light(), True), ('Gallop', bolder(gallop(), 1.7, 1.8), True), ('Start', start(), False), ('Stop', stop(), False), ('Turn', turn(), False), ('Swim', beat(5, 0.025, 1.0, 4, 0.008), True), ('Under', beat(8, 0.035, 1.8, 6, 0.015, 1.5), True), ('Duck', duck(15, 8, 4, 14), False), ('Rise', rise(17, 5, 18), False), ('Veer', veer(12, 5, 6, -2.4), False)], (0.5, 1.0, 0.45), [('StepHeavy', foot(1.0)), ('StepLight', foot(0.8)), ('HandHeavy', paw(1.0)), ('HandLight', paw(0.65))])
