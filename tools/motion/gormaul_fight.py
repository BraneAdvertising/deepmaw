"""GORMAUL fights: key poses by hand (docs/MOTION.md, group B; fight lane). How it works: lib.py. Writes core/Body/Clips.GormaulFight.cs, played by core/Body/Mover.Blows.cs.
The clock is the one of deepmaw_fight.py: 0 to W it winds up, W to C it strikes, at C the rules hit, C to H it holds, H to 1 it recovers.
Its arms walk, the walk places them; so the rows of an arm are no turns here but what the arm does, seen from the shoulder: upperarm rx how far it is raised (0 hangs a little ahead, 90 straight ahead, 160 over the head), upperarm rz how far out to its side, forearm rx how much it is bent (57 is a right angle), hand rx how far it is off the ground (0 to 100).
The hook is made for the left fist, the other one is its mirror."""
from lib import *
W, C, H = 0.40, 0.50, 0.75
SPINE = ('spine_1', 'spine_2', 'chest')
def spine(c, ch, *keys, lag=0.01, grow=0.12):
    for i, b in enumerate(SPINE): once(c, b, ch, *[(min(0.99, t + lag * i), v * (1 + grow * i)) for t, v in keys])
def arm(c, s, up, out, bend, free, d=0.0):
    g = 1 if s == 'L' else -1; k = lambda keys, f=1: [(min(0.99, t + d), v * f) for t, v in keys]
    once(c, 'upperarm_' + s, 'rx', *k(up)); once(c, 'upperarm_' + s, 'rz', *k(out, g)); once(c, 'forearm_' + s, 'rx', *k(bend)); once(c, 'hand_' + s, 'rx', *k(free))

def slam():
    """Both fists. It sinks and gathers them under its breast; then the whole trunk goes up onto the haunches, the fists over its head, the foe still in its eye; a breath of stillness; and all of it comes down at once: belly first, shoulders after, fists last. It lies on its blow for a moment and pushes itself up from it."""
    c = {}; once(c, 'hips', 'py', (0.09, -0.09), (0.32, 0.05), (W, 0.07), (C, -0.07), (0.62, -0.13), (0.85, -0.03)); once(c, 'hips', 'pz', (0.09, 0.02), (0.33, -0.11), (W, -0.12), (C, 0.07), (0.63, 0.10), (0.86, 0.02)); once(c, 'hips', 'rx', (0.09, 5), (0.32, -34), (W, -38), (C, -6), (0.62, 4), (0.86, 1))
    spine(c, 'rx', (0.09, 5), (0.31, -7), (W, -9), (C, 10), (0.62, 12), (0.86, 2)); once(c, 'hips', 'rz', (0.32, 4), (C, -2), (0.8, 0.5))
    once(c, 'neck_1', 'rx', (0.09, 7), (0.31, 6), (W, 10), (C, -8), (0.62, -4), (0.86, -2)); once(c, 'head', 'rx', (0.09, -6), (0.31, 18), (W, 22), (C, -14), (0.62, -12), (0.86, 3)); once(c, 'jaw', 'rx', (0.12, 4), (0.32, 22), (W, 34), (C, 46), (0.64, 22), (0.84, 4))
    for s, d in (('L', 0.0), ('R', 0.012)): arm(c, s, [(0.09, 6), (0.32, 112), (W, 118), (C, 74), (0.63, 40), (0.84, 6)], [(0.10, -4), (0.31, 6), (W, 3), (C, -6), (0.63, -2)], [(0.12, 14), (0.31, 14), (W, 18), (C, 2), (0.63, 6), (0.84, 10)], [(0.12, 42), (0.25, 100), (0.72, 100), (0.95, 0)], d)
    return c

def hook():
    """One fist, the left, from the side; the other one stays planted and carries it. The shoulder is drawn back and the fist far out, the head stays on the foe; then hips, back and shoulder turn in one after the other and the arm comes round last, straight and heavy; it is carried past and has to catch itself."""
    c = {}; once(c, 'hips', 'ry', (0.10, -3), (0.32, 13), (W, 14), (C, -10), (0.63, -18), (0.86, -4)); once(c, 'hips', 'rx', (0.10, 3), (0.32, -13), (W, -14), (C, -3), (0.63, 3), (0.86, 0)); once(c, 'hips', 'rz', (0.10, -2), (0.32, 8), (W, 9), (C, -4), (0.63, -7), (0.86, -1)); once(c, 'hips', 'py', (0.10, -0.06), (0.33, 0.01), (W, 0.02), (C, -0.04), (0.63, -0.09), (0.86, -0.02)); once(c, 'hips', 'pz', (0.33, -0.09), (W, -0.10), (C, 0.12), (0.63, 0.15), (0.86, 0.02)); once(c, 'hips', 'px', (0.33, -0.05), (C, -0.03), (0.63, -0.08), (0.86, 0))
    spine(c, 'ry', (0.32, 9), (W, 10), (C, -8), (0.63, -13), (0.86, -2), lag=0.012); spine(c, 'rz', (0.32, 4), (W, 4), (C, -2), (0.63, -5), (0.86, 0)); spine(c, 'rx', (0.10, 3), (0.32, -2), (W, -3), (C, 5), (0.63, 6), (0.86, 1))
    once(c, 'neck_1', 'ry', (0.32, -20), (W, -22), (C, 18), (0.64, 26), (0.86, 5)); once(c, 'head', 'ry', (0.32, -14), (W, -16), (C, 12), (0.64, 18), (0.87, 3)); once(c, 'head', 'rx', (0.32, 8), (W, 10), (C, -6), (0.64, -8), (0.86, 2)); once(c, 'jaw', 'rx', (0.14, 3), (0.33, 15), (W, 24), (C, 40), (0.64, 18), (0.84, 3))
    arm(c, 'L', [(0.10, 10), (0.32, 62), (W, 68), (C, 80), (0.63, 62), (0.84, 12)], [(0.10, 6), (0.32, 74), (W, 80), (C, 16), (0.63, -26), (0.84, -4)], [(0.10, 14), (0.32, 46), (W, 50), (C, 4), (0.63, 18), (0.84, 12)], [(0.12, 42), (0.25, 100), (0.72, 100), (0.95, 0)])
    return c

def heave(c, k):
    """The wind-up of both bites: it sits back on its haunches and swells, both arms come up and open to take hold, the head goes back between the shoulders, jaws wide; then the whole mass tips over its hind feet, arms first, skull last."""
    return dict(hz=[(0.10, 0.02), (0.31, -0.15 * k), (W, -0.16 * k), (C, 0.08)], hy=[(0.10, -0.05), (0.31, -0.02), (W, 0.0), (C, -0.03)], hx=[(0.10, 4), (0.31, -22 * k), (W, -24 * k), (C, -13)], sx=[(0.10, 4), (0.31, -5 * k), (W, -6 * k), (C, 0)],
                n1=[(0.10, 5), (0.31, -12 * k), (W, -13 * k), (C, -6)], hd=[(0.10, -4), (0.31, 24 * k), (W, 26 * k), (0.47, -8), (C, -4)], jw=[(0.16, 5), (0.32, 24), (W, 32), (0.465, 48), (C, 20)])
def lay(c, p):
    once(c, 'hips', 'pz', *p['hz']); once(c, 'hips', 'py', *p['hy']); once(c, 'hips', 'rx', *p['hx']); spine(c, 'rx', *p['sx']); once(c, 'neck_1', 'rx', *p['n1']); once(c, 'neck_2', 'rx', *[(t, 0.5 * v) for t, v in p['n1']]); once(c, 'head', 'rx', *p['hd']); once(c, 'jaw', 'rx', *p['jw'])

def nip():
    """The quick one: up, down on it, a jerk of the skull to the side, and back onto its fists with a snort."""
    c = {}; p = heave(c, 0.7); p['hz'] += [(0.62, 0.10), (0.84, -0.04)]; p['hy'] += [(0.64, -0.08), (0.86, -0.04)]; p['hx'] += [(0.62, -4), (0.84, -2)]; p['sx'] += [(0.62, 3), (0.84, 0)]; p['n1'] += [(0.60, -4), (0.70, 8), (0.86, -3)]; p['hd'] += [(0.60, 6), (0.72, -6), (0.86, 4)]; p['jw'] += [(0.54, 3), (0.76, 3), (0.82, 14), (0.90, 1)]
    lay(c, p); once(c, 'neck_1', 'ry', (0.51, 0), (0.60, 14), (0.74, -4), (0.88, 0)); once(c, 'head', 'rz', (0.51, 0), (0.61, 12), (0.75, -3), (0.88, 0)); spine(c, 'ry', (0.51, 0), (0.62, 5), (0.80, -1))
    for s, d in (('L', 0.0), ('R', 0.01)): arm(c, s, [(0.10, 8), (0.31, 58), (W, 62), (C, 60), (0.66, 30), (0.86, 4)], [(0.31, 44), (W, 48), (C, 12), (0.66, 4)], [(0.31, 32), (W, 34), (C, 16), (0.7, 14)], [(0.10, 40), (0.22, 100), (0.60, 100), (0.88, 0)], d)
    return c

def maul():
    """It has hold with hands and teeth. No quick shake: two slow heaves with all its weight, from the hips up, one to each side, each wrenching the skull round; then it plants itself, pushes the other one off with both arms and tears backwards. It chews on it, brow low."""
    c = {}; p = heave(c, 1.0); R = 0.675   # the rules tear here (Tuning.TearAt)
    p['hz'] += [(0.56, 0.03), (0.65, 0.06), (R + 0.03, -0.14), (0.80, -0.12), (0.93, -0.01)]; p['hy'] += [(0.57, -0.02), (0.65, -0.04), (0.73, 0.03), (0.84, -0.02)]; p['hx'] += [(0.57, -10), (0.65, -8), (0.72, -20), (0.82, -7), (0.93, 1)]; p['sx'] += [(0.57, 1), (0.65, 3), (0.72, -5), (0.83, 1)]
    p['n1'] += [(0.57, -5), (0.65, -2), (0.72, -16), (0.80, -6), (0.92, 2)]; p['hd'] += [(0.57, 2), (0.65, 0), (0.72, -6), (0.80, 4), (0.86, 7), (0.95, 2)]; p['jw'] += [(0.53, 13), (0.67, 14), (0.72, 6), (0.77, 20), (0.80, 3), (0.84, 16), (0.87, 3), (0.91, 11), (0.95, 1)]; lay(c, p)
    def heft(b, ch, k, d): once(c, b, ch, (0.505, 0), *[(t + d, v * k) for t, v in ((0.555, 0.9), (0.62, -1.15), (0.665, -0.6), (0.71, 0.7), (0.80, -0.2), (0.90, 0.0))])
    heft('hips', 'ry', 9, 0); heft('hips', 'rz', -6, 0.004); heft('hips', 'px', 0.05, 0)
    for i, b in enumerate(SPINE): heft(b, 'ry', 6 + 0.8 * i, 0.006 + 0.005 * i); heft(b, 'rz', -3.5, 0.010 + 0.005 * i)
    heft('neck_1', 'ry', 6, 0.022); heft('head', 'rz', -9, 0.026)
    for s, d in (('L', 0.0), ('R', 0.012)): arm(c, s, [(0.10, 8), (0.31, 78), (W, 84), (C, 66), (0.62, 58), (0.72, 74), (0.86, 6)], [(0.31, 52), (W, 56), (C, 14), (0.62, 10), (0.72, 18), (0.86, 2)], [(0.31, 34), (W, 38), (C, 18), (0.62, 26), (0.71, 4), (0.86, 12)], [(0.10, 40), (0.22, 100), (0.78, 100), (0.95, 0)], d)
    return c

rig('gormaul'); N = 65; clips = [('Slam', slam()), ('Hook', hook()), ('Nip', nip()), ('Maul', maul())]
src = '// written by tools/motion/gormaul_fight.py: change the key poses there, not here\nnamespace Deepmaw.Core.Body;\n\npublic static class ClipsGormaulFight\n{\n    /* %d rows, bones as in ClipsGormaul; the hips in 1/1000 R, turns in 1/100 of a degree; the arms: see the tool */\n' % N
for name, c in clips:
    src += f'    public static readonly short[] {name} =\n    {{\n'
    for r in bake(name.lower(), c, False, n=N): src += '        ' + ', '.join([str(round(v * 1000)) for v in r[:3]] + [str(round(v * 5729.5779513)) for v in r[3:]]) + ',\n'
    src += '    };\n'
open(os.path.join(ROOT, 'godot/core/Body/Clips.GormaulFight.cs'), 'w').write(src + '}\n'); print('fight written')
