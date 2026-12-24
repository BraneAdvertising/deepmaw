#!/usr/bin/env bash
# Regression suite. Needs Node 18+ and Playwright with Chromium (npm i -g playwright && npx playwright install chromium).
# Usage: bash tools/test/run_all.sh   (JOBS=3 bash tools/test/run_all.sh: three at a time)        Each line ends in PASS/FAIL; logs go to tools/test/out/.
# A test passes only if it printed at least one check that passed: a log without PASS, ok or ALL OK is a FAIL (nothing ran), and so is a run in which no test was started.
# Rendering is software, so timings mean nothing: trust error lists and counts.
cd "$(dirname "$0")"; mkdir -p out; export H_PORT=${H_PORT:-8890}; fail=0
JOBS=${JOBS:-1}; n=0
one() { local name=$1 port=$2 t0=$SECONDS; shift 2; if H_PORT=$port timeout ${T:-480} "$@" > out/$name.log 2>&1 && grep -qE '\bPASS\b|^ *ok\b|^ALL OK' out/$name.log && ! grep -qE 'ALL PASS \(0\)' out/$name.log && ! grep -qE 'errs \[".|ERRS \[".|FAIL|^EXC' out/$name.log; then echo "PASS $name"; else echo "FAIL $name (see tools/test/out/$name.log)"; echo $name >> out/failed.txt; fi; echo "$((SECONDS-t0)) $name" >> out/times.txt; }
: > out/failed.txt; : > out/times.txt   # times.txt: seconds and name of every test
# SHARD=2/4 runs only the second of four parts (for four machines). ONE LINE = ONE TEST.
# JOBS=3 runs three tests at a time, each on its own port (4 cores: not more than 3); what depends on real time (audio_stress) then runs alone at the end.
run() { local name=$1; n=$((n+1)); if [ -n "$SHARD" ] && [ $((n % ${SHARD#*/})) != $((${SHARD%/*} % ${SHARD#*/})) ]; then return; fi; if [ "$JOBS" -gt 1 ]; then if [ "$name" = audio_stress ]; then late=1; return; fi; while [ "$(jobs -rp | wc -l)" -ge "$JOBS" ]; do wait -n; done; T=$(case $name in storywx) echo 2400;; flesh) echo 1500;; *) echo 900;; esac) one "$name" $((H_PORT+n)) "${@:2}" & else T=$(case $name in storywx) echo 2400;; *) echo 1500;; esac) one "$name" $H_PORT "${@:2}"; fi; }
run storywx node story_weather.js
run smoke   node smoke.js
run combat  node combat.js
run melee   node melee.js
run review_fight env PART=fight node review.js
run review_seam env PART=seam node review.js
run review_soot env PART=soot node review.js
run review_late env PART=late node review.js
run review_space env PART=space node review.js
run review_slow env PART=slow node review.js
run review_wet env PART=wet node review.js
run review_crowd env PART=crowd node review.js
run review_hide env PART=hide node review.js
run net_slow node net_slow.js
run body    node body.js
run clinch  node clinch.js
run destruction node destruction.js
run houses  node houses.js
run mobile  node mobile.js
run safari  node safari.js
run titans  env CH=titans END=0 node chapter.js
run world   env CH=world END=1 node chapter.js
run duel    node duel.js
run modes   node modes.js
run audio_leak node audio_leak.js
run audio_stress node audio_stress.js
run audio_distance_city env TIERS=0 node audio_distance.js
run audio_distance_isles env TIERS=2 node audio_distance.js
run sound node sound.js
run raysound node raysound.js
run nuke    node nuke.js
run kaiju   node kaiju.js
run kaiju_assets node kaiju_assets.js
run light   node light.js
run smoke_fire node smoke_fire.js
run smoke_low env Q=low node smoke_fire.js
run bounce  node bounce.js
run surfaces node surfaces.js
run camera  node camera.js
run seam    node seam.js
run seam_city node seam_city.js
run slices  node slices.js
run swim    node swim.js
run dive    node dive.js
run breach  node breach.js
run wet_fight node wet_fight.js
run swim_anim node swim_anim.js
run sealife_medium env QS=medium node sealife.js
run sealife_low env QS=low node sealife.js
run ocean   node ocean.js
run shore   node shore.js
run nature  node nature.js
run tris    node tris.js
run waterfx node waterfx.js
run units   node units.js
run cheats  node cheats.js
run restart node restart_chunks.js
run combo   node combo.js
run menu    node menu.js
run ui      node ui.js
run weight  node weight.js
run gait_1 env R=1 node gait.js
run gait_8 env R=8 node gait.js
run gait_40 env R=40 node gait.js
run moves  node moves.js
run truce   node truce.js
run fight   node fight.js
run speed   node speed.js
run weather node weather.js
run sky     node sky.js
run alive   node alive.js
run look    node look.js
run siege   node siege.js
run fxlook node fxlook.js
run heat node heat.js
run late12 env T=1,2 node late.js
run late35 env T=3,4,5 node late.js
run latech env T=chain,end node late.js
run latemem env T=mem4,mem2 node late.js
run bench node bench.js
run ultra node ultra.js
run ultrarule node ultrarule.js
run skin node skin.js
run flesh node flesh.js
run desktop_menu env PART=menu node desktop.js
run desktop_play env PART=play node desktop.js
run pad node pad.js
run citylife node citylife.js
run places node places.js
run net_fight node net_fight.js
run net_line node net_line.js
run net_world env PART=world node net_world.js
run net_tier env PART=tier node net_world.js
run net_houses node net_houses.js
run net_coop node net_coop.js
run net_again node net_again.js
run net_twice node net_twice.js
run net_mix env TIER=1 node net_mix.js
run net_phone env Q=low,mobile TIER=1 node net_mix.js
run citylife_low env Q=low node citylife.js
run play_1 env PART=1 node play.js
run play_2 env PART=2 node play.js
run quality node quality.js
run spawn node spawn.js
for p in rules fort easier isles fission menu; do run check_$p env PART=$p node check.js; done
run story_open env PART=open node story.js
run story_reel env PART=reel node story.js
run story_beat env PART=beat node story.js
run story_again env PART=again node story.js
run carry_rules env PART=rules node carry.js
run carry_keep env PART=keep node carry.js
run carry_full1 env PART=full FROM=2 TO=7 node carry.js
run carry_full2 env PART=full FROM=8 TO=13 node carry.js
run carry_list env PART=list node carry.js
run carry_1 env PART=life FROM=1 TO=4 node carry.js
run carry_2 env PART=life FROM=4 TO=7 node carry.js
run carry_3 env PART=life FROM=7 TO=9 node carry.js
run carry_4 env PART=life FROM=9 TO=10 node carry.js
run carry_5 env PART=life FROM=10 TO=11 node carry.js
run carry_6 env PART=life FROM=11 TO=13 node carry.js
wait; if [ -n "$late" ]; then one audio_stress $H_PORT node audio_stress.js; fi
[ -s out/failed.txt ] && fail=1
[ -s out/times.txt ] || { echo 'FAIL nothing ran: no test was started'; fail=1; }
exit $fail
