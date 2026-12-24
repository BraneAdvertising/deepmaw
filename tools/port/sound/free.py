"""Voices, steps, screams and breaking brick of the Godot version, made only of the CC0 recordings in tools/snd_src/free and of sounds worked out here. Nothing from snd/ goes in.
   python3 tools/port/sound/free.py [voices,steps,town]    needs numpy, ffmpeg.   -> godot/assets/sound/<pack>.pak + .json, the same form as bake.js
   voices  <monster>.<state>.<size>:<take>, states: mutter (calm), hunt, hurt, die, roar (triumphant); five sizes: R 0.3, 2, 8, 40 in the city, then a giant
   steps   step.<monster>.<size> the weight of the body and what the foot is made of; ground.<sand|grass|street|wet|shallow|rubble>.<size> what it lands on
   town    scream (near by), shriek of a crowd, bricks and plaster falling, beds: murmur, panic"""
import json, os, re, subprocess, sys, tempfile, numpy as np
from concurrent.futures import ThreadPoolExecutor
ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', '..'); SRC = os.path.join(ROOT, 'tools/snd_src/free'); OUT = os.path.join(ROOT, 'godot/assets/sound'); SR = 48000
BIG = [0.116, 0.317, 0.464, 0.634, 0.871]; TMP = tempfile.mkdtemp(); _src = {}
def src(n):
    if n not in _src: _src[n] = np.frombuffer(subprocess.run(['ffmpeg', '-v', 'error', '-i', os.path.join(SRC, n + '.ogg'), '-f', 'f32le', '-ac', '1', '-ar', str(SR), '-'], capture_output=True, check=True).stdout, np.float32).astype(np.float64)
    return _src[n]
def lerp(a, b, k): return a + (b - a) * k
def geo(a, b, k): return a * (b / a) ** k
def rate(x, r0, r1=None):
    """played at speed r0, gliding to r1; dull enough before it is played faster"""
    r1 = r1 or r0; n = int(len(x) / ((r0 + r1) / 2)); u = np.linspace(0, 1, max(2, n)); pos = np.cumsum(r0 * (r1 / r0) ** u); pos = pos[pos < len(x) - 1]
    if max(r0, r1) > 1.05: x = band(x, None, 21000 / max(r0, r1))
    return np.interp(pos, np.arange(len(x)), x)
def band(x, lo=None, hi=None, steep=2):
    """soft edges, no phase shift"""
    n = len(x); m = 1 << int(np.ceil(np.log2(n + 4096))); f = np.fft.rfftfreq(m, 1 / SR); g = np.ones(len(f))
    if lo: g *= 1 / np.sqrt(1 + (lo / np.maximum(f, 1e-3)) ** (2 * steep))
    if hi: g *= 1 / np.sqrt(1 + (f / hi) ** (2 * steep))
    return np.fft.irfft(np.fft.rfft(x, m) * g, m)[:n]
def env(x, ms=12): k = max(1, int(ms * SR / 1000)); c = np.concatenate([[0], np.cumsum(np.concatenate([np.zeros(k // 2), x * x, np.zeros(k - k // 2)]))]); return np.sqrt(np.maximum(0, (c[k:] - c[:-k])[:len(x)] / k))
def fade(x, a=0.004, z=0.06):
    x = x.copy(); n, m = min(len(x), int(a * SR)), min(len(x), int(z * SR)); x[:n] *= np.linspace(0, 1, n); x[len(x) - m:] *= np.linspace(1, 0, m) ** 1.5; return x
def mix(parts):
    """[(from second, gain, sound)]"""
    n = max(int(t * SR) + len(x) for t, g, x in parts); o = np.zeros(n)
    for t, g, x in parts: i = int(t * SR); o[i:i + len(x)] += g * x
    return o
def unit(x): return x / max(1e-9, env(x, 60).max())
def drive(x, k): return unit(np.tanh(0.4 * k * unit(x)))
def noise(rng, d): return rng.standard_normal(int(d * SR))
def decay(d, tc, att=0.002): t = np.arange(int(d * SR)) / SR; return np.minimum(1, t / att) * np.exp(-t / tc)
def throat(rng, x, f0, f1, rough=0.5):
    """a chest under the recording: pulses of a big throat that follow its loudness"""
    n = len(x); u = np.linspace(0, 1, n); f = geo(f0, f1, u) * (1 + 0.09 * np.interp(u * n, np.arange(0, n + 900, 900), rng.standard_normal(n // 900 + 2))); ph = np.cumsum(f) / SR; saw = np.mod(ph, 1) - 0.5
    pulse = np.where(np.mod(ph, 1) < 0.35, 1.0, -0.4) * (1 - rough * (np.mod(np.floor(ph), 2))); y = saw * 0.6 + pulse * 0.5; return unit(band(y, 28, 11 * f0) + 0.5 * band(y, 180, 700)) * unit(env(x, 40))
def loud(x):
    p = os.path.join(TMP, f'm{np.random.randint(1 << 30)}.f32'); np.concatenate([x, np.zeros(SR // 2)]).astype(np.float32).tofile(p); o = subprocess.run(['ffmpeg', '-hide_banner', '-nostats', '-f', 'f32le', '-ar', str(SR), '-ac', '1', '-i', p, '-af', 'ebur128=metadata=1,ametadata=print:file=-', '-f', 'null', '-'], capture_output=True, text=True).stdout; os.remove(p)
    return max([float(v) for v in re.findall(r'\.M=(\S+)', o)] or [-60])
def trim(x, db=-52): e = env(x, 8); on = np.nonzero(e > e.max() * 10 ** (db / 20))[0]; return x[on[0]:on[-1] + 1]
class Pack:
    def __init__(s, name): s.name, s.L = name, []
    def add(s, name, x, loop=None): s.L.append((name, x, loop))
    def one(s, q):
        name, x, loop = q; x = x if loop is not None else fade(trim(x)); x = 0.891 * x / np.abs(x).max(); p = os.path.join(TMP, name.replace(':', '_')); x.astype(np.float32).tofile(p + '.f32')
        subprocess.run(['ffmpeg', '-v', 'error', '-y', '-f', 'f32le', '-ar', str(SR), '-ac', '1', '-i', p + '.f32', '-map_metadata', '-1', '-c:a', 'libvorbis', '-q:a', '4', p + '.ogg'], check=True); b = open(p + '.ogg', 'rb').read(); return dict(name=name, m=round(loud(x), 1), sec=round(len(x) / SR, 3), **({} if loop is None else dict(loop=loop))), b
    def save(s):
        at, L, B = 0, [], []
        with ThreadPoolExecutor(4) as T:
            for d, b in T.map(s.one, s.L): L.append(dict(name=d['name'], at=at, len=len(b), m=d['m'], sec=d['sec'], **({'loop': d['loop']} if 'loop' in d else {}))); B.append(b); at += len(b)
        open(os.path.join(OUT, s.name + '.pak'), 'wb').write(b''.join(B)); open(os.path.join(OUT, s.name + '.json'), 'w').write('[\n' + ',\n'.join(json.dumps(l) for l in L) + '\n]\n'); print(s.name, len(L), 'sounds', round(at / 1048576, 1), 'MB,', round(sum(l['sec'] for l in L)), 's')

# ------------------------------------------------------------------------------------------------ voices
# (recording, from, length, gain, speed for its own pitch, start in s); speeds of the sizes: hi (hatchling) .. lo (giant); f: the chest's pitch; how: takes of a state
V = {
 'deepmaw': dict(hi=1.75, lo=0.5, f=(300, 34), chest=0.55, drive=1.6, takes=dict(
   mutter=[[('beast_lion_low', 0, .8, 1, .9, 0)], [('dragon_tube_soft', 0, 1.9, 1, .75, 0)], [('beast_slow_growl', 0, 1.2, .8, 1, 0), ('beast_lion_low', 0, .8, .5, .7, .1)]],
   hunt=[[('dragon_tube_2', 0, 1.8, 1, 1, 0), ('dog_shepherd', 0, 1.2, .35, .6, .05)], [('beast_lion_fight_4', 0, .95, 1, .85, 0), ('dragon_tube_1', .2, 1.2, .5, 1.05, .1)], [('beast_lion_fight_1', 0, .75, .9, .8, 0), ('dog_shepherd', 0, 1.2, .5, .5, .1)]],
   hurt=[[('beast_lion_fight_3', .3, 1.05, 1, 1.25, 0)], [('dragon_tube_1', .1, .7, 1, 1.35, 0), ('beast_lion_fight_4', 0, .6, .6, 1.3, 0)], [('beast_lion_lament_2', 0, .7, 1, 1.35, 0)]],
   die=[[('beast_lion_lament_1', 0, 1.9, 1, (1.1, .5), 0), ('beast_slow_growl', 0, 1.2, .8, (.8, .4), 1.5)], [('dragon_tube_3', 0, 2.4, 1, (1.05, .45), 0), ('beast_lion_lament_2', 0, 1.9, .6, (.9, .45), .3)]],
   roar=[[('beast_lion_lament_3', 0, 1.7, 1, .9, 0), ('dragon_tube_3', 0, 2.5, .8, 1, .05)], [('beast_lion_lament_4', 0, 1.45, 1, .8, .1), ('dragon_tube_1', 0, 1.95, .9, .85, 0)], [('dragon_tube_3', 0, 2.5, .9, .8, 0), ('beast_lion_fight_3', .3, 1.1, .7, .7, .1), ('beast_lion_lament_3', 0, 1.7, .6, .7, .5)]])),
 'gormaul': dict(hi=1.6, lo=0.52, f=(240, 40), chest=0.4, drive=2.2, takes=dict(
   mutter=[[('dog_burmese_2', 0, 1.35, 1, .55, 0)], [('dog_burmese_4', 0, 1.4, 1, .6, 0), ('beast_slow_growl', 0, 1.2, .4, .8, .1)], [('beast_bear_roar', 2.2, 1, .8, .7, 0), ('dog_burmese_2', 0, 1.3, .5, .5, 0)]],
   hunt=[[('dog_burmese_3', 0, 1.2, 1, .7, 0), ('beast_bear_roar', .1, 1.5, .8, 1.1, .05)], [('beast_bear_roar', .1, 1.6, 1, 1.2, 0), ('dog_burmese_1', 0, .5, .6, .6, 0)], [('dog_burmese_3', 0, 1.2, 1, .6, 0), ('ape_howler_chorus', .3, 1.2, .5, .8, .1)]],
   hurt=[[('dog_burmese_1', 0, .5, 1, .8, 0), ('man_howl', .1, .7, .7, .8, 0)], [('man_howl', .3, .8, 1, .9, 0)], [('beast_bear_roar', .1, .8, 1, 1.5, 0), ('dog_burmese_1', 0, .5, .6, .7, .05)]],
   die=[[('man_howl', 0, 2.4, 1, (.8, .4), 0), ('beast_slow_growl', 0, 1.2, .9, (.9, .4), 1.9)], [('ape_howler_chorus', .2, 3, 1, (.9, .45), 0), ('beast_bear_roar', 1.2, 2, .7, (.9, .5), .8)]],
   roar=[[('beast_bear_roar', 0, 3.2, 1, .95, 0), ('ape_howler_chorus', .1, 3.6, .8, .85, .1)], [('ape_howler_chorus', .4, 3.3, 1, .75, 0), ('man_howl', 0, 2.5, .6, .6, .2)], [('beast_bear_roar', 0, 3.2, 1, .8, 0), ('man_howl', .1, 2.3, .6, .7, .1), ('dog_burmese_3', 0, 1.2, .5, .5, 0)]])),
 'skritch': dict(hi=1.5, lo=0.6, f=(520, 95), chest=0.22, drive=1.4, takes=dict(
   mutter=[[('dog_small_growl', 0, 1.7, 1, .8, 0), ('rat_scream_2', .35, .15, .25, .3, .5), ('rat_scream_2', .35, .15, .2, .33, .9)], [('cat_growl', 0, 2.6, 1, .9, 0)], [('rat_scream_2', .35, .15, .6, .28, 0), ('rat_scream_2', 0, .16, .6, .3, .55), ('rat_scream_2', .35, .15, .6, .25, 1), ('dog_small_growl', 0, 1.5, .7, .7, .1)]],
   hunt=[[('dog_snarl_1', 0, 1.5, 1, 1, 0), ('rat_scream_1', .28, .6, .4, .4, .1)], [('dog_snarl_2', 0, 1.3, 1, .9, 0), ('cat_attack', 0, .6, .5, 1, .3)], [('rat_scream_1', .28, .7, .8, .3, 0), ('dog_snarl_1', .3, 1, .7, .8, .1)]],
   hurt=[[('rat_scream_2', .33, .2, 1, .28, 0), ('cat_attack', 0, .5, .8, 1.3, 0)], [('cat_attack', 0, .62, 1, 1.2, 0)], [('rat_scream_1', .28, .4, 1, .35, 0), ('dog_snarl_2', .3, .5, .5, 1.3, 0)]],
   die=[[('cat_howl', 1.5, 2.6, 1, (1.1, .5), 0), ('rat_scream_1', .28, .7, .5, (.35, .16), .3)], [('rat_scream_1', .28, .75, 1, (.34, .14), 0), ('cat_growl', 0, 2.6, .8, (.9, .4), .8)]],
   roar=[[('rat_scream_1', .28, .75, 1, .26, 0), ('cat_attack', 0, .62, .8, .6, 0), ('dog_snarl_1', 0, 1.5, .5, .7, .3)], [('cat_howl', .3, 2.4, .9, .85, 0), ('rat_scream_1', .28, .7, .7, .22, .2)], [('dog_snarl_2', 0, 1.3, .8, .6, 0), ('rat_scream_1', 0, 1.1, .9, .3, 0), ('rat_scream_2', .33, .2, .6, .16, 1.3)]])),
 'ferrox': dict(hi=1.45, lo=0.55, f=(150, 30), chest=0.35, drive=3.2, takes=dict(
   mutter=[[('engine_tracked', 1, 1.9, 1, .8, 0), ('metal_door_creak', 2, 1, .3, .7, .6)], [('metal_door_creak', 0, 1.6, .7, .55, 0), ('engine_tracked', 6, 2.2, .7, 1.1, 0)], [('metal_groan_gate', .2, 1.4, .6, .6, .2), ('engine_tracked', 10, 2.2, .8, .7, 0)]],
   hunt=[[('horn_ship_close', .3, .55, 1, 1.25, 0), ('horn_ship_close', .3, .9, 1, 1.05, .62), ('engine_tracked', 3, 1.8, .5, 1.4, 0)], [('horn_ship_long_1', .4, .9, 1, 2.1, 0), ('horn_ship_long_1', .4, 1.4, 1, 1.75, .5), ('engine_tracked', 7, 1.8, .5, 1.5, 0)]],
   hurt=[[('metal_groan_gate', 0, 1.1, 1, 1.5, .04), ('machine_stomp', 0, .7, .9, 1.4, 0)], [('metal_door_creak', 1.8, 1, 1, 1.3, .03), ('machine_stomp', 0, .7, .9, 1.7, 0)], [('horn_ship_close', .4, .5, .7, (1.7, 1.1), 0), ('metal_groan_gate', 1, .9, .8, 1.7, 0)]],
   die=[[('horn_ship_close', .3, 3.8, 1, (1.05, .4), 0), ('engine_tracked', 2, 5, .6, (1.2, .35), 0), ('machine_stomp', 0, 1.6, .7, .7, 3.4)], [('horn_ship_long_2', .2, 3.2, 1, (1.5, .5), 0), ('metal_groan_gate', 0, 3.2, .7, (.8, .4), 1.2), ('machine_stomp', 0, 1.6, .7, .6, 3.6)]],
   roar=[[('horn_ship_close', 0, 4.2, 1, .95, 0), ('horn_ship_long_1', .2, 3.2, .7, .97, .1), ('metal_groan_gate', 0, 2.5, .3, .6, .2)], [('horn_ship_long_1', 0, 3.6, 1, 1.2, 0), ('horn_ship_long_2', 0, 3.4, .8, .8, .15), ('engine_tracked', 4, 3, .35, 1.2, 0)], [('horn_ship_close', 0, 4.2, 1, .8, 0), ('horn_ship_close', .3, 3.4, .8, 1.2, .25), ('metal_door_creak', 0, 3, .3, .5, 0)]])),
}
def voices():
    P = Pack('voices'); rng = np.random.default_rng(7)
    for who, d in V.items():
        for state, takes in d['takes'].items():
            for s, B in enumerate(BIG):
                k = (B - BIG[0]) / (BIG[-1] - BIG[0]); sp = geo(d['hi'], d['lo'], k); short = 1 if state in ('hurt', 'mutter') else lerp(0.55, 1, min(1, k * 2.2))   # a small one has no breath for a long cry
                for t, layers in enumerate(takes):
                    L = []
                    for n, a, l, g, r, at in layers:
                        x = src(n)[int(a * SR):int((a + l * short) * SR)]; r0, r1 = r if isinstance(r, tuple) else (r, r); wob = rng.uniform(0.98, 1.02); L.append((at * short / sp, g, fade(unit(rate(x, r0 * sp * wob, r1 * sp * wob)), 0.01, 0.12)))
                    x = unit(mix(L)); f = geo(*d['f'], k); ch = d['chest'] * lerp(0.35, 1.25, k); fall = 0.55 if state == 'die' else 0.8 if state != 'hunt' else 1.05
                    x = drive(x + ch * throat(rng, x, f * (1.25 if state == 'hurt' else 1), f * fall), d['drive'] * (0.5 if state == 'mutter' else 1)); x = band(x, geo(160, 26, k), geo(15000, 7000, k) * (0.45 if state == 'mutter' and who != 'skritch' else 1)); most = dict(mutter=3.4, hunt=3, hurt=1.4, die=7, roar=5.6)[state] * lerp(0.35, 1, k); n = int(most * SR); x = fade(x[:n], 0.004, 0.3 * most) if len(x) > n else x; P.add(f'{who}.{state}.{s}:{t}', x)
    P.save()

# ------------------------------------------------------------------------------------------------ steps
def thump(rng, B, hard):
    d = lerp(0.16, 1.5, B); t = np.arange(int(d * SR)) / SR; f0, f1 = geo(210, 62, B), geo(80, 24, B); f = f1 + (f0 - f1) * np.exp(-t / lerp(0.012, 0.09, B)); body = np.sin(2 * np.pi * np.cumsum(f) / SR) * decay(d, lerp(0.035, 0.42, B), lerp(0.0015, 0.012, B)); body += 0.35 * np.tanh(3 * body)
    skin = band(noise(rng, d), 60, geo(2600, 520, B)) * decay(d, lerp(0.02, 0.16, B), 0.001); return body + hard * unit(skin) * 0.8
def grains(rng, name, B, n, speed, span, hp=None):
    """single steps cut out of a recording, slower and more of them the bigger the foot"""
    x = src(name); e = env(x, 25); L = []
    for i in range(n):
        w = int(min(len(x) / SR, 0.42) * SR); c = [rng.integers(0, max(1, len(x) - w)) for _ in range(14)]; a = max(c, key=lambda q: e[q:q + w].max() * rng.uniform(0.7, 1)); a = max(0, a + int(np.argmax(e[a:a + w])) - int(0.05 * SR)); g = fade(x[a:a + w], 0.004, 0.12); L.append((0 if i == 0 else span * rng.random() ** 1.3, 1 if i == 0 else rng.uniform(0.3, 0.75), unit(rate(g, speed * rng.uniform(0.85, 1.18)))))
    y = mix(L); return band(y, hp) if hp else y
def clicks(rng, n, span, f, d=0.02):
    L = []
    for i in range(n): q = noise(rng, d * 2); y = band(q, f * 0.7, f * 1.5, 3) * decay(d * 2, d / 3, 0.0004); L.append((span * i / max(1, n) + 0.2 * span * rng.random(), rng.uniform(0.5, 1), unit(y)))
    return mix(L)
def steps():
    P = Pack('steps'); rng = np.random.default_rng(11)
    for s, B in enumerate(BIG):
        for t in range(4):
            slap = band(noise(rng, 0.3), geo(700, 160, B), geo(5200, 1500, B)) * decay(0.3, lerp(0.02, 0.09, B), 0.003)   # webbed and wet
            P.add(f'step.deepmaw.{s}:{t}', mix([(0, 1, unit(thump(rng, B, 0.5))), (lerp(0.004, 0.05, B), 0.45, unit(slap))]))
            P.add(f'step.gormaul.{s}:{t}', mix([(0, 1, unit(thump(rng, min(1, B * 1.12), 0.35))), (lerp(0.03, 0.16, B), 0.5, unit(thump(rng, B * 0.8, 0.6)))]))   # heel, then the fist or the ball of the foot
            P.add(f'step.skritch.{s}:{t}', mix([(0, 0.8, unit(thump(rng, B * 0.85, 0.3))), (0, 0.55, unit(clicks(rng, 4, lerp(0.03, 0.12, B), geo(5200, 1100, B), lerp(0.01, 0.05, B)))), (lerp(0.05, 0.2, B), 0.22, unit(band(noise(rng, 0.25), geo(3000, 900, B), geo(9000, 3500, B)) * decay(0.25, 0.05, 0.03)))]))   # claws first, then a scrape
            iron = rate(src('machine_stomp')[:int(1.5 * SR)], geo(2.4, 0.62, B) * rng.uniform(0.95, 1.05)); ring = rate(src('metal_door_creak')[int((2 + 0.4 * t) * SR):int((2.4 + 0.4 * t) * SR)], geo(1.8, 0.6, B)); P.add(f'step.ferrox.{s}:{t}', fade(mix([(0, 1, unit(iron)), (0, 0.6, unit(thump(rng, B, 0.6))), (lerp(0.05, 0.3, B), 0.18, unit(ring))]), 0.002, 0.3))
        n, sp, span = 1 + int(B * 8), geo(1.25, 0.42, B), lerp(0.02, 0.55, B)
        for t in range(4):
            r = rng.uniform(0.94, 1.06); G = lambda name, m=1.0, k=n: grains(rng, name, B, max(1, k), sp * m * r, span)
            P.add(f'ground.sand.{s}:{t}', mix([(0, 1, unit(G('step_sand', 1.1))), (0.02, 0.5, unit(band(noise(rng, 0.25 + B), geo(2500, 500, B), geo(8000, 2600, B)) * decay(0.25 + B, lerp(0.05, 0.3, B), lerp(0.02, 0.15, B))))]))
            P.add(f'ground.grass.{s}:{t}', mix([(0, 1, unit(G('step_grass_3'))), (0, 0.7, unit(G('step_grass_1' if t % 2 else 'step_grass_2'))), (0.02, 0.6 * min(1, 2 * B), unit(G('step_leaves', 1.1)))]))
            grit = unit(G('step_gravel_2', 1.3, int(n * 0.7))); crack = band(noise(rng, 0.2), geo(1500, 300, B), geo(7000, 2600, B)) * decay(0.2, lerp(0.006, 0.03, B), 0.0005); P.add(f'ground.street.{s}:{t}', mix([(0, 1, unit(rate(src('step_concrete'), sp * r))), (0, 0.7, unit(crack)), (lerp(0.01, 0.1, B), lerp(0.12, 0.6, B), grit)]))
            spray = unit(band(noise(rng, 0.2 + 0.8 * B), 1800, geo(12000, 7000, B)) * decay(0.2 + 0.8 * B, lerp(0.04, 0.22, B), lerp(0.004, 0.05, B))); P.add(f'ground.wet.{s}:{t}', mix([(0, 0.7, unit(rate(src('step_concrete'), sp * r))), (0, 1, unit(G('step_wet_stone' if t % 2 else 'step_wet_road', 1.1))), (0.01, 0.4, spray)]))
            P.add(f'ground.shallow.{s}:{t}', mix([(0, 1, unit(G('step_puddle', 1.05, n + 1))), (0.01, 0.8, unit(band(noise(rng, 0.3 + 1.3 * B), geo(700, 180, B), geo(9000, 4000, B)) * decay(0.3 + 1.3 * B, lerp(0.07, 0.4, B), lerp(0.01, 0.12, B)))), (span * 0.6, 0.5, unit(G('step_puddle', 1.3)))]))
            P.add(f'ground.rubble.{s}:{t}', mix([(0, 1, unit(G('step_gravel_1', 0.9, n + 1))), (0.01, 0.7, unit(G('step_gravel_2', 0.7, n + 1))), (lerp(0.02, 0.2, B), 0.5, unit(knocks(rng, B, 3 + int(6 * B), span + 0.15)))]))
    P.save()
def knocks(rng, B, n, span):
    """bricks and slabs that strike each other: short, hard, each with a pitch of its own"""
    L = []
    for i in range(n):
        f = geo(1500, 420, B) * rng.uniform(0.6, 1.7); d = lerp(0.05, 0.16, B); t = np.arange(int(d * SR)) / SR; y = sum(np.sin(2 * np.pi * f * m * t + rng.random() * 6) * np.exp(-t / (d / (4 + 3 * j))) for j, m in enumerate((1, 1.72, 2.6))) + 0.8 * unit(band(noise(rng, d), f, 6 * f)) * np.exp(-t / (d / 9)); L.append((span * rng.random() ** 1.4, rng.uniform(0.25, 1), unit(y[:len(t)])))
    return mix(L)

# ------------------------------------------------------------------------------------------------ town
def circle(x, cross):
    n = int(cross * SR); a, body = x[:n], x[n:].copy(); w = np.linspace(0, np.pi / 2, n); body[-n:] = body[-n:] * np.cos(w) + a * np.sin(w); return body
def town():
    P = Pack('town'); rng = np.random.default_rng(5); names = ['scream_w_no', 'scream_w_2', 'scream_w_3', 'scream_w_4', 'scream_w_5', 'scream_w_6', 'scream_w_7', 'scream_m_fear', 'scream_m_2', 'scream_m_3', 'scream_m_4', 'scream_m_5']
    for i, n in enumerate(names): P.add(f'cry:{i}', band(src(n)[:int(2.2 * SR)], 180))
    for i, r in enumerate((1, 0.93)): P.add(f'gasp:{i}', rate(src('crowd_gasp'), r))
    for s, B in enumerate(BIG):
        for t in range(3):   # a wall of bricks: the burst, bricks that strike each other, mortar and crumbs
            d = lerp(0.35, 1.9, B); n = 6 + int(26 * B); P.add(f'brick.{s}:{t}', mix([(0, 0.8, unit(band(noise(rng, d), 90, geo(2200, 700, B)) * decay(d, d / 5, 0.004))), (0.01, 1, unit(knocks(rng, B, n, 0.75 * d))), (0.05, 0.6, unit(grains(rng, 'step_gravel_1', B, n, geo(1.1, 0.5, B), 0.8 * d)))]))
            P.add(f'plaster.{s}:{t}', mix([(0, 1, unit(band(noise(rng, d), 120, geo(1500, 500, B)) * decay(d, d / 6, 0.003))), (0.02, 0.6, unit(grains(rng, 'step_gravel_2', B, n, geo(1.3, 0.6, B), 0.7 * d))), (0.05, 0.5, unit(band(noise(rng, d), 1500, 7000) * decay(d, d / 3, 0.06)))]))
    a, b = src('crowd_talk_street'), src('crowd_far_hall'); n = min(len(b), 11 * SR); a2 = np.concatenate([circle(a, 0.5)] * 3)[:n]; P.add('murmur', circle(unit(b[:n]) + 0.7 * unit(a2), 0.8), 0)
    m = src('crowd_mob'); n = len(m); hall = rate(m, 0.86)[:n]; hall = np.resize(np.roll(hall, 3 * SR), n); far = band(unit(m) + 0.8 * unit(hall), 200, 3200)
    for i in range(14): x = rate(src(names[rng.integers(len(names))]), rng.uniform(0.85, 1.2))[:int(1.6 * SR)]; x = band(x, 300, 2400); at = rng.integers(0, n - len(x)); far[at:at + len(x)] += rng.uniform(0.15, 0.4) * unit(x)
    P.add('panic', circle(far, 0.8), 0); P.save()
for q in (sys.argv[1] if len(sys.argv) > 1 else 'voices,steps,town').split(','): dict(voices=voices, steps=steps, town=town)[q]()
