# the whole set in two lanes: TAG=before bash tools/dev/skyset.sh [quality] ["mood:weather ..."]; ports 9301, 9302
cd "$(dirname "$0")/../.."; export H_ROOT=${H_ROOT:-$PWD} NODE_PATH=/opt/node22/lib/node_modules Q=${1:-medium}; S=(${2:-day:clear sunset:clear night:clear day:rain night:rain day:storm day:mist sunset:rain}); D=$PWD/tools/dev
lane(){ for ((i=$1;i<${#S[@]};i+=2)); do MOOD=${S[i]%:*} WXM=${S[i]#*:} H_PORT=$((9301+$1)) timeout 400 node $D/skyshots.js; done; }
lane 0 & lane 1 & wait
