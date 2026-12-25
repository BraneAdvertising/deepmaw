"""GORMAUL: an ape on its knuckles, heavy in the shoulders; they lead, the hips are dragged after. How it works: lib.py."""
from lib import *

def start():
    """It leans back into its haunches, the head sinks between the shoulders, then shoulder and skull are thrown ahead with a grunt; the body rolls over the first arm."""
    c = {}; once(c, 'hips', 'pz', (0.20, -0.09), (0.46, 0.06), (0.74, -0.01)); once(c, 'hips', 'py', (0.20, -0.08), (0.48, 0.02), (0.74, -0.01)); once(c, 'hips', 'rx', (0.20, -2.5), (0.46, 6.0), (0.74, -1.0)); once(c, 'hips', 'rz', (0.22, 3.5), (0.52, -4.0), (0.8, 1.0))
    for i, b in enumerate(('spine_1', 'spine_2', 'chest')): d = 0.03 * i; once(c, b, 'rx', (0.18 + d, 1.0), (0.46 + d, 2.2), (0.74 + d, -0.6)); once(c, b, 'rz', (0.24 + d, 1.8), (0.54 + d, -2.4), (0.82 + d, 0.6)); once(c, b, 'ry', (0.24 + d, -2.0), (0.52 + d, 2.8), (0.8 + d, -0.6))
    once(c, 'neck_1', 'rx', (0.22, 10.0), (0.52, -10.0), (0.8, 2.5)); once(c, 'neck_2', 'rx', (0.24, 6.0), (0.55, -6.0), (0.82, 1.5)); once(c, 'head', 'rx', (0.20, -9.0), (0.52, 8.0), (0.8, -2.0)); once(c, 'head', 'rz', (0.3, -4.0), (0.6, 4.0)); once(c, 'jaw', 'rx', (0.3, 1.0), (0.5, 9.0), (0.75, 1.5))
    for i, b in enumerate(TAIL): d = 0.03 * i; once(c, b, 'rx', (0.2 + d, -3.0), (0.48 + d, 6.0), (0.74 + d, -1.5))
    return c
def stop():
    """The shoulders run up onto the fists, the rump rises behind, the head goes on down; it heaves back over the haunches, rocks from side to side and sinks into itself."""
    c = {}; once(c, 'hips', 'pz', (0.18, 0.08), (0.46, -0.06), (0.74, 0.01)); once(c, 'hips', 'py', (0.18, 0.02), (0.48, -0.09), (0.76, -0.015)); once(c, 'hips', 'rx', (0.18, 7.0), (0.46, -2.0), (0.76, 1.0)); once(c, 'hips', 'rz', (0.2, 3.0), (0.5, -3.5), (0.78, 1.2))
    for i, b in enumerate(('spine_1', 'spine_2', 'chest')): d = 0.03 * i; once(c, b, 'rx', (0.19 + d, 2.4), (0.48 + d, -1.0), (0.76 + d, 0.6)); once(c, b, 'rz', (0.22 + d, 2.0), (0.52 + d, -2.4), (0.8 + d, 0.8))
    once(c, 'neck_1', 'rx', (0.26, 11.0), (0.56, -9.0), (0.82, 3.0)); once(c, 'neck_2', 'rx', (0.28, 7.0), (0.58, -5.0), (0.84, 1.5)); once(c, 'head', 'rx', (0.22, -5.0), (0.56, 7.0), (0.82, -2.0)); once(c, 'head', 'rz', (0.3, 3.0), (0.62, -4.0), (0.85, 1.0)); once(c, 'jaw', 'rx', (0.28, 7.0), (0.5, 2.0), (0.7, 5.0))
    for i, b in enumerate(TAIL): d = 0.03 * i; once(c, b, 'rx', (0.18 + d, 6.0), (0.48 + d, -4.0), (0.74 + d, 1.5))
    return c
def turn():
    """The head swings round first, then the whole wall of the shoulders, rolling over the inner arm; the hips come last."""
    c = {}; hold(c, 'head', 'ry', 0.14, 11); hold(c, 'head', 'rz', 0.2, -6); hold(c, 'neck_1', 'ry', 0.2, 9); hold(c, 'neck_2', 'ry', 0.17, 7); hold(c, 'chest', 'ry', 0.3, 5); hold(c, 'spine_2', 'ry', 0.36, 5); hold(c, 'spine_1', 'ry', 0.44, 4)
    hold(c, 'chest', 'rz', 0.32, -2.5); hold(c, 'spine_2', 'rz', 0.38, -1.5); hold(c, 'hips', 'rz', 0.5, -1.0); hold(c, 'hips', 'py', 0.3, -0.015); hold(c, 'neck_1', 'rx', 0.22, 5); hold(c, 'head', 'rx', 0.22, -4)
    for i, b in enumerate(TAIL): hold(c, b, 'ry', 0.4 + 0.05 * min(i, 5), 5, 1.4)
    return c

def heavy(low=0.75):
    """The knuckle walk of a giant: left foot, left fist, right foot, right fist, a quarter of a stride apart. The shoulder goes ahead with its fist and comes down over it, the pelvis gives over the standing leg, the skull sinks after every fist and is hauled up again."""
    c = {('hips', 'px'): sides([(0.08, 0.0), (0.42, 0.06), (0.7, 0.05)]), ('hips', 'py'): twice([(0.0, 0.01), (0.3, -0.02), (0.7, 0.01)]), ('hips', 'rx'): twice([(0.05, -0.8), (0.4, 1.6), (0.8, -0.8)]), ('hips', 'ry'): sides([(0.0, -8), (0.5, -1)]), ('hips', 'rz'): sides([(0.05, -1), (0.32, 5), (0.72, 2.5)])}
    yaw, roll = sides([(0.0, 2.5), (0.46, -2.6), (0.95, -2.4)]), sides([(0.0, 3.0), (0.5, -0.5), (0.95, -3.0)])   # half a step later than the hips: the shoulders go with the fists
    for i, b in enumerate(('spine_1', 'spine_2', 'chest')): d = 0.015 * i; c[b, 'ry'] = late(times(yaw, 0.8 + 0.25 * i), d); c[b, 'rz'] = late(times(roll, 0.6 + 0.4 * i), d); c[b, 'rx'] = late(twice([(0.05, 0.6), (0.55, -0.5)]), d)
    nod = twice([(0.45, -2.5), (0.85, 6.0)]); c['neck_1', 'rx'] = late(nod, 0.02); c['neck_2', 'rx'] = late(times(nod, 0.6), 0.045); c['head', 'rx'] = late(times(nod, -0.9), 0.02); c['jaw', 'rx'] = late(twice([(0.4, 0.3), (0.85, 2.5)]), 0.05)
    c['neck_1', 'ry'] = late(times(yaw, -1.2), 0.05); c['neck_2', 'ry'] = late(times(yaw, -0.6), 0.07); c['head', 'ry'] = late(times(yaw, -0.6), 0.09); c['neck_1', 'rz'] = late(times(roll, -0.9), 0.03); c['head', 'rz'] = late(times(roll, -0.6), 0.07)
    for b, lean in (('hips', 5.0), ('spine_1', 6.0), ('spine_2', 5.0), ('chest', 2.0), ('neck_1', -8.0), ('neck_2', -5.0), ('head', -3.0)): c[b, 'rx'] = [(t, v + low * lean) for t, v in c[b, 'rx']]   # it lies forward over its fists as it goes, the back nearly level, and looks up from under its brow
    for i, b in enumerate(TAIL): c[b, 'ry'] = late(sides([(0.02, 7), (0.5, 1)]), 0.05 * i); c[b, 'rx'] = late(twice([(0.05, 1.5), (0.5, -1.5)]), 0.05 * i)
    return c

def light():
    c = heavy(0.38); return {(b, ch): times(k, 0.8 if ch != 'rx' else 0.7) for (b, ch), k in c.items()}

def gallop():
    """Once a stride: it is flung off both feet at 0, rocks over in the air and falls onto both fists at 0.5; the skull goes last each time."""
    c = {('hips', 'py'): [(0.08, -0.05), (0.36, 0.05), (0.60, 0.02), (0.85, 0.04)], ('hips', 'pz'): [(0.08, -0.04), (0.45, 0.05), (0.8, 0.0)], ('hips', 'rx'): [(0.10, -4.0), (0.36, 2.0), (0.60, 11.0), (0.86, 3.0)]}
    for i, b in enumerate(('spine_1', 'spine_2', 'chest')): c[b, 'rx'] = late([(0.06, 5.0), (0.34, 0.0), (0.60, 4.0), (0.86, 7.0)], 0.02 * i)
    c['neck_1', 'rx'] = [(0.12, -2.0), (0.42, -12.0), (0.70, 0.0), (0.9, -6.0)]; c['neck_2', 'rx'] = [(0.14, -2.0), (0.45, -8.0), (0.73, 0.0), (0.92, -4.0)]; c['head', 'rx'] = [(0.12, -2.0), (0.42, 3.0), (0.70, -8.0), (0.9, -3.0)]; c['jaw', 'rx'] = [(0.2, 1.0), (0.65, 7.0)]
    c['chest', 'rz'] = [(0.1, 0.0), (0.45, 3.0), (0.62, -3.0), (0.85, 0.0)]
    for i, b in enumerate(TAIL): c[b, 'rx'] = late([(0.1, 5.0), (0.6, -5.0)], 0.05 * i)
    return c

def foot(k):
    """A flat ape's foot: set down on the heel, rolled off over the ball, the toes let go last; it is carried low."""
    return {('step', 'rx'): [(0.0, -13 * k), (0.06, 0.0), (0.20, 0.0), (0.34, 16), (0.45, 38 * k), (0.5, 46 * k), (0.60, 58 * k), (0.73, 28 * k), (0.85, -5), (0.94, -15 * k)], ('step', 'ry'): [(0.0, -8), (0.08, 0.0), (0.44, 0.0), (0.54, 6), (0.65, 26), (0.8, 8), (0.92, -12)],
            ('step', 'px'): [(0.0, 0.0), (0.5, 0.0), (0.7, 0.05), (0.9, 0.01)], ('step', 'py'): [(0.0, 0.0), (0.5, 0.0), (0.58, 0.40), (0.70, 1.0), (0.82, 0.8), (0.92, 0.36), (0.97, 0.1)], ('step', 'pz'): [(0.0, 0.0), (0.5, 0.0), (0.58, 0.06), (0.67, 0.26), (0.77, 0.62), (0.87, 0.92), (0.94, 1.0), (1.0, 1.0)]}
def fist(k):
    """The knuckles are set down with the wrist behind them, the arm rolls over them like a stilt, and the wrist is far ahead when they are torn off; then the fist hangs limp, swings low out to the side and is thrown ahead."""
    return {('step', 'rx'): [(0.0, -24 * k), (0.10, -14), (0.25, 0.0), (0.40, 18), (0.5, 34 * k), (0.60, 50 * k), (0.74, 26), (0.87, -16), (0.95, -26 * k)], ('step', 'ry'): [(0.0, 0.0), (0.5, 0.0), (0.64, 16), (0.84, -8), (0.96, 0.0)],
            ('step', 'px'): [(0.0, 0.0), (0.5, 0.0), (0.7, 0.08 * k), (0.92, 0.01)], ('step', 'py'): [(0.0, 0.0), (0.5, 0.0), (0.58, 0.42), (0.71, 1.0), (0.84, 0.78), (0.93, 0.30), (0.975, 0.06)], ('step', 'pz'): [(0.0, 0.0), (0.5, 0.0), (0.58, 0.07), (0.68, 0.30), (0.79, 0.70), (0.88, 0.95), (0.94, 1.0), (1.0, 1.0)]}

write('gormaul', [('Heavy', heavy(), True), ('Light', light(), True), ('Gallop', gallop(), True), ('Start', bolder(start(), 1.4, 1.7), False), ('Stop', bolder(stop(), 1.4, 1.7), False), ('Turn', turn(), False), ('Swim', beat(9, 0.05, 3.5, 0, 0.03, 4.0), True), ('Under', beat(5, 0.06, 2.5, 0, 0.02), True), ('Duck', duck(16, 9, 5, 0), False), ('Rise', rise(20, 6, 16), False), ('Veer', veer(12, 5, 8, -3.0), False)], (0.95, 1.15, 0.8), [('StepHeavy', foot(1.0)), ('StepLight', foot(0.6)), ('HandHeavy', fist(1.0)), ('HandLight', fist(0.8))])
