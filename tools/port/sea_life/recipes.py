"""What to do with each source: size in metres, which way it lies in its file, triangles of the three levels, colours of the living animal, how it swims. Steps of `look`: sealib.alive."""
import numpy as np
R = {}
FISH = (5200, 1500, 320); BIG = (11000, 3200, 700)


def side(**k): return lambda S, o, L: S.rig_swim(o, L, 'side', **k)
def updown(**k): return lambda S, o, L: S.rig_swim(o, L, 'updown', **k)
def wings(half, **k): return lambda S, o, L: S.rig_wings(o, L, half * L, **k)


# ---- sharks
SH = dict(tex=2048, lod=BIG, rough=.46)
R['hammerhead'] = dict(SH, L=3.4, straight=3, look=[('unred', .9), ('sat', .7), ('back', .36, .38, .37, .75, -.1, .7), ('belly', .86, .87, .85, .7, .1, .7), ('gain', 1.05)], rig=side(amp=.085, wave=1.0, seconds=1.7, jaw=dict(s=0.0856, z=-0.04, s1=0.064, z1=-0.0438, open=24)))
R['reef_shark'] = dict(SH, L=1.8, straight=3, look=[('unred', 1), ('sat', .75), ('back', .42, .43, .42, .7, -.1, .7), ('belly', .88, .88, .86, .75, .1, .7), ('gain', 1.05)], rig=side(amp=.09, wave=1.05, seconds=1.25, jaw=dict(s=0.113, z=-0.0351, s1=0.084, z1=-0.0293, open=24)))
R['swell_shark'] = dict(SH, L=1., tex=1024, lod=(8000, 2400, 500), straight=3, look=[('unred', .35), ('contrast', 1.1)], rough=.5, rig=side(amp=.1, wave=1.25, seconds=1.6))
R['angel_shark'] = dict(SH, L=1.5, tex=1024, lod=(8000, 2400, 500), straight=2, look=[('unred', .5), ('tint', .55, .47, .36, .35)], rough=.55, rig=side(amp=.08, wave=1.0, seconds=1.8, root=.5))
R['great_white'] = dict(SH, L=4.8, nose='-Y', straight=2, parts=0, look=[('gain', 1.0)], rig=side(amp=.085, wave=.95, seconds=1.9, jaw=dict(s=0.136, z=-0.0965, s1=0.089, z1=-0.1027, open=30)))
R['tiger_shark'] = dict(SH, L=4.2, nose='-Y', straight=2, parts=0, look=[('gain', .8), ('contrast', 1.15)], rig=side(amp=.09, wave=1.0, seconds=2.0, jaw=dict(s=0.0973, z=-0.0355, s1=0.053, z1=-0.0312, open=28)))
R['megalodon'] = dict(SH, sub=1, L=16., nose='+Z', up='+Y', straight=2, parts=0, look=[], rig=side(amp=.08, wave=.9, seconds=3.6, jaw=dict(s=0.122, z=-0.0505, s1=0.075, z1=-0.0511, open=32)))

# ---- whales: the fluke beats up and down, slowly
WH = dict(tex=2048, lod=BIG, rough=.4, parts=0)
R['blue_whale'] = dict(WH, sub=1, L=25., nose='-Y', look=[('sat', .8), ('gain', 1.25)], rig=updown(amp=.075, wave=.62, seconds=6., root=.4, head=.3, wings=dict(x=.105, s=.27, z=-.035, tip=(.22, .46, -.1), s0=.2, s1=.56, flap=9)))
R['humpback'] = dict(WH, sub=1, L=14., src='humpback_b', nose='-X', look=[('gain', .42, .43, .45), ('contrast', 1.25)], rig=updown(amp=.08, wave=.65, seconds=4.6, root=.4, head=.3, wings=dict(x=.09, s=.3, z=-.04, tip=(.28, .45, -.12), s0=.22, s1=.66, flap=13)))
R['orca'] = dict(WH, L=7., src='orca_b', nose='-Y', look=[], rig=updown(amp=.085, wave=.7, seconds=2.6, root=.42, head=.3, wings=dict(x=.09, s=.25, z=-.05, tip=(.25, .4, -.08), s0=.16, s1=.5, flap=8)))
R['dolphin'] = dict(WH, L=2.6, tex=1024, lod=(7000, 2200, 450), nose='-X', look=[('back', .33, .37, .42, .8, -.1, .7), ('belly', .84, .84, .82, .8, .1, .7)], rough=.32, rig=updown(amp=.1, wave=.75, seconds=1.1, root=.4, head=.35))
R['seal'] = dict(WH, L=1.7, tex=1024, lod=(7000, 2200, 450), nose='-Y', straight_z=1, look=[('gain', .8)], rough=.6, rig=updown(amp=.07, wave=.9, seconds=1.4, root=.35, head=.3))
R['fin_whale'] = dict(WH, sub=1, L=20., src='humpback', nose='-Y', look=[('gain', 1.1)], rig=updown(amp=.075, wave=.62, seconds=5., root=.4, head=.3, wings=dict(x=.085, s=.27, z=-.03, tip=(.27, .4, -.03), s0=.2, s1=.5, flap=9)))

# ---- rays: the wings beat
RY = dict(tex=2048, lod=(9000, 2800, 600), rough=.45)
R['manta'] = dict(RY, sub=1, L=5.5, nose='+Y', parts=0, look=[], rig=wings(.42, amp=30, seconds=3.4, root=.62))
R['eagle_ray'] = dict(RY, L=1.9, look=[('unred', .4), ('gain', 1.2)], rig=wings(.28, amp=32, seconds=1.9, root=.5))
R['stingray'] = dict(RY, shape=lambda v, L: np.stack([v[:, 0], v[:, 1], v[:, 2] - .85 * v[:, 0] ** 2 / L], 1), L=1.5, tex=1024, look=[], rig=wings(.32, amp=16, wave=.3, seconds=1.8, root=.5, lag=.14))

# ---- squid, cuttlefish, octopus
SQ = dict(nose='+X', tex=1024, lod=(9000, 2800, 600), rough=.32)
def arms(**k): return lambda S, o, L: S.rig_arms(o, L, **k)
R['flying_squid'] = dict(SQ, L=.8, look=[('gain', 1.05)], rig=arms(body=.6, head=.7, fins=dict(x=.06, s0=0, s1=.2)))
R['reef_squid'] = dict(SQ, L=.6, look=[], rig=arms(body=.6, head=.72, fins=dict(x=.07, s0=0, s1=.5, amp=.3)))
R['cuttlefish'] = dict(SQ, remesh=.004, L=.45, look=[], rough=.5, rig=arms(body=.62, head=.74, spread=.12, fins=dict(x=.13, s0=0, s1=.55, amp=.3), seconds=2.8))
R['octopus'] = dict(SQ, L=1.6, look=[('sat', .95)], rough=.45, rig=arms(body=.27, head=.36, spread=.3, wave=.3, seconds=2.6))

# ---- giant squid: body, head and arms of a real flying squid, the arms drawn out, two long tentacles with clubs added (in life they reach twice the length of all the rest)
def _gs_drop(v):          # the scan's own tentacles are folded back along the body: away with them
    s = .5 - v[:, 1]; return (np.abs(v[:, 0]) > .062 + .03 * (s > .66)) & (s > .44) & (s < .93)
def _gs_shape(v, L):
    s = .5 - v[:, 1] / L; k = np.where(s < .7, s * .46, .322 + (s - .7) * .95); w = np.where(s < .7, .62, .62 * (1 - .35 * (s - .7) / .3)); return np.stack([v[:, 0] * w, (.5 - k) * L, v[:, 2] * w * 1.1], 1)
def _gs_add(S, L):
    out = []
    for x in (-1, 1):
        t = np.linspace(0, 1, 90); club = np.clip((t - .84) / .16, 0, 1); p = np.stack([x * L * (.012 + .028 * np.sin(t * 2.6) ** 2 + .010 * np.sin(t * 9 + x)), L * (.5 - .335 - .665 * t), L * (.012 * np.sin(t * 7 + 1.2 * x) - .004)], 1); r = L * (.0042 - .0014 * t + .0085 * np.sin(np.pi * club) ** .7 * (1 - .35 * club)); r[-1] = L * .0004
        c = np.array([.26, .05, .035])[None] * (1 - club[:, None]) + np.array([.62, .30, .24])[None] * club[:, None]; out.append(S.tube('tentacle', p, r, c, 12, 1 - .45 * club))
    return out
def _gs_paint(c, pos, d, L, S):
    n = S.noise(pos / L * 60, 5)[..., None]; m = S.noise(pos / L * 260, 9, 3)[..., None]; l = (c * (.3, .6, .1)).sum(-1, keepdims=True); l = l / (np.median(l) + 1e-4); red = np.array([.21, .024, .018]); pale = np.array([.40, .15, .11]); k = np.clip(.75 + .5 * (n - .5) * 2 - .25 * S.ss(.2, .9, -d[..., 2:3]), 0, 1); return (pale * (1 - k) + red * k) * np.clip(l, .25, 2.2) ** .75 * (1 - .28 * (m - .5) * 2)
R['giant_squid'] = dict(SQ, src='flying_squid', L=12., tex=2048, lod=(14000, 4200, 900), ext=.004, drop=_gs_drop, shape=_gs_shape, add=_gs_add, paint=_gs_paint, rough=.3, rig=arms(body=.276, head=.33, n=9, spread=.12, wave=.2, seconds=4.6, split=.004, fins=dict(x=.03, s0=0, s1=.095)))
R['giant_octopus'] = dict(SQ, src='octopus', L=9., tex=2048, lod=(12000, 3600, 800), look=[('sat', 1.15), ('gain', .62, .45, .42), ('contrast', 1.25)], rough=.4, rig=arms(body=.27, head=.36, spread=.34, wave=.32, seconds=5.))

# ---- turtles
def paddle(**k): return lambda S, o, L: S.rig_paddle(o, L, **k)
R['hawksbill'] = dict(L=.95, nose='-Y', parts=0, tex=2048, lod=(9000, 2800, 600), rough=.45, look=[], rig=paddle(front=dict(a=(.16, .22, -.05), b=(.31, .25, -.07), c=(.48, .44, -.07), r=(.06, .09)), hind=dict(a=(.12, .86, -.04), c=(.2, 1., -.05), r=(.04, .07)), headx=.1))
R['sea_turtle'] = dict(L=1.2, nose='-Y', parts=0, tex=2048, lod=(9000, 2800, 600), rough=.5, look=[], rig=paddle(front=dict(a=(.2, .25, -.05), b=(.33, .28, -.06), c=(.37, .45, -.07), r=(.045, .065)), hind=dict(a=(.12, .88, -.05), c=(.2, 1., -.06), r=(.035, .06)), headx=.1))

# ---- fish. Scans of fresh fish; `look` brings back what fades after death
FT = dict(tex=1024, lod=(4200, 1200, 260), rough=.33, straight=3)
def fish(n, L, seconds=.7, amp=.09, wave=1.0, look=(), bones=5, **k): R[n] = {**FT, 'L': L, 'look': list(look), 'rig': side(amp=amp, wave=wave, seconds=seconds, n=bones), **k}
fish('bluefin_tuna', 2.4, .8, .06, .9, fins=(.24, .27, .30, .6), tex=2048, lod=(7000, 2000, 400), rough=.27, look=[('gain', 1.15), ('back', .10, .15, .24, .6, .2, .9)])
fish('yellowfin_tuna', 1.8, .75, .06, .9, tex=2048, lod=(7000, 2000, 400), rough=.27, look=[('gain', 1.15), ('sat', 1.3), ('back', .10, .16, .26, .5, .2, .9)])
fish('barracuda', 1.2, .8, .06, 1.1, rough=.27, fins=(.5, .5, .42, .8), look=[('gain', 1.2), ('sat', .7)])
fish('trevally', .8, .6, .07, fins=(.42, .42, .36, .5), look=[('gain', 1.2), ('sat', .8)], rough=.28)
fish('yellowtail', 1.1, .7, .07, fins=(.55, .5, .16, .5), look=[('gain', 1.15), ('sat', 1.2)], rough=.28)
fish('mackerel', .4, .45, .08, fins=(.42, .44, .40, .7), look=[('gain', 1.15), ('sat', 1.3)], rough=.26)
fish('sardine', .22, .4, .09, fins=(.55, .56, .50, .85), look=[('gain', 1.25), ('sat', 1.2)], rough=.25, lod=(2600, 700, 160))
fish('parrotfish', .6, .8, fins=(.10, .42, .50, .6), look=[('sat', 1.35), ('gain', 1.25)])
fish('blacktip_grouper', .4, .9, fins=(.62, .16, .07, .6), look=[('sat', 1.15), ('gain', 1.15)])
fish('barred_grouper', .9, 1.1, .08, look=[('sat', 1.1), ('gain', 1.1)])
fish('snapper', .4, .7, look=[('sat', 1.25), ('gain', 1.2)])
fish('seabream', .6, .8, look=[('gain', 1.1)])
fish('goatfish', .35, .7, look=[('sat', 1.1), ('gain', 1.1)])
fish('wrasse', .25, .6, look=[('sat', 1.2), ('gain', 1.15)])
fish('boarfish', .5, .9, .07, look=[('sat', 1.2), ('gain', 1.15)])
fish('cardinalfish', .1, .5, look=[('sat', 1.3), ('gain', 1.4)], lod=(2600, 700, 160))
fish('filefish', .28, 1.0, .06, look=[('gain', 1.15)])
fish('puffer', .28, .9, .07, look=[('gain', 1.1)])
fish('lionfish', .35, 1.4, .05, look=[('sat', 1.2), ('gain', 1.15)], lod=(9000, 2600, 500), ext=.004)
fish('scorpionfish', .35, 1.4, .05, look=[('sat', 1.1)])
fish('needlefish', .9, .7, .06, 1.5, look=[('gain', 1.2)], bones=7, rough=.25)
fish('flyingfish', .35, .5, .07, look=[('gain', 1.2)])
fish('remora', .6, .7, .07, 1.2)
fish('moray', 1.3, 1.8, .1, 1.6, bones=10, lod=(6000, 1700, 360), look=[('sat', 1.1), ('gain', 1.1)], rough=.38)
fish('cutlassfish', 1.5, 1.6, .06, 1.8, bones=10, rough=.22, look=[('gain', 1.2), ('sat', .6)])
fish('grenadier', .7, 1.8, .07, 1.3, bones=8)
fish('goosefish', 1.1, 2.2, .05, tex=1024, lod=(6000, 1700, 360), rough=.5)
fish('coffinfish', .3, 1.6, .05, look=[('gain', 1.1)])
fish('dory', .14, .8, look=[('gain', 1.15)], lod=(2600, 700, 160))

# ---- plants
import plants as P
R['kelp'] = dict(L=14., src=None, make=lambda S, n, L: P.kelp(S, n, L))
R['kelp_young'] = dict(L=5., src=None, make=lambda S, n, L: P.kelp(S, n, L, stipes=4, step=.17, seed=8, tex=512, blade=.8))
R['sea_grass'] = dict(L=.9, src=None, make=lambda S, n, L: P.grass(S, n, L))

# ---- jellies: clear bells, so the picture keeps its alpha. nose +Y = top of the bell = the way they swim
JL = dict(tex=1024, lod=(8000, 2400, 500), rough=.12, alpha='blend', double=True, parts=0, ext=.004)
def bell(**k): return lambda S, o, L: S.rig_bell(o, L, **k)
JZ = dict(JL, nose='+Z', up='+Y')
al = lambda k, b: (lambda a, pos, d, L, S: np.clip(a * k + b * (a > .004), 0, 1))
R['moon_jelly'] = dict(JZ, L=.45, skip=('Object_4',), look=[('gain', .8, 1.05, 1.25)], fade=al(.9, .10), rig=bell(rim=.32, squeeze=.2, wave=.1, seconds=2.6))
R['crown_jelly'] = dict(JZ, L=.5, look=[('tint', .80, .13, .10, .8), ('gain', 1.2)], fade=al(.85, .25), glow=.12, rig=bell(rim=.72, bell0=.28, squeeze=.2, n=4, wave=.12, seconds=2.4))
R['spotted_jelly'] = dict(JZ, L=.7, lod=(8000, 4000, 2000), look=[('tint', .55, .60, .72, .5), ('gain', 1.7)], fade=al(.8, .15), rig=bell(rim=.3, squeeze=.2, wave=.09, seconds=2.2))
R['box_jelly'] = dict(JZ, L=1.4, look=[('gain', .55, .75, .9)], fade=al(.42, .03), rig=bell(rim=.4, squeeze=.16, wave=.12, seconds=1.6))
R['cauliflower_jelly'] = dict(JZ, src='lion_jelly', L=1.0, lod=(12000, 4600, 1300), few=(.35, .08), look=[('sat', .85)], keep=(.95, .03), rig=bell(rim=.28, squeeze=.17, wave=.09, seconds=2.4))
R['comb_jelly'] = dict(JZ, L=.4, look=[('gain', 2.2, 2.8, 3.2)], keep=(1., 0.), glow=.35, rig=bell(rim=.4, squeeze=.04, wave=.1, seconds=3.4))
R['siphonophore'] = dict(JZ, L=2.4, lod=(12000, 3200, 640), look=[('tint', .95, .42, .16, .8), ('gain', 2.2)], fade=al(.8, .15), glow=.12, rig=side(amp=.05, wave=1.3, seconds=5., n=9, root=.1, head=.6))

# ---- the big ones: opponents (js/leviathan.js). In life smaller; here they are the size the game gives them
def _bull(v, L): return np.stack([v[:, 0] * 1.32, v[:, 1], v[:, 2] * 1.22], 1)
R['bull_shark'] = dict(SH, src='reef_shark', L=3.2, straight=3, shape=_bull, look=[('unred', 1), ('sat', .6), ('back', .36, .36, .35, .75, -.1, .7), ('belly', .84, .84, .81, .75, .1, .7)], rig=side(amp=.08, wave=1., seconds=1.6, jaw=dict(s=0.113, z=-0.0428, s1=0.084, z1=-0.0357, open=26)))
R['nightgape'] = dict(L=14., src='anglerfish', nose='-X', tex=2048, lod=(12000, 3400, 700), parts=0, rough=.38, look=[('gain', 1.6)], rig=side(amp=.05, wave=.8, seconds=3.2, root=.5, n=4))

# ---- reef fish made by hand by their authors
def _copper(c, pos, d, L, S):          # the author's fish is violet; the living copperband butterflyfish is silver white with orange bands
    k = np.clip((c[..., 2:3] - c[..., :1] * .9) * 5, 0, 1); l = (c * (.3, .6, .1)).sum(-1, keepdims=True); return c * (1 - k) * (1.25, .95, .6) + np.array([.86, .88, .84]) * np.clip(l * 2.6 + .18, 0, 1.1) * k
RF = dict(sub=1, parts=0, straight=0)
fish('clownfish', .11, .5, .1, nose='-Y', look=[('gain', 1.1)], **RF)
fish('blue_tang', .24, .7, .08, nose='-Y', look=[('gain', .8, 1.6, 1.9)], **RF)
fish('butterflyfish', .18, .6, .07, nose='+X', paint=_copper, **RF)
fish('angelfish', .36, .9, .07, nose='-X', look=[('gain', 1.3)], **RF)
fish('anglerfish', .22, 1.6, .05, src='anglerfish_b', nose='-X', tex=2048, lod=(8000, 2400, 500), parts=0, straight=0, look=[('gain', .9)], bones=4)

# ---- corals and sponges. Scans of living reefs keep their colours; scans of bare skeletons get the skin of the living colony: `deep` in the hollows and low down, `tip` where it grows
def living(deep, tip, k0=.45, k1=1., rough=.35, mott=.25):
    def f(c, pos, d, L, S):
        l = (c * (.3, .6, .1)).sum(-1, keepdims=True); m = np.median(l[l > 1e-3]) if (l > 1e-3).any() else .3; r = np.linalg.norm((pos - [0, 0, 0]) / L * [1, 1, 1.15], axis=-1, keepdims=True); q = np.quantile(r[l[..., 0] > 1e-3], .97) if (l > 1e-3).any() else 1.
        n = S.noise(pos / L * 9, 4)[..., None]; n2 = S.noise(pos / L * 60, 8, 3)[..., None]; k = np.clip(S.ss(k0, k1, r / q + .25 * (n - .5)), 0, 1); t = S.linear(np.array(deep, np.float32)) * (1 - k) + S.linear(np.array(tip, np.float32)) * k; return t * np.power(np.clip(l / m, .05, 3), 1.15) * (1 + mott * (n - .5) * 2 + .3 * (n2 - .5))
    return f
def ring(r, x=0., y=0., zlow=None):          # keeps what stands inside this circle (radius and centre in parts of L)
    def f(v):
        b = np.hypot(v[:, 0] - x, v[:, 1] - y) > r + .02 * np.sin(np.arctan2(v[:, 1], v[:, 0]) * 7) + .012 * np.sin(np.arctan2(v[:, 1], v[:, 0]) * 17); return b if zlow is None else b | (v[:, 2] < zlow)
    return f
CO = dict(nose='+Y', up='+Z', span=True, base=.05, parts=.02, tex=1024, lod=(4500, 1300, 280), rough=.62, ao=.55, ext=.012, spec=.35)
def coral(n, L, **k): R[n] = {**CO, 'L': L, **k}
coral('coral_elkhorn_reef', 2.4, tex=2048, lod=(8000, 2300, 480), look=[('sat', 1.15), ('gain', 1.15)])
coral('coral_brain_reef', 1.8, drop=ring(.36, -.01, .0), look=[('gain', 1.5), ('sat', 1.1)])
coral('coral_pavona', 1.3, drop=ring(.46), look=[('gain', 1.5), ('sat', 1.15)])
coral('sponge_barrel', 3.2, drop=ring(.24, -.005, .0), look=[('gain', 1.4), ('sat', 1.1)])
coral('coral_staghorn', 1.4, lod=(9000, 2600, 520), thicket=dict(n=11, spread=.3, tilt=42, seed=4), tex=2048, ao=.35, paint=living((.66, .48, .25), (1., .93, .76), .35, .9))
coral('coral_birch', 1.0, lod=(9000, 2600, 520), thicket=dict(n=8, spread=.2, tilt=38, seed=2, size=(.5, 1.)), ao=.35, paint=living((.56, .47, .70), (.92, .90, 1.), .4, .95))
coral('coral_bush', .6, drop=lambda v: v[:, 2] < -.205, look=[], paint=living((.66, .28, .30), (1., .72, .68), .55, 1.))
coral('coral_cladocora', .55, paint=living((.40, .34, .10), (.62, .72, .26), .5, 1.))
coral('coral_star', .7, rot=(35, 0, 0), base=.28, paint=living((.50, .24, .10), (.78, .44, .18), .3, 1.))
coral('sponge_tube', .8, rot=(0, 0, 0), look=[('gain', 1.3)], paint=living((.55, .42, .06), (.95, .80, .18), .3, .9))
R['sea_fan'] = dict(L=1.1, src=None, make=lambda S, n, L: P.sea_fan(S, n, L))
R['anemone'] = dict(L=.45, src=None, make=lambda S, n, L: P.anemone(S, n, L))

# ---- animals of the sea bed (scans); they stand or crawl, nothing in them moves
def bed(n, L, **k): R[n] = {**dict(nose='-X', up='+Z', base=.0, tex=1024, lod=(5000, 1400, 300), rough=.5, parts=.01), 'L': L, **k}
bed('sea_cucumber', .3, remesh=.005, look=[('gain', 1.1)], rough=.35); bed('bat_star', .16, remesh=.004, look=[('sat', 1.25), ('gain', 1.2)]); bed('sand_star', .2, remesh=.004, look=[('gain', 1.1)])
bed('spiny_lobster', .45, remesh=.0022, lod=(9000, 2600, 520), look=[('sat', 1.15), ('gain', 1.1)]); bed('snow_crab', .7, remesh=.0025, span=True, lod=(8000, 2400, 480), look=[('gain', 1.1)]); bed('giant_clam', .5, remesh=.004, look=[('sat', 1.2), ('gain', 1.15)]); bed('conch', .14, span=True, remesh=.005, look=[('gain', 1.1)])
coral('mushroom_coral', .4, src='coral_feather', flat=1, base=.3, look=[('gain', 1.35), ('sat', 1.15)])
# ---- the deep bed: a whale that sank (Davidson Seamount) and a boulder with corals and sponges (Sur Ridge), both filmed by divers without a crew
coral('whale_fall', 11., nose='+X', tex=2048, lod=(9000, 2600, 540), base=.0, ao=.4, look=[('gain', 1.4), ('sat', .9)])
coral('deep_coral_rock', 3., tex=2048, lod=(9000, 2600, 540), look=[('gain', 1.35), ('sat', 1.15)])

# ---- the old bull: modelled in sculpt.py
import sculpt as Q
R['sperm_whale'] = dict(WH, src=None, mold=Q.sperm_whale, L=16., lod=(13000, 3600, 760), ext=.004, holes=0, rough=.5, paint=Q.bull_skin, ao=.35, rig=updown(amp=.075, wave=.62, seconds=5., root=.42, head=.3, wings=dict(x=.052, s=.33, z=-.066, tip=(.115, .39, -.10), s0=.29, s1=.46, flap=10, soft=.01, zmax=-.074), jaw=dict(s=.25, z=-.058, s1=.06, z1=-.063, open=36)))
