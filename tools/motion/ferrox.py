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

write('ferrox', [('Start', bolder(start(), 1.5, 1.6), False), ('Stop', bolder(stop(), 1.3, 1.3), False), ('Turn', turn(), False)], (0.85, 1.7, 0.65), hard=('Start', 'Stop', 'Turn'))
