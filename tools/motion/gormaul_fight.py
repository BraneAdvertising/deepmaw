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

def hit_front():
    """In the face or the breast: so much mass gives late, but it gives: the head goes, the breast swells back after it, both fists leave the ground and paddle for hold; it comes down on them with a thud, brow low, and looks up from under it."""
    c = {}; once(c, 'hips', 'rx', (0.16, -17), (0.32, -14), (0.56, 7), (0.78, -1)); once(c, 'hips', 'pz', (0.18, -0.17), (0.36, -0.14), (0.60, 0.03)); once(c, 'hips', 'py', (0.12, 0.03), (0.34, -0.03), (0.56, -0.12), (0.76, -0.02)); spine(c, 'rx', (0.12, -6), (0.32, -5), (0.56, 6), (0.80, -1), lag=-0.01)
    once(c, 'neck_1', 'rx', (0.08, -20), (0.28, -14), (0.52, 13), (0.76, 5)); once(c, 'head', 'rx', (0.07, -22), (0.26, -8), (0.52, 6), (0.74, -10)); once(c, 'head', 'rz', (0.10, 13), (0.32, 4), (0.60, -11), (0.68, 9), (0.76, -5), (0.84, 0)); once(c, 'neck_1', 'ry', (0.10, -10), (0.34, -4), (0.60, 6), (0.80, 0)); once(c, 'jaw', 'rx', (0.10, 36), (0.32, 18), (0.54, 3), (0.70, 14), (0.86, 2))
    for s, d in (('L', 0.0), ('R', 0.03)): arm(c, s, [(0.14, 58), (0.30, 40), (0.48, 8)], [(0.14, 40), (0.30, 30), (0.48, 4)], [(0.16, 30), (0.34, 14)], [(0.05, 60), (0.12, 100), (0.38, 100), (0.54, 0)], d)
    return c
def hit_side():
    """From its left: ribs and shoulder are driven in, the trunk folds round the blow, the near fist is torn off the ground, the far one digs in and holds; the skull lags behind, then swings after."""
    c = {}; once(c, 'hips', 'px', (0.15, -0.15), (0.36, -0.13), (0.66, 0.02)); once(c, 'hips', 'rz', (0.14, 12), (0.36, 9), (0.62, -4), (0.82, 0)); once(c, 'hips', 'py', (0.12, 0.01), (0.34, -0.11), (0.62, -0.04)); once(c, 'hips', 'ry', (0.15, -8), (0.38, -6), (0.64, 3)); spine(c, 'rz', (0.10, -8), (0.32, -5), (0.58, 5), (0.80, 0)); spine(c, 'ry', (0.12, -6), (0.36, -3), (0.60, 4)); spine(c, 'rx', (0.16, 5), (0.44, 3))
    once(c, 'neck_1', 'ry', (0.10, 20), (0.31, -15), (0.54, -8), (0.76, 4)); once(c, 'head', 'rz', (0.10, -18), (0.32, 15), (0.56, 6), (0.78, -3)); once(c, 'neck_1', 'rx', (0.16, 8), (0.40, 11), (0.66, -3)); once(c, 'jaw', 'rx', (0.10, 26), (0.36, 12), (0.60, 2))
    arm(c, 'L', [(0.14, 38), (0.32, 26), (0.50, 6)], [(0.14, 34), (0.32, 22), (0.50, 2)], [(0.14, 26), (0.34, 12)], [(0.05, 60), (0.12, 100), (0.40, 100), (0.56, 0)]); return c
def hit_back():
    """From behind: it is run over its own fists, the head snaps back and dives; it catches the weight with both arms and heaves it back."""
    c = {}; once(c, 'hips', 'pz', (0.16, 0.15), (0.38, 0.14), (0.68, -0.03)); once(c, 'hips', 'rx', (0.12, -4), (0.34, 14), (0.62, -5), (0.82, 0)); once(c, 'hips', 'py', (0.12, 0.03), (0.38, -0.07), (0.66, -0.05)); spine(c, 'rx', (0.10, -7), (0.33, 7), (0.60, -3), (0.82, 0))
    once(c, 'neck_1', 'rx', (0.10, -24), (0.34, 19), (0.60, -8), (0.82, 1)); once(c, 'head', 'rx', (0.10, -16), (0.35, 6), (0.62, 5)); once(c, 'jaw', 'rx', (0.12, 34), (0.38, 12), (0.62, 3)); once(c, 'head', 'rz', (0.62, 0), (0.68, 9), (0.75, -8), (0.82, 4)); return c
def fall():
    """Beaten, 0 to 0.7 until it lies (the topple itself, away from the blow, is Mover.Fall.cs): the skull is flung back, the arms fly up; on its heels it paddles for its balance, one fist reaches out for a hold in the empty air and closes on nothing; it goes over stiff, chin on its breast. Hips, back, then the skull strike one after the other; an arm comes up once more and drops. 0.7 to 1."""
    c = {}; once(c, 'hips', 'rx', (0.06, -14), (0.16, -20), (0.26, -12), (0.44, -4), (0.62, 0)); once(c, 'hips', 'py', (0.07, 0.03), (0.18, 0.0), (0.30, -0.04), (0.50, 0.0)); once(c, 'hips', 'ry', (0.10, 7), (0.22, -6), (0.38, 3), (0.60, 0)); once(c, 'hips', 'rz', (0.10, -4), (0.22, 5), (0.40, 0))
    spine(c, 'rx', (0.06, -8), (0.16, -5), (0.28, 3), (0.46, 8), (0.66, 9), (0.73, -4), (0.80, 1)); spine(c, 'ry', (0.10, 6), (0.24, -7), (0.42, 0)); once(c, 'neck_1', 'rx', (0.05, -24), (0.16, -16), (0.30, 6), (0.50, 20), (0.70, 24), (0.755, -10), (0.80, 4), (0.86, -2)); once(c, 'head', 'rx', (0.05, -22), (0.16, -6), (0.30, 8), (0.52, 10), (0.70, 10), (0.76, -8), (0.83, 2)); once(c, 'head', 'rz', (0.09, 13), (0.22, -11), (0.40, 4), (0.76, 0), (0.86, 9), (0.95, 4)); once(c, 'jaw', 'rx', (0.06, 42), (0.20, 18), (0.36, 34), (0.62, 20), (0.74, 4), (0.78, 24), (0.90, 10))
    arm(c, 'L', [(0.07, 96), (0.18, 60), (0.30, 92), (0.46, 98), (0.62, 70), (0.76, 34), (0.86, 0)], [(0.07, 40), (0.18, 58), (0.30, 8), (0.46, 4), (0.62, 20), (0.80, 0)], [(0.08, 34), (0.20, 46), (0.32, 2), (0.40, 2), (0.46, 24), (0.62, 10)], [(0.03, 70), (0.08, 100), (0.92, 100)]); arm(c, 'R', [(0.07, 80), (0.18, 118), (0.30, 70), (0.44, 34), (0.60, 20)], [(0.07, 62), (0.20, 40), (0.32, 74), (0.48, 66), (0.64, 20)], [(0.08, 24), (0.30, 18), (0.60, 6)], [(0.03, 70), (0.08, 100), (0.92, 100)], 0.01)
    return c
def rise():
    """Getting up: a hand gropes for the ground, the skull comes up and falls back; then one arm is planted and lifts half of it, it hangs there and breathes; the other arm, a heave, and the rump follows. Upright it shakes its shoulders loose and snorts."""
    c = {}; once(c, 'neck_1', 'rx', (0.08, -14), (0.15, -15), (0.22, 5), (0.36, -16), (0.52, -6), (0.64, 8), (0.80, -6), (0.92, 1)); once(c, 'head', 'rx', (0.09, 6), (0.22, -4), (0.38, 12), (0.52, 6), (0.64, -8), (0.80, 4)); once(c, 'jaw', 'rx', (0.10, 9), (0.23, 16), (0.38, 6), (0.50, 14), (0.62, 26), (0.78, 4), (0.86, 18), (0.95, 2))
    spine(c, 'rx', (0.20, 0), (0.38, -4), (0.52, 2), (0.64, 6), (0.80, -3), (0.92, 0)); spine(c, 'ry', (0.24, 0), (0.40, 7), (0.54, 6), (0.68, -3), (0.80, 0)); once(c, 'hips', 'py', (0.42, 0.0), (0.56, -0.07), (0.65, -0.11), (0.82, 0.03), (0.92, 0.0)); once(c, 'hips', 'rx', (0.42, 0), (0.60, 9), (0.72, 4), (0.82, -5), (0.93, 0)); once(c, 'hips', 'rz', (0.44, 0), (0.56, 5), (0.70, -4), (0.84, 0))
    def loose(b, ch, k, d): once(c, b, ch, (0.76, 0), *[(min(0.985, t + d), v * k) for t, v in ((0.805, 1), (0.855, -1), (0.90, 0.7), (0.94, -0.3))])
    loose('chest', 'rz', 6, 0); loose('chest', 'ry', 5, 0.004); loose('head', 'rz', -11, 0.012); loose('neck_1', 'ry', 6, 0.008); return c

rig('gormaul'); N = 65; clips = [('Slam', slam()), ('Hook', hook()), ('Nip', nip()), ('Maul', maul()), ('HitFront', hit_front()), ('HitSide', hit_side()), ('HitBack', hit_back()), ('Fall', fall()), ('Rise', rise())]
src = '// written by tools/motion/gormaul_fight.py: change the key poses there, not here\nnamespace Deepmaw.Core.Body;\n\npublic static class ClipsGormaulFight\n{\n    /* %d rows, bones as in ClipsGormaul; the hips in 1/1000 R, turns in 1/100 of a degree; the arms: see the tool */\n' % N
for name, c in clips:
    src += f'    public static readonly short[] {name} =\n    {{\n'
    for r in bake(name.lower(), c, False, n=N): src += '        ' + ', '.join([str(round(v * 1000)) for v in r[:3]] + [str(round(v * 5729.5779513)) for v in r[3:]]) + ',\n'
    src += '    };\n'
open(os.path.join(ROOT, 'godot/core/Body/Clips.GormaulFight.cs'), 'w').write(src + '}\n'); print('fight written')
