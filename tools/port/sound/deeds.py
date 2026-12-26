"""Pack deeds: python3 -I tools/port/sound/deeds.py    needs numpy, ffmpeg.   -> godot/assets/sound/deeds.pak + .json
   The few single sounds from which core/Sound/Rhythm.cs puts together what a thing was told to do: one sung note, one ha, one sob, one syllable, one tick. Pitch and rhythm come from the size of the thing and the Beat of its deed; there is no recording for a word.
   Tuned ones lie on C4 (261.6 Hz). Voices are worked out here (a buzz through the shape of a mouth), nobody spoke them; the rest is cut from the CC0 masters of tools/snd_src/free."""
import os, sys, numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); from free import *
P = Pack('deeds'); rng = np.random.default_rng(509); C4 = 261.63; T = lambda d: np.arange(int(d * SR)) / SR; MOUTH = dict(a=(800, 1200, 2700), e=(480, 1900, 2600), i=(300, 2300, 3000), o=(480, 850, 2600), u=(330, 720, 2400))
def voice(d, f0, f1, v0, v1=None, breath=.05, vib=.012, att=.03, rel=.1):   # f0, f1: pitch at begin and end; v0, v1: the mouth
    t = T(d); u = t / d; f = f0 * (f1 / f0) ** u * (1 + vib * np.sin(2 * np.pi * 5.4 * t) * np.minimum(1, t / .2)); ph = np.cumsum(f) / SR; src_ = 2 * (ph % 1) - 1; src_ = band(src_, None, 5200) + breath * rng.standard_normal(len(t)); out = 0
    for (a, b, w, g) in zip(MOUTH[v0], MOUTH[v1 or v0], (90, 110, 170), (1, .6, .28)):   # each formant wanders from one vowel to the next
        n = 4; part = np.zeros(len(t))
        for k in range(n): c = a + (b - a) * (k + .5) / n; win = np.clip(1 - np.abs(u * n - (k + .5)), 0, 1); win[u < .5 / n] = k == 0; win[u > 1 - .5 / n] = k == n - 1; part += win * band(src_, c - w, c + w, 1)
        out = out + g * unit(part)
    return unit(out) * np.minimum(1, t / att) * np.minimum(1, (d - t) / rel)
hiss = lambda d, lo, hi, tc, att=.004: unit(band(noise(rng, d), lo, hi)) * decay(d, tc, att); J = lambda: rng.uniform(.95, 1.05)
for i, v in enumerate(('a', 'o', 'u')): P.add(f'deed.la:{i}', voice(.62, C4 * .985, C4, v, None, .03, .014, .04, .16))
P.add('deed.hum', voice(.7, C4, C4, 'u', None, .02, .01, .06, .2)); t = T(.55); P.add('deed.whistle', (np.sin(2 * np.pi * np.cumsum(4 * C4 * (1 + .008 * np.sin(2 * np.pi * 5 * t))) / SR) + .05 * band(noise(rng, .55), 900, 3000)[:len(t)]) * np.minimum(1, t / .03) * np.minimum(1, (.55 - t) / .1))
for i in range(4): P.add(f'deed.ha:{i}', mix([(0, .5, hiss(.07, 500, 4000, .03, .01)), (.035, 1, voice(.13, 300 * J(), 240, 'a', 'e' if i % 2 else 'a', .12, 0, .012, .06))]))
for i in range(3): P.add(f'deed.sob:{i}', mix([(0, .35, hiss(.25, 700, 5000, .1, .08)), (.2, 1, voice(.75, 430 * J(), 270, 'e', 'u', .1, .03, .06, .3))]))
for i, (a, b) in enumerate((('a', 'i'), ('o', 'a'), ('e', 'o'), ('u', 'a'), ('i', 'e'), ('a', 'u'), ('o', 'e'), ('e', 'a'))): P.add(f'deed.syl:{i}', mix([(0, .3 if i % 3 else .6, hiss(.03, 1500 if i % 2 else 300, 7000 if i % 2 else 1500, .012)), (.018, 1, voice(.17, 205 * J(), 185 * J(), a, b, .06, 0, .015, .05))]))
for i in range(2): P.add(f'deed.shout:{i}', voice(.9, 330 * J(), 390, 'a', 'e' if i else 'a', .12, .02, .05, .25))
for i in range(2):
    d = 1.15; u = np.linspace(0, 1, int(d * SR)); flut = np.maximum(0, np.sin(2 * np.pi * np.cumsum(31 * (1 + .12 * band(rng.standard_normal(len(u)), None, 6) / .01 * .002)) / SR)) ** 2; x = unit(np.resize(circle(rate(src('beast_slow_growl'), 1.15), .1), len(u))); P.add(f'deed.snore.in:{i}', unit(band(x + .8 * unit(band(noise(rng, d)[:len(u)], 250, 2200)), 90, 2600) * (.3 + flut)) * np.interp(u, [0, .15, .8, 1], [0, .7, 1, 0]))
    P.add(f'deed.snore.out:{i}', unit(band(noise(rng, 1.0), 260, 1900)) * np.interp(np.linspace(0, 1, SR), [0, .12, .5, 1], [0, 1, .5, 0]))
P.add('deed.tick:0', mix([(0, 1, hiss(.012, 1800, 9000, .0015, .0002)), (0, .7, ring(.06, 2300, [(1, 1, .010), (1.7, .6, .006)]))])); P.add('deed.tick:1', mix([(0, 1, hiss(.012, 1400, 8000, .0015, .0002)), (0, .7, ring(.06, 1850, [(1, 1, .012), (1.7, .6, .007)]))]))
P.add('deed.bell', ring(1.9, 4 * C4, [(1, 1, .6), (2.0, .5, .45), (2.76, .5, .3), (5.4, .25, .12)])); t = T(.28); P.add('deed.beep', band(np.sign(np.sin(2 * np.pi * 2 * C4 * t)) + .7 * np.sign(np.sin(2 * np.pi * 2.52 * C4 * t)), 300, 4200) * np.minimum(1, t / .008) * np.minimum(1, (.28 - t) / .03))
for m, parts, d in (('glass', [(1, 1, .5), (2.0, .3, .3), (4.2, .25, .1)], 1.2), ('wood', [(1, 1, .13), (3.93, .35, .04), (9.2, .12, .015)], .5), ('metal', [(1, 1, .8), (2, .4, .6), (3, .3, .4), (4.1, .2, .2)], 1.8), ('stone', [(1, 1, .07), (2.6, .5, .03)], .3), ('soft', [(1, 1, .28), (2, .5, .16), (3, .3, .1), (4, .15, .06)], .8)):
    P.add(f'deed.tone.{m}', mix([(0, 1, unit(ring(d, C4 * (2 if m in ('glass', 'metal') else 1), parts))), (0, .12, hiss(.02, 1500, 8000, .004, .0003))]))
w = band(src('pigeons_wings'), 220, 6000); e = env(w, 20); picks = []
for i in np.argsort(e)[::-1]:
    if all(abs(i - q) > .5 * SR for q in picks) and SR // 8 < i < len(w) - SR // 3: picks.append(int(i))
    if len(picks) == 4: break
for i, q in enumerate(picks): x = w[q - int(.05 * SR):q + int(.12 * SR)]; P.add(f'deed.flap:{i}', mix([(0, 1, unit(x * np.hanning(len(x)))), (0, .5, unit(band(noise(rng, .16), 90, 700)) * np.interp(np.linspace(0, 1, int(.16 * SR)), [0, .4, 1], [0, 1, 0]))]))
d = 2.0; t = T(d); P.add('deed.buzz', circle(unit(band(2 * ((205 * t + .3 * np.sin(2 * np.pi * 1.5 * t)) % 1) - 1, 150, 5000)) * (.8 + .2 * np.sin(2 * np.pi * 2 * t)), .1) * np.interp(np.linspace(0, 1, int(1.9 * SR)), [0, .06, .94, 1], [0, 1, 1, 0]))
P.add('deed.hiss', unit(band(noise(rng, 1.3), 2600, 11000)) * np.interp(np.linspace(0, 1, int(1.3 * SR)), [0, .1, .6, 1], [0, 1, .7, 0]))
for i in range(3): P.add(f'deed.clap:{i}', mix([(0, 1, hiss(.05, 700 * J(), 5200, .010, .0004)), (.006, .5, hiss(.05, 1000, 3500, .012, .0004))]))
for i in range(2): P.add(f'deed.creak:{i}', unit(rate(cut('door_creak', .2 + .8 * i, .9), 1.2)))
P.add('deed.kick', unit(thump(rng, .18, .15))); P.add('deed.hat', hiss(.07, 6000, 14000, .016, .0005)); P.add('deed.rim', ring(.07, 830, [(1, 1, .014), (2.1, .6, .008)])); P.add('deed.chew:0', unit(cut('bite_carrot', 1.0, .22))); P.add('deed.chew:1', unit(cut('bite_carrot', 3.0, .22))); P.add('deed.brush', unit(band(src('step_sand')[:int(.35 * SR)], 900, 8000)) * np.hanning(int(.35 * SR)))
P.save()
