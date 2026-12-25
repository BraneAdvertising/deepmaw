"""DEEPMAW fights: key poses by hand (docs/MOTION.md, group B; fight lane). How it works: lib.py. Writes core/Body/Clips.DeepmawFight.cs, played by core/Body/Mover.Blows.cs.
The clock of an attack is that of the rules, stretched over the clip: 0 to W it winds up, W to C it strikes, at C the rules hit, C to H it holds, H to 1 it recovers. Tail: 0 to 0.25 it winds up, to 0.75 it turns once round (the turn itself is not in here), to 1 it catches itself.
Bent ry is towards its left; the tail blow is made for a turn to the left, the claw blow for the left arm, the blow taken from the side for one that comes from its left, the fall for one to its right: the others are mirrored."""
from lib import *
W, C, H = 0.40, 0.50, 0.75
SPINE = ('spine_1', 'spine_2', 'chest')

def spine(c, ch, *keys, lag=0.012, grow=0.15):
    for i, b in enumerate(SPINE): once(c, b, ch, *[(min(0.99, t + lag * i), v * (1 + grow * i)) for t, v in keys])
def tail(c, ch, *keys, lag=0.014, grow=0.08):
    for i, b in enumerate(TAIL): once(c, b, ch, *[(min(0.985, t + lag * i), v * (1 + grow * i)) for t, v in keys])
def arms(c, ch, *keys, out=False):
    for s, g in (('L', 1), ('R', -1)):
        for b, k, d in (('upperarm_', 1, 0), ('forearm_', 0.6, 0.015), ('hand_', 0.8, 0.03)): once(c, b + s, ch, *[(min(0.99, t + d), v * k * (g if out else 1)) for t, v in keys])

def lunge(c, deep):
    """Wind-up and strike of both bites. It sinks onto its hind legs and draws the neck into an S, the tail comes down behind as a stay; one breath of stillness; then everything goes at once: legs push, back stretches, the neck shoots out, the jaws are widest just before they close."""
    k = deep
    return dict(hz=[(0.10, 0.03), (0.32, -0.19 * k), (W, -0.20 * k), (C, 0.24)], hy=[(0.12, -0.03), (0.32, -0.13 * k), (W, -0.14 * k), (0.47, -0.02), (C, -0.05)], hx=[(0.10, 2), (0.32, -7 * k), (W, -8 * k), (C, 5)],
                sx=[(0.10, 1.5), (0.32, -3.5 * k), (W, -4 * k), (C, 2.5)], n1=[(0.09, 5), (0.32, -22 * k), (W, -24 * k), (C, 9)], n2=[(0.09, 3), (0.34, -10 * k), (W, -11 * k), (C, 5)], hd=[(0.09, -3), (0.32, 24 * k), (W, 25 * k), (0.47, -14), (C, -6)],
                jw=[(0.10, 2), (0.30, 14), (W, 26), (0.465, 50), (C, 20)], tx=[(0.10, 0.5), (0.33, -2.6 * k), (W, -2.8 * k), (0.52, 2.8)], ax=[(0.12, 6), (0.32, 30), (W, 34), (C, -38)])
def common(c, p):
    once(c, 'hips', 'pz', *p['hz']); once(c, 'hips', 'py', *p['hy']); once(c, 'hips', 'rx', *p['hx']); spine(c, 'rx', *p['sx'], lag=0.006); once(c, 'neck_1', 'rx', *p['n1']); once(c, 'neck_2', 'rx', *p['n2']); once(c, 'head', 'rx', *p['hd']); once(c, 'jaw', 'rx', *p['jw']); tail(c, 'rx', *p['tx'], lag=0.008); arms(c, 'rx', *p['ax'])

def bite():
    """The quick one: snaps shut, plucks once, and is back on its guard."""
    c = {}; p = lunge(c, 0.75); p['hz'] += [(0.60, 0.13), (0.72, 0.16), (0.86, -0.06)]; p['hy'] += [(0.62, -0.09), (0.86, -0.02)]; p['hx'] += [(0.60, 4), (0.70, 7), (0.86, -4)]; p['sx'] += [(0.60, 1), (0.70, 3), (0.87, -2)]
    p['n1'] += [(0.60, -6), (0.70, 8), (0.86, -14)]; p['n2'] += [(0.62, -4), (0.72, 5), (0.87, -7)]; p['hd'] += [(0.60, 8), (0.72, -4), (0.87, 9)]; p['jw'] += [(0.55, 3), (0.74, 3), (0.80, 15), (0.86, 2), (0.92, 9), (0.96, 1)]; p['tx'] += [(0.66, -0.8), (0.84, 0.9)]; p['ax'] += [(0.62, -14), (0.86, 6)]
    common(c, p); once(c, 'neck_1', 'ry', (0.52, 0), (0.60, 9), (0.70, -7), (0.84, 2)); once(c, 'head', 'rz', (0.52, 0), (0.61, 9), (0.71, -7), (0.85, 2)); tail(c, 'ry', (0.42, 0), (0.58, -2.2), (0.72, 1.8), (0.88, -0.6)); return c

def latch():
    """It has hold: hind legs dig in, hips low. Three wrenches from side to side, each harder than the last; the hips go first, the breast after, the head last, the tail swings against it. Then a rip up and back, the piece comes off, the head flies up with it, and it gulps it down."""
    c = {}; p = lunge(c, 1.0); R = 0.675   # the rules tear here (Tuning.TearAt)
    p['hz'] += [(0.56, 0.10), (0.61, 0.17), (0.66, 0.02), (R + 0.02, -0.16), (0.76, -0.17), (0.88, -0.03)]; p['hy'] += [(0.55, -0.09), (0.65, -0.10), (0.71, -0.03), (0.80, -0.02), (0.92, -0.01)]; p['hx'] += [(0.56, -1), (0.61, 3), (0.65, -1), (0.71, -9), (0.80, -5), (0.92, 1)]
    p['sx'] += [(0.56, 0), (0.61, 1.5), (0.65, -1), (0.71, -4.5), (0.80, -2.5), (0.92, 1)]; p['n1'] += [(0.56, 2), (0.61, 7), (0.65, 3), (0.71, -20), (0.79, -14), (0.86, -18), (0.93, 2)]; p['n2'] += [(0.57, 1), (0.62, 4), (0.66, 2), (0.72, -11), (0.80, -7), (0.87, -9), (0.94, 1)]; p['hd'] += [(0.56, 4), (0.65, 3), (0.71, -4), (0.79, -9), (0.85, 0), (0.93, 2)]
    p['jw'] += [(0.53, 17), (0.67, 18), (0.71, 8), (0.77, 36), (0.81, 6), (0.86, 24), (0.90, 2)]; p['tx'] += [(0.60, -1.8), (0.66, -1.0), (0.73, 3.2), (0.84, -1.0), (0.93, 0.4)]; p['ax'] += [(0.56, -46), (0.66, -50), (0.72, 24), (0.84, 8)]; common(c, p)
    def shake(b, ch, k, d): once(c, b, ch, (0.505, 0), *[(t + d, v * k) for t, v in ((0.535, 0.7), (0.575, -0.9), (0.615, 1.1), (0.655, -1.3), (0.70, 1.5), (0.80, -0.35), (0.90, 0.1))])
    shake('hips', 'ry', 5, 0); shake('hips', 'rz', -5, 0.004); shake('hips', 'px', 0.035, 0)
    for i, b in enumerate(SPINE): shake(b, 'ry', 5 + 0.7 * i, 0.004 + 0.004 * i); shake(b, 'rz', -3.5, 0.008 + 0.004 * i)
    shake('neck_1', 'ry', 7, 0.014); shake('neck_2', 'ry', 5, 0.018); shake('head', 'rz', -7, 0.016); shake('head', 'ry', 4, 0.02)
    for i, b in enumerate(TAIL): shake(b, 'ry', -(2.2 + 0.35 * i), 0.006 + 0.004 * i)
    return c

def sweep():
    """The tail, turning to the left: it coils away from the turn and low, the eye stays on its foe; then the head goes first, hips after, the tail is dragged behind for a moment, whips out long and stays straight while it goes round (it must be seen to reach what the rules strike), and cracks through at the end; it catches itself, one leg wide, and shakes the turn out of its neck."""
    c = {}; once(c, 'hips', 'py', (0.10, -0.06), (0.22, -0.17), (0.40, -0.10), (0.62, -0.14), (0.80, -0.16), (0.92, -0.03)); once(c, 'hips', 'ry', (0.21, -11), (0.34, 8), (0.60, 4), (0.80, 12), (0.92, -3)); once(c, 'hips', 'rz', (0.20, 6), (0.36, -10), (0.62, -11), (0.80, 7), (0.92, -2)); once(c, 'hips', 'rx', (0.21, 6), (0.40, 9), (0.64, 8), (0.80, -5), (0.92, 1)); once(c, 'hips', 'px', (0.21, 0.06), (0.45, -0.07), (0.8, 0.08))
    spine(c, 'ry', (0.21, -9), (0.33, 11), (0.58, 6), (0.80, 8), (0.92, -3), lag=0.01); spine(c, 'rz', (0.21, 3), (0.40, -5), (0.62, -4), (0.81, 4)); spine(c, 'rx', (0.21, 4), (0.45, 3), (0.82, -3))
    once(c, 'neck_1', 'ry', (0.08, 4), (0.21, 26), (0.30, 24), (0.55, 13), (0.76, 2), (0.84, 16), (0.93, -5)); once(c, 'neck_2', 'ry', (0.21, 16), (0.30, 18), (0.55, 9), (0.77, 0), (0.85, 10), (0.94, -3)); once(c, 'head', 'ry', (0.21, 12), (0.29, 14), (0.55, 6), (0.78, -2), (0.86, 7)); once(c, 'neck_1', 'rx', (0.21, 8), (0.42, 14), (0.70, 9), (0.83, -9), (0.93, 2)); once(c, 'head', 'rx', (0.21, -5), (0.42, -10), (0.83, 6)); once(c, 'jaw', 'rx', (0.18, 3), (0.32, 26), (0.60, 20), (0.80, 6), (0.88, 13))
    for i, b in enumerate(TAIL):
        d = 0.011 * i; g = 1 + 0.06 * i; once(c, b, 'ry', (0.12 + d / 2, 1.5 * g), (0.23 + d / 3, 4.6 * g), (0.33 + d / 2, -3.4 * g), (0.42 + d / 3, -0.6), (0.52 + d / 3, 0.5), (0.64 + d / 3, 1.0), (0.77 + d, 5.4 * g), (0.89 + d / 2, -1.6)); once(c, b, 'rx', (0.22, 1.2), (0.36 + d, 2.2 if i < 5 else -0.8), (0.62 + d, 1.6 if i < 5 else -0.5), (0.80 + d, -1.2))
    arms(c, 'rx', (0.2, 20), (0.4, -24), (0.8, 10)); arms(c, 'rz', (0.4, 26), (0.66, 22), (0.84, 8), out=True); return c

def claw():
    """With the left arm: it rises, turns that shoulder back and spreads the claws high; then it falls onto the other one with all its weight, the shoulder first, the claws raking down and across, and it has to catch itself on the far leg."""
    c = {}; once(c, 'hips', 'pz', (0.10, 0.02), (0.33, -0.12), (W, -0.12), (C, 0.10), (0.62, 0.14), (0.78, 0.08), (0.92, -0.02)); once(c, 'hips', 'py', (0.10, -0.06), (0.33, 0.05), (W, 0.06), (C, -0.03), (0.63, -0.10), (0.80, -0.05)); once(c, 'hips', 'rx', (0.10, 3), (0.33, -13), (W, -14), (C, 1), (0.63, 6), (0.82, 1), (0.92, -1)); once(c, 'hips', 'ry', (0.33, 12), (W, 13), (C, -10), (0.63, -17), (0.84, -4)); once(c, 'hips', 'rz', (0.33, 6), (W, 6), (C, -6), (0.63, -9), (0.84, -2))
    spine(c, 'rx', (0.10, 1), (0.33, -4.5), (W, -5), (C, 1), (0.63, 4), (0.83, 1), lag=0.008); spine(c, 'ry', (0.33, 9), (W, 10), (C, -8), (0.63, -13), (0.84, -3), lag=0.006); spine(c, 'rz', (0.33, 5), (W, 5), (C, -4), (0.63, -7), (0.84, -1))
    once(c, 'neck_1', 'ry', (0.33, -22), (W, -24), (C, 26), (0.64, 30), (0.84, 6)); once(c, 'neck_2', 'ry', (0.33, -12), (W, -13), (C, 18), (0.64, 20), (0.85, 4)); once(c, 'neck_1', 'rx', (0.10, 4), (0.33, -5), (W, -6), (C, -4), (0.64, 0), (0.84, -5)); once(c, 'head', 'rx', (0.33, 16), (W, 18), (C, -6), (0.64, -14), (0.84, 4)); once(c, 'jaw', 'rx', (0.30, 16), (W, 24), (0.48, 38), (0.64, 20), (0.80, 4))
    once(c, 'upperarm_L', 'rx', (0.05, 6), (0.35, -92), (W, -98), (C, -52), (0.62, 26), (0.82, 8)); once(c, 'upperarm_L', 'rz', (0.31, 40), (W, 46), (C, 10), (0.62, -26), (0.84, -4)); once(c, 'forearm_L', 'rx', (0.31, -44), (W, -52), (C, -14), (0.62, -34), (0.84, -8)); once(c, 'hand_L', 'rx', (0.31, -30), (W, -38), (C, 24), (0.62, 42), (0.84, 6))
    once(c, 'upperarm_R', 'rx', (0.35, 20), (W, 21), (C, -26), (0.62, -34), (0.84, -6)); once(c, 'upperarm_R', 'rz', (0.31, -14), (C, -30), (0.62, -34), (0.84, -8)); once(c, 'forearm_R', 'rx', (0.31, -20), (0.62, -36), (0.84, -6))
    tail(c, 'ry', (0.33, 2.4), (W, 2.6), (0.54, -3.4), (0.68, -3.0), (0.88, 1.0), lag=0.01); tail(c, 'rx', (0.33, -2.8), (W, -3.0), (0.54, 3.0), (0.70, 1.2), (0.88, -0.6), lag=0.01); return c

def hit_front():
    """In the face or the breast: the head is thrown back before the body knows of it, then the breast, then the hips give; it hangs there, and comes back with its head low."""
    c = {}; once(c, 'neck_1', 'rx', (0.09, -25), (0.26, -19), (0.50, 12), (0.74, -4)); once(c, 'neck_2', 'rx', (0.10, -14), (0.28, -10), (0.52, 7), (0.76, -3)); once(c, 'head', 'rx', (0.07, -20), (0.24, -8), (0.48, 8), (0.74, -3)); once(c, 'jaw', 'rx', (0.10, 34), (0.30, 20), (0.52, 4), (0.62, 10)); spine(c, 'rx', (0.13, -6), (0.30, -5), (0.54, 4), (0.78, -1), lag=-0.015)
    once(c, 'hips', 'pz', (0.18, -0.17), (0.36, -0.15), (0.62, 0.04)); once(c, 'hips', 'rx', (0.18, -10), (0.36, -8), (0.60, 6), (0.80, -1)); once(c, 'hips', 'py', (0.10, 0.03), (0.32, -0.13), (0.62, -0.07)); once(c, 'neck_1', 'ry', (0.12, 9), (0.34, 5), (0.56, -9), (0.78, 3)); once(c, 'head', 'rz', (0.12, -12), (0.36, -4), (0.58, 9), (0.80, -3))
    arms(c, 'rx', (0.13, -62), (0.32, -40), (0.60, 14)); arms(c, 'rz', (0.13, 34), (0.34, 24), (0.62, 4), out=True); tail(c, 'rx', (0.14, 3.2), (0.32, 1.0), (0.56, -2.4), (0.78, 0.7), lag=0.016); return c
def hit_side():
    """From its left: the trunk is bent round the blow, hips pushed off to the right over the far leg, the head stays behind and then whips after it."""
    c = {}; once(c, 'hips', 'px', (0.14, -0.17), (0.34, -0.15), (0.64, 0.03)); once(c, 'hips', 'rz', (0.13, 13), (0.34, 9), (0.60, -5), (0.80, 1)); once(c, 'hips', 'py', (0.10, 0.02), (0.32, -0.14), (0.62, -0.05)); once(c, 'hips', 'ry', (0.14, -9), (0.36, -6), (0.62, 4)); spine(c, 'rz', (0.10, -9), (0.30, -5), (0.56, 6), (0.78, -1), lag=0.015); spine(c, 'ry', (0.12, -7), (0.34, -3), (0.58, 5), lag=0.015); spine(c, 'rx', (0.14, 6), (0.40, 3))
    once(c, 'neck_1', 'ry', (0.09, 24), (0.28, -20), (0.50, -12), (0.72, 7)); once(c, 'neck_2', 'ry', (0.11, 16), (0.31, -15), (0.53, -8), (0.75, 5)); once(c, 'head', 'rz', (0.10, -20), (0.30, 18), (0.54, 8), (0.76, -5)); once(c, 'neck_1', 'rx', (0.14, 10), (0.36, 16), (0.62, -6)); once(c, 'jaw', 'rx', (0.10, 26), (0.34, 14), (0.56, 2))
    arms(c, 'rx', (0.14, -30), (0.36, -18), (0.62, 8)); arms(c, 'rz', (0.14, 28), (0.36, 20), out=True); tail(c, 'ry', (0.13, 3.6), (0.34, -3.4), (0.58, 2.2), (0.80, -0.6), lag=0.016); return c
def hit_back():
    """From behind: it is driven ahead over its feet, the neck snaps back and then goes under, the arms reach for the ground."""
    c = {}; once(c, 'hips', 'pz', (0.15, 0.16), (0.36, 0.14), (0.64, -0.03)); once(c, 'hips', 'rx', (0.12, -5), (0.32, 13), (0.60, -5), (0.80, 1)); once(c, 'hips', 'py', (0.12, 0.02), (0.36, -0.15), (0.64, -0.05)); spine(c, 'rx', (0.10, -7), (0.32, 8), (0.58, -4), (0.80, 1), lag=0.015)
    once(c, 'neck_1', 'rx', (0.10, -28), (0.33, 24), (0.58, -11), (0.80, 2)); once(c, 'neck_2', 'rx', (0.12, -17), (0.36, 15), (0.60, -7), (0.82, 1)); once(c, 'head', 'rx', (0.10, -16), (0.34, 6), (0.60, 6)); once(c, 'jaw', 'rx', (0.13, 30), (0.36, 12), (0.60, 3)); arms(c, 'rx', (0.12, 30), (0.34, -66), (0.60, -10), (0.80, 4)); tail(c, 'rx', (0.10, 3.0), (0.30, -2.8), (0.56, 2.0), (0.78, -0.6), lag=0.014); return c

def fall():
    """Beaten, 0 to 0.7 until it lies: the head flies back, for a breath it stands with its eyes in the sky; one leg gives, it staggers over the other, folds and comes down. 0.7 to 1: the head strikes last and jumps once, the tail slaps down behind it."""
    c = {}; once(c, 'neck_1', 'rx', (0.06, -24), (0.20, -20), (0.36, 14), (0.52, -10), (0.69, -14), (0.735, 15), (0.79, 3), (0.84, 9), (0.92, 4)); once(c, 'neck_2', 'rx', (0.07, -13), (0.21, -11), (0.38, 9), (0.54, -8), (0.70, -10), (0.745, 9), (0.80, 1), (0.85, 5)); once(c, 'head', 'rx', (0.05, -18), (0.20, -10), (0.37, 10), (0.55, -6), (0.74, 6)); once(c, 'jaw', 'rx', (0.07, 40), (0.22, 22), (0.36, 8), (0.60, 30), (0.74, 6), (0.80, 18), (0.92, 9))
    once(c, 'hips', 'px', (0.20, 0.02), (0.30, 0.11), (0.44, -0.10), (0.60, -0.04)); once(c, 'hips', 'rz', (0.22, -2), (0.31, -9), (0.45, 7), (0.62, 0)); once(c, 'hips', 'pz', (0.08, -0.12), (0.24, -0.14), (0.46, 0.04), (0.66, 0.0)); once(c, 'hips', 'py', (0.08, 0.03), (0.30, -0.14), (0.38, -0.08), (0.50, -0.12), (0.66, 0.0)); once(c, 'hips', 'rx', (0.08, -11), (0.24, -9), (0.40, 9), (0.60, 2))
    spine(c, 'rx', (0.09, -6), (0.24, -5), (0.40, 9), (0.60, 2), (0.74, 3), lag=0.015); spine(c, 'ry', (0.10, 5), (0.31, -8), (0.46, 9), (0.64, 1)); once(c, 'neck_1', 'ry', (0.10, 10), (0.30, 16), (0.46, -18), (0.66, -4)); once(c, 'head', 'rz', (0.12, -10), (0.32, 14), (0.48, -14), (0.70, 0))
    arms(c, 'rx', (0.08, -58), (0.24, -40), (0.40, -10), (0.58, -52), (0.76, -8)); arms(c, 'rz', (0.08, 36), (0.24, 30), (0.46, 10), (0.60, 26), (0.78, 6), out=True)
    for i, b in enumerate(TAIL): d = 0.01 * i; once(c, b, 'rx', (0.08 + d, 2.4), (0.26 + d, -1.8), (0.46 + d, 1.0), (0.62 + d / 2, 3.0), (0.72 + d, -2.2), (0.82 + d, 0.6)); once(c, b, 'ry', (0.30 + d, 3.0), (0.46 + d, -3.4), (0.66 + d, 0.8))
    return c
def rise():
    """Getting up: first only the head, it looks for its foe; it falls back once; then the arms push, the tail strikes the ground, the breast comes up, the hind legs heave the weight, and up there it shakes itself."""
    c = {}; once(c, 'neck_1', 'rx', (0.07, -18), (0.13, -20), (0.20, 5), (0.32, -26), (0.46, -14), (0.62, 5), (0.76, -10), (0.90, 3)); once(c, 'neck_2', 'rx', (0.08, -11), (0.14, -12), (0.21, 3), (0.33, -12), (0.48, -7), (0.64, 3), (0.78, -6)); once(c, 'head', 'rx', (0.08, 8), (0.20, -4), (0.33, 14), (0.62, -10), (0.76, 4)); once(c, 'jaw', 'rx', (0.10, 8), (0.21, 14), (0.34, 5), (0.58, 26), (0.74, 6), (0.84, 16), (0.94, 2))
    spine(c, 'rx', (0.18, -2), (0.34, -6), (0.50, 1), (0.64, 3), (0.80, -3), (0.92, 1), lag=0.015); spine(c, 'ry', (0.32, 6), (0.52, -5), (0.70, 2)); once(c, 'hips', 'py', (0.40, 0.0), (0.56, -0.08), (0.66, -0.10), (0.82, 0.03), (0.92, -0.01)); once(c, 'hips', 'rx', (0.42, 1), (0.62, 6), (0.82, -4), (0.93, 1)); once(c, 'hips', 'pz', (0.46, -0.03), (0.62, -0.10), (0.82, 0.05)); once(c, 'hips', 'rz', (0.56, -5), (0.70, 4), (0.84, -1))
    def shake(b, ch, k, d): once(c, b, ch, (0.74, 0), *[(min(0.985, t + d), v * k) for t, v in ((0.79, 1), (0.835, -1), (0.875, 0.8), (0.915, -0.5), (0.95, 0.2))])
    shake('neck_1', 'ry', 11, 0); shake('neck_2', 'ry', 9, 0.008); shake('head', 'rz', -15, 0.012); shake('chest', 'rz', 5, 0)
    arms(c, 'rx', (0.20, -20), (0.36, 34), (0.52, 38), (0.66, -28), (0.84, 6)); arms(c, 'rz', (0.22, 14), (0.40, 30), (0.56, 18), (0.76, 4), out=True)
    for i, b in enumerate(TAIL): d = 0.01 * i; once(c, b, 'rx', (0.26 + d, 3.2), (0.38 + d, -3.0), (0.60 + d, 2.4), (0.78 + d, -0.8)); once(c, b, 'ry', (0.30 + d, 2.4), (0.52 + d, -2.6), (0.74 + d, 1.2))
    return c

def gulp():
    """Swallowing one whole, over the three seconds the rules take (or the shorter time for a small one). To 0.12 down to it, the jaws close on its head; to 0.38 it hauls it up, the prey hangs and swings; a dip, and at 0.48 it throws its head up with it; then four gulps, each a jerk of the skull forward under it; at 0.93 the jaws snap shut, the head sinks, the throat works."""
    c = {}; end = 0.999
    def k(b, ch, *keys): c[b, ch] = [(0.0, 0.0)] + list(keys) + [(1.0, keys[-1][1])]
    beats = (0.55, 0.65, 0.75, 0.85)
    def jerk(base, out, back): return [x for t in beats for x in ((t, base + out), (t + 0.045, base + back))]
    k('hips', 'py', (0.05, 0.02), (0.11, -0.16), (0.17, -0.18), (0.32, -0.02), (0.41, -0.10), (0.48, 0.03), *jerk(-0.01, 0.02, -0.05), (0.94, -0.03), (end, -0.05)); k('hips', 'pz', (0.05, -0.05), (0.11, 0.12), (0.18, 0.05), (0.34, -0.12), (0.41, -0.06), (0.48, -0.10), (0.9, -0.06), (end, 0.0)); k('hips', 'rx', (0.05, -3), (0.11, 9), (0.17, 8), (0.34, -7), (0.41, 0), (0.48, -9), *jerk(-8, 2, -2), (0.95, -3), (end, 0))
    k('hips', 'ry', (0.18, 0), (0.24, 6), (0.31, -5), (0.38, 0), (end, 0)); k('hips', 'rz', (0.18, 0), (0.25, -4), (0.32, 3), (0.39, 0), (end, 0))
    for i, b in enumerate(SPINE): k(b, 'rx', (0.05, -2), (0.11, 4), (0.17, 4), (0.35 + 0.01 * i, -4), (0.41, 1), (0.49, -6), *jerk(-5, 2, -1.5), (0.95, -1), (end, 1)); k(b, 'ry', (0.18, 0), (0.25, 5), (0.32, -4), (0.39, 0), (end, 0))
    k('neck_1', 'rx', (0.05, -14), (0.11, 14), (0.17, 12), (0.33, -14), (0.41, 2), (0.49, -27), *jerk(-24, 9, -5), (0.94, -20), (0.97, -6), (end, 3)); k('neck_2', 'rx', (0.05, -8), (0.11, 8), (0.17, 6), (0.33, -8), (0.41, 2), (0.49, -16), *jerk(-14, 6, -3), (0.94, -12), (0.97, 0), (end, 4)); k('head', 'rx', (0.05, 8), (0.11, 4), (0.17, 4), (0.33, 2), (0.41, 6), (0.49, -24), *jerk(-22, 4, -4), (0.94, -14), (0.97, 2), (end, 5))
    k('neck_1', 'ry', (0.18, 0), (0.26, 9), (0.33, -7), (0.40, 0), (end, 0)); k('head', 'rz', (0.18, 0), (0.27, -8), (0.34, 7), (0.41, 0), (end, 0))
    k('jaw', 'rx', (0.03, 12), (0.075, 46), (0.115, 16), (0.38, 15), (0.44, 20), (0.49, 58), *jerk(50, 8, -8), (0.905, 50), (0.935, 2), (0.96, 9), (end, 2))
    for i, b in enumerate(TAIL): d = 0.008 * i; k(b, 'rx', (0.06 + d, -1.5), (0.13 + d, 2.6), (0.34 + d / 2, -2.2), (0.42 + d / 4, 0.5), (0.50 + d / 4, -2.8), (0.6 + d / 4, -1.6), (0.7 + d / 4, -2.6), (0.9, -1.2), (end, 0)); k(b, 'ry', (0.18, 0), (0.25 + d / 2, -2.4), (0.33 + d / 2, 2.0), (0.42 + d / 4, 0), (end, 0))
    for s, g in (('L', 1), ('R', -1)): k('upperarm_' + s, 'rx', (0.06, 20), (0.12, -30), (0.36, 14), (0.49, 34), *jerk(26, 6, -8), (end, 0)); k('upperarm_' + s, 'rz', (0.12, 10 * g), (0.49, 26 * g), (0.9, 18 * g), (end, 0)); k('hand_' + s, 'rx', (0.12, -20), (0.5, 18), (0.9, 10), (end, 0))
    return c

rig('deepmaw'); N = 65; clips = [('Bite', bite()), ('Latch', latch()), ('Sweep', sweep()), ('Claw', claw()), ('HitFront', hit_front()), ('HitSide', hit_side()), ('HitBack', hit_back()), ('Fall', fall()), ('Rise', rise()), ('Gulp', gulp())]
src = '// written by tools/motion/deepmaw_fight.py: change the key poses there, not here\nnamespace Deepmaw.Core.Body;\n\npublic static class ClipsDeepmawFight\n{\n    /* %d rows, bones as in ClipsDeepmaw; the hips in 1/1000 R, turns in 1/100 of a degree */\n    public const float Wound = %gf, Struck = %gf, Held = %gf;\n' % (N, W, C, H)
for name, c in clips:
    src += f'    public static readonly short[] {name} =\n    {{\n'
    for r in bake(name.lower(), c, False, n=N): src += '        ' + ', '.join([str(round(v * 1000)) for v in r[:3]] + [str(round(v * 5729.5779513)) for v in r[3:]]) + ',\n'
    src += '    };\n'
open(os.path.join(ROOT, 'godot/core/Body/Clips.DeepmawFight.cs'), 'w').write(src + '}\n'); print('fight written')
