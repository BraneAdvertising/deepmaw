"""Pack hunted: python3 -I tools/port/sound/hunted.py    needs numpy, ffmpeg.   -> godot/assets/sound/hunted.pak + .json
   The tension of Survival with a player as the monster (game/Audio/SoundHunted.cs). All worked out here, no recordings.
   chase.sting:<t>   strings that jump in when one is seen after 20 s of peace or more, chase.swell:<t> softly when it was less;  chase.low a drone, chase.pulse short bows in eighths, chase.high a trembling cluster: loops of the same length and pulse, laid over each other as the tension grows
   prey.low, prey.drum   the same for the player who is the monster: low brass and a slow drum;  prey.scent:<t>   somebody comes into view"""
import os, sys, numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); from free import *
P = Pack('hunted'); rng = np.random.default_rng(3312); BEAT = 60 / 138; N = int(16 * BEAT * SR); T = lambda d: np.arange(int(d * SR)) / SR; hz = lambda m: 440 * 2 ** ((m - 69) / 12)
def bows(note, d, players=7, bright=3200, press=.12):
    """A desk of strings: saws a little apart, each with a hand of its own, the noise of the hair, the wood of the body."""
    t = T(d); y = np.zeros(len(t))
    for i in range(players):
        f = hz(note) * 2 ** (rng.normal(0, 7) / 1200) * (1 + .0035 * np.sin(2 * np.pi * rng.uniform(4.6, 6.4) * t + rng.uniform(0, 6)) + .0012 * np.interp(t, np.linspace(0, d, max(2, int(d * 9))), rng.normal(0, 1, max(2, int(d * 9))))); p = np.cumsum(f) / SR + rng.random(); y += sum(np.sin(2 * np.pi * k * p) / k for k in range(1, min(26, int(9000 / hz(note))) + 1)) / players
    h = press * band(noise(rng, d)[:len(t)], 1500, 7000) * (.6 + .4 * np.abs(y)); w = band(y, None, bright, 1); return w + .5 * band(w, 250, 520) + .35 * band(w, 900, 1500) + h
def hall(x, tail=1.6, wet=.33):
    n = int(tail * SR); imp = band(rng.standard_normal(n), 150, 3800) * np.exp(-np.arange(n) / (.3 * n)); m = len(x) + n; y = np.fft.irfft(np.fft.rfft(x, m) * np.fft.rfft(imp, m), m); y *= wet * np.sqrt((x ** 2).sum() / max(1e-9, (y ** 2).sum())); y[:len(x)] += x; return y
def wrap(x): y = x[:N].copy(); r = x[N:2 * N]; y[:len(r)] += r; return y   # what rings on past the end belongs to the beginning
def short(note, d=.13): t = T(d * 2.6); return bows(note, d * 2.6, 6, 2600, .3) * np.minimum(1, t / .006) * np.exp(-t / d)
slow = lambda d, a=.4: (lambda t: np.minimum(1, np.minimum(t, d - t) / a))(T(d))
# three stabs: a cluster that is torn upwards, low strings and a blow under it
for t, (ns, up) in enumerate([((74, 75, 80, 86), 1), ((71, 77, 78, 84), 1), ((69, 75, 76, 87), 2)]):
    d = 2.6; q = T(d); stab = sum(bows(n, d, 6, 5200, .35) for n in ns); trem = .72 + .28 * np.sign(np.sin(2 * np.pi * 13 * q)); e = np.minimum(1, q / .004) * (.35 + .65 * np.exp(-q / .35)) * np.interp(q, [0, 1.7, d], [1, .55, 0]); low = sum(bows(n, d, 5, 1500, .2) for n in (38, 39)) * np.exp(-q / .8)
    hit = unit(band(noise(rng, d), 28, 170)) * np.exp(-q / .28); P.add(f'chase.sting:{t}', hall(mix([(0, 1, unit(stab * e * (trem if t else 1))), (0, .8, unit(low)), (0, .8, hit)]), 1.8, .4))
# seen again soon after: no blow, only a breath of strings that swells and is gone
for t, ns in enumerate(((62, 63, 69), (60, 65, 66))): d = 1.7; q = T(d); P.add(f'chase.swell:{t}', hall(sum(bows(n, d, 6, 1900, .06) for n in ns) * np.interp(q, [0, .85, d], [0, 1, 0]) ** 1.6, 1.4, .4))
d = 16 * BEAT + .8; q = T(d)
low = (bows(26, d, 5, 420, .02) + .8 * bows(27, d, 4, 380, .02) * (.5 + .5 * np.sin(2 * np.pi * q / (8 * BEAT))) + .6 * np.sin(2 * np.pi * hz(26) * q)) * slow(d); P.add('chase.low', circle(np.pad(low, (0, 10))[:N + int(.6 * SR)], .5), 0)
# eighths, two against the bar now and then, a half tone that rubs
line = [38, 38, 39, 38, 38, 41, 39, 38] * 3 + [38, 38, 39, 38, 44, 43, 41, 39]; b = np.zeros(2 * N + SR)
for i, n in enumerate(line):
    x = unit(short(n) + .7 * short(n + 12)) * (1 if i % 4 == 0 else .66 + .12 * rng.random()); a = int((i * BEAT / 2 + rng.normal(0, .004) * (i > 0)) * SR); b[a:a + len(x)] += x
P.add('chase.pulse', wrap(hall(b[:N + SR // 2], 1.0, .22)), 0)
hi = sum(bows(n, d, 5, 6500, .3) for n in (81, 82, 87, 88)) * (.55 + .45 * np.abs(np.sin(2 * np.pi * 6.5 * q))) * slow(d) * (.75 + .25 * np.sin(2 * np.pi * q / (16 * BEAT))); P.add('chase.high', circle(np.pad(hi, (0, 10))[:N + int(.6 * SR)], .5), 0)
# the hunter: brass is a saw that opens as it swells
def brass(note, d): t = T(d); p = hz(note) * t; o = .35 + .65 * np.sin(np.pi * np.minimum(1, t / d)) ** 2; return sum(np.sin(2 * np.pi * k * p * (1 + .0006 * j) + j) * np.exp(-k * (1.3 - o) * .55) for k in range(1, 15) for j in (-1, 0, 1)) * o * np.minimum(1, t / .08) * np.minimum(1, (d - t) / .2)
b = np.zeros(2 * N + SR)
for i, n in enumerate([26, 26, 29, 27]): x = unit(brass(n, 4 * BEAT) + .5 * brass(n + 7, 4 * BEAT)); a = int(4 * i * BEAT * SR); b[a:a + len(x)] += x
P.add('prey.low', wrap(hall(b[:N + SR // 2], 1.6, .3)), 0); b = np.zeros(2 * N + SR)
for i in range(8):
    for off, g in ((0, 1), (.32 * BEAT, .55)): t = T(.9); x = g * unit(np.sin(2 * np.pi * (46 * t + 26 * .05 * (1 - np.exp(-t / .05)))) * np.exp(-t / .22) + .25 * band(noise(rng, .9), 120, 700) * np.exp(-t / .03)); a = int((2 * i * BEAT + off) * SR); b[a:a + len(x)] += x
P.add('prey.drum', wrap(hall(b[:N + SR // 2], 1.4, .3)), 0)
for t, n in enumerate((38, 41)): d = 1.8; P.add(f'prey.scent:{t}', hall(unit(brass(n, d) + .7 * brass(n + 6, d)) * np.exp(-T(d) / .8), 1.6, .4))
P.save()
