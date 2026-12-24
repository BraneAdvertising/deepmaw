# DEEPMAW — Story mode plan

The story walks the player up the size ladder. Each chapter is one playable map. It ends when you reach a target size (plus any chapter goals), then a short cut-scene leads into the next chapter. Sizes are monster radius R; in the city stage the height shown in-game is about 2.3 × R metres.

## Chapters

| # | Chapter | Size (R) | Height | Setting | Threat | Ends when |
|---|---|---|---|---|---|---|
| P | **Operation Deepwater** (prologue cut-scene) | — | — | 1950s atomic test at sea, in black and white | — | A speck in the trench drinks the light. Colour returns. |
| 1 | **Spawn** | 0.10 → 0.30 | 23 cm → 70 cm | The surf line | Crabs pinch, jellyfish sting, fish bite | R 0.30 and 25 sea creatures eaten |
| 2 | **Beach Bully** | 0.30 → 0.76 | → 1.75 m (person size) | Beach and boardwalk | Dogs, crabs, gulls; people kick | Person size |
| 3 | **Most Wanted** | 0.76 → 1.6 | → 3.7 m | Downtown at night | Police on foot and in cars hunt you. Being SPOTTED brings units. | 10 people and 2 officers eaten, R 1.6, then lose the police |
| 4 | **St. Mercy** | 1.6 → 3 | → 7 m | Hospital district | Doctors, nurses, security, ambulances | R 3 and the hospital emptied |
| 5 | **Containment** | 3 → 8 | → 18 m | City under a military cordon | Soldiers, jeeps, tanks, helicopters | R 8 |
| 6 | **Fort Calder** | 8 → 20 | → 46 m | Military base | Base defences | Base destroyed. Reveal: **Proto FERROX**, bigger than you. Retreat to the sea. |
| 7 | **Into the Deep** | 20 → 30 | → 70 m | Coast and open water | FERROX hunts you. You swim, dive and ambush from below. | R 30 |
| 8 | **Fission** | 30 | | Harbour | Boss fight with FERROX. Atomic breath can now kill a downed kaiju. | FERROX destroyed. Its blast gives birth to **GORMAUL** (zoo ape) and **SKRITCH** (sewer rat). |
| 9 | **Three Titans** | 30 → 120 | → 276 m | The whole city | GORMAUL and SKRITCH grow alongside you | R 120, then ascension |
| 10 | **Isles and Seas** | stages 1–2 | | Islands, archipelago | The rivals follow you | Ascend twice |
| 11 | **Worldbreaker** | stage 3 | | Continents | Kill one rival with an atomic blast | Rival killed, then a cut-scene: you and the last rival step off the Earth |
| 12 | **Solar Feast** | stage 4 | | Solar system | The rival's **cosmic form** | Finale cut-scene: you eat the Sun and become big enough |
| 13 | **Event Horizon** | stage 5 | | Cosmos | The last cosmic rival | 80% of the universe devoured (the hero brightens as the share grows). Then star, supernova, black hole, black screen, credits. |

### One continuous life

The hero is the same animal from chapter 1 to chapter 13 (`js/story_carry.js`). When a chapter is won its exact height in real metres, its ability levels, the counts toward the next level, its body form and the totals of its life are saved as the way it ENTERS the next chapter (`dm_story`, field `at`, one record per chapter). The end screen shows them as "Carried on", the next start card shows them again, and the height on the HUD is the same number.

- **Next chapter, Continue and the chapter list** all use the record of the chapter: how the last finished run of the chapter before it ended. Finishing that one again overwrites it. **Restart** and **Play again** give the entry state, not the state at death. **New story** clears everything.
- **No record** (an old save, or the beta's open list): the size the chapter was made for and the abilities a normal player has by then (`ENTRY[...].lv`).
- **Full.** Once the chapter's size goal is met the appetite fades and ends at 1.2 x the goal, so a long stay does not finish the next chapter's size goal in advance. A size goal is never closer than 1.2 x the size you come in with (only chapter 4 after the big way out of chapter 3 needs that; its recorded "7 m" line is then not said).
- **A big entry does not make a chapter short.** A hero that comes in bigger than the size the chapter was made for grows more slowly there (`Carry.paceOf`), so the size goal takes about as long as from the normal size. St. Mercy's tower has up to five more floors that come down the stairs in groups (none at 3.7 m, all five from 4.8 m), with more staff and patients to eat and more police cars. CONTAINMENT asks for up to six roadblocks in place of three.
- **Atomic Breath** belongs to FISSION. Before it the hero's throat glows and it is told "not yet"; a week at the old test site (between 7 and 8) gives it, and from then on it stays. Rivals still wait for theirs.
- **The machine** in chapter 7 is 85 m whatever you bring. The FISSION boss, the newborns and the rivals of the bigger worlds keep their ratio to you.
- **The Sun** swells you to the edge of the solar system (chapter 12): chapter 13 begins at that height.

| # | You come in with (R) | Abilities of a normal player | Place, time, weather | What happened since (start card) |
|---|---|---|---|---|
| 1 | 0.1 | none | shallows, day | (newsreel) |
| 2 | 0.3 to 0.36 | none | the same beach, that evening | The shallows were empty. The sand was not. |
| 3 | 0.76 to 0.9 | none | downtown, 11:40 PM, rain | It followed the smell of dinner into town. |
| 4 | 1.6 to 3 | none | the hospital, 2:10 AM, rain, thunder | It followed the ambulances. |
| 5 | 3 to 4.3 | Dash, Heat Ray, Verdant Skin | shore, day three, morning mist | Two days asleep under the harbour. The army drew a line. |
| 6 | 8 to 9.6 | II in most | shore by the fort, sunset of the same day, a front | It walked behind the trucks. |
| 7 | 20 to 24 | III in most | the sea, the morning after, the same storm | It swam all night. The storm kept up. |
| 8 | 30 to 37 | all, Atomic Breath new | harbour quay, a week later, sunset, clear | A week at the old test site. The army finished its machine. |
| 9 | 22 to 58 | all | rebuilt city, a month later, sunset | You slept. The other two ate. |
| 10 | 276 m and up | all | islands, day | All three waded out. |
| 11 | 127 km and up | all | the far side of the world, day | You ate your way there. The same two faces. |
| 12 | 2,700 km and up | all | the solar system | You stepped off the Earth, a rival behind you. |
| 13 | the height the Sun gave | all | the cosmos | The Sun is out. It is inside you. |

A rival you swallowed in chapter 9 or 10 is back in the next one; the start card says it did not agree with you.

### How a chapter opens, turns and closes

- **Opening** (`js/story_open.js`, a table `OPEN` with one function per chapter). Two or three shots of the PLACE come before the hero's own card: the beach at sunset, a wet street, the hospital, a roadblock, the base, the machine on the coast, the two corners of the harbour, the city and who moved in, islands, the solar system. Their captions are the narrator's recorded opening lines, which used to be read out over the first steps of play. Then the hero: height and abilities, what happened since, how to play. A skip leads to the hero's card, a second one into play (`skipTo` in `js/cine.js`). Shown once per visit; Restart and Play again begin at the card. Nobody hunts, eats or shoots while it runs, and the hero does not grow.
- **Newsreel** (`js/story_reel.js`), 36 s, the opening of chapter 1. A test site stands in the sea: a tower with the device, five warships, a launch; the blast lays the ships over. Then black water, 500 to 1000 m down (the narrator says four miles), the lure the only light, then the shallows.
- **Middle** (`js/story_beats.js`). One small scene at the moment it is about: 1 a gull looks down (12 things eaten), 2 a lifeguard looks twice and the beach runs (R 0.5), 9 GORMAUL and the tower (R 52), 11 the last rival looks at you (one is dead). Never in a fight. The others have theirs already: 3 FREEZE and the search, 4 code black, 5 the tanks, 6 Hangar 9, 7 the hunt, 8 the phases, 10 the next world, 12 the Sun, 13 the star. Chapters 12 and 13 have written titles for what is eaten, as in a silent film.
- **Closing** (`js/story.js` outro, `js/story_paper.js`). Every closing scene opens with a cut. Chapters 2, 3, 4, 5, 9 and 10 end on the front page of THE HARBOR HERALD with a photograph taken from the canvas; chapter 1 on a crab that watches it go, chapter 7 on the machine it turned round for. The photographs are kept (`dm_story_photos`, about 15 KB each, cleared by New story) and come back in the credits.

### Checkpoints

Chapters 6 and 8 to 13 remember the hero after each big step (`js/story_check.js`: a goal met, a new world reached, a size passed). A defeat then offers **From the last checkpoint** and **From the start**; the pause menu has **Last checkpoint** too, and Continue in the main menu goes on from it after the game was closed. Size, form, abilities, score, goals, the share of the world eaten and swallowed rivals come back; health is full; the world is built fresh. Living rivals return at the size they had against the hero, at most 1.15 x its size, 1 x after one defeat from there, 0.85 x after two.

### Difficulty

Easy, Normal or Hard, above the chapters in the menu (`js/story_diff.js`). It changes what a hit costs the hero (0.6, 1, 1.3) and how good the rivals are (one step down or up). FISSION has numbers of its own, and a limit: at the 6th, 3rd or 2nd knock-down (from the start or the last checkpoint) FERROX burns the hero's core out. The falls left are on the panel.

### Weather

A chapter may bring its own weather as data (`js/story.js`: `cfg.weather` = its name, `cfg.wx` = a list of states with `at` seconds or `on` a cue, `turn` = how long the change takes, and `rain dark fog wind storm every far sea`). It runs on match time, so a restart begins it again; no lightning strikes while a cut-scene runs. The police and the soldiers see exactly as they do in clear weather.

| Chapter | Weather | Why |
|---|---|---|
| 3 Most Wanted | steady rain, pouring after a minute | a hunted night in wet streets |
| 4 St. Mercy | the same rain; a thunderstorm far off comes nearer | the wards empty; the wing keeps the rain out |
| 5 Containment | morning mist that lifts in three minutes | soldiers on every bridge |
| 6 Fort Calder | a dark front, rain, then a storm on the cue `reveal` | the storm breaks when Hangar 9 opens |
| 7 Into the Deep | the same storm at sea by day, a heavy swell | the hunter in the lightning |
| all others | clear | |

## New technology, by build phase

1. **Story framework.** Story menu with chapter select and saved progress, chapter cards, objectives panel, chapter-complete flow, prologue cut-scene, chapters 1–2.
2. **Police.** Cops on foot, cops getting in and out of cars, search behaviour using the survival "spotted" sight test, sirens and radio, better police driving. Chapter 3.
   Built (`js/police.js`, `js/npc.js`): a HEAT meter (CALM → LOCKDOWN) raised by witnesses who phone in what you eat, by officers who see you, and most by eating an officer. One cruiser per heat level (up to 4) drives the road grid with lights and siren, brakes behind traffic and passes it, skids to the kerb near your last sighting; two officers open the doors and get out, search with flashlights, show `?` (suspicious) and `!` (sees you), aim and fire. Hiding: break their line of sight, stay out of torch beams, or dive into the sea. The search is an area (a circle of 86 to 150 m around the last sighting, drawn on the minimap, wider at higher heat): leave it while no officer sees you and the heat drains in a couple of seconds. Gunfire weakens as you grow (full strength to 2.8 m, about a sixth by 6.7 m). Each cruiser is a real vehicle: from 6.4 m you can eat it, officers inside included, which sends the heat to the top. Chapter 3 ends when its goals are met and the heat is clear, or as soon as you reach 6.8 m. When the heat is gone they walk back, get in and drive off. Being knocked down by gunfire near officers fails the chapter. Rigged figures for doctors, nurses, paramedics and soldiers and an ambulance with opening doors are in `npc.js` for chapters 4–5. Night look (no dynamic lights): `npcNight(k)` lifts the figures by their own colour and brightens unlit reflective trim (police and paramedic stripes, badges, torch lens); torches cast a soft volumetric cone plus a ground pool; cruisers carry headlight and tail-light flares, a headlight pool on the road, light-bar flares and a red/blue pool on the ground under the bar while parked. An officer that first sees you shows a FREEZE! caption and barks. Sounds are synthesised (layered gunshot crack/body/tail with street echoes, radio squelch + band-limited chatter, door click and slam). **Difficulty knobs:** every balance number of chapter 3 (dispatch timing, sight ranges and cones, awareness rates, aim and hit odds, shot damage, heat gains and cooling, officer speeds) is in `POLICE_TUNE` at the top of `js/police.js`, one commented line each.
3. **Hospital.** Hospital district and building, ward / operating / reception interiors, doctor, nurse and patient models, ambulances kept to the area. Chapter 4.
   Built (`js/story_hospital.js`): ST. MERCY GENERAL replaces the nearest city block to the hero (a walk-in wing with lobby/reception, a six-bed ward, ICU, emergency and an operating room, plus a tower with the red cross and a helipad). Walls cut away between camera and hero, and the roof lifts while you are inside. Twenty people at their posts (patients in beds and gurneys, nurses doing rounds, doctors, surgeons, a receptionist, two security guards on patrol). Once someone sees you, CODE BLACK goes over the PA: staff run for the exits and into the streets, some hide in corners, bedridden patients cower, guards try a taser while you are small and radio the police (chapter 3 police start calm and come back with the heat). Until then ambulances drive in with sirens, pull into the bay, open the rear doors and wheel a patient into Emergency. Synthesized PA chime, heart monitors, flatline, taser. Goals: eat 5 staff, eat 4 patients, leave nobody inside, grow to 7 m (bonus: a paramedic).
4. **Military.** Soldiers on foot, cordon, military base district (bunkers, hangars, radar, barracks), base-destruction goal, Proto FERROX reveal cut-scene. Chapters 5–6.
   Objective markers (`js/story_marks.js`): every open goal has a colour (the ◆ on its row of the goals panel); the nearest few of its targets carry a pin of that colour on screen, at the screen edge with the distance when they are out of view, and a diamond on the minimap. Targets still too big to eat are dimmed. Goals name their targets with `test` (a kind of thing to eat) or `mk` (a function returning points: roadblocks, base structures, the way out of a search area or cordon, the sea).
   Continuity between chapters: a chapter may start on land (`cfg.startIn: 'city' | 'shore'`) and may end on the hero walking off toward where the next one begins (`exit: 'inland' | 'sea'`). Chapter 2 walks up into town, 3 starts on a street corner, 4 and 5 end heading for the shore, 5 and 6 start on the shore, 6 ends in the sea and 7 and 8 rise from it.
5. **Water.** Monsters small enough for the water swim and dive, with underwater movement and look, surfacing ambushes, and AI that uses it. Chapter 7.
   Built (`js/swim.js`, `js/story_deep.js`): in water deeper than about its radius a monster that carries a Swimmer floats and swims faster than it wades; DIVE (C, D-pad down or left-stick click, a DIVE thumb button) sinks it until its head is under the surface: HIDDEN (people, boats and fish ignore it, it cannot be swallowed, it eats nothing). Biting while hidden bursts up in a surfacing lunge that snatches the boats and whales above and rams monsters. Under the surface the camera follows it down: teal fog, the surface seen from below, a vignette, bubbles, a muffled mix. Chapter 7: PROTO FERROX (FERROX held in its Proto Mk-I body, about 85 m tall) patrols the coast, chases what it sees, loses a hidden swimmer, searches with sonar pings (a hidden swimmer that moves fast is heard), lurks under the water where the sea is deep and lunges out at a swimmer that surfaces near it. Only active in that chapter.
6. **Atomic kill.** A downed, battered kaiju can be killed outright by atomic breath (hard to set up). Boss fight. GORMAUL / SKRITCH birth cut-scene. Chapter 8.
   Built (`js/atomic_kill.js`, `js/story_fission.js`): with `cfg.atomicKill` (story chapters only) a fully charged atomic breath whose blast lands on a DOWNED kaiju starts a meltdown: it glows and shakes for 3.6 s, then erupts in a reactor blast of its own (it can chain into other downed monsters). A monster may refuse it with `m.akGuard`. Chapter 8: FERROX rises in the harbour and is kept 1.1x the hero's size, so neither can swallow the other; three phases, one per knock-down (ARMOURED, OVERHEATING: it uses its own atomic breath, REACTOR EXPOSED: a knock-down keeps it on the ground for 8 s, long enough to charge and fire). The hero's atomic breath recharges in 28 s in this chapter. FERROX can melt the hero down the same way. Closing scene: the reactor blast spreads over the city; in the fallout an ape in the city zoo and a rat in the sewers grow into GORMAUL and SKRITCH.
7. **Late Earth.** Chapters 9–11 on the existing stages, plus the step-off-Earth cut-scene.
   Built (`js/story_late.js`): chapter 9 starts in the city at R 30 with GORMAUL and SKRITCH (about 0.8 of your size, growing faster than you) and ends at the seamless re-base into ISLES at R 120; chapter 10 starts directly in ISLES (`cfg.startTier: 1`) and ends when you reach CONTINENTS; the rivals start on other land and, after each re-base, are lifted back to 0.8 of your size. Chapter 11 starts in CONTINENTS: the hand-off into the solar system is held until you have killed a rival (swallowing counts; a rival marked `killedBy` the hero also counts, for the chapter 8 atomic kill), the last rival is brought along, and the closing scene has both of you walk off the globe toward the Sun. Size goals latch across re-bases.
8. **Cosmic finale.** Cosmic forms of each kaiju, eating the Sun, supernova into black hole, credits. Chapters 12–13.
   Built (`js/story_cosmic.js`): cosmic forms of DEEPMAW, FERROX, GORMAUL and SKRITCH (the monster's own hide and feature materials are patched in place: deep-space base, drifting nebula glow and twinkling stars in each species' colours, a nebula rim). Chapter 12 starts on the solar-system stage (the ladder stops there): eat 3 planets, grow to R 22, reach the Sun and a cut-scene pulls it out of the sky into your mouth (the rival is capped below Sun size). Chapter 13 starts on the cosmos stage with the hero bigger than the rival (the rival stays below 1.08 x the hero's radius, so it competes but cannot swallow the hero): devour 80% of the universe (whatever the rival eats or blasts counts too; eating the rival is a bonus). The hero burns brighter as the share grows (`js/starform.js`); at 80% (or when THE UNIVERSE itself is swallowed) the finale plays: the hero becomes a star, goes supernova, collapses into a black hole, everything left (things, the rival, the sky) falls in, black, and the credits roll over a synthesised score before the main menu. Free Play, Solo and Duel end the same way in the cosmos stage. The rival is the one recorded as `rival` in `dm_story` (a later chapter may set it), else the one chapter 12 used, else GORMAUL.

## Sound effects wanted (drop them in like last time)

Police radio chatter, siren "whoop", car door open/slam, pistol shot, taser, megaphone "freeze" (or a wordless megaphone squawk), hospital PA chime, heart monitor beep, flatline, military klaxon, base PA announcement, rifle burst, helicopter rotor close-up, underwater ambience, bubbles, sonar ping, surfacing splash, robot kaiju servo whine, robot roar, newsreel-style 1950s music and countdown, gull calls, dog bark, crab clicks, supernova boom, black hole drone, credits music.
