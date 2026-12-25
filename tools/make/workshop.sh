#!/bin/bash
# The workshop: one command for a word or for all things that can be made (docs/THINGS.md, tools/make/README.md).
#   workshop.sh [word|all] [seeds=200] [run=1]   hard checks, then a sheet of pictures of each thing, then the texts for three blind judges
#   workshop.sh score <folder>                   when the judges' answers are there as answers_1.txt .. _3.txt
H=$(cd "$(dirname "$0")" && pwd); G=$H/../../godot; . ~/.dmport/env.sh
[ "$1" = score ] && { python3 "$H/judge.py" score "$2" && echo && python3 "$H/judge.py" table "$2"; exit; }
W=${1:-all}; N=${2:-200}; R=${3:-1}; D=${OUT:-$(mktemp -d /tmp/sheets-XXXX)}; mkdir -p "$D/p" "$D/key"
dotnet build -c Release -v:q "$G/test/make" 2>&1 | grep -E " error " | sort -u | grep . && exit 1
[ "$CHECKS" = 0 ] || dotnet run -c Release --no-build --project "$G/test/make" -- workshop "$W" "$N" "$D/key/measures.tsv" | tee "$D/key/checks.txt"
python3 "$H/judge.py" orders "$W" "$D" "$R" || exit 1
( cd "$G" && dotnet build -v:q 2>&1 | grep -E " error " | sort -u | grep . ) && exit 1
timeout ${T:-1200} xvfb-run -a "$GODOT" --path "$G" --audio-driver Dummy res://demo/studio.tscn -- --shot=x --list="$D/key/list.tsv" --into="$D/p" 2>&1 | grep -E "SHOT|ERROR|rror:" | sort | uniq -c | head
echo "pictures: $D/p ($(ls "$D/p" | wc -l) of $(wc -l < "$D/key/list.tsv")); give say_1.txt, say_2.txt, say_3.txt to three judges that know nothing, write what they say into $D/answers_1.txt .. _3.txt, then: workshop.sh score $D"
