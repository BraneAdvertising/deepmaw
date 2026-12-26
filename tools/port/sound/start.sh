#!/bin/bash
# Is a match heard from its first moment? Starts Free Play at R 1, 8, 40 and 300 without a screen, in real time, and measures from the moment the loading sheet is gone:  bash tools/port/sound/start.sh [R...]   KIND="--mode=duel" for others
# FAIL: in one of the first three seconds the loudest 0.4 s stays under -36 LUFS, or the first second lies more than 14 LU under the third.
cd "$(dirname "$0")/../../../godot"; . ~/.dmport/env.sh; T=${OUT:-$(mktemp -d)}; mkdir -p $T
one() { timeout 150 "$GODOT" --headless --path . game/main.tscn -- ${KIND:---mode=free} --r=$1 --bot --noreef --soundlog --soundfor=${SECS:-14} --soundrec=$T/start_$1.wav >$T/start_$1.log 2>&1; }
L=${@:-1 8 40 300}; for r in $L; do one $r & while [ $(jobs -rp | wc -l) -ge 2 ]; do sleep 0.3; done; done; wait
python3 -I - $T $L <<'P'
import re, subprocess, sys
bad = 0
for r in sys.argv[2:]:
    log = open(f'{sys.argv[1]}/start_{r}.log', errors='replace').read(); m = re.search(r'SOUND BEGINS at ([\d.]+) s, (\d+) dB', log)
    if not m: print(f'FAIL  R {r}: no line SOUND BEGINS'); bad = 1; continue
    o = subprocess.run(['ffmpeg', '-hide_banner', '-nostats', '-i', f'{sys.argv[1]}/start_{r}.wav', '-af', 'ebur128=metadata=1,ametadata=print:file=-', '-f', 'null', '-'], capture_output=True, text=True).stdout
    M = [float(x) if x != 'nan' else -120 for x in re.findall(r'r128\.M=(\S+)', o)]; a = int(float(m[1]) * 10) + 4; s = [max(M[a + 10 * i:a + 10 * i + 10] or [-120]) for i in range(3)]   # a value looks back 0.4 s
    ok = min(s) > -36 and s[0] > s[2] - 14; bad |= not ok; print(f"{'PASS' if ok else 'FAIL'}  R {r}: covered for {m[1]} s, then in the first three seconds {s[0]:.1f}, {s[1]:.1f}, {s[2]:.1f} LUFS")
sys.exit(bad)
P
