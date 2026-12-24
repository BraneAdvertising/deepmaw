# May this game be sold? Check of the rights, 2026-12-24

Read-only check of the copy `port-merge`. This is a careful reading, not legal advice. Nothing in the repository was changed, built or started. What goes into the package was read from the build scripts; no finished package was opened.

**Short answer: not yet.** No entry in `godot/LICENSES.md` names a licence that forbids a sale (no non-commercial, share-alike or editorial terms). What blocks a sale is material without papers: the owner's music, effects and voices, and three of the four monsters. Besides that there are a few small gaps in the credits.

## 1. Problems, the worst first

| No. | Problem | What to do | Who |
|---|---|---|---|
| 1 | **69 recordings in `snd/`** (6 music, 63 effects; in the game as `music_old.pak` and `owner.pak`): no source, no licence text. The only paper is the sentence "supplied by the owner, who says it may be used commercially". | Find source and licence of each (groups in section 4), or leave the two packs out: CC0 effects and the own "New music" are ready as replacement | owner |
| 2 | **Voices** (`godot/assets/story/vo`, 15 files): speaker or service unknown. `docs/VOICE_LINES.md` says "Use a Japanese voice in the generator", which points to a voice generator. Which one, and whether one was used, is written nowhere. | Name the service or the speakers, and the terms of the plan used at that time. If generated, it must be declared in the store's AI question | owner |
| 3 | **Monsters DEEPMAW, FERROX, SKRITCH**: `LICENSES.md` says "own work", `docs/STORE.md` says "[OWNER] who or what made them, right to sell". The pack came "as delivered" (commit 95cce8c1); its files name the program "Littoral / kaiju forge". The portraits are drawn from the web version, so the same question hangs on them. GORMAUL is different: made in code here (`tools/ape`), the log says without outside models. | Say who or what made the pack and under which terms; then correct one of the two documents | owner |
| 4 | **Eight jellyfish pictures without entry or credit**: `godot/assets/sea_life/comb_jelly_*` (5) and `cauliflower_jelly_*` (3). Their models are gone, the pictures stayed. Source: "Comb Jellyfish" and "Crown Jellyfish (Rhizostomeae)" by the Sketchfab user "n-", CC BY 4.0, credit required. `unused.py` goes by the names of models, so by its text it does not catch them and they would be packed. | Delete the eight pictures with their .import files (nothing found that uses them), or add the credit | us, small |
| 5 | **MIT notices not complete in the game.** MIT asks for the copyright line and the text. The text is on the credits page. Missing there and in `LICENCES.txt`: "Copyright (c) 2019 GPoSM" (moon) and "Copyright 2026 GloriousGlider8 (as YourSoftware Foundation...)" (rings of rain). They stand in `godot/assets/sky/LICENSE-*.txt`, but .txt files are not in the include filter of the export. | Put the texts of the `LICENSE-*.txt` files into `credits.json` (field `texts`, as for the font) | us, small |
| 6 | **Wave spectrum from three.js (MIT)**: named in `LICENSES.md` as a paragraph, not a table row, so `credits.py` skips it and the credits page does not name it. `LICENCES.txt` beside the game has it. | Add it as a table row | us, small |
| 7 | **Turtle**: the author (DigitalLife3D) asks for a fixed sentence, see section 3. Our credit has title, author, licence and link, not that sentence. | Add the sentence | us, small |
| 8 | **FSD50K** (the collection the free sounds came through): its page says "If you'd like to use FSD50K for commercial purposes, please contact" the two authors. Our papers do not mention this. Each clip has its own licence (CC0 according to the collection), and the collection's labels are not in the game, so the risk looks low. | A short mail to the authors, or a note on why it is not needed | owner decides |
| 9 | **Internal notes would reach buyers.** `LICENCES.txt` is a copy of `LICENSES.md`, with "origin and licence still to be confirmed by the owner" and an uploader's mail address in it. The credits page lists "Voice lines..." twice, without a name. | Clear once 1 and 2 are solved; shorten the mail address as the credits page does | us |
| 10 | **.NET**: licence and copyright are there. The separate list of third-party notices that Microsoft publishes with .NET is not mentioned in the build scripts. | Add that file to the package | us, small |

## 2. Files without an entry in godot/LICENSES.md

There is no folder `godot/addons`. Everything else under `godot/assets` was compared by group; the sea animals file by file.

| Group | Files | Origin found | Risk |
|---|---|---|---|
| `sea_life/comb_jelly_*`, `cauliflower_jelly_*` | 8 pictures | CC BY 4.0, see problem 4 | **real gap** |
| `army/*.glb` | 23 | own: exported from the web version's code by `tools/port/army_glb.js` | only the line is missing |
| `sea_life/sperm_whale`, `sea_fan`, `anemone` | 3 models and pictures | own: made by `sculpt.py` and `plants.py` | only the line is missing |
| `town/sky.hdr` and others | few | entry exists but names the old folder `speedtest/assets` | path to correct |
| `sound/ends, space, pieces, extra.pak` | 4 | not named one by one; described in `docs/PORT_SOUND.md` | line to complete |

The other way round: `flying_squid.glb` and `giant_octopus.glb` have an entry but no longer exist. Harmless.

**Borrowed code:** three places name a source, and all three have an entry: clouds (`dome.gdshader`), rings of rain (`wet.gdshaderinc`), wave spectrum (`SeaSpectrum.cs`). `MathF.cs` carries its notice. This was a search for names, links and licence words; code copied without a remark would not be found this way.

## 3. Table for the owner

### Safe, no credit owed

| What | Licence | Checked on the web today |
|---|---|---|
| Walls, grounds, sky, beach things, covered car, coral ground (Poly Haven) | CC0 | yes: "any purpose, including commercial work" |
| Office fronts, leaves (ambientCG) | CC0 | yes: "even for commercial purposes" |
| Fire, blasts, smoke (Unity Labs Paris) | CC0 | yes: "under CC0 license" |
| Bodies of the people (Blender Studio) | CC0 | partly: the download page refused us; a web search confirms CC0 for the bundle, not the name Dan Ulrich |
| 22 sea animals and corals (ffish.asia / floraZia.com, Digital Atlas of Ancient Life) | CC0 | one opened (hammerhead): CC0 |
| 109 free sound clips (Freesound, through FSD50K) | CC0 as each uploader said | one opened (scream 241591): CC0. The others were checked by us earlier only in the collection's lists |
| Houses, town and beach models, GORMAUL, icons, "New music", synthesised sounds | own work according to the log | cannot be checked from outside |

CC0 is only as good as the uploader's word. Nobody guarantees it.

### Allowed, credit or text needed, and it is there

| What | Licence | Credit in the game |
|---|---|---|
| Milky Way (ESO/S. Brunier) | CC BY 4.0 | yes. ESO's page allows commercial use with a visible, unaltered credit; no hint that ESO endorses the game |
| 21 sea models from Sketchfab | CC BY 4.0 | yes: title, author, licence, link and "changed". Licence of all 21 read again today: all "CC Attribution" |
| Font Inter | OFL 1.1 | yes, full text. May be sold inside a game, not on its own |
| fdlibm | own notice | yes |
| Godot Engine and its parts | MIT and others | yes, the engine prints its own list |
| Clouds (Clay John, Godot) | MIT | yes, same copyright holders as the engine |

Two remarks. The ORCA model (Cenker Turhan) is CC BY, but its tags include "gta5" and "ragnarok". That proves nothing; whoever wants to be sure asks the author or replaces it. The "Small fish" (The SpezX) carries the tag "noai", a wish about AI training, not about games.

### Allowed, but the credit is incomplete

Moon and rings of rain (problem 5), wave spectrum (6), turtle (7), .NET notices (10), jellyfish pictures (4).

Sentence wanted for the turtle: "The author(s) acknowledge the Digital Life project and the Department of Biodiversity, Conservation and Attractions' North West Shelf Flatback Turtle Conservation Program for creation of the 3D flatback turtle model".

### Missing before a sale

The owner's music, effects and voices, and the origin of three monsters (problems 1 to 3).

## 4. The owner's recordings, grouped

**No file carries a title, artist or source.** 68 of the 69 have no tag at all; `nuke_wind` and the voices only show the program we saved them with. So the files do not say where they come from. What can be told is when they came and in which format. Files of one format may have come out of the same place; that is a hint for the search, not a proof.

**When they came**

| Group | Files |
|---|---|
| A. In the very first import (f2b16061, 2026-12-15), nothing said about them: 21 | airraid, ambulance, atomic, growl, growl2, mus_big, mus_breath, nuke_charge, nuke_ex1, nuke_ex2, nuke_laser, police, scream, scream_m2, scream_m3, scream_w1 to w4, stomp, swim |
| B. Uploaded through the GitHub page the same day (a5f24df4), named by what they are for: 48 | all others, with mus_small, mus_menu, mus_space, mus_survival. The old names are descriptions such as "monkey monster roar large 1"; none names a shop or author |
| C. Voices (da70a8fe and 10891966, 2026-12-15): 16 files, 15 of them in the Godot version | cut and saved again by our tools, so any trace of the origin is gone. The uncut recordings would help: the owner should look for them |

**Format (all 69)**

| Format | Files |
|---|---|
| 24 kHz, 160 kbit/s: 12 | airraid, ambulance, ape_growl_s, ape_roar_m1, boat_big, bot_charge, bot_idle, bot_ready, grab_growl, growl, heartbeat, scream_w1 |
| 44.1 kHz, 256 kbit/s: 27 | ape_death, ape_growl_m, atomic, boat_small, bot_hurt, cine_whoosh, crowd_panic, crumble, dm_growl_l, end_defeat, grow, gulp, level_up, lost_you, mus_breath, mus_menu, mus_space, nuke_charge, nuke_ex2, panic1, panic2, police, pvp, rat_roar, rat_roar_s, stomp, swim |
| 48 kHz, 256 kbit/s: 29 | ape_growl_l, ape_roar_l1, ape_roar_l2 (the same file twice), ape_roar_m2, bone1 to 3, bot_step_l, bot_step_m, car_alarm, cine_impact, grab, growl2, laser_init, mus_big, mus_small, mus_survival, nuke_ex1, nuke_laser, scream, scream_m2, scream_m3, scream_w2, scream_w3, scream_w4, spot_far, spot_mid, spot_near, step_person |
| 44.1 kHz, 192 kbit/s, saved again by us: 1 | nuke_wind |

**What to write down for each group:** where it was got (shop, service, person), on which account and plan, the date, the licence text or receipt, and for music also whether players may show it in videos. Start with the six pieces of music and the voices.

## 5. What was not checked

- 108 of the 109 Freesound pages, 21 of the 22 CC0 sea models, and the single pages of Poly Haven and ambientCG (their general licence pages were read).
- Whether an uploader really owned what he gave away.
- The name of the game as a trademark (already open in `docs/STORE.md`).
- The web version's own pictures and libraries, apart from `snd/` and `kaiju/`.
