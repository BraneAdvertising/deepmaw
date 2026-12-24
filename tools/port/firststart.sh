#!/bin/bash
# The first start of the packed game when things go wrong (game/Look/Prepared.cs): bash tools/port/firststart.sh   Linux package of game.sh, no window. A full disk needs root (a small tmpfs is mounted).
. ~/.dmport/env.sh; cd "$(dirname "$0")/../.."; W=$(mktemp -d); mkdir $W/game $W/tmp; cp -r godot/out/build/linux/. $W/game; bad=0
trap 'umount $W/full 2>/dev/null; chattr -i $W/shut 2>/dev/null; rm -rf "$W"' EXIT
run() { local d=$1 s=$2; shift 2; XDG_DATA_HOME=$d TMPDIR=${TMPD:-$W/tmp} timeout $s "$W/game/deepmaw.x86_64" --headless --audio-driver Dummy -- --bot --mode=free --r=0.4 --playfor=2 "$@" >$W/log 2>&1; code=$?; }
say() { if [ "$2" = 0 ]; then echo "PASS  $1  $3"; else echo "FAIL  $1  $3"; grep -vE "^ |^$" $W/log | tail -6 | cut -c1-200; bad=1; fi; }
played() { grep -q "^PLAYED" $W/log && ! grep -E "^ERROR: |Exception" $W/log | grep -qvE "Could not create directory|create data dir|open log file"; }   # the engine's own words when it cannot write its log
nothing() { rm -rf $W/tmp/* $W/game/prepared; }

run $W/a 90; played; say "an empty folder" $? "$(grep -o 'PREPARED.*MB' $W/log | head -1)"
run $W/a 60; played && ! grep -q "pictures in" $W/log; say "the second start prepares nothing" $?
truncate -s 1000 $W/a/DEEPMAW-game/pictures-*.pck; run $W/a 90; played && grep -q "pictures in" $W/log; say "a file cut short is made again" $?

for at in 3 9 13; do rm -rf $W/b; XDG_DATA_HOME=$W/b TMPDIR=$W/tmp "$W/game/deepmaw.x86_64" --headless --audio-driver Dummy -- --bot --mode=free --r=0.4 --playfor=2 >$W/log 2>&1 & p=$!; sleep $at; kill -9 $p; wait $p 2>/dev/null; l=$(ls $W/b/DEEPMAW-game 2>/dev/null | grep -c "part"); run $W/b 90; played && [ $(ls $W/b/DEEPMAW-game | grep -c part) = 0 ]; say "killed after $at s, then started again" $? "$l half files before"; done

rm -rf $W/c; XDG_DATA_HOME=$W/c TMPDIR=$W/tmp timeout 60 "$W/game/deepmaw.x86_64" --headless --audio-driver Dummy --quit-after 200 -- >$W/log 2>&1; [ $? = 0 ] && ! grep -qE "Exception|crash" $W/log && ! ls $W/c/DEEPMAW-game | grep -q part; say "closed while it prepares" $?
nothing; if mkdir $W/full && mount -t tmpfs -o size=120m tmpfs $W/full 2>/dev/null; then
  run $W/full 90; played && [ -d $W/game/prepared ]; say "a full disk: beside the game instead" $? "$(grep -o 'NOT PREPARED.*' $W/log | sed 's/.*: //')"
  run $W/full 60; played && ! grep -q "pictures in" $W/log; say "and it is found there at the next start" $?
  nothing; touch $W/game/prepared; TMPD=$W/full run $W/full 12; [ $code = 124 ] && [ $(grep -c "^NOT PREPARED" $W/log) = 3 ] && ! grep -qE "Exception|^ERROR: [^B]" $W/log; say "no place at all: a page that waits, no crash" $? "$(grep -o 'NOT PREPARED.*' $W/log | sed 's/.*: //' | tr '\n' ',')"; rm -f $W/game/prepared
else echo "SKIP  a full disk (no right to mount)"; fi
nothing; mkdir $W/shut; chmod 555 $W/shut; if [ $(id -u) != 0 ] || chattr +i $W/shut 2>/dev/null; then run $W/shut 90; played; say "a folder that may not be written" $? "$(grep -o 'NOT PREPARED.*' $W/log | sed 's/.*: //')"; else echo > $W/file; run $W/file 90; played; say "a folder that cannot be made" $? "$(grep -o 'NOT PREPARED.*' $W/log | sed 's/.*: //')"; fi
[ $bad = 0 ] && echo "FIRST START PASS"; exit $bad
