"""Music of the Godot version, written and played here: no recording, no sample, no foreign tune in it.   python3 tools/port/sound/music.py [small,big,survival,space,menu]   -> godot/assets/sound/music.pak + .json;   music.py pieces   -> pieces.pak: 27 pieces with rests
Each track is a loop that closes on itself, and three loops of eight bars that lie over it: hunt, fight, boss (SoundScore.cs), and a call of victory: triumph. One theme runs through all of them.
A score is a list of notes (beat, length, pitch, loudness); instruments are functions."""
import json, os, sys, numpy as np
from concurrent.futures import ProcessPoolExecutor
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); sys.argv, _a = [sys.argv[0], ''], sys.argv
SR = 48000; ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', '..'); OUT = os.path.join(ROOT, 'godot/assets/sound')
def hz(m): return 440 * 2 ** ((m - 69) / 12)
def fft_filter(x, g):
    n = len(x); m = 1 << int(np.ceil(np.log2(n + 8192))); f = np.fft.rfftfreq(m, 1 / SR); return np.fft.irfft(np.fft.rfft(x, m) * g(np.maximum(f, 1)), m)[:n]
def lp(x, c, s=2): return fft_filter(x, lambda f: 1 / np.sqrt(1 + (f / c) ** (2 * s)))
def hp(x, c, s=2): return fft_filter(x, lambda f: 1 / np.sqrt(1 + (c / f) ** (2 * s)))
def adsr(n, a, d, s, r, hold):
    t = np.arange(n) / SR; e = np.where(t < a, t / max(a, 1e-4), s + (1 - s) * np.exp(-(t - a) / max(d, 1e-4))); return e * np.where(t < hold, 1, np.exp(-(t - hold) / max(r, 1e-4)))
def partials(f, n, amps, vib=0, rate=5.2, rng=None):
    t = np.arange(n) / SR; w = 2 * np.pi * np.cumsum(f * (1 + vib * np.minimum(1, t / 0.5) * np.sin(2 * np.pi * rate * t + (rng.random() * 6 if rng is not None else 0)))) / SR; y = np.zeros(n)
    for k, a in enumerate(amps, 1):
        if f * k > 15000: break
        y += a * np.sin(k * w + (rng.random() * 6 if rng is not None else 0))
    return y
# ---- instruments: (pitch, seconds held, loudness 0..1, dice) -> mono
def strings(m, d, v, rng):
    n = int((d + 1.1) * SR); y = sum(partials(hz(m) * 2 ** (c / 1200), n, [1 / k ** 1.25 for k in range(1, 18)], 0.003, 5 + 0.5 * rng.random(), rng) for c in (-9, -3, 4, 10)); return lp(y, 900 + 2600 * v) * adsr(n, min(0.35, 0.4 * d), 1, 0.85, 0.32, d) * v * 0.16
def spicc(m, d, v, rng):
    n = int(0.42 * SR); y = sum(partials(hz(m) * 2 ** (c / 1200), n, [1 / k for k in range(1, 22)], 0, 5, rng) for c in (-6, 5)); y = lp(y, 1200 + 3200 * v); return y * adsr(n, 0.006, 0.09, 0.12, 0.05, 0.16) * v * 0.5
def brass(m, d, v, rng):
    n = int((d + 0.6) * SR); t = np.arange(n) / SR; e = adsr(n, 0.07, 0.5, 0.8, 0.13, d); y = np.zeros(n); f = hz(m)
    for c in (-5, 0, 6):
        w = 2 * np.pi * np.cumsum(f * 2 ** (c / 1200) * (1 - 0.02 * np.exp(-t / 0.03)) * (1 + 0.003 * np.sin(2 * np.pi * 5 * t + c) * np.minimum(1, t))) / SR
        for k in range(1, 20):
            if f * k > 9000: break
            y += np.sin(k * w) * np.exp(-((k - 1) * f / (500 + 1900 * v * e))) / k ** 0.35   # louder is brighter: that is what makes it brass
    return np.tanh(0.5 * y) * e * v * 0.42
def low(m, d, v, rng): return lp(np.tanh(1.6 * brass(m, d, v, rng) + 0.5 * brass(m - 12, d, v, rng)), 1500) * 0.8
def choir(m, d, v, rng):
    n = int((d + 1.6) * SR); y = sum(partials(hz(m) * 2 ** (c / 1200), n, [1 / k for k in range(1, 40)], 0.006, 4.6 + rng.random(), rng) for c in (-12, -4, 5, 13)); y = fft_filter(y, lambda f: 0.05 + np.exp(-((f - 620) / 160) ** 2) + 0.7 * np.exp(-((f - 1080) / 170) ** 2) + 0.25 * np.exp(-((f - 2600) / 350) ** 2)); return y * adsr(n, 0.5, 1, 0.9, 0.5, d) * v * 0.22
def marimba(m, d, v, rng):
    n = int(0.9 * SR); t = np.arange(n) / SR; f = hz(m); return (np.sin(2 * np.pi * f * t) * np.exp(-t / 0.22) + 0.35 * np.sin(2 * np.pi * 3.93 * f * t) * np.exp(-t / 0.05) + 0.15 * np.sin(2 * np.pi * 9.2 * f * t) * np.exp(-t / 0.02)) * v * 0.6 * np.minimum(1, t / 0.001)
def bell(m, d, v, rng):
    n = int(3.2 * SR); t = np.arange(n) / SR; f = hz(m); return sum(a * np.sin(2 * np.pi * f * k * t + k) * np.exp(-t / q) for k, a, q in ((1, 1, 1.1), (2.01, 0.5, 0.7), (2.76, 0.35, 0.5), (5.4, 0.2, 0.2), (0.5, 0.3, 1.4))) * v * 0.32
def clarinet(m, d, v, rng):
    n = int((d + 0.25) * SR); return lp(partials(hz(m), n, [1, 0.06, 0.55, 0.05, 0.3, 0.05, 0.16, 0.03, 0.08], 0.004, 5, rng), 3800) * adsr(n, 0.03, 0.3, 0.85, 0.06, d) * v * 0.34
def pizz(m, d, v, rng):
    n = int(0.7 * SR); t = np.arange(n) / SR; return partials(hz(m), n, [1 / k ** 1.3 for k in range(1, 12)], 0, 5, rng) * np.exp(-t / 0.13) * np.minimum(1, t / 0.002) * v * 0.55
def drone(m, d, v, rng):
    n = int((d + 2) * SR); y = sum(partials(hz(m) * 2 ** (c / 1200), n, [1, 0.6, 0.35, 0.3, 0.12, 0.1], 0, 5, rng) for c in (-4, 3)); t = np.arange(n) / SR; return y * (0.75 + 0.25 * np.sin(2 * np.pi * 0.13 * t + rng.random() * 6)) * adsr(n, 1.2, 1, 1, 0.8, d) * v * 0.3
def taiko(m, d, v, rng):
    n = int(1.5 * SR); t = np.arange(n) / SR; f = hz(m); w = 2 * np.pi * np.cumsum(f * (1 + 1.4 * np.exp(-t / 0.018))) / SR; return (np.sin(w) * np.exp(-t / 0.34) + 0.35 * np.sin(1.59 * w) * np.exp(-t / 0.12) + 0.5 * lp(rng.standard_normal(n), 900 + 2500 * v) * np.exp(-t / 0.022)) * v * 0.95
def tick(m, d, v, rng): n = int(0.09 * SR); t = np.arange(n) / SR; return hp(rng.standard_normal(n), 5200) * np.exp(-t / 0.014) * v * 0.32
def snap(m, d, v, rng): n = int(0.3 * SR); t = np.arange(n) / SR; return (hp(lp(rng.standard_normal(n), 6500), 700) * np.exp(-t / 0.055) + 0.6 * np.sin(2 * np.pi * 190 * t) * np.exp(-t / 0.05)) * v * 0.5
def anvil(m, d, v, rng): n = int(1.6 * SR); t = np.arange(n) / SR; return sum(np.sin(2 * np.pi * f * t) * np.exp(-t / q) for f, q in ((523, 0.5), (1187, 0.35), (1931, 0.3), (2963, 0.18), (4410, 0.1))) * v * 0.2
def swell(m, d, v, rng): n = int(d * SR); t = np.arange(n) / SR; return hp(rng.standard_normal(n), 3500) * (t / d) ** 3 * v * 0.35
PAN = dict(strings=0.25, spicc=-0.3, brass=0.15, low=-0.05, choir=0, marimba=0.3, bell=-0.35, clarinet=-0.2, pizz=0.2, drone=0, taiko=0, tick=0.45, snap=-0.15, anvil=0.4, swell=0); WET = dict(strings=0.4, spicc=0.22, brass=0.35, low=0.25, choir=0.6, marimba=0.25, bell=0.6, clarinet=0.35, pizz=0.25, drone=0.2, taiko=0.28, tick=0.12, snap=0.3, anvil=0.5, swell=0.3)
_hall = {}
def hall(size):
    if size not in _hall:
        rng = np.random.default_rng(int(size * 100)); n = int(size * 1.6 * SR); t = np.arange(n) / SR; _hall[size] = [lp(rng.standard_normal(n), 4200, 1) * np.exp(-t * 6.9 / size) * np.minimum(1, t / 0.018) for _ in (0, 1)]; k = np.sqrt((_hall[size][0] ** 2).sum()); _hall[size] = [h / k for h in _hall[size]]
    return _hall[size]
def play(score, beats, bpm, size=2.4, close=True, seed=3):
    """score: {instrument: [(beat, length in beats, pitch, loudness)]}; close: what rings on past the end comes in again at the start, so the loop has no seam"""
    n = int(round(beats * 60 / bpm * SR)); m = n + int(5 * SR); dry, wet = np.zeros((2, m)), np.zeros((2, m)); rng = np.random.default_rng(seed)
    assert beats % 32 == 0 or not close, beats
    for name, notes in score.items():
        f = globals()[name]
        for i, (b, l, p, v) in enumerate(notes):
            y = f(p, l * 60 / bpm, v * rng.uniform(0.93, 1.05), rng); a = int((b * 60 / bpm + (rng.uniform(0, 0.006) if name not in ('taiko', 'tick') else 0)) * SR); y = y[:m - a]; q = PAN[name] + (0.25 * (-1) ** i if name in ('strings', 'choir', 'tick') else 0); g = (np.cos((q + 1) * np.pi / 4), np.sin((q + 1) * np.pi / 4))
            for c in (0, 1): dry[c, a:a + len(y)] += g[c] * y; wet[c, a:a + len(y)] += WET[name] * g[c] * y
    k = 1 << int(np.ceil(np.log2(m + int(size * 1.6 * SR)))); out = [dry[c] + 0.55 * np.fft.irfft(np.fft.rfft(wet[c] * 0.8 + wet[1 - c] * 0.2, k) * np.fft.rfft(hall(size)[c], k), k)[:m] for c in (0, 1)]; out = np.array(out)
    if close: t = out[:, n:]; o = out[:, :n].copy(); o[:, :min(n, t.shape[1])] += t[:, :n]; return o
    return out
def scale(root, mode, d): S = dict(minor=(0, 2, 3, 5, 7, 8, 10), dorian=(0, 2, 3, 5, 7, 9, 10), phryg=(0, 1, 3, 5, 7, 8, 10))[mode]; return root + 12 * (d // 7) + S[d % 7]
def bars(chords, f):   # f(beat of the bar, chord degree, number) -> notes
    return [x for i, c in enumerate(chords) for x in f(4 * i, c, i)]
def triad(root, mode, d, inv=0): return [scale(root, mode, d + k) + (12 if j < inv else 0) for j, k in enumerate((0, 2, 4))]
# the theme, in steps of the scale: (beat, length, step). It rises a fifth, leans on the sixth and falls back: eight beats, and an answer that opens.
THEME = [(0, 1.5, 0), (1.5, .5, 1), (2, 2, 4), (4, 1.5, 5), (5.5, .5, 4), (6, 1, 2), (7, 1, 1)]; ANSWER = [(0, 1.5, 0), (1.5, .5, 2), (2, 1.5, 7), (3.5, .5, 6), (4, 3, 4)]
def theme(at, root, mode, v, notes=THEME, stretch=1): return [(at + b * stretch, l * stretch, scale(root, mode, s), v * (1.08 if b == 0 else 1)) for b, l, s in notes]
def layers(key, mode, chords, bpm, feel):
    """They stand on the tonic and its fifth all the way, because the track above goes through its chords in its own time (its length is a multiple of these eight bars).
    hunt: a heart and a clock. fight: drums and short strings. boss: low brass, choir, iron."""
    B = 32; R = range(8); k, lo = key, key - 12 if key > 40 else key; heart = [(4 * b + o, 1, 38, v) for b in R for o, v in ((0, .75), (.45, .45), (2, .6))]; hunt = dict(taiko=heart, tick=[(b * .5, .2, 60, .5 if b % 4 == 0 else .25) for b in range(2 * B)], drone=[(0, 16, lo, .6), (16, 16, lo, .6), (0, 16, lo + 7, .3), (16, 16, lo + 8, .3)])
    beat = {0: 1, 1.5: .55, 3: .8, 4: .9, 5.5: .55, 6.5: .6, 7: .7}; fight = dict(taiko=[(8 * b + o, 1, 41 if o in (0, 4) else 48, v) for b in range(4) for o, v in beat.items()] + [(30 + i * .25, 1, 46 + i % 3, .4 + .07 * i) for i in range(8)], snap=[(4 * b + 2, .3, 60, .6) for b in R] + [(4 * b + 3.5, .3, 60, .3) for b in R], spicc=[(4 * b + i * .5, .3, k + 12 + (0, 0, 7, 0, 12, 0, 7, 0)[i], .75 if i % 4 == 0 else .45) for b in R for i in range(8)])
    boss = dict(low=[(4 * b + o, l, k - (12 if k > 44 else 0) + ((0, 0, 0, 0, 0, 0, -2, 7)[b] if o == 3 else 0), .9) for b in R for o, l in ((0, 1.6), (2.5, .4), (3, .9))], choir=[(8 * b, 7.6, n + 12, .55) for b in range(4) for n in (k + 12, k + 19, k + 24)], anvil=[(8 * b + 4, 1, 60, .8) for b in range(4)] + [(31, 1, 60, .5)], taiko=[(4 * b, 1, 33, .8) for b in R], swell=[(28, 4, 60, .6)])
    return dict(hunt=(hunt, B), fight=(fight, B), boss=(boss, B))
def triumph(key, mode, bpm):
    k = key + (24 if key < 44 else 12); s = dict(brass=theme(0, k, mode, .85, [(0, .5, 0), (.5, .5, 0), (1, 1, 4), (2, .5, 4), (2.5, .5, 5), (3, 1, 7), (4, 3.5, 9)]) + [(4, 3.5, k + 7, .6), (4, 3.5, k + 12, .6)], low=[(0, .9, k - 12, .8), (2, .9, k - 4 if mode != 'dorian' else k - 7, .8), (4, 3.5, k - 12, 1)], strings=[(4, 3.5, n, .6) for n in (k + 12, k + 16, k + 19, k + 24)], taiko=[(0, 1, 41, .9), (1, 1, 41, .6), (2, 1, 41, .8), (3, 1, 46, .5), (3.25, 1, 46, .6), (3.5, 1, 46, .7), (3.75, 1, 46, .8), (4, 1, 36, 1)], anvil=[(4, 1, 60, .7)])
    s['brass'] = [(b, l, n + (1 if b == 4 and n == scale(k, mode, 9) else 0), v) for b, l, n, v in s['brass']]; return s   # the last chord turns major
def T_small():   # a hatchling: light feet, curious; D dorian
    k, m, bpm = 62, 'dorian', 104; A = [0, 3, 0, 6, 0, 3, 4, 0]; C = [2, 6, 5, 4, 3, 6, 0, 0]; ch = A + C + A + [3, 6, 0, 0, 5, 6, 4, 0]; L = 4 * len(ch); feet = lambda b, c, i: [(b, .4, scale(k - 12, m, c - (7 if c > 3 else 0)), .75), (b + 2, .4, scale(k - 12, m, c - (3 if c > 3 else -4)), .55)] + [(b + o, .3, n, .3) for o in (1, 3) for n in triad(k, m, c - (7 if c > 4 else 0))]
    mar = lambda b, c, i: [(b + o, .4, triad(k + 12, m, c - (7 if c > 4 else 0))[(0, 2, 1, 2, 0, 1)[j]], v) for j, (o, v) in enumerate(((0, .5), (.75, .3), (1.5, .4), (2, .45), (2.75, .3), (3.5, .35)))] if i % 8 != 7 else [(b, .4, scale(k + 12, m, c), .5)]
    s = dict(pizz=bars(ch, feet), marimba=bars(ch, mar), clarinet=theme(0, k + 12, m, .7) + theme(8, k + 12, m, .7, ANSWER) + theme(16, k + 12, m, .7) + [(24, 1, scale(k + 12, m, 3), .6), (25, 1, scale(k + 12, m, 2), .6), (26, 1.5, scale(k + 12, m, 1), .65), (28, 3, k + 12, .6)] + theme(64, k + 12, m, .75) + theme(72, k + 12, m, .75, ANSWER), bell=[(32 + 4 * i, 2, scale(k + 24, m, d), .4) for i, d in enumerate((4, 3, 2, 1, 0, 1, 2, 0))] + [(b, 2, k + 31, .25) for b in (15, 47, 79)], strings=[(32 + 4 * i, 3.8, n, .4) for i, c in enumerate(C) for n in triad(k, m, c - (7 if c > 4 else 0))] + [(80 + 4 * i, 3.8, n, .42) for i, c in enumerate(ch[20:32]) for n in triad(k, m, c - (7 if c > 4 else 0))], tick=[(b + 1, .2, 60, .22) for b in range(0, L, 2)])
    if L > 80: s['clarinet'] += [(80, 1.5, scale(k + 12, m, 5), .6), (81.5, .5, scale(k + 12, m, 4), .5), (82, 2, scale(k + 12, m, 2), .6), (84, 1.5, scale(k + 12, m, 3), .6), (85.5, .5, scale(k + 12, m, 2), .5), (86, 2, scale(k + 12, m, 1), .6)]
    return k, m, bpm, A, s, L, 1.6
def T_big():   # a titan walks: C minor, heavy, wide
    k, m, bpm = 48, 'minor', 92; A = [0, 0, 5, 5, 3, 3, 4, 4]; C = [5, 6, 0, 0, 3, 5, 4, 4]; ch = A + C + A; L = 4 * len(ch); o = lambda c: c - (7 if c > 3 else 0)
    s = dict(low=bars(ch, lambda b, c, i: [(b, 2.6, scale(k - 12, m, o(c)), .75), (b + 3, .8, scale(k - 12, m, o(c)), .55)]), strings=bars(ch, lambda b, c, i: [(b, 3.9, n, .45) for n in triad(k + 12, m, o(c))]), taiko=bars(ch, lambda b, c, i: [(b, 1, 34, .75), (b + 2.5, 1, 39, .4)] + ([(b + 3, 1, 43, .4), (b + 3.5, 1, 43, .5)] if i % 4 == 3 else [])), spicc=bars(ch, lambda b, c, i: [(b + .5 * j, .3, scale(k, m, o(c)) + (0, 0, 7, 0, 12, 0, 7, 0)[j], .32 + .1 * (j % 4 == 0)) for j in range(8)] if i >= 8 else []))
    s['brass'] = theme(0, k + 12, m, .6, stretch=2) + theme(16, k + 12, m, .62, ANSWER, 2) + theme(64, k + 12, m, .72, stretch=2) + theme(80, k + 12, m, .75, ANSWER, 2); s['choir'] = [(32 + 8 * i, 7.8, scale(k + 24, m, d), .5) for i, d in enumerate((5, 4, 3, 1))] + [(64 + 16 * i, 15, n, .32) for i in (0, 1) for n in triad(k + 12, m, 0)]; return k, m, bpm, A, s, L, 3
def T_survival():   # a person hides: C sharp phrygian, little, close, waiting
    k, m, bpm = 49, 'phryg', 72; ch = [0, 0, 1, 0, 0, 5, 1, 0] * 2 + [3, 3, 1, 0, 5, 5, 1, 0]; L = 4 * len(ch); o = lambda c: c - (7 if c > 3 else 0); s = dict(drone=[(b, 7.8, k - 12, .6) for b in range(0, L, 8)], pizz=bars(ch, lambda b, c, i: [(b, .4, scale(k - 12, m, o(c)) + 12, .6), (b + 1.5, .4, k, .35), (b + 2, .4, scale(k, m, 1) if i % 2 else k + 7, .4)] + ([(b + 3.5, .4, k + 13, .3)] if i % 4 == 3 else [])), strings=[(16 * j + 8, 7.5, n, .28) for j in range(L // 16) for n in (k + 24, k + 25, k + 30)] + [(64, 15, k + 12, .3), (64, 15, k + 19, .3)], tick=[(b, .2, 60, .3 if b % 4 == 0 else .14) for b in range(L)], bell=[(16 * j + 5, 2, k + 36, .22) for j in range(L // 16)] + [(16 * j + 14.5, 2, k + 37, .18) for j in range(L // 16)], clarinet=theme(32, k + 12, m, .4, stretch=2) + theme(64, k + 12, m, .36, ANSWER, 2)); return k, m, bpm, [0, 0, 1, 1, 0, 5, 1, 0], s, L, 2
def T_space():   # beyond the sky: A flat minor, slow, no drum
    k, m, bpm = 44, 'minor', 60; ch = [0, 5, 3, 0, 5, 2, 3, 4]; L = 8 * len(ch); o = lambda c: c - (7 if c > 3 else 0); s = dict(drone=[(16 * i, 15, k - 12, .7) for i in range(L // 16)] + [(16 * i, 15, k - 5, .35) for i in range(L // 16)], strings=[(8 * i, 7.8, n + 12, .4) for i, c in enumerate(ch) for n in triad(k, m, o(c), 1)], choir=[(8 * i + 1, 6.5, n + 24, .32) for i, c in enumerate(ch) for n in triad(k, m, o(c))[1:]], bell=[(8 * i + q, 3, scale(k + 36, m, o(c) + st), v) for i, c in enumerate(ch) for q, st, v in ((0, 0, .35), (1.5, 4, .25), (3, 2, .22), (5, 7, .2))], brass=theme(32, k + 12, m, .34, stretch=2) + theme(48, k + 12, m, .36, ANSWER, 2)); return k, m, bpm, [0, 0, 5, 5, 3, 3, 4, 4], s, L, 5
def T_menu():   # the title: the theme, told once in full
    k, m, bpm = 50, 'minor', 80; A = [0, 5, 3, 4]; ch = A * 2 + [5, 6, 0, 0, 3, 5, 4, 4]; L = 4 * len(ch); o = lambda c: c - (7 if c > 3 else 0); s = dict(drone=[(8 * i, 7.8, k - 12, .4) for i in range(L // 8)], strings=bars(ch, lambda b, c, i: [(b, 3.9, n, .4 + .012 * i) for n in triad(k + 12, m, o(c), i % 2)]), low=bars(ch[8:], lambda b, c, i: [(32 + b, 3.6, scale(k - 12, m, o(c)), .6)]), bell=[(b + .5 * j, 2, scale(k + 24, m, (0, 2, 4, 7)[j % 4]), .2) for b in range(0, 32, 4) for j in range(4)], brass=theme(16, k + 12, m, .45) + theme(24, k + 12, m, .48, ANSWER) + theme(32, k + 12, m, .62, stretch=2) + theme(48, k + 12, m, .66, ANSWER, 2), choir=[(32 + 8 * i, 7.6, n, .4) for i in range(4) for n in triad(k + 24, m, o(ch[8 + 2 * i]))], taiko=[(32 + 4 * i, 1, 34, .5) for i in range(8)] + [(30 + .5 * i, 1, 41, .25 + .08 * i) for i in range(4)], swell=[(28, 4, 60, .5)]); return k, m, bpm, A, s, L, 3.2
# ---- more pieces: each of the four has several, in one key and one tempo, so that the three layers fit under all of them. They are played one after the other with a rest behind each (SoundScore.cs), and come again after a quarter of an hour.
REST = dict(small=96, big=64, survival=64, space=64); PIECES = dict(small=7, big=8, survival=7, space=5); BARS = dict(small=32, big=32, survival=24, space=32)
RHYTHM = dict(small=[[(0, 1), (1, .5), (1.5, .5), (2, 1), (3, 1)], [(0, .5), (.5, .5), (1, 1), (2.5, .5), (3, 1)], [(0, 1.5), (1.5, .5), (2, 2)], [(0, .75), (.75, .25), (1, 1), (2, 1.5)], [(.5, .5), (1, .5), (1.5, .5), (2, 2)]],
              big=[[(0, 2), (2, 1), (3, 1)], [(0, 3), (3, 1)], [(0, 1.5), (1.5, .5), (2, 2)], [(0, 1), (1, 3)]], survival=[[(0, .5), (1.5, .5), (3, .5)], [(1, 2.5)], [(0, 1), (2.5, .5), (3, 1)], [(0, 3.5)]], space=[[(0, 4)], [(0, 3), (3, 1)], [(1, 3)], [(0, 2), (2, 2)]])
WAYS = dict(dorian=[[0, 3, 4, 0], [0, 6, 3, 0], [0, 2, 3, 4], [5, 3, 0, 4], [0, 4, 6, 3], [3, 0, 6, 0]], minor=[[0, 5, 2, 6], [0, 3, 5, 4], [5, 6, 0, 0], [0, 6, 5, 4], [3, 0, 5, 4], [0, 2, 5, 6]], phryg=[[0, 1, 0, 6], [0, 5, 1, 0], [3, 1, 0, 0], [0, 6, 1, 0]])
def tune(rng, root, mode, chords, feel, v, reach=(0, 9)):
    """a melody: a motif of two bars that is answered, moved and brought home; on the strong beats it rests on the chord, between them it walks"""
    R = RHYTHM[feel]; motif = [R[rng.integers(len(R))], R[rng.integers(len(R))]]; other = [R[rng.integers(len(R))], R[rng.integers(len(R))]]; at, out, turn = int(rng.choice([0, 2, 4])), [], [int(x) for x in rng.choice([-1, 1, 1, 2, -2], 12)]
    for i, c in enumerate(chords):
        if i % 8 == 7: out.append((4 * i, 3, scale(root, mode, 0 if i + 1 == len(chords) else c), v)); at = 0 if i + 1 == len(chords) else c; continue
        for j, (b, l) in enumerate((motif if i % 8 < 4 or i % 8 == 6 else other)[i % 2]):
            if b % 2 == 0: tones = [c + q + 7 * o for q in (0, 2, 4) for o in (-1, 0, 1) if reach[0] <= c + q + 7 * o <= reach[1]]; want = at + turn[(j + 3 * (i % 4)) % 12]; at = min(tones, key=lambda x: abs(x - want) + (0.4 if x == at else 0))
            else: at = int(np.clip(at + np.sign(turn[(i + j) % 12]), *reach))
            out.append((4 * i + b, l * .95, scale(root, mode, at), v * (1.06 if b == 0 else .92)))
    return out
def piece(feel, i):
    """number i of a feeling; 0 is the track itself"""
    k, m, bpm, chords, s, L, size = globals()['T_' + feel]()
    if i == 0: return s, L, bpm, size
    rng = np.random.default_rng(1000 * len(feel) + 17 * i); W = WAYS[m]; a, b = W[(i - 1) % len(W)], W[(i + 1) % len(W)]; n = BARS[feel]; A = a + a[:2] + [a[2], 4 if m != 'phryg' else 1]; B = b + b[:3] + [4 if m != 'phryg' else 1]; ch = (A + B + A + a + a[:3] + [0])[:n]; ch += [0] * (n - len(ch)); ch[-1] = 0; o = lambda c: c - (7 if c > 3 else 0); s = {}
    def put(name, notes): s[name] = s.get(name, []) + notes
    part = lambda notes, x, y: [q for q in notes if 4 * x <= q[0] < 4 * y]
    if feel == 'small':
        bass = [lambda b, c: [(b, .4, scale(k - 12, m, o(c)), .7), (b + 2, .4, scale(k - 12, m, o(c) + 4), .5)], lambda b, c: [(b + q, .4, scale(k - 12, m, o(c) + st), .6) for q, st in ((0, 0), (1.5, 4), (3, 2))], lambda b, c: [(b, 1.8, scale(k - 12, m, o(c)), .7), (b + 2, 1.6, scale(k - 12, m, o(c) + 2), .5)]][i % 3]; put('pizz' if i % 3 != 2 else 'clarinet', bars(ch, lambda b, c, j: bass(b, c)))
        fig = [((0, 0), (1, 1), (1.5, 2), (2.5, 1), (3, 2)), ((.5, 0), (1.5, 1), (2.5, 2), (3.5, 1)), ((0, 2), (.5, 1), (1, 0), (2, 1), (3, 2), (3.5, 0)), ((1, 0), (1, 1), (1, 2), (3, 0), (3, 1), (3, 2))][i % 4]; put(('marimba', 'spicc', 'pizz', 'marimba')[i % 4], bars(ch, lambda b, c, j: [(b + q, .35, triad(k + (12 if i % 4 != 1 else 0), m, o(c))[h], .34) for q, h in fig]))
        lead = tune(rng, k + 12, m, ch, 'small', .7); put(('clarinet', 'marimba', 'bell', 'strings')[(i + 1) % 4], part(lead, 4 if i % 2 else 0, 16) + part(lead, 24, 32)); put(('bell', 'clarinet', 'marimba', 'clarinet')[i % 4], [(b, l, p, v * .8) for b, l, p, v in part(tune(rng, k + 12, m, ch, 'small', .6), 16, 24)]); put('strings', [(4 * j, 3.8, p, .26) for j in range(16, 32) for p in triad(k, m, o(ch[j]), j % 2)])
        if i % 2 == 0: put('tick', [(b + .5 * j, .2, 60, .3 if j % 2 else .16) for b in range(32, 4 * n - 4, 4) for j in range(8)])
    elif feel == 'big':
        put('low', bars(ch, lambda b, c, j: [[(b, 3.6, scale(k - 12, m, o(c)), .75)], [(b, 1.4, scale(k - 12, m, o(c)), .75), (b + 2, 1.4, scale(k - 12, m, o(c) + (4 if j % 2 else 0)), .6)], [(b + q, .5, scale(k - 12, m, o(c)), .7) for q in (0, .75, 2)]][i % 3]))
        put('taiko', bars(ch, lambda b, c, j: [(b + q, 1, h, v) for q, h, v in ([(0, 34, .7), (3, 41, .35)], [(0, 34, .75), (1.5, 39, .35), (2.5, 41, .4)], [(0, 33, .7)], [(0, 34, .7), (2, 34, .45), (3.5, 43, .35)])[i % 4] if j >= 4 or q == 0]))
        put('strings' if i % 2 else 'choir', bars(ch, lambda b, c, j: [(b, 3.9, p, .4) for p in triad(k + 12, m, o(c), j % 2)])); lead = tune(rng, k + (12 if i % 3 else 0), m, ch, 'big', .66, (0, 10)); put(('brass', 'strings', 'choir', 'brass')[i % 4], part(lead, 4, 16) + part(lead, 24, 32)); put(('choir', 'brass', 'brass', 'strings')[i % 4], part(tune(rng, k + 12, m, ch, 'big', .5), 16, 24))
        if i % 3 != 1: put('spicc', bars(ch, lambda b, c, j: [(b + .5 * q, .3, scale(k, m, o(c)) + h, .28 + .1 * (q % 4 == 0)) for q, h in enumerate(((0, 12, 7, 12, 0, 12, 7, 3), (0, 0, 7, 7, 12, 7, 3, 0))[i % 2])] if 8 <= j < 28 else []))
        if i % 4 == 2: put('anvil', [(b, 1, 60, .35) for b in range(36, 4 * n - 8, 16)])
    elif feel == 'survival':
        put('drone', [(b, 7.8, k - 12 + (0 if (b // 16) % 2 == 0 or i % 2 else 1), .55) for b in range(0, 4 * n, 8)]); put(('pizz', 'marimba', 'bell')[i % 3], tune(rng, k, m, ch, 'survival', .5, (0, 7))); put('strings', [(8 * j + 4, 6, p, .22) for j in range(2, n // 2) if j % 3 != 1 for p in ((k + 24, k + 25) if j % 2 else (k + 19, k + 20 + i % 2))]); put('taiko', [(b + q, 1, 36, v) for b in range(32, 4 * n - 8, 8) for q, v in ((0, .3), (.4, .18))])
        if i % 2: put('tick', [(b, .2, 60, .22) for b in range(0, 4 * n, 2)])
    else:
        put('drone', [(16 * j, 15, k - 12, .65) for j in range(n // 4)] + [(16 * j, 15, k - 5 + (1 if j % 3 == 2 else 0), .3) for j in range(n // 4)]); put(('choir', 'strings')[i % 2], [(8 * j, 7.6, p, .34) for j in range(n // 2) for p in triad(k + 12, m, o(ch[2 * j]), j % 2)]); put(('bell', 'clarinet', 'strings', 'choir')[i % 4], tune(rng, k + 24 - (12 if i % 4 == 1 else 0), m, ch, 'space', .36, (0, 8))); put('bell', [(16 * j + 7, 3, scale(k + 36, m, (0, 4, 2, 6)[(i + j) % 4]), .2) for j in range(n // 4)])
    return s, 4 * n, bpm, size
def one(q):
    """a piece and its rest, as one recording; what rings on fades in the rest"""
    feel, i = q; s, L, bpm, size = piece(feel, i); beats = L + REST[feel] + (32 if feel == "space" and i == 0 else 0); n = int(round(beats * 60 / bpm * SR)); x = play(s, L, bpm, size, close=False, seed=3 + i); x = np.concatenate([x, np.zeros((2, max(0, n - x.shape[1])))], axis=1)[:, :n]; d, b = encode(f'mus_{feel}/{i}', x, 0, even=int(L * 60 / bpm * SR)); return dict(d, beats=beats, bpm=bpm), b
def track(name):
    k, m, bpm, chords, s, L, size = globals()['T_' + name](); out = [(f'mus_{name}', play(s, L, bpm, size), 0)]
    if name != 'menu':
        for w, (q, B) in layers(k, m, chords, bpm, name).items(): out.append((f'mus_{name}.{w}', play(q, B, bpm, size * 0.8), 0))
        out.append((f'mus_{name}.triumph', play(triumph(k, m, max(84, bpm)), 8, max(84, bpm), 3, close=False), None))
    return [encode(*o) for o in out]
def encode(name, x, loop, even=None):
    import subprocess, tempfile, re
    x = x - x.mean(axis=1, keepdims=True); x = np.tanh(1.1 * x / np.percentile(np.abs(x), 99.95)) * 0.86
    if loop is None: e = np.abs(x).max(axis=0); z = np.nonzero(e > 0.002)[0][-1]; x = x[:, :z]; x[:, -4800:] *= np.linspace(1, 0, 4800)
    p = os.path.join(tempfile.mkdtemp(), 'a')
    if even:   # all pieces equally loud
        x[:, :even].T.astype(np.float32).tofile(p + '.t'); o = subprocess.run(['ffmpeg', '-hide_banner', '-nostats', '-f', 'f32le', '-ar', '48000', '-ac', '2', '-i', p + '.t', '-af', 'ebur128', '-f', 'null', '-'], capture_output=True, text=True).stderr; x = x * 10 ** ((-16 - float(re.findall(r'I:\s+(\S+) LUFS', o)[-1])) / 20); x = np.where(np.abs(x) > .9, np.sign(x) * (.9 + .1 * np.tanh((np.abs(x) - .9) / .1)), x)
    x.T.astype(np.float32).tofile(p + '.f32'); I = ['ffmpeg', '-v', 'error', '-y', '-f', 'f32le', '-ar', '48000', '-ac', '2', '-i', p + '.f32']; subprocess.run(I + ['-map_metadata', '-1', '-c:a', 'libvorbis', '-q:a', '3' if even else '4', p + '.ogg'], check=True)
    o = subprocess.run(['ffmpeg', '-hide_banner', '-nostats', '-f', 'f32le', '-ar', '48000', '-ac', '2', '-i', p + '.f32', '-af', 'ebur128', '-f', 'null', '-'], capture_output=True, text=True).stderr; I = float(re.findall(r'I:\s+(\S+) LUFS', o)[-1]); return dict(name=name, m=-16.0 if even else round(I, 1), sec=round(x.shape[1] / SR, 3), **({} if loop is None else dict(loop=0))), open(p + '.ogg', 'rb').read()
if __name__ == '__main__':
    if len(_a) > 1 and _a[1] == 'pieces':
        L, B, at = [], [], 0; Q = [(f, i) for f in PIECES for i in range(PIECES[f])] if len(_a) < 3 else [(_a[2].split('/')[0], int(_a[2].split('/')[1]))]
        with ProcessPoolExecutor(3) as T:
            for d, b in T.map(one, Q): L.append(dict(name=d['name'], at=at, len=len(b), m=d['m'], sec=d['sec'], beats=d['beats'], bpm=d['bpm'])); B.append(b); at += len(b); print(d['name'], d['sec'], 's', round(len(b) / 1024), 'KB', flush=True)
        open(os.path.join(OUT, 'pieces.pak'), 'wb').write(b''.join(B)); open(os.path.join(OUT, 'pieces.json'), 'w').write('[\n' + ',\n'.join(json.dumps(l) for l in L) + '\n]\n'); print(len(L), 'pieces', round(at / 1048576, 1), 'MB'); sys.exit()
    names = (_a[1] if len(_a) > 1 else 'small,big,survival,space,menu').split(','); L, B, at = [], [], 0
    with ProcessPoolExecutor(3) as T:
        for r in T.map(track, names):
            for d, b in r: L.append(dict(name=d['name'], at=at, len=len(b), m=d['m'], sec=d['sec'], **({'loop': 0} if 'loop' in d else {}))); B.append(b); at += len(b); print(d['name'], d['sec'], 's', d['m'], 'LUFS')
    to = 'music' if len(names) == 5 else 'music_try'; open(os.path.join(OUT, to + '.pak'), 'wb').write(b''.join(B)); open(os.path.join(OUT, to + '.json'), 'w').write('[\n' + ',\n'.join(json.dumps(l) for l in L) + '\n]\n'); print(to, len(L), 'pieces', round(at / 1048576, 1), 'MB')
