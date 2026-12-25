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

def crank(k):
    """The wind-up of both bites: the springs drop the hull, the whole upper body is run back on its rails, the head tips up, the jaw opens in two clicks; lock; then it is fired."""
    return dict(hy=[(0.05, -0.08), (0.08, -0.065), (0.30, -0.10), (W, -0.10), (C, -0.03)], hz=[(0.08, 0.0), (0.30, -0.18 * k), (0.335, -0.155 * k), (0.36, -0.165 * k), (W, -0.165 * k), (C, 0.20)], hx=[(0.08, 2), (0.30, -11 * k), (0.335, -9 * k), (W, -9.5 * k), (C, 7)], sx=[(0.08, 1), (0.30, -5 * k), (0.335, -4 * k), (W, -4.4 * k), (C, 4)],
                n1=[(0.30, -9 * k), (W, -9 * k), (C, 6)], hd=[(0.12, 4), (0.30, 16 * k), (W, 16 * k), (0.47, -10), (C, -6)], jw=[(0.13, 0), (0.16, 20), (0.25, 20), (0.28, 44), (0.47, 46), (C, 16)])
def lay(c, p):
    once(c, 'hips', 'pz', *p['hz']); once(c, 'hips', 'py', *p['hy']); once(c, 'hips', 'rx', *p['hx']); spine(c, 'rx', *p['sx']); once(c, 'neck_1', 'rx', *p['n1']); once(c, 'head', 'rx', *p['hd']); once(c, 'jaw', 'rx', *p['jw'])
def guns(c, *keys):
    for s, g in (('L', 1), ('R', -1)): once(c, 'upperarm_' + s, 'rx', *[(t, a) for t, a, b, e in keys]); once(c, 'upperarm_' + s, 'rz', *[(t, b * g) for t, a, b, e in keys]); once(c, 'forearm_' + s, 'rx', *[(t, e) for t, a, b, e in keys])

def snap():
    """The quick one: fired, shut, one jolt, and the dampers throw it back."""
    c = {}; p = crank(0.7); p['hy'] += [(0.60, -0.07), (0.70, -0.04), (0.90, 0)]; p['hz'] += [(0.60, 0.14), (0.72, -0.05), (0.78, -0.02), (0.90, 0)]; p['hx'] += [(0.60, 3), (0.72, -4), (0.78, 1), (0.88, 0)]; p['sx'] += [(0.60, 2), (0.72, -2), (0.80, 0)]; p['n1'] += [(0.60, 3), (0.72, -5), (0.80, 0)]; p['hd'] += [(0.60, 2), (0.72, 5), (0.78, -2), (0.86, 0)]; p['jw'] += [(0.53, 2), (0.72, 2), (0.76, 12), (0.82, 12), (0.85, 0)]
    lay(c, p); once(c, 'chest', 'ry', (0.52, 0), (0.56, 7), (0.60, 5.5), (0.72, 5.5), (0.78, 0)); once(c, 'head', 'rz', (0.52, 0), (0.56, 9), (0.60, 7), (0.72, 7), (0.78, 0)); guns(c, (0.08, 0, 0, 0), (0.30, 24, 18, -40), (W, 22, 17, -38), (C, -32, 6, -14), (0.62, -28, 5, -16), (0.90, 0, 0, 0)); return c

def press():
    """It has hold: a press, no animal. Three jolts, each one closes the jaw a notch and drives the torso further round, always the same way, with a dead stop after each; then all drives go into reverse at once and the piece comes off. The jaw works it down in even strokes."""
    c = {}; p = crank(1.0); R = 0.675   # the rules tear here (Tuning.TearAt)
    p['hy'] += [(0.55, -0.08), (0.64, -0.10), (R, -0.10), (0.71, -0.02), (0.76, -0.05), (0.92, 0)]; p['hz'] += [(0.56, 0.14), (0.64, 0.10), (R, 0.10), (0.71, -0.17), (0.75, -0.13), (0.80, -0.14), (0.94, 0)]; p['hx'] += [(0.56, 4), (R, 5), (0.71, -9), (0.75, -5), (0.80, -6), (0.93, 0)]; p['sx'] += [(0.56, 3), (R, 4), (0.71, -4), (0.75, -2), (0.80, -2.5), (0.92, 0)]
    p['n1'] += [(0.56, 3), (R, 4), (0.71, -12), (0.80, -9), (0.93, 0)]; p['hd'] += [(0.56, 0), (R, 0), (0.71, -4), (0.80, 2), (0.93, 0)]; p['jw'] += [(0.54, 15), (0.55, 11), (0.59, 11), (0.60, 8), (0.64, 8), (0.65, 5), (0.72, 5), (0.75, 24), (0.78, 2), (0.81, 20), (0.84, 2), (0.87, 14), (0.90, 1)]; lay(c, p)
    def notch(b, ch, k): once(c, b, ch, *[(t, v * k) for t, v in ((0.52, 0), (0.545, 1.12), (0.555, 1), (0.585, 1), (0.61, 2.12), (0.62, 2), (0.645, 2), (R, 3.1), (0.71, -0.5), (0.75, 0.3), (0.80, 0))])
    notch('hips', 'ry', 3); notch('hips', 'rz', -2); notch('head', 'rz', -4)
    for i, b in enumerate(SPINE): notch(b, 'ry', 3 + 0.4 * i)
    guns(c, (0.08, 0, 0, 0), (0.30, 26, 24, -50), (0.335, 22, 22, -46), (W, 24, 23, -48), (C, -48, 10, -18), (R, -44, 8, -22), (0.71, -70, 6, -2), (0.80, -56, 6, -8), (0.94, 0, 0, 0)); return c

rig('ferrox'); N = 65; clips = [('Punch', punch()), ('Snap', snap()), ('Press', press())]
src = '// written by tools/motion/ferrox_fight.py: change the key poses there, not here\nnamespace Deepmaw.Core.Body;\n\npublic static class ClipsFerroxFight\n{\n    /* %d rows, bones as in ClipsFerrox; the hips in 1/1000 R, turns in 1/100 of a degree */\n' % N
for name, c in clips:
    src += f'    public static readonly short[] {name} =\n    {{\n'
    for r in bake(name.lower(), c, False, n=N, hard=True): src += '        ' + ', '.join([str(round(v * 1000)) for v in r[:3]] + [str(round(v * 5729.5779513)) for v in r[3:]]) + ',\n'
    src += '    };\n'
open(os.path.join(ROOT, 'godot/core/Body/Clips.FerroxFight.cs'), 'w').write(src + '}\n'); print('fight written')
