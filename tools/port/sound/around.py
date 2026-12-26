"""Pack around: python3 -I tools/port/sound/around.py    needs numpy, ffmpeg.   -> godot/assets/sound/around.pak + .json
   What lies round a sound and gives it place and weight (game/Audio/SoundAround.cs):
   fall.body.<size>  a house comes down, real ones: timber, walls, beams; fall.grit: what patters down near by; fall.dust: the air it pushes away and the dust that settles; fall.far.<size>: the long roll that is left of it far away
   crack.<size>      pavement that breaks under a giant; panes: windows that tremble at its step
   flesh.<size>, iron.<size>   what a blow meets: hide and muscle, or plates
   surf.near, surf.far   two beaches; belly: inside of one that has swallowed you; under.blast.<size>, under.fall.<size>: blows that come through water
   Only CC0 and public domain masters of tools/snd_src/free (snd/LICENSES.md) and sounds worked out here."""
import os, sys, numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); from free import *
P = Pack('around'); rng = np.random.default_rng(1201); C = lambda n, a, l, r=1.0, d=99.0: unit(rate(cut(n, a, l), r))[:int(d * SR)]
hiss = lambda d, lo, hi, tc, att=.004: unit(band(noise(rng, d), lo, hi)) * decay(d, tc, att); shape = lambda x, pts: x * np.interp(np.linspace(0, 1, len(x)), *zip(*pts))
for t in range(4):
    # grit: single stones out of two recordings, thinning out
    a, b = (1, 6, 19, 27)[t], (0, 7, 13, 20)[t]; d = 4.2 + .5 * t
    P.add(f'fall.grit:{t}', shape(mix([(0, 1, band(C('fall_rocks', a, d + .5), 250)), (.15, .8, band(C('fall_dirt', b, d), 300)), (.4 + .5 * rng.random(), .35, C('glass_crunch', .4 * t, 1.6, 1.15)), (1.3 + rng.random(), .3, unit(rate(src('steel_drop'), rng.uniform(.8, 1.3)))[:int(.6 * SR)])]), [(0, .5), (.12, 1), (.5, .6), (1, 0)]))
for t in range(2):
    d = 4.6; n = int(d * SR); P.add(f'fall.dust:{t}', mix([(0, 1, unit(band(noise(rng, 1.3), 25, 150)) * np.interp(np.linspace(0, 1, int(1.3 * SR)), [0, .18, .5, 1], [0, 1, .4, 0])), (.1, .55, shape(unit(band(noise(rng, d), 350, 2600)), [(0, 0), (.1, 1), (.35, .45), (1, 0)])), (.7, .25, shape(unit(band(noise(rng, d - .6), 2500, 9000)), [(0, 0), (.25, 1), (1, 0)]))]))
    P.add(f'panes:{t}', shape(mix([(.02 * i + .015 * rng.random(), rng.uniform(.3, 1), ring(.12, rng.uniform(1700, 4200), [(1, 1, .02), (2.3, .5, .012)])) for i in range(26)] + [(0, .5, unit(band(C('glass_crunch', .7 + t, .5, 1.3), 900)))]), [(0, .4), (.15, 1), (1, 0)]))
    P.add(f'under.fall:{t}', shape(unit(band(C('fall_boulders', 20 + 14 * t, 5, .7), 22, 260)), [(0, .3), (.1, 1), (.6, .5), (1, 0)]))
HOUSE = [('fall_house_wood', 0, 5.0), ('fall_wall_1', 0, 4.4), ('fall_wall_2', .3, 3.6), ('fall_beams', 6, 6), ('fall_beams', 19.5, 6)]
for s, B in enumerate(BIG):
    k = geo(1.25, .42, B); d = lerp(1.6, 7.5, B)
    for t in range(2):
        n, a, l = HOUSE[(s + 2 * t) % 5]; m, e, g = HOUSE[(s + 2 * t + 1) % 5]
        # the body: a recording of a house, under it the mass of a large one; the larger the lower, longer, and with more of the mass
        P.add(f'fall.body.{s}:{t}', shape(mix([(0, 1, C(n, a, l, k * 1.1, d)), (.18 * d, .7, C(m, e, g, k * .9, .8 * d)), (.03 * d, lerp(.2, 1, B), C(f'fall_blow_{1 + (s + t) % 3}', 0, 5, geo(1.1, .5, B), d)), (0, .8, unit(thump(rng, min(1, .3 + B), .7)))]), [(0, 1), (.55, .8), (1, 0)]))
        f = lerp(2.6, 9.0, B); x = np.resize(C('fall_boulders' if t else 'fall_landslide', (3 * s + 4) if t else 2 * s, 9, geo(.95, .45, B)), int(f * SR)); P.add(f'fall.far.{s}:{t}', shape(unit(band(x, 24, geo(420, 120, B))), [(0, 0), (.12, 1), (.45, .7), (1, 0)]))
        q = (0, 2.4, 4.3, 6.5)[(s + t) % 4]; P.add(f'crack.{s}:{t}', mix([(0, 1, C('stone_on_stone', q, .9, geo(1.35, .5, B))), (.01, .7, unit(knocks(rng, B, 4 + int(9 * B), lerp(.12, .6, B)))), (.05, .5, C('fall_dirt', 1 + 4 * s + t, 1, geo(1.2, .55, B), lerp(.4, 1.4, B)))]))
        w = geo(1.45, .4, B); P.add(f'flesh.{s}:{t}', mix([(0, 1, unit(band(thump(rng, min(1, B * 1.1), .35), None, geo(900, 240, B)))), (.004, .8, unit(band(rate(cut('gulps_wet', (.9, 1.88, 3.7, 4.72)[(s + t) % 4], .4), w * .8), 120, geo(5000, 1700, B)))), (0, .6, hiss(lerp(.05, .2, B), geo(500, 160, B), geo(3800, 1300, B), geo(.012, .05, B), .0006)), (.02, .35, C('bone_crunch_wet', .6 * t, .4, w))]))
        P.add(f'iron.{s}:{t}', mix([(0, 1, C('machine_stomp', 0, 1.6, geo(1.6, .5, B))), (0, .8, ring(lerp(.4, 3.2, B), geo(420, 62, B) * (1 + .07 * t), [(1, 1, geo(.12, .8, B)), (1.51, .7, geo(.1, .6, B)), (2.66, .5, geo(.07, .35, B)), (4.2, .3, geo(.04, .2, B))])), (.01, .5, C('metal_groan_gate', .4 * t, 1.2, geo(1.4, .5, B), lerp(.4, 1.8, B)))]))
        P.add(f'under.blast.{s}:{t}', C('blast_under', (0, 6.6)[t], 3.2, geo(1.25, .5, B)))
def loop(x, cross): return circle(x, cross)
P.add('surf.near', loop(unit(src('surf_near')[:int(40 * SR)]), 3), 0); P.add('surf.far', loop(unit(band(src('surf_far'), 30, 2400)[:int(38 * SR)]), 3), 0)
# inside: a great slow heart, the walls, what drips and gurgles; nothing over 900 Hz but a little
d = 16.0; n = int(d * SR); beat = unit(rate(cut('heart_human', 0, .62), .42)); H = [(1.6 * i, 1, band(beat, 24, 260)) for i in range(10)]; G = [(1.0 + 2.9 * i + rng.random(), rng.uniform(.25, .6), unit(band(rate(cut('drain_gurgle', 1.5 * i, 2.0), .38), 50, 700))) for i in range(5)]; W = [(0, .5, shape(unit(band(np.resize(rate(circle(src('beast_slow_growl'), .1), .3), n), 28, 180)), [(0, 1), (.25, .5), (.5, 1), (.75, .5), (1, 1)]))]
P.add('belly', circle(np.concatenate([mix(H + G + W), np.zeros(n)])[:n], .6), 0)
P.save()
