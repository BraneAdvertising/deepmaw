"""GORMAUL: joints and anatomy of the four forms. a = age 0 (hatchling, f0) .. 1 (titan, f3)."""
import numpy as np
from sdf import *
V = lambda *p: np.array(p, float)
AGE = [0.0, 0.36, 0.72, 1.0]
def mix(p, q, a): return np.asarray(p, float) * (1 - a) + np.asarray(q, float) * a

def joints(a):
    """bind positions (left side). Titan: a gorilla half risen on its knuckles, chest open, head carried high in front of the hump. Hatchling: a crouching monkey."""
    J = {}
    P = lambda n, y, o: J.__setitem__(n, mix(y, o, a))
    P('root', (0, 0, 0), (0, 0, 0));            P('hips', (0, .84, -.40), (0, .88, -.46))
    P('spine_1', (0, 1.02, -.32), (0, 1.05, -.36)); P('spine_2', (0, 1.20, -.19), (0, 1.24, -.21)); P('chest', (0, 1.37, -.03), (0, 1.44, -.03))
    P('neck_1', (0, 1.55, .22), (0, 1.70, .25)); P('neck_2', (0, 1.63, .32), (0, 1.79, .36)); P('head', (0, 1.72, .40), (0, 1.85, .44))
    P('jaw', (0, 1.68, .50), (0, 1.785, .535)); J['eye_L'] = J['head'] + EYE(a)[0] * HEAD(a)
    
    for i in range(4): J['tongue_%d' % (i + 1)] = J['head'] + V(0, -.105 - .004 * i, .115 + .048 * i) * HEAD(a)
    P('thigh_L', (.17, .80, -.38), (.27, .84, -.42)); P('shin_L', (.40, .56, .02), (.47, .50, -.06)); P('foot_L', (.36, .13, -.30), (.47, .135, -.34)); P('toe_L', (.40, .055, -.08), (.51, .06, -.10))
    P('upperarm_L', (.40, 1.41, .10), (.67, 1.55, .13)); P('forearm_L', (.63, 1.00, .12), (1.04, 1.00, .15)); P('hand_L', (.70, .50, .38), (1.09, .43, .46)); P('claws_L', (.71, .25, .48), (1.10, .20, .57))
    for n in [k for k in J if k.endswith('_L')]: J[n[:-1] + 'R'] = J[n] * (-1, 1, 1)
    for s, m in (('L', 1), ('R', -1)):
        J['x_chg_fist_' + s] = J['hand_' + s]; J['x_chg_ulna_' + s] = J['forearm_' + s]; J['x_chg_cap_' + s] = J['upperarm_' + s]; J['x_chg_vent_' + s] = mix((.15, 1.50, -.12), (.26, 1.68, -.14), a) * (m, 1, 1)
    if a < .9: k = 1 - a / .9; h = J['hips']; J['_tail'] = [h + V(*q) * (.40 + .60 * k) for q in ((0, .02, -.10), (0, -.10, -.32), (.05, -.30, -.52), (.14, -.50, -.60), (.26, -.62, -.50), (.36, -.60, -.34), (.40, -.50, -.26))]
    return J

def rot_x(p, c, deg):
    """turn points about the x axis through c: positive opens the jaw (front goes down)"""
    t = np.radians(deg); p = np.asarray(p, float) - c; return np.array([p[0], p[1] * np.cos(t) - p[2] * np.sin(t), p[1] * np.sin(t) + p[2] * np.cos(t)]) + c

THICK = lambda a: .26 + .74 * a          # the young one is stockier than a straight line between the two would make it
def body(a, h=0.0125, F=None):
    J = joints(a); ak = THICK(a); L = lambda x, y: float(x + (y - x) * ak); F = F or Field((0, -.02, -1.0), (1.55, 2.45, 1.3), h); m = L(.60, 1.0)   # m: how thick the muscles are
    hip, s1, s2, ch, n1, n2, hd = (J[k] for k in ('hips', 'spine_1', 'spine_2', 'chest', 'neck_1', 'neck_2', 'head')); sh, el, wr, kn = J['upperarm_L'], J['forearm_L'], J['hand_L'], J['claws_L']; th, ne, an, to = J['thigh_L'], J['shin_L'], J['foot_L'], J['toe_L']
    up = unit(ch - hip)
    # ---- trunk: a barrel that hangs from the spine; pot belly, narrow hips
    F.ell(ch + V(0, -.06, .06) * 1, (L(.27, .47), L(.30, .37), L(.25, .36)), .1, dir=(0, -.35, 1), pw=2.3)
    F.ell(s2 + V(0, -.05, .11), (L(.235, .435), L(.27, .36), L(.250, .420)), .12, dir=(0, -.25, 1)); F.ell(s1 + V(0, -.03, .11), (L(.215, .420), L(.22, .30), L(.235, .400)), .12)
    F.ell(hip + V(0, .00, .06), (L(.19, .345), L(.18, .25), L(.18, .27)), .1)
    # back: hump of the trapezius, two long muscles beside the spine, lats that flare to the arm pits
    F.ell(ch + V(0, L(.12, .20), L(-.06, -.05)), (L(.20, .36), L(.13, .20), L(.18, .27)), .12); F.cone(ch + V(0, -.16, L(.31, .50)), ch + V(0, -.66, L(.27, .40)), .010, .014, .035, 's')
    F.chain([hip + V(L(.07, .10), .10, -.13), s1 + V(L(.07, .11), .08, -.15), s2 + V(L(.075, .12), .10, -.16), ch + V(L(.08, .13), .16, -.17)], [L(.05, .07), L(.055, .085), L(.065, .10), L(.08, .11)], .10)
    F.cone(s1 + V(L(.10, .20), .05, -.02), sh + V(L(-.06, -.09), -.16, -.10), .09 * m, L(.10, .20), .1, flat=.8)
    # trapezius: from the back of the skull to the shoulder
    F.chain([hd + V(L(.05, .07), L(.06, .10), -.10), n1 + V(L(.10, .19), L(.03, .08), -.13), sh + V(L(-.10, -.13), L(.07, .15), -.10)], [L(.10, .15), L(.11, .19), L(.09, .15)], .1)
    F.chain([ch + V(0, .10, .05), n1, n2, hd], [L(.18, .30), L(.165, .28), L(.155, .255), L(.14, .225)], .1)
    # chest plates, collar bones, breast bone groove; belly blocks
    pc = ch + V(L(.128, .228), L(-.06, -.04), L(.255, .395)); F.ell(pc, (L(.130, .240), L(.110, .175), L(.060, .110)), .030, dir=(.32, -.22, 1), pw=2.6); F.cone(pc + V(.10, .06, -.03), sh + V(-.02, -.05, .06), L(.06, .11), L(.05, .10), .05)
    F.cone(n1 + V(L(.03, .05), L(-.10, -.12), L(.10, .20)), sh + V(-.05, .05, .08), .022, .03, .05)
    F.cone(ch + V(0, .10, L(.30, .47)), ch + V(0, -.22, L(.30, .47)), .020, .026, .04, 's')
    # the belly wall: broad flat plates, barely parted, over a heavy gut
    bl = lambda y: float(np.interp(y, [-.75, -.55, -.35, -.15], [L(.20, .30), L(.265, .425), L(.285, .450), L(.285, .435)]))
    for i, y in enumerate((-.19, -.325, -.455, -.575)): F.ell(ch + V(L(.062, .108), y * L(.92, 1), bl(y) - L(.030, .045)), (L(.078, .145) * (1, 1, .95, .85)[i], L(.068, .084), L(.036, .056)), .046, dir=(.22, -.12 - .10 * i, 1), pw=2.4)
    for i in range(4): q = ch + V(L(.18, .335) - .010 * i, L(-.17, -.16) - .080 * i, L(.14, .20) - .010 * i); F.ell(q, (L(.03, .045), L(.026, .036), L(.06, .10)), .04, dir=(-.5, -.45, 1))      # teeth of the serratus
    # ---- arm: longer than the leg, heavier below the elbow than above it
    ax = unit(el - sh); out = V(1, 0, 0); fw = V(0, 0, 1)
    F.ell(sh + V(L(.03, .065), L(.01, .03), -.01), (L(.115, .228), L(.15, .268), L(.125, .240)), .05, dir=(.15, 0, 1), up=(-.45, 1, 0)); F.ell(sh + V(L(.00, .02), -.03, L(.07, .13)), (L(.08, .13), L(.12, .19), L(.06, .10)), .05, up=(-.35, 1, 0)); F.ell(sh + V(L(.01, .02), -.02, L(-.07, -.13)), (L(.08, .14), L(.11, .18), L(.06, .10)), .05, up=(-.4, 1, 0))
    F.cone(sh, el, L(.085, .145), L(.062, .115), .06); F.ell(mix(sh, el, .58) + V(.0, 0, L(.045, .085)), (L(.055, .10), L(.06, .10), L(.13, .20)), .035, dir=ax); F.ell(mix(sh, el, .52) + V(L(.02, .035), 0, L(-.05, -.09)), (L(.06, .115), L(.055, .10), L(.15, .22)), .035, dir=ax); F.ell(mix(sh, el, .80) + V(L(.03, .06), 0, .02), (L(.035, .06), L(.05, .08), L(.09, .13)), .03, dir=ax)
    F.ell(el + V(.0, .0, L(-.045, -.075)), (L(.045, .07),) * 3, .04)
    fx = unit(wr - el); F.cone(el, wr, L(.075, .15), L(.058, .125), .06); F.ell(mix(el, wr, .30) + V(L(.03, .06), 0, .03), (L(.075, .155), L(.08, .170), L(.17, .26)), .04, dir=fx); F.ell(mix(el, wr, .33) + V(L(-.035, -.065), 0, L(.0, .0)), (L(.065, .135), L(.075, .155), L(.17, .25)), .04, dir=fx); F.cone(mix(el, wr, .5) + V(0, 0, L(-.04, -.07)), wr + V(0, 0, L(-.02, -.035)), L(.035, .06), L(.03, .045), .03)
    hand(F, J, a, L)
    # ---- leg: short and thick, always bent, a long gripping foot
    tx = unit(ne - th); F.cone(th, ne, L(.125, .225), L(.08, .145), .09); F.ell(mix(th, ne, .45) + V(L(.02, .03), .04, .04), (L(.10, .175), L(.10, .16), L(.22, .28)), .06, dir=tx); F.ell(mix(th, ne, .5) + V(L(.0, .0), L(-.05, -.08), L(-.03, -.03)), (L(.075, .14), L(.08, .13), L(.18, .23)), .06, dir=tx); F.ell(hip + V(L(.11, .19), -.03, L(-.12, -.12)), (L(.12, .20), L(.13, .21), L(.10, .14)), .12)
    F.ell(ne + V(0, .01, L(.035, .05)), (L(.062, .10), L(.07, .115), L(.05, .075)), .04)
    cx = unit(an - ne); F.cone(ne, an, L(.07, .125), L(.042, .078), .06); F.ell(mix(ne, an, .34) + V(.0, L(-.0, -.0), L(-.045, -.07)), (L(.06, .115), L(.055, .095), L(.14, .175)), .04, dir=cx); F.cone(mix(ne, an, .6) + V(0, 0, L(-.04, -.055)), an + V(0, -.03, L(-.06, -.09)), L(.03, .05), L(.028, .045), .03)
    foot(F, J, a, L)
    return J, F

def hand(F, J, a, L):
    """a real hand resting on its middle knuckles: broad back, four fingers folded under, a short thumb"""
    wr, kn = J['hand_L'], J['claws_L']; g = L(.60, 1.0); y0 = .0
    F.cone(wr + V(0, 0, 0), kn + V(0, .03, 0), .105 * g, .115 * g, .05, flat=.62, up=(0, .45, 1))
    for i in range(4):   # index (inside) .. little finger (outside)
        x = (-.115 + .077 * i) * g; r = (.047, .051, .049, .043)[i] * g; l = (.95, 1.05, 1.0, .85)[i] * g; b = kn + V(x, .055 * g + (.0, .012, .006, -.012)[i] * g, .035 * g)
        k1 = V(b[0] + (i - 1.5) * .010 * g, .115 * g + .005, b[2] + .105 * l); k2 = V(k1[0], .052 * g, k1[2] - .045 * l); k3 = V(k2[0], .040 * g, k2[2] - .10 * l)
        F.ell(b, (r * 1.18,) * 3, .02); F.cone(b, k1, r, r * .98, .012); F.ell(k1, (r * 1.10,) * 3, .012); F.cone(k1, k2, r * .98, r * .9, .010); F.cone(k2, k3, r * .92, r * .78, .010)
        for q in (.35, .7): c = mix(b, k1, q); F.ell(c + V(0, r * .95, r * .35), (r * .95, r * .13, r * .16), .012, 's')
    t0 = wr + V(-.085 * g, -.06 * g, .05 * g); t1 = kn + V(-.185 * g, .03 * g, .06 * g); t2 = V(t1[0] - .01 * g, max(.05 * g, t1[1] - .11 * g), t1[2] + .075 * g); F.cone(t0, t1, .055 * g, .05 * g, .03); F.ell(t1, (.052 * g,) * 3, .015); F.cone(t1, t2, .046 * g, .036 * g, .012)

def foot(F, J, a, L):
    an, to = J['foot_L'], J['toe_L']; g = L(.62, 1.0)
    F.ell(V(an[0] - .005, .075 * g, an[2] - .075 * g), (.082 * g, .078 * g, .095 * g), .05); F.cone(V(an[0], .10 * g, an[2]), V(to[0], .062 * g, to[2]), .088 * g, .070 * g, .06, flat=.72); F.ell(V(to[0], .055 * g, to[2] + .0), (.135 * g, .052 * g, .085 * g), .04)
    for i in range(4):
        x = to[0] + (-.055 + .062 * i) * g; l = (.17, .175, .16, .135)[i] * g; r = (.036, .037, .035, .032)[i] * g; b = V(x, .058 * g, to[2] + .045 * g); k = V(x + (i - 1.2) * .012 * g, .078 * g, b[2] + l * .52); e = V(k[0] + (i - 1.2) * .004 * g, .030 * g, b[2] + l)
        F.cone(b, k, r, r, .015); F.ell(k, (r * 1.08,) * 3, .01); F.cone(k, e, r * .98, r * .82, .01)
    b = V(to[0] - .085 * g, .06 * g, an[2] + .10 * g); k = V(to[0] - .185 * g, .066 * g, to[2] + .005 * g); e = V(to[0] - .195 * g, .036 * g, to[2] + .115 * g); F.cone(b, k, .056 * g, .048 * g, .03); F.ell(k, (.05 * g,) * 3, .012); F.cone(k, e, .045 * g, .036 * g, .012)      # the great toe stands off like a thumb

HEAD = lambda a: 1.10 + .10 * a          # the head's own scale
EYE = lambda a: (mix((.098, .113, .272), (.092, .106, .276), a), float(.043 + (.031 - .043) * a))
def head(a, gape=12.0, h=0.0065, F=None):
    """skull, face, lips, mouth cavity. gape: how far the jaw is open (12 in the bind pose)"""
    J = joints(a); L = lambda x, y: float(x + (y - x) * a); hd = J['head']; jp = J['jaw']; F = F or Field((0, hd[1] - .50, hd[2] - .42), (.50, hd[1] + .60, hd[2] + .78), h, far=.3); g = HEAD(a); H = lambda x, y, z: hd + V(x, y, z) * g; jr = lambda p: rot_x(p, jp, gape - 12.0); G = lambda *r: tuple(x * g for x in r)
    # ---- skull: brain case, and over it the tall crest that the chewing muscles hang from: one rounded cone, not a knob
    F.ell(H(0, .13, .02), G(L(.165, .160), L(.165, .155), L(.175, .185)), .06); F.ell(H(0, L(.190, .218), L(-.02, -.050)), G(L(.110, .122), L(.120, .150), L(.140, .185)), .10, dir=(0, -.30, 1)); F.ell(H(.095, L(.14, .165), .02), G(.070, L(.10, .13), .125), .07)
    F.ell(H(0, .06, .165), G(.150, .165, .125), .08)                                                                   # the mask of the face fills the space between brow, cheek bones and muzzle
    # brow: one heavy bar, lowest over the nose
    F.chain([H(0, L(.146, .142), .304), H(.050, L(.158, .154), .316), H(.112, L(.184, .184), .276), H(.162, L(.152, .148), .190)], [L(.043, .046) * g, L(.047, .052) * g, L(.041, .047) * g, .032 * g], .030)
    F.chain([H(.158, .115, .175), H(.172, .050, .120), H(.165, .02, .02)], [.040 * g, .050 * g, .060 * g], .06)           # cheek arch
    F.ell(H(.118, .020, .195), G(.060, .080, .085), .06)
    # ---- muzzle: short, broad and blunt
    F.ell(H(0, .000, .255), G(L(.128, .138), .088, L(.130, .135)), .05, pw=2.4); F.cone(H(0, .135, .285), H(0, .060, L(.350, .355)), .036 * g, .052 * g, .045); F.ell(H(.078, .050, .290), G(.055, .050, .070), .05)
    F.ell(H(0, .062, L(.378, .392)), G(.054, .040, .034), .028); F.ell(H(.062, .046, L(.356, .368)), G(.044, .040, .042), .020)      # nose: a flat heart with flared wings
    op = min(1, max(0, (gape - 12) / 45)); F.chain([H(0, -.055 + .024 * op, L(.374, .384)), H(.062, -.053 + .038 * op, .352), H(.112, -.060 + .012 * op, .290), H(.138, -.068 - .030 * op, .205)], [.027 * g, .027 * g, .028 * g, .030 * g], .035)      # the upper lip follows the row of teeth
    # eyes: deep under the brow
    ep, er = EYE(a); e = H(*ep); er *= g; F.ell(e + V(.006, .0, .030) * g, G(L(.056, .044), L(.044, .030), .042), .025, 's', dir=(.35, -.05, 1)); F.ell(e, (er * 1.18,) * 3, .014); F.ell(e + V(.10 * er, -.02 * er, er * .95), (er * L(1.02, 1.05), er * L(.58, .42), er * .70), .007, 's', dir=(.22, 0, 1), up=(L(-.20, -.34), 1, 0)); F.chain([H(.040, .080, .315), H(.085, .062, .292), H(.128, .080, .235)], [.013 * g, .017 * g, .013 * g], .018)
    F.ell(H(.031, .030, L(.394, .404)), G(.017, .011, .030), .010, 's', dir=(.35, .55, 1), up=(.5, 1, 0)); F.chain([H(.044, .050, L(.392, .402)), H(.066, .046, L(.372, .384)), H(.082, .028, .350)], [.007 * g, .006 * g, .004 * g], .008, 's')     # nostrils: wide commas
    for i in range(4): F.cone(H(.010 + .010 * i, .118 - .014 * i, .330 + .006 * i), H(.052 + .014 * i, .112 - .024 * i, .305 - .006 * i), .0055 * g, .003 * g, .012, 's')      # folds over the nose
    for i in range(3): F.cone(H(.0, L(.222, .225) + .022 * i, .275 - .020 * i), H(.090, L(.234, .232) + .022 * i, .235 - .022 * i), .005 * g, .003 * g, .014, 's')
    for y0, y1 in ((.150, .215), (.140, .200)): F.cone(H(.016 if y0 > .145 else .034, y0, .330), H(.022 if y0 > .145 else .046, y1, .318), .006 * g, .003 * g, .012, 's')      # the frown
    for i in range(3): F.chain([H(.052 + .012 * i, .092 - .012 * i, .326 - .006 * i), H(.086 + .012 * i, .040 - .014 * i, .300 - .012 * i), H(.098 + .012 * i, -.012 - .008 * i, .285 - .016 * i)], [.005 * g, .0095 * g, .004 * g], .010, 's')      # snarl folds beside the nose
    for i in range(3): F.chain([H(.060 + .004 * i, .066 - .010 * i, .300), H(.100, .052 - .011 * i, .276), H(.134, .066 - .012 * i, .225)], [.003 * g, .0045 * g, .003 * g], .008, 's')      # bags under the eye
    F.chain([H(.086, .055, .315), H(.128, .005, .270), H(.146, -.055, .225)], [.006 * g, .007 * g, .004 * g], .016, 's')              # the fold from the nose to the corner of the mouth
    # ---- lower jaw, turned about the hinge
    Q = lambda x, y, z: jr(H(x, y, z))
    F.chain([Q(.150, -.01, .06), Q(.150, -.120, .085), Q(.116, -.152, .190), Q(.056, -.154, .272), Q(0, -.152, .292)], [.060 * g, .062 * g, .050 * g, .044 * g, .044 * g], .05); F.ell(Q(0, -.150, .190), G(.110, .050, .130), .05); F.ell(Q(.140, -.050, .09), G(.055, .110, .095), .06)
    F.chain([Q(0, -.112 - .016 * op, .354), Q(.056, -.110 - .018 * op, .334), Q(.104, -.104 - .010 * op, .268), Q(.128, -.092, .185)], [.021 * g, .021 * g, .022 * g, .026 * g], .03)
    F.chain([H(.110, .000, .270), H(.146, -.050 - .035 * op, .205), Q(.134, -.105, .190)], [.034 * g, .044 * g, .042 * g], .045); F.cone(H(.150, .02, .10), Q(.150, -.10, .10), .060 * g, .060 * g, .06)       # the cheek stretches between them
    F.cone(Q(0, -.17, .16), H(0, -.13, -.13), .100 * g, .150 * g, .10); F.cone(H(.09, .02, -.08), H(.11, -.18, -.18), .130 * g, .160 * g, .10); F.cone(H(0, .10, -.10), H(0, -.10, -.26), .150 * g, .190 * g, .10)      # throat and nape run into the neck
    # ---- mouth: a wedge between the lips that closes toward the hinge
    n = 8
    for i in range(n):
        t = i / (n - 1); z = .345 - .275 * t; w = (.090, .108, .116, .118, .114, .104, .088, .064)[i]; u = H(0, -.071 + .003 * t + op * (.034 - .092 * t), z); d = Q(0, -.101 + .027 * t - op * .012 * t, z); c = (u + d) / 2; hh = max(.009, np.linalg.norm(u - d) / 2 + .004); F.ell(c, (w * g, hh, .040 * g), .012, 's', pw=2.6)
    F.cone(H(0, -.084, .40), H(0, -.075, .10), .010, .03, .01, 's')
    # ears: a cupped shell; large on the young one
    q = L(1.05, .50); ec = H(.180, L(.080, .090), -.030); F.ell(ec + V(.040, .015, -.020) * q * g, G(.018 * q + .006, .098 * q, .076 * q), .014, dir=(-.45, .0, 1)); F.ell(ec + V(.060, .012, .004) * q * g, G(.016 * q + .003, .074 * q, .054 * q), .010, 's', dir=(-.45, 0, 1)); F.ell(ec + V(.020, -.01, .02) * q * g, G(.03, .04 * q + .015, .03), .02)
    return J, F

def tooth(b, d, l, w, t, bend=0.0, out=(0, 0, 1), sharp=1.0, n=7, m=5):
    """one tooth: root point b, direction d, length l, width w across, t thick; bend: how far the tip leans along `out`; sharp 1: a fang, 0: a worn block"""
    d = unit(d); o = np.asarray(out, float); o = unit(o - d * (o @ d)); x = np.cross(d, o); v, f = [], []
    for i in range(m):
        u = i / (m - 1); r = (1 - u ** 1.6) ** .75 * (1 - .12 * u) if sharp > .5 else (1 - .16 * u) * (1 if i < m - 1 else .72); c = b + d * l * (u * 1.18 - .18) + o * bend * l * u * u
        for k in range(n): q = 2 * np.pi * k / n; v.append(c + (x * np.cos(q) * w + o * np.sin(q) * t) * max(r, .03) * .5)
    for i in range(m - 1):
        for k in range(n): a, b1 = i * n + k, i * n + (k + 1) % n; f += [(a, b1, b1 + n), (a, b1 + n, a + n)]
    v.append(np.mean(v[-n:], 0) + d * l * (.01 if sharp > .5 else .03)); f += [((m - 1) * n + k, (m - 1) * n + (k + 1) % n, len(v) - 1) for k in range(n)]; return np.array(v), np.array(f)[:, ::-1]

def mouth(a, gape=12.0):
    """teeth, gums, tongue: list of (name, bone, v, f)"""
    J = joints(a); hd, jp, g = J['head'], J['jaw'], HEAD(a); L = lambda x, y: float(x + (y - x) * a); op = min(1, max(0, (gape - 12) / 45)); H = lambda x, y, z: hd + V(x, y, z) * g; Q = lambda x, y, z: rot_x(H(x, y, z), jp, gape - 12.0); out = []
    #         x     z     width  length sharp   along the arch from the middle to the back
    U = [(.018, .352, .036, .052, 0), (.052, .343, .032, .046, 0), (.080, .318, .044, L(.066, .098), 1), (.099, .272, .036, .040, 0), (.106, .232, .040, .036, 0), (.110, .188, .042, .028, 0)]
    D = [(.015, .336, .030, .046, 0), (.043, .328, .028, .044, 0), (.069, .306, .040, L(.056, .084), 1), (.093, .262, .036, .038, 0), (.101, .222, .038, .028, 0), (.106, .178, .042, .026, 0)]
    for s, S in ((1, 'L'), (-1, 'R')):
        for i, (x, z, w, l, k) in enumerate(U): v, f = tooth(H(s * x, -.058 + .020 * (i < 3) * op, z), V(s * (.10 if k else .02), -1, .10 if k else .04), l * g, w * g, (.034 if k else .024 + .008 * (i > 2)) * g, -.16 if k else 0, (s * x * 3, 0, .3), k); out.append(('canine_' + S if k else 'tooth_upper_%s%d' % (S, i), 'head', v, f))
        for i, (x, z, w, l, k) in enumerate(D):
            b = H(s * x, -.112, z); v, f = tooth(b, V(s * (.12 if k else .02), 1, .08 if k else .02), l * g, w * g, (.032 if k else .023 + .008 * (i > 2)) * g, -.14 if k else 0, (s * x * 3, 0, .3), k); v = np.stack([rot_x(p, jp, gape - 12.0) for p in v]); out.append(('tooth_lower_%s%d' % (S, i), 'jaw', v, f))
    # gums and tongue as their own small sculpts
    F = Field((0, hd[1] - .45, hd[2]), (.22, hd[1] + .05, hd[2] + .5), .006, far=.2); A = [H(x, -.046 + (.020 * op if x < .09 else 0), z - .004) for x, z, *_ in U]; F.chain([H(0, -.046 + .020 * op, .350)] + A + [H(.112, -.056, .14)], [.019 * g] * 8, .012); v, f = F.mesh(); out.append(('gum_upper', 'head', v, f))
    F = Field((0, hd[1] - .55, hd[2] - .05), (.22, hd[1] + .05, hd[2] + .5), .006, far=.2); A = [Q(x, -.118, z - .006) for x, z, *_ in D]; F.chain([Q(0, -.118, .332)] + A + [Q(.108, -.112, .13)], [.019 * g] * 8, .012); v, f = F.mesh(); out.append(('gum_lower', 'jaw', v, f))
    F = Field((0, hd[1] - .55, hd[2] - .05), (.22, hd[1] + .05, hd[2] + .5), .006, far=.2)
    for i in range(6): t = i / 5; F.ell(Q(0, -.108 + .030 * np.sin(t * 2.6) , .085 + .200 * t), (.066 * g * (1 - .30 * t * t), .020 * g, .046 * g), .025)
    F.cone(Q(0, -.055, .12), Q(0, -.080, .285), .004, .005, .02, 's'); v, f = F.mesh(); out.append(('tongue', 'jaw', v, f)); return out

def whole(a, gape=12.0, h=.0075):
    """body, neck, head and tail as one skin: (joints, field)"""
    J, F = body(a, h); head(a, gape, F=F)
    if '_tail' in J:
        from scipy.interpolate import CubicSpline
        K = np.array(J['_tail']); n = 24; C = CubicSpline(np.arange(len(K)), K)(np.linspace(0, len(K) - 1, n)); full = Field((-.55, F.lo[1], F.lo[2]), (.75, 1.25, F.lo[2] + F.h * 130), h, mirror=False); o = np.round((full.lo - F.lo) / h).astype(int); F.tail = (C, np.linspace(.056, .030, n))
    return J, F
