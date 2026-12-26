"""Packs stuffs and calls: python3 -I tools/port/sound/stuff.py [stuffs,calls]    needs numpy, ffmpeg.   -> godot/assets/sound/<pack>.pak + .json
   stuffs  any thing at all, by what it is made of and how large it is, never by its name (core/Sound/Stuffed.cs):
           <matter>.<deed>.<small|middle|big>:<take>, matter: glass wood metal stone soft water paper plastic, deed: break fall hit made; roll: a loop
           small is a cup (15 cm), middle a chair (90 cm), big a car and more (5 m). made: rises for 0.4 s in its own stuff and ends with the thing standing.
   calls   voices of animals made from words: call.<family>:<take>. A family without a fitting recording has none and stays silent.
   Only the CC0 recordings of tools/snd_src/free (snd/LICENSES.md) and sounds worked out here."""
import os, sys, numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); from free import *
_mix = mix
def mix(parts): return _mix([(t, g, fade(x, 0.0005, min(0.08, len(x) / SR / 4))) for t, g, x in parts if len(x) > 8])
rng = np.random.default_rng(211); SIZES = (('small', 0.0), ('middle', 0.5), ('big', 1.0))
R = lambda n, r=1.0, d=9.0: unit(rate(src(n), r))[:int(d * SR)]; C = lambda n, a, l, r=1.0, d=9.0: unit(rate(cut(n, a, l), r))[:int(d * SR)]
hiss = lambda d, lo, hi, tc, att=0.004: unit(band(noise(rng, d), lo, hi)) * decay(d, tc, att); J = lambda a=0.93, b=1.08: rng.uniform(a, b)
def bounce(one, first, n, keep):   # a thing that jumps on the ground: each time sooner and fainter
    o, t, gap, g = [], 0.0, first, 1.0
    for _ in range(n): o.append((t, g, one())); t += gap; gap *= keep; g *= keep
    return o
# one blow on a thing of this stuff; s: size 0 to 1
def hit(m, s):
    j = J()
    if m == 'glass': f = geo(2700, 360, s) * j; return mix([(0, 1, ring(geo(0.5, 1.6, s), f, [(1, 1, geo(.16, .5, s)), (2.32, .7, geo(.1, .3, s)), (4.25, .4, geo(.06, .16, s)), (6.63, .25, .05)])), (0, .5, hiss(.03, 2500, 12000, .004, .0003))])
    if m == 'wood': f = geo(760, 95, s) * j; return mix([(0, 1, ring(geo(.18, .6, s), f, [(1, 1, geo(.035, .12, s)), (2.57, .6, geo(.022, .07, s)), (4.9, .3, geo(.012, .03, s))])), (0, .5, hiss(.03, 500, geo(6000, 2600, s), .006, .0003)), (0, .8 * s, unit(thump(rng, .3 * s, .8)))])
    if m == 'metal': f = geo(1500, 118, s) * j; return band(mix([(0, 1, ring(geo(.7, 2.6, s), f, [(1, .8, geo(.2, .9, s)), (2.76, 1, geo(.16, .6, s)), (5.4, .6, geo(.1, .35, s)), (8.93, .35, .1)])), (0, .7, C('anvil', (.05, 2.2, 5.55)[rng.integers(3)], .5, geo(1.5, .5, s) * j)), (0, .7 * s, unit(thump(rng, .5 * s, 1)))]), geo(700, 25, s))
    if m == 'stone': return mix([(0, 1, unit(thump(rng, lerp(.02, .75, s), .9))), (0, geo(1, .5, s), hiss(.06, geo(1400, 300, s), geo(7000, 2500, s), geo(.008, .03, s), .0005)), (.004, .5, R('step_concrete', geo(1.5, .6, s) * j, .4))])
    if m == 'soft': return mix([(0, 1, unit(band(noise(rng, .5), 35, geo(520, 150, s))) * decay(.5, geo(.028, .11, s), .004)), (0, .35, hiss(.2, 250, geo(1900, 900, s), geo(.03, .07, s), .006))])
    if m == 'water': return mix([(0, 1, unit(rate(cut('water_sloshes', .6 * rng.integers(4), 1.0), geo(1.7, .6, s) * j)) * 1), (0, .7, R('splash_bucket', geo(1.8, .7, s), geo(.35, 1.4, s)))])
    if m == 'paper': return mix([(0, 1, R('newspaper_open', geo(1.7, .8, s) * j, geo(.12, .3, s))), (0, .5, hiss(.12, 500, 5000, geo(.012, .035, s), .001))])
    f = geo(980, 150, s) * j; return mix([(0, 1, ring(geo(.12, .4, s), f, [(1, 1, geo(.02, .07, s)), (1.83, .8, geo(.016, .05, s)), (3.4, .4, .012)])), (0, .6, hiss(.03, 1200, 7000, .005, .0004))])   # plastic: hollow, soon gone
def fall(m, s):   # a piece meets the ground and jumps once or more
    n, first, keep = {'glass': (4, .13, .62), 'wood': (3, .2, .5), 'metal': (4, .2, .6), 'stone': (3, .16, .45), 'soft': (1, .2, .3), 'water': (1, .2, .3), 'paper': (1, .2, .3), 'plastic': (5, .15, .66)}[m]
    x = mix(bounce(lambda: hit(m, s), first * geo(.75, 2.0, s), n, keep)); o = [(0, 1, unit(x))]
    if m == 'metal': o.append((0, .55, R('steel_drop', geo(1.35, .55, s) * J(), geo(.5, 1.6, s))))
    if m == 'glass': o.append((.02, .3, C('glass_crunch', .5 * rng.integers(5), .5, geo(1.4, .8, s))))
    if m == 'stone': o.append((.02, .5, R('step_gravel_%d' % rng.integers(1, 3), geo(1.4, .55, s), geo(.3, 1.0, s))))
    if m == 'paper': o.append((0, .5, hiss(.35, 400, 3500, .09, .06)))
    if m == 'soft': o.append((geo(.03, .09, s), .35, unit(band(R('step_leaves', .8, .3), 120, 1200))))
    if s > .7 and m not in ('paper', 'soft', 'water'): o.append((0, .8, unit(thump(rng, .55, .7))))
    return mix(o)
def brk(m, s):   # it gives way: the crack, what comes loose, what falls after
    j = J(); d = geo(.45, 2.2, s)
    if m == 'glass': o = [(0, 1, C('glass_shatter' if rng.random() < .5 else 'glass_window_break', 0, 1.6, geo(1.45, .62, s) * j, d)), (.05, .5 * s, C('glass_crunch', .4, 2.4, .8, d))] + [(rng.uniform(.08, .8) * d, rng.uniform(.1, .3), hit(m, max(0, .35 * s + rng.uniform(-.1, .15)))) for _ in range(5 + int(9 * s))]
    elif m == 'wood':
        o = [(0, 1, R('wood_crack_%d' % rng.integers(1, 3), geo(1.7, .52, s) * j, d)), (geo(.03, .1, s), .7, R('wood_crack_2', geo(2.2, .8, s) * J(), .5)), (0, .6 * s, C('door_creak', .3, 1.2, .5))] + [(rng.uniform(.06, .75) * d, rng.uniform(.15, .45), hit(m, max(0, s - rng.uniform(.15, .4)))) for _ in range(3 + int(5 * s))]
    elif m == 'metal': o = [(0, 1, R('can_crush_%d' % rng.integers(1, 3), geo(1.2, .32, s) * j, d)), (0, .7, hit(m, s)), (.03, .5 * s, C('metal_groan_gate', .3, 1.8, .7, d)), (.35 * d, .4, R('steel_drop', geo(1.3, .6, s), .9))]
    elif m == 'stone': o = [(0, 1, unit(thump(rng, lerp(.1, .85, s), .95))), (0, .8, unit(knocks(rng, lerp(.05, .8, s), 5 + int(12 * s), .7 * d))), (.02, .7, unit(grains(rng, 'step_gravel_1', lerp(.1, .8, s), 2 + int(4 * s), geo(1.3, .5, s), .6 * d))), (0, .5, rumble(rng, d, geo(700, 170, s), .004))]
    elif m == 'soft': o = [(0, 1, hit(m, s)), (.01, .7, unit(band(R('step_leaves', geo(1.1, .5, s) * j, geo(.25, .8, s)), 90, geo(2600, 1100, s)))), (geo(.05, .16, s), .5, hit(m, s))]
    elif m == 'water': o = [(0, 1, R('splash_bucket', geo(1.7, .6, s) * j, d)), (.05, .5, C('water_sloshes', 1.2, 1.5, geo(1.4, .6, s), d))]
    elif m == 'paper':
        rip = band(noise(rng, .7 * d), geo(1500, 320, s), geo(11000, 4200, s)) ; rip = band(rip * (rng.random(len(rip)) < geo(.06, .02, s)), None, geo(12000, 4500, s)); o = [(0, 1, unit(rip) * np.interp(np.linspace(0, 1, len(rip)), [0, .1, .8, 1], [.3, 1, .8, 0])), (.02, .8, R('newspaper_open', geo(1.5, .7, s) * j, d)), (.3 * d, .4, C('press_paper', .2, .6, 1.1))]
    else: o = [(0, 1, R('can_crush_2', geo(1.6, .6, s) * j, .5 * d)), (0, .8, hit(m, s)), (0, .6, hiss(.05, 1500, 9000, .006, .0004)), (.3 * d, .5, hit(m, max(0, s - .2))), (.5 * d, .3, hit(m, max(0, s - .3)))]
    return mix(o)
def made(m, s):   # it comes together: pieces of its stuff, thicker and higher, and the last one sits at 0.4 s
    o, n = [], 11
    for i in range(n):
        u = i / n; t = .37 * u ** .75; x = rate(hit(m, min(1, s + .12)), lerp(.62, 1.35, u)); o.append((t, .22 + .5 * u * u, x[:int(lerp(.07, .16, s) * SR)]))
    air = unit(sweep(.4, [(0, geo(420, 110, s)), (.4, geo(1250, 330, s))], [1, .3, .12])) * np.linspace(0, 1, int(.4 * SR)) ** 1.5 if m not in ('paper', 'water', 'soft') else hiss(.4, 300, 2600, 9, .3)[:int(.4 * SR)]
    return mix(o + [(0, .22, air), (.4, 1, hit(m, s)[:int(geo(.25, .7, s) * SR)])])
def roll(m, s):   # turns of an uneven round thing over the ground, a loop
    turn = geo(.22, .95, s); d = turn * max(4, round(3.6 / turn)); n = int(d * SR); u = np.arange(n) / SR / turn; lo, hi = {'glass': (900, 7000), 'wood': (130, 1500), 'metal': (350, 6500), 'stone': (60, 900), 'soft': (50, 380), 'paper': (500, 5000), 'plastic': (400, 3500)}[m]
    k = geo(1, .4, s); bed = unit(np.resize(circle(band(noise(rng, d + .3), lo * k, hi * k), .3), n)) * (1 + .5 * np.sin(2 * np.pi * u) + .25 * np.sin(4 * np.pi * u + 1)); o = np.zeros(n + 4 * SR); per = 1 if m in ('soft',) else 3
    for q in range(int(round(d / turn)) * per):
        t = (q + .25 * rng.random()) * turn / per; x = hit(m, s); x = x[:int(.6 * SR)] * (1 if q % per == 0 else .5) * rng.uniform(.6, 1); a = int(t * SR); o[a:a + len(x)] += x
    y = o[:n].copy(); tail = o[n:n + min(n, 4 * SR)]; y[:len(tail)] += tail; return unit(unit(bed) * .8 + unit(y))
MATTER = ('glass', 'wood', 'metal', 'stone', 'soft', 'water', 'paper', 'plastic')
def stuffs():
    P = Pack('stuffs')
    for m in MATTER:
        for name, s in SIZES:
            for deed, f, n in (('break', brk, 3), ('fall', fall, 3), ('hit', hit, 3), ('made', made, 2)):
                for t in range(n): P.add(f'{m}.{deed}.{name}:{t}', f(m, s))
            if m != 'water': P.add(f'{m}.roll.{name}', roll(m, s), 0)
    P.save()
FAMILY = dict(horse=['call_horse_1', 'call_horse_2'], cow=['call_cow_1', 'call_cow_2', 'call_cow_3', 'call_cow_4'], pig=['call_pig_1', 'call_pig_2'], goat=['call_goat_1', 'call_goat_2', 'call_goat_3'], duck=['call_duck_1', 'call_duck_2'], goose=['call_goose_1'], owl=['call_owl_1', 'call_owl_2', 'call_owl_3'], frog=['call_frog_1'],
  cat=['call_cat_1', 'call_cat_2', 'call_cat_3'], hen=['call_hen_1', 'call_hen_2'], raven=['call_raven_1'], pigeon=['call_pigeon_1', 'call_pigeon_2'], mouse=['call_mouse_1', 'call_mouse_2'], parrot=['call_parrot_1', 'call_parrot_2'], dog=['call_dog_1', 'call_dog_2', 'call_dog_3'],
  lion=['beast_lion_lament_1', 'beast_lion_lament_3', 'beast_lion_fight_1'], monkey=['ape_howler_chorus'], wolf=['call_wolf_1'], donkey=['call_donkey_1'], camel=['call_camel_1', 'call_camel_2', 'call_camel_3'], chimpanzee=['call_chimp_1', 'call_chimp_2', 'call_chimp_3'], peacock=['call_peacock_1', 'call_peacock_2'], elephant=['call_elephant_1'], rabbit=['call_rabbit_1'], bear=['call_bear_1', 'call_bear_2', 'call_bear_3'], deer=['call_deer_1', 'call_deer_2'], fawn=['call_fawn_1', 'call_fawn_2', 'call_fawn_3'], fox=['call_fox_1', 'call_fox_2', 'call_fox_3'], crocodile=['call_crocodile_1', 'call_crocodile_2'], eagle=['call_eagle_1'], gull=['call_gull_1'], dolphin=['call_dolphin_1', 'call_dolphin_2'], whale=['call_whale_1', 'call_whale_2', 'call_whale_3', 'call_whale_4'], swan=['call_swan_1', 'call_swan_2'], rooster=['farm_rooster_1', 'farm_rooster_2'], dinosaur=['dragon_tube_1', 'dragon_tube_2'])
def calls():
    P = Pack('calls'); sh = src('farm_sheep')
    for f, l in FAMILY.items():
        for t, n in enumerate(l): P.add(f'call.{f}:{t}', src(n)[:int(6 * SR)])
    # built from near relatives, or from what is known of it; nothing of the animal itself was to be had
    for t, n in enumerate(FAMILY['horse']): x = src(n); P.add(f'call.zebra:{t}', mix([(.42 * i, 1 - .15 * i, unit(rate(x[int((.1 + .3 * i) * SR):int((.38 + .3 * i) * SR)], .84))) for i in range(4)]))   # short barks
    x = src('call_donkey_1'); P.add('call.penguin:0', unit(rate(x[int(1.5 * SR):int(4.6 * SR)], 1.45))); P.add('call.penguin:1', unit(rate(x[int(2.5 * SR):int(5.4 * SR)], 1.6)))   # the jackass penguin has its name from its bray
    for t in (0, 1): P.add(f'call.panda:{t}', rate(src('call_goat_%d' % (2 + t)), .86, .74))   # pandas bleat
    for t in (0, 1): P.add(f'call.gorilla:{t}', mix([(i * (.105 + .012 * t), .55 + .45 * np.sin(np.pi * (i + 1) / 12), unit(band(thump(rng, .34 + .05 * (i % 2), .12), 90, 700))) for i in range(11)]))   # it beats its chest
    for t in (0, 1): d = 1.5 + .5 * t; P.add(f'call.snake:{t}', unit(band(noise(rng, d), 2400, 9500)) * np.interp(np.linspace(0, 1, int(d * SR)), [0, .08, .3, .8, 1], [0, 1, .75, .6, 0]))   # a hiss is noise and nothing else
    for t, x in enumerate((sh[:int(1.0 * SR)], sh[int(1.4 * SR):int(2.9 * SR)], sh[int(3.25 * SR):])): P.add(f'call.sheep:{t}', band(x, 200))
    P.save()
if __name__ == '__main__':
    for n in (sys.argv[1] if len(sys.argv) > 1 else 'stuffs,calls').split(','): {'stuffs': stuffs, 'calls': calls}[n]()
