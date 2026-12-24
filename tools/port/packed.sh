#!/bin/bash
# Is the packed game whole? bash tools/port/packed.sh   Looks into the packages (our code optimised, build number inside) and runs the self-test in the Linux twin of the Windows build: any error or drawing program built late is a FAIL. About two minutes.
. ~/.dmport/env.sh; cd "$(dirname "$0")/../.."; B=godot/out/build; L=godot/out/packed.log; bad=0; no() { echo "FAIL $*"; bad=1; }
for d in windows linux; do dotnet run --project tools/port/optimised $B/$d || no "$d: code is not optimised"; done
for f in $B/*/data_*/GodotSharp.dll; do grep -q DeepmawKeepsAlive "$f" || no "$f was not repaired (tools/port/keepalive)"; done
timeout ${T:-1500} xvfb-run -a $B/linux/deepmaw.x86_64 --audio-driver Dummy -- --selftest --seconds=${SECS:-1} --quit --size=320x180 --quality=${LEVEL:-low} >$L 2>&1 || no "the self-test did not end by itself"
grep -E "^SELFTEST" $L | cut -c1-260; grep -q "not packed" $L && no "no build number: include_filter in export_presets.cfg"
grep -qE "^ERROR|Exception|is missing" $L && { no "errors in the packed game"; grep -E "^ERROR|Exception|is missing" $L | sort | uniq -c | sort -rn | head -5 | cut -c1-200; }
grep -E "^SELFTEST.*late programs [1-9]" $L >/dev/null && no "drawing programs built in play"
grep -q "SELFTEST done" $L || no "the self-test is not complete"; [ $bad = 0 ] && echo "PACKED PASS"; exit $bad
