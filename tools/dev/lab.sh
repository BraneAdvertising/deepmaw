#!/bin/bash
# an open sea.js page: tools/dev/lab.sh TAG mood weather [R0]   then tools/dev/job.sh TAG name 'await V(0.76, "stand")'
cd "$(dirname "$0")/../.."; export NODE_PATH=/opt/node22/lib/node_modules H_ROOT=${H_ROOT:-$PWD}; rm -rf tools/dev/out/job_$1
JOBS=1 T=0.4 TAG=$1 setsid nohup ${SLOT:-} node tools/dev/sea.js $2 $3 ${4:-0.1}:stand > tools/dev/out/$1.log 2>&1 < /dev/null &
