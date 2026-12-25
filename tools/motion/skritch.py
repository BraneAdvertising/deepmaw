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

write('skritch', [('Start', start(), False), ('Stop', stop(), False), ('Turn', turn(), False)], (0.5, 1.0, 0.45))
