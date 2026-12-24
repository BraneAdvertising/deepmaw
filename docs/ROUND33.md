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

## Five more lanes, all from h33/next (added 2026-12-24 04:10 UTC)
Read "Hard rules", "Reporting" and "The owner's taste" above first. You have your own machine: the shared browser queue does not exist there, but run at most three browsers at once, and one when you measure time. Other sessions work on fight, sea, play, late, city, ultra: their files are theirs, tell the lead what you need there or make a tiny insertion and list it. Merge origin/h33/next often. No publishing, no paid services, nothing pushed to main or friend.

### The test lane (h33/qa)
Your product is a green h33/next. Loop: merge origin/h33/next into h33/qa, run the whole suite (JOBS=3 bash tools/test/run_all.sh, about 80 minutes) and the main-mode runs (H_BETA=0 smoke, menu, dive, seam_city), read every failing log yourself, decide: the game is wrong, the test is wrong, or the machine was busy (repeat alone). Fix game faults that are small and clear on h33/qa; send big ones to the lead with cause and line. Make tests that come and go reliable (combat.js "downed rival swallowed" and "eating chunks returns mass", clinch.js under load, sealife.js over 900 s) without loosening what they check. Shorten the suite: it takes 80 minutes, aim at 40 (shared start-up, smaller pictures, no waiting, long tests split) with the same checks. Then soak: 30 minutes of play per mode by the bots (tools/dev/soak.js), watching errors, NaN, memory, leaks between matches, stuck states. Report after every full run: commit, passed, failed, cause.

### The nature lane (h33/nature)
Trees, bushes, grass, rocks, hills, parks, the meadow round the city, later the islands' plants. In pictures next to the new monsters they are the weakest part: firs are three stacked cones with a dot pattern and a bare black spike, boulders are ten-sided gems, the meadow is a blurred stripe pattern from a low camera. Wanted: conifers with drooping branch layers and an irregular outline, broadleaf trees with a real crown and trunk, boulders with broken rounded shapes and rock surface, grass with detail near the camera, paths, a lake shore; plants that bend under wind, blows and shock waves, break and burn. Several kinds of each, simple far versions, no more triangles or draw calls in an ordinary frame than now. Files: plants and rocks in js/kinds*.js, js/model_*.js for them, grass, the ground of the meadow in js/surfaces.js. The city session owns houses, streets, cars, people: talk to it about js/kinds.js. Test: nature.js. Pictures at R 0.3, 3, 12, 40, day, sunset, night, rain, from the player's camera.

### The interface lane (h33/ui)
Everything between starting the game and playing, and what lies over the picture. Title screen, choosing monster and mode, story chapters, options, pause, results, HUD, hints, loading. The owner wants SIMPLE menus and a look that fits a commercial PC game; it must work by mouse, keyboard only, gamepad only, touch and at 1280x720, 1920x1080, 3440x1440, 4K and phones. Needed for a PC release: key bindings that can be changed, sensitivity, inversion, separate volumes, subtitles size, colour-blind safe markers, reduced motion, field of view, full screen, frame rate limit, quality with a plain explanation, metric and imperial, a clear quit, saved settings (keys start with dm_). The first five minutes: a newcomer must understand growing, eating, abilities and goals without reading. Before you change anything take pictures of every screen, list what is unclear or ugly, ranked, in docs/UI.md, then work from the top. Files: js/ui.js, js/hud*.js, js/touch.js, css in index.html, js/i18n if any. Do not add steps to the way into a match.

### The effects lane (h33/fx)
What makes destruction and the army look and feel real: explosions, fire, smoke, dust, sparks, debris, shock waves, muzzle flashes, tracers, missiles, the heat rays, the atomic breath, burning wrecks, scorch and craters, glass; and the army itself: tanks, trucks, helicopters, jets, ships, soldiers, their models, their way of moving, aiming, firing, taking hits and falling apart. Volume and light in the smoke, fire that lights what is near without adding lights, dust that hangs in streets, wrecks that stay. Sizes must fit: a blast by a giant is slow and heavy. Files: js/fx.js, js/abilfx.js, js/destroy.js, js/military*.js or whatever holds the army, js/tornado or weather only by agreement. At most three full-screen flashes a second, soft with reduced motion. Test: fxlook.js (counts, no new programs in play, budget). Pictures as strips of moments, before and after.

### The speed lane (h33/speed)
Loading time, memory, hitches and low-end machines. Measure first: time from click to play for each mode, bytes fetched, memory of textures and geometry per monster form (about 224 MB for a large one), longest single frame in the first ten minutes with the bot (js/blackbox.js records stalls), time of a step at R 1, 8, 40 and in tiers 1 to 5, garbage per second. Then cut the worst first: compress or shrink textures per level, load forms before they are needed and free them after, split long steps, reuse arrays, cheaper shadows and post on low, sane defaults and a governor that reacts without flicker. Nothing may look worse on Medium and up. The city session works on js/scale.js slices, the ultra session on js/light.js, js/atmos.js and the models: agree with them. Report numbers before and after, and say what only a real graphics card can tell. Test: extend speed.js.

## Ten more lanes, all from h33/next (added 2026-12-24 04:15 UTC)
Same rules as the five above. There are now about 20 sessions: files have ONE owner. Need something in another lane's file: one tiny exact insertion, listed in your report, or ask the lead. Commit small, merge origin/h33/next at least before every report, resolve your own conflicts. When your brief is done, continue with the next weakest thing in your area and say what you chose. All work must be on GitHub by 2026-12-24 23:00 UTC at the latest; from 22:00 only finish, test and push.

### The sound lane (h33/audio)
Owns js/audio.js, js/audioloops.js, js/music.js, js/sndbank.js, js/vo.js. Mix, loudness, distance (far fights quieter and duller), size (steps and roars get deeper and heavier with growth), rooms (street, open field, under water), ducking under roars, no clipping, no repeated identical sample; music that follows calm, hunt, fight, boss, space without cutting. You cannot hear: render sounds offline (OfflineAudioContext), measure loudness, peaks, spectrum, and show spectrograms. No downloads, no paid services: synthesis and the files already in snd/. List in docs/SOUND.md every recorded file with what is known about its origin (git log), and which are used.

### The movement lane (h33/anim)
How the four monsters stand, walk, run, turn, stop, climb, wade, roar, look around, breathe, get up, at every size. Weight and personality: DEEPMAW a heavy reptile, GORMAUL knuckle walk, SKRITCH quick and nervous, FERROX a machine. Feet must not slide or sink, tails and lure follow with inertia, the head looks at what matters. The slow, heavy step rate is perfect: never make steps more frequent. Owns js/weight.js, js/alive.js, js/footfall.js, js/feel.js, js/contact.js and the walking part of js/kaijuAnim.js; the fight lane owns attacks, holds, bites, laser and sweep. Judge by strips of frames and measured foot slip.

### The story lane (h33/story)
The 13 chapters as a story one wants to finish: openings, camera, texts, goals, surprises, one memorable moment per chapter, endings, credits, passing from chapter to chapter. Read docs/STORY.md and docs/PLAYTEST.md. Owns js/story*.js, js/cine.js, js/entrance.js, js/endings.js, js/starform.js, js/svcine.js. The play lane still tunes numbers in js/story_diff.js, js/story_fission.js and js/story_late.js: agree with it by keeping numbers and texts in separate commits. Texts short, dry, readable by a newcomer; no spoken lines that need new recordings.

### The modes lane (h33/modes)
Duel, Feast, Free Play, Survival: each must have a reason to be played again. Rivals that hunt, flee, hide, ambush and hold grudges instead of walking about; events in the world; scoring, medals, records; Survival (a person against monsters) with tension and ways to escape; Free Play with every option the owner needs to test things (time before monsters fight, sizes, weather, time of day, rivals). Do not add steps to the menus. Owns js/ai.js (behaviour outside a fight; the fight lane owns behaviour in it), js/duel.js, js/survivor.js, js/npc.js, js/evac.js, js/social.js, js/combo.js, js/cheats.js.

### The online lane (h33/online)
Owns js/net.js and js/coop.js. Play with two and more browsers on your machine through the local stand-in for the room: joining, leaving, host leaves, slow and lossy line, pause, different quality levels, limbs, laser, sweep, wounds, swimming and sea predators, siege, growing through stages, results. Write what each side sees and fix the differences; bytes per second; no freezes. The real service cannot be reached: say so.

### The PC release lane (h33/pc)
Owns desktop/, js/platform.js, js/channel*.js (never swap the two channel files), js/device.js. The desktop app as a real PC game: start-up, window and full screen, several monitors, high refresh rates, which graphics card is used, saves in a file with a backup, crash log, offline start, gamepad from the first screen, clean quit, size of the package (now about 284 MB), Linux build started under xvfb here. In docs/STORE.md: draft of a store page (short and long text, features, honest requirements marked as unmeasured, content notes on mild gore, disclosure of AI use with blanks for the owner), list of needed picture sizes and staged scenes for them, checklist up to release. No accounts, nothing uploaded, no other game's name.

### The sky and weather lane (h33/sky)
Owns js/weather.js, js/wx.js, js/atmos.js, js/air_glsl.js, js/nightlight.js, js/locallight.js, js/daylight.js, js/envfx.js. Clouds, haze, sunset, stars (now big round dots, too regular), moon, rain, storm, lightning, fog, snow if cheap, day passing into night; the city at night: pools of light, lit windows that light the street, wet surfaces, monsters readable against the dark. Every quality level; Medium is what most will see. The ultra lane keeps models, post chain and presets. The late lane patches SKY_FRAG in js/world.js: leave its markers.

### The buildings lane (h33/build)
Owns js/building.js, js/interior.js, js/indoor.js, js/breakup.js, js/rubble.js, js/shards.js, js/wreckage.js, js/torn.js, js/bend.js, js/cityfar.js. Houses close up (ground floors, entrances, shop fronts, roofs, balconies, dirt, variety) and how they die: bites, blows, a shoulder, a tail, the laser cutting through, a fall into the neighbour, floors that pancake, rooms laid open, dust from the right place, rubble that stays. Weight and time that fit the size. The effects lane does smoke, fire and sparks, the city lane streets, cars and people. No new triangles in an ordinary frame.

### The review lane (h33/review)
Read the code file by file as a critical reader who has not written it, beginning with what changed since bb3be93: real faults only (wrong state after restart or stage change, null, NaN, leaks of geometry, textures, listeners, wrong units in later stages, host and guest differing, allocation per frame, dead code that still runs). Prove each with a small test or a run before you fix it, fix on h33/review in small commits, list in docs/REVIEW.md what was read, what was found, what is only suspected. No tidying, no restyling: it would collide with everyone.

### The deep lane (h33/deep)
Life under water, taken over from the sea lane: fish, rays (now flat cardboard), sharks, whales, squid, corals, kelp, sea bed, wrecks, the way from reef to deep sea, light and dust in the water, night; the giants of the sea as opponents worth meeting. Owns js/sealife.js, js/sealife_models.js, js/deepblue.js, js/leviathan.js, js/leviathan_models.js. The sea lane keeps the surface, shore, foam, spray. Schools that behave, animals that flee and hunt, shapes with volume. Do not break the culling of js/sealife.js (h33/sea 6a41e8b).
