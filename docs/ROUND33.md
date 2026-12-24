# Round 33: rules shared by every lane (cloud sessions)

This file is the lead session's brief for helper sessions that run on their own cloud machine. You work in the normal checkout of your branch, not in a worktree. Where the text says 'your own worktree', read 'your checkout'.

DEEPMAW is a browser kaiju game: three.js r170 vendored in lib/, plain ES modules, no build step. Read AGENTS.md first (EXCEPT its "Where to work" section, which is for the owner's friend: you work on your own branch, named in your brief). The end of docs/AI_LOG.md tells what the last rounds did.

The owner wants the game "closer to a AAA masterpiece" and judges by PICTURES and by feel. Look at your own pictures critically, at several monster sizes (R 2, 8, 20, 70) and in day, sunset and night, THROUGH THE PLAYER'S OWN CAMERA, and redo what looks cheap. Passing tests is necessary, not sufficient. Start by REPRODUCING the complaint in a picture from the player's camera, so that before and after can be compared.

## Where the work comes from
The owner played the beta (round 32) and sent this feedback, word for word:
* rain reflect does not look good on streets; very pixelated
* frenzy bonus covers story checklist
* lazer is broken. monsters look  down when shooting. the monsters should have to stop walking or swimming so they can freely aim the laser while actively using it
* story progression doesn't really make sense between chapters. I unlocked an ability in the last chapter but now I can't use it in the next chapter? My size didn't carry over exactly from the previous chapter?
* eating at monsters still looks terrible. needs vast improvement to make things feel like they are really fighting. they chomp too fast at big sizes. chomping should literally take chunks out of the monsters and affect them. For example, if I eat a monster's arm, it would not have that arm for a little bit. Or perhaps if I ate their leg, they would limp or move much slower, if I ate their tail, no whirl ability possible until it grows back. if I ate it's head somehow, it would take a much longer time to regenerate and that monster would be stuck there with it's head off for a while. This can also happen between a monster and a sea monster too -- so it needs to be a fully fleshed out scalable engine. If I blast a monster with my lazer, that should have a visible impact on the mass of a monster's body. obviously these monsters are more durable to lasers than a normal building or something, but consider that physics logic too.
* the whirl fight move is so stupid. it's way too fast and doesn't work very well
* water when you are on the shore at the beginning of the game looks really bad. Waves look bad and it should be photorealistic if I'm on the shore looking at the ocean.

## Lanes running at the same time (do not edit another lane's files)
All branch from h33/base. js/body.js holds the contract between body and moves: read its header.
- body (h33/body): js/body.js, js/melee*.js, js/bitemarks.js, js/combat_core.js, js/leviathan.js, js/kaijuModel.js, js/kaijuAssets.js, kaiju/runtime.js, js/ai.js, js/duel.js, js/eatfx.js, js/meleecam.js, new files of its own
- moves (h33/moves), the laser and the tail whirl: js/monster.js, js/kaijuAnim.js, js/monsterModel.js, js/weight.js, js/alive.js, js/nuke.js, js/abilfx.js, js/fx.js, js/swim.js, js/ferrox_hull.js, new files of its own
- shore (h33/shore), the sea seen from the land: js/world.js, js/water_fx.js, js/water_spray.js, js/farsea.js, js/sealife*.js (visibility only), new files of its own
- carry (h33/carry), the story from chapter to chapter: js/story*.js, js/fort.js, js/endings.js, js/cine.js, js/main.js, new files of its own
- the lead (h33/base): js/surfaces.js, js/weather.js, js/wx.js, js/light.js, js/combo.js, js/ui.js (tell the lead what you need there, or make one tiny insertion and list it)
- shared, touch only with tiny, exact insertions, and list each in your report: js/game.js, js/scale.js, js/model_fx.js, js/coop.js, js/atmos.js, index.html, tools/test/run_all.sh. If you need a line in another lane's file, make it one tiny insertion and list it.

## Hard rules
- SPEED IS A BUDGET. The last round won back 16 to 26 % of a frame; do not spend it. Nobody has measured a real GPU. Your lane may cost at most about 3 % of a frame in ordinary play on medium (measure old vs new on the same view, 960x540, several frames, alternate the builds), must cost nothing when its effect is absent, and must have a cheaper level on the governor's ladder or be off on low and phones. State the numbers.
- Very long lines: a mid-line comment must be /* */, never //. Check every changed file: node --input-type=module --check < js/file.js
- No THREE lights added in play. No shader or program may be compiled in the middle of play: everything is compiled in Game.warmup / prepKaiju / warm (your test compares renderer.info.programs.length before and after your effect).
- No allocation per frame in hot paths. Phones and low quality (LO in js/model_fx.js, G.quality 'low', G.Q.mobile) get a much lighter version or none.
- The world changes unit scale between tiers (UNIT.u, monster radius R restarts at 1.4 in tier 1): express sizes in R or UNIT.u, never bare metres. Tiers 1+ and space must keep working. Restart, quit to menu, online play and the survivor (a person as the player) must keep working.
- Flashing light: never more than 3 full-screen flashes in a second; with reduced motion (g.hud.feel.reduced) flashes are soft.
- Everything free, no paid or credit services, no external downloads, no API keys. No recreation of existing games or characters.
- No AI model names in code, comments or commit messages (except the commit footer below).
- Never use git stash. Never kill processes by name: stop only what you started, by its id. Never push to main or friend, never publish anything, no pull requests, never remove worktrees.
- Edit only inside your own worktree. The main checkout and the other worktrees are read-only for you.

## Commits
Small commits, pushed to your own branch after each:
git -c user.name="DEEPMAW" -c user.email="noreply@anthropic.com" commit -m "..." with this footer:
Co-Authored-By: Claude Opus 5.6 <noreply@anthropic.com>
Claude-Session: https://claude.ai/code/session_011f7t7QEo9LhESXWacVTVGU

## Tests and pictures
- export NODE_PATH=/opt/node22/lib/node_modules H_ROOT=<your worktree>; H_PORT must be in the range of your brief. Playwright and Chromium are installed; do not install anything.
- Your cloud machine is your own (about 4 cores, no graphics card, everything is drawn in software): run at most TWO browsers at a time. Give page.screenshot a timeout of 200000: the default 30 s fails when the machine is busy.
- Harness: tools/test/h.js: t = await H.start({viewport}); await t.load('?seed=7&q=medium'); await t.manual(); then in the page window.__dm is the Game; g.build({mode:'free',seed:7,mood:'day'|'sunset'|'night',size:1,density:1,timer:0,military:false,startR:1.4,growth:1,hero:'deepmaw',rivals:[],reach:'cosmos',startTier:0},()=>{}); g.begin(); g.step(1/30); g.render(1/30). Copy patterns from tools/test/light.js, surfaces.js, melee.js, truce.js.
- Ready-made scripts in tools/dev/: shot.js (views by name), rain.js (streets through the player's camera), fstrip.js (strip of a fight), soak.js (an automatic match), cost.js (old against new frame time), sheet.py (contact sheet). Write their output into tools/dev/out/ (ignored by git). Downscale sheets before you look at them.
- Make each script finish in about a minute. Split long work.
- Write one new test, tools/test/<lane>.js, that checks the behaviour with numbers, and add its line to run_all.sh. Do not run the full run_all.sh: the lead does after merging. Run the tests your change can break: at least smoke, combat, seam_city, mobile, restart_chunks, and those of the systems you touch.

## When done
Append one entry to docs/AI_LOG.md on your branch (files, exact test results, "not verified" list, open problems), commit, push. Then report back, short: what changed per file, insertions outside your files, test results, cost measured, absolute paths of a before/after picture sheet, weak spots stated honestly, anything the merge should watch for.

## The owner's taste, from their own feedback (keep to it)
- The slow, heavy steps of the monsters are perfect: never make them more frequent.
- Realism and a sense of enormous scale come first; bodies must have weight. Swimming: DEEPMAW like a crocodile, only the head out of the water.
- Far sounds are quieter. Rivals must not get the Atomic Breath early.
- Simple menus. Things must be testable: a new behaviour that takes minutes to appear needs a way to see it at once (a Free Play option or an existing cheat).
- Render real frames between steps when your test measures anything that depends on time: the 8 s watchdog of js/cine.js ends a scene when the first picture takes too long on a busy machine, so draw one frame before you start an ending or a cut-scene.

## Launch push (added by the lead)
The owner wants the game polished toward a commercial PC release (Steam or similar) and photorealistic while running smoothly. Decision: we stay on three.js r170 / WebGL 2 (no engine port). Two new lanes:
- **ultra** (h33/ultra, worktree r33-ultra, ports 9260-9269): a high-end graphics level for real PC graphics cards, and a benchmark. Owns light.js, atmos.js, the composer / post chain, quality presets and the governor, new files. The other lanes' files: tiny listed insertions only.
- **desktop** (h33/desktop, worktree r33-desktop, ports 9270-9279): the standalone desktop app and everything that ties the game to claude.ai. Owns a new folder desktop/, js/net.js, js/channel*.js, new platform files.
No paid services, no accounts, no publishing by any lane. Never put the owner's name or the project's name into requests to outside services.

## More cloud lanes
- **play** (h33/play): plays the whole game, keeps docs/PLAYTEST.md, small isolated bug fixes only.
- **late** (h33/late): stages 1 to 5 after the city (isles, world, solar system, cosmos). Owns js/tiers/*. NOT js/story*.js or js/endings.js (carry), NOT js/world.js and the shared sea shader (shore): list what you need there.
- **city** (h33/city): the city at eye level: people, vehicles, street furniture, trees and plants, building variety and detail, rubble and dust. Owns js/city.js, js/entities.js, js/traffic*.js, js/reactions.js and the files that build people, cars, trees and props. NOT js/surfaces.js (lead), NOT light, post effects or presets (ultra). The ultra lane leaves street life and vegetation to this lane.

## Reporting (cloud sessions)
- Push after every commit: the machine is thrown away when the session ends, and the lead only sees what is on GitHub.
- When you finish, or when you are blocked, send ONE short message to the lead session `session_011f7t7QEo9LhESXWacVTVGU` with the send_message tool of claude-code-remote (if you have it), and leave the same report as the last entry of docs/AI_LOG.md on your branch. Put before/after picture sheets (small JPEGs, at most 400 KB each) in docs/art/r33/ on your branch.
- Never publish to an artifact, never merge into main, never open a pull request, never start further sessions, never use paid services.

## The fight lane (h33/fight), started after the biting engine and the laser
Branch h33/fight = h33/base + h33/body + h33/moves. It owns the files of the lanes body and moves (their list is above) once those lanes have reported; until then they may still push small fixes to h33/body and h33/moves: fetch and merge those two branches now and then. Owner's demand: monsters must feel as if they are really fighting. Brief of the points in docs/FIGHT.md (written by the lane itself first). In js/coop.js the host's array holds 17, 18 = where the beam points, 19 = missing limbs.

## The sea lane (h33/sea), after the shore lane
Branch h33/sea = h33/base with everything merged. Owns js/shore.js, js/world.js, js/water_fx.js, js/water_spray.js, js/farsea.js, js/sealife*.js. The late lane patches the sea worlds' copy of WATER_FRAG and SKY_FRAG by matching text (js/tiers/skydeck.js, on h33/late): after changing those shaders look for its warning "hooks missing" once h33/late is merged.
