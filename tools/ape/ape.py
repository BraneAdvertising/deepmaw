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
    P('root', (0, 0, 0), (0, 0, 0));            P('hips', (0, .66, -.42), (0, .86, -.46))
    P('spine_1', (0, .82, -.34), (0, 1.03, -.36)); P('spine_2', (0, .98, -.21), (0, 1.22, -.21)); P('chest', (0, 1.13, -.03), (0, 1.42, -.03))
    P('neck_1', (0, 1.31, .22), (0, 1.62, .28)); P('neck_2', (0, 1.38, .33), (0, 1.69, .42)); P('head', (0, 1.45, .43), (0, 1.75, .54))
    J['jaw'] = J['head'] + V(0, -.0545, .079) * HEAD(a); J['eye_L'] = J['head'] + EYE(a)[0] * HEAD(a)
    for i in range(4): J['tongue_%d' % (i + 1)] = J['head'] + V(0, -.105 - .004 * i, .115 + .048 * i) * HEAD(a)
    P('thigh_L', (.21, .63, -.38), (.26, .82, -.42)); P('shin_L', (.45, .50, .05), (.47, .49, -.06)); P('foot_L', (.41, .13, -.27), (.47, .135, -.34)); P('toe_L', (.45, .055, -.04), (.51, .06, -.10))
    P('upperarm_L', (.50, 1.21, .12), (.71, 1.55, .13)); P('forearm_L', (.80, .81, .13), (1.10, 1.01, .15)); P('hand_L', (.89, .42, .40), (1.16, .47, .46)); P('claws_L', (.90, .22, .50), (1.17, .24, .57))
    for n in [k for k in J if k.endswith('_L')]: J[n[:-1] + 'R'] = J[n] * (-1, 1, 1)
    J['_a'] = a
    for s, m in (('L', 1), ('R', -1)):
        J['x_chg_fist_' + s] = J['hand_' + s]; J['x_chg_ulna_' + s] = J['forearm_' + s]; J['x_chg_cap_' + s] = J['upperarm_' + s]; J['x_chg_vent_' + s] = mix((.18, 1.27, -.12), (.26, 1.66, -.14), a) * (m, 1, 1)
    if a < .9: k = 1 - a / .9; h = J['hips']; J['_tail'] = [h + V(*q) * (.40 + .60 * k) for q in ((0, .02, -.10), (0, -.10, -.32), (.05, -.30, -.52), (.14, -.50, -.60), (.26, -.62, -.50), (.36, -.60, -.34), (.40, -.50, -.26))]
    return J

def rot_x(p, c, deg):
    """turn points about the x axis through c: positive opens the jaw (front goes down)"""
    t = np.radians(deg); p = np.asarray(p, float) - c; return np.array([p[0], p[1] * np.cos(t) - p[2] * np.sin(t), p[1] * np.sin(t) + p[2] * np.cos(t)]) + c

THICK = lambda a: .52 + .48 * a          # the young one is stockier than a straight line between the two would make it
def body(a, h=0.0125, F=None):
    J = joints(a); ak = THICK(a); L = lambda x, y: float(x + (y - x) * ak); F = F or Field((0, -.02, -1.0), (1.72, 2.45, 1.45), h); m = L(.60, 1.0); fa = 1.30   # m: how thick the muscles are
    hip, s1, s2, ch, n1, n2, hd = (J[k] for k in ('hips', 'spine_1', 'spine_2', 'chest', 'neck_1', 'neck_2', 'head')); sh, el, wr, kn = J['upperarm_L'], J['forearm_L'], J['hand_L'], J['claws_L']; th, ne, an, to = J['thigh_L'], J['shin_L'], J['foot_L'], J['toe_L']
    up = unit(ch - hip)
    # ---- trunk: a barrel that hangs from the spine; pot belly, narrow hips
    F.ell(ch + V(0, -.06, .06) * 1, (L(.27, .50), L(.30, .38), L(.25, .40)), .1, dir=(0, -.35, 1), pw=2.3)
    F.ell(s2 + V(0, -.05, .11), (L(.235, .435), L(.27, .36), L(.250, .420)), .12, dir=(0, -.25, 1)); F.ell(s1 + V(0, -.03, .11), (L(.200, .375), L(.22, .30), L(.225, .365)), .12)
    F.ell(hip + V(0, .00, .06), (L(.17, .29), L(.17, .23), L(.17, .25)), .1)
    # back: hump of the trapezius, two long muscles beside the spine, lats that flare to the arm pits
    F.ell(ch + V(0, L(.12, .20), L(-.06, -.05)), (L(.24, .46), L(.14, .24), L(.20, .30)), .12); F.cone(ch + V(0, -.16, L(.31, .50)), ch + V(0, -.66, L(.27, .40)), .010, .014, .035, 's')
    F.chain([hip + V(L(.07, .10), .10, -.13), s1 + V(L(.07, .11), .08, -.15), s2 + V(L(.075, .12), .10, -.16), ch + V(L(.08, .13), .16, -.17)], [L(.05, .07), L(.055, .085), L(.065, .10), L(.08, .11)], .10)
    F.cone(s1 + V(L(.10, .20), .05, -.02), sh + V(L(-.06, -.09), -.16, -.10), .09 * m, L(.10, .20), .1, flat=.8)
    # trapezius: from the back of the skull to the shoulder
    F.chain([hd + V(L(.05, .07), L(.06, .10), -.10), n1 + V(L(.10, .19), L(.03, .08), -.13), sh + V(L(-.10, -.13), L(.07, .15), -.10)], [L(.10, .16), L(.13, .24), L(.11, .20)], .1)
    F.chain([ch + V(0, .10, .05), n1, n2, hd], [L(.19, .33), L(.175, .31), L(.155, .26), L(.13, .19)], .1)
    # chest plates, collar bones, breast bone groove; belly blocks
    pc = ch + V(L(.132, .236), L(-.05, -.03), L(.262, .405)); F.ell(pc, (L(.128, .232), L(.108, .172), L(.076, .138)), .014, dir=(.30, -.10, 1), up=(-.18, 1, 0), pw=2.5); F.ell(pc + V(L(.055, .10), L(.040, .065), L(-.012, -.02)), (L(.105, .190), L(.060, .095), L(.060, .105)), .020, dir=(.42, .05, 1), up=(-.55, 1, 0))      # breast: a heavy lower plate, an upper one that runs to the shoulder
    F.cone(pc + V(L(.07, .13), .05, -.03), sh + V(-.02, -.05, .07), L(.06, .11), L(.05, .10), .03); F.cone(n1 + V(L(.03, .05), L(-.10, -.12), L(.10, .20)), sh + V(-.05, .05, .08), .022, .034, .03)
    F.cone(ch + V(0, .12, L(.33, .52)), ch + V(0, -.70, L(.33, .50)), L(.016, .024), L(.012, .018), .022, 's')
    # the belly: three pairs of plates and a long one below, each with its own bulge; slanting muscles at the side
    bl = lambda y: float(np.interp(y, [-.75, -.55, -.35, -.15], [L(.20, .30), L(.265, .425), L(.285, .450), L(.285, .435)]))
    for i, (y, w, hh, tl) in enumerate(((-.205, .98, .92, -.16), (-.330, 1.0, 1.0, -.05), (-.455, .95, 1.02, .06), (-.600, .82, 1.45, .05))): F.ell(ch + V(L(.068, .122), y * L(.92, 1), bl(y) - L(.034, .052)), (L(.076, .134) * w, L(.064, .078) * hh, L(.038, .062)), .034, dir=(.24, -.12 - .10 * i, 1), up=(tl, 1, 0), pw=2.5)
    F.chain([ch + V(L(.055, .10), y, bl(y) - L(.150, .235)) for y in (-.12, -.28, -.44, -.60, -.74)], [L(.110, .185), L(.115, .195), L(.115, .195), L(.110, .180), L(.100, .160)], .03); F.chain([ch + V(L(.150, .265), y, L(.080, .120)) for y in (-.14, -.30, -.46, -.60)], [L(.105, .180), L(.105, .180), L(.100, .170), L(.090, .150)], .03)      # solid flesh behind the plates: no tunnels under them
    for i in range(4): q = ch + V(L(.205, .375) - .012 * i, L(-.165, -.150) - .086 * i, L(.165, .235) - .012 * i); F.ell(q, (L(.034, .054), L(.028, .040), L(.075, .125)), .030, dir=(-.62, -.55, .8))      # teeth of the serratus
    for i in range(3): F.cone(ch + V(L(.255, .435), L(-.36, -.35) - .085 * i, L(.02, .03)), ch + V(L(.150, .265), L(-.46, -.48) - .070 * i, L(.225, .330)), L(.030, .048), L(.022, .034), .070)
    # ---- arm: longer than the leg, heavier below the elbow than above it
    ax = unit(el - sh); out = V(1, 0, 0); fw = V(0, 0, 1)
    F.ell(sh + V(L(.045, .085), L(.005, .02), .0), (L(.105, .205), L(.165, .285), L(.080, .145)), .020, dir=(.10, 0, 1), up=(-.45, 1, 0)); F.ell(sh + V(L(.005, .02), -.02, L(.085, .160)), (L(.085, .150), L(.140, .230), L(.062, .110)), .012, dir=(-.25, 0, 1), up=(-.40, 1, .1)); F.ell(sh + V(L(.01, .03), -.01, L(-.085, -.160)), (L(.085, .150), L(.130, .220), L(.062, .110)), .012, dir=(.35, 0, 1), up=(-.4, 1, 0))
    F.cone(sh, el, L(.085, .155), L(.066, .125), .05); F.ell(mix(sh, el, .56) + V(L(-.012, -.02), 0, L(.056, .108)), (L(.062, .118), L(.062, .112), L(.140, .215)), .012, dir=ax); F.ell(mix(sh, el, .50) + V(L(.030, .055), 0, L(-.050, -.092)), (L(.060, .115), L(.055, .105), L(.155, .235)), .012, dir=ax); F.ell(mix(sh, el, .56) + V(L(-.030, -.055), 0, L(-.046, -.085)), (L(.050, .095), L(.050, .092), L(.150, .225)), .012, dir=ax); F.ell(mix(sh, el, .82) + V(L(.036, .068), 0, .03), (L(.036, .064), L(.052, .088), L(.095, .140)), .012, dir=ax)
    F.ell(el + V(.0, .0, L(-.045, -.075)), (L(.045, .07),) * 3, .04)
    fx = unit(wr - el); F.cone(el, wr, L(.075, .15) * fa, L(.066, .135) * fa, .06); F.ell(mix(el, wr, .30) + V(L(.03, .06), 0, .03), (L(.075, .155) * fa, L(.08, .170) * fa, L(.17, .26)), .04, dir=fx); F.ell(mix(el, wr, .33) + V(L(-.035, -.065), 0, L(.0, .0)), (L(.065, .135) * fa, L(.075, .155) * fa, L(.17, .25)), .04, dir=fx); F.cone(mix(el, wr, .5) + V(0, 0, L(-.04, -.07)), wr + V(0, 0, L(-.02, -.035)), L(.035, .06), L(.03, .045), .03)
    for k, (dx, dz, w) in enumerate(((.62, .55, 1.0), (.10, .92, .85), (-.52, .66, .9), (.88, -.30, .9))): R_ = L(.062, .150) * fa; F.cone(mix(el, wr, .10) + V(dx * R_ * .80, 0, dz * R_ * .80), mix(el, wr, .86) + V(dx * R_ * .52, 0, dz * R_ * .52), L(.034, .070) * w, L(.016, .032) * w, .014)      # cords from the elbow to the wrist
    hand(F, J, a, L)
    # ---- leg: short and thick, always bent, a long gripping foot
    tx = unit(ne - th); F.cone(th, ne, L(.125, .225), L(.08, .145), .09); F.ell(mix(th, ne, .45) + V(L(.02, .03), .04, .04), (L(.10, .175), L(.10, .16), L(.22, .28)), .022, dir=tx); F.ell(mix(th, ne, .5) + V(L(.0, .0), L(-.05, -.08), L(-.03, -.03)), (L(.075, .14), L(.08, .13), L(.18, .23)), .06, dir=tx); F.ell(hip + V(L(.11, .19), -.03, L(-.12, -.12)), (L(.12, .20), L(.13, .21), L(.10, .14)), .12)
    F.ell(ne + V(0, .01, L(.035, .05)), (L(.062, .10), L(.07, .115), L(.05, .075)), .04)
    cx = unit(an - ne); F.cone(ne, an, L(.07, .125), L(.042, .078), .06); F.ell(mix(ne, an, .34) + V(.0, L(-.0, -.0), L(-.045, -.07)), (L(.06, .115), L(.055, .095), L(.14, .175)), .04, dir=cx); F.cone(mix(ne, an, .6) + V(0, 0, L(-.04, -.055)), an + V(0, -.03, L(-.06, -.09)), L(.03, .05), L(.028, .045), .03)
    foot(F, J, a, L)
    return J, F

def hand(F, J, a, L):
    """a real hand resting on its middle knuckles: broad back, four fingers folded under, a short thumb"""
    wr, kn = J['hand_L'], J['claws_L']; g = L(.74, 1.24)
    F.cone(wr + V(0, 0, 0), kn + V(0, .03, 0), .112 * g, .128 * g, .05, flat=.86, up=(0, .45, 1))
    for i in range(4):   # index (inside) .. little finger (outside)
        x = (-.138 + .096 * i) * g; r = (.053, .057, .054, .048)[i] * g; l = (.95, 1.05, 1.0, .85)[i] * g; b = kn + V(x, .055 * g + (.0, .012, .006, -.012)[i] * g, .035 * g)
        k1 = V(b[0] + (i - 1.5) * .016 * g, .115 * g + .005, b[2] + .105 * l); k2 = V(k1[0], .052 * g, k1[2] - .045 * l); k3 = V(k2[0], .040 * g, k2[2] - .10 * l)
        F.ell(b + V(0, r * .12, 0), (r * 1.36,) * 3, .010); F.cone(b, k1, r, r * .98, .006); F.ell(k1, (r * 1.22,) * 3, .008); F.cone(k1, k2, r * .98, r * .9, .010); F.cone(k2, k3, r * .92, r * .78, .010)
        for q in (.35, .7): c = mix(b, k1, q); F.ell(c + V(0, r * .95, r * .35), (r * .95, r * .13, r * .16), .012, 's')
    t0 = wr + V(-.085 * g, -.06 * g, .05 * g); t1 = kn + V(-.235 * g, .03 * g, .05 * g); t2 = V(t1[0] - .01 * g, max(.05 * g, t1[1] - .11 * g), t1[2] + .075 * g); F.cone(t0, t1, .066 * g, .062 * g, .03); F.ell(t1, (.064 * g,) * 3, .015); F.cone(t1, t2, .057 * g, .046 * g, .012)

def foot(F, J, a, L):
    an, to = J['foot_L'], J['toe_L']; g = L(.70, 1.0)
    F.ell(V(an[0] - .005, .075 * g, an[2] - .075 * g), (.082 * g, .078 * g, .095 * g), .05); F.cone(V(an[0], .10 * g, an[2]), V(to[0], .062 * g, to[2]), .088 * g, .070 * g, .06, flat=.72); F.ell(V(to[0], .055 * g, to[2] + .0), (.135 * g, .052 * g, .085 * g), .04)
    for i in range(4):
        x = to[0] + (-.055 + .062 * i) * g; l = (.17, .175, .16, .135)[i] * g; r = (.036, .037, .035, .032)[i] * g; b = V(x, .058 * g, to[2] + .045 * g); k = V(x + (i - 1.2) * .012 * g, .078 * g, b[2] + l * .52); e = V(k[0] + (i - 1.2) * .004 * g, .030 * g, b[2] + l)
        F.cone(b, k, r, r, .015); F.ell(k, (r * 1.08,) * 3, .01); F.cone(k, e, r * .98, r * .82, .01)
    b = V(to[0] - .085 * g, .06 * g, an[2] + .10 * g); k = V(to[0] - .185 * g, .066 * g, to[2] + .005 * g); e = V(to[0] - .195 * g, .036 * g, to[2] + .115 * g); F.cone(b, k, .056 * g, .048 * g, .03); F.ell(k, (.05 * g,) * 3, .012); F.cone(k, e, .045 * g, .036 * g, .012)      # the great toe stands off like a thumb

HEAD = lambda a: 1.16 - .10 * a          # the head's own scale
EYE = lambda a: (mix((.088, .130, .266), (.086, .129, .274), a), float(.0285 + (.0265 - .0285) * a))
ss = lambda a, b, x: (lambda t: t * t * (3 - 2 * t))(np.clip((x - a) / (b - a), 0, 1))
def short(x, y, z):
    """the muzzle is short and broad: everything below the eyes and before the cheeks is drawn back and out (head units)"""
    m = float(ss(.12, .06, y) * ss(.10, .22, z)); return V(x * (1 + .27 * m), y, z - .26 * m * max(0, z - .19))
def head(a, gape=12.0, h=0.0065, F=None):
    """skull, face, lips, mouth cavity. gape: how far the jaw is open (12 in the bind pose)"""
    J = joints(a); L = lambda x, y: float(x + (y - x) * a); hd = J['head']; jp = J['jaw']; F = F or Field((0, hd[1] - .50, hd[2] - .42), (.50, hd[1] + .60, hd[2] + .78), h, far=.3); g = HEAD(a); H = lambda x, y, z: hd + short(x, y, z) * g; jr = lambda p: rot_x(p, jp, gape - 12.0); G = lambda *r: tuple(x * g for x in r)
    # ---- skull: tall and narrow, the crest of the chewing muscles set back over it
    F.ell(H(0, .13, .01), G(.142, .150, .180), .06); F.ell(H(0, L(.190, .212), L(-.045, -.065)), G(L(.104, .098), L(.120, .138), L(.155, .190)), .11, dir=(0, -.35, 1)); F.ell(H(.080, .150, .02), G(.070, .105, .130), .07)
    F.ell(H(0, .075, .150), G(.150, .130, .125), .07)                                                                  # the mask of the face
    # brow: two heavy arcs of bone that meet low over the nose; everything below them lies in their shade
    F.chain([H(0, .160, .290), H(.045, .170, .305), H(.095, .183, .295), H(.142, .178, .246), H(.168, .142, .186)], [.033 * g, L(.033, .036) * g, L(.032, .035) * g, L(.031, .034) * g, .030 * g], L(.050, .038))
    F.ell(H(0, .205, .185), G(.132, .062, .100), .060); F.ell(H(.070, .215, .170), G(.075, .050, .090), .055)      # the forehead slopes from the brow into the skull
    F.chain([H(.176, .150, .175), H(.156, .078, .200), H(.112, .052, .262)], [.030 * g, .038 * g, .034 * g], .055); F.chain([H(.156, .072, .195), H(.172, .050, .110), H(.170, .03, .02)], [.040 * g, .046 * g, .055 * g], .06)       # cheek bone, running back to the ear
    F.ell(H(0, .168, .225), G(.150, .058, .085), .035); F.ell(H(.070, .125, .205), G(.085, .070, .055), .03); F.chain([H(.150, .185, .235), H(.160, .130, .215), H(.150, .085, .210)], [.028 * g, .030 * g, .030 * g], .03)      # bone behind the brow and round the outside of the socket: nothing shows through beside the eye
    # ---- muzzle: a long blunt dome that begins between the eyes, narrower than the brow
    F.ell(H(0, -.012, .225), G(.150, .096, .140), .045, pw=2.2); F.ell(H(.050, -.020, .310), G(.084, .062, .060), .035); F.cone(H(0, .110, .270), H(0, .020, .318), .040 * g, .056 * g, .05); F.ell(H(.128, -.040, .130), G(.040, .070, .075), .06)
    F.ell(H(.164, -.004, .205), G(.010, .030, .040), .050, 's', dir=(.55, 0, 1))                                          # hollow under the cheek bone
    # nose: a flat broad heart that lies on the muzzle; thick rims round slanting nostrils
    F.cone(H(0, .130, .300), H(0, .080, .340), .020 * g, .028 * g, .03); F.ell(H(0, .058, .352), G(.036, .030, .026), .022); F.ell(H(.047, .044, .344), G(.052, .036, .032), .018)
    op = min(1, max(0, (gape - 12) / 45)); F.chain([H(0, -.066 + .033 * op, .364), H(.062, -.064 + .047 * op, .342), H(.108, -.062 + .012 * op, .284), H(.132, -.072 - .030 * op, .205)], [.024 * g, .025 * g, .027 * g, .028 * g], .035)      # the thin edge of the upper lip follows the row of teeth
    # eyes: small, deep in their sockets, the upper edge slanting down to the nose
    ep, er = EYE(a); e = H(*ep); er *= g; F.ell(e + V(.004, .0, .034) * g, G(L(.040, .035), L(.030, .024), .036), .016, 's', dir=(.28, -.05, 1), up=(-.25, 1, 0)); F.ell(e, (er * 1.32,) * 3, .010); F.ell(e + V(.08 * er, -.04 * er, er * .95), (er * 1.05, er * L(.52, .50), er * .72), .004, 's', dir=(.22, 0, 1), up=(-.36, 1, 0))
    U = lambda *p: [(hd[0] + x * (1 + .27 * float(ss(.12, .06, y))) * g, hd[1] + y * g) for x, y in p]
    # nostrils: wide commas that open forward and down, rims round them, the groove between
    for w, q, sg in ((.0115, .012, 'u'),): F.groove(U((.010, .060), (.026, .072), (.054, .070), (.076, .048), (.072, .022)), w * g, q, .15, 5, sg)
    F.ell(H(.040, .048, .384), G(.0215, .0185, .040), .010, 's', dir=(.22, -.10, 1))      # two large round holes that look forward
    F.groove(U((.013, .050), (.030, .044), (.048, .038), (.056, .048)), .0195 * g, .006, -.15); F.groove(U((.016, .046), (.034, .040), (.050, .040)), .0165 * g, .005, -1.0); F.groove(U((0, .078), (0, .040), (0, -.010)), .0065 * g, .010, .2)
    F.groove(U((.086, .040), (.084, .010), (.058, -.004), (.030, -.004)), .0062 * g, .010)                                  # where the wing sits on the lip
    for k in range(4): F.groove(U((.094 + .008 * k, .062 - .008 * k), (.104 + .009 * k, .022 - .012 * k), (.096 + .012 * k, -.026 - .006 * k)), .0088 * g, .009, .30)      # snarl folds beside the nose
    for k in range(3): F.groove(U((0, .092 + .017 * k), (.022, .088 + .021 * k), (.040 + .004 * k, .098 + .020 * k)), .0050 * g, .008, .25)      # folds across the root of the nose
    for x0, y1 in ((.008, .214), (.026, .222), (.048, .226)): F.groove(U((x0, .146), (x0 + .003, .178), (x0 + .012, y1)), .0080 * g, .010, .30)      # the frown
    for k in range(3): F.groove(U((.012, .232 + .018 * k), (.060, .250 + .017 * k), (.112, .242 + .014 * k)), .0055 * g, .010, .25)
    for k in range(3): F.groove(U((.050, .092 - .012 * k), (.090, .074 - .013 * k), (.132, .092 - .012 * k)), .0062 * g, .007, .30)      # bags under the eye
    for k in range(5): F.groove(U((.014 + .020 * k, -.012 - .004 * k), (.017 + .023 * k, -.032 - .004 * k), (.018 + .024 * k, -.052 - .003 * k)), .0034 * g, .007, .25)      # the upper lip drawn up
    F.groove(U((.100, .052), (.126, .004), (.136, -.060)), .0125 * g, .016, .30); F.groove(U((.120, .052), (.146, .004), (.152, -.050)), .0080 * g, .014, .25)              # the fold from the nose to the corner of the mouth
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
    # ears: a cupped shell; large on the young one
    q = L(1.08, .82); ec = H(L(.158, .150), L(.085, .095), -.035); dr = unit((-L(1.0, .80), .0, 1)); out = V(-dr[2], 0, dr[0]) * -1; F.ell(ec + (V(L(.050, .066), .020, -.012)) * q * g, G(.022 * q + .007, .098 * q, .078 * q), .014, dir=dr); F.ell(ec + (V(L(.050, .066), .018, -.012) + V(.42, 0, .62) * .036) * q * g, G(.024 * q + .004, .076 * q, .056 * q), .010, 's', dir=dr); F.ell(ec + V(.012, -.01, .0) * q * g, G(.034, .045 * q + .015, .034), .02)      # turned to the front, standing off the head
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
    J = joints(a); hd, jp, g = J['head'], J['jaw'], HEAD(a); L = lambda x, y: float(x + (y - x) * a); op = min(1, max(0, (gape - 12) / 45)); H = lambda x, y, z: hd + short(x, y, z) * g; Q = lambda x, y, z: rot_x(H(x, y, z), jp, gape - 12.0); out = []
    #         x     z     width  length sharp   along the arch from the middle to the back
    U = [(.015, .330, .027, .036, 0), (.045, .324, .023, .030, 0), (.084, .327, .050, L(.106, .120), 1), (.099, .272, .036, .040, 0), (.106, .232, .040, .036, 0), (.110, .188, .042, .028, 0)]
    D = [(.014, .314, .023, .028, 0), (.039, .307, .021, .026, 0), (.070, .300, .050, L(.102, .120), 1), (.093, .262, .036, .038, 0), (.101, .222, .038, .028, 0), (.106, .178, .042, .026, 0)]
    rt = np.random.default_rng(41); odd = lambda w, l, k: (w * (1 if k else .78 + .40 * rt.random()), l * (.90 + .2 * rt.random() if k else .55 + .75 * rt.random()))
    for s, S in ((1, 'L'), (-1, 'R')):
        for i, (x, z, w, l, k) in enumerate(U): w, l = odd(w, l, k); x, z = x + (.006 * rt.random() - .003) * (not k), z + (.012 * rt.random() - .006) * (not k); v, f = tooth(H(s * x, -.058 + .020 * (i < 3) * op, z), V(s * .12 if k else .26 * rt.random() - .13, -1, .24 if k else .22 * rt.random() - .08), l * g, w * g, (.034 if k else .024 + .008 * (i > 2)) * g, -.16 if k else 0, (s * x * 3, 0, .3), k); out.append(('canine_' + S if k else 'tooth_upper_%s%d' % (S, i), 'head', v, f))
        for i, (x, z, w, l, k) in enumerate(D):
            w, l = odd(w, l, k); b = H(s * x, -.112, z); v, f = tooth(b, V(s * .14 if k else .30 * rt.random() - .15, 1, .12 if k else .24 * rt.random() - .10), l * g, w * g, (.032 if k else .023 + .008 * (i > 2)) * g, -.14 if k else 0, (s * x * 3, 0, .3), k); v = np.stack([rot_x(p, jp, gape - 12.0) for p in v]); out.append(('tooth_lower_%s%d' % (S, i), 'jaw', v, f))
    # gums and tongue as their own small sculpts
    F = Field((0, hd[1] - .45, hd[2]), (.22, hd[1] + .05, hd[2] + .5), .006, far=.2); A = [H(x, -.046 + (.020 * op if x < .09 else 0), z - .004) for x, z, *_ in U]; F.chain([H(0, -.046 + .020 * op, .338)] + A + [H(.112, -.056, .14)], [.0235 * g] * 8, .012); v, f = F.mesh(); out.append(('gum_upper', 'head', v, f))
    F = Field((0, hd[1] - .55, hd[2] - .05), (.22, hd[1] + .05, hd[2] + .5), .006, far=.2); A = [Q(x, -.118, z - .006) for x, z, *_ in D]; F.chain([Q(0, -.118, .332)] + A + [Q(.108, -.112, .13)], [.0235 * g] * 8, .012); v, f = F.mesh(); out.append(('gum_lower', 'jaw', v, f))
    F = Field((0, hd[1] - .55, hd[2] - .05), (.22, hd[1] + .05, hd[2] + .5), .006, far=.2)
    for i in range(6): t = i / 5; F.ell(Q(0, -.108 + .030 * np.sin(t * 2.6) , .085 + .200 * t), (.066 * g * (1 - .30 * t * t), .020 * g, .046 * g), .025)
    F.cone(Q(0, -.055, .12), Q(0, -.080, .285), .004, .005, .02, 's'); v, f = F.mesh(); out.append(('tongue', 'jaw', v, f)); return out

def euler(s):
    """Euler number of a set of voxels (cubes that touch count as joined): 1 for a lump, one less for each tunnel through it"""
    s = np.pad(s, 1); n = 0
    for k in range(8):
        ax = [i for i in range(3) if k >> i & 1]; t = s.copy()
        for i in ax: t = t | np.roll(t, 1, i)
        n += (-1) ** (3 - len(ax)) * int(t.sum())
    return n
def seal(F, rmax=9):
    """closes tunnels: gaps between muscles through which one could see the sky. Smallest closing first, and only pockets whose filling removes a tunnel, so that grooves and folds stay as they are"""
    from scipy.ndimage import distance_transform_edt, label, find_objects, binary_fill_holes
    full = lambda x: np.concatenate([x[:0:-1], x]); m = F.d.shape[0] - 1; s = binary_fill_holes(full(F.d < 0)); n0 = euler(s)
    for r in (2, 4, 6, rmax):
        big = distance_transform_edt(~np.pad(s, r + 1)) <= r; cl = (distance_transform_edt(big) > r)[r + 1:-r - 1, r + 1:-r - 1, r + 1:-r - 1]; L, n = label(cl & ~s, np.ones((3, 3, 3)))
        for i, b in enumerate(find_objects(L)):
            b = tuple(slice(max(0, q.start - 2), q.stop + 2) for q in b); q = L[b] == i + 1
            if q.sum() > 3 and euler(s[b] | q) > euler(s[b]): s[b] |= q
    s = binary_fill_holes(s | s[::-1]); new = s[m:] & (F.d >= 0); F.d = np.where(new, -.45 * F.h, F.d).astype(F.d.dtype); print('tunnels', 1 - n0, '->', 1 - euler(s), 'voxels', int(new.sum()), flush=True)
def whole(a, gape=12.0, h=.0075):
    """body, neck, head and tail as one skin: (joints, field)"""
    J, F = body(a, h); head(a, gape, F=F)
    seal(F)
    if '_tail' in J:
        from scipy.interpolate import CubicSpline
        K = np.array(J['_tail']); n = 24; C = CubicSpline(np.arange(len(K)), K)(np.linspace(0, len(K) - 1, n)); full = Field((-.55, F.lo[1], F.lo[2]), (.75, 1.25, F.lo[2] + F.h * 130), h, mirror=False); o = np.round((full.lo - F.lo) / h).astype(int); F.tail = (C, np.linspace(.056, .030, n))
    return J, F
