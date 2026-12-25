# What the web version really does, by size

Measured 2026-12-25 in the running web version (js of h33/next ce123b0d), DEEPMAW, steered with the keys a player has, 60 steps a second (people, growth, eating: 30). Script: `PART=move|eat|people|ray|grow|back R=... node tools/dev/measures.js`. One run a value unless said otherwise. **R is the real radius: height / 2.3.** From R 120 on the web changes to a smaller unit; all values here are in real metres or in R, so they can be compared.

## For the lanes in one line each
- **anim**: at R 4 no sole is down for a third of the time, from R 8 on about a tenth. Steps: 1.2 a second at R 4 and 8, 1.0 at R 20.
- **sea**: a swimmer is faster than a walker at every size measured, about 1.3 times, and a long straight swim builds up over 5 s to more, most for small ones.
- **nature**: whole goes only what is at most 1.25 R long or high, measured up to 1.25 R. Up to 3 R falls over. Larger stands.
- **city**: eating needs no aim: everything in a circle of 1.65 to 2.4 R round the hero goes in. People do not run from a hero of R 2 or less.
- **fight**: ray 12.6 to 15.6 R long up to R 120, also straight into the sky, 65 degrees up, no jitter.
- **pc**: eye distance / R never changed by more than 0.1 % from one step to the next while growing from R 0.3 to 9,000, changes of unit included.
- **modes**: whoever is swallowed does not come back.

## Walking and feet
| R | walk m/s | R a second | 90 % after, s | turn round, s | steps a second | way of a step, R | no sole down * | sole lifted, R | dash: top m/s; way in 1.6 s |
|---|---|---|---|---|---|---|---|---|---|
| 0.3 | 2.8 | 9.4 | 0.27 | 0.38 | 3.6 | 2.6 | 60 % | 0.52 | |
| 0.6 | 4.6 | 7.6 | 0.27 | 0.38 | 2.8 | 2.7 | 54 % | 0.55 | |
| 1 | 6.5 | 6.5 | 0.27 | 0.38 | 2.4 | 2.7 | 51 to 53 % | 0.56 | |
| 2 | 8.4 | 4.2 | 0.28 | 0.40 | 1.6 | 2.6 | 47 % | 0.57 | |
| 4 | 11.3 | 2.8 | 0.30 | 0.65 | 1.2 | 2.4 | 34 % | 0.54 | 22.5; 8.1 R (level 1) |
| 8 | 16.3 | 2.0 | 0.33 | 1.95 | 1.2 | 1.7 | 9 % | 0.24 | 36.5; 7.2 R (level 2) |
| 20 | 28.9 | 1.45 | 0.43 | 2.8 | 1.0 | 1.45 | 10 % | 0.21 | 71.9; 5.5 R (level 3) |
| 50 | 62 | 1.24 | 0.67 | 3.6 | 1.0 | 1.24 | 12 % | 0.22 | 156; 4.5 R (level 3) |
| 100 | 127 | 1.27 | 0.75 | 3.9 | 0.9 (gait clock) | not usable | not usable | not usable | 312; 4.4 R (level 3) |
| 300, 1000 | 322; 1,226, swimming | 1.07; 1.23 | | | | | | | |
| 1e4, 1e5, 1e6 | 1.16e4; 1.20e5; 1.20e6 | 1.16; 1.20; 1.20 | | | 0.8 to 0.9 (gait clock) | | | | |

5 s with W on level ground, houses and things taken away, soles read from the bones. * no sole lower than 0.03 R above the ground: compare only with the same limit. At R 100 the ground was made level by the script and the feet did not follow it; the run at R 120 is left out, there the game changes the world.

## Swimming
| R | head out, m/s | R a second | dived, R a second |
|---|---|---|---|
| 0.3 | 2.8 | 9.4 | 11.3 |
| 0.6 | 8.0 | 13.4 | 27 |
| 1 | 14.1 and 16.9 | 14 and 17 | 19.5 |
| 2 | 18.3 | 9.1 | 10.4 |
| 4 | 17.6 | 4.4 | 5.7 |
| 8 | 26.6 | 3.3 | 3.5 |
| 20 | 37.6 | 1.9 | 2.1 |
| 50 | 80 | 1.6 | 1.7 |
| 100 | 131 | 1.3 | 1.6 |
| 300 | 385 | 1.3 | 1.55 |

W held for 3 s, then 3 s measured, in water deeper than 6 R; dived: C, 3 s later 2 s measured. The build-up was still going on, so small sizes reach more. The rule (js/swim.js:120, js/farsea.js:125): walking speed x 1.35, dived x 1.6, and on a straight course for 5 s up to x (1.25 + 2.6 / (1 + 0.55 R)); turning or being hit takes it away. At R 1000 the swimmer had run onto a shore: not used.

## Eating
What happened to one thing of each kind when the hero walked into it. S swallowed, K knocked over, W stands and stops the hero, - walked through, . none found.
| thing | height, m | R 0.3 | 0.6 | 1 | 2 | 4 | 8 | 20 |
|---|---|---|---|---|---|---|---|---|
| dog | 0.7 | - | S | S | S | S | S | S |
| hydrant | 0.95 | K | K | S | S | S | S | S |
| bench | 1.0 | W | K | K | S | S | S | S |
| bush | 1.2 | W | K | K | S | S | S | S |
| car | 1.5 | . | - | - | K | S | S | S |
| road sign | 2.6 | W | W | K | S | S | S | S |
| bus | 3.3 | . | . | . | W | K | S | S |
| semi truck | 4.1 | . | . | . | . | W | K | S |
| street lamp | 7.0 | . | W | W | K | S | S | S |
| palm | 7.2 | . | . | W | K | K | S | S |
| tree | 7.8 | . | . | W | W | K | S | S |
| pine | 8.4 | . | . | W | W | K | S | S |
| oak | 10.7 | . | . | . | W | K | K | S |
| giant tree | 21 | . | . | . | . | W | K | S |

| R | kinds tried | largest swallowed, size / R | knocked over, size / R | height of the highest swallowed / height of the hero | farthest it was taken from, R (middle to middle) |
|---|---|---|---|---|---|
| 0.3 | 51 | 1.12 | 1.8 to 3.0 | 0.44 | 2.4 |
| 0.6 | 69 | 1.25 | 1.3 to 2.8 | 0.50 | 2.4 |
| 1 | 77 | 1.20 | 1.3 to 3.0 | 0.63 | 2.3 |
| 2 | 84 | 1.25 | 1.3 to 3.0 | 0.59 | 2.0 |
| 4 | 83 | 1.17 | 1.4 to 2.8 | 0.76 | 1.9 |
| 8 | 86 | 1.13 | 1.4 to 3.0 | 0.60 | 1.8 |
| 20 | 82 | 1.20 | 1.3 to 2.6 | 0.50 | 1.65 |

"Size" is the game's own number for a thing, for tall thin ones less than the height: a lamp of 0.76 of the hero's height goes in at R 4, a tree of that height does not. Things were set still, cars out of the traffic. From the code: reach 1.35 R + 0.5 of the small-size unit + half the thing's radius, all round, no bite needed (eatEntities); under 0.045 R trodden flat; a rival is swallowed from 1.3 times its size, a fallen one from 1.12.

**Plants for a small hero** (`PLANTS=1 PART=eat R=0.3,0.4,0.6,1`, six sizes of every plant; height over the hero's). The web has no hedges, flowers or reeds that can be eaten; its planters stand from 1.16 m up.

| R | bush whole | bush knocked over | bush stands | tree | small things (shells, pebbles, kelp) |
|---|---|---|---|---|---|
| 0.3 | none | none | 1.40 to 2.48 (the smallest is 0.97 m) | none in reach of the size limit | all whole, up to 0.29 |
| 0.4 | none | 1.05 | 1.20 up | 3.45 up stand | all whole |
| 0.6 | none | 0.70 to 1.02 | 1.31 | 2.30 up stand | all whole |
| 1 | 0.42 | 0.48 to 0.79 | none | 1.38 knocked over, 1.73 up stand | all whole |

**The bite** (left click) is for rivals. From the code, not measured: 1.7 R + 0.7 of the rival's R in front, 70 degrees to each side (Monster.bite).

## People
The hero walked through the town for 60 s.
| R | people near | began to run | distance when they began (10 %, middle, 90 %) | people eaten in 60 s |
|---|---|---|---|---|
| 0.3 | 60 | 0 | | 0 |
| 0.6 | 105 | 0 | | 0 |
| 1 | 205 | 1 | | 0 |
| 2 | 288 | 0 | | 23 |
| 4 | 584 | 307 | 42, 46, 50 m | 56 |
| 8 | 988 | 618 | 74, 82, 90 m | 172 |
| 20 | 1,365 | 1,292 | 144, 228, 264 m (cut off by my search radius) | 599 |

Their speed could not be measured this way: people far away are moved only every few steps. From the code (js/reactions.js:250): 3.6 to 6.4 m/s by fear, times a factor of the person, after 0.08 to 0.5 s of standing startled; children 0.78 of that. Small animals bolt from a hero that could eat them only within 4 x (R + their size), and never faster than 0.8 of the hero's speed (js/reactions.js:98 and 103): a small hero always catches them.

## Growing
The game's own computer player as hero, no rivals, no army. City 3 runs, middle one; isles 2 runs; far 2 runs.
| from R to R | seconds | meals a minute (3 runs) |
|---|---|---|
| 0.3 to 0.6 | 53 (52 to 62) | 24 to 32 |
| 0.6 to 1 | 36 (36 to 47) | 64 to 69 |
| 1 to 2 | 49 (43 to 49) | 39 to 71 |
| 2 to 4 | 57 (43 to 69) | 133 to 324 |
| 4 to 8 | 54 | 1,290 to 1,716 |
| 8 to 20 | 90 (90 to 102) | 5,500 to 9,600 |
| 20 to 50 | 82 | 5,100 to 6,200 |
| 50 to 110 | 114 (102 to 114) | 1,200 to 1,800 |
| 110 to 300 | 109 (75 to 153) | 34 to 96 |
| 300 to 1000 | 117 (96 to 181) | 81 to 122; started at 300: 222 to 308 |
| 1000 to 1e4 | 174 | 193 to 387 |
| 1e4 to 1e5 | 142 to 153 | 243 to 295 |
| 1e5 to 1e6 | 155 to 166 | 274 to 326 |

The same seconds in every run from R 4 to 50 mean that the game holds growth to a pace there; more food does not make it faster. A person grows slower than this player; how much was not measured.

## Eye and picture
| R | 0.3 to 1 | 2 | 4 | 8 | 20 | 50 | 110 to 1e6 |
|---|---|---|---|---|---|---|---|
| eye's distance / R while growing | 10.5 | 8.5 | 7.2 | 6.6 | 6.2 | 6.1 | 5.7 to 6.0 |

Field of view 62 degrees at every size, 8 more in a dash. Right after a size is set (not grown into) it is less, down to 5.25 R. Largest change of distance / R: 0.1 % from step to step and 3 % within a second, from R 0.3 to 9,000 in three runs. In runs that began at R 300 or 10,000 it was 0.8 % and 19 %, only in the first seconds, while the view settled. Measured is the length of the arm; the picture itself at the change of worlds was not looked at.

## Heat ray
| R | 4 | 8 | 20 | 50 | 120 | 300 | 1000 | 1e4 | 1e5 | 1e6 |
|---|---|---|---|---|---|---|---|---|---|---|
| level | 1 | 2 | 3 | 3 | 3 | 3 | 3 | 3 | 3 | 3 |
| reach, R | 15.6 | 14.3 | 13.9 | 13.0 | 12.6 | 21.1 | 15.0 | 18.0 | 24.5 | 13.6 |
| reach | 62 m | 114 m | 278 m | 650 m | 1.5 km | 6.3 km | 15 km | 180 km | 2,450 km | 13,600 km |
| catches after, s | 0.22 | 0.27 | 0.35 | 0.47 | 0.53 to 0.72 | 0.53 | 0.53 | 0.53 | 0.53 | 0.53 |

F held for 3 s in five directions. Level and into the sky it is equally long. Steepest up 65 degrees at every size (62 at R 120). To the side it follows the view at once by 53 to 56 degrees of the 57 asked for; the body turns after it. Down it went to 22 to 30 degrees and ended on the ground at 1 to 3 R; neck and torso allow 50 (js/aim.js:13). Aim held still: 0 to 0.03 degrees of movement a step, up to 0.2 when aimed at the ground, and more only at R 120 (0.65 up, 2.0 to the side), where the world changes. Not before R 2.8. Width of what it hits: 0.5 R at level 1, 0.58 at 2, 0.74 at 3.

## Who is swallowed
Free Play, R 8, three rivals, one swallowed: two were left after 30 s and still two after 300 s. Nobody new appeared. One run, only Free Play.

## Not measured
The port (after the fixes, as ordered). Other species. Speed of people. The bite on rivals. Feet from R 100 on.
