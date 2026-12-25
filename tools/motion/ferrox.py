"""FERROX: a machine moved by motors. Straight lines between the keys: it starts at once, stops hard and settles with a short rattle; its torso turns apart from its legs. How it works: lib.py."""
from lib import *

def start():
    """The springs unlock and the hull drops, it waits, then the drive takes hold and tips it ahead; the head stays level all the time."""
    c = {}; once(c, 'hips', 'py', (0.07, -0.065), (0.11, -0.055), (0.30, -0.055), (0.44, -0.01), (0.5, -0.02)); once(c, 'hips', 'pz', (0.28, -0.035), (0.42, 0.05), (0.5, 0.04), (0.8, 0.01))
    once(c, 'hips', 'rx', (0.26, -1.5), (0.41, 6.0), (0.47, 5.0), (0.53, 5.5), (0.8, 1.0)); once(c, 'spine_2', 'rx', (0.28, -1.0), (0.43, 3.5), (0.49, 2.8), (0.8, 0.5)); once(c, 'head', 'rx', (0.28, 2.5), (0.42, -9.0), (0.48, -8.0), (0.8, -1.5))
    for s in 'LR': once(c, 'upperarm_' + s, 'rx', (0.08, 3), (0.28, 3), (0.42, -9), (0.48, -6), (0.55, -7)); once(c, 'forearm_' + s, 'rx', (0.1, 2), (0.3, 2), (0.45, -8), (0.52, -6))
    return c
def stop():
    """The brakes bite: the hull tips over its feet and is thrown back by the dampers, swings out in three ever smaller strokes, and only then the hydraulics let it down."""
    c = {}; once(c, 'hips', 'pz', (0.10, 0.07), (0.20, -0.03), (0.29, 0.015), (0.37, -0.007), (0.45, 0.0)); once(c, 'hips', 'rx', (0.10, 8.5), (0.20, -4.0), (0.29, 2.0), (0.37, -1.0), (0.45, 0.0))
    once(c, 'hips', 'py', (0.10, -0.015), (0.2, -0.03), (0.5, -0.03), (0.66, -0.085), (0.70, -0.075), (0.85, -0.075)); once(c, 'spine_2', 'rx', (0.11, 4.5), (0.21, -2.5), (0.30, 1.2), (0.38, -0.6), (0.46, 0.0)); once(c, 'chest', 'ry', (0.12, 2.0), (0.22, -1.5), (0.31, 0.8), (0.4, 0.0))
    once(c, 'head', 'rx', (0.10, -8.0), (0.21, 5.0), (0.30, -2.2), (0.38, 1.0), (0.46, 0.0))
    for s in 'LR': once(c, 'upperarm_' + s, 'rx', (0.12, -15), (0.23, 8), (0.32, -4), (0.41, 2), (0.5, 0)); once(c, 'forearm_' + s, 'rx', (0.13, -8), (0.24, 5), (0.33, -2.5), (0.42, 1), (0.5, 0))
    return c
def turn():
    """Like a turret: the head snaps round, the torso is driven after it at one speed and stops dead, the hips stay with the feet."""
    c = {}; hold(c, 'head', 'ry', 0.10, 10, 1.08); hold(c, 'chest', 'ry', 0.24, 10, 1.06); hold(c, 'spine_2', 'ry', 0.24, 8, 1.06); hold(c, 'spine_1', 'ry', 0.24, 5, 1.06); hold(c, 'hips', 'py', 0.12, -0.035, 1.3)
    for s, g in (('L', 1), ('R', -1)): hold(c, 'upperarm_' + s, 'rx', 0.3, 5 * g, 1.2)
    return c

def heavy():
    """The walk of a machine: it drops onto the foot, the dampers catch it with one short rebound, the hull stays level while the drive carries it over; the torso is turned against the legs by its own motor, at one speed, with a halt at each end."""
    c = {('hips', 'px'): sides([(0.10, 0.0), (0.34, 0.06), (0.74, 0.06)]), ('hips', 'py'): twice([(0.0, 0.0), (0.13, -0.028), (0.25, -0.012), (0.36, -0.018), (0.75, 0.008)]), ('hips', 'rx'): twice([(0.0, 0.0), (0.14, 1.8), (0.27, -0.7), (0.4, 0.2)]), ('hips', 'ry'): sides([(0.0, -8), (0.12, -8), (0.88, 7.0)]), ('hips', 'rz'): sides([(0.08, 0.0), (0.3, 3.0), (0.75, 3.0)])}
    torso = sides([(0.0, 4.5), (0.16, 4.5), (0.86, -4.2)])
    for b, k in (('spine_1', 0.7), ('spine_2', 1.0), ('chest', 1.0)): c[b, 'ry'] = late(times(torso, k), 0.02)
    c['spine_1', 'rz'] = late(sides([(0.08, 0.0), (0.3, -1.6), (0.75, -1.6)]), 0.01); c['chest', 'rz'] = late(sides([(0.08, 0.0), (0.3, -1.2), (0.75, -1.2)]), 0.02)
    c['head', 'rx'] = late(twice([(0.0, 0.0), (0.14, -1.6), (0.27, 0.9), (0.4, -0.2)]), 0.01); c['head', 'ry'] = late(times(torso, -0.9), 0.03)
    for s, g in (('L', 1), ('R', -1)): c['upperarm_' + s, 'rx'] = late([(t, 6 * g * v / 4.5) for t, v in torso] , 0.03); c['forearm_' + s, 'rx'] = late(twice([(0.0, 0.0), (0.15, 4.5), (0.3, -2.0), (0.42, 0.5)]), 0.02)
    return c

def light():
    """The small one steps farther than its legs reach: the whole pelvis swings round with the leading leg, and the torso is held against it."""
    c = heavy(); c = {(b, ch): times(k, 0.8 if ch != 'py' else 0.5) for (b, ch), k in c.items()}; more = 16 / 8 / 0.8
    c['hips', 'ry'] = times(c['hips', 'ry'], more)
    for b in ('spine_1', 'spine_2', 'chest'): c[b, 'ry'] = times(c[b, 'ry'], 1.75)
    return c

def foot(k):
    """A plate: unlatched at the heel, tipped over its front edge, then levelled in the air by its own motor, carried ahead at one speed, held still over the spot and stamped down flat."""
    return {('step', 'rx'): [(0.0, -7 * k), (0.03, 0.0), (0.30, 0.0), (0.42, 20 * k), (0.5, 34 * k), (0.56, 40 * k), (0.66, 4), (0.72, 0.0), (0.88, 0.0), (0.93, -9 * k), (0.99, -7 * k)],
            ('step', 'px'): [(0.0, 0.0), (0.5, 0.0), (0.62, 0.03), (0.84, 0.03), (0.92, 0.0)], ('step', 'py'): [(0.0, 0.0), (0.5, 0.0), (0.62, 0.85), (0.70, 1.0), (0.86, 0.95), (0.90, 0.80), (0.985, 0.03)] if k == 1 else [(0.0, 0.0), (0.5, 0.0), (0.59, 0.06), (0.66, 0.6), (0.72, 1.0), (0.79, 0.8), (0.86, 0.12), (0.92, 0.03), (1.0, 0.0)], ('step', 'pz'): [(0.0, 0.0), (0.5, 0.0), (0.56, 0.05), (0.88, 0.97), (0.92, 1.0), (1.0, 1.0)]}

write('ferrox', [('Heavy', heavy(), True), ('Light', light(), True), ('Start', bolder(start(), 1.5, 1.6), False), ('Stop', bolder(stop(), 1.3, 1.3), False), ('Turn', turn(), False), ('Swim', beat(2.5, 0.012, 0.8, 2, 0.02), True), ('Under', beat(1.5, 0.02, 0.4, 2, 0.008), True), ('Duck', duck(4, 5, 0, 12), False), ('Rise', rise(6, 4, 0), False), ('Veer', veer(5, 4, 12, 0), False)], (0.85, 1.7, 0.65), [('StepHeavy', foot(1.0)), ('StepLight', foot(0.9))], hard=('Start', 'Stop', 'Turn', 'StepHeavy', 'StepLight'))
