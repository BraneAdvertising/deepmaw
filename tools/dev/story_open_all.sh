#!/bin/sh
# openings only, one browser: sh tools/dev/story_open_all.sh TAG ids...
cd "$(dirname "$0")/../.."; mkdir -p tools/dev/out/st; export NODE_PATH=${NODE_PATH:-/opt/node22/lib/node_modules} TAG=$1 PART=${PART:-open} DT=${DT:-2.4}; shift
for c in "$@"; do CH=$c H_PORT=${H_PORT:-8631} node tools/dev/story_shots.js > tools/dev/out/st/log$TAG.$c 2>&1; done
