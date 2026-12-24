#!/bin/bash
# the three sizes at once: TAG=name bash tools/dev/gait.sh  (same variables as gait.js; RS="1 8 40")
cd "$(dirname "$0")/../.."; P=${H_PORT:-9400}; i=0; T=${TAG:-a}
for r in ${RS:-1 8 40}; do i=$((i+1)); TAG=${T}_$r R=$r H_PORT=$((P+i)) node tools/dev/gait.js > tools/dev/out/gait_${T}_$r.log 2>&1 & done; wait; cat tools/dev/out/gait_${T}_*.log
