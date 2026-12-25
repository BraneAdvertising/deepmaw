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

rig('gormaul'); N = 65; clips = [('Slam', slam()), ('Hook', hook())]
src = '// written by tools/motion/gormaul_fight.py: change the key poses there, not here\nnamespace Deepmaw.Core.Body;\n\npublic static class ClipsGormaulFight\n{\n    /* %d rows, bones as in ClipsGormaul; the hips in 1/1000 R, turns in 1/100 of a degree; the arms: see the tool */\n' % N
for name, c in clips:
    src += f'    public static readonly short[] {name} =\n    {{\n'
    for r in bake(name.lower(), c, False, n=N): src += '        ' + ', '.join([str(round(v * 1000)) for v in r[:3]] + [str(round(v * 5729.5779513)) for v in r[3:]]) + ',\n'
    src += '    };\n'
open(os.path.join(ROOT, 'godot/core/Body/Clips.GormaulFight.cs'), 'w').write(src + '}\n'); print('fight written')
