# Version 9 played against the owner's 20 points (play lane, 2026-12-25)

**State:** port/next 2c43bb56, the package. What was played on b7febb52 (only the fights differ) says so. **Word: send it.**
**How:** the real program on a software card, Medium, about 800 x 450, steered by keys and mouse from short scripts (`godot/game/Play/Accept.cs`); every situation as a strip of 8 to 25 pictures, all looked at, and a line of numbers for every frame. One film a situation unless a number says otherwise. Compared with version 8 (ea547d35) by the same scripts, and with `docs/WEB_MEASURES.md`. R is the radius, height = 2.3 R.
**Not judged:** sound, frame rate, loading, Ultra, a real card, how it feels in the hand.

## The 20 points
| # | Point | Word | What it rests on |
|---|---|---|---|
| 1 | movement, feet | **better, not fixed** | DEEPMAW, no foot on the ground, version 8 / 9: R 0.4 walk 56 / 54 %, run 64 / 58 %; R 1 walk 66 / 43 %, run 62 / 46 %. Steps a second at R 0.4 1.7 / 2.4. Sole over 0.03 R, as the web is measured: 40 % at R 0.4 (web 60 % at 0.3, 54 % at 0.6), 31 % at R 4 (web 34 %). So it is as good as the web, and at R 0.4 the walk still looks like hopping: [strip, 9 above, 8 below](art/port/play9/walk_small.jpg). From R 20 on a foot always stands. GORMAUL gallops well, SKRITCH bounds well: [strip](art/port/play9/skritch.jpg); FERROX being filmed |
| 2 | Free Play options | not looked at | |
| 3 | eating while small | **fixed** (b7febb52) | R 0.4 to 1.29 in 69 s with a player who steers like a newcomer; the web's own player: 0.3 to 1 in 89 s |
| 4, 5 | trees | not looked at on purpose | small trees fell where DEEPMAW walked at R 4 |
| 6 | heat ray | **fixed as far as seen** (b7febb52) | R 4: from the mouth to the crosshair, down and level, still over 8 pictures: [strip](art/port/play9/ray.jpg). Upwards: being filmed |
| 7 | latching on, eating a monster | **fixed for DEEPMAW and SKRITCH**, GORMAUL and FERROX being filmed | DEEPMAW on a lying GORMAUL: teeth on the body, up, head first: [strip](art/port/play9/latch.jpg). GORMAUL beats SKRITCH with both fists: [strip](art/port/play9/gormaul_fists.jpg). SKRITCH holds GORMAUL with his jaws and tears pieces out of the lying one; then the body is gone from one picture to the next |
| 8 | houses break before they are touched | **fixed** | R 4: the wall gives where the head is in it, only the roof goes all at once: [strip](art/port/play9/house4.jpg). R 20 and 100: barn, silo and towers stand until the body is there: [strip](art/port/play9/house20_100.jpg); these films end at the touch |
| 9, 13 | the map rushes away | **better, not fixed** | growing alone moves arm / R by 1 to 7 % a second, R 0.4 to 3 million (web 3 %). In 4 minutes of play from R 4 the eye still came or went by more than 20 % within a second 9 times (version 8: 9); in version 8 rivals did it, now houses between eye and hero do. From R 40: 1 time (version 8: 4) |
| 10 | blood | **right for GORMAUL**, others being filmed | red drops and stains |
| 11 | swimming | **fixed for large ones** | straight on, R a second, here / web: R 4 2.7 / 4.4 (slower!), R 20 5.5 / 1.9, R 600 1.75 / 1.3 (at 300). The warning from below was not met |
| 12 | edge of the town's tile | not looked at | |
| 14 | divots in the sea | **not there any more** | R 700 to 1,000 after eating islands, two directions: [strip](art/port/play9/r700.jpg) |
| 15 | clouds and ground shake | **fixed** | R 19,000, 13 pictures from behind, 9 from the side: horizon, clouds, islands stay: [strip](art/port/play9/r19000.jpg) |
| 16 | eating continents | **better** | no white caps; at R 105,000 one eats round beige and green islands like biscuits: [strip](art/port/play9/r105000.jpg). Continents on the ball at R 1.05 million, one with a glowing pit bitten into it. The bite itself was not filmed |
| 17 | floating | **fixed** | SKRITCH at R 1.05 million goes over the ball with his shadow under him: [strip](art/port/play9/r1m_rat.jpg) |
| 18 | solar system | **better** | one Sun, one Earth, orbits as lines; order of the planets not checked |
| 19 | diving in space | **fixed** | R 4 million: C down, Space up, nothing breaks: [strip](art/port/play9/r4m.jpg) |
| 20 | eaten rivals come back | **fixed in numbers** (b7febb52) | 4 matches with 3 rivals: never more than 2 eaten in a match, where version 8 gave 12 to 28 |

## New or left, worst first
1. The eye in town, see 9 and 13 (R 4 to 40, Free Play, seed 7).
2. GORMAUL swallowing: on b7febb52 the rat stood through his neck and shrank away above his head ([strip](art/port/play9/gormaul_gulp_b7febb52.jpg)); on 2c43bb56 being filmed
3. The walk of the smallest DEEPMAW, see 1.
4. Out of the sea at R 20 and 100 the water running off is a row of white rags hanging in the air over back and tail: [strip](art/port/play9/house20_100.jpg).
5. A start at R 4 million: the Earth is a plain blue ball without land. Square white flakes near the hero.
6. Swimming at R 4 is slower than on the web.
7. SKRITCH eating GORMAUL (R 4): the body vanishes at once at the end.
None of them would make me hold the version back.

**Free Play on Normal**, 4 matches without pictures (b7febb52, 3 rivals): won after 17:49 and 21:20, lost at 4:01 and 16:17.

## Why our playtests did not find the owner's 20
- **Stills.** I took one picture every 20 to 60 s. Hopping, jitter, a map that rushes, jaws beside a body live between two pictures. I wrote "movement not judged" each time, and nobody filled the gap.
- **The player saw no picture.** My test player steers by numbers; bad aim, food that runs away, a ray that will not go up did not annoy it.
- **I never put the web version beside it.** The owner compares with what he has played for weeks; I compared the port with last week's port.
- **I looked for what is broken, not for what feels poor**, and I believed a lane's "done".
**What changes:** strips of moving pictures for every point; numbers for every frame; the web's measures beside ours; no point closed on a still.
