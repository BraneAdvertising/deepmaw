#!/bin/bash
# Does the sound of a match ever go away? Free Play without a screen, in real time, about a minute and a half, three matches at a time:  bash tools/port/sound/silence.sh
#   beach: the hero stands where it came ashore, noon.  small, large: the test player grows from R 1 to thousands, and from R 800 to a million, by itself.  poison: a sound with a speed that is no number is asked for.
# Listened to is what leaves the master (game/Audio/SoundWatch.cs). FAIL: more than 0.4 s under -56 dBFS, a number that is none, the match does not come to its end (the mixing thread hangs), more than one loud sound in five seconds cut off in its first 40 %, squeals on the beach.
cd "$(dirname "$0")/../../../godot"; . ~/.dmport/env.sh; T=${OUT:-$(mktemp -d)}; mkdir -p $T; S=${SECS:-60}
one() { n=$1; shift; timeout -s KILL $((S + 60)) "$GODOT" --headless --path . game/main.tscn -- --mode=free --noreef --soundlog --soundwatch --soundrec=$T/$n.wav "$@" >$T/$n.log 2>&1; }
one small --bot --r=1 --soundgrow=0.13 --soundfor=$S & A=$!; one large --bot --r=800 --soundgrow=0.12 --soundfor=$S & B=$!
one beach --r=0.4 --hour=12 --soundfor=32; one poison --r=2 --soundpoison=speed --soundfor=18; wait $A $B
python3 -I - $T <<'P'
import re, sys, wave, numpy as np
T, bad = sys.argv[1], 0
def say(ok, s):
    global bad; bad |= not ok; print('PASS ' if ok else 'FAIL ', s)
for n in ('beach', 'small', 'large', 'poison'):
    log = open(f'{T}/{n}.log', errors='replace').read(); m = re.search(r'WATCH Master (\d+) s heard, R ([\d.]+), quiet ([\d.]+) s, longest ([\d.]+) s, not a number (\d+)', log); q = re.search(r'SOUNDS (\d+) s, (\d+) started.*?refused (\d+).*?loud ones cut short (\d+)', log)
    if not m or not q: say(False, f'{n}: the match did not come to its end'); continue
    cut = int(q[4]) / max(1, int(m[1])); gone = len(re.findall('^SOUND GONE', log, re.M)); say(float(m[4]) <= 0.4 and m[5] == '0' and gone == 0 and cut <= 0.2, f'{n}: {m[1]} s up to R {m[2]}, longest silence {m[4]} s, no numbers {m[5]}, {q[2]} sounds, {q[4]} loud ones cut short ({cut:.2f} a second), {q[3]} refused')
def squeals(f):
    """how many of a hundred pictures of 46 ms have a pure tone between 1.7 and 7 kHz, 22 dB over what lies beside it"""
    w = wave.open(f); sr = w.getframerate(); x = np.frombuffer(w.readframes(w.getnframes()), np.int16).reshape(-1, 2).mean(1)[-20 * sr:] / 32768; N = 2048; S = np.array([np.abs(np.fft.rfft(x[i:i + N] * np.hanning(N))) for i in range(0, len(x) - N, N)]); f = np.fft.rfftfreq(N, 1 / sr); S = 20 * np.log10(S[:, (f > 1700) & (f < 7000)] + 1e-7)
    near = np.array([[np.median(r[max(0, k - 20):k + 21]) for k in [r.argmax()]][0] for r in S]); return 100 * np.mean(S.max(1) - near > 22)
try: s = squeals(f'{T}/beach.wav'); say(s < 4, f'beach: {s:.1f} % of the last 20 s with a squeal over the surf')
except FileNotFoundError: say(False, 'beach: no recording')
print('logs and recordings:', T); sys.exit(bad)
P
