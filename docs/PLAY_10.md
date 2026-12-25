# Version 10 played (play lane, 2026-12-25)

**State:** h33/join9 04113e22, what version 10 was cut from. Eye numbers also on fe5eb465 (same camera, same values at seeds 5 and 6). **Word: nothing seen that must stop it, but the camera in town is not fixed and should not be announced as fixed.**
**How:** the real program on a software card, Medium, 768 x 432, steered by keys and mouse from scripts (`godot/game/Play/Accept.cs`), strips of 8 to 38 pictures, all looked at; numbers without a window (`tools/port/camtown.sh`). One film a situation. R is the radius, height about 2.3 R; Free Play, seed 7 unless said.
**Not judged:** sound, frame rate, loading, Ultra, a real card, how it feels in the hand. Lost or not filmed: heat ray and fight at R 4, 8, 20 (memory ran out, or time), SKRITCH's meal, bodies of water seen from the side, the web version beside it.

## Faults, worst first
1. **The hero is gone behind roofs and walls in town, R 1 to 20.** R 4, seed 6, Deepmaw, from t 16.5 s: in 12 of 24 pictures (2.2 of 4.4 s) no hero, three of them nothing but roof gravel at the lens: [strip](art/port/play10/camera_r4_roof.jpg). R 1, seed 5, from t 52 s: about half of 22 pictures: [strip](art/port/play10/camera_r1_roof.jpg). R 20: a wall fills one picture, in a turn by 180 degrees a house and a look through a facade two: [strip](art/port/play10/camera_r20_town_turn.jpg). R 8 has a good strip as well: [strip](art/port/play10/camera_r8_town.jpg). Ten matches of a minute: a house between eye and hero for more than a second 5 times in 5 minutes at R 4, 5 times at R 8, longest 2.3 s.
2. **The view tilts and swings in town.** R 4 and 8: 79 and 100 tilts of more than 25 degrees a second in 5 minutes each, fastest 235 and 250; distance to the hero changes by more than 20 % in a second 45 and 41 times. R 1: 5 times in 2 minutes, R 20: 2, R 100: 0. Cause of the violent ones, from the eye log of two matches: the push out of house walls (`slide`), not the lift. Other settings of lift and push were measured and none was better (log, part 11).
3. **A street tree near the lens is a black wedge over up to a third of the picture**, R 0.6, Deepmaw, within the first 20 seconds of a match: 7 of 24 pictures: [large](art/port/play10/tree_in_lens.jpg), [strip](art/port/play10/street_r06.jpg). The trunk only thins at its rim.
4. **FERROX hangs over his shadow**, walk and run, R 4: [strip](art/port/play10/ferrox_walk_run.jpg). No foot on the ground 38 % of the walk, 15 % of the run; at R 0.4 52 and 44 %.
5. **DEEPMAW small still hops**: R 0.4 no foot on the ground 46 % of the walk, 58 % of the run; R 4 34 and 41 %. (Version 9 at R 0.4: 54 and 58 %.) SKRITCH's run 59 and 34 %, GORMAUL's 34 and 0 %.
6. **FERROX's prey does not touch him**: SKRITCH hangs in the air a hand's breadth before the arm for about a second and a half, then blows up: [strip](art/port/play10/ferrox_meal.jpg).
7. **Bare banks behind the gardens**: at R 0.4 a garden ends at a steep grey or brown slope with a stretched texture, higher than the houses' ground floor: [strip](art/port/play10/garden_r04.jpg). A few steps from the start of a small hero who looks for food in the suburb.
8. **Distances on the signs in space make no sense**: R 4 million, the hero moves by about one R in half a second and SKRITCH goes from 195 to 628 AU, FERROX from 421 to 1,201: [strip](art/port/play10/space_r4m.jpg). Read, not proven: the sign tells a distance on the same steep curve by which body sizes are told.
9. **"Touch things half your size" and "eats 75 cm"** while a hero of 1.4 m eats people as tall as itself: true to the rule for people, wrong for the reader. Seen in [strip](art/port/play10/street_r06.jpg).
10. A house at R 20 is hidden by the hero who falls through it, one hardly sees it break: [strip](art/port/play10/house_r20.jpg). At R 100 dust and leaning towers read well: [strip](art/port/play10/house_r100.jpg).
11. At R 4 million the Earth at the start is still a plain blue ball ([strip](art/port/play10/space_r4m.jpg), sys_00).

## Good now
- DEEPMAW's meal on a GORMAUL (R 4): teeth on the body, up, head back, down the throat: [strip](art/port/play10/meal_deepmaw.jpg). GORMAUL beats and lifts SKRITCH; from this side one cannot see whether it goes into the mouth: [strip](art/port/play10/meal_gormaul.jpg).
- Bushes at R 0.4: 14 of 14 of about the hero's height are knocked over, none swallowed whole; from 3.6 times his height all stand.
- The street at R 1.5 ([strip](art/port/play10/street_r15.jpg)); the Earth at R 20,000 ([strip](art/port/play10/earth_r20k.jpg)) and 400,000 with glowing bites in the ice ([strip](art/port/play10/earth_r400k.jpg)).

## The owner's 20 points
"9" = verdict of docs/PLAY_9.md taken over, not filmed again on this state.

| # | Point | Word | Basis |
|---|---|---|---|
| 1 | movement, feet | better, open | faults 4, 5 |
| 2 | Free Play options | open in three | island size, city density, "to Earth"; 9 |
| 3 | eating while small | fixed | R 0.6 to 0.81 in 22 s with 8 meals; people are caught: [strip](art/port/play10/street_r06.jpg) |
| 4 | what fits the mouth | fixed in play, text open | bushes above; fault 9 |
| 5 | trees fall | fixed | numbers above, R 4 knocks over 0.58 to 0.67 of its height |
| 6 | heat ray | fixed as far as seen | 9 |
| 7 | latching on, eating a monster | fixed for DEEPMAW, open for FERROX | fault 6 |
| 8 | houses break before the touch | fixed | the wall lies 0 to 1.35 R from the middle of the hero when it gives, R 20 and 100 (that is, at the body) |
| 9, 13 | the map rushes away | growth fixed, town open | faults 1, 2 |
| 10 | blood | fixed for three | 9; FERROX's oil not seen |
| 11 | swimming | not judged at R 4 | R 0.4: 8.8 R a second; large ones 9 |
| 12 | edge of the town's tile | not there any more | 9 |
| 14 | divots in the sea | not there any more | 9 |
| 15 | clouds and ground shake | fixed | R 20,000, 8 pictures: [strip](art/port/play10/earth_r20k.jpg) |
| 16 | eating continents | fixed | [strip](art/port/play10/earth_r400k.jpg) |
| 17 | floating | fixed when huge | 9; small FERROX see fault 4 |
| 18 | solar system | better | one Sun, one Earth, names on signs; distances fault 8; order of planets not checked |
| 19 | diving in space | fixed | C held at R 4 million: he sinks by 2 R in a second, nothing breaks: [strip](art/port/play10/space_r4m.jpg) |
| 20 | eaten rivals come back | fixed in numbers | 9 |
