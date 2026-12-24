#!/bin/sh
# the city from above (R 5 to 30), two browsers at once, one sheet. TAG=q1 [H_ROOT=..] [MOOD=night] sh tools/dev/above.sh
export NODE_PATH=${NODE_PATH:-/opt/node22/lib/node_modules}; D=$(dirname "$0"); T=${TAG:-a}
H_PORT=9511 TAG=$T VIEWS=road:12,tower:20,old:7,apts:12 timeout 170 node $D/city_shots.js > $D/out/$T.a.log 2>&1 & A=$!
H_PORT=9512 TAG=$T VIEWS=strip:20,ind:12,harbour:12,park:30 timeout 170 node $D/city_shots.js > $D/out/$T.b.log 2>&1 & B=$!
wait $A $B; tail -n 6 $D/out/$T.a.log $D/out/$T.b.log | grep -v '^$'; cd $D/out && python3 ../sheet.py $T.jpg 2 800 $(ls ${T}_*_*.jpg)
