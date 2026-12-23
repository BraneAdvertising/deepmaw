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
| 5 | serious | Ch. 7 | INTO THE DEEP won in 53 s without one dive: eat a few towers ashore, outgrow the machine, done | chapter 7, turn round and walk into town | Fixed: food ashore gives 12 % in this chapter, and one ambush counts once (a school of fish was 10/6 in one burst). The water route took 1:47 before the ambush change |
| 6 | serious | Ch. 8 | "Neither of you can swallow the other", then FERROX HARVESTED YOU and defeat | lose mass in a knock-down next to it | Fixed (its swallow is off in this chapter); not provoked again on purpose |
| 7 | serious | Ch. 8 | FERROX is back at 100 % eight seconds after a lost round, so a player who retreats to heal never gets anywhere | hurt it, walk 300 m away | Changed: it wins back at most a fifth of its health per phase. See "Fission" below |
| 8 | serious | Fights | The camera stands inside the rival: a screen of red metal ([now](art/r33/play/rival_camera_fixed.jpg)) | turn the camera so that FERROX is behind you | Fixed: the camera is lifted over the other body, without a pop |
| 9 | serious | Ch. 6 | Next to Hangar 9 the picture goes black: the camera stands inside the hall | stand at its back wall | Fixed: the hall is left out of the picture while it is in the way |
| 10 | serious | HUD in every chapter from 5 on | "+16 Building chunks", "+3 Sofas" printed over the checklist and over the frenzy panel ([picture](art/r33/play/feed_over_checklist.jpg)); later WRECKING SPREE as well | eat a building in chapter 5 | Fixed: beside the checklist |
| 11 | serious | Ch. 2 | BEACH BULLY, "eat beach critters": the pins lead out to sea to krill and you can finish the beach chapter without seeing the beach | chapter 2, follow the pins | Fixed: only what lives on the sand counts |
| 12 | serious | Shallow water, ch. 1 and 2 | The reef looks like plastic toys: flat pastel blobs and white facets the size of the hero, seen through water that is too clear ([picture](art/r33/play/reef_plastic.jpg)). This is the first thing a buyer sees | chapter 1 | Left: shore lane |
| 13 | polish | Ch. 3 | Radio: "an animal eating a mailman. Whole." before anybody has been eaten | start chapter 3 | Fixed: said when the first person is eaten |
| 14 | polish | Ch. 1, 4, 7 | "Grow to 70 cm", then "Final height 69 cm" (also 7 m / 6.9 m and 70 m / 69 m) | end screens | Fixed |
| 15 | polish | All chapters | The WASD help box comes up in all 13 chapters, over the rival's tag | start chapter 7 | Fixed: chapters 1 and 2 only |
| 16 | polish | Ch. 1 | "Under the surface the army cannot see you", four chapters before there is an army | chapter 1, swim out | Fixed |
| 17 | polish | Ch. 8 | Red boss name and green tip on an orange sunset: unreadable | chapter 8 | Fixed: dark plate behind them (not seen again yet) |
| 18 | polish | Feed | "+4 Benchs", "+8 Bookshelfs" | eat an office | Fixed |
| 19 | polish | HUD | The checklist and the big counter at the top say the same thing twice ("0/2 objectives"). The top panel takes the best place on the screen for it | any chapter | Left: a design decision for the lead |
| 20 | polish | Beach | The sand is a stretched corduroy pattern at hatchling size ([picture](art/r33/play/sand_corduroy.jpg)) | chapter 1 on land | Left: shore lane |
| 21 | polish | Chapter 5 title | A palm leaf covers half of the title shot | start chapter 5 | Left: camera place of the card |
| 22 | polish | Title cards | The first picture of several chapters (3, 5, 6) is an empty blue or a close-up of the ground for a moment before the camera arrives | start chapter 3 | Left: first shot has a 0.6 s blend from wherever the camera was |
| 23 | polish | Ch. 3 | In the FREEZE! scene the hero's belly fills a third of the picture when it stands in a house | be seen indoors | Left |
| 24 | blocker | At sea, any mode | The whole game step threw an error in every frame while a sea predator had lost its prey (`js/leviathan.js` mayAttack): the world freezes in part | swim near a circling predator while its prey dies | Fixed. Seen once, in FISSION at 80 s; not provoked again |
| 25 | serious | Ch. 4 | The hero is 7 to 9 m tall and is stopped like by steel by hospital walls that reach to its chest; the last nurse sits behind one | arrive from the "outgrow them" way out of chapter 3 | Fixed: from 6 m the walls of the wing give way after a push, from 7.7 m at once; dust and rubble |
| 26 | serious | Ch. 4 | A player who took the big way out of chapter 3 empties the hospital in 27 s (a small one needs over 100 s) | as above | Left for the story lane: enter chapter 4 at 5 m at most (`ENTRY.mercy.hi`), or more people to eat for a big hero |
| 27 | serious | Ch. 8 | The pilot has not beaten FERROX in five tries (up to 240 s). About 70 % of the damage it takes is the Heat Ray from far away, and it is knocked down every 7 to 10 s, also while it swims away at 350 m | chapter 8 | Left: the ray and the brawl are being rebuilt (moves, body). Please play this chapter by hand after the merge |
| 28 | serious | Hunt, Duel | This is dull. Duel starts at 23 cm on a 60:00 clock, with a truce of five minutes and the rival 1.6 km away ([two minutes in](art/r33/play/duel_two_minutes_in.jpg)). Someone who picks DUEL wants to fight | Hunt, Duel, Start | Left: a design decision. Proposal: Duel starts at 5 m, 300 m apart, truce 30 s, 8:00, island only; Free Play keeps the long way up |
| 29 | serious | Settings | No mouse sensitivity, no inverted look, no fullscreen on a PC, and a graphics level called "Mobile" | Settings | Fixed, in the menu and the pause menu. Still missing for a shop release: key rebinding, separate music / effects / voice volume, subtitle size, camera shake off |
| 30 | polish | Pause menu as a hatchling | Grey letters on black buttons | pause in chapter 1 | Fixed |
| 31 | polish | Wet streets, ch. 3 and 4 | Wide purple and green bands lie on the road edge and stop dead at the kerb ([picture](art/r33/play/hospital_wall_and_neon.jpg)); no neon sign is near | chapter 4, any street | Left: js/surfaces.js (lead) |
| 32 | polish | Ch. 9 | The first frame after the loading screen compiles 10 programs when the chapter is started from the menu (0 when it is built directly in a test) | start chapter 9 from the menu | Left: the warm-up, ultra lane |
| 33 | polish | Ch. 9 intro | GORMAUL's head is cut off by the top bar in its own introduction | start chapter 9 | Left: camera of the scene |
