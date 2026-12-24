#!/bin/bash
# Plays the modes without a screen, in real time, three at a time, and measures what was heard:  bash tools/port/sound/loud.sh [name...]   SECS=40  OUT=dir keeps the recordings
#   whole: LUFS of all of it. loud: its loudest 3 s. jump: the largest step up of a loudest-0.4-s value over everything heard in the 3 s before (LU), and when. peak: dBFS.
cd "$(dirname "$0")/../../../godot"; . ~/.dmport/env.sh; T=${OUT:-$(mktemp -d)}; mkdir -p $T; S=${SECS:-40}
declare -A R=( [duel]="game/main.tscn -- --mode=duel --r=6" [feast]="game/main.tscn -- --mode=feast" [free2]="game/main.tscn -- --mode=free --r=2" [free12]="game/main.tscn -- --mode=free --r=12" [free25]="game/main.tscn -- --mode=free --r=25" [free60]="game/main.tscn -- --mode=free --r=60"
  [free300]="game/main.tscn -- --mode=free --r=300" [land]="game/main.tscn -- --mode=free --r=40000" [space]="game/main.tscn -- --mode=free --r=30000000" [storm]="game/main.tscn -- --mode=free --r=4 --weather=storm" [dive]="game/main.tscn -- --mode=free --r=5 --keys=dive" [survival]="game/start.tscn -- --mode=survival" [beach]="demo/story.tscn -- --chapter=beach --seen" [wanted]="demo/story.tscn -- --chapter=wanted --seen" [mercy]="demo/story.tscn -- --chapter=mercy --seen" [cordon]="demo/story.tscn -- --chapter=cordon --seen" [fort]="demo/story.tscn -- --chapter=fort --seen" [deep]="demo/story.tscn -- --chapter=deep --seen" [fission]="demo/story.tscn -- --chapter=fission --seen" [online]="demo/online_game.tscn -- --host --port=7793 --secs=600" )
one() { timeout $((S+60)) "$GODOT" --headless --path . ${R[$1]} --bot --noreef --soundlog --soundfor=$S --soundrec=$T/$1.wav >$T/$1.log 2>&1; echo "exit $?" >>$T/$1.log; }
for n in ${@:-duel feast free2 free12 free25 free60 free300 land space storm dive survival beach wanted mercy cordon fort deep fission online}; do one $n & while [ $(jobs -rp | wc -l) -ge 3 ]; do sleep 0.3; done; done; wait
python3 -I - $T ${@:-duel feast free2 free12 free25 free60 free300 land space storm dive survival beach wanted mercy cordon fort deep fission online} <<'P'
import sys,subprocess,re
T=sys.argv[1]
for n in sys.argv[2:]:
    log=open(f'{T}/{n}.log',errors='replace').read(); bad=sorted(set(re.findall(r'.*Exception.*|^SCRIPT ERROR.*',log,re.M)))
    o=subprocess.run(['ffmpeg','-hide_banner','-nostats','-i',f'{T}/{n}.wav','-af','ebur128=peak=sample:framelog=verbose:metadata=1,ametadata=print:file=-','-f','null','-'],capture_output=True,text=True)
    M=[float(x) for x in re.findall(r'r128\.M=(\S+)',o.stdout)]; S=[float(x) for x in re.findall(r'r128\.S=(\S+)',o.stdout)]; s=o.stderr[o.stderr.rfind('Summary'):]
    g=lambda k:(re.findall(k+r':\s+(\S+)',s) or ['?'])[0]; j=max([(M[i]-max(M[i-34:i-4]),i/10) for i in range(60,len(M))] or [(0,0)])
    c=re.search(r'SOUNDS (\S+) s, (\d+) started, at most (\d+) at once, thrown out (\d+).*?refused (\d+)',log)
    print(f"{n:9} whole {g('I'):>6}  range {g('LRA'):>5}  loud {max(S or [0]):6.1f}  jump {j[0]:5.1f} at {j[1]:4.1f} s  peak {g('Peak'):>5} | {' '.join(c.groups()) if c else 'NO SOUND LOG'} | {re.findall(r'exit .*',log)[-1:]} {bad[:2]}")
P
[ -n "$OUT" ] || rm -rf "$T"
#!/bin/bash
# Plays the modes without a screen, in real time, three at a time, and measures what was heard:  bash tools/port/sound/loud.sh [name...]   SECS=40  OUT=dir keeps the recordings
#   whole: LUFS of all of it. loud: its loudest 3 s. jump: the largest step up of a loudest-0.4-s value over everything heard in the 3 s before (LU), and when. peak: dBFS.
cd "$(dirname "$0")/../../../godot"; . ~/.dmport/env.sh; T=${OUT:-$(mktemp -d)}; mkdir -p $T; S=${SECS:-40}
declare -A R=( [duel]="game/main.tscn -- --mode=duel --r=6" [feast]="game/main.tscn -- --mode=feast" [free2]="game/main.tscn -- --mode=free --r=2" [free12]="game/main.tscn -- --mode=free --r=12" [free25]="game/main.tscn -- --mode=free --r=25" [free60]="game/main.tscn -- --mode=free --r=60"
  [storm]="game/main.tscn -- --mode=free --r=4 --weather=storm" [dive]="game/main.tscn -- --mode=free --r=5 --keys=dive" [survival]="game/start.tscn -- --mode=survival" [beach]="demo/story.tscn -- --chapter=beach --seen" [wanted]="demo/story.tscn -- --chapter=wanted --seen" [mercy]="demo/story.tscn -- --chapter=mercy --seen" [cordon]="demo/story.tscn -- --chapter=cordon --seen" [fort]="demo/story.tscn -- --chapter=fort --seen" [deep]="demo/story.tscn -- --chapter=deep --seen" [fission]="demo/story.tscn -- --chapter=fission --seen" [online]="demo/online_game.tscn -- --host --port=7793 --secs=600" )
one() { timeout $((S+60)) "$GODOT" --headless --path . ${R[$1]} --bot --noreef --soundlog --soundfor=$S --soundrec=$T/$1.wav >$T/$1.log 2>&1; echo "exit $?" >>$T/$1.log; }
for n in ${@:-duel feast free2 free12 free25 free60 free300 land space storm dive survival beach wanted mercy cordon fort deep fission online}; do one $n & while [ $(jobs -rp | wc -l) -ge 3 ]; do sleep 0.3; done; done; wait
python3 -I - $T ${@:-duel feast free2 free12 free25 free60 free300 land space storm dive survival beach wanted mercy cordon fort deep fission online} <<'P'
import sys,subprocess,re
T=sys.argv[1]; gone=0
for n in sys.argv[2:]:
    log=open(f'{T}/{n}.log',errors='replace').read(); bad=sorted(set(re.findall(r'.*Exception.*|^SCRIPT ERROR.*',log,re.M)))
    o=subprocess.run(['ffmpeg','-hide_banner','-nostats','-i',f'{T}/{n}.wav','-af','ebur128=peak=sample:framelog=verbose:metadata=1,ametadata=print:file=-','-f','null','-'],capture_output=True,text=True)
    M=[float(x) for x in re.findall(r'r128\.M=(\S+)',o.stdout)]; S=[float(x) for x in re.findall(r'r128\.S=(\S+)',o.stdout)]; s=o.stderr[o.stderr.rfind('Summary'):]
    g=lambda k:(re.findall(k+r':\s+(\S+)',s) or ['?'])[0]; j=max([(M[i]-max(M[i-34:i-4]),i/10) for i in range(60,len(M))] or [(0,0)])
    c=re.search(r'SOUNDS (\S+) s, (\d+) started, at most (\d+) at once, thrown out (\d+).*?refused (\d+)',log)
    print(f"{n:9} whole {g('I'):>6}  range {g('LRA'):>5}  loud {max(S or [0]):6.1f}  jump {j[0]:5.1f} at {j[1]:4.1f} s  peak {g('Peak'):>5} | {' '.join(c.groups()) if c else 'FAIL: NO SOUND LOG'} | {re.findall(r'exit .*',log)[-1:]} {bad[:2]}"); gone|=not c
sys.exit(gone)
P
r=$?; [ -n "$OUT" ] || rm -rf "$T"; exit $r
