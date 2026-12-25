#!/bin/bash
# The workshop: one command for a word or for all things that can be made (docs/THINGS.md, tools/make/README.md).
#   workshop.sh [word|word,word|all] [seeds=200] [run=1]   hard checks, then a small picture of each thing in the street, then the texts for blind judges
#   workshop.sh score <folder>                   when the judges' answers are there
H=$(cd "$(dirname "$0")" && pwd); G=$H/../../godot; . ~/.dmport/env.sh
[ "$1" = score ] && { python3 "$H/judge.py" score "$2" && echo && python3 "$H/judge.py" table "$2"; exit; }
W=${1:-all}; N=${2:-200}; R=${3:-1}; D=${OUT:-$(mktemp -d /tmp/sheets-XXXX)}; mkdir -p "$D/key"
dotnet build -c Release -v:q "$G/test/make" 2>&1 | grep -E " error " | sort -u | grep . && exit 1
[ "$CHECKS" = 0 ] || dotnet run -c Release --no-build --project "$G/test/make" -- workshop "$([[ $W == *,* ]] && echo all || echo "$W")" "$N" "$D/key/measures.tsv" | tee "$D/key/checks.txt"
python3 "$H/judge.py" orders "$W" "$D" "$R" || exit 1
( cd "$G" && dotnet build -v:q 2>&1 | grep -E " error " | sort -u | grep . ) && exit 1
bash "$H/known.sh" > /dev/null
timeout ${T:-2400} xvfb-run -a "$GODOT" --path "$G" --audio-driver Dummy res://demo/studio.tscn -- --shot=x --street=1 --list="$D/key/list.tsv" --into="$D" 2>&1 | grep -E "SHOT|ERROR|rror:" | sort | uniq -c | head
while IFS=$'\t' read -r a b; do cp "$D/$a.png" "$D/$b.png"; done < "$D/key/same.tsv"
echo "pictures: $(ls "$D"/name/*.png "$D"/good/*.png 2>/dev/null | wc -l) of $(cat "$D/key/list.tsv" "$D/key/same.tsv" | wc -l) in $D. Take $D/key away, give name_N.txt and good_N.txt each to a judge that knows nothing (one for daily use, three for a milestone), write what they say into name_answers_N.txt and good_answers_N.txt, put key back, then: workshop.sh score $D"
