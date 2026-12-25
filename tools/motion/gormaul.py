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

write('gormaul', [('Start', bolder(start(), 1.4, 1.7), False), ('Stop', bolder(stop(), 1.4, 1.7), False), ('Turn', turn(), False)], (0.95, 1.15, 0.8))
