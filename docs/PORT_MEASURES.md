# Web version and port side by side, by size

Port: h33/join9 (00aadca7) of 2026-12-25, DEEPMAW, measured with the rules alone, no engine: `dotnet run -c Release --project godot/test/measure -- move|swim|eat|reach|ray|people|cars|eye|back`. Web: docs/WEB_MEASURES.md, the same definitions. One run a value unless it says otherwise. **R = height / 2.3.** "Now" is the state after the mends of this entry; where there is no "now", nothing was changed. Values marked **(?)** I do not trust; the reason stands beside them.

## The ten largest gaps, by how much a player feels them

| # | What | Web | Port | File | State |
|---|---|---|---|---|---|
| 1 | **From R 11 on people were trodden flat instead of eaten.** 60 s through the town at R 20 | 599 eaten | 0, now 207 | core/Monster/Monster.cs (took the bare size of a thing, not the measure the web compares) | mended |
| 2 | **Growth stalls in the isles**: R 256 to 512; 1024 to 2048; 2048 to 4096 | 69; 52; 52 s | 140; 83; 298 s (?) | core/Monster/Growth.cs, core/Scale/Ladder.cs; often a rival is near | open, modes lane |
| 3 | **The eye is closer** at every size | 10.5 R small, 8.5, 7.2, 6.6, 6.2 R at R 2, 4, 8, 20 | 9.8; 7.55, 6.18, 5.49, 5.07 R | core/Play/EyeArm.cs | **closed, h33/pc:** 10.6, 8.5, 7.2, 6.55, 6.16 R settled |
| 4 | **People notice a large hero too late** (middle distance when they start to run) | 82 m at R 8, 228 m at R 20 | 51 and 91, now 86 and 200 m | core/Street/Mind.cs, Alarms | mended |
| 5 | **A small hero turned sluggishly**: half turn at R 0.3 to 2 | 0.38 to 0.40 s | 0.62, now 0.42 s | core/Monster/Monster.cs, Walk | mended |
| 6 | **A hatchling swims and dives half as fast**: R 0.6 on top; dived | 13.4; 27 R/s | 6.8; 6.5 R/s | core/Monster/Monster.cs, Wet and Cruise. On purpose: chapter 1 is balanced on it | open, needs a decision; story |
| 7 | **The dash is short and sharp instead of long**: top speed at R 4, 8, 20 | 22.5, 36.5, 72 m/s | 40.8, 70.4, 123 m/s, over in a third of the time; the way is nearly equal (7.4, 6.2, 5.2 R against 8.1, 7.2, 5.5) | core/Combat/Tuning.cs, DashFar and DashTime | open, fight lane: the duels are balanced on it |
| 8 | **Giants run where the web's swim**: R 300 to 1e5 | 1.07 to 1.23 R/s | 1.72 to 1.79 R/s | core/Monster/Monster.cs, GiantPace; the sea there is only 0.1 to 0.8 R deep (core/World/Island.cs) | open, on purpose as it seems |
| 9 | **A hatchling's steps were too long and too slow**: R 0.3 | 3.6 a second | 2.4, now 3.4 | core/Monster/Monster.cs, StrideLength | mended |
| 10 | **From R 20 on nothing is eaten beside and behind the hero** (small things, middle to middle) | full circle, 1.65 R | 1.25 R ahead, 0.65 R beside, 0.35 R behind | core/Monster/Monster.cs, Takes | open, on purpose |

Number 1 is still a third of the web's. Not looked into: how many people live in each town, and that the hero of the measurement walks a fixed way.

## Walking and feet (port; web in brackets)
| R | walk, R a second | half turn, s, before / now | steps a second, before / now | no sole down, before / now | dash top, m/s | dash, way in 1.6 s |
|---|---|---|---|---|---|---|
| 0.3 | 9.4 (9.4) | 0.62 / 0.42 (0.38) | 2.4 / 3.4 (3.6) | 44 / 11 % (60) | | |
| 0.6 | 7.6 (7.6) | 0.62 / 0.42 (0.38) | 2.4 / 2.8 (2.8) | 29 / 12 % (54) | | |
| 1 | 6.5 (6.5) | 0.62 / 0.42 (0.38) | 2.4 / 2.6 (2.4) | 16 / 12 % (52) | | |
| 2 | 4.2 (4.2) | 0.62 / 0.42 (0.40) | 1.8 (1.6) | 16 % (47) | | |
| 4 | 2.8 (2.8) | 0.65 (0.65) | 1.2 (1.2) | 10 % (34) | 40.8 (22.5) | 7.4 R (8.1) |
| 8 | 2.0 (2.0) | 1.95 (1.95) | 1.2 (1.2) | 0 (9) | 70.4 (36.5) | 6.2 R (7.2) |
| 20 | 1.4 (1.45) | 2.78 (2.8) | 1.0 (1.0) | 0 (10) | 123 (72) | 5.2 R (5.5) |
| 50 | 1.3 (1.24) | 3.62 (3.6) | 0.8 (1.0) | 0 (12) | 270 (156) | 5.4 R (4.5) |
| 100 | 1.3 (1.27) | 3.90 (3.9) | | | 494 (312) | 5.3 R (4.4) |
| 300 to 1e5 | 1.72 to 1.74 (1.07 to 1.2) | | | | | |
| 1e6 | 1.32 (1.20) | | | | | |

90 % of the speed is reached after the same time as in the web. The run key, x 1.35, exists only in the port. Fewer moments without a sole on the ground is better than the web, not a gap.

## Swimming, R a second after 3 s
| R | 0.3 | 0.6 | 1 | 2 | 4 | 8 | 20 | 300 |
|---|---|---|---|---|---|---|---|---|
| on top (web) | 7.0 (9.4) | 6.8 (13.4) | 14.6 (14 to 17) | 8.6 (9.1) | 4.9 (4.4) | 3.8 (3.3) | 4.0 (1.9) | 1.79 (1.28) |
| dived (web) | 6.2 (11.3) | 6.5 (27) | 15.7 (19.5) | 9.2 (10.4) | 5.3 (5.7) | 3.9 (3.5) | 4.8 (2.1) | |

R 20 builds up to 5.6: on purpose ("Haul" in Monster.cs). R 50 and 100 (?): the water there was only 0.7 to 1 R deep, not used.

## Eating
- Reach to a small / a large thing: 1.90 / 2.20 R all round at R 0.3 to 1; 1.60 / 2.15 at R 4; 1.45 / 2.15 at R 8; from R 20 see gap 10. The web took things from 2.4 R (R 0.3) down to 1.65 R (R 20), its number is the farthest of about 80 things, mine is found by trying, so differences under 0.3 R say nothing (?).
- Trees and lamps nearly alike: a lamp of 7.5 m falls at R 2 and goes in whole at R 4 (web the same). A tree of 4.1 m falls and is eaten in bites at R 2 and 4, whole from R 8.
- Cars: at R 2 the web knocks them over; in the port 13 of 24 were turned or pushed, at R 4 19 of 24 were eaten (web: whole). At R 1 1 of 24 moved.
- Meals a minute of a clumsy player on the beach at R 0.3, 0.6, 1, 2, 3 (measured by the core lane): 18, 41, 77, 65, 72 (web 14, 32, 42, 57, 43).

## People, 60 s through the town
| R | ran at, middle, before / now | web | eaten, before / now | web |
|---|---|---|---|---|
| 0.3 to 1 | nobody | nobody | 0 | 0 |
| 2 | 22 (145 of 1,835 people) | nobody | 43 / 43 | 23 |
| 4 | 27 / 43 m | 46 m | 52 / 45 | 56 |
| 8 | 51 / 86 m | 82 m | 121 / 116 | 172 |
| 20 | 91 / 200 m | 228 m | 0 / 207 | 599 |

They run 3 to 5.7 m/s; the web's code says 3.6 to 6.4.

## Eye, ray, rivals, growth
- Eye settled, R 0.3 to 1e6: 9.8, 9.8, 9.8, 7.55, 6.18, 5.49, 5.07, 4.91, 4.86, 4.8 R. The web while growing: 10.5, 10.5, 10.5, 8.5, 7.2, 6.6, 6.2, 6.1, 6.0, 5.7 to 6.0. Settled against growing is not quite the same thing: the web too went down to 5.25 R where a size was set and not grown into, so part of this gap may be that (?).
- Ray: full strength reaches as far as the web's (15.6 to 12.4 R), a weaker rest goes on to four times that. Up 80 degrees (web 65), down 66 (web 22 to 30 seen), catches after the same time, no jitter. Better than the web.
- A swallowed rival does not come back (300 s, Free Play); a duel ends at once. As the web.
- Growth, 4 seeds, `godot/test/modes pace` (?: few runs, wide spread, the players are not the same): R 256 to 512 140 s (longest 235; web 69), 1024 to 2048 83 s (241; 52), 2048 to 4096 298 s (2 runs; 52). Faster than the web: 4096 to 1.6e4 18 s (47 to 52), 1.3e5 to 2.6e5 13 s (48).

## Not measured
Other species. The bite on rivals. The picture itself. Anything on a real graphics card.

## Ten matches of ten minutes
`measure -- long`: DEEPMAW, GORMAUL, SKRITCH and FERROX as the hero, from R 0.3 to the solar system, played by the test player; a short match is followed by the next until ten minutes are full. Each was played twice. No engine, no picture, no story.

| Match | Ends |
|---|---|
| Duel, DEEPMAW against FERROX, R 2.2 | 5 matches: 3 won, 1 lost, 1 cut off |
| Duel Brutal, SKRITCH against GORMAUL, R 12 | 9 matches: 8 lost, 1 cut off |
| Feast, GORMAUL R 1.1 and FERROX R 5 | the clock ran out at R 34 and 36 |
| Free Play: DEEPMAW R 0.3, SKRITCH R 1.1, FERROX R 60, GORMAUL in the archipelago | still running after ten minutes |
| Free Play, solar system | 1 won after 369 s |
| Survival, 4 hunters | 1 lost, 1 won, 1 cut off |

- Errors: none. Numbers that are none: none. Both plays end in the same sum, 10 of 10. Memory from minute one to the end: at most 5 MB more (Free Play).
- **One fault, mended:** Free Play, seed 15: a FERROX of R 0.89 stood between two rocks for 196 s; the animal it wanted lay behind them, and it chose the same one anew every six seconds (core/Modes/Forage.cs). Now it gives it up after about ten seconds. After that nobody stood on one spot for longer than 12 s in any of the matches.
- Not a fault of the rules, but to look at: SKRITCH at R 12 lost every Brutal duel in 55 to 85 s. The level is meant to be won about one time in five; eight matches are too few to say it is not.
- **A ray that one guest never saw:** in one state of my changes net_fights lost 1 of 35 rays on a line that loses 3 % of its packets; in the final state none. So it is a matter of luck which packet is lost, and it is not mended (online lane).
- **The first step of a match** (Free Play, R 0.4) takes 12 to 17 ms where 12 are allowed, without my changes too: 14.2, 11.9 and 13.9 ms in three runs. Crowd 7 to 8 ms, Scurry 5.

## Second round (merged with h33/join9 c35b96f8)
The table at the top is the state before this round. What changed since:

| Gap | Before | Now | Web |
|---|---|---|---|
| 1, people eaten in 60 s, R 11 / 15 / 20 / 25 | not measured / - / 207 / - | 207 / 315 / 429 / 475 | 292 / 474 / 596 / 174 |
| 10, reach to a small thing at R 20: ahead, beside, behind | 1.25, 0.65, 0.35 R | 1.35, 1.30, 0.35 R | 1.65 R all round |
| 6, swimming, R 0.3 and 0.6, R a second | 7.0, 6.8 | 9.3, 13.7 | 9.4, 13.4 |
| 6, dived, the same | 6.2, 6.5 | 11.0, 18.5 | 11.3, 27 (one run) |
| 2, growth with a rival near, good player, 48 climbs to R 8,200: doublings over four times the web's time; the longest climb | 3 of 259; 23.6 min | 1 of 249; 17.3 min | |

- **Gap 1 was the reach, not the people.** The town has 3,248 people (268 indoors at the start). A hero of R 20 passes about as many a square metre as in the web, and nobody runs out of its way for good. 465 of them came within 1.65 R, the web's reach. With 1.0 R beside it, as asked for, it was 355 at R 20, 60 %; two thirds took 1.15 R (measured 1.30 with the size of the thing). From R 35 on people are too small in both versions and are trodden flat: 0 eaten in the web as well.
- **Gap 2 is not food.** Without a rival near every doubling from R 32 to 8,200 is as fast as the web's or faster. The slow ones have a rival near for 74 to 100 % of the time: two of nearly equal size, neither wins, neither eats, for up to ten minutes. Below R 50 a rival let go after 28 s; above it never did. Now it leaves after a minute of fighting in all and lets the player alone for a minute. A normal player's whole climb hardly changes: 9.4 and 9.3 minutes in the mean, over twice the web's time 11 and 10 of 261 doublings.

## The Atomic Breath
Both versions ask for 120 living things and R 28. `measure -- breath 6` (a player like a person, two rivals, six seeds); web: `PART=grow START=0.6 tools/dev/measures.js`, its computer player.

| | R at which it comes | minute | living things eaten by R 28 |
|---|---|---|---|
| web, three runs, from R 0.6 (the port starts at 1.1) | 28, 28, 28 | 5.5, 5.4, 5.5 | 1,510, 1,134, 931 |
| town first: DEEPMAW, FERROX, GORMAUL, SKRITCH, before | 28 to 35 in 21 of 24 | 3.0 to 7.0 | 81 to 490 |
| the other three, before | 89,059; 374,059; 378,568 | 12.2; 13.9; 16.9 | 101, 92, 81 |
| the same three, now | 149; 206; 163 | 6.6; 7.6; 8.9 | |
| off the island at R 16, before | 28 in 17 of 24; 95,865 to 382,385 in 4 | 3.2 to 10.7; 13.0 to 17.9 | 69 to 421 |
| the same four, now | 155; 30; 76; 469 | 7.8; 5.9; 5.5; 8.3 | |

Three of the 24 that leave early never got it, before and now: one was eaten, two were held at sea at R 16 and 18 by my own rule never to go back (not a player's way).

The reason: from R 28 to 89,000 nothing living was on the menu. Whoever left the first island with fewer than 120 waited until then. The threshold is as it was; now the people aboard and ashore count: a ship 5, a block of houses 8, an islet 2, an island 10, a whole town 40. Rivals still never get it.

## Ten long matches again
On this state, each twice: no errors, the same sums, at most 3 MB more, nobody on one spot for longer than 12 s.
