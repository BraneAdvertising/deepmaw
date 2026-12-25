"""DEEPMAW: a heavy sea reptile on two legs. How it works: lib.py."""
from lib import *

def heavy():
    """A giant: it falls onto each foot, the weight goes over it, the breast sinks after the hips, the head after the breast, and the tail tells the step to its tip last of all."""
    c = {('hips', 'px'): sides([(0.08, 0.0), (0.42, 0.115), (0.7, 0.10)]), ('hips', 'py'): twice([(0.0, 0.03), (0.3, -0.06), (0.62, -0.02), (0.85, 0.03)]), ('hips', 'pz'): twice([(0.1, 0.03), (0.6, -0.03)]),
         ('hips', 'rx'): twice([(0.02, 0.0), (0.24, 4.5), (0.7, -2.5)]), ('hips', 'ry'): sides([(0.0, -13), (0.5, -1.5)]), ('hips', 'rz'): sides([(0.05, -1.5), (0.32, 7.5), (0.72, 4.0)])}
    yaw, sink, roll = sides([(0.06, 5.5), (0.55, 1.0)]), twice([(0.0, -1.0), (0.3, 3.0), (0.75, -2.2)]), sides([(0.05, 1.0), (0.32, -3.0), (0.72, -1.6)])
    for i, b in enumerate(('spine_1', 'spine_2', 'chest')): c[b, 'ry'] = late(yaw, 0.02 * i); c[b, 'rx'] = late(times(sink, 0.6 + 0.3 * i), 0.02 + 0.02 * i); c[b, 'rz'] = late(roll, 0.015 * i)
    nod = twice([(0.02, -2.0), (0.4, 8.5), (0.82, -5.5)])   # the head is heavy: it goes on down when the body has already stopped, and is thrown up again
    c['neck_1', 'rx'] = late(nod, 0.05); c['neck_2', 'rx'] = late(times(nod, 0.6), 0.075); c['head', 'rx'] = late(times(nod, -0.75), 0.045)
    c['neck_1', 'ry'] = late(times(yaw, -0.9), 0.07); c['neck_2', 'ry'] = late(times(yaw, -0.5), 0.10); c['head', 'ry'] = late(times(yaw, -0.5), 0.12); c['neck_1', 'rz'] = late(times(roll, -0.6), 0.06); c['head', 'rz'] = late(sides([(0.3, 4.0), (0.7, 2.0)]), 0.10)
    c['jaw', 'rx'] = late(twice([(0.0, 0.5), (0.3, 4.0), (0.6, 0.8)]), 0.05)
    for i, b in enumerate(TAIL): c[b, 'ry'] = late(sides([(0.02, 6.5 if i == 0 else 3.2 + 0.35 * i), (0.5, 0.8)]), 0.045 * i); c[b, 'rx'] = late(times(twice([(0.02, 0.5), (0.35, -1.0), (0.8, 0.9)]), 0.8 + 0.28 * i), 0.04 + 0.028 * i)
    arms(c, 1.0); return c

def arms(c, k):
    swing = sides([(0.1, 9.0), (0.55, 1.0)])
    for s, g in (('L', 1), ('R', -1)):
        c['upperarm_' + s, 'rx'] = late(times(swing, g * k), 0.06); c['forearm_' + s, 'rx'] = late(twice([(0.05, -4.0 * k), (0.4, 7.0 * k), (0.8, -5.0 * k)]), 0.05); c['hand_' + s, 'rx'] = late(twice([(0.05, -6.0 * k), (0.45, 13.0 * k), (0.85, -9.0 * k)]), 0.085)

def light():
    """A young one runs: the body pitches over the standing leg and stretches out in the air, the tail whips up and down behind it."""
    c = {('hips', 'px'): sides([(0.05, 0.0), (0.4, 0.05)]), ('hips', 'py'): twice([(0.0, 0.0), (0.25, -0.035), (0.75, 0.03)]), ('hips', 'rx'): twice([(0.0, -1.0), (0.25, 5.5), (0.72, -5.0)]), ('hips', 'ry'): sides([(0.0, -12), (0.5, -2)]), ('hips', 'rz'): sides([(0.05, 0), (0.3, 7), (0.7, 3)])}
    yaw, sink = sides([(0.05, 6), (0.55, 1)]), twice([(0.0, -1.5), (0.3, 3.0), (0.78, -3.2)])
    for i, b in enumerate(('spine_1', 'spine_2', 'chest')): c[b, 'ry'] = late(yaw, 0.02 * i); c[b, 'rx'] = late(sink, 0.03 * i); c[b, 'rz'] = late(sides([(0.3, -2.5), (0.7, -1)]), 0.02 * i)
    nod = twice([(0.05, -3), (0.42, 6.5), (0.85, -6)]); c['neck_1', 'rx'] = late(nod, 0.06); c['neck_2', 'rx'] = late(times(nod, 0.5), 0.09); c['head', 'rx'] = late(times(nod, -1.0), 0.05)
    c['neck_1', 'ry'] = late(times(yaw, -0.9), 0.06); c['neck_2', 'ry'] = late(times(yaw, -0.5), 0.09); c['head', 'ry'] = late(times(yaw, -0.6), 0.11); c['jaw', 'rx'] = late(twice([(0.0, 0.5), (0.35, 5), (0.7, 1)]), 0.05)
    for i, b in enumerate(TAIL): c[b, 'ry'] = late(sides([(0.02, 8 if i == 0 else 3 + 0.3 * i), (0.5, 1)]), 0.05 * i); c[b, 'rx'] = late(times(twice([(0.0, 0.8), (0.35, -1.5), (0.82, 1.6)]), 0.8 + 0.25 * i), 0.05 + 0.03 * i)
    arms(c, 1.4); return c

def start():
    """It gathers itself: back and down onto the hind legs, then the breast is thrown ahead, the neck reaches out and the tail comes up to balance it."""
    c = {}; once(c, 'hips', 'pz', (0.16, -0.10), (0.42, 0.07), (0.7, -0.01)); once(c, 'hips', 'py', (0.17, -0.10), (0.42, 0.03), (0.7, -0.01)); once(c, 'hips', 'rx', (0.16, -4.5), (0.40, 8.0), (0.68, -1.5))
    for i, b in enumerate(('spine_1', 'spine_2', 'chest')): d = 0.025 * i; once(c, b, 'rx', (0.15 + d, -2.0), (0.38 + d, 4.0), (0.68 + d, -1.0))
    once(c, 'neck_1', 'rx', (0.20, 9.0), (0.47, -9.0), (0.74, 2.0)); once(c, 'neck_2', 'rx', (0.23, 6.0), (0.5, -6.0), (0.77, 1.5)); once(c, 'head', 'rx', (0.18, -7.0), (0.47, 6.0), (0.75, -1.5)); once(c, 'jaw', 'rx', (0.42, 6.0), (0.7, 1.0))
    for i, b in enumerate(TAIL): d = 0.02 * i; once(c, b, 'rx', (0.16 + d, -1.6), (0.42 + d, 3.2), (0.70 + d, -0.8))
    for s in 'LR': once(c, 'upperarm_' + s, 'rx', (0.2, 14), (0.48, -16), (0.75, 4)); once(c, 'hand_' + s, 'rx', (0.26, -10), (0.54, 16), (0.8, -4))
    return c
def stop():
    """The mass goes on: hips and breast run up against the forward leg, the head swings down, the tail flies up behind; then everything rocks back and settles, the tip of the tail last."""
    c = {}; once(c, 'hips', 'pz', (0.17, 0.075), (0.46, -0.05), (0.74, 0.01)); once(c, 'hips', 'py', (0.2, -0.09), (0.46, 0.0), (0.74, -0.01)); once(c, 'hips', 'rx', (0.17, 7.5), (0.46, -5.0), (0.74, 1.2))
    for i, b in enumerate(('spine_1', 'spine_2', 'chest')): d = 0.025 * i; once(c, b, 'rx', (0.17 + d, 3.5), (0.46 + d, -3.0), (0.74 + d, 0.8))
    once(c, 'neck_1', 'rx', (0.24, 11.0), (0.53, -8.0), (0.8, 2.0)); once(c, 'neck_2', 'rx', (0.27, 6.0), (0.56, -5.0), (0.82, 1.2)); once(c, 'head', 'rx', (0.22, -6.0), (0.55, 6.0), (0.82, -1.5)); once(c, 'jaw', 'rx', (0.28, 7.0), (0.6, 1.0))
    for i, b in enumerate(TAIL): d = 0.022 * i; once(c, b, 'rx', (0.17 + d, 3.4), (0.46 + d, -2.4), (0.72 + d, 0.8))
    for s in 'LR': once(c, 'upperarm_' + s, 'rx', (0.22, -20), (0.52, 10), (0.8, -3)); once(c, 'hand_' + s, 'rx', (0.28, 18), (0.58, -10), (0.84, 3))
    return c
def turn():
    """To the left, held at 1 for as long as it turns: the head looks first, neck and breast follow, the hips lean in last, the tail is left outside and comes after."""
    c = {}
    hold(c, 'head', 'ry', 0.16, 11); hold(c, 'head', 'rz', 0.2, -5); hold(c, 'neck_2', 'ry', 0.22, 9); hold(c, 'neck_1', 'ry', 0.28, 9); hold(c, 'chest', 'ry', 0.36, 6); hold(c, 'spine_2', 'ry', 0.42, 6); hold(c, 'spine_1', 'ry', 0.48, 5)
    hold(c, 'chest', 'rz', 0.4, -3); hold(c, 'spine_1', 'rz', 0.45, -2); hold(c, 'hips', 'rz', 0.5, -5); hold(c, 'hips', 'px', 0.45, 0.07); hold(c, 'hips', 'py', 0.3, -0.05); hold(c, 'neck_1', 'rx', 0.25, 4); hold(c, 'head', 'rx', 0.25, -3)
    for i, b in enumerate(TAIL): hold(c, b, 'ry', min(0.72, 0.3 + 0.045 * i), 1.6 + 0.25 * i, 1.5)
    return c

def step(heavy):
    """One foot, one step: it stands from 0 to 0.5 and is in the air from 0.5 to 1. rx: the heel comes up over the ball (+) or the toes point up (-); ry: the toes curl under (+) or spread (-); px: out to the side, R;
    py: height, 1 = the step's own; pz: the way from where it stood to where it comes down, 0 to 1. The foot peels off, hangs behind for a moment while the knee pulls it up, swings through late and quickly, and is set down heel first, the toes after."""
    k = 1.0 if heavy else 0.85
    return {('step', 'rx'): [(0.0, -17 * k), (0.055, 0.0), (0.20, 0.0), (0.33, 22), (0.44, 47 * k), (0.5, 58 * k), (0.60, 76 * k), (0.72, 44), (0.84, -4), (0.94, -19 * k)],
            ('step', 'ry'): [(0.0, -10), (0.08, 0.0), (0.42, 0.0), (0.53, 6), (0.64, 34), (0.78, 14), (0.92, -14)],
            ('step', 'px'): [(0.0, 0.0), (0.5, 0.0), (0.68, 0.07 if heavy else 0.03), (0.9, 0.01)],
            # a small one's step is twice as long as its leg reaches: for a moment no foot stands. Then the one that leaves and the one that comes both skim the ground, and it does not hang over its shadow
            ('step', 'py'): [(0.0, 0.0), (0.5, 0.0), (0.56, 0.30), (0.68, 1.0), (0.8, 0.86), (0.9, 0.50), (0.965, 0.14)] if heavy else [(0.0, 0.0), (0.5, 0.0), (0.59, 0.07), (0.65, 0.42), (0.72, 1.0), (0.79, 0.72), (0.86, 0.16), (0.92, 0.04), (1.0, 0.0)],
            ('step', 'pz'): [(0.0, 0.0), (0.5, 0.0), (0.58, 0.05), (0.67, 0.24), (0.76, 0.58), (0.86, 0.90), (0.94, 1.0), (1.0, 1.0)]}

def reach(c, most):
    """A small one's step is longer than its legs: the whole pelvis swings round while the foot stands, the hip of the landing leg far ahead, that of the leaving one far behind; breast, neck and the root of the tail are held against it."""
    swing = sides([(0.0, -most), (0.06, -most), (0.56, most), (0.94, most)]); c = dict(c); c['hips', 'ry'] = swing
    for b, k in (('spine_1', 0.4), ('spine_2', 0.35), ('chest', 0.2)): c[b, 'ry'] = times(swing, -k)
    c[TAIL[0], 'ry'] = times(swing, -0.7); return c

write('deepmaw', [('Heavy', calm(heavy(), 0.5, 0.65, 0.25), True), ('Light', reach(calm(light(), 0.3, 0.35, 0.3), 22), True), ('Start', calm(start(), 0.85, 0.8, 0.8), False), ('Stop', calm(stop(), 0.85, 0.8, 0.8), False), ('Turn', turn(), False), ('Swim', beat(7, 0.03, 2.2, 5, 0.018), True), ('Under', beat(10, 0.045, 1.6, 8, 0.02, 1.0), True), ('Duck', duck(17, 7, 6, 16), False), ('Rise', rise(17, 5, 9), False), ('Veer', veer(9, 3.5, 7, -2.0), False)], (0.75, 0.95, 0.7), [('StepHeavy', step(True)), ('StepLight', step(False))])
