#!/bin/bash
# tests, two at a time, in the background: tools/dev/t2.sh weight alive ...  -> tools/test/out/<name>.log, last line "exit N"
cd "$(dirname "$0")/../.."; export NODE_PATH=/opt/node22/lib/node_modules; P=${P:-9460}
for n in "$@"; do rm -f tools/test/out/$n.log; done
printf '%s\n' "$@" | awk -v p=$P '{print p+NR, $1}' | xargs -P ${J:-2} -L 1 bash -c 'H_PORT=$0 timeout ${TO:-900} node tools/test/$1.js > tools/test/out/$1.log 2>&1; echo "exit $?" >> tools/test/out/$1.log'
