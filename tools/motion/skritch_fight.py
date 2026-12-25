"""SKRITCH fights: key poses by hand (docs/MOTION.md, group B; fight lane). How it works: lib.py. Writes core/Body/Clips.SkritchFight.cs, played by core/Body/Mover.Blows.cs.
The clock is the one of deepmaw_fight.py: 0 to W it winds up, W to C it strikes, at C the rules hit, C to H it holds, H to 1 it recovers. The leap: 0 to 0.7 is the way through the air, 0.7 to 1 the landing. All four legs walk and stand where the walk (or the leap, Mover.Blows.cs) puts them: no rows for them here."""
from lib import *
W, C, H = 0.40, 0.50, 0.75
SPINE = ('spine_1', 'spine_2', 'chest')
def spine(c, ch, *keys, lag=0.008, grow=0.12):
    for i, b in enumerate(SPINE): once(c, b, ch, *[(min(0.99, t + lag * i), v * (1 + grow * i)) for t, v in keys])
def tail(c, ch, *keys, lag=0.012, grow=0.08):
    for i, b in enumerate(TAIL): once(c, b, ch, *[(min(0.985, t + lag * i), v * (1 + grow * i)) for t, v in keys])

def spring(c, k):
    """It coils like a spring: hind legs under the belly, back humped, nose tucked in, two quick shuffles of the rump; then the back snaps straight."""
    return dict(hz=[(0.10, 0.05), (0.30, 0.10 * k), (W, 0.09 * k), (C, 0.16)], hy=[(0.10, -0.03), (0.30, -0.10 * k), (W, -0.11 * k), (C, 0.03)], hx=[(0.12, -3), (0.31, -9 * k), (W, -9 * k), (C, 4)], sx=[(0.12, 3), (0.31, 7 * k), (W, 7.5 * k), (C, -5)],
                n1=[(0.12, -4), (0.31, -13 * k), (W, -14 * k), (C, 4)], hd=[(0.12, 4), (0.31, 12 * k), (W, 13 * k), (0.46, -12), (C, -4)], jw=[(0.20, 6), (W, 20), (0.465, 52), (C, 22)], tx=[(0.12, -0.6), (0.32, -2.4 * k), (W, -2.6 * k), (0.54, 2.2)])
def common(c, p):
    once(c, 'hips', 'pz', *p['hz']); once(c, 'hips', 'py', *p['hy']); once(c, 'hips', 'rx', *p['hx']); spine(c, 'rx', *p['sx']); once(c, 'neck_1', 'rx', *p['n1']); once(c, 'neck_2', 'rx', *[(t, 0.6 * v) for t, v in p['n1']]); once(c, 'head', 'rx', *p['hd']); once(c, 'jaw', 'rx', *p['jw']); tail(c, 'rx', *p['tx'])

def nip():
    """In, one snap, one pluck, and out again low and flat, the teeth chattering."""
    c = {}; p = spring(c, 0.6); p['hz'] += [(0.62, 0.02), (0.80, -0.12), (0.92, -0.04)]; p['hy'] += [(0.70, -0.06), (0.88, -0.05)]; p['hx'] += [(0.64, -2), (0.86, 1)]; p['sx'] += [(0.64, 2), (0.84, 3)]; p['n1'] += [(0.60, -9), (0.70, 2), (0.86, 5)]; p['hd'] += [(0.60, 4), (0.72, -6), (0.86, -4)]; p['jw'] += [(0.55, 2), (0.76, 3), (0.81, 13), (0.85, 2), (0.89, 11), (0.93, 1)]; p['tx'] += [(0.72, -1.2)]
    common(c, p); once(c, 'neck_1', 'ry', (0.52, 0), (0.59, 9), (0.67, -8), (0.82, 1)); once(c, 'head', 'rz', (0.52, 0), (0.60, 11), (0.68, -9), (0.82, 1)); tail(c, 'ry', (0.44, 0), (0.60, -3), (0.74, 2.6), (0.90, -0.8)); return c

def gnaw():
    """It has hold and shakes as a rat shakes: small and very fast, from the head backwards, five times, the whole length of it down to the tail; the hind legs dig in and it hangs back with all its weight. Then the rip; it throws the piece up, gulps and licks its teeth."""
    c = {}; p = spring(c, 1.0); R = 0.675   # the rules tear here (Tuning.TearAt)
    p['hz'] += [(0.55, 0.06), (0.66, -0.02), (R + 0.025, -0.18), (0.80, -0.14), (0.92, -0.02)]; p['hy'] += [(0.56, -0.07), (0.66, -0.09), (0.72, -0.02), (0.84, -0.03)]; p['hx'] += [(0.56, 3), (0.66, 4), (0.71, -7), (0.82, -3), (0.93, 1)]; p['sx'] += [(0.56, 2), (0.66, 3), (0.71, -4), (0.82, -1)]
    p['n1'] += [(0.56, 1), (0.66, 3), (0.71, -18), (0.79, -10), (0.86, -14), (0.94, 2)]; p['hd'] += [(0.56, 2), (0.66, 2), (0.71, -6), (0.79, -10), (0.86, 0), (0.94, 2)]; p['jw'] += [(0.53, 14), (0.67, 15), (0.71, 7), (0.77, 34), (0.80, 5), (0.84, 22), (0.87, 3), (0.91, 12), (0.95, 1)]; p['tx'] += [(0.62, -1.2), (0.73, 3.0), (0.86, -0.8)]; common(c, p)
    def shake(b, ch, k, d): once(c, b, ch, (0.505, 0), *[(t + d, v * k) for t, v in ((0.528, 0.7), (0.556, -0.95), (0.584, 1.0), (0.612, -1.05), (0.640, 1.1), (0.668, -1.0), (0.71, 1.2), (0.80, -0.3), (0.90, 0.1))])
    shake('head', 'rz', -9, 0); shake('head', 'ry', 5, 0); shake('neck_2', 'ry', 6, 0.003); shake('neck_1', 'ry', 7, 0.005)
    for i, b in enumerate(reversed(SPINE)): shake(b, 'ry', 4.5 - 0.6 * i, 0.009 + 0.004 * i); shake(b, 'rz', -3, 0.011 + 0.004 * i)
    shake('hips', 'ry', 3, 0.022); shake('hips', 'px', 0.02, 0.022)
    for i, b in enumerate(TAIL): shake(b, 'ry', -(2.0 + 0.35 * i), 0.026 + 0.003 * i)
    return c

def leap():
    """Off the hind legs: for a blink the whole rat is one line from the toes to the nose; at the top it draws itself together, jaws open, the tail steers; then the forelegs reach out. It lands on them, the back humps over them, the rump comes after, and it slides out low."""
    c = {}; once(c, 'hips', 'py', (0.03, -0.05), (0.14, 0.24), (0.38, 0.54), (0.58, 0.46), (0.70, 0.24), (0.80, -0.12), (0.92, -0.04)); once(c, 'hips', 'rx', (0.03, -4), (0.14, -20), (0.38, -6), (0.58, 6), (0.70, 11), (0.82, 4)); once(c, 'hips', 'pz', (0.03, -0.03), (0.14, 0.05), (0.70, 0.06), (0.80, 0.09))
    spine(c, 'rx', (0.03, 3), (0.14, -5), (0.36, 3), (0.56, -4), (0.70, -2), (0.79, 7), (0.92, 1)); once(c, 'neck_1', 'rx', (0.14, -4), (0.36, -8), (0.58, -10), (0.72, -8), (0.80, 4)); once(c, 'head', 'rx', (0.14, 6), (0.36, 2), (0.58, -8), (0.72, -6), (0.82, 5)); once(c, 'jaw', 'rx', (0.10, 8), (0.36, 30), (0.60, 48), (0.72, 10), (0.80, 4))
    tail(c, 'rx', (0.10, -2.2), (0.30, 1.6), (0.56, 3.2), (0.74, -2.0), (0.88, 0.4)); tail(c, 'ry', (0.20, 1.6), (0.48, -2.2), (0.76, 1.4)); return c

def hit_front():
    """In the face: the light body is stopped at the nose and piles up behind it; back humped, it skids backwards on stiff forelegs, flattens to the ground, and spits."""
    c = {}; once(c, 'hips', 'pz', (0.10, -0.06), (0.22, -0.24), (0.44, -0.18), (0.70, 0.0)); once(c, 'hips', 'py', (0.10, 0.07), (0.24, 0.02), (0.42, -0.13), (0.66, -0.09)); once(c, 'hips', 'rx', (0.10, 5), (0.24, -9), (0.44, -3), (0.70, 0)); spine(c, 'rx', (0.10, 9), (0.26, 5), (0.44, -3), (0.68, 1))
    once(c, 'neck_1', 'rx', (0.08, -26), (0.24, -16), (0.44, 9), (0.64, -4), (0.80, 0)); once(c, 'head', 'rx', (0.07, -22), (0.24, -4), (0.44, -8), (0.70, 0)); once(c, 'neck_1', 'ry', (0.09, 13), (0.28, 4), (0.50, -7), (0.72, 0)); once(c, 'head', 'rz', (0.09, -18), (0.28, 6), (0.52, 0), (0.60, 12), (0.66, -11), (0.72, 7), (0.80, 0)); once(c, 'jaw', 'rx', (0.09, 38), (0.26, 14), (0.46, 34), (0.62, 26), (0.80, 3))
    tail(c, 'rx', (0.12, 4.0), (0.30, 0.6), (0.50, -1.6), (0.74, 0.4)); tail(c, 'ry', (0.16, 3), (0.34, -4), (0.52, 3), (0.72, -1)); return c
def hit_side():
    """From its left: it is bent like a bow, thrown aside with its rump swinging out; the tail lashes round for balance and it whips its head back at whoever that was."""
    c = {}; once(c, 'hips', 'px', (0.13, -0.24), (0.34, -0.20), (0.62, 0.02)); once(c, 'hips', 'ry', (0.13, 14), (0.34, 10), (0.58, -5), (0.80, 0)); once(c, 'hips', 'rz', (0.13, 16), (0.32, 8), (0.56, -4)); once(c, 'hips', 'py', (0.10, 0.06), (0.32, -0.10), (0.60, -0.05)); spine(c, 'ry', (0.10, -13), (0.30, -9), (0.50, 9), (0.72, 0)); spine(c, 'rz', (0.10, -7), (0.32, -3), (0.56, 2))
    once(c, 'neck_1', 'ry', (0.09, -12), (0.26, 14), (0.46, 24), (0.66, 5), (0.84, 0)); once(c, 'head', 'ry', (0.10, -10), (0.28, 12), (0.48, 16), (0.68, 2)); once(c, 'head', 'rz', (0.10, 16), (0.32, -6), (0.56, 0)); once(c, 'jaw', 'rx', (0.10, 28), (0.28, 8), (0.46, 36), (0.60, 24), (0.78, 2)); tail(c, 'ry', (0.12, 5), (0.32, -6), (0.52, 4.4), (0.74, -1)); return c
def hit_back():
    """From behind: it shoots ahead with its belly to the ground and its back pressed in, all four legs hurrying; the head comes round to look."""
    c = {}; once(c, 'hips', 'pz', (0.14, 0.24), (0.38, 0.18), (0.68, -0.02)); once(c, 'hips', 'py', (0.10, -0.09), (0.36, -0.13), (0.66, -0.03)); once(c, 'hips', 'rx', (0.10, 9), (0.32, 3), (0.60, -3)); spine(c, 'rx', (0.10, -8), (0.34, -3), (0.60, 4), (0.80, 0)); once(c, 'neck_1', 'rx', (0.09, -22), (0.32, 8), (0.60, -5)); once(c, 'head', 'rx', (0.10, -10), (0.34, 4)); once(c, 'neck_1', 'ry', (0.30, 0), (0.50, 22), (0.70, 14), (0.88, 0)); once(c, 'head', 'ry', (0.30, 0), (0.50, 16), (0.70, 10), (0.88, 0)); once(c, 'jaw', 'rx', (0.10, 32), (0.36, 12), (0.54, 26), (0.76, 3))
    tail(c, 'rx', (0.09, 5), (0.26, -3), (0.48, 1.6), (0.70, 0)); return c
def fall():
    """Beaten, 0 to 0.7 until it lies: one last convulsion throws it up with its back arched; it comes down on its toes, reels once round its forelegs, the hind legs slip away and it flops on its side. 0.7 to 1: it bounces, being light; the tail slaps down twice, the jaw still snaps."""
    c = {}; once(c, 'hips', 'py', (0.07, 0.20), (0.15, 0.22), (0.26, -0.10), (0.36, -0.02), (0.50, -0.12), (0.68, 0.0), (0.74, 0.07), (0.80, 0.0)); once(c, 'hips', 'rx', (0.07, -12), (0.16, -5), (0.27, 7), (0.44, -4), (0.62, 0)); once(c, 'hips', 'ry', (0.24, 0), (0.36, -13), (0.50, 11), (0.66, 0)); once(c, 'hips', 'px', (0.24, 0), (0.36, 0.13), (0.50, -0.10), (0.66, 0)); spine(c, 'rx', (0.07, 12), (0.16, 7), (0.27, -4), (0.44, 5), (0.64, 0), (0.75, 4), (0.84, 0)); spine(c, 'ry', (0.24, 0), (0.37, 9), (0.51, -9), (0.66, 0))
    once(c, 'neck_1', 'rx', (0.06, -28), (0.16, -20), (0.28, 12), (0.46, -8), (0.68, -8), (0.74, 11), (0.80, 0), (0.86, 4)); once(c, 'head', 'rx', (0.06, -20), (0.18, -4), (0.30, 9), (0.50, -8), (0.72, 4)); once(c, 'neck_1', 'ry', (0.10, 12), (0.36, -14), (0.52, 14), (0.68, 0)); once(c, 'head', 'rz', (0.10, -16), (0.36, 14), (0.52, -12), (0.68, 0)); once(c, 'jaw', 'rx', (0.06, 44), (0.18, 26), (0.30, 6), (0.48, 32), (0.68, 12), (0.74, 2), (0.80, 20), (0.84, 3), (0.90, 14))
    tail(c, 'rx', (0.08, 4.5), (0.20, -2), (0.40, 2), (0.62, 3.6), (0.73, -2.4), (0.80, 1.6), (0.86, -0.8)); tail(c, 'ry', (0.24, 0), (0.38, 5), (0.52, -5.5), (0.68, 1)); return c
def rise():
    """Getting up: a twitch runs through it from the nose to the tail, twice; then it is on its belly in one roll, gathers its legs, and is up at once, low, shaking itself like a wet dog, quills rattling."""
    c = {}; once(c, 'head', 'rz', (0.06, 0), (0.09, 9), (0.12, -7), (0.16, 0), (0.22, 11), (0.26, -8), (0.31, 0)); once(c, 'neck_1', 'rx', (0.10, -8), (0.18, 0), (0.24, -12), (0.38, -20), (0.54, 6), (0.70, -5), (0.86, 0)); once(c, 'head', 'rx', (0.24, 4), (0.40, 12), (0.56, -8), (0.72, 0)); once(c, 'jaw', 'rx', (0.09, 10), (0.15, 1), (0.24, 14), (0.36, 4), (0.56, 22), (0.72, 4))
    spine(c, 'rx', (0.12, 2.5), (0.18, 0), (0.25, 4), (0.38, -5), (0.52, 7), (0.66, -2), (0.80, 0)); spine(c, 'ry', (0.28, 0), (0.42, 7), (0.56, -4), (0.68, 0)); once(c, 'hips', 'py', (0.40, 0), (0.54, -0.10), (0.66, 0.03), (0.78, -0.03)); once(c, 'hips', 'rx', (0.40, 0), (0.54, -6), (0.68, 3), (0.80, 0))
    def shake(b, ch, k, d): once(c, b, ch, (0.68, 0), *[(min(0.985, t + d), v * k) for t, v in ((0.71, 1), (0.745, -1), (0.78, 1), (0.815, -0.9), (0.85, 0.7), (0.885, -0.4), (0.92, 0.2))])
    shake('neck_1', 'ry', 8, 0); shake('neck_2', 'rz', 9, 0)
    for i, b in enumerate(reversed(SPINE)): shake(b, 'rz', 7 - i, 0.012 + 0.01 * i)
    shake('hips', 'rz', 4, 0.045)
    for i, b in enumerate(TAIL): shake(b, 'ry', 1.5 + 0.3 * i, 0.055)
    return c

rig('skritch'); N = 65; clips = [('Nip', nip()), ('Gnaw', gnaw()), ('Leap', leap()), ('HitFront', hit_front()), ('HitSide', hit_side()), ('HitBack', hit_back()), ('Fall', fall()), ('Rise', rise())]
src = '// written by tools/motion/skritch_fight.py: change the key poses there, not here\nnamespace Deepmaw.Core.Body;\n\npublic static class ClipsSkritchFight\n{\n    /* %d rows, bones as in ClipsSkritch; the hips in 1/1000 R, turns in 1/100 of a degree */\n' % N
for name, c in clips:
    src += f'    public static readonly short[] {name} =\n    {{\n'
    for r in bake(name.lower(), c, False, n=N): src += '        ' + ', '.join([str(round(v * 1000)) for v in r[:3]] + [str(round(v * 5729.5779513)) for v in r[3:]]) + ',\n'
    src += '    };\n'
open(os.path.join(ROOT, 'godot/core/Body/Clips.SkritchFight.cs'), 'w').write(src + '}\n'); print('fight written')
