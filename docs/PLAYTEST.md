# Playtest, round 33 (play lane)

Played with `tools/dev/play.js`: the menus are clicked, the hero is steered with the game's own keys and mouse by a pilot that only looks (`play_page.js`). Time is turned by hand at 30 steps a second, so a slow machine plays at the right speed. Severity: **blocker** = a buyer stops here; **serious** = a buyer complains; **polish** = it looks or feels unfinished. "Fixed" means fixed on this branch and seen again in play, unless the row says otherwise.

What this cannot judge: sound by ear, the real frame rate, real phones, whether a fight feels good in the hand. The pilot is a clumsy player: it does not read a telegraph as well as a person, and it walks straighter than one.

## Ranked

| # | Severity | Where | What a player sees | How to see it again | State |
|---|---|---|---|---|---|
| 1 | blocker | Ch. 3 start | "Eat people 0/10" while people are too big, and one single edible thing (a bin) within 70 m. The hero walks hungry through dark streets for more than a minute and nothing says why | main at e6a21d9~1, chapter 3, walk about | Fixed: 24 bins, strays, cones, hydrants on the first streets; the goal says "too big yet". First person eaten at about 80 s ([picture](art/r33/play/ch3_food_now.jpg)) |
| 2 | blocker | End screen, 1280x720 | No **Next chapter** button: it lies below the edge of the card and nothing says that the card scrolls ([before](art/r33/play/end_screen_no_button.jpg), [after](art/r33/play/end_screen_fixed.jpg)) | finish any chapter in a 720p window | Fixed: buttons always on the card, smaller title in low windows (checked at 1024x600, 1280x720, 1920x1080) |
| 3 | blocker | Ch. 1, in the sea | The goal pins sit on reef fish a metre down that can only be eaten with the head under water. Swimming over them does nothing: 14/25 for eight minutes | chapter 1, swim out | Fixed: a pin never marks what cannot be eaten from where you are |
| 4 | serious | Every cut-scene | The mouse is dead afterwards until you click, and that click bites | capture the mouse, let any scene play | Fixed: the scene gives the mouse back. Tested in headless Chromium only, not in the desktop app |
| 5 | serious | Ch. 7 | INTO THE DEEP won in 53 s without one dive: eat a few towers ashore, outgrow the machine, done | chapter 7, turn round and walk into town | Fixed: food ashore gives 12 % in this chapter, and one ambush counts once (a school of fish was 10/6 in one burst). The water route took 1:47 before the ambush change, 3:31 with the final rules (won, ambush 6 of 6) |
| 6 | serious | Ch. 8 | "Neither of you can swallow the other", then FERROX HARVESTED YOU and defeat | lose mass in a knock-down next to it | Fixed (its swallow is off in this chapter); not provoked again on purpose |
| 7 | serious | Ch. 8 | FERROX is back at 100 % eight seconds after a lost round, so a player who retreats to heal never gets anywhere | hurt it, walk 300 m away | Changed: it wins back at most a fifth of its health per phase. See "Fission" below |
| 8 | serious | Fights | The camera stands inside the rival: a screen of red metal ([now](art/r33/play/rival_camera_fixed.jpg)) | turn the camera so that FERROX is behind you | Fixed: the camera is lifted over the other body, without a pop |
| 9 | serious | Ch. 6 | Next to Hangar 9 the picture goes black: the camera stands inside the hall | stand at its back wall | Fixed: the hall is left out of the picture while it is in the way |
| 10 | serious | HUD in every chapter from 5 on | "+16 Building chunks", "+3 Sofas" printed over the checklist and over the frenzy panel ([picture](art/r33/play/feed_over_checklist.jpg)); later WRECKING SPREE as well | eat a building in chapter 5 | Fixed: beside the checklist |
| 11 | serious | Ch. 2 | BEACH BULLY, "eat beach critters": the pins lead out to sea to krill and you can finish the beach chapter without seeing the beach | chapter 2, follow the pins | Fixed: only what lives on the sand counts |
| 12 | serious | Shallow water, ch. 1 and 2 | The reef looks like plastic toys: flat pastel blobs and white facets the size of the hero, seen through water that is too clear ([picture](art/r33/play/reef_plastic.jpg)). This is the first thing a buyer sees | chapter 1 | Left: shore lane |
| 13 | polish | Ch. 3 | Radio: "an animal eating a mailman. Whole." before anybody has been eaten | start chapter 3 | Fixed: said when the first person is eaten |
| 14 | polish | Ch. 1, 4, 7 | "Grow to 70 cm", then "Final height 69 cm" (also 7 m / 6.9 m and 70 m / 69 m) | end screens | Fixed |
| 15 | serious | All chapters, every match after the first | The WASD help box stays up for the whole match, over the rival's tag (`main.js` set it behind the HUD's back) | play two matches in one visit | Fixed: it fades, and in the story it comes in chapters 1 and 2 only |
| 16 | polish | Ch. 1 | "Under the surface the army cannot see you", four chapters before there is an army | chapter 1, swim out | Fixed |
| 17 | polish | Ch. 8 | Red boss name and green tip on an orange sunset: unreadable | chapter 8 | Fixed: dark plate behind them (not seen again yet) |
| 18 | polish | Feed | "+4 Benchs", "+8 Bookshelfs" | eat an office | Fixed |
| 19 | polish | HUD | The checklist and the big counter at the top say the same thing twice ("0/2 objectives"). The top panel takes the best place on the screen for it | any chapter | Fixed as decided by the lead: on a PC the top panel only names the chapter while the checklist is open; phones and the other modes keep the counter |
| 20 | polish | Beach | The sand is a stretched corduroy pattern at hatchling size ([picture](art/r33/play/sand_corduroy.jpg)) | chapter 1 on land | Left: shore lane |
| 21 | polish | Chapter 5 title | A palm leaf covers half of the title shot | start chapter 5 | Fixed: the card is filmed from the side with fewer trees |
| 22 | polish | Title cards | The first picture of several chapters (3, 5, 6) is an empty blue or a close-up of the ground for a moment before the camera arrives | start chapter 3 | Changed: the card opens with a cut instead of a blend. The very first picture was not seen again |
| 23 | polish | Ch. 3 | In the FREEZE! scene the hero's belly fills a third of the picture when it stands in a house | be seen indoors | Fixed: the camera looks over the monster's shoulder, sized to it (seen in a staged scene, before a last small step outwards) |
| 24 | blocker | At sea, any mode | The whole game step threw an error in every frame while a sea predator had lost its prey (`js/leviathan.js` mayAttack): the world freezes in part | swim near a circling predator while its prey dies | Fixed. Seen once, in FISSION at 80 s; not provoked again |
| 25 | serious | Ch. 4 | The hero is 7 to 9 m tall and is stopped like by steel by hospital walls that reach to its chest; the last nurse sits behind one | arrive from the "outgrow them" way out of chapter 3 | Fixed: from 6 m the walls of the wing give way after a push, from 7.7 m at once; dust and rubble |
| 26 | serious | Ch. 4 | A player who took the big way out of chapter 3 empties the hospital in 27 s (a small one needs over 100 s) | as above | Fixed by the carry lane (merged): more people for a bigger hero. Not replayed here |
| 27 | serious | Ch. 8 | The pilot has not beaten FERROX in five tries (up to 240 s). About 70 % of the damage it takes is the Heat Ray from far away, and it is knocked down every 7 to 10 s, also while it swims away at 350 m | chapter 8 | Fixed: difficulty for the story (js/story_diff.js), FERROX tuned to it, a limit on falls instead of a fight without an end. Pilot: see "Difficulty" below |
| 28 | serious | Hunt, Duel | This is dull. Duel starts at 23 cm on a 60:00 clock, with a truce of five minutes and the rival 1.6 km away ([two minutes in](art/r33/play/duel_two_minutes_in.jpg)). Someone who picks DUEL wants to fight | Hunt, Duel, Start | Fixed as decided: 5 m, 300 m apart, fighting after 30 s, 8 minutes, one island; all of it can be chosen. The rival eats near by, comes looking for you, and a fall is no longer the end unless one is 1.3 x the other. Bot against bot: first fall after 67 to 102 s, matches of 80 to 155 s; a Normal bot won 4 of 4 on Easy and 2 of 3 on Normal, an Easy bot 2 of 3 on Easy; no rival got the Atomic Breath |
| 29 | serious | Settings | No mouse sensitivity, no inverted look, no fullscreen on a PC, and a graphics level called "Mobile" | Settings | Fixed, in the menu and the pause menu. Still missing for a shop release: key rebinding, separate music / effects / voice volume, subtitle size, camera shake off |
| 30 | polish | Pause menu as a hatchling | Grey letters on black buttons | pause in chapter 1 | Fixed |
| 31 | polish | Wet streets, ch. 3 and 4 | Wide purple and green bands lie on the road edge and stop dead at the kerb ([picture](art/r33/play/hospital_wall_and_neon.jpg)); no neon sign is near | chapter 4, any street | Left: js/surfaces.js (lead) |
| 32 | polish | Ch. 9 | The first frame after the loading screen compiles 10 programs when the chapter is started from the menu (0 when it is built directly in a test) | start chapter 9 from the menu | Left: the warm-up, ultra lane |
| 33 | polish | Ch. 9 intro | GORMAUL's head is cut off by the top bar in its own introduction | start chapter 9 | Fixed: camera further back and higher for GORMAUL, nearer for SKRITCH, which vanished behind its own dust. Seen in pictures |
| 34 | serious | Ch. 10, 11 | A dead stretch: a minute of open sea with "Grow to 5.91 km" and nothing that points at food | chapter 10, swim off | Fixed: pins on the nearest three islands (or ships, towns) that fit its mouth |
| 35 | serious | Ch. 13 | "Devour 80% of the universe: 0%" for the first four minutes, however much you eat. It looks broken | chapter 13 | Fixed: 0.00012%, 0.035%, 2.3% ... The size of the steps was checked on numbers, not seen in play |
| 36 | serious | Ch. 12 | The Sun has the only bright pin while it cannot be eaten for five minutes; following it leads nowhere | chapter 12, follow the pin | Fixed: pale until it is food |
| 37 | polish | Ch. 12 | At "33 million km, 24 x the Sun" and even at 4 AU the Sun is still "too small to swallow" (meant: you are). The heights shown and the Sun do not fit together | chapter 12, last two minutes | Changed: until the Sun is eaten the size line leaves out everything from the Sun to the light-year. The heights themselves are as before |
| 38 | polish | Ch. 12, 13 | The rival's line in the panel was yellow or lime on cream | chapter 12 | Fixed |
| 39 | polish | Ch. 10 | The rival's plate says SWALLOW IT!, it dives to 21 units and the hero, afloat, cannot reach it: a chase of two minutes for nothing | chapter 10, hunt SKRITCH at twice its size | Changed: the plate of a rival under water says DIVE AFTER IT! |
| 40 | polish | Ch. 13 card | "GORMAUL followed the only light left: yours. You had swallowed GORMAUL. It did not agree with you." Two sentences that contradict each other | swallow the rival in chapter 12 | Fixed: one text of its own for a rival that was swallowed and is back |
| 41 | serious | Ch. 10 | Too long and dull between meals: 20 to 40 s of straight swimming from islet to islet, an empty blue minimap, the hero's back in the middle of the picture ([picture](art/r33/play/isles_empty_sea.jpg)). In the first two and a half minutes the pilot got from 5 % to 13 % of the first of two size goals | chapter 10, leave the home island | Fixed: a hero that swims on in one direction gets up to 1.7 times as fast, and where nothing its size lies ahead a pod of whales or a convoy comes up (js/story_pods.js). The first world took the pilot 5:10 instead of 7:10 (one run each; the older run had another version of the game) |
| 42 | polish | HUD | The rival's tag at the left edge lies under the frenzy panel | chapter 10, rival to the left while a frenzy runs | Changed: the tag steps aside for the frenzy panel as it does for the others. Not seen again in play |
| 43 | serious | Ch. 10 | No checkpoint. The chapter is two worlds long (first world 7 minutes, second more than 3); SKRITCH, by then 1.4 times the hero, swallowed the pilot at 10:15 and Play again starts from the first island. Losing ten minutes to one mistake is where people stop playing | chapter 10, let a rival outgrow you in the archipelago | Fixed: checkpoints in chapters 6 and 8 to 13 (js/story_check.js, test check.js). A defeat offers the last checkpoint or the start |
| 44 | polish | Phone, portrait | End screen: the list squeezed into half the width; cyan words on cream in the pause menu | finish chapter 1 on a phone | Fixed (rule corrected; seen again only in the tests, not on a phone) |
| 45 | polish | Ch. 11 | 9:46 for the pilot. SKRITCH ate GORMAUL at 1:32, the pilot fled from SKRITCH until about 5:30 and killed it at 6:10; for the first five and a half minutes the hero grew from 7 % to 16 % | chapter 11 | Left: long first half. The next world's shaders (about 80 programs) are prepared in slices of 1 to 5 a frame at 3:05; on purpose, but only a real graphics card can show whether it hitches |
| 46 | polish | Ch. 5 | A player who stays at sea meets every goal in about two minutes and then hangs at 95 to 100 % of the size goal for three more: shells take off what the fish put on | chapter 5, eat only at sea after the breakout | Fixed: a size goal that was reached once stays reached |
| 47 | serious | Small and middle sizes, inside a building | The camera ends up in the hero's own back: a screen of fur ([picture](art/r33/play/camera_in_own_back.jpg)). The arm has no free length there and the cut does not help | Free Play as GORMAUL, 7 m, walk into a big building | Changed: the hero lets the scene through when the lens is nearer than about 2.9 R (js/camarm.js ownBack). See the log for what was checked |
| 48 | polish | Ch. 4, closing shot | CHAPTER COMPLETE over a white hospital wall, the hero is not in the picture ([picture](art/r33/play/mercy_outro_wall.jpg)) | finish chapter 4 next to the wing | Changed: in chapter 4 the closing shot now avoids walls. Not looked at again |
| 49 | serious | Hunt, Feast | The same slow start as the old Duel: 90:00 on the clock, 23 cm, and 28 cm after two minutes, bitten by crabs and fish | Hunt, Feast, Start | Fixed as decided: Feast begins at 2.5 m, 27 minutes, one island; 23 cm, 5 m, 11 m, the other clocks and the long ladder can be chosen. 2.5 m to 17 m in three minutes |
| 50 | polish | Hunt, Survival | The monsters hunt from 0:40 on but are still 700 m away after a minute; the first minute is walking. The mood is good | Survival, defaults | Played to the end by the pilot, which walks about and does not hide: it outlasted the five minutes and missed the helicopter by not going there. The first minute is still walking |
| 51 | serious | Hunt, Free Play | The same slow start again: from 23 cm the pilot was 41 cm after five minutes, its rivals about 1.5 m | Free Play with the defaults of before | Fixed: begins at 2.5 m; Mite and Hatchling can be chosen |
| 52 | serious | Hunt, Duel | On the merged fighting code four of four duels were undecided after five minutes: the pilot grazed far out at sea, and the rival swam after it for three minutes without eating or growing | Duel, stay at sea | Changed: after 30 s of coming no nearer the rival eats for half a minute (js/ai.js) |
| 53 | polish | Hunt, Duel | A rival three times smaller than you runs until the clock is out | Duel on Easy, outgrow the rival, chase it | Changed: after 20 s of flight it is out of breath for 10 s. Not measured |
| 54 | serious | Hunt, Survival | The rescue helicopter compiles 6 shaders in the frame the clock runs out | Survival, play to the end | Fixed: made with the world (155 programs before and after) |
| 55 | polish | HUD | Without a checklist the DIGESTING bar lay over the frenzy panel | Free Play, eat fast | Fixed: the frenzy hangs below it. Not looked at again |
| 56 | serious | Ch. 11 | Lost three times out of three on Normal and Hard: swallowed after 31 s by rivals 1.4 times its size, or starved at 2.0 for five minutes while the brightest pin led it to a rival it could not beat | chapter 11, two runs on Normal, one on Hard, before 91f8b5a | Fixed: a minute of peace, rivals hardly grow past 1.22 x the hero (Easy 1.05, Hard 1.7), a pale pin on one that is still too strong. Won 4 of 4 on Normal, in 5:07 to 9:16 |
| 57 | serious | Ch. 1, prologue | "It was small. It was hungry.": the first look at the hero, and its head is above the picture's edge | new story, do not skip | Fixed, seen in a picture |
| 58 | polish | Ch. 1 | The prologue runs for more than a minute before the first key does anything but skip; then the first minute of play brings 1 to 3 of 25 creatures. The pins and the key hints make it clear what to do | new story | Left: pace of chapter 1 (goal of 25 is spoken by the narrator) |
| 59 | polish | Hunt, Feast | With the new defaults the pilot had eaten the whole island after 9:35: the clock of 27 minutes never matters | Feast, defaults | Left for the modes lane: 12 to 15 minutes, or a bigger island |

## Difficulty: the pilot's results by chapter

`node tools/dev/bouts.js <chapter> <easy|normal|hard> <runs>`. Won / runs, game time of the wins. Measured on h33/next 1e63e72 (closer fighting, slower army fire, rivals that wait during the introduction). Small samples; a bot is not a beginner, and it skips the introductions. No page errors in any run. "(older)": measured on 08a646b, before the army and the introductions changed.

| Ch. | Easy | Normal | Hard |
|---|---|---|---|
| 3 Most Wanted | 1/1, 3:03 | 2/2, 2:20 to 2:26 | 1/1, 3:05 |
| 5 Containment | 1/1, 2:00 | 2/2, 1:55 to 2:02 | 1/1, 2:03 |
| 6 Fort Calder | 1/1, 4:19 | 2/2, 4:22 to 4:26 | 1/1, 4:51 |
| 7 Into the Deep (older) | 1/1, 4:53 | 2/2, 2:52 to 5:06 | 1/1, 6:10 |
| 8 Fission | 3/3, 1:27 to 1:59 | 6/8, 1:43 to 7:02, median 3:16 | 5/13, 2:54 to 6:28 |
| 9 Three Titans | 1/1, 3:03 (older) | 3/3, 3:15 to 6:45 | 2/2, 3:16 to 3:52 |
| 10 Isles and Seas | 1/1, 9:07 (older) | 1/1, 7:50 | 1/1, 8:54 (older) |
| 11 Worldbreaker | 1/1, 8:18 (older) | 3/3, 4:07 to 8:03 | 2/2, 5:54 to 5:56 |
| 12 Solar Feast | not played | 1/1, 4:53 | 1/1, 4:35 |
| 13 Event Horizon | not played | 3/3, 6:21 to 8:04 | 1/1, 6:07 |

Only chapter 8 tells the three levels apart. In the others Hard costs more health but no runs. FERROX on Hard with other values: ray 1.5, blow 1.5, two falls 0/4 (longest fight 3:26); ray and blow 1.25, own blows .84, three falls 3/4; 1.4, .8, three falls 4/8.

## How long each chapter took the pilot (game time, cut-scenes skipped)

| Ch. | Time | Remark |
|---|---|---|
| 1 Spawn | 3:30, 4:12 | the slowest start of the game: the first 40 s bring 2 to 7 of 25 creatures |
| 2 Beach Bully | 1:57 (at sea), 1:24 (on the beach, now) | short |
| 3 Most Wanted | 2:44, 1:54, 2:02 | ended by the big way all three times |
| 4 St. Mercy | 0:27, 0:21 (arriving at 6.8 m) | a small hero (3.7 m) had not finished after 1:41 when the run was stopped |
| 5 Containment | 1:56, 1:27 | all goals but the size are met after about a minute |
| 6 Fort Calder | 4:11 | the best chapter: clear, varied, a real turn |
| 7 Into the Deep | 3:31 | with the rule "one strike, one ambush"; 1:47 before it. One run |
| 8 Fission | 1:52 to 3:47 | not won in the first stage. To repeat: `BETA=1 NEW=1 TAG=x MAX=420 node tools/dev/play.js story fission fission` (story worlds always use seed 1954; the pilot is tools/dev/play_page.js; the fight itself is random) |
| 9 Three Titans | 3:30; a second run looking for fights lost at 3:01 | |
| 10 Isles and Seas | 8:17, 11:12 | first world 5 to 7:30; lost at 10:15 in the first stage |
| 11 Worldbreaker | 5:07 to 9:16 | |
| 12 Solar Feast | 5:47 | |
| 13 Event Horizon | 8:46 | the last three minutes are splendid; the first four are slow |

The middle of the story is short and the end is long: chapters 2 to 5 together last about as long as chapter 13.
