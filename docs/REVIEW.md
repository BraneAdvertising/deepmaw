# Code review, round 33 (branch h33/review)

Reading for real faults only: wrong state after a restart or a stage change, null, NaN, leaks, wrong units in later stages, host and guest differing, dead code that still runs, allocation per frame. Style was left alone.
Every fault under "Fixed" was shown by a run before it was changed; `tools/test/review.js` keeps most of them shut (PART = fight, net, seam, soot, late, space, slow, wet, crowd, hide; FAIL on the old code, PASS now).

## Fixed

| Where | What was wrong | How it was shown |
|---|---|---|
| js/game.js blur, `away()`, mouseup | a mouse button let go in a menu or in another window stayed pressed: the ray or the bite went on by itself | `mouse.down` stayed 4 |
| js/prefs.js:38, js/game.js:819 | the frame limit ran twice (30 gave 20 pictures a second) and was forgotten when the graphics level changed | counted: 80 of 120 due frames dropped; `governor.cap` 0 after `setQuality` |
| js/monster.js ~293 | a thrown body was set down without a crash when it was large | crashes of 6 throws at 2 / 8 / 20 / 45 / 70 m: 5, 6, 4, 1, 0; now 6 each |
| js/melee.js:83 | clash of jaws without a shoving match: the other one's bite never ended, its victim stayed held and slow | `melV` set and pace 0.12 after two seconds |
| js/game.js resetSession | a beam clash of the last match (its long pause) blocked the first one of the next | `g.clash` survived the rebuild |
| js/ai.js:85 | a rival that ran out of breath kept half its speed for the rest of a duel | pace 0.5, `puff` 4 |
| js/net.js `unhook`, js/coop.js, js/main.js | the hooks of an online match stayed in the game: the next match told every swallow twice, an offline game still ran them | told 2 times, 3 hooks left |
| js/scale.js:441 | a tail sweep over the step into the sea world struck along a line of 307 body lengths | gap measured on both sides of the step |
| js/combat_world.js:152 | the count of attackers on a monster survived its list at a world change: two left over and nothing attacked it again | count 2 with an empty list |
| js/game.js:416 onBuildingGone | a tower that comes down in one piece was counted twice (end screen) | [2,2,2,2,2,2], now ones |
| js/scorch.js:22 | seam between two lanes: wall colours are packed four numbers a corner (js/building.js packC), soot was painted as if they were three. A quarter of the corners stayed clean, the soot lay on the wrong ones, the glow (3 to 8) became black | 1401 of 5604 corners wrong, now 0; the glow is there on medium |
| js/game.js resetSession, js/tiers/late_play.js | the goal of a late stage lived on after its match: its line stood on the screen in the next one, and in a later stage online, where no goals run, the old one still counted and paid | "Collect moons 0/6" in the city |
| js/net.js `peerLost`, js/networld.js `free` | when the friend left, the monster the computer took over was still half a copy: it could not grow, the army could not hurt it, it kept the friend's last aim and depth | grew false, hurt false, depth -40 |
| js/tiers/space.js:153 | a match that ended while the sky was thinning (stage 3 to 4) left the planets and nebulae of the next match in space faded out and hidden | visible false, false, fade 0 after the rebuild |
| js/game.js resetSession | the slow motion of the last match ran on in the next | `slowT` 1 after the rebuild |
| js/trafficViz.js:224 | headlight cones were meant to be weaker in rain; the old line behind it wrote over that | opacity 0.3 dry and wet; now 0.3 and 0.12 |
| js/reactions.js prepare | people eaten while they lay on the street kept their place in a list of eight: after eight of them nobody fell or was helped up for the rest of the match | the list stayed at 8, nobody after that got in |
| js/instinct.js feel | a rival that had slipped away stayed off the map and without its tag when it stood in the open again, until its next outing half a minute to a minute later; an ambush went on in the next world, toward the old place of its house | three seconds in the open, foraging: hidden stayed true; plan stayed "ambush" with the stage at 1 |
| js/net.js:112 | a friend whose PC had built the world and said "ready", but needed more than 15 s for its first step into the match, was written off by the host for good (Duel: a computer took its monster; co-op: "left"), while it went on playing | tools/test/net_slow.js, first step 25 s late, in Duel and co-op: `lost` true on the host, now false (60 s for a PC that says "ready") |

js/coop.js held both sides of a conflict for a few minutes (ded9408, repaired in 6d237d7): do not take that commit alone.

## Suspected, not shown

- js/holds.js `holdZ`: a hold with site -1 throws "matrixWorld" when the wound's site lies beyond the list of the current form. Only forced by hand; form 0 has 110 sites, forms 1 to 3 were not counted.
- js/clinch.js:20 `canLock` does not ask whether the fighting is open yet: a shoving match may start in the quiet time before it (no health is lost).
- js/evac.js `descend`: `A.x += ... * 0.1` per step, so the helicopter's drift depends on the frame rate. js/swim.js `Swimmer.leave()` eases with a fixed 1/30 s.
- js/monster.js:528: a stomp's reach has a bare `+ 3` (metres of the city) in the later stages. js/fx.js smoke speeds are partly in bare metres there too (looks only).
- js/moves.js `sweepEnd` in `rebaseAll` adds a distance in the old units.
- js/army.js in later stages: a rock's material is replaced by a new one that nobody frees. js/survivor.js: two cap materials are never freed.
- js/places.js, js/torn.js, js/destroy.js and js/building.js (`ATE.b`) keep the last city's things in module variables until the next city: memory, not wrong behaviour.
- js/game.js `updateProjectiles` and js/leviathan.js `arrow()` allocate vectors per frame while shells fly or the arrow is shown; js/tiers/skydeck.js `update` makes three closures.
- js/leviathan.js `hold()`: after `wound()` lets go with 'leave' the state is overwritten by 'pass'.
- js/kaijuModel.js Slot: a form fetched ahead that growth jumps over stays loaded until the match ends; a body whose form failed to load does not try the smaller one again.
- js/swim.js `UnderView.restore()` writes the sky and fog colours of the old world into the new one if the lens is under water at a change of stage (a restart is fine). The hero has outgrown diving by then, so it may be unreachable.
- js/abilfx.js: `m._dvT` is shared by the footprint and the dust devil.

Looked like faults and are none: two forms of one species built at the same time (js/flesh.js; same result as one after the other), the beam's sound after a stagger.

## Read

In full: prefs, keys, escape, holds, clinch, game, monster, ai, melee, governor, contact, blows, body, moves, melee_grab, melee_rig, melee_eat, melee_feel, meleecam, survivor, scale, ui, shore, body_draw, body_hud, coop, net, netmove, networld, army, combat_core, combat_world, bounce, aim, beam, camarm, siege, evac, torn, rubble, wreckage, power, leviathan, story_check, story_carry, story_pods, story_diff, bitemarks, destroy, places, abilfx, weather, light, duel, swim, main, flesh, streetlife, alive, kaijuModel, kaijuAssets, endings, feel, farsea, weight, combo, cheats, entrance, mobile, touch, entities, beach, water_fx, finish, rumble, scorch, stress, rayfx, tierui, tiers/late_play, tiers/relief, tiers/space, tiers/spacemat, heat, locallight, nightlight, shadowproxy, body_sea, deepblue, framemeter, reactions, trafficViz, trafficReact, indoor, scorch; from the second merge (next at 338509a): apart, events, medals, instinct, ultrarule, crush, score, ambience, footfall, doors, meadow, story_paper.
In part (the changes since bb3be93, or the first half): story, print, smoke_draw, fx, breakup, building, city, cityfar, skinlight, bc7, device, pad, platform, starform, melee_pose, body_pose, audio, surfaces, tiers/skydeck, tiers/mini, tiers/seas, tiers/t1_isles, tiers/isles_world, tiers/drift, tiers/spacekit, nuke, sky, coach, bench, sndmix, npc, story_open, story_reel, story_beats, kaijuAnim, and the other story files.
Not read: sealife, ocean, model_army, model_soldier, ultra, police, vo, music, flora_models, shore after the second merge, the port (Godot) and the tools.
After the last merges also the changes in snow, destroy (craters), weather, weight, kaijuAnim, story, story_late, story_open, story_fission, shadowproxy, crush, audio, bench: no fault found.
