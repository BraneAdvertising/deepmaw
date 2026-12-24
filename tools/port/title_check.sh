#!/bin/bash
# The packed game stands on its title and does nothing: do pictures still come after a while? bash tools/port/title_check.sh [program] [seconds=80] [starts=2]
# Once the loading in the background had every thread of the engine waiting for the others (Ahead.cs), the title stood still for good and no other check saw it, because they all begin in a match.
# With the software card a living title keeps the processor busy; one that stands still uses a few hundredths of a second in ten.
P=$(realpath "${1:-$(dirname "$0")/../../godot/out/build/linux/deepmaw.x86_64}"); L=$(mktemp); bad=0
for i in $(seq 1 ${3:-2}); do
  timeout $(( ${2:-80} + 60 )) xvfb-run -a -s "-screen 0 640x360x24" "$P" --audio-driver Dummy --resolution 640x360 >"$L" 2>&1 & W=$!; sleep ${2:-80}
  Q=$(for q in $(pgrep -f "^$P"); do echo $q; done | tail -1); T() { awk '{print $14+$15}' /proc/$Q/stat 2>/dev/null || echo 0; }; A=$(T); sleep 10; B=$(T); D=$((B - A))
  if [ -n "$Q" ] && [ $D -gt 150 ]; then echo "TITLE PASS start $i, $D hundredths of a second of work in ten seconds"; else echo "TITLE FAIL start $i: ${Q:+it stands still, }$D hundredths in ten seconds"; tail -4 "$L"; bad=1; fi
  [ -n "$Q" ] && kill $Q; wait $W 2>/dev/null
done; rm -f "$L"; exit $bad
