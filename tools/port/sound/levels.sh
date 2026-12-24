#!/bin/bash
# How loud things are beside each other in the running game: plays Free Play with the test player at four sizes (no screen, real time), and prints a table: median level at the ear in LUFS (how often in SECS) for every sound.
#   bash tools/port/sound/levels.sh        SECS=80  SIZES="1 8 40 300"  OUT=dir keeps logs and recordings
cd "$(dirname "$0")/../../../godot"; . ~/.dmport/env.sh; T=${OUT:-$(mktemp -d)}; mkdir -p $T; S=${SECS:-80}; Z=${SIZES:-1 8 40 300}
for r in $Z; do timeout $((S+90)) "$GODOT" --headless --path . game/main.tscn -- --mode=${MODE:-free} --r=$r --bot --noreef --soundlog --soundfor=$S --soundrec=$T/$r.wav >$T/$r.log 2>&1 & while [ $(jobs -rp | wc -l) -ge 2 ]; do sleep 0.3; done; done; wait
python3 -I - $T $Z <<'P'
import re,sys
T,Z=sys.argv[1],sys.argv[2:]; D={}
for r in Z:
    for l in open(f'{T}/{r}.log',errors='replace'):
        m=re.match(r'(LEVEL|BED) (\S+) (\S+) (\S+) (\S+)',l)
        if m: D.setdefault((m[1],m[2]),{})[r]=(float(m[3]),float(m[4]),float(m[5]))
        if l.startswith(('LIMITER','SOUNDS')): print('R',r,l.strip()[:150])
print('| sound |',' | '.join('R '+r for r in Z),'|\n|---|'+'---|'*len(Z))
for (k,n),v in sorted(D.items()): print('|',n+(' (lasting)' if k=='BED' else ''),'|',' | '.join(f"{v[r][1]:.0f} ({v[r][0]:.0f}{' s' if k=='BED' else ''})" if r in v else '-' for r in Z),'|')
P
#!/bin/bash
# How loud things are beside each other in the running game: plays Free Play with the test player at four sizes (no screen, real time), and prints a table: median level at the ear in LUFS (how often in SECS) for every sound.
#   bash tools/port/sound/levels.sh        SECS=80  SIZES="1 8 40 300"  OUT=dir keeps logs and recordings
cd "$(dirname "$0")/../../../godot"; . ~/.dmport/env.sh; T=${OUT:-$(mktemp -d)}; mkdir -p $T; S=${SECS:-80}; Z=${SIZES:-1 8 40 300}
for r in $Z; do timeout $((S+90)) "$GODOT" --headless --path . game/main.tscn -- --mode=${MODE:-free} --r=$r --bot --noreef --soundlog --soundfor=$S --soundrec=$T/$r.wav >$T/$r.log 2>&1 & while [ $(jobs -rp | wc -l) -ge 2 ]; do sleep 0.3; done; done; wait
python3 -I - $T $Z <<'P'
import re,sys
T,Z=sys.argv[1],sys.argv[2:]; D={}
for r in Z:
    for l in open(f'{T}/{r}.log',errors='replace'):
        m=re.match(r'(LEVEL|BED) (\S+) (\S+) (\S+) (\S+)',l)
        if m: D.setdefault((m[1],m[2]),{})[r]=(float(m[3]),float(m[4]),float(m[5]))
        if l.startswith(('LIMITER','SOUNDS')): print('R',r,l.strip()[:150])
[print('FAIL R',r,'no sound was logged') for r in Z if not any(r in v for v in D.values())]
print('| sound |',' | '.join('R '+r for r in Z),'|\n|---|'+'---|'*len(Z))
for (k,n),v in sorted(D.items()): print('|',n+(' (lasting)' if k=='BED' else ''),'|',' | '.join(f"{v[r][1]:.0f} ({v[r][0]:.0f}{' s' if k=='BED' else ''})" if r in v else '-' for r in Z),'|')
sys.exit(any(not any(r in v for v in D.values()) for r in Z))
P
