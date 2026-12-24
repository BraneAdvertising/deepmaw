#!/bin/bash
# strips of the kaiju lane's scene, three at a time: tools/dev/kshot.sh TAG "bite 8" "sweep 8 back" ...  (act size camera extra)  -> tools/dev/out/k_TAG_<n>.png and one sheet k_TAG.jpg
cd "$(dirname "$0")/../.."; rm -f tools/dev/out/k_$1.jpg; . ~/.dmport/env.sh; dotnet build godot/DEEPMAW.csproj -v q 2>&1 | grep -E " error " && exit 1; O=tools/dev/out; T=$1; shift; rm -f $O/k_${T}_*; i=0; for a in "$@"; do i=$((i+1)); printf '%02d %s\n' $i "$a"; done | xargs -P ${J:-3} -L 1 bash -c 'T=170 SCENE=res://demo/kaiju.tscn bash tools/port/shot.sh '$O/k_${T}_'$0.png --act=$1 --r=${2:-8} --cam=${3:-side} --n='${N:-8}' ${@:4} > '$O/k_${T}_'$0.log 2>&1'
grep -h "rror" $O/k_${T}_*.log | sort | uniq -c | head; python3 tools/dev/stack.py $O/k_$T.jpg ${W:-1800} $O/k_${T}_*.png
