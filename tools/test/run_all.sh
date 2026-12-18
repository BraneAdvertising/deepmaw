#!/usr/bin/env bash
# Regression suite. Needs Node 18+ and Playwright with Chromium (npm i -g playwright && npx playwright install chromium).
# Usage: bash tools/test/run_all.sh        Each line ends in PASS/FAIL; logs go to tools/test/out/.
# Default rendering is software. On macOS H_METAL=1 tests native GPU rendering instead.
cd "$(dirname "$0")"; mkdir -p out; export H_PORT=${H_PORT:-8890}; fail=0
run() { local name=$1; shift; if timeout 480 "$@" > out/$name.log 2>&1 && ! grep -qE 'errs \[".|ERRS \[".|FAIL' out/$name.log; then echo "PASS $name"; else echo "FAIL $name (see tools/test/out/$name.log)"; fail=1; fi; }
run smoke   node smoke.js
run combat  node combat.js
run mobile  node mobile.js
run titans  env CH=titans END=0 node chapter.js
run world   env CH=world END=1 node chapter.js
run cosmic_guards node cosmic_guards.js
run cosmic  node cosmic.js
run duel    node duel.js
run abyssal node abyssal.js
run topple node topple.js
run audio_leak node audio_leak.js
run audio_stress node audio_stress.js
run nuke    node nuke.js
run kaiju   node kaiju.js
run kaiju_assets node kaiju_assets.js
run seam    node seam.js
run units   node units.js
run cheats  node cheats.js
run restart node restart_chunks.js
exit $fail
