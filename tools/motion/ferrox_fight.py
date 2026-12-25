"""FERROX fights: key poses by hand (docs/MOTION.md, group B; fight lane). How it works: lib.py. Writes core/Body/Clips.FerroxFight.cs, played by core/Body/Mover.Blows.cs.
The clock is the one of deepmaw_fight.py: 0 to W it winds up, W to C it strikes, at C the rules hit, C to H it holds, H to 1 it recovers. A machine: straight lines between the keys. Made for the left arm, the other one is its mirror."""
from lib import *
W, C, H = 0.40, 0.50, 0.75
SPINE = ('spine_1', 'spine_2', 'chest')
def spine(c, ch, *keys, grow=0.15):
    for i, b in enumerate(SPINE): once(c, b, ch, *[(t, v * (1 + grow * i)) for t, v in keys])

def punch():
    """The springs unlock and the hull drops; the torso is cranked round at one speed, the arm folded back beside it, the head stays on its foe; it stops dead, rattles, locks. Then the piston fires: torso, shoulder and arm in one straight line. The blow comes back through the hull, the dampers swing out, and the arm is wound in again."""
    c = {}; once(c, 'hips', 'py', (0.05, -0.07), (0.08, -0.055), (0.30, -0.09), (W, -0.09), (C, -0.03), (0.56, -0.075), (0.64, -0.05), (0.88, 0.0)); once(c, 'hips', 'pz', (0.08, 0.0), (0.30, -0.12), (0.335, -0.10), (0.36, -0.108), (W, -0.108), (C, 0.17), (0.56, 0.11), (0.62, 0.13), (0.68, 0.12), (0.90, 0.0))
    once(c, 'hips', 'ry', (0.08, 0), (0.30, 9), (0.335, 7.5), (0.36, 8), (W, 8), (C, -8), (0.56, -6), (0.62, -7), (0.88, 0)); once(c, 'hips', 'rx', (0.08, 1), (0.30, -5), (0.335, -3.5), (W, -4), (C, 6), (0.56, 1), (0.62, 3), (0.88, 0))
    spine(c, 'ry', (0.08, 0), (0.30, 10), (0.335, 8.5), (0.36, 9.2), (W, 9.2), (C, -10), (0.56, -8), (0.62, -8.8), (0.68, -8.4), (0.90, 0)); spine(c, 'rx', (0.30, -2), (W, -2), (C, 3), (0.56, 0), (0.62, 1.2), (0.88, 0))
    once(c, 'neck_1', 'ry', (0.08, 0), (0.30, -10), (W, -10), (C, 11), (0.68, 9), (0.90, 0)); once(c, 'neck_2', 'ry', (0.08, 0), (0.30, -10), (W, -10), (C, 11), (0.68, 9), (0.90, 0)); once(c, 'head', 'ry', (0.08, 0), (0.30, -17), (W, -17), (C, 17), (0.68, 14), (0.90, 0)); once(c, 'head', 'rx', (0.30, 6), (W, 6), (C, -10), (0.56, 4), (0.62, -4), (0.68, 0))
    once(c, 'upperarm_L', 'rx', (0.08, -4), (0.30, 36), (0.335, 31), (0.36, 33), (W, 33), (C, -84), (0.56, -72), (0.62, -77), (0.68, -75), (0.90, -4)); once(c, 'forearm_L', 'rx', (0.08, -10), (0.30, -88), (0.335, -82), (W, -84), (C, 4), (0.56, -14), (0.62, -5), (0.68, -8), (0.82, -46), (0.94, -6)); once(c, 'upperarm_L', 'rz', (0.30, 12), (W, 12), (C, -4), (0.68, -3), (0.9, 0))
    once(c, 'upperarm_R', 'rx', (0.08, 3), (0.30, -26), (W, -26), (C, 14), (0.56, 9), (0.88, 0)); once(c, 'forearm_R', 'rx', (0.30, -28), (W, -28), (C, -8), (0.88, 0)); return c

rig('ferrox'); N = 65; clips = [('Punch', punch())]
src = '// written by tools/motion/ferrox_fight.py: change the key poses there, not here\nnamespace Deepmaw.Core.Body;\n\npublic static class ClipsFerroxFight\n{\n    /* %d rows, bones as in ClipsFerrox; the hips in 1/1000 R, turns in 1/100 of a degree */\n' % N
for name, c in clips:
    src += f'    public static readonly short[] {name} =\n    {{\n'
    for r in bake(name.lower(), c, False, n=N, hard=True): src += '        ' + ', '.join([str(round(v * 1000)) for v in r[:3]] + [str(round(v * 5729.5779513)) for v in r[3:]]) + ',\n'
    src += '    };\n'
open(os.path.join(ROOT, 'godot/core/Body/Clips.FerroxFight.cs'), 'w').write(src + '}\n'); print('fight written')
