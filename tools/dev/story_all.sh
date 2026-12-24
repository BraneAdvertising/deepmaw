#!/bin/sh
# pictures of the chapters given (default: all), two browsers at a time. sh tools/dev/story_all.sh [ids]
cd "$(dirname "$0")/../.."; mkdir -p tools/dev/out/st; export NODE_PATH=${NODE_PATH:-/opt/node22/lib/node_modules}
[ $# = 0 ] && set -- spawn beach wanted mercy cordon fort deep fission titans isles world solar horizon
printf '%s\n' "$@" | xargs -P 2 --process-slot-var=SLOT -I{} sh -c 'CH={} H_PORT=$((8611+SLOT)) node tools/dev/story_shots.js > tools/dev/out/st/{}$TAG.log 2>&1'
