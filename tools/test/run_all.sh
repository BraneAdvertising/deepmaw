#!/usr/bin/env bash
# Regression suite. Needs Node 18+ and Playwright with Chromium (npm i -g playwright && npx playwright install chromium).
# Usage: bash tools/test/run_all.sh        Each line ends in PASS/FAIL; logs go to tools/test/out/.
# Rendering is software, so timings mean nothing: trust error lists and counts.
cd "$(dirname "$0")"; mkdir -p out; export H_PORT=${H_PORT:-8890}; fail=0
run() { local name=$1; shift; if timeout 480 "$@" > out/$name.log 2>&1 && ! grep -qE 'errs \[".|ERRS \[".|FAIL' out/$name.log; then echo "PASS $name"; else echo "FAIL $name (see tools/test/out/$name.log)"; fail=1; fi; }
run smoke   node smoke.js
run combat  node combat.js
run mobile  node mobile.js
run titans  env CH=titans END=0 node chapter.js
run world   env CH=world END=1 node chapter.js
run duel    node duel.js
run audio_leak node audio_leak.js
run audio_stress node audio_stress.js
run audio_distance node audio_distance.js
run nuke    node nuke.js
run kaiju   node kaiju.js
run kaiju_assets node kaiju_assets.js
run seam    node seam.js
run seam_city node seam_city.js
run swim    node swim.js
run dive    node dive.js
run breach  node breach.js
run swim_anim node swim_anim.js
run sealife node sealife.js
run tris    node tris.js
run waterfx node waterfx.js
run units   node units.js
run cheats  node cheats.js
run restart node restart_chunks.js
run combo   node combo.js
run menu    node menu.js
exit $fail
