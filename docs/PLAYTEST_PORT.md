# Playing the engine version like a newcomer (play lane, round 1, port/next 564077b, 2026-12-24)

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
