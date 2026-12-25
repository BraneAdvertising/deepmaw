# The engine version, looked at with a buyer's eye (test lane, port/next 355a0ca7, 2026-12-24)

How: single pictures, 960 x 540, software card, test player in control, 8 steps a second. Chapters 1 to 6 at the title, 3 s and 14 s of play; Duel, Survival, Free Play at R 300 and in rain. Night, sunset, R 20, R 60, Feast and the 33 pictures of the interface are from b51681fc, a few hours older; marked (old).
Not judged: movement, frame rate, sound, Together, chapters 7 and 8, High against Ultra. One picture is one moment: "how often" is unknown wherever no number stands. Causes are guesses unless a file is named. What the play lane already lists (docs/PLAYTEST_PORT.md on port/next) is not repeated.

## Ranked

| # | How bad | Where | What one sees | Picture | Lane |
|---|---|---|---|---|---|
| 1 | serious | Chapters 3, 4 | **Something stands between the camera and the hero.** Chapter 3 at 0:14: the camera seems to stand inside a vehicle and look out through it: two dark slabs over half the picture, the hero's head and back cut off. Chapter 4 at 0:14: a bus covers the body, only the head shows. Chapter 4 at 0:03: the corner of the hospital cuts the hero in two, half the picture is wall and lamp post. 3 of the 12 play pictures, and both chapters in which the hero is small among cars. In chapter 2 people in front are faded. Read in the code: game/Camera/ChaseCamera.cs draws the arm in for houses only (`Free(town, ...)`, `town.Solid`), it does not ask for the cars of `World.Crowd`; what the hospital does by itself (WardView) was not enough at 0:03. Not tried: cars that count for the arm, or thin out like people | [3, 4](art/port_look/ch3_4.jpg) | camera (core) |
| 2 | serious | Rain by day, chapter 1 | **White egg-shaped blobs float in the air**, up to the size of the hero's foot, sharp and without a reason: four of them in the rain picture, one under the hero in chapter 1. Look like single pieces of spray or foam seen too large | [modes, lower right](art/port_look/modes.jpg) | effects |
| 3 | serious | Free Play, R 300 | **FERROX lies flat in the air above the sea**, a heap of boxes one cannot read as a robot, its shadow and its spray well below it; GORMAUL stands in the same spot, an arm through or round it. Not known whether it is held, leaps or falls | [modes, upper right](art/port_look/modes.jpg) | kaiju, fight |
| 4 | serious | Survival | **The player is hard to find**: a small dark figure at the lower edge, against dark asphalt, half behind the buttons, a car bonnet in front. The middle of the picture is an empty crossing | [modes, lower left](art/port_look/modes.jpg) | modes, camera |
| 5 | middle | Chapters 1, 2, 5 | **Shadows and faded things are made of coarse dots.** The hatchling stands in a cloud of dots, a faded bather is a dot screen from head to foot, the hero's tail in chapter 5 too. At 540 lines it is at its worst; not seen at 1080 | [1, 2](art/port_look/ch1_2.jpg), [5](art/port_look/ch5_6.jpg) | look |
| 6 | middle | Chapter 5 | **The first thing is an empty meadow.** The title shows a barricaded street full of soldiers; play begins on the beach, 370 m away, and 14 s later there is still no soldier, 0/3 and 0/12, 225 m to go | [5](art/port_look/ch5_6.jpg) | story |
| 7 | middle | Chapter 4 | Its goals fall too fast: 7/7 staff and 6/6 patients after 14 s. The test player's doing; a person will be slower, how much is not known | [4](art/port_look/ch3_4.jpg) | story |
| 8 | middle | Chapter 4, title | The title lies on the sign with the same words. That sign is ragged, its letters doubled; EMERGENCY runs across windows | [4](art/port_look/ch3_4.jpg) | story |
| 9 | middle | Chapter 6 | **Hangar 9 looks like a cardboard box**, taller than the town round it, plain walls, no foundation. In the title its sign is cut by the black bar. Brown light over everything makes the picture dull | [6](art/port_look/ch5_6.jpg) | story, look |
| 10 | middle | Everywhere | **The interface covers much of a small screen**: four dark panels on top, the goals, five buttons, a map with a fifth of the width. The names of buttons that are not charged yet ("Atomic", "Stomp") cannot be read on sand or snow-white floors | all | interface |
| 11 | middle | Chapters 5, 6 | The distance of the goal's sign disappears under the name plate ("370 m", "225 m"); the plate hides part of the town exactly where the sign leads | [5](art/port_look/ch5_6.jpg) | interface |
| 12 | middle | Chapters 3, 4 | The subtitle still lies over the last lines of the goals ("wanted", "27 %", "0/1"). In chapter 5 it has moved aside, with five goals and a long line it has no room | [3, 4](art/port_look/ch3_4.jpg) | interface |
| 13 | middle | All maps | The town on the map is a grey blot without a street. The interface's own pictures show a street grid; the matches do not | all | interface |
| 14 | small | Rain by day | Hard sun shadows under a closed grey sky | [modes, lower right](art/port_look/modes.jpg) | look |
| 15 | small | Trees near the camera | Crowns are flat, hard-edged paper shapes of two greens. Beside the photographed hero they belong to another game. From R 20 up they look right | [1](art/port_look/ch1_2.jpg), [modes](art/port_look/modes.jpg) | nature |
| 16 | small | Chapter 1, opening | The hero's body under water is a pale see-through shape with a straight edge at the water line; the breakers on the horizon stand there like a wall | [1](art/port_look/ch1_2.jpg) | look, sea |
| 17 | small | Survival | "They are looking for you" and "they hunt you in 0:31" at the same time (also the play lane's no. 19) | [modes](art/port_look/modes.jpg) | modes |
| 18 | small | Menus (old) | At 960 x 540 QUIT and whatever stands under SETTINGS on the title are below the edge; START covers "Difficulty" in Duel; "Growing back" lies on the edge of the comic panel | none kept | interface |

If only three are done: 1, 2, 4. They are met in the first minutes, and by everybody.

## Looked at again on c64b85b1 (chapters 1, 3, 4, Survival, R 300, rain; [sheet](art/port_look/again.jpg))
- **1, partly better.** Cars and buses before the hero now thin out to dots: in chapter 4 at 0:14 the whole hero can be made out behind the bus. Still there: the hospital corner that cuts the hero in two at 0:03. New picture: chapter 3 at 0:14, the hero's own near half is a cloud of red-lit dots over a third of the screen (the test player walked elsewhere this time, so it is not the same spot).
- **2, gone in the rain** in the same picture as before. The one white blob in chapter 1 at 0:03, between Dash and Stomp, is still there.
- **3, unchanged**: FERROX in the air over the sea beside GORMAUL.
- **5, unchanged**, and met more often now that cars thin out by dots as well.
- **11, not looked at again** (chapters 5 and 6 were not repeated). **12, better**: the line now stands beside the goals in chapters 3 and 4.
- **13, unchanged.** **4, little better**: the person now crouches properly and is lighter, but still sits at the lower edge above the buttons. **17, unchanged.**

## Third look, on 04da2aac (all 18 points; chapters 7 and 8 for the first time)
Struck: ~~2 in rain~~, ~~12~~ (the line stands beside the goals in chapters 2 to 7, 960 x 540).

| # | State | What the picture shows |
|---|---|---|
| 1 | half done | cars and buses thin out. Open: the hospital corner in chapter 4 at 0:03; in chapter 3 at 0:14 the hero's own near half as red-lit dots over a third of the screen ([3, 4](art/port_look/ch3_4_third.jpg)) |
| 2 | nearly done | gone in rain. One white blob in chapter 1 at 0:03 left |
| 3 | open | FERROX still in the air over the sea at R 300 |
| 4 | little better | the person crouches properly, still at the lower edge above the buttons |
| 5 | open | dots under the hatchling, on bathers, on the tail in chapter 5, and now on cars |
| 6 | open | chapter 5 starts in the same empty meadow, 370 m away |
| 7, 8, 9 | open | chapters 4 and 6 unchanged |
| 10, 11, 13 | open | names of uncharged buttons, distance under the name plate, town as a grey blot |
| 14 | not judged | the match now starts at another place; the shadow there is soft |
| 15, 16, 17 | open | unchanged |
| 18 | not looked at again | menus are from b51681fc |

New, chapters 7 and 8 ([sheet](art/port_look/ch7_8.jpg)):

| # | How bad | Where | What one sees | Lane |
|---|---|---|---|---|
| 19 | serious | Chapter 7, 0:14 | **Under water the hero can hardly be seen**: a dark blue shape on dark blue, the lure without light. No bed, no boat above, nothing that says where up is. The whole chapter is a hunt from below | look, sea |
| 20 | middle | Chapter 8 | The count "0/1" is printed over the end of "Atomic breath on a downed FERROX" | interface |
| 21 | middle | Chapter 8, 0:03 | FERROX stands exactly behind the hero: only its shoulders show beside it, in the first seconds of the big duel | camera, story |
| 22 | small | Chapter 7 | The hero's arrow and a sign lie outside the round map, over the picture | interface |

Good: the title pictures of 7 and 8; FERROX on the shore in the rain; the light of chapter 8.
The first three now: 19, 1, 4. Not looked at: movement and Together.

## The far lands after the joining by hand, on 7e408f6f ([sheet](art/port_look/far.jpg): R 40, 300, 5000 from above to below; one still each, 11 h, clear)
No holes in the sea, no island that floats, is sunk or cut off, no hard edge between near and far sea; coasts have their shallow water at all three sizes. In order as far as stills show.
| # | How bad | Where | What one sees | Lane |
|---|---|---|---|---|
| 3 | open | R 300, 2 s after the start | FERROX still in the air, its shadow far below on the sea, another monster through it | kaiju, fight |
| 23 | small | R 40 | a dark, straight-edged square of dots on the root of the hero's tail | kaiju, look |
| 24 | small | R 5000 | the cloud field on the right has a fine regular comb pattern | sky |

## Last look, on 212bab72 ([sheet](art/port_look/last.jpg); chapters 1, 3, 4, 5, 7, 8, R 300, Survival; one still each)
Struck: ~~1~~ (hospital: walls before the hero are gone; chapter 3: the hero is whole), ~~2~~, ~~6~~ (chapter 5 begins in the street, 70 m from the block), ~~11~~ in chapter 5, ~~19~~ (the hero is drawn in light under water, the lure shines), ~~20~~, ~~22~~. 21 better: FERROX stands beside the hero. 3 not to be judged: FERROX is not in the picture this time.
Open: 4 (the Survival player low at the edge), 5 (dots under the hatchling), 10 (names of uncharged buttons on white floors), 13 (town as a grey blot), 17. Not looked at again: 7 to 9, 14 to 16, 18, 23, 24. New and small: in chapter 7 the hero is so clear a line drawing that it looks like a hologram.

## Good, please keep
Title cards of chapters 2, 3 and 5. The beach of chapters 1 and 2, now real things instead of toys. The town at night from R 20 (old). Water, wet sand and foam at every size. R 60 over the coast (old): scale is felt at once. Hero's skin in every light. Fields run up to hedges now, no more razor-edged rectangles.

## Gone since b51681fc
Toy barrels and dogs on the beach; a green and a grey bin that covered the hero in chapter 2; fields with bare straight edges.
