"""Voices, steps, screams and breaking brick of the Godot version, made only of the CC0 recordings in tools/snd_src/free and of sounds worked out here. Nothing from snd/ goes in.
   python3 tools/port/sound/free.py [voices,steps,town,flesh,loops,life,deep,ends,more,space]    needs numpy, ffmpeg.   -> godot/assets/sound/<pack>.pak + .json, the same form as bake.js
   voices  <monster>.<state>.<size>:<take>, states: mutter (calm), hunt, hurt, die, roar (triumphant); five sizes: R 0.3, 2, 8, 40 in the city, then a giant
   steps   step.<monster>.<size> the weight of the body and what the foot is made of; ground.<sand|grass|street|wet|shallow|rubble>.<size> what it lands on
   flesh   gulp, swallow, bones, grab, and houses that come down: crumble, topple, collapse; crash, carAlarm
   loops   ray, charge, swim, siren, ambulance, airraid; nuke
   town    scream (near by), shriek of a crowd, bricks and plaster falling, beds: murmur, panic
   life    eat.<monster>.<size>, what the finishers sound like, a lamp, a heap of rubble, church, harbour, farm, gardens, pigeons; hospital, cordon and base of chapters 4 to 6
   deep    the old bull, the squid, the nightgape, slaps and spouts; boats, the machine of chapters 7 and 8; doors of houses
   ends    wading ashore, water that runs off, the first foot on sand; the low note under winner and loser; star, hole and the end of everything
   more    helicopter and tank between teeth, the squid's hold, the last blow of a fight, beach guests, sails, headlines, islands that go under
   space   thin air, one's own breath, a radio without a voice, every kind of body that is swallowed"""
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

# ------------------------------------------------------------------------------------------------ flesh and falling houses
def cut(name, a, l): return src(name)[int(a * SR):int((a + l) * SR)]
def rumble(rng, d, f, att): return unit(band(noise(rng, d), 22, f, 1)) * decay(d, d / 3.2, att)
def flesh():
    P = Pack('flesh'); rng = np.random.default_rng(23); G = [(0.05, 0.4), (0.9, 0.4), (1.88, 0.4), (3.7, 0.35), (4.72, 0.4), (6.58, 0.4)]
    for s, B in enumerate(BIG):
        g = lambda k, m=1.0: unit(rate(cut('gulps_wet', *G[k % 6]), geo(1.15, 0.34, B) * m * rng.uniform(0.95, 1.05)))
        for t in range(3): P.add(f'gulp.{s}:{t}', mix([(0, 1, g(2 * t)), (lerp(0.01, 0.08, B), 0.5, unit(thump(rng, B * 0.8, 0.2)))]))
        for t in range(2):
            d = lerp(0.5, 2.2, B); P.add(f'swallow.{s}:{t}', mix([(0, 1, g(t)), (0.28 * d, 1, g(t + 3, 0.8)), (0.55 * d, 0.8, g(t + 1, 0.62)), (0.1 * d, 0.6, unit(rate(cut('beast_slow_growl', 0, 1.2), geo(1.4, 0.5, B)))), (0.5 * d, 0.7, unit(thump(rng, B, 0.2)))]))
        for t in range(3):
            n = 1 + int(4 * B); L = [(0 if i == 0 else rng.uniform(0.05, 0.25 + 0.6 * B), rng.uniform(0.5, 1), unit(rate(cut('bone_crunch_wet', rng.uniform(0, 3.4), 0.5), geo(1.35, 0.5, B) * rng.uniform(0.9, 1.1)))) for i in range(n)]
            for i in range(2 + n): c = rng.uniform(0, 11.2); x = cut('bite_carrot', c, 0.5); a = int(np.argmax(env(x, 8))); L.append((rng.uniform(0, 0.2 + 0.5 * B), rng.uniform(0.4, 0.9), unit(rate(fade(x[max(0, a - 300):a + int(0.12 * SR)], 0.001, 0.05), geo(1.2, 0.36, B) * rng.uniform(0.85, 1.15)))))
            P.add(f'bones.{s}:{t}', mix(L))
            P.add(f'grab.{s}:{t}', mix([(0, 0.8, unit(thump(rng, B, 0.9))), (0.02, 0.9, unit(rate(cut('dog_rage_%d' % (1 + t % 2), 0.25 * t, 0.8), geo(1.3, 0.45, B)))), (0.01, 0.5, unit(band(noise(rng, 0.2), 200, 2400) * decay(0.2, 0.05, 0.01)))]))
        for t in range(3):
            d = lerp(0.6, 3, B); dig = unit(rate(cut('rubble_digger', rng.uniform(0, 17), min(5, d * 1.2)), geo(1.25, 0.55, B)))[:int(d * SR)]; dig = dig * decay(len(dig) / SR + 0.01, d / 2.6, 0.01)[:len(dig)]; n = 5 + int(20 * B)
            P.add(f'crumble.{s}:{t}', mix([(0, 1, unit(dig)), (0, 0.7, rumble(rng, d, geo(500, 170, B), 0.006)), (0.02, 0.6, unit(knocks(rng, B, n, 0.7 * d)))]))
            P.add(f'collapse.{s}:{t}', house(rng, B, lerp(2.6, 6.5, B), t))
        for t in range(2): P.add(f'topple.{s}:{t}', mix([(0, 0.7, unit(rate(cut('metal_groan_gate', 0.3 * t, 1.4), geo(1.2, 0.5, B)))), (lerp(0.15, 0.7, B), 1, house(rng, B * 0.85, lerp(1.2, 3.4, B), t))]))
    for t in range(3): P.add(f'crash:{t}', mix([(0, 1, unit(thump(rng, 0.35, 1))), (0, 0.9, unit(rate(src('can_crush_1' if t % 2 else 'can_crush_2'), 0.42 - 0.05 * t))), (0.02, 0.5, unit(rate(cut('anvil', (0.05, 2.2, 5.55)[t], 0.35), 0.45))), (0.05, 0.55, unit(cut('glass_shatter', 0, 0.9))), (0.3, 0.25, unit(rate(cut('metal_door_creak', 1.5 + t, 0.7), 1.2)))]))
    P.add('carAlarm:0', src('car_alarm')[:int(6.7 * SR)]); P.save()
def house(rng, B, d, t):
    """gives way, comes down in blows, lies in its dust"""
    L = [(0, 0.8, rumble(rng, d, geo(320, 120, B), 0.08 * d))]
    for i in range(3 + int(4 * B)): at = d * (0.03 + 0.5 * rng.random()); L += [(at, rng.uniform(0.5, 1), unit(thump(rng, min(1, B * rng.uniform(0.9, 1.2)), 0.5))), (at, rng.uniform(0.4, 0.8), unit(knocks(rng, B, 6, 0.4)))]
    for i in range(2): x = unit(rate(cut('rubble_digger', rng.uniform(0, 15), 6), geo(1.1, 0.5, B)))[:int(0.8 * d * SR)]; n = len(x); L.append((0.05 + 0.1 * i * d, 0.9, x * np.interp(np.arange(n), [0, 0.12 * n, n], [0.2, 1, 0.02])))
    L.append((0.25 * d, 0.35, unit(band(noise(rng, 0.75 * d), 900, 6000, 1)) * decay(0.75 * d, 0.25 * d, 0.15 * d))); return unit(mix(L))

# ------------------------------------------------------------------------------------------------ loops
def period(x, lo, hi):
    """the length after which a siren repeats itself, by its spectrum"""
    h = 480; n = (len(x) - 2048) // h; S = np.array([np.abs(np.fft.rfft(x[i * h:i * h + 2048] * np.hanning(2048)))[8:160] for i in range(n)]); S /= np.linalg.norm(S, axis=1, keepdims=True) + 1e-9
    c = [(np.mean(np.sum(S[:n - k] * S[k:], axis=1)), k) for k in range(int(lo * SR / h), int(hi * SR / h))]; return max(c)[1] * h / SR
def even(x, ms=900): e = env(x, ms); return x / np.maximum(e, 0.15 * e.max())
def loops():
    P = Pack('loops'); rng = np.random.default_rng(31)
    for name, clip, lo, hi, times in (('siren', 'siren_us_wail', 3.6, 5.4, 2), ('ambulance', 'siren_ambulance', 4.2, 6.2, 2)):
        x = even(src(clip)); p = period(x, lo, hi); n = int(times * p * SR); c = int(0.12 * SR); assert len(x) > n + c, (name, p, len(x) / SR); print(name, 'period', round(p, 2)); P.add(name, circle(x[:n + c], 0.12), 0)
    x = even(src('siren_warning')[:int(15 * SR)], 400); d = 24; u = np.arange(d * SR) / SR; speed = 0.52 + 0.4 * (0.5 - 0.5 * np.cos(2 * np.pi * u / 8)) ** 0.6; loop = circle(x, 1.2); pos = np.cumsum(speed); pos *= round(pos[-1] / len(loop)) * len(loop) / pos[-1]; y = np.interp(np.mod(pos, len(loop)), np.arange(len(loop)), loop); y = y * (0.35 + 0.65 * (speed - 0.52) / 0.4); far = np.roll(y, int(0.31 * SR)) * 0.35 + np.roll(y, int(0.74 * SR)) * 0.2; P.add('airraid', y + band(far, None, 1800), 0)
    d = 6.4; t = np.arange(int((d + 0.4) * SR)) / SR; f = lambda a, w=0: np.mod(np.cumsum(a * (1 + 0.004 * np.sin(2 * np.pi * 5.3 * t + w))) / SR, 1) - 0.5; fire = unit(rate(src('fire_roar'), 0.9))[:len(t)]; hot = unit(rate(src('fire_roar')[5 * SR:], 2.6)); hot = np.resize(hot, len(t))
    core = unit(np.tanh(2.2 * (f(np.full(len(t), 55.0)) + f(np.full(len(t), 55.4), 1) + 0.8 * f(np.full(len(t), 82.5), 2) + 0.5 * f(np.full(len(t), 220.6), 3)))); core = band(core, 40, 1500, 1) + 0.6 * band(core, 700, 1500); arc = unit(band(noise(rng, d + 0.4), 2200, 9000)) * (0.4 + 0.6 * (np.sin(2 * np.pi * 27.5 * t) > 0.2))
    P.add('ray', circle(np.tanh(0.8 * unit(mix([(0, 1, core[:len(t)]), (0, 0.8, fire), (0, 0.7, hot), (0, 0.22, arc[:len(t)])]))), 0.4), 0)
    d = 4; t = np.arange(int((d + 0.3) * SR)) / SR; pul = 0.55 + 0.45 * np.sin(2 * np.pi * 6 * t) ** 2; hum = unit(np.sin(2 * np.pi * 110 * t) + 0.6 * np.sin(2 * np.pi * 165 * t + 1) + 0.35 * np.sin(2 * np.pi * 332 * t) + 0.2 * np.sin(2 * np.pi * 663 * t)); P.add('charge', circle(mix([(0, 1, hum * pul), (0, 0.6, unit(band(noise(rng, d + 0.3), 500, 2600)) * pul), (0, 0.5, unit(src('fire_roar')[:len(t)]))])[:len(t)], 0.3), 0)
    d = 11; n = int(d * SR); sl = unit(np.resize(rate(circle(src('water_sloshes'), 0.4), 0.45), n)); bub = unit(np.resize(rate(circle(src('water_bubbles'), 0.4), 0.5), n)); P.add('swim', circle(band(sl, 90, 4200) + 0.45 * bub + 0.5 * unit(band(noise(rng, d)[:n], 60, 420)) * (0.6 + 0.4 * np.sin(2 * np.pi * np.arange(n) / SR / (d / 9))), 0.6), 0)
    d = 9; b = src('blast_line_charge'); t = np.arange(int(d * SR)) / SR; drop = np.sin(2 * np.pi * np.cumsum(24 + 70 * np.exp(-t / 0.35)) / SR) * np.exp(-t / 1.9); tail = unit(rate(src('fire_roar')[2 * SR:], 0.42))[:len(t)]; tail = tail * np.interp(t[:len(tail)], [0, 0.25, 1.2, d], [0, 1, 0.7, 0]); P.add('nuke:0', np.tanh(1.3 * unit(mix([(0, 1, unit(rate(b, 0.55))), (0.05, 0.8, unit(rate(b, 0.3))), (0, 0.9, drop), (0, 0.55, tail), (1.1, 0.35, rumble(rng, 7, 160, 1.2))])))); P.save()

# ------------------------------------------------------------------------------------------------ life: eating by species, finishers, farms, harbour, gardens, chapters 4 to 6
def tone(d, parts, tc=None): t = np.arange(int(d * SR)) / SR; y = sum(g * np.sin(2 * np.pi * f * t + 1.7 * i) for i, (f, g) in enumerate(parts)); return y * np.exp(-t / tc) if tc else y
def ring(d, f, parts):
    """something struck: partials (ratio, loudness, decay in s)"""
    t = np.arange(int(d * SR)) / SR; return sum(g * np.sin(2 * np.pi * f * r * t + 2.1 * i) * np.exp(-t / tc) for i, (r, g, tc) in enumerate(parts)) * np.minimum(1, t / 0.002)
def buzz(rng, d, f):
    """a wide arc: bursts of noise at twice the mains, that break off and come again"""
    n = int(d * SR); t = np.arange(n) / SR; gate = np.interp(np.arange(n), np.arange(0, n + 900, 900), (rng.random(n // 900 + 2) > 0.25).astype(float)); saw = np.maximum(0, np.sin(2 * np.pi * f * t)) ** 6; return unit(band(rng.standard_normal(n), 1200, 11000)) * (0.25 + saw) * gate + 0.35 * np.sign(np.sin(2 * np.pi * f * t)) * gate
def dense(parts): return drive(mix(parts), 1.3)   # single cracks no higher over the rest than needed: they are to be heard, not to jump
def life():
    P = Pack('life'); rng = np.random.default_rng(41); crumbs = lambda m, l=0.13: (lambda c: unit(rate(fade(src('bite_carrot')[max(0, c - 300):c + int(l * SR)], 0.001, 0.05), m)))((lambda a: a + int(np.argmax(env(src('bite_carrot')[a:a + SR // 2], 8))))(int(rng.uniform(0, 11.2) * SR)))
    wet = lambda k, m: unit(rate(cut('gulps_wet', *[(0.05, 0.4), (0.9, 0.4), (1.88, 0.4), (3.7, 0.35), (4.72, 0.4), (6.58, 0.4)][k % 6]), m)); bone = lambda m: unit(rate(cut('bone_crunch_wet', rng.uniform(0, 3.4), 0.5), m))
    for s, B in enumerate(BIG):
        lo = geo(1.25, 0.42, B); sp = lerp(0.75, 1.9, B)
        for t in range(3):
            j = lambda: rng.uniform(0.92, 1.08)
            # DEEPMAW swallows whole: jaws shut, a gulp of water and flesh, the throat behind it
            P.add(f'eat.deepmaw.{s}:{t}', mix([(0, 0.7, unit(knocks(rng, B, 2, 0.04))), (0.03 * sp, 1, wet(2 * t, lo * j())), (0.05 * sp, 0.55, unit(rate(cut('water_sloshes', 1.1 * t, 0.7), lo * 1.1))), (0.3 * sp, 0.8, wet(2 * t + 1, 0.8 * lo * j())), (0.12 * sp, 0.3, unit(rate(cut('dragon_tube_soft', 0.3 * t, 0.8), lo * 1.2)))]))
            # GORMAUL chews with an open mouth, and grunts
            P.add(f'eat.gormaul.{s}:{t}', dense([x for i in range(3) for x in ((0.27 * sp * i + 0.02 * rng.random(), 1 - 0.18 * i, bone(lo * j())), (0.27 * sp * i + 0.11 * sp, 0.45, wet(i + t, 1.25 * lo * j())))] + [(0.1 * sp, 0.45, unit(rate(cut('dog_burmese_2', 0.1 + 0.3 * t, 0.7), 0.7 * lo)))]))
            # SKRITCH nibbles: many small bites, quicker than one can count
            n = 9 + int(4 * B); P.add(f'eat.skritch.{s}:{t}', dense([(0.075 * lerp(0.8, 1.5, B) * i + 0.02 * rng.random(), rng.uniform(0.5, 1), crumbs(geo(1.5, 0.62, B) * j(), 0.07)) for i in range(n)] + [(0.1 * sp, 0.25, unit(rate(cut('rat_scream_2', 0.35, 0.15), geo(0.42, 0.2, B)))), (0, 0.3, unit(rate(cut('dog_small_growl', 0.4 * t, 0.7), lo)))]))
            # FERROX takes it in: a hatch, rollers that crush, a motor that runs down
            d = 0.9 * sp; tt = np.arange(int(d * SR)) / SR; f = geo(300, 70, B) * (0.5 + 0.9 * np.sin(np.pi * np.minimum(1, tt / d)) ** 0.7); ph = np.cumsum(f) / SR; mot = unit(band((np.mod(ph, 1) - 0.5) + 0.5 * (np.mod(2.01 * ph, 1) - 0.5), 60, 2600)) * np.sin(np.pi * tt / d) ** 0.6
            P.add(f'eat.ferrox.{s}:{t}', mix([(0, 0.6, unit(rate(src('steel_drop')[:int(0.35 * SR)], geo(1.1, 0.4, B) * j()))), (0.04 * sp, 0.55, mot), (0.12 * sp, 0.9, unit(rate(src('can_crush_1' if t % 2 else 'can_crush_2'), geo(0.9, 0.36, B) * j()))[:int(d * SR)]), (0.3 * sp, 0.6, bone(0.8 * lo))]))
            # mouthfuls out of a heap of rubble
            d = lerp(0.6, 2.1, B); dig = unit(rate(cut('rubble_digger', rng.uniform(0, 17), 4), geo(1.35, 0.6, B)))[:int(d * SR)]; m = len(dig); P.add(f'scoop.{s}:{t}', dense([(0, 1, dig * np.interp(np.arange(m), [0, 0.12 * m, 0.45 * m, m], [0, 1, 0.5, 0])), (0.02, 0.6, unit(knocks(rng, B, 4 + int(8 * B), 0.35 * d))), (0.3 * d, 0.5, unit(grains(rng, 'step_gravel_1', B, 3 + int(6 * B), geo(1.1, 0.5, B), 0.6 * d))), (0.4 * d, 0.45, bone(0.9 * lo))]))
        # the burst at the end of FERROX' harvest; GORMAUL heaves somebody up
        d = lerp(0.8, 2.4, B); P.add(f'burst.{s}:0', mix([(0, 1, unit(buzz(rng, 0.5 * d, 100)) * decay(0.5 * d, 0.14 * d, 0.001)), (0, 0.8, unit(thump(rng, B, 0.7))), (0.02, 0.5, unit(ring(d, geo(420, 120, B), [(1, 1, 0.3 * d), (1.5, .6, 0.22 * d), (2.76, .4, 0.12 * d)]))), (0.1 * d, 0.5, unit(rate(src('arc_sparks')[int(1.6 * SR):int(3.4 * SR)], geo(1.2, 0.7, B))))]))
        for t in range(2): P.add(f'heave.{s}:{t}', mix([(0, 1, unit(rate(cut('beast_bear_roar', 0.1 + t, 1.0), (geo(1.5, 0.62, B)), geo(1.9, 0.8, B)))), (0.05, 0.5, unit(rate(cut('beast_slow_growl', 0, 1.1), geo(1.5, 0.7, B)))), (0.1, 0.25, bone(0.7 * lo))]))
    # two that have their jaws in each other: growls through closed teeth, bone on bone, feet that slip
    d = 5.2; n = int(d * SR); L = [(0, 0.8, unit(np.resize(rate(circle(src('dog_rage_2'), 0.25), 0.62), n))), (0, 0.6, unit(np.resize(rate(circle(src('beast_lion_low'), 0.1), 0.6), n))), (0, 0.35, unit(np.resize(rate(circle(src('dog_small_growl'), 0.2), 0.5), n)))]
    for i in range(11): L.append((rng.uniform(0, d - 1.3), rng.uniform(0.25, 0.7), bone(rng.uniform(0.5, 0.8))))
    L = [(a, g, x[:n - int(a * SR)]) for a, g, x in L]; P.add('struggle', circle(unit(mix(L)) * (0.75 + 0.25 * np.sin(2 * np.pi * np.arange(n) / SR / 1.3)), 0.4), 0)
    # gnawing without a break
    d = 4.4; L = [(i * 0.105 + 0.03 * rng.random(), rng.uniform(0.35, 1) * (0.25 if i % 14 > 10 else 1), crumbs(rng.uniform(0.7, 1.0), 0.09)) for i in range(40)] + [(0, 0.35, unit(np.resize(rate(circle(src('dog_small_growl'), 0.2), 0.8), int(d * SR))))]; n = int(d * SR); P.add('gnaw', circle(drive(mix([(a, g, x[:max(1, n - int(a * SR))]) for a, g, x in L if a < d - 0.05])[:n], 1.3), 0.2), 0)
    # the strength burnt out of somebody: an arc that holds on, and a hum in the chest
    d = 4; n = int(d * SR); t = np.arange(n) / SR; P.add('harvest', circle(unit(mix([(0, 0.7, unit(buzz(rng, d, 100))[:n]), (0, 0.5, unit(np.resize(circle(src('arc_sparks')[int(1.55 * SR):int(4.2 * SR)], 0.2), n))), (0, 0.8, unit(sum(np.tanh(3 * np.sin(2 * np.pi * f * t + f)) for f in (50, 100.25, 150.5)))), (0, 0.25, unit(np.sin(2 * np.pi * 820 * t + 3 * np.sin(2 * np.pi * 6 * t))))])), 0.3), 0)
    # a street lamp: the pole snaps, the glass goes, the wires spit
    for t in range(3): P.add(f'lamp:{t}', mix([(0, 0.9, unit(rate(src('steel_drop'), 0.8 + 0.12 * t))), (0, 0.5, unit(rate(cut('metal_door_creak', 1 + t, 0.45), 1.5))), (0.06, 0.6, unit(rate(cut('glass_shatter', 0, 0.8), 1.15 + 0.1 * t))), (0.09, 0.75, unit(buzz(rng, 0.35, 100)) * decay(0.35, 0.12, 0.001)), (0.5 + 0.06 * t, 0.35, unit(src('arc_sparks')[int((1.7 + 0.8 * t) * SR):int((2.1 + 0.8 * t) * SR)]))]))
    # a big bell in a church tower: the strike as recorded, played lower, over the partials of a cast bell of 190 Hz
    st = src('church_bell'); at = [0.13, 2.69, 4.88, 6.95, 8.92, 10.86]
    for t in range(2):
        f = 190; body = ring(7.5, f, [(0.5, .5, 4.2), (1, 1, 3.4), (1.19, .75, 2.3), (1.5, .4, 1.7), (2, .7, 1.5), (2.51, .3, .8), (2.66, .3, .7), (3.01, .3, .6), (4.17, .2, .35)]); P.add(f'bell:{t}', mix([(0, 1, unit(body)), (0, 0.5, unit(rate(st[int((at[5 - 3 * t] - 0.02) * SR):int((at[5 - 3 * t] + 1.85) * SR)], 0.62)))]))
    # the harbour: water and ropes, and a bell on a buoy that the swell rocks
    d = 18; n = int(d * SR); buoy = lambda: ring(2.6, 610 * rng.uniform(0.995, 1.005), [(1, 1, .9), (2.1, .5, .5), (2.9, .35, .3), (5.2, .2, .1)]); L = [(0, 0.9, unit(src('harbour_dock')[:n])), (0, 0.5, unit(np.resize(circle(src('harbour_rigging'), 0.8), n)))] + [(a + rng.uniform(-.3, .3), g, unit(buoy())) for a, g in ((1.2, .3), (2.0, .16), (6.9, .26), (7.6, .12), (12.3, .32), (13.2, .18))]; P.add('dock', circle(mix([(a, g, x[:n - int(a * SR)]) for a, g, x in L]), 1), 0)
    # the crane turns, and a box of steel is set down
    for t in range(2): P.add(f'crane:{t}', mix([(0, 0.5, unit(rate(cut('metal_groan_gate', 0.3 * t, 2.6), 0.62 + 0.1 * t))), (0, 0.35, unit(cut('engine_tracked', 2 + 5 * t, 3.4)) * np.interp(np.arange(int(3.4 * SR)), [0, SR, 2.6 * SR, 3.4 * SR], [0, 1, 1, 0])), (3.0, 1, unit(rate(src('steel_drop'), 0.33))), (3.02, 0.7, unit(thump(rng, 0.6, 0.8))), (3.05, 0.5, unit(rate(src('chain_drop'), 0.5)))]))
    sh = src('farm_sheep'); [P.add(f'sheep:{t}', band(x, 200)) for t, x in enumerate((sh[:int(1.0 * SR)], sh[int(1.4 * SR):int(2.9 * SR)], sh[int(3.25 * SR):], rate(sh[int(1.4 * SR):int(2.9 * SR)], 0.86)))]; [P.add(f'rooster:{t}', src(f'farm_rooster_{t + 1}')) for t in range(2)]
    y = band(src('farm_yard'), 280, 9000); P.add('hens', circle(y, 1.5), 0)
    g, w = src('birds_garden'), src('birds_sparrows'); n = 22 * SR; L = [(0, 1, unit(g)), (13.5, 0.55, unit(rate(g[:int(3 * SR)], 0.84))), (17.2, 0.4, unit(rate(g[int(8.8 * SR):int(12 * SR)], 1.12)))] + [(a, v, unit(rate(w, q))) for a, v, q in ((3.1, .5, 1), (6.0, .35, .93), (12.6, .4, 1.06), (15.4, .3, .9), (19.0, .5, 1))]; P.add('garden', circle(np.concatenate([mix(L), np.zeros(n)])[:n] + 0.004 * band(noise(rng, 22), 2000, 7000), 1), 0)
    dg = band(src('dog_street'), 260, 7000); [P.add(f'dog:{t}', dg[int(a * SR):int((a + l) * SR)]) for t, (a, l) in enumerate(((0, 1.8), (2.95, 1.6), (5.6, 1.5), (7.5, 1.2)))]
    # a flock goes up: wings that clap together, each bird at its own beat
    for t in range(3):
        L = [(0, 0.6, band(src('pigeons_wings')[int((6.05 + 0.1 * t) * SR):int(9 * SR)], 450) * decay(2.95 - 0.1 * t, 1.1, 0.01)[:int(9 * SR) - int((6.05 + 0.1 * t) * SR)])]
        for b in range(11):
            at0, beat = 0.25 * rng.random(), rng.uniform(0.095, 0.13); L += [(at0 + i * beat, 0.5 * np.exp(-i * beat / 0.9) * rng.uniform(0.6, 1), unit(band(noise(rng, 0.06), rng.uniform(500, 900), rng.uniform(2500, 5000)) * decay(0.06, 0.012, 0.004))) for i in range(16)]
        P.add(f'pigeons:{t}', mix(L))
    # chapters 4 to 6
    for t in range(3): x = unit(src('arc_sparks')[int((1.6 + 0.5 * t) * SR):int((2.3 + 0.5 * t) * SR)]); P.add(f'taser:{t}', mix([(0, 1, unit(buzz(rng, 0.62, 19 * 2)) * decay(0.62, 0.4, 0.001)), (0, 0.7, x), (0, 0.5, unit(knocks(rng, 0.1, 1, 0.01)))]))
    chime = lambda f, d=0.55: ring(d, f, [(1, 1, .3), (2, .35, .16), (3, .12, .08)]); n = int(3.2 * SR); P.add('codeblack', np.concatenate([mix([(0, 1, chime(988)), (0.22, 1, chime(784)), (0.44, 1, chime(988)), (0.66, 1, chime(784, 0.9))]), np.zeros(n)])[:n], 0)
    n = 6 * SR; t = np.arange(n) / SR; beeps = np.zeros(n)   # a ward: air, a monitor at 70 a minute, another far off
    for f, per, g, off in ((960, 6 / 7, 1, 0), (840, 1.0, 0.35, 0.41)):
        k = 0
        while off + k * per < 5.8: b = tone(0.09, [(f, 1), (2 * f, .15)]); b *= np.sin(np.linspace(0, np.pi, len(b))) ** 0.4; i = int((off + k * per) * SR); beeps[i:i + len(b)] += g * b; k += 1
    air = unit(band(noise(rng, 6.5), 90, 700, 1)); P.add('ward', 0.8 * beeps + 0.22 * circle(air, 0.5)[:n] + 0.05 * np.sin(2 * np.pi * 100 * t), 0)
    n = int(2.4 * SR); t = np.arange(n) / SR; ph = np.cumsum(430 + 30 * np.minimum(1, t / 0.12)) / SR; horn = unit(band(np.sign(np.sin(2 * np.pi * ph)) + 0.6 * np.sin(2 * np.pi * 2.02 * ph), 320, 2600)) * np.clip(t / 0.03, 0, 1) * np.clip((1.25 - t) / 0.06, 0, 1); far = np.roll(horn, int(0.23 * SR)) * 0.3 + np.roll(horn, int(0.51 * SR)) * 0.14; P.add('klaxon', horn + band(far, None, 1500), 0)
    for t in range(4):   # a rifle: the crack, the body of the shot, its echo from the houses
        d = 0.9; P.add(f'rifle:{t}', mix([(0, 1, band(noise(rng, 0.05), 900, 12000) * decay(0.05, 0.006, 0.0002)), (0, 0.8, unit(band(noise(rng, 0.3), 110, 900) * decay(0.3, 0.035, 0.0006))), (0.0, 0.5, unit(rate(src('gun_tank_dry'), 2.6 + 0.15 * t))[:int(0.4 * SR)]), (0.05, 0.16, unit(band(noise(rng, d), 200, 2400) * decay(d, 0.22, 0.03)))]))
    for t in range(3): P.add(f'fence:{t}', mix([(0, 1, unit(rate(src('chain_drop'), 0.8 - 0.1 * t))), (0.03, 0.7, unit(rate(src('steel_drop'), 0.7 + 0.1 * t))), (0.12, 0.5, unit(rate(src('chain_drop'), 0.55 + 0.05 * t))), (0, 0.35, unit(rate(cut('metal_door_creak', 1.2 * t, 0.9), 0.8)))]))
    d = 4; n = int(d * SR); L = [(0, 0.8, unit(np.resize(circle(src('engine_tracked')[2 * SR:7 * SR], 0.4), n))), (0, 0.7, unit(np.resize(rate(circle(src('metal_groan_gate'), 0.4), 0.5), n)))] + [(i * 0.33, 0.45, unit(rate(src('steel_drop')[:int(0.3 * SR)], 0.45 + 0.05 * (i % 3)))) for i in range(11)]; P.add('doors', circle(mix([(a, g, x[:n - int(a * SR)]) for a, g, x in L]), 0.3), 0); P.save()

# ------------------------------------------------------------------------------------------------ deep: the open sea, chapter 7 and 8, doors
def sweep(d, pts, harm, vib=0.0, seed=0):
    """a voice drawn as a line of pitch: [(second, Hz)], harmonics (loudness)"""
    t = np.arange(int(d * SR)) / SR; f = np.exp(np.interp(t, [a for a, _ in pts], [np.log(b) for _, b in pts])) * (1 + vib * np.sin(2 * np.pi * 5.1 * t + seed)); ph = np.cumsum(f) / SR; return sum(g * np.sin(2 * np.pi * (i + 1) * ph + i * seed) for i, g in enumerate(harm)) * np.interp(t, [0, 0.12 * d, 0.8 * d, d], [0, 1, 0.8, 0])
def far(x, wet=0.5):
    """the long echo of the open deep"""
    o = np.concatenate([x, np.zeros(int(2.2 * SR))]); y = o.copy()
    for a, g in ((0.31, .5), (0.67, .38), (1.13, .26), (1.71, .16)): k = int(a * SR); y[k:] += wet * g * band(o[:-k], None, 900)
    return y
def deep():
    P = Pack('deep'); rng = np.random.default_rng(53)
    # the old bull: a groan that one feels, and the clicks with which it looks at what it hunts
    for t in range(2):
        d = 3.4 + 0.6 * t; body = unit(sweep(d, [(0, 74), (0.35 * d, 96 + 8 * t), (d, 41)], [1, .7, .5, .35, .22, .12], 0.012, 2 + t)); rough = body * (0.65 + 0.35 * np.sin(2 * np.pi * np.cumsum(np.interp(np.arange(len(body)), [0, len(body)], [31, 17])) / SR)); L = [(0, 1, rough), (0.1, 0.6, unit(rate(cut('beast_slow_growl', 0, 1.2), 0.42 - 0.05 * t))), (0, 0.35, unit(rate(cut('metal_groan_gate', 0.3, 2), 0.36)))]
        for i in range(9 + 4 * t):
            c = unit(band(noise(rng, 0.03), 700, 6000) * decay(0.03, 0.0035, 0.0002)); at = 0.25 + i * (0.19 if t == 0 else 0.26 * 0.93 ** i); L += [(at, 0.28, c), (at + 0.005, 0.14, c)]
        P.add(f'bull.call:{t}', far(mix(L), 0.3))
        air = noise(rng, 1.9); n = len(air); P.add(f'spout:{t}', mix([(0, 1, unit(band(air, 260 - 60 * t, 5200)) * np.interp(np.arange(n), [0, 0.03 * n, 0.3 * n, n], [0, 1, 0.45, 0])), (0, 0.55, unit(band(noise(rng, 0.7), 60, 320)) * decay(0.7, 0.2, 0.01)), (0.9, 0.4, unit(rate(src('splash_bucket')[int(0.5 * SR):], 0.85)))]))
        # the squid rears: water runs off its arms, and a throat without a voice
        g = src('drain_gurgle'); P.add(f'squid.rasp:{t}', mix([(0, 0.9, unit(rate(g[int((0.3 + 4.6 * t) * SR):int((3.0 + 4.6 * t) * SR)], 0.6))), (0.1, 0.8, unit(rate(cut('cat_growl', 0, 2.5), 0.4))), (0, 0.6, unit(rate(src('splash_bucket')[int(0.4 * SR):], 0.62))), (0.3, 0.35, unit(clicks(rng, 7, 1.1, 1300, 0.03)))]))
        P.add(f'gape.call:{t}', far(mix([(0, 1, unit(rate(cut('dragon_tube_3', 0, 2.4), 0.36 + 0.05 * t))), (0.1, 0.7, unit(sweep(4.2, [(0, 38), (1.2, 52), (4.2, 27)], [1, .8, .6, .4, .3], 0.02, t))), (2.0, 0.3, unit(clicks(rng, 12, 1.6, 420, 0.05)))]), 0.4))
    for s, B in enumerate(BIG):
        for t in range(2):   # an arm or a tail comes down flat: the crack of the skin, the body behind it, the water that falls back
            P.add(f'slap.{s}:{t}', mix([(0, 1, unit(band(noise(rng, 0.25), geo(900, 260, B), geo(9000, 4200, B)) * decay(0.25, lerp(0.008, 0.04, B), 0.0006))), (0.002, 1, unit(thump(rng, B, 0.6))), (0.01, 0.9, unit(rate(src('splash_dunk'), geo(1.3, 0.5, B)))), (lerp(0.05, 0.3, B), 0.8, unit(rate(src('splash_bucket')[int((0.1 + 0.4 * t) * SR):], geo(1.25, 0.45, B))))]))
    # calls out of the deep, far off
    for t, line in enumerate(([(0, 210), (0.9, 330), (1.6, 250), (2.6, 120)], [(0, 480), (0.5, 300), (1.4, 290), (2.0, 520)], [(0, 95), (1.5, 150), (3.0, 88)])): d = line[-1][0]; P.add(f'whalesong:{t}', far(unit(band(sweep(d, line, [1, .5, .28, .12], 0.006, t), 60, 1800)), 1.0))
    for t in range(3):   # a boat between jaws: the hull takes the blow, planks and ribs go, the sea runs in
        a = (0.3, 5.4, 9.0)[t]; L = [(0, 1, unit(rate(cut('hull_knock', a, 0.9), 0.55))), (0.02, 0.8, unit(rate(src('wood_crack_2'), 0.6 + 0.1 * t))), (0.25, 0.5, unit(rate(cut('metal_groan_gate', 0.4 * t, 1.3), 0.8))), (0.4, 0.6, unit(rate(src('splash_bucket'), 0.7))), (0.6, 0.35, unit(rate(cut('drain_gurgle', 1 + 2 * t, 1.6), 0.7)))] + [(0.08 + 0.13 * i + 0.05 * rng.random(), rng.uniform(0.4, 0.8), unit(rate(src('wood_crack_1'), rng.uniform(0.4, 0.75)))) for i in range(5)]; P.add(f'hull:{t}', drive(mix(L), 1.2))
    P.add('boat', circle(src('boat_diesel')[:19 * SR], 1), 0); P.add('horn.ferry:0', src('horn_ferry')); P.add('horn.ferry:1', rate(src('horn_ferry'), 1.32))
    # the machine: a slow engine in a chest, pumps, plates that rub
    d = 8; n = int(d * SR); t = np.arange(n) / SR; pump = unit(band(noise(rng, d), 200, 1300)) * np.maximum(0, np.sin(2 * np.pi * 0.75 * t)) ** 3; P.add('machine', circle(mix([(0, 1, unit(np.resize(rate(circle(src('engine_tracked')[int(1.5 * SR):int(9 * SR)], 0.5), 0.62), n))), (0, 0.5, unit(sum(np.tanh(2 * np.sin(2 * np.pi * f * t)) for f in (36, 54.2, 72.3)))), (0, 0.35, pump), (0, 0.2, unit(np.resize(rate(circle(src('metal_groan_gate'), 0.3), 0.33), n)))]), 0.6), 0)
    a = lambda f, l: tone(l, [(f, 1), (2 * f, .5), (3 * f, .3), (5 * f, .12)]) * np.sin(np.linspace(0, np.pi, int(l * SR))) ** 0.25; P.add('lockon:0', mix([(0, 1, a(311, .16)), (0.21, 1, a(311, .16)), (0.42, 1, a(466, .5)), (0, 0.7, unit(rate(cut('machine_stomp', 0, 1.2), 0.8)))]))
    d = 5; n = int(d * SR); t = np.arange(n) / SR; run = np.interp(t, [0, 1.8, 2.6, 5], [1, 0.45, 0.9, 1]); ph = np.cumsum(58 * run) / SR; gate = np.interp(np.arange(n), np.arange(0, n + 4000, 4000), (rng.random(n // 4000 + 1) > 0.55).astype(float)); P.add('shorted', circle(mix([(0, 0.7, unit(band(np.mod(ph, 1) - 0.5, 30, 900))), (0, 0.9, unit(np.resize(src('arc_sparks')[int(1.5 * SR):], n)) * gate), (0, 0.5, unit(buzz(rng, d, 100))[:n] * gate)]), 0.3), 0)
    b = src('water_bubbles'); P.add('dive:0', mix([(0, 1, unit(rate(src('splash_dunk'), 0.7))), (0.25, 0.8, unit(rate(b[:3 * SR], 0.8)) * np.linspace(1, 0, int(3 * SR / 0.8))[:len(rate(b[:3 * SR], 0.8))]), (0.05, 0.5, unit(band(noise(rng, 1.4), 60, 420)) * decay(1.4, 0.4, 0.05))])); P.add('dive:1', mix([(0, 1, unit(rate(src('splash_dunk'), 0.6))), (0.2, 0.8, fade(unit(rate(b[4 * SR:7 * SR], 0.7)), 0.05, 2.5))]))
    beat = lambda g: g * band(np.sin(2 * np.pi * np.cumsum(38 + 40 * np.exp(-np.arange(int(0.3 * SR)) / SR / 0.03)) / SR) * decay(0.3, 0.07, 0.006), 30, 400); n = int(0.95 * SR); P.add('heart', np.concatenate([mix([(0.02, 1, beat(1)), (0.3, 1, beat(0.65))]), np.zeros(n)])[:n], 0)
    # doors of houses
    for t in range(4): x = src('door_slam_1') if t % 2 else src('door_slam_2'); P.add(f'door.slam:{t}', mix([(0, 1, unit(rate(x, (1, 1, .86, .9)[t]))), (0, 0.4, unit(thump(rng, 0.25, 0.8))), (0.09, 0.25, unit(clicks(rng, 2, 0.05, 2400, 0.012)))]))
    c = src('door_creak'); P.add('door.open:0', mix([(0, 0.8, unit(clicks(rng, 2, 0.06, 2100, 0.012))), (0.08, 0.5, unit(rate(c[int(0.05 * SR):int(0.75 * SR)], 1.25)))])); P.add('door.open:1', mix([(0, 0.8, unit(clicks(rng, 2, 0.05, 1800, 0.012))), (0.08, 0.5, unit(rate(c[int(1.0 * SR):int(1.9 * SR)], 1.4)))]))
    for t in range(3): P.add(f'door.burst:{t}', mix([(0, 1, unit(rate(src('door_slam_1'), 0.85 + 0.07 * t))), (0, 0.8, unit(rate(src('wood_crack_2'), 0.8 + 0.12 * t))), (0.05, 0.5, unit(rate(src('wood_crack_1'), 0.7 + 0.1 * t))), (0.15, 0.3, unit(knocks(rng, 0.25, 5, 0.35)))]))
    P.save()

# ------------------------------------------------------------------------------------------------ first and last: monsters come out of the sea, the last swallow, the way of the star
KEYS = {'end.mus_small': 62, 'end.mus_big': 48, 'end.mus_survival': 49, 'end.mus_space': 44}   # as in music.py
def ends():
    P = Pack('ends'); rng = np.random.default_rng(67); surf = src('amb_surf')
    # the sea breaks on a body that wades: short waves against something that does not give way, and foam drawn past it
    d = 9; n = int(d * SR); t = np.arange(n) / SR; s = unit(np.resize(circle(rate(surf[2 * SR:], 1.25), 1), n)); slosh = unit(np.resize(rate(circle(src('water_sloshes'), 0.4), 0.62), n)); L = [(0, 0.8, s), (0, 0.9, slosh * (0.6 + 0.4 * np.sin(2 * np.pi * t / 1.5)))]
    for i in range(6): a = 0.2 + 1.45 * i + 0.2 * rng.random(); x = unit(rate(src('splash_bucket')[int(0.1 * SR):], 0.6 + 0.12 * rng.random())); L.append((a, rng.uniform(0.35, 0.6), x[:max(1, n - int(a * SR))]))
    P.add('breakers', circle(mix([(a, g, x[:n - int(a * SR)]) for a, g, x in L]), 0.8), 0)
    # out of the water: sheets of it fall, then strings, then drops
    for q in range(2): d = 5.5; n = int(d * SR); x = unit(np.resize(circle(src('drain_gurgle')[int(4.5 * SR):], 0.3), n)); f = np.linspace(0, 1, n); drops = [(0.5 + 4.6 * (i / 60) ** 0.8, 0.5 * rng.uniform(0.3, 1), unit(band(noise(rng, 0.04), 900, 5200) * decay(0.04, 0.006, 0.001))) for i in range(60)]; P.add(f'runoff:{q}', mix([(0, 1, unit(rate(src('splash_bucket'), 0.55 + 0.1 * q))), (0, 0.8, unit(band(noise(rng, d), 700, 8000)) * np.exp(-f * 5)), (0, 0.5, x * np.exp(-f * 3)), *drops]))
    for s_, B in enumerate(BIG):   # the first foot on wet sand: it sinks in, squeezes the water out, and lets go
        for q in range(2): P.add(f'wetsand.{s_}:{q}', mix([(0, 1, unit(thump(rng, B, 0.25))), (0.01, 0.8, unit(grains(rng, 'step_sand', B, 2 + int(5 * B), geo(0.95, 0.4, B), lerp(0.04, 0.4, B)))), (0.02, 0.7, unit(band(noise(rng, 0.3 + B), geo(500, 160, B), geo(4200, 1700, B)) * decay(0.3 + B, lerp(0.06, 0.3, B), lerp(0.01, 0.08, B)))), (lerp(0.12, 0.5, B), 0.4, unit(rate(cut('gulps_wet', 1.88, 0.4), geo(0.9, 0.35, B))))]))
    # a low note that is held, in the key of the track: under the winner rising out of the fifth, under the loser sinking
    for name, k in KEYS.items():
        f = 440 * 2 ** ((k - 69) / 12)
        while f > 62: f /= 2
        while f < 36: f *= 2
        for won in (True, False):
            d = 7.5; n = int(d * SR); t = np.arange(n) / SR; bend = np.ones(n) if won else np.interp(t, [0, 2.2, 4.5, d], [1, 1, 0.9439, 0.9439]); voice = lambda r, w: np.sum([np.sin(2 * np.pi * h * np.cumsum(f * r * bend * (1 + 0.0012 * np.sin(2 * np.pi * (0.7 + 0.13 * h) * t + w + h))) / SR) / h ** 1.15 for h in range(1, 13)], axis=0)
            y = voice(1, 0) + 0.8 * voice(1.003, 1.7) + (0.55 * voice(1.5, 3) if won else 0.4 * voice(1.1892, 3)) + 0.5 * voice(0.5, 5); x = np.tanh(0.7 * unit(band(y, 24, 900 if won else 480))); x *= np.interp(t, [0, 0.9, 4.2, d], [0, 1, 0.85, 0]) ** 1.3; drum = unit(np.sin(2 * np.pi * np.cumsum(f + 60 * np.exp(-t / 0.05)) / SR) * np.exp(-t / 0.7)); P.add(f'{name}.{"won" if won else "lost"}', 0.8 * unit(x) + 0.6 * drum)
    # the way of the star
    d = 6; n = int(d * SR); t = np.arange(n) / SR; fire = unit(np.resize(circle(rate(src('fire_roar'), 0.6), 0.5), n)); P.add('ignite', circle(mix([(0, 1, fire), (0, 0.7, unit(sum(np.sin(2 * np.pi * g * t * (1 + 0.0006 * i) + i) for i, g in enumerate((55, 82.5, 110, 165, 220, 277.2)))) * (0.75 + 0.25 * np.sin(2 * np.pi * t / 2)))]), 0.4), 0)
    d = 10; n = int(d * SR); t = np.arange(n) / SR; wash = np.sin(2 * np.pi * t / 5) ** 2; P.add('hole', circle(mix([(0, 1, unit(sum(np.sin(2 * np.pi * g * t + 2 * i) for i, g in enumerate((27.5, 27.9, 41.2, 55.1, 58.3))))), (0, 0.6, unit(band(noise(rng, d), 40, 210)) * (0.4 + 0.6 * wash)), (0, 0.25, unit(band(noise(rng, d), 300, 1100)) * (0.2 + 0.8 * (1 - wash)))]), 0.8), 0)
    d = 5; n = int(d * SR); u = np.linspace(0, 1, n); P.add('gone:0', mix([(0, 1, unit(band(noise(rng, d), 60, 5000)) * u ** 3 * (u < 0.985)), (0, 0.9, unit(np.sin(2 * np.pi * np.cumsum(30 + 260 * u ** 3) / SR)) * u ** 2 * (u < 0.985))]), None); P.save()

# ------------------------------------------------------------------------------------------------ more: machines between teeth, the squid's hold, the last blow, beach, headlines, islands that go under
def more():
    P = Pack('more'); rng = np.random.default_rng(83); heli = src('heli_loop')
    for t in range(2):
        # a helicopter in the mouth: the rotor beats against teeth and stops, the cabin folds, fuel spits, the turbine runs down
        d = 2.6; n = int(d * SR); L = []; a, i = 0.0, 0
        while a < 1.5: L.append((a, 0.9 * (1 - 0.4 * a), unit(mix([(0, 1, unit(rate(src('can_crush_1' if i % 2 else 'can_crush_2')[:int(0.16 * SR)], 0.8 + 0.1 * rng.random()))), (0, 0.8, unit(thump(rng, 0.25, 1)))])))); a += 0.085 * 1.22 ** i; i += 1
        u = np.linspace(0, 1, n); turb = unit(np.sin(2 * np.pi * np.cumsum(2300 * (1 - u) ** 1.6 + 90) / SR) + 0.6 * np.sin(2 * np.pi * np.cumsum(3480 * (1 - u) ** 1.6 + 130) / SR)) * (1 - u) ** 1.2; c = src('crank_squeak'); L += [(0, 0.3, turb), (0.15, 0.7, unit(rate(c[int(1.85 * SR * t):int((1.85 * t + 1.4) * SR)], 0.6))), (0.6, 0.9, unit(rate(cut('metal_groan_gate', 0.5 * t, 1.6), 0.9))), (0.95, 0.8, unit(rate(src('can_crush_2'), 0.42))), (1.2, 0.5, unit(rate(cut('glass_shatter', 0, 0.8), 0.9))), (0, 0.45, unit(rate(heli[:SR], 1.15, 0.5)))]; P.add(f'chew.heli:{t}', drive(mix(L), 1.2))
        # a tank: plates that give way slowly, a track that comes off link by link, shells that go off inside
        L = [(0, 0.9, unit(rate(cut('metal_groan_gate', 0.4 * t, 2.8), 0.55))), (0.1, 0.8, unit(rate(src('can_crush_1'), 0.3))), (0.05, 0.7, unit(rate(src('steel_drop'), 0.5))), (0.9, 0.9, unit(rate(src('can_crush_2'), 0.27))), (0.4, 0.45, unit(rate(c[int(3.6 * SR):int(5.2 * SR)], 0.5)))] + [(0.5 + 0.09 * i + 0.03 * rng.random(), rng.uniform(0.2, 0.5), unit(rate(src('chain_drop')[:int(0.25 * SR)], rng.uniform(0.5, 0.8)))) for i in range(12)] + [(1.15 + 0.23 * i, 0.55, unit(rate(src('gun_tank_dry')[:int(0.5 * SR)], 0.8 + 0.2 * rng.random()))) for i in range(3)]; P.add(f'chew.tank:{t}', drive(mix(L), 1.2))
        # an island goes under: rock that breaks, then the sea that falls into the hole from all sides
        d = 6; n = int(d * SR); g = src('rubble_digger'); w_ = unit(np.resize(rate(circle(src('splash_bucket')[int(0.2 * SR):int(2.4 * SR)], 0.3), 0.4), n)) * np.interp(np.arange(n), [0, 0.8 * SR, 2.2 * SR, n], [0, 0.4, 1, 0]); P.add(f'isle:{t}', mix([(0, 1, house(rng, 0.8, 3.0, t)), (0, 0.6, unit(rate(g[int(3 * t * SR):int((3 * t + 2) * SR)], 0.5))), (0.3, 1, w_), (0.8, 0.8, rumble(rng, 4.5, 90, 1.0))]))
    # the squid holds on: arms that tighten, suckers that let go one by one, skin that is rubbed
    d = 5; n = int(d * SR); L = [(0, 0.7, unit(np.resize(rate(circle(src('drain_gurgle')[int(4.6 * SR):int(9 * SR)], 0.3), 0.55), n))), (0, 0.5, unit(np.resize(rate(circle(src('water_sloshes'), 0.4), 0.5), n)))] + [(rng.uniform(0, d - 0.25), rng.uniform(0.3, 0.9), unit(mix([(0, 1, clicks(rng, 1, 0.01, rng.uniform(350, 900), 0.03)), (0.005, 0.8, unit(rate(cut('gulps_wet', 0.9, 0.14), rng.uniform(0.9, 1.6))))]))) for _ in range(34)]; P.add('coil', circle(drive(mix([(a, g_, x[:max(1, n - int(a * SR))]) for a, g_, x in L])[:n], 1.1), 0.3), 0)
    # the end of a fight: all the air is drawn in, then one blow, and the ground takes the body
    d = 0.7; n = int(d * SR); u = np.linspace(0, 1, n); P.add('drawn:0', unit(band(noise(rng, d)[:n], 90, 2600)) * u ** 2.4 + 0.8 * np.sin(2 * np.pi * np.cumsum(40 + 90 * u ** 2) / SR) * u ** 2)
    for t in range(2): d = 3.2; q = np.arange(int(d * SR)) / SR; P.add(f'lastblow:{t}', np.tanh(1.2 * unit(mix([(0, 1, np.sin(2 * np.pi * np.cumsum(33 + 100 * np.exp(-q / 0.05)) / SR) * np.exp(-q / 0.8)), (0, 0.9, unit(thump(rng, 0.9, 0.9))), (0.01, 0.6, unit(rate(cut('bone_crunch_wet', 0.8 * t, 0.7), 0.5))), (0, 0.5, unit(band(noise(rng, 0.5), 120, 1800)) * decay(0.5, 0.07, 0.001)), (0.08, 0.25, unit(band(noise(rng, 3), 40, 500)) * decay(3, 0.8, 0.05))]))))
    # the beach on a good day: voices far apart and lighter than in a street, somebody splashes, a ball; and sails that wait for wind
    d = 20; n = int(d * SR); talk = unit(np.resize(circle(rate(src('crowd_talk_street'), 1.16), 0.5), n)); hall = unit(np.resize(circle(rate(src('crowd_far_hall'), 1.3), 0.8), n)); L = [(0, 0.45, band(talk, 350, 5000)), (0, 0.5, band(hall, 300, 4200))] + [(rng.uniform(0, d - 1.6), rng.uniform(0.15, 0.45), unit(rate(src('splash_dunk'), rng.uniform(1.0, 1.7)))) for _ in range(9)] + [(a, 0.35, ring(0.25, rng.uniform(190, 240), [(1, 1, .05), (2.3, .5, .02)])) for b in (3.0, 9.5, 15.2) for a in (b, b + 1.3, b + 2.4)]; P.add('beach', circle(mix([(a, g_, x[:n - int(a * SR)]) for a, g_, x in L]), 1.2), 0); P.add('sails', circle(src('harbour_sails'), 1.5), 0)
    pr = src('press_paper'); P.add('press:0', mix([(0, 1, pr[:int(1.35 * SR)]), (0.72, 0.8, pr[:int(0.6 * SR)]), (1.2, 0.6, src('newspaper_open'))])); tw = src('typewriter'); P.add('wire:0', mix([(0, 1, unit(tw[:int(1.5 * SR)])), (1.45, 0.5, unit(src('typewriter_ding')))])); P.save()

# ------------------------------------------------------------------------------------------------ space: chapters 11 to 13. The air gets thin; then only what goes through one's own bones is heard, and the radio
def space():
    P = Pack('space'); rng = np.random.default_rng(97)
    d = 9; n = int(d * SR); t = np.arange(n) / SR; P.add('thinair', circle(mix([(0, 1, unit(band(noise(rng, d), 150, 1600)) * (0.75 + 0.25 * np.sin(2 * np.pi * t / 4.5))), (0, 0.6, unit(band(noise(rng, d), 40, 160))), (0, 0.25, unit(band(noise(rng, d), 2400, 7000)) * (0.6 + 0.4 * np.sin(2 * np.pi * t / 1.8)))]), 0.8), 0)
    d = 6; n = int(d * SR); q = np.arange(n) / SR; P.add('pushoff:0', mix([(0, 1, unit(np.sin(2 * np.pi * np.cumsum(24 + 46 * np.exp(-q / 0.12)) / SR)) * np.exp(-q / 1.6)), (0, 0.8, house(rng, 1, 4, 1)), (0.2, 0.7, unit(band(noise(rng, 5), 60, 1800)) * decay(5, 1.2, 0.25))]))
    # one's own body: slow breath in a great chest, blood
    d = 11; n = int(d * SR); q = np.arange(n) / SR; air = unit(band(noise(rng, d), 90, 700)); phase = q % 5.5; P.add('within', circle(mix([(0, 1, air * (np.exp(-((phase - 1.2) / 0.55) ** 2) + 0.75 * np.exp(-((phase - 3.4) / 0.8) ** 2))), (0, 0.5, unit(np.sin(2 * np.pi * 31 * q) + 0.6 * np.sin(2 * np.pi * 46.5 * q)) * (0.7 + 0.3 * np.sin(2 * np.pi * q / 5.5)))]), 0.4), 0)
    # the radio of whoever still sends: a carrier, two pips, a string of tones, all in hiss; no voice
    for t in range(4):
        d = 3.0 + 0.5 * t; hiss = unit(band(noise(rng, d), 500, 2700)) * 0.22; L = [(0, 1, hiss), (0.1, 0.5, tone(0.22, [(2525, 1)])), (d - 0.4, 0.5, tone(0.22, [(2475, 1)]))]; at = 0.6
        while at < d - 0.8: l = float(rng.choice([0.07, 0.07, 0.2])) if t % 2 else 0.11; L.append((at, 0.42, tone(l, [((740, 880, 990, 660)[int(rng.integers(4))] if t % 2 == 0 else 700, 1)]) * np.hanning(int(l * SR)) ** 0.3)); at += l + (0.09 if t % 2 else 0.05) + (0.2 if rng.random() < 0.2 else 0)
        P.add(f'radio:{t}', band(np.tanh(1.4 * mix(L)), 480, 2900) * np.interp(np.arange(max(len(x) + int(a * SR) for a, g, x in L)), [0, 1500, int((d - 0.02) * SR), int(d * SR)], [0, 1, 1, 0]))
    # bodies that are swallowed
    dig = src('rubble_digger')
    for t in range(3): P.add(f'orb.rock:{t}', drive(mix([(0, 1, unit(knocks(rng, 0.9, 9, 0.5))), (0, 0.8, unit(rate(dig[int((2 + 5 * t) * SR):int((3.2 + 5 * t) * SR)], 0.6)))]), 1.2))
    for t in range(2):
        P.add(f'orb.planet:{t}', drive(mix([(0, 1, house(rng, 1, 3.6, t)), (0.25, 0.8, unit(rate(cut('bone_crunch_wet', 1.2 * t, 1.2), 0.3))), (0.8, 0.7, unit(rate(src('fire_roar')[int(t * SR):int((t + 2) * SR)], 0.5))), (0, 0.8, rumble(rng, 4, 80, 0.05))]), 1.3))
        d = 4.2; n = int(d * SR); u = np.linspace(0, 1, n); P.add(f'orb.gas:{t}', mix([(0, 1, unit(band(noise(rng, d), 70, 900 + 300 * t)) * np.sin(np.pi * u ** 0.6) ** 1.5), (0, 0.7, unit(np.sin(2 * np.pi * np.cumsum(95 - 55 * u) / SR) + 0.5 * np.sin(2 * np.pi * np.cumsum(143 - 80 * u) / SR)) * np.sin(np.pi * u)), (2.9, 0.8, unit(thump(rng, 1, 0.2)))]))
        d = 4.5; n = int(d * SR); u = np.linspace(0, 1, n); f = unit(np.resize(rate(src('fire_roar'), 0.8), n)); P.add(f'orb.star:{t}', mix([(0, 1, f * np.sin(np.pi * np.minimum(1, u * 1.2)) ** 0.8), (0, 0.6, unit(sum(np.sin(2 * np.pi * np.cumsum(g * (1.5 - u)) / SR) for g in (110, 164.8, 220, 331))) * (1 - u) ** 0.7), (3.1, 0.9, unit(thump(rng, 1, 0.15))), (3.15, 0.4, unit(band(noise(rng, 1.3), 1500, 7000)) * decay(1.3, 0.35, 0.02))]))
        d = 5; n = int(d * SR); q = np.arange(n) / SR; sh = sum(np.sin(2 * np.pi * float(rng.uniform(500, 3200)) * q + 6 * rng.random()) * np.exp(-((q - rng.uniform(0.3, 3.5)) / rng.uniform(0.2, 0.7)) ** 2) for _ in range(46)); P.add(f'orb.cloud:{t}', mix([(0, 0.8, unit(sh)), (0, 0.8, unit(band(noise(rng, d), 200, 2200)) * np.sin(np.pi * np.linspace(0, 1, n)) ** 2)]))
        sp = np.linspace(0, 1, n); P.add(f'orb.galaxy:{t}', mix([(0, 0.7, unit(sh) * (0.6 + 0.4 * np.sin(2 * np.pi * np.cumsum(1 + 9 * sp ** 2) / SR))), (0, 0.9, unit(sum(np.sin(2 * np.pi * np.cumsum(g * (1 + 0.6 * sp ** 2)) / SR) for g in (55, 82.4, 110, 138.6))) * np.sin(np.pi * sp ** 1.4)), (3.6, 0.9, unit(thump(rng, 1, 0.1)))]))
    d = 4; n = int(d * SR); u = np.linspace(0, 1, n); P.add('orb.hole:0', mix([(0, 1, unit(np.sin(2 * np.pi * np.cumsum(150 * (1 - u) ** 2 + 22) / SR)) * np.sin(np.pi * u) ** 0.6), (0, 0.4, unit(band(noise(rng, d), 40, 400)) * u ** 2)]))
    P.save()

if __name__ == '__main__':
    for q in (sys.argv[1] if len(sys.argv) > 1 else 'voices,steps,town,flesh,loops,life,deep,ends,more,space').split(','): dict(voices=voices, steps=steps, town=town, flesh=flesh, loops=loops, life=life, deep=deep, ends=ends, more=more, space=space)[q]()
