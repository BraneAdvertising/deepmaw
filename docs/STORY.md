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
| 13 | **Event Horizon** | stage 5 | | Cosmos | The last cosmic rival | Rival eaten, universe eaten. Then supernova, black hole, black screen, credits. |

## New technology, by build phase

1. **Story framework.** Story menu with chapter select and saved progress, chapter cards, objectives panel, chapter-complete flow, prologue cut-scene, chapters 1–2.
2. **Police.** Cops on foot, cops getting in and out of cars, search behaviour using the survival "spotted" sight test, sirens and radio, better police driving. Chapter 3.
   Built (`js/police.js`, `js/npc.js`): a HEAT meter (CALM → LOCKDOWN) raised by witnesses who phone in what you eat, by officers who see you, and most by eating an officer. One cruiser per heat level (up to 4) drives the road grid with lights and siren, brakes behind traffic and passes it, skids to the kerb near your last sighting; two officers open the doors and get out, search with flashlights, show `?` (suspicious) and `!` (sees you), aim and fire. Hiding: break their line of sight, stay out of torch beams, or dive into the sea. When the heat is gone they walk back, get in and drive off. Being knocked down by gunfire near officers fails the chapter. Rigged figures for doctors, nurses, paramedics and soldiers and an ambulance with opening doors are in `npc.js` for chapters 4–5. Night look (no dynamic lights): `npcNight(k)` lifts the figures by their own colour and brightens unlit reflective trim (police and paramedic stripes, badges, torch lens); torches cast a soft volumetric cone plus a ground pool; cruisers carry headlight and tail-light flares, a headlight pool on the road, light-bar flares and a red/blue pool on the ground under the bar while parked. An officer that first sees you shows a FREEZE! caption and barks. Sounds are synthesised (layered gunshot crack/body/tail with street echoes, radio squelch + band-limited chatter, door click and slam). **Difficulty knobs:** every balance number of chapter 3 (dispatch timing, sight ranges and cones, awareness rates, aim and hit odds, shot damage, heat gains and cooling, officer speeds) is in `POLICE_TUNE` at the top of `js/police.js`, one commented line each.
3. **Hospital.** Hospital district and building, ward / operating / reception interiors, doctor, nurse and patient models, ambulances kept to the area. Chapter 4.
   Built (`js/story_hospital.js`): ST. MERCY GENERAL replaces the nearest city block to the hero (a walk-in wing with lobby/reception, a six-bed ward, ICU, emergency and an operating room, plus a tower with the red cross and a helipad). Walls cut away between camera and hero, and the roof lifts while you are inside. Twenty people at their posts (patients in beds and gurneys, nurses doing rounds, doctors, surgeons, a receptionist, two security guards on patrol). Once someone sees you, CODE BLACK goes over the PA: staff run for the exits and into the streets, some hide in corners, bedridden patients cower, guards try a taser while you are small and radio the police (chapter 3 police start calm and come back with the heat). Until then ambulances drive in with sirens, pull into the bay, open the rear doors and wheel a patient into Emergency. Synthesized PA chime, heart monitors, flatline, taser. Goals: eat 5 staff, eat 4 patients, leave nobody inside, grow to 7 m (bonus: a paramedic).
4. **Military.** Soldiers on foot, cordon, military base district (bunkers, hangars, radar, barracks), base-destruction goal, Proto FERROX reveal cut-scene. Chapters 5–6.
5. **Water.** Monsters small enough for the water swim and dive, with underwater movement and look, surfacing ambushes, and AI that uses it. Chapter 7.
6. **Atomic kill.** A downed, battered kaiju can be killed outright by atomic breath (hard to set up). Boss fight. GORMAUL / SKRITCH birth cut-scene. Chapter 8.
7. **Late Earth.** Chapters 9–11 on the existing stages, plus the step-off-Earth cut-scene.
8. **Cosmic finale.** Cosmic forms of each kaiju, eating the Sun, supernova into black hole, credits. Chapters 12–13.
   Built (`js/story_cosmic.js`): cosmic forms of DEEPMAW, FERROX, GORMAUL and SKRITCH (the monster's own hide and feature materials are patched in place: deep-space base, drifting nebula glow and twinkling stars in each species' colours, a nebula rim). Chapter 12 starts on the solar-system stage (the ladder stops there): eat 3 planets, grow to R 22, reach the Sun and a cut-scene pulls it out of the sky into your mouth (the rival is capped below Sun size). Chapter 13 starts on the cosmos stage with the hero bigger than the rival: eat the rival, grow to R 32, swallow THE UNIVERSE; then the finale: the hero swells and goes supernova, collapses into a black hole, the universe streams in, black, and the credits roll over a synthesised score before the main menu. The rival is the one recorded as `rival` in `dm_story` (a later chapter may set it), else the one chapter 12 used, else GORMAUL.

## Sound effects wanted (drop them in like last time)

Police radio chatter, siren "whoop", car door open/slam, pistol shot, taser, megaphone "freeze" (or a wordless megaphone squawk), hospital PA chime, heart monitor beep, flatline, military klaxon, base PA announcement, rifle burst, helicopter rotor close-up, underwater ambience, bubbles, sonar ping, surfacing splash, robot kaiju servo whine, robot roar, newsreel-style 1950s music and countdown, gull calls, dog bark, crab clicks, supernova boom, black hole drone, credits music.
