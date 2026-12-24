# tests on a frozen copy of HEAD, two at a time: bash tools/dev/snap_test.sh <dir> smoke weather light ...   results: <dir>/res.txt
cd "$(dirname "$0")/../.."; D=$1; shift; rm -rf "$D/t"; mkdir -p "$D/t"; git archive HEAD | tar -x -C "$D/t"; export H_ROOT=$D/t NODE_PATH=/opt/node22/lib/node_modules; : > "$D/res.txt"; git rev-parse --short HEAD >> "$D/res.txt"; n=0; P=${P0:-9330}
one(){ s=$(date +%s); H_PORT=$2 timeout 900 node "$D/t/tools/test/$1.js" > "$D/$1.log" 2>&1; c=$?; grep -qE 'errs \[".|ERRS \[".|FAIL' "$D/$1.log" && c="$c with FAIL"; echo "$1 exit $c $(( $(date +%s)-s )) s" >> "$D/res.txt"; }
for x in "$@"; do n=$((n+1)); while [ "$(jobs -rp | wc -l)" -ge "${JOBS:-2}" ]; do wait -n; done; one $x $((P+n)) & done; wait; cat "$D/res.txt"
