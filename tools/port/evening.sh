#!/bin/bash
# An evening with friends as a film: bash tools/port/evening.sh <dir>   Two of the programs are drawn side by side (left Ana, the host; right Bo), two more play without a picture.
# Hunted for three, everyone the monster once; the line of Cy is dead for 15 s; the host takes the Maker, then Feast; Di comes in the middle of the Maker and waits at the door; Bo's friends speak. G=dir of the game. Software drawing: about 15 minutes.
if [ "$1" = one ]; then shift; . ~/.dmport/env.sh; [ -f ~/.dmport/lvp.sh ] && . ~/.dmport/lvp.sh; who=$1; how=$2; shift 2; H=$(mktemp -d); K=~/.dmport/play_shaders; U=$H/godot/app_userdata/DEEPMAW; [ -d $K ] && { mkdir -p $U; cp -r $K $U/shader_cache; }
  XDG_DATA_HOME=$H exec timeout ${T:-1500} "$GODOT" $how --path "$G" --audio-driver Dummy game/start.tscn -- --auto --read --quality=low --name=$who --speak "$@" > "$D/$who.txt" 2>&1; fi
D=$(realpath -m "$1"); mkdir -p "$D"; G=$(realpath "${G:-$(dirname "$0")/../../godot}"); ME=$(realpath "$0"); export D G ME T
xvfb-run -a -s "-screen 0 1536x432x24" bash -c 'says() { for i in $(seq ${3:-600}); do grep -qE "$2" "$D/$1.txt" 2>/dev/null && return; sleep 1; done; echo "never: $1 $2"; }
ffmpeg -loglevel error -y -f x11grab -framerate 5 -video_size 1536x432 -i $DISPLAY -c:v libx264 -preset veryfast -crf 26 -pix_fmt yuv420p "$D/evening.mp4" & V=$!
W="--rendering-method forward_plus --resolution 768x432"; bash $ME one Ana "$W --position 0,0" --meet=host --party=Survive --hunted --players=4 --length=20 --wait=3 --matches=2 --next=Maker,Feast --say=6:piano,20:red_car & A=$!; says Ana "while it loads|code "; bash $ME one Bo "$W --position 768,0" --meet=127.0.0.1 --matches=9 --say=9:anvil & B=$!; bash $ME one Cy --headless --meet=127.0.0.1 --matches=9 & C=$!
says Cy "Bo is the monster"; sleep 8; P=$(pgrep -f -- "--name=Cy --speak" | tail -1); kill -STOP $P; sleep 15; kill -CONT $P; says Ana "PARTY host Play seated 3 round 3" 900; bash $ME one Di --headless --meet=127.0.0.1 --matches=9 & E=$!; says Ana "^READS Feast" 900; says Ana "PARTY host Over .*round 4" 600; sleep 12; kill $E $C $B $A; kill -INT $V; wait $V'
ls -la "$D"; grep -hE "xception" "$D"/*.txt | sort | uniq -c
