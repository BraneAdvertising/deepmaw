# Playing the engine version like a newcomer (play lane)

`bash tools/port/play.sh <dir> Hunt,Duel,start --quality=high` starts the game at its title with an empty save and drives it with real mouse and key events (game/Play/PlayDriver.cs; `--pad`: with a gamepad); a picture every 16 to 60 s, all looked at. Numbers come from many matches without a picture (`dotnet run -c Release --project godot/test/play -- duel 24`). The player: core/Play/HumanPilot.cs sees only what is before its camera, answers a claw late or not at all, taps 4 to 7 times a second. Story and Survival use the test players of those lanes. Not judged: sound, frame rate, loading, stalls (software card), how it feels in the hand, movement (single pictures).

# Round 3b, 2026-12-24, last hour

Chapters 1 to 3 on port/next 9e7f7521 (Medium, scenes skipped), chapter 9 to 3:02 on the same; chapter 1 for two, 1:18 of play, and the numbers on bddffe03. One run each. Ranked:

| # | How bad | Where | What a player meets | Evidence | Lane |
|---|---|---|---|---|---|
| 1 | serious | Free Play, Normal | **Still nobody can lose.** 8 matches of 25 minutes, 3 rivals, with rivals that come into the shallows (dc3eacff): seized 0, swallowed 0, down once in all; 12 to 19 rivals eaten a match. **Why:** in the traced match (seed 3) looked at every 40 s from 3:20 to 14:42, the rivals had 0.3 to 1.04 times the hero's radius, about equal only at 10:00 to 10:40, and they need 1.3 times his to swallow him. On Hard: seized 7 times in 8 matches, swallowed in one | numbers | modes |
| 2 | serious | Chapter 1 for two, 1:18 | The guest's camera stands inside a wooden box: brown boards and dots, no hero | [picture](art/port/play/r3b_story_two.jpg) | core (camera) |
| 3 | middle | Chapter 1 | "Get away from the big fish" is ticked off for two players who stood on the beach ("it cannot reach you here"): who is not in the water has done it without having seen the fish | for two, 0:53 to 1:18, same picture. Alone the fish did bite: 40 % health at 1:42 | story |
| 4 | middle | Chapter 1 | The wounds of the big fish are gone at once: 40 % health at 1:42, 100 % at 2:02; 75 % at 1:02, 100 % at 1:22 | log | story |
| 5 | middle | Chapter 1, surf | Behind the hero stands a white wall with dark holes, like soap | 1:42, [picture](art/port/play/r3b_chapter1.jpg) | sea |
| 6 | middle | Chapter 1, last shot | The hero is pale and see-through under water, as if a ghost | [picture](art/port/play/r3b_chapter1.jpg) | sea, story |
| 7 | middle | Chapter 9 | The goal is growth alone and it comes by itself: 69 to 245 m in three minutes, health never under 76 % in a picture; "Swallow a rival" is a bonus | [picture](art/port/play/r3b_chapter9.jpg) | story |
| 8 | small | Chapter 9 | Brown dust hides the hero wholly | 2:02, same picture | effects |
| 9 | small | Chapter 1 for two | Both are the same green DEEPMAW, side by side one asks which is oneself; the name over the friend is pale on sand | 0:28, [picture](art/port/play/r3b_story_two.jpg) | online |
| 10 | small | Chapter 1 for two | "A gull circles overhead" is said while the guest's picture shows only his own back and the beach | 0:42, same picture | story, online |

**No. 1 again on h33/modes efde57f9:** the same 8 matches of 25 minutes, with HumanPilot as that branch has it: 2 lost (swallowed at 9:46 with 0.75 km of height and at 22:02), 6 still going, 6 to 16 rivals eaten, down 4 times in all. So one can lose now, late rather than early. It is the same kind of player the modes lane measures with, not a second opinion.

**Better:** chapter 1 lasts 3:22 (1:43 before), chapter 2 2:17 (1:13), chapter 3 2:27 (1:54) and all its goals were reached.
**Chapter 1 for two works** and counts for both. That my player stood still in round 3 was its own fault: it waited for the lobby's page, which stays marked as visible behind the story's screen. A person would have played on.
**Points of round 3 looked at again on bddffe03:** the newsreel's close-up (no. 8) is gone, the face is clear. The gull (no. 4): not seen again, my run ended before it. Space from R 2,000,000, 17 seconds ([picture](art/port/play/r3b_space.jpg)): the map shows bodies (no. 6), the rivals' names are free of numbers (no. 7), a sign names Mercury and Mars, a big start has full claws (no. 13), the hero glows against the black: gone. The lessons about the sea (no. 2) did not come in these 17 seconds; before they came at 0:42 and 1:00, so not proven.
**Not done, time was up:** the friend's evening in one go (only Story and, earlier, Survival and Duel, each in a program of its own); chapters 5 to 8 and 10 to 13; several matches in one program; the gamepad tour.

# Round 3, 2026-12-24 (evening)

State: port/next 65a6c4f9 (the climb in one world, chapters 1 to 10). Free Play as the menu offers it (2 rivals, Normal) from the hatchling to 2.9 km in 14 minutes, Medium; the same mode started at R 2,000, 60,000 and 2,000,000, one minute each; chapters 1 to 4, High, scenes skipped, chapter 1 once more with its scenes. One run each, a picture every 20 to 60 s, all looked at. Wins and growth from matches without a picture.
Not seen: the end of the climb (star, burst, hole) in pictures, chapters 5 to 10, the sizes between the starts. Not judged: sound, frame rate, loading, movement.

| # | How bad | Where | What a player meets | Evidence | Owner |
|---|---|---|---|---|---|
| 1 | serious | Free Play, Normal | **Nobody can lose.** 8 matches of 45 minutes against 3 rivals: seized for swallowing 0 times, swallowed 0 times, down 0 to 6 times, 16 to 28 rivals eaten. Only the first fights hurt (13 % health at 3:02). Easy: the same, 8 matches | numbers | modes, fight |
| 2 | serious | Free Play in space | **The lessons speak of the sea among planets**: "Hold to dive. Under water nobody on land sees you" at 128,115 km, "leap out of the sea" at 3.2 million km | start at R 2,000,000, 0:42 and 1:00, [picture](art/port/play/r3_space.jpg). Coach.cs:32 and 33 ask only whether one swims, not whether one is in space | interface |
| 3 | serious | Free Play, middle and late | **Growth stands still between the worlds**: 1.4 to 1.6 km radius from minute 23 to 34 (seed 1), about 6 km for 8 minutes (seed 7). After 45 minutes 1 of 8 is past R 500 million m on Normal, on Easy 2 of 8 have finished (44 minutes). Who only eats and follows the sign needs 24 minutes from R 20. Part of it may be my player, who runs after rivals | numbers | modes |
| 4 | serious | Chapter 1, gull | **The gull is still a white paper plane** and fills the screen | about 0:40, [picture](art/port/play/r3_gull_face.jpg). Open since round 1 | story |
| 5 | middle | Chapter 4 | **The last people inside cannot be found.** "12 inside" at 1:22 and still at 1:42, every other goal done, and no sign leads to them in the pictures of 1:02, 1:22 and 1:42 | [picture](art/port/play/r3_story.jpg) | story |
| 6 | middle | Space, map | The map is an empty blue sea: no planet, no star, only rivals | all five pictures from R 2,000,000, [picture](art/port/play/r3_space.jpg) | interface |
| 7 | middle | Space, rivals' board | Large numbers lie over the names: "GORMAUL" under "167,125 km" | 0:00 to 1:00, same picture | interface |
| 8 | middle | Newsreel | The first close-up of the hero is nearly black: no eyes, no teeth | 31 s, [picture](art/port/play/r3_gull_face.jpg). Open since round 2 | story |
| 9 | middle | Free Play at sea | A white cloud of spray over the left third at 519 m. Much better than round 2: 1 of 6 pictures at sea | 12:02, [picture](art/port/play/r3_climb.jpg) | sea |
| 10 | middle | From 4.6 km up | The first island lies on a square plate of sand with straight edges; clouds end in jagged white flakes | start at R 2,000, 0:00, same picture | scale, sky |
| 11 | small | Chapter 3 | At a shop front the awning and the sign hide the hero | 0:42, [picture](art/port/play/r3_story.jpg) | core (camera) |
| 12 | small | Chapter 2 | 1:13 of play, health never under 89 % in a picture. The others are longer now | log | story |
| 13 | small | A big start (R 2,000 and more) | All four stand inside each other and all five claws are empty | first two seconds | modes |

**What became of the lead's five:** the match goes on after the last rival: gone. Sunset stays sunset (light until 9:02): gone. Dogs and boards: gone, gull: not. Coach: "Look around" first, "Hold to dive" no longer first: gone in chapter 1. Chapters 1 to 3 short and harmless: 1:43, 1:13, 1:54 (86, 72, 100 s before) and in chapter 3 5 % health at 1:42: better, chapter 2 not.

**Very good now:** the round Earth from 4.6 km on, the flight among planets, chapter 3 in the rain, the bodies' wounds, FERROX and GORMAUL at 138 km.

## Numbers
| | won | state |
|---|---|---|
| Duel, Easy | 37 of 48 (77 %) | 65a6c4f9 |
| Duel, Normal | 29 of 48 (60 %) | 65a6c4f9 |
| Duel, Easy / Normal | 73 / 50 of 96 (76 / 52 %) | 9061e2ec |
| Free Play, 3 rivals, Easy / Normal | 87 / 71 of 96 (91 / 74 %); the first 24: 19 / 17 | 9061e2ec, before the wide climb, when the last rival ended it |
| Survival, skill 0 / 0.3 / 0.6 / 0.9 | outlasted 0 / 41 / 54 / 50 % | 9061e2ec |

Easy is clearly easier than Normal now; with 24 matches that could not be told from chance. Two faults of my own test, mended: it built no isles, so on any state with the wide climb its Free Play numbers before this round's are worthless; and the player turned back at the first island's shore at every size.

## Together, two programs on one machine
Low, 960 x 540. This machine cannot hold two programs for long: the guest was killed for lack of memory in the duel, which is this machine's fault, not the game's.
- **Duel** (65a6c4f9): opens from both titles, 1 of 1; the host waits until the guest has loaded and both start in the same second with the same size. Played 62 s; not to its end between two people. The blocker of round 2 is gone.
- **Survival** (9061e2ec): from the lobby to "Over" on both screens; who is swallowed now reads who did it and watches the friend. On that state the match was offered in the list while the host still loaded, and an early guest got "Nobody answers"; 3786d9b7 names longer waiting as done, not tried again.
- **Story, chapter 1** (65a6c4f9): opens on both, the newsreel runs on both, a few seconds apart in the pictures. The chapter itself was NOT played: my test player did nothing after that, cause not found. At 960 x 540 the title "OPERATION DEEPWATER" runs out of the picture on the right.
- "TWO Quality nodes" was printed by guest and host on 9061e2ec.

# Round 2, 2026-12-24

Two states. **New**: port/next c6c6fc76, High, "the first evening": title, first Free Play (Easy), first Duel, chapters 1 to 3, first Survival. **Before**: 3be7c732, for what the first evening does not reach: chapters 4 to 6, sizes R 25, 60 and 300, the way to the isles, Together, a gamepad. One run of each unless a number says otherwise.

| # | How bad | Where | What a player meets | Evidence | Owner |
|---|---|---|---|---|---|
| 1 | blocker | Together, Duel | **The match never opens.** Host and guest stay in the dark after "Loading" until they close the program | started from the title: in 3 of 3 tries on the new state, in both programs, and once before. ObjectDisposedException 'Deepmaw.Quality' in Stage.Warm (Stage.cs:48) from OnlineGame.Warm:  Cause: OnlineGame.cs:116 makes a Quality only when none is there, and the title's is still there. Tried: with one of its own (`if (_quality == null) AddChild(_quality = new Quality())`) the duel started and ran for a minute; not in this branch, sent to the online lane. Survival for two does not take this way and works | online |
| 2 | serious | Chapters 1 and 2 | **Toys beside a photographed hero**: orange dogs, blank boards, and the gull of chapter 1 fills the screen as a white paper plane | new, [picture](art/port/play/r2_gull_newsreel.jpg). h33/story 20080a42 names beach and dogs as done; it was not in this state | story |
| 3 | serious | Free Play | **It stops when it gets good.** "Victory" the moment the last rival is swallowed: 46 m, 4:25, 25 minutes left. Islands and round Earth are never seen | new, [pictures](art/port/play/r2_free_easy.jpg) | modes: offer "keep growing" |
| 4 | serious | Free Play from about 90 m up | **Water hides everything.** A step in the sea throws up a white wall before the hero, up to the whole screen | new: two of ten pictures at 162 and 181 m; before: 138 m to 1.7 km, [pictures](art/port/play/r2_splash.jpg) | sea |
| 5 | serious | Free Play, R 25 to 60 | **Rivals run away from the player in size.** 58 to 69 m in four minutes while the rivals went to 95 and 113; 138 to 142 m in two and a half minutes while they went to 205 to 247. Then one islet gave 32 m at once. Nothing says that islets are the food now | before. New, R 60, two minutes: 138 to 220 m, the rivals 207 to 252: better | modes, interface |
| 6 | serious | Chapters 1 to 3 | **Short and without danger**: 86, 72 and 100 s of play. In chapter 3 the hero stood at 2 % health, 20 s later it was full | new. Chapters 4 to 6: 86, 137 and 168 s (before) | story |
| 7 | serious | Chapter 1 | **The first lesson is the wrong one.** "Hold to dive", still there after 22 s; "Look around" at 42 s; how to eat comes later or not at all in the pictures | new. Before, "WASD Move" came at 22 s in chapters 5 and 6, "Look around" in chapter 4 | interface, story |
| 8 | serious | Survival | Hunters still wedge at houses: over 30 s on one spot in 4 of 12 matches (3 of 12 in round 1). A person who only crouches at one corner is found now, though: swallowed at 1:44 | new | modes |
| 9 | middle | Sunset | Who chooses it plays at night: dusk after 40 s, dark after about 80 s | new, Free Play | look, modes |
| 10 | middle | Free Play, Easy | Hardly easier than Normal: 14 and 11 of 24 won. Duel: 15 and 7 | new | modes |
| 11 | middle | Newsreel | The first close-up of the hero was white in round 1 and is nearly black now: some glowing edges, no face | new, [picture](art/port/play/r2_gull_newsreel.jpg) | story |
| 12 | middle | Chapter 2, opening | The shot half under water: hard-edged blue and pink patches like a poster | new, same picture | sea, story |
| 13 | middle | Chapter 5, opening | "The army has arrived": men in orange vests and hard hats stand at the sandbags | before, [picture](art/port/play/r2_soldiers_rooms.jpg) | story, city |
| 14 | middle | Chapter 4 | The hospital's halls are bare: grey walls, one desk, one plant, and the night sky where a ceiling belongs | before, same picture | story |
| 15 | middle | Survival for two | The guest reads "Player 1 0 cm" while Player 1 is 30 to 130 m away, and "Nobody has seen you" with the monster 5 m off. Who is caught reads only "You are out" | before, [picture](art/port/play/r2_together.jpg) | online |
| 16 | middle | Fights at 4 km | A rival fills half the screen while its sign says it is 3.6 to 7 km away; at R 300 all four start on top of each other | before | core (camera), modes |
| 17 | middle | Start at 58 m and more | "Abyssal Titan" with five empty claws: who chooses a big start has no power for minutes | before | modes |
| 18 | small | Chapter 3 | A lamp post stands before the hero in its own opening shot; at 42 s a black wall covers a third of the picture | new | story, core |
| 19 | small | Chapter 5 | Once the camera stood inside a house and the hero | before, 102 s | core |
| 20 | small | Bounty at sea | The hero chased a beaten rival for 40 s; it fled as fast as the hero swims, and the sign lay behind the hero | new, Free Play | modes |
| 21 | small | Survival | "Closest they came 6.9 m" on the page that says "One of them caught you" | new | modes |
| 22 | small | Settings with a gamepad | Going down into a row lands on its first choice, not on the chosen one | before | interface |

**Gamepad:** title, all four settings pages with their ends, How to play and the story page can be reached and left; the pictures show the gamepad's buttons. A Duel was played for 100 s with sticks and buttons only. The tour (`--tour --pad`) was then killed for lack of memory in this machine: pause menus, the set-up pages and Together were NOT toured.

**Good:** the ray after 82 s, streets full of life, the fight, the fort and the reveal of FERROX in chapter 6, the round Earth at 3 km, signs that now lead to the goals in chapters 4 to 6, real people and cars in Survival.

## Numbers, new state (24 matches each, round 1 in brackets)
| | won | end radius, middle |
|---|---|---|
| Free Play, 3 rivals, Easy | 14 (13) | 13.7 (10.0) |
| Free Play, 3 rivals, Normal | 11 (6) | 14.2 (8.1) |
| Duel, Easy | 15 (10) | 5.7 (4.7) |
| Duel, Normal | 7 (4) | 4.8 (4.4) |
| Feast: share of the island eaten | 11 to 75 %, middle 40 % (2 to 23, 11) | 58 (11) |

Getting out of the jaws, standing, full health, eater 1.3 / 1.5 times as big: 6 taps a second 57 / 24 % (21 / 3), 7 taps 74 / 39 % (46 / 25). Correction to round 1: my player did not tap while it lay on the ground, where most seizures happen (told by the fight lane), so its "2 escapes of 62" was too low. It taps now, so the wins of the two rounds are not measured with quite the same player.

## Round 1's points
Fixed or much better: 1 (jaws), 2 (first match over at once), 3 (the ray: 344 to 384 lamps can be eaten), 4 and 5 (Feast), 8 (person and cars of Survival). Partly: 6 (now no. 8), 15 (signs in chapters 4 to 6, not in 1 to 3), 10 (now no. 7), 18 (now no. 11). Open in this state: 7 (now no. 2), 14, 17 (the light is still green), 19, 20. Not looked at again: 9, 11, 12, 13, 16, 21, 22.

# Round 1, port/next 564077b

How it was played: `bash tools/port/play.sh <dir> Hunt,Duel,start --quality=high` starts the game at its title with an empty save and drives it with real mouse and key events (game/Play/PlayDriver.cs); a picture every 12 to 40 s, all of them looked at. One run each: Duel, Feast, Free Play, Survival, and the story, chapters 1 to 3 twice (once with its scenes). Numbers come from many matches without a picture (`dotnet run -c Release --project godot/test/play -- duel 24`).
The heads: core/Play/HumanPilot.cs in matches (sees only what is before its camera, does not know where food lies, answers a claw late or not at all, taps 4 to 7 times a second after 0.3 to 0.6 s). It never goes for houses on purpose, so its growth in a town is lower than a person's. Story and Survival use the test players of those lanes.
Not judged: sound, frame rate, loading time, stalls (software card), a gamepad, how it feels in the hand. Pictures are single moments: movement was not seen.

## Ranked

| # | How bad | Where | What a player meets | Evidence | Owner | State |
|---|---|---|---|---|---|---|
| 1 | blocker | Duel, Free Play | **Nobody gets out of the jaws.** The screen says "press again and again", and it does not help. Seized means dead | 62 seizures of the test player in 96 matches, 2 escapes. Escapes by speed of tapping, eater 1.3 and 1.5 times as big: 6 a second 21 % and 3 %, 7 a second 46 % and 25 %, 9 a second 80 % and 67 % (the last on the build before). The lane's own check taps 11 times a second. Tuning.cs: SeizeTime 1.1 s, SeizePulls 5.2 | fight | open. Proposal: about 1.8 s, or 3.5 pulls; target one in two at 1.3 times for 6 taps a second |
| 2 | blocker | Free Play, Normal | **The first match is over 12 s after the truce.** Both rivals were 1.23 and 1.26 times the hero when it ended, and the hero was swallowed at 2:12 | [picture](art/port/play/free_devoured.jpg). 24 matches with three rivals: Normal 6 won, Easy 13. Duel: Normal 4 of 24, Easy 10 of 24 | modes, with 1 | open |
| 3 | serious | Feast, Free Play | **The Heat Ray cannot be earned.** Its claw says "Electric", the coach says "street lamps and power poles", lamps stand in every street, and none of them can be eaten | 0 things of kind Lamp among 13,700 to 14,700 in four worlds; ray never unlocked. core/World/Populate.cs adds none | city | open |
| 4 | serious | Feast | **The goals are out of reach.** "Eat half the island", "eat all of it", and the end shows 8 % | the test player 2 to 23 % in 24 matches, middle 11 %; on the build before, the lane's own pilot got 6 to 22 % | modes | open (their lane has work on it) |
| 5 | serious | Feast, Free Play | **Growth stands still and nothing says where to go.** 12 m after two minutes, 15 m after five. The hero grazes along the coast while the town is in the background | [strip in numbers](#growth) | modes, interface | open |
| 6 | serious | Survival | **Nothing happens.** The player stood at one corner for four minutes, walked 92 m in all and got three stars. GORMAUL was "searching for you, 55 m" at exactly 55 m for two and a half minutes and stayed 4.0 m tall | [picture](art/port/play/survival_still.jpg). Without pictures: a hunter stands on one spot for more than 30 s in 3 of 12 matches while it wants to walk | modes | open: way round houses for hunters |
| 7 | serious | Chapters 1 and 2 | **The beach is made of toys.** Orange and brown dogs of plain cylinders, blank white boards, smooth cones and barrels, beside a photographed hero. They are the first things a buyer sees | [picture](art/port/play/beach_toys.jpg) | story | open |
| 8 | serious | Survival | The person is a capsule in orange, the cars one can use are two pastel boxes, manholes are thick yellow discs. The town around them is finished | [picture, left](art/port/play/survival_boxes.jpg) | modes, city | open (marked as stand-ins in the code) |
| 9 | serious | Chapter 3 | **A white glare lies on the ground at the lower left of the screen**, in 6 of 8 pictures at the same place, on asphalt and on grass | [picture](art/port/play/ch3_blob_coach.jpg). Probably the shine of a lamp that travels with the camera (game/Story/HeroLight.cs, LightSpecular); not tried | story | open |
| 10 | serious | Story | **The coach repeats "WASD Move" in every chapter**, still 22 s into chapter 3; at 42 s, while an officer shouts "Freeze!", it teaches "Look around". Nothing about hiding | StoryGame.cs never fills Coach.Did, so no lesson counts as learned | story, interface | open |
| 11 | serious | Duel, Free Play | A rival behind the hero fills a third of the screen as large flat splinters, while its sign hangs in the sky above | [picture](art/port/play/rival_in_lens.jpg) | kaiju, camera (core) | open |
| 12 | middle | Fights between houses | The camera stands in the hero's own body or in dust for some seconds | three pictures at 163 to 167 s of one Free Play match on the build before (f4d8bba); walls alone cause it in under 1 % of the time | core | to be seen again |
| 13 | middle | Feast | Health at 8 to 13 % for the last two minutes, and nothing comes of it: the army cannot finish the hero, and nothing tells the player to go away and heal | [picture](art/port/play/feast_weak.jpg) | fight, interface | known to the fight lane |
| 14 | middle | Chapters 1 and 2 | Easy, Normal and Hard are the same: no falls, no defeats, 100 s and 75 s long | the story lane's own test, 24 lives at each of 12 settings, on the build before | story | open; may be wanted for a beginning |
| 15 | middle | All goals | "Eat sea creatures 0/25", but no sign shows where they are; signs exist for rivals and cores only | HudState.MarkKind | interface, story | open; the web version has them |
| 16 | small | Panel at the top left | "eats up to 13 cm" runs over the edge of its box whenever it is in centimetres. 1 m reads "100 cm" | chapters 1 and 2 | interface | open |
| 17 | small | Core | The coach speaks of a "gold sign", but the column of light is green | Feast, 282 s | interface, modes | open |
| 18 | small | Newsreel | The lure burns the hero's face out to white at 30 s: its first close-up shows no face | [picture, right](art/port/play/survival_boxes.jpg) | story | open |
| 19 | small | Survival | "They hunt you in 0:19" and "They are looking for you" at the same time | the search begins 34 s before the count is over (Survival.Early) | modes | open |
| 20 | small | Signs | A rival's sign or its arrow lies under the coach's line | Duel, 22 and 42 s | interface | open |
| 21 | small | Fields | Ploughed fields look like corrugated iron at sunset | Duel, 102 s | nature | open |
| 22 | small | Story, scenes skipped | Title card, place and subtitle lie on top of each other for a moment | chapters 2 and 3, 0 s | story | open |

What is already better than on the web: title, menus and end screens; the light at sunset, the sea, the town at night in the rain; the fight seen from the side; first meal after 1 to 2 s, never hungry for more than about 25 s; the test player hardly ever gets stuck at a house.

<a id="growth"></a>**Growth in Feast** (radius after each minute, middle of 24 matches): 2.4, 4.7, 6.7, 7.5, 8.0, 9.2, 10.1, 10.1, 10.7. The last five minutes bring less than 3 m of radius.

## Missing against the web version, most missed first
Only what I looked for; an entry means "not met while playing", not "nobody works on it".
1. Chapters 4 to 13 (the menu says "later"): hospital, fort, the hunt at sea, FISSION, the larger worlds, the ending.
2. The way beyond the Earth: solar system, cosmos, supernova. (Isles and archipelago exist, docs/PORT_SCALE.md; I have not played them.)
3. Signs that lead to what a goal asks for.
4. Explosions and fire in Story, Survival and online (the effects lane says so in its log).
5. Finished models for beach things, the person, the cars and lids of Survival.
6. Names for the forms of GORMAUL, SKRITCH and FERROX (GameLink.Forms has only DEEPMAW's).
7. Credits: found no screen for them in godot/game; the licences of what we use ask for one.

## Fixed since the first look
- Whoever tore free of the jaws slid away at 100 m/s for minutes (100 of 100 on f4d8bba). Fixed by the fight lane in 07c6f35; checked: 60 of 60 stay within 12 m.
