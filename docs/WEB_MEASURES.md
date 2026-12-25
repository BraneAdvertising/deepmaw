# What the web version really does, by size: WORK IN PROGRESS, stopped 2026-12-25

Measured in the running web version (h33/next ce123b0d, DEEPMAW, keys as a player has them, 60 steps a second) with `PART=move|ray R=0.3,8 node tools/dev/measures.js`. One run each. R is the real radius (height / 2.3). Only the sizes below are measured; the rest of the list and eating, people, growth and what comes back are NOT.

| | R 0.3 | R 8 | R 300 (second world) |
|---|---|---|---|
| walking, m/s (radii a second) | 2.81 (9.4) | 16.3 (2.0) | on land not measured, it swims |
| 90 % of the speed after | 0.27 s | 0.33 s | |
| turning round by 180 degrees | 0.38 s | 1.95 s | |
| steps a second; way of a step | 3.6; 2.6 R | 1.2; 1.7 R | |
| no sole lower than 0.03 R above the ground | 60 % of the time | 9 % | |
| highest a sole goes; head up and down | 0.52 R; 0.17 R | 0.24 R; 0.39 R | |
| dash (level 2) | | 36.5 m/s at most, 1.55 s, 7.2 R in 1.6 s | |
| swimming with the head out, m/s (radii a second) | 2.87 (9.6) | 22.5 (2.8) | 387 (1.3) |
| eye's distance; view | 10.4 R; 62 degrees | 6.7 R; 62 | 5.3 R; 62 |

How: walking, feet = 5 s with W on level ground without houses, bones of the soles watched. The share without a foot on the ground hangs on the 0.03 R: compare only with the same limit. Swimming = 3 s with W in water deeper than 6 R.

| Heat ray | R 4 (level 1) | R 20 (level 3) |
|---|---|---|
| reach, also into the sky | 62 m (15.6 R) | 278 m (13.9 R) |
| catches after | 0.22 s | 0.35 s |
| jitter from step to step, aim held still | 0 degrees | 0 degrees |
| steepest ray upwards seen in the run | 65 degrees | 65 degrees |

How: F held for 3 s, longest beam and its direction read. The view was set by the script; js/aim.js gives the limits of neck and torso as 65 degrees up, 50 down, 70 to the side, and lets the player's view go up past the hero while it fires. Downwards not usable: the body turned in that run.

## From the code, not measured
- Swallowed whole: things up to 1.25 R long or high, that is 0.54 of the hero's height; below 0.045 R they are trodden flat (js/monster.js EAT_MAX, EAT_MIN).
- Reach of eating: a full circle round the hero, 1.35 R plus half the thing's radius plus a little for small heroes; no bite and no aiming needed (eatEntities).
- Knocked over by walking into it: things from 1.25 R up to 2.4 times that, 3 R (js/combat_core.js topBig). Bigger ones are a wall.
- A rival is swallowed from 1.3 times its size, a fallen one from 1.12.
