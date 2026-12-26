# Sound

Kept by the sound lane. Nobody in this lane can hear: everything here is measured on offline renders of the game's own sound engine (`tools/dev/snd.js`, `tools/dev/sndlab.js`), at the speakers, after all compressors and the limiter. M = loudest 400 ms, K-weighted (LUFS scale).

## What a player notices, worst first (state of 7818647)

1. **Footsteps bury the fight, and size is not heard.** A hatchling of R 0.3 steps at M -15, a titan of R 40 at -15: the same. Beside that a hit is -29 to -21, a bite -33 to -26, a chomp -31 to -24, a tear -28 to -24, the roar -18. The step is the loudest thing in ordinary play at every size. Roars hardly change with size either (-18.3 to -17.5).
2. **Wrong and repeated voices.** GORMAUL and SKRITCH cry out in pain with DEEPMAW's growl; FERROX, a machine, roars with it too. DEEPMAW's roar is always the same 3.4 s of one file. `ape_roar_l1` and `ape_roar_l2` are the same file byte for byte, so the big GORMAUL has one roar.
3. **The world is silent.** The town, the sea, birds, crickets, wind and space were made by the synthesised score, which is off since the recorded score came. Between two events there is only music.
4. **The music knows only the size of the hero.** Calm, hunted, in a fight or at a boss: the same loop. `mus_small` fades out for its last 10 s and starts again, so there is a hole every 3 minutes; `mus_menu` and `mus_space` end in silence too.
5. **No rooms.** Under water everything sounds as in the air. A street and an open field have the same echo.
6. **Recordings at very different levels.** Screams from -17 to -4 (13 dB apart, picked at random), the car alarm at -35 (heard at -48: not at all), the steps of the person in Survival at -55 (not at all).
7. **Nothing steps back for a roar.** Only the atomic blast and voice lines duck the rest.
8. **Loops with a gap**: files whose start is silent for 0.1 to 0.4 s (swim, airraid, bot_idle) loop with a hole.

## How it works now

| File | Holds |
|---|---|
| js/audio.js | the engine: buses, voice budget, distance law, the synthesised cues |
| js/sndmix.js | TRIM: the level of every cue at five sizes; FILE and START: recordings brought to one level, silence at their head skipped; VOICE: who cries how; the bus of the cries, and the duck under a roar |
| js/ambience.js | under water, street and open field, echo; beds of town, sea, wind, the deep, space; birds, gulls, crickets, far calls of the deep |
| js/score.js | seamless loops, the change between small and big, heat (calm, hunted, fight, boss), drums and low tones on the beat of the running track |
| js/crush.js | many things breaking at once become one continuous sound (rubble, stone, mass, molten hiss under the ray); sirens, screams, horns and alarms have places and a bus of their own |
| js/footfall.js, js/sndbank.js, js/audioloops.js, js/vo.js | steps, recorded events, register of loops, spoken lines |

- **Change a level**: edit `tools/dev/sndgoal.js`, then `FIT=1 node tools/dev/snd.js step,hit` writes TRIM. Do not turn a cue up by hand by more than 10 dB: it saturates, sounds flat and stops falling with distance. Make the cue itself longer or wider instead.
- **See a level**: `node tools/dev/snd.js` (all cues), `tools/dev/air.js` (places), `tools/dev/scorelab.js` (music); `WAV=1` writes wav files and spectrogram sheets to tools/dev/out/. `tools/dev/sndcost.js`: cost.
- **The ray on houses**: `node tools/dev/beamsnd.js 25` records what the running game asks for, `NAME=x node tools/dev/beamlab.js` renders it (H_ROOT = another build to compare).
- **Test**: `tools/test/sound.js`; also audio_distance, audio_leak, audio_stress.
- **Add a cue**: a line in K (js/audio.js) and `_name`, a goal, a fit.

## Before and after (LUFS, loudest 400 ms, next to the hero; R 0.3 / 2 / 8 / 40)

| | before | after |
|---|---|---|
| step | -15 / -15 / -15 / -15 | -31 / -26 / -21 / -19 |
| roar of DEEPMAW | -18 / -18 / -18 / -18 | -24 / -19 / -15 / -14 |
| blow that lands | -29 / -26 / -24 / -22 | -26 / -21 / -18 / -17 |
| chomp | -31 / -27 / -26 / -24 | -28 / -22 / -19 / -18 |
| heat ray, held | -17 / -15 / -14 / -13 | -24 / -20 / -19 / -18 |
| car alarm | -48 | -27 / -27 / -28 / -30 |

Spectrograms: docs/art/r33/sound_places.jpg (places), sound_score.jpg (seams, and calm / hunt / fight / boss), sound_ray.jpg (the ray on houses at R 45, before and after; the calls of one recorded play laid over each other five times). Voices are chosen by chance, so single measurements differ by 2 dB or so.

## The recorded files

Origin as far as git tells (full history, 2026-12-24). No file carries a tag that names an author, and **no commit names a source or a licence for any of them**: the owner has to fill that in before a sale. "Used" = a line of code plays it; all but ape_roar_l2 are used.

| File | s | M | Used for | Origin |
|---|---|---|---|---|
| airraid | 77.3 | -6 | siren of the city tower, loop | in the first import (f2b1606), nothing said about it |
| ambulance | 17.5 | -9 | sirens (4 of 10), 8 s slices | in the first import (f2b1606), nothing said about it |
| ape_death | 2.0 | -17 | GORMAUL devoured | uploaded by the owner (a5f24df) as "monkey monster death" |
| ape_growl_l | 8.8 | -9 | GORMAUL idle, large | uploaded by the owner (a5f24df) as "monkey monster growl when large" |
| ape_growl_m | 1.5 | -11 | GORMAUL idle, medium | uploaded by the owner (a5f24df) as "monkey monster growl when medium" |
| ape_growl_s | 17.0 | -14 | GORMAUL idle, small, short bits | uploaded by the owner (a5f24df) as "monkey growl small but use quietly and broken up" |
| ape_roar_l1 | 5.3 | -12 | GORMAUL roar, large | uploaded by the owner (a5f24df) as "monkey monster roar large 1" |
| ape_roar_l2 | 5.3 | -12 | nothing any more: the same file as ape_roar_l1 | uploaded by the owner (a5f24df) as "monkey monster roar large 2" |
| ape_roar_m1 | 5.6 | -4 | GORMAUL roar, small | uploaded by the owner (a5f24df) as "monkey monster roar medium" |
| ape_roar_m2 | 8.0 | -11 | GORMAUL roar, small | uploaded by the owner (a5f24df) as "monkey monster roar medium 2" |
| atomic | 6.5 | 0 | heat ray | in the first import (f2b1606), nothing said about it |
| boat_big | 4.2 | -11 | ship horns | uploaded by the owner (a5f24df) as "big boat" |
| boat_small | 1.3 | -8 | boat horns | uploaded by the owner (a5f24df) as "small boat" |
| bone1 | 0.6 | -12 | eating | uploaded by the owner (a5f24df) as "bone crunch 1" |
| bone2 | 0.4 | -15 | eating | uploaded by the owner (a5f24df) as "bone crunch 2" |
| bone3 | 0.8 | -13 | eating | uploaded by the owner (a5f24df) as "bone crunch 3" |
| bot_charge | 4.7 | -0 | FERROX atomic charge | uploaded by the owner (a5f24df) as "robot monster - charging atomic - needs to be pitched down a little and quieted" |
| bot_hurt | 1.5 | -11 | FERROX hurt | uploaded by the owner (a5f24df) as "robot monster - injured" |
| bot_idle | 38.1 | -18 | FERROX hum, loop | uploaded by the owner (a5f24df) as "robot monster - passive quiet sounds of the robot" |
| bot_ready | 1.2 | -8 | FERROX atomic ready | uploaded by the owner (a5f24df) as "when atomic is ready on top of just the robot kaiju" |
| bot_step_l | 2.3 | -10 | FERROX steps, large | uploaded by the owner (a5f24df) as "robot monster - footstep - large" |
| bot_step_m | 1.2 | -9 | FERROX steps, small | uploaded by the owner (a5f24df) as "robot monster - footstep - medium" |
| car_alarm | 10.6 | -35 | car alarms | uploaded by the owner (a5f24df) as "car_alarm" |
| cine_impact | 1.5 | -10 | cut-scenes | uploaded by the owner (a5f24df) as "cine_impact" |
| cine_whoosh | 2.1 | -14 | cut-scenes | uploaded by the owner (a5f24df) as "cine_whoosh" |
| crowd_panic | 22.1 | -17 | crowd, loop | uploaded by the owner (a5f24df) as "crowd_panic" |
| crumble | 7.1 | -14 | falling buildings | uploaded by the owner (a5f24df) as "building_crumble" |
| dm_growl_l | 8.6 | -14 | DEEPMAW idle, large; roar | uploaded by the owner (a5f24df) as "deepmaw growl when large" |
| end_defeat | 10.0 | -18 | defeat | uploaded by the owner (a5f24df) as "end_defeat" |
| grab | 2.0 | -17 | grabbing | uploaded by the owner (a5f24df) as "grab" |
| grab_growl | 5.6 | -5 | grabbing | uploaded by the owner (a5f24df) as "grabbing growl" |
| grow | 3.2 | -15 | new size | uploaded by the owner (a5f24df) as "when you grow every next big size" |
| growl | 7.5 | -12 | DEEPMAW roar, hurt, idle growl | in the first import (f2b1606), nothing said about it |
| growl2 | 77.1 | -4 | DEEPMAW roar and idle growl, slices | in the first import (f2b1606), nothing said about it |
| gulp | 0.6 | -18 | swallowing | uploaded by the owner (a5f24df) as "gulp - needs to be slowed and pitched down" |
| heartbeat | 0.8 | -13 | Survival, loop | uploaded by the owner (a5f24df) as "hearbeat_loop"; changed in 68a88b4 ("new racing heartbeat loop") |
| laser_init | 3.0 | -10 | heat ray starts | uploaded by the owner (a5f24df) as "stack on top of F lazer as the lazer initialization sound" |
| level_up | 3.0 | -18 | ability gained | uploaded by the owner (a5f24df) as "level_up" |
| lost_you | 5.9 | -7 | Survival, story police | uploaded by the owner (a5f24df) as "lost_you" |
| mus_big | 69.1 | -6 | score from R 3.2 up | in the first import (f2b1606), nothing said about it |
| mus_breath | 33.8 | -8 | stinger at the first atomic breath | in the first import (f2b1606), nothing said about it |
| mus_menu | 122.0 | -11 | title screen | uploaded by the owner (a5f24df) as "menu music" |
| mus_small | 183.6 | -6 | score, small hero | replaced by the owner's upload "replace the cute small music like when you're tiny and on the beach with this" (23820ea) |
| mus_space | 222.0 | -8 | score, stage 4 and up | uploaded by the owner (a5f24df) as "mus_space" |
| mus_survival | 97.2 | -10 | score of Survival | uploaded by the owner (a5f24df) as "mus_survival" |
| nuke_charge | 5.0 | -4 | atomic charge | in the first import (f2b1606), nothing said about it |
| nuke_ex1 | 2.5 | -4 | atomic blast | in the first import (f2b1606), nothing said about it |
| nuke_ex2 | 3.6 | -5 | atomic blast, second layer | in the first import (f2b1606), nothing said about it |
| nuke_laser | 4.0 | -12 | great beam | in the first import (f2b1606), nothing said about it |
| nuke_wind | 2.7 | -18 | atomic charge, layer | uploaded by the owner (a5f24df) as "layer onto the atomic wind up - re-speed this clip to match the length of time atomic is winding up in animation"; re-encoded to the length of the charge (56a0f5a) |
| panic1 | 7.5 | -20 | Survival, out of breath | uploaded by the owner (a5f24df) as "breath_panic 1" |
| panic2 | 8.2 | -16 | Survival, running | uploaded by the owner (a5f24df) as "breath_panic 2" |
| police | 5.4 | -15 | sirens | in the first import (f2b1606), nothing said about it |
| pvp | 1.3 | -16 | monsters may fight now | uploaded by the owner (a5f24df) as "when PVP is enabled" |
| rat_roar | 2.3 | -9 | SKRITCH roar | uploaded by the owner (a5f24df) as "rat monster roar" |
| rat_roar_s | 4.2 | -15 | SKRITCH roar, small | uploaded by the owner (a5f24df) as "rat monster roar when small" |
| scream | 2.1 | -17 | crowd screams | in the first import (f2b1606), nothing said about it |
| scream_m2 | 2.4 | -17 | crowd screams | in the first import (f2b1606), nothing said about it |
| scream_m3 | 4.7 | -17 | crowd screams | in the first import (f2b1606), nothing said about it |
| scream_w1 | 2.4 | -13 | crowd screams | in the first import (f2b1606), nothing said about it |
| scream_w2 | 1.8 | -7 | crowd screams | in the first import (f2b1606), nothing said about it |
| scream_w3 | 8.1 | -4 | crowd screams | in the first import (f2b1606), nothing said about it |
| scream_w4 | 2.3 | -4 | crowd screams | in the first import (f2b1606), nothing said about it |
| spot_far | 15.9 | -7 | Survival, story police | uploaded by the owner (a5f24df) as "spotted - far away" |
| spot_mid | 10.9 | -5 | Survival, story police | uploaded by the owner (a5f24df) as "spotted - medium distance" |
| spot_near | 13.1 | -6 | Survival, story police | uploaded by the owner (a5f24df) as "spotted - close up" |
| step_person | 0.5 | -55 (raised by 30 dB in play) | Survival, own steps | uploaded by the owner (a5f24df) as "footsteps_person" |
| stomp | 1.9 | -7 | monster footsteps, quake | in the first import (f2b1606), nothing said about it |
| swim | 22.1 | -19 | swimming, loop | in the first import (f2b1606), nothing said about it |
`snd/vo/*.mp3` (16 files, 32 kHz mono): spoken story lines, Japanese, one file per chapter (c1 to c11, prologue p, cut-scenes x1 to x4), added in da70a8f as "recorded takes ... cut into lines by speech recognition". Who speaks is not said. Used by js/vo.js.

## Free sounds in store

39 CC0 masters (OGG, 48 kHz, mono, 4.7 MB) lie in `tools/snd_src/free/`, named by purpose; `snd/LICENSES.md` names clip, author and change for each; `tools/snd_src/build.py` makes both. **Nothing in the web version plays them yet.** Chosen by title, description and measured level, not by ear.

Covered: big cats, howler monkeys, an angry dog, rats, ship horns, a mechanical stomp, creaking steel, glass, rubble, bones, a blast, tank and howitzer shots, helicopters, jets, a digger's engine, city, traffic, surf, coast at night, gulls, crickets, rain, wind.
Still missing: a real house coming down, large sheets of glass, tearing flesh, true under-water ambience, a crowd in panic without laughter, tracks of a tank, a reptile for DEEPMAW, real mountain wind. opengameart.org shuts AI agents out in its robots.txt and was left alone; kenney.nl answered 403; Wikimedia Commons answered 429 (too many requests) and can be tried again; archive.org and NASA answered and were not searched yet.

## The Godot version

- **Rules** without the engine: `godot/core/Sound` (Hearing: distance and size; Places: 32 places, of which two are kept for sirens and three for the town, five at most for what breaks; Rubble: many breaking things become one roar; Mood: danger of the music). Checks: `dotnet run --project godot/test/sound`.
- **Engine side:** `godot/game/Audio`. `SoundView` plays; `SoundWorld.cs` turns `World.Events` into sound and reads from the world what lasts (rays, charges, falling houses, frightened people, held-up cars, hunters near the hero). `SoundMix` makes the buses under Music and Effects; `SoundScore` the music with its three layers.
- **For other lanes:** `Siren(id, at)`, `AirRaid`, `Helicopter`, `Engine` each frame while they last; `Gun`, `Missile`, `Jet`, `Scream`, `Horn`, `CarCrash`, `Roar`, `Rooms`, `Collapse` once. `Houses`, `Army`, `Sharks` and `Police` are taken from the world or the match; a scene without a match sets them (Online, Story). `Sky` = the Look of the scene: rain and thunder. Sirens belong to patrol cars only.
- **Bake again:** `node tools/port/sound/bake.js [part]`, `node tools/port/sound/levels.js` (levels wanted, from tools/dev/sndgoal.js). The packs are plain files, so an export needs them in its include filter (it is in godot/export_presets.cfg).
- **Listen:** `demo/sound.tscn` (keys 1 to 8), recordings in `docs/art/port/sound_*.ogg`, made by `tools/port/sound/samples.sh`. Any match without a screen, in real time: `$GODOT --headless --path godot game/main.tscn -- --mode=duel --r=6 --bot --play=40 --soundlog --soundrec=/tmp/duel.wav` (counts of every sound, and what was heard).
- **Size:** past the largest recordings everything slows down further; steps, roars, falls and quakes of big monsters sound once more an octave lower and twice as long on top of themselves (`Cue.Heavy`).
- **Water:** the surface parts two worlds (`Waterline`): what is on its other side is 13 dB fainter and dull; the hero's own voice under water has a bus of its own (`Own`) and stays loud.
- **Spoken lines** all lie at the same loudness: `python3 tools/port/sound/lines.py` after new recordings.
- **Loudness of every mode:** `bash tools/port/sound/loud.sh [mode...]`.
- **Voices, steps, screams, crowd, brick:** `python3 tools/port/sound/free.py [voices,steps,town]`, only from CC0 masters in tools/snd_src/free and synthesis. Five states: mutter (calm), hunt, hurt, die, roar (triumphant); six grounds: sand, grass, street, wet, shallow, rubble (heaps of a fallen house and roofs).
- **Walls:** skins 0 to 9 of core/City are glass, from 40 m up on steel; 12 and 13 plaster; the others brick (`SoundWorld.WallOf`).
- **Life round the town, eating, finishers** (`SoundLife.cs`, pack `life`): each species eats in its own way (`eat.<species>`); whoever has somebody in its jaws or hands is read from the fight every picture (`Grips`). Church bells strike the hours of the passing day, and quickly when many people near by are afraid (once in two minutes). Hens, sheep, dogs, garden birds and pigeons fade out for a hero of R 2.5 to 14.
- **Chapters 4 to 6** (`SoundStory.cs`): the scene sets `Ward` and `Camp`; `Shots()` after every step, because the rules forget tasers, walls and shots at the next. Alarms ring 12 to 15 s, then a few seconds in about 40.
- **Title screen** (`TitleMusic.cs`): `mus_menu` at -24 LUFS, in over 1.5 s, on while a match is built, out over 3 s when it can be seen. Record the join: `$GODOT --headless --path godot -- --titlerec=/tmp/t.wav --titlefor=8 --soundfor=60`.
- **Staged moments** for recording: `demo/sound_play.tscn -- --scene=finish --who=ferrox`, `lock`, `farm`, `harbour`, `church`, `garden`, `lamps`, `heaps`.
- **Rare moments** in the real game: `demo/sound_play.tscn -- --scene=dive|beast|pistols`. `--soundlog` also prints what sound costs, and every picture in which it took more than 4 ms; `--nosound` leaves it out to compare.
- **The open sea** (`SoundSea.cs`, pack `deep`): the hunters each have a voice (old bull, squid, nightgape), the squid and the bull strike flat (`slap`); breath and breaking through the surface come from the picture (`SeaLifeView.Stirred`), so that water and sound meet. Chapter 7 (`Abyss`): engines and horns of boats, hulls that break, the machine's engine, its warning when it sees somebody, its short circuit when it is rammed, a heartbeat while it searches near a hidden hero. Chapter 8 (`Reactor`): the machine burns, and rings when the reactor lies open. **Doors:** `Door()` reads who went in or out; only one in fear slams it, and a giant (R 25 and more) hears none.
- **Speech:** music 11 dB back (was 7), everything else 4 dB. After new lines always run `tools/port/sound/lines.py`: without it they play as they were recorded, up to 16 dB too loud.
- **Repeats:** shells, guns, horns, slams, the bell get 1.5 dB fainter with each repeat, 6 at most, and are fresh after four quiet seconds (`Cue.Tires`).

### How loud things are beside each other

`bash tools/port/sound/levels.sh`: Free Play with the test player, 80 s, no screen. LUFS at the ear, median, **before → after** the change of 2026-12-24 (in brackets how often, or for how many seconds, after it). The music lies at -30. A dash: did not happen in that run; two runs are never the same.

| Sound | R 1 | R 8 | R 40 | R 300 |
|---|---|---|---|---|
| step.deepmaw | -27 → -27 (130) | -23 → -23 (144) | -26 → -26 (80) | -29 → -29 (96) |
| ground.street | -30 → -30 (19) | -42 → -47 (189) | -24 → -24 (5) | not heard |
| crunch | -38 → -36 (97) | -51 → -50 (184) | -54 → -52 (6) | -48 → -46 (55) |
| eat.deepmaw | -28 → -28 (34) | -26 → -26 (10) | not heard | -26 → -26 (26) |
| deepmaw.hurt | not heard | -22 → -22 (6) | -20 → -20 (26) | not heard |
| deepmaw.roar | -19 → -19 (1) | not heard | not heard | not heard |
| cry | -30 → -33 (3) | -31 → -30 (13) | -35 → -33 (26) | -34 → -34 (7) |
| door.slam | -29 → -32 (8) | -38 → -46 (70) | -35 → - | -35 → - |
| horn | -29 → -31 (4) | -30 → -29 (3) | -32 → -31 (30) | -26 → -32 (10) |
| bell | -34 → -38 (2) | -26 → -33 (8) | -26 → -34 (12) | -27 → -33 (9) |
| lamp | not heard | -45 → -49 (48) | -36 → -35 (17) | not heard |
| metal | -27 → -27 (17) | -33 → -47 (39) | - → -32 (1) | not heard |
| explode | not heard | -47 → -44 (15) | -18 → -22 (53) | -22 → -29 (11) |
| missile | not heard | -48 → -48 (16) | -28 → -31 (59) | -29 → -31 (13) |
| heli (lasting) | not heard | -32 → -34 (74 s) | -22 → -22 (158 s) | -24 → -28 (144 s) |
| siren (lasting) | -54 → -53 (7 s) | -32 → -31 (147 s) | -27 → -27 (160 s) | not heard |
| grind (lasting) | -32 → -32 (9 s) | -24 → -22 (60 s) | -24 → -24 (75 s) | -24 → -25 (73 s) |
| surf (lasting) | -38 → -38 (49 s) | -39 → -39 (23 s) | -42 → -43 (49 s) | -44 → -44 (75 s) |
| garden (lasting) | -53 → -51 (21 s) | not heard | not heard | not heard |
| unlock | -18 → -21 (1) | -18 → -21 (5) | -18 → -21 (3) | not heard |

Changed because of it: bell, horns, missiles and shells fainter for giants; doors silent from R 25 up; the sound of a new power -18 to -21; garden birds, hens, dogs and small mouthfuls 3 dB louder. Still low: dogs, hens and gardens are only heard from beside them (they are out of town, the test player is not).

Nothing clips: `--scene=brawl` (the hero and three of its size in one heap): peaks before the limiter at most -4.3, -2.8, -2.5 and -1.1 dBFS at R 1, 8, 40 and 300; the limiter (-1.5) works in 0, 0, 0 and 0.5 % of the pictures.

### All modes

`bash tools/port/sound/loud.sh`: 40 s of each, played by the test player without a screen (LUFS, LU, dBFS; 2026-12-24; the test player's 40 s, not a whole match):

| Mode | whole | loudest 3 s | range | peak |
|---|---|---|---|---|
| Duel, R 6 | -20.1 | -16.8 | 6.5 | -3.3 |
| Feast | -24.6 | -23.3 | 2.4 | -9.0 |
| Free Play, R 2 | -24.0 | -22.5 | 3.1 | -6.2 |
| Free Play, R 12 | -16.7 | -15.1 | 8.6 | -1.5 |
| Free Play, R 25 | -15.7 | -14.5 | 9.0 | -1.5 |
| Free Play, R 60 | -19.4 | -16.0 | 9.5 | -4.0 |
| Free Play, R 300 | -16.5 | -14.9 | 3.2 | -1.5 |
| Free Play among continents, R 40 km | -18.4 | -16.8 | 4.3 | -3.5 |
| Free Play in space, R 30 000 km | -20.5 | -16.5 | 9.1 | -4.2 |
| Free Play, R 4, storm | -21.2 | -19.0 | 4.0 | -6.0 |
| Free Play, R 5, diving | -21.9 | -18.1 | 6.9 | -5.2 |
| Survival | -25.7 | -22.6 | 4.7 | -9.4 |
| Chapter 2 | -24.9 | -22.5 | 6.3 | -9.3 |
| Chapter 3 | -23.7 | -21.1 | 4.3 | -7.2 |
| Chapter 4 | -22.8 | -19.7 | 4.3 | -6.7 |
| Chapter 5 | -24.8 | -22.4 | 6.9 | -6.8 |
| Chapter 6 | -21.7 | -17.8 | 7.2 | -4.9 |
| Chapter 7 | -22.6 | -19.3 | 6.1 | -6.3 |
| Chapter 8 | -23.1 | -19.0 | 5.3 | -4.7 |
| Online, host | -24.0 | -23.0 | 1.4 | -9.0 |

(The chapters were later brought to one loudness, all thirteen between -19.3 and -21.3 LUFS over 150 s: `SoundView.TrimOf`.) Quietest to loudest: 10 LU, Survival (a person who hides) to a brawl at R 25. Nothing was levelled out further: big monsters are to be louder.

### First and last

`SoundEnds.cs`, pack `ends`. The picture tells which body comes ashore (`KaijuView.Coming`), for the rules stand it on the beach from the start: `Seen()` gives the one that is heard. `Greets()` is a roar with two echoes from the town, `Closes()` the end: bones, gulp, the winner's roar and a low note in the key of the track (rising fifth for a win, sinking for a loss); match and music fade over it within 3.5 s, the note rings into the result page, where the title's track comes in. The way of the star (`core/Scale/Finale.cs`): fire, burst, hole, and the last breath; what falls into the hole makes no sound of its own. In space there is no surf, wind or town. Staged: `demo/sound_play.tscn -- --scene=match [--who=ferrox] [--r=12] [--lose]`, `--scene=star`.

### Late additions

`SoundMore.cs`, pack `more`. **The slow end of a fight** (`Camera/KnockOut.cs`): the fight lane lets everything sink in pitch; here the world grows dull and the music steps back 12 dB, air is drawn in, and the last blow falls (`Slows`, called by Main in every picture). **Between teeth:** a helicopter is a wreck of its own number (`Army.EatenFlyer`), a tank is food of the kind Tank. **Squid:** for 2.8 s after it struck its arms are round its prey (`Grips`). **Beach:** guests and boats of `Crowd` (core/Street/Beach.cs). **Headlines:** the press in chapter 9, the wire in chapter 10. **Islands** that are eaten go under. Staged: `--scene=ko --who=gormaul`, `chew`, `guests --r=0.4`. The way from the title through a match to the result page: `$GODOT --headless --path godot -- --titlerec=/tmp/r.wav --titlefor=6 --length=12 --soundfor=62`. Chapter 9 -17.3 LUFS (loudest 3 s -13.3), chapter 10 -18.5 (-14.5), 150 s each.

### Music for hours

Until now each feeling had one loop: 74 s (small), 63 s (big), 80 s (Survival), 64 s (space); in a quarter of an hour the same tune came round about twelve times. Now `music.py pieces` writes 27 pieces into the pack `pieces` (about 27 MB): seven for a small hero, eight for a big one, seven for Survival, five for space. The first of each is the old track. All of one feeling share key and tempo, so the layers hunted, fight and giant and the calls of victory fit under every one. Behind each piece lies a rest of 42 to 96 s, in which only the world is heard (and the layers, when there is a fight).

| Feeling | Pieces | One round |
|---|---|---|
| small | 7 | 15 min 5 s |
| big | 8 | 16 min 21 s |
| Survival | 7 | 15 min 33 s |
| space | 5 | 15 min 28 s |

(Only with the option "New music".) `SoundScore.cs` plays them as a list that is sample-exact with the layers, holds it when the feeling changes and goes on there, and begins the next match with the next piece. `--soundlog` prints `PIECE` with every change.

### The owner's choice comes first

The owner chose the music and the effects of the web version by hand. So `SoundBank` reads `owner.pak` before all other packs, and `music_old.pak` as the music (`core/Sound/Packs.cs`).

- Voices, steps, signals, loops: only the owner's recording where there is one. Eating, bones, grabbing, falling houses, screams, the car alarm: the owner's three times out of four, a CC0 recording of the same thing the fourth time (`Cue.Beside`).
- A monster keeps one voice: it hunts with the takes of its roar and dies with those of its pain, slowed to 0.72; GORMAUL dies with `ape_death`.
- Levels are as before: they belong to the event (`levels.json`), not to the recording.
- `SoundOwner.cs`: moments the port had no sound for (the crack before the ray, wind-up of the atomic blast, hum of the machine, SPOTTED / LOST YOU, heart and panting in Survival, titles, cuts and goals of the story, fighting opens, the first atomic breath).
- The option "New music" (Settings, Sound) reads `music.pak` and `pieces.pak` instead; without it neither is read. On the title it changes at once, in a match with the next match. `--music=new` for one start.

### What matters is heard first

`--soundmask` (with `--soundlog`) prints for every blow, cry, ray's start, SPOTTED and LOST YOU that is near (louder than -27 LUFS at the ear) by how many LU it stands over the sum of all else at that moment: single sounds, beds, music. It counts loudness only, not pitch, so it is stricter than an ear for sounds of different pitch.

Before: cries -7.2 (median, Duel R 6), -6.7 and -8.7 (Duel R 14), blows -6.5, tearing -10.0; behind helicopters, steps, rubble and explosions. `SoundFocus.cs`: when one of them begins near by, all that only fills the scene steps back 9 dB in 40 ms and returns in half a second (after SPOTTED in 1.6 + 0.5 s), the music 3 dB. After: cries -0.3, -1.0 and -3.2, blows +1.7, tearing -4.4, SPOTTED +4 to +7. What still covers a cry is another thing that matters (a fall under a roar).

### Feet

`python3 -I tools/port/sound/feet.py` lets the four monsters walk (`--scene=walk`) and measures. Web: worked out from js/monster.js (speed law, `a.stride`), walking at full speed.

| R | steps a second here | web version | level at the ear before / now |
|---|---|---|---|
| 0.3 | 3.12 | 1.77 | -32 |
| 3 | 1.05 to 1.13 | 0.68 | -26 |
| 30 | 0.68 | 0.90 | -20.5 |
| 300 | 1.22 to 1.25 | 0.90 | -23.4 / -20.5 |

- All four monsters keep the same time; DEEPMAW, GORMAUL and SKRITCH have the owner's `stomp`, FERROX its metal step, as in the web version.
- **At R 300 the steps come nearly twice as fast as at R 30.** The time belongs to the body (`Monster.StrideLength`, `Growth.Speed` above R 120), not to the sound: not changed here.
- The octave under a giant's step lay at half its energy below 19 Hz, which no loudspeaker gives. It is now a fourth lower instead of an octave (`Cue.Deepest`; half of the energy at R 300 now below 25 Hz instead of 19); and the largest size is louder (levels.js).

### Size, echo, and what the street is made of (round 33)

Pack `street` (`street.py`, CC0 recordings and synthesis; sources in PORT_SOUND.md), `SoundStreet.cs`:

- **Things of the street** by what they are made of (wood, iron, pole, glass, cloth, pot, wheels); poles, kiosks and shelters are heard a second time when they hit the ground; a torn-off hydrant runs for 45 s. Bushes, cars run flat, cars that burst in the ray and burn for some 20 s.
- **Meals:** lips close on the prey at each push, then the throat. **Bodies:** breath, weight shifted while standing, FERROX's pump and stamping, getting up, water that runs off after the sea. **Houses:** storeys that sink, slabs that strike.
- **Size:** docs/SOUND_SIZES.md has the table. Longest take and echo grow up to a mile (echo after 0.39 s at 3 ft, 1.02 s at a mile). A blow far away comes later the larger the world is: 5 to 6 arms away 0.07 / 0.18 / 0.22 / 0.25 s at 3 ft / 60 ft / 750 ft / 1 mile (before: 0.07 to 0.08 at every size), and its echo carries further than the blow: a hit there lasts 0.21 / 2.11 / 3.70 / 4.16 s (before 0.21 / 0.36 / 0.51 / 0.51).
- **32 places** instead of 48. Score = weight of the sound x loudness here x (size of who makes it / size of the hero)^0.22. What would reach the ear below -47 LUFS takes no place once half are taken. `--soundlog` prints `CUT` for every sound louder than -32 LUFS that was thrown out in its first 40 %: 2 to 23 a minute in a fight in town.
- The victim cries 0.08 to 0.19 s after the bite or blow, not in the same instant.

Fight in town with falling houses (`--scene=town`, 60 s, before 4 runs, after 6; fights differ from run to run). "Buried": more than 3 LU under everything else at that moment.

| | before | after |
|---|---|---|
| whole | -15.4 to -15.7 LUFS | -15.4 to -16.2 |
| highest peak of the output | -1.2 to -1.5 dBFS | -1.1 to -1.5 |
| sounds at once | 36 | 30 to 31 |
| own steps buried | 37 % of 132 | 30 % of 207 |
| bite in the air, on things | 55 % of 20 | 21 % of 14 |
| bite into the rival (`chomp`) | 26 % of 66 | 34 % of 93 |
| hit | 31 % of 26 | 23 % of 35 |
| tearing | 65 % of 26 | 36 % of 44 |

**Own steps, counted anew (26 December).** The table above flatters the steps: the ruler credited everything else with 9 dB of stepping back, whether it did or not, and left out the ground and the crack that belong to the footfall. One picture after the foot lands, with what has really stepped back: 86 % of 98 buried before, 30 % of 99 now (R 12, 20, 32, 60, `tools/port/sound/buried.py`; the same R gives the same fight). For a quarter of a second rubble, engines and sirens give way 6 dB to the hero's foot, and it lands 2.6 dB heavier in the thick of a fight. What still lies over it are bites, hits and the rival's cries, as it should be. A bite in turn comes before the step: ground, crack and foot give way 7 dB to it. With that: bite into the rival buried 19 % of 70 (21 % before all this), own steps 38 % of 98.

The bite into the rival did not get better: hit, ray and cry of the same blow lie over it, and 1 LU more on it changed nothing.

### Near and far, ground and flesh, inside and outside

Pack `around` (`around.py`), `SoundAround.cs`. The owner's sounds stay the first layer of everything; these lie round them.

- **A house that falls** (more than 40 rooms): beside the crash its own timber and walls. Near by: the air it pushes, dust, and stones that patter down round the ear for some 3 s. From some 2 to 5 arms on instead a long low roll. At 60 ft, 1 / 3 / 6 / 10 arms away: -15.5 / -21.9 / -30.7 / -36.8 LUFS. At most one such stack in 2.2 s; without that limit they buried the steps (44 % instead of 33 %).
- **Steps:** the ground gives back more or less of the weight: sand 0.68, shallow water 0.85, grass 0.9, rubble 1, street 1.12. From R 2.2 on the pavement breaks, from R 4 on windows near by tremble.
- **Blows** meet plates (FERROX) or hide and flesh, harder when the one who strikes is larger.
- **Bites:** cry, hit and ray of the same blow give way 5 dB for a quarter of a second. Bite into the rival buried 23 % of 81, before that change 49 % of 70 (in the last round 34 %).
- **The beach** is heard from where it lies, near (within some 70 m) and far (420 m); the town from its side by one who stands outside.
- **Swallowed:** for two seconds the hero hears heart and gurgling, and the world through the walls (highs 20 dB lower); then the picture is outside, and so is the ear. **Under water** shells and falling houses have sounds of their own.
- All modes, 40 s each: nothing over -1.5 dBFS; chapters -20.1 to -23.6 LUFS, duel -17.1, Free Play -15.9 to -23.4, survival -25.8, space -22.1.

### People who talk online: voice in the world and walkie-talkie

Who hears whom, and by which way, is the host's word (docs/VOICE.md, online lane). How it sounds: `core/Sound/Speaking.cs` (no engine: both sounds, all noises worked out, no recordings) and `game/Audio/SoundSpeech.cs`.
The line calls `sound.Speech`: `Hear(who, pcm, count, hz)`, `Place(who, mouth, reach, radio, muffled)` each picture, `Beside(who)`, `Ends(who)`, `Leaves(who)`; `Is(who)` tells the screen who speaks and by which way.

- **Every voice comes out equally loud**, a whisper into a bad microphone too (30 dB apart before, under 1 dB after).
- **In the world:** from its direction; -6 dB at a quarter of its reach, -10 at half, -13 at three quarters, nothing at the end. Behind a house -4 dB and dull (1500 Hz), under water with the ear 800 Hz, through the surface 650 Hz, out of a belly 600 Hz.
- **Radio:** a ring of 0.42 s, only when it was silent for 12 s before; click and rush of the key at start and end; about 300 to 3400 Hz, squeezed and a little distorted; hiss, crackle and short fades grow with the distance and are at their worst 25 times as far away as the voice carries. The time the ring takes is made up for in the pauses.
- **The rest steps back** while somebody is heard: world 6 dB and music 8 dB when it is calm, up to 14 and 13 in a loud battle (`SoundMix.Din`), roars 4 more. On top a hole in the world where speech lies (up to 11 dB from 500 to 4000 Hz, the bass stays) and up to 4 dB more of the consonants. Down in 0.1 s; it waits 0.7 s after a sentence and takes 2.5 s to come back, so that nothing pumps.
- Buses: Speech and Radio, both into Voices (the player's volume for voices). One voice costs about 0.1 ms a picture, no garbage; 16 speakers at most.

Measured with four free spoken lines (CC0, `tools/snd_src/free/say_*`, not in the game), by comparing band envelopes with the original (1 = untouched; a short version of STOI of our own, `tools/port/sound/speech.py`): voice in the world 0.99; radio 0.91 just out of reach, 0.88 at four times, 0.77 at 18 times the reach.
In a real match, all other sound with it (`tools/port/sound/talk.sh`, then `heard.py`; a recording without voices scores 0.27 to 0.32 there): in town 0.76 to 0.84, beside a rival of the own size 0.80 to 0.84, beside two giants of R 60 in battle 0.72 to 0.78 (0.53 to 0.71 before the hole). The first numbers written here, 0.17 to 0.69, came from a ruler that did not follow the voice when it makes up for lost time. Sample: docs/art/port/sound_43_voice_and_radio.ogg.

### Players who are monsters: their voices

`sound.Speech.Beast(who, species, R)`, null for a person; `SoundSpeech.Plain` turns it off for this listener; the speaker never hears it. Worked out live in `core/Sound/BeastVoice.cs`, no recordings.
- **Size:** pitch and formants together, smooth: DEEPMAW 1.17 times the natural pitch at R 0.2, 0.90 at 1, 0.58 at 20, 0.51 at 100. The larger, the more weight under 200 Hz. From about R 5 the town answers, dull and late (0.3 s to 1 s, later the larger and farther).
- **Species:** FERROX is a vocoder of 13 bands on a buzz, then a pipe of steel; DEEPMAW a mouth full of water that opens and closes; GORMAUL cords that beat unevenly and a chest; SKRITCH no chest, much scratch.
- **Words:** a band of the plain voice (900 to 3900 Hz) stays in, more of it the larger the monster. Likeness to the original as above (`speech.py`): FERROX R 4 0.69, SKRITCH R 0.4 0.65, DEEPMAW R 1 / 20 / 100 0.83 / 0.65 / 0.65, GORMAUL R 20 0.64. In a match the words come before the character (`Din`): near 0.60 to 0.65 for a giant GORMAUL in town, 0.64 to 0.65 for DEEPMAW and 0.66 to 0.72 for FERROX beside a battle of giants (0.45 to 0.58 before; without a voice 0.3).
- 10 to 12 ms late, 0.65 ms a picture for one voice at most. Sample: docs/art/port/sound_45_monster_voices.ogg with its order in the .txt (`tools/port/sound/beasts.sh`).

### One on foot, and the monster that hunts

Whoever is a person gets no dot, no arrow and no distance: the ear has to tell. `core/Sound/Afoot.cs` counts in metres. Here (under 30 m): everything. Next street (30 to 150 m): the body of the step, and the windows beside one rattle on its side. Far: a dull thud, late, and the streets answer. Roars and falling houses follow the same law. It comes at the moment at which the ground shakes (the pc lane's core/Play/Quake.cs uses the same delay). Left and right are parted by up to 16 dB on foot (5 before).
Measured (`tools/port/sound/tread.py`):

    R   2 at   20 m:  -26.7 dBFS,   126 Hz, after 0.03 s, its side +16.0 dB, after 0.45 s still -10.9 dB
    R   2 at   60 m:  -40.4 dBFS,    76 Hz, after 0.12 s, its side +16.0 dB, after 0.45 s still  -8.2 dB
    R   2 at  200 m:  -46.5 dBFS,   100 Hz, after 0.61 s, its side  +6.1 dB, after 0.45 s still  -0.7 dB
    R   2 at  600 m:  -56.0 dBFS,   114 Hz, after 0.96 s, its side  +4.6 dB, after 0.45 s still  -0.0 dB
    R   6 at   20 m:  -19.5 dBFS,   157 Hz, after 0.07 s, its side +16.0 dB, after 0.45 s still  -7.6 dB
    R   6 at   60 m:  -30.0 dBFS,   323 Hz, after 0.04 s, its side +15.9 dB, after 0.45 s still  -8.4 dB
    R   6 at  200 m:  -36.8 dBFS,    93 Hz, after 0.42 s, its side +13.1 dB, after 0.45 s still  -0.2 dB
    R   6 at  600 m:  -47.7 dBFS,   117 Hz, after 0.53 s, its side  +5.3 dB, after 0.45 s still  -0.2 dB
    R  14 at   20 m:  -18.4 dBFS,   141 Hz, after 0.00 s, its side +15.9 dB, after 0.45 s still  -8.1 dB
    R  14 at   60 m:  -24.8 dBFS,   178 Hz, after 0.00 s, its side +16.0 dB, after 0.45 s still  -9.4 dB
    R  14 at  200 m:  -30.7 dBFS,    86 Hz, after 0.02 s, its side +15.9 dB, after 0.45 s still  -4.7 dB
    R  14 at  600 m:  -38.1 dBFS,    95 Hz, after 0.91 s, its side  +5.5 dB, after 0.45 s still  -0.1 dB

**Hunted** (Survival with a player as the monster), `game/Audio/SoundHunted.cs`, each picture: `sound.Hunted(seen, metres, alive)` for a person, `sound.Hunts(glow, metres)` for the monster's player. While nobody is seen the score steps back 14 dB and the steps lead. Seen: strings jump in; a drone, short bows and a trembling cluster come one after the other as the fear grows with the time in sight alone (`Fear`), the heart with them; about eight seconds after the sight is lost it is gone; the full sting comes the first time and after 20 s of peace or more, sooner only a soft swell, after a blink nothing. **The music never tells how near it is:** it does not use the distance, the score hears no danger, the old heart of `Lives` is silent. Checked: two hunts that differ only in distance (`--scene=tread --hunt --away=1` and `4`) have the same music, line for line, 98 half seconds. In a real round of three programs one who is not seen hears no strings and no heart, 8 m from the monster too, and what it smashes does not heat the score (`Mood.Cold`). The monster's player gets low brass, a slow drum, and a short call when somebody comes into view. All of it made by us (pack hunted, 0.4 MB).
Samples: docs/art/port/sound_46_hunted.ogg, sound_47_steps_far_near.ogg, each with its .txt.

### Towers that go over, and things that act on each other

`game/Audio/SoundTowers.cs`, pack acts (`tools/port/sound/acts.py`: CC0 masters and sounds of our own, 1 MB).
**A tower** (`Fall.Tower`): the frame groans while it leans, less the faster it goes; panes burst along it; a roar grows with its speed and travels with its upper half; the street is struck near the foot and a moment later at the tip; for some ten seconds things still give way. The general roar of breaking steps back 7 dB meanwhile, and everything steps back for the blow. Tower of 148 m (`--scene=tower`): from 90 m the way down is about -18 LUFS, the blow -15; from 300 m to one of R 2 the blow is -22, some 5 LU over the town. Somebody who speaks beside the hero during all of it scores 0.76 to 0.80 (`heard3.py`; 0.35 without a voice).
**Made things** (`Maker.Meetings`, `Ties`): iron flies to a magnet and clanks by the size of the lighter one, the cars of the town clank one after the other, the magnet hums; a cage lands on its bars, and whoever is inside rattles it until it lets go; a line that is pulled tight creaks and twangs (rope) or rings (chain: when the line is of metal; the Maker so far ties everything with rope); it snaps; a parachute opens with a clap and flutters; balloons pop, fire is quenched, glue, slipping, current. `--scene=acts [--say="giant magnet+steel barrel|..."]` plays them by the Maker's own rules.
Samples: docs/art/port/sound_49_tower_falls.ogg, sound_50_things_and_things.ogg, with .txt.

### Any thing at all: by its stuff and size

Pack `stuffs` (`stuff.py`), `core/Sound/Stuffed.cs`, `game/Audio/SoundStuff.cs`. No name of a thing is asked, only what it is made of and how many metres it is: glass, wood, metal, stone, soft, water, paper, plastic; each as a cup, a chair and a car (0.15, 0.9, 5 m), bent between them by speed. Gold is deeper than silver, china higher than clay. A stuff that nobody knows yet is sorted by its hardness, weight, metal and fire.

- `OfStuff(stuff, Break | Fall | Hit | Made, place, metres, strength)`. `Rolls(...)` every picture while it rolls. `Moves(key, stuff, place, metres, velocity, spin, dt)` for anybody who moves bodies: finds landings, blows and rolling by itself.
- `Hear(fx)`: what the effects break and build (`Fx.Noised`); done in every match, chapter, Survival and online. **Made is now sent when the building begins, not when it is over:** the sound rises for 0.4 s and ends with the thing standing.
- Heard in Survival's maker mode (every thing one makes) and in the room where one types a word (`demo/make_room.tscn`). In the other modes nothing calls `fx.Break` or `fx.Build` yet.
- A giant hears a cup some 17 dB fainter than a person does.

Measured four metres in front of a person, small / middle / big (`stuffs.py`; to listen: `--scene=stuff [--only=wood] [--calls] [--fx]`):

| stuff, deed | LUFS | peak dBFS | length s | half below Hz | does not follow |
|---|---|---|---|---|---|
| glass, break | -32.5 / -25.5 / -19.4 | -15.6 / -13.7 / -5.6 | 0.58 / 1.11 / 2.08 | 2217 / 3166 / 876 | middle higher |
| glass, fall | -37.7 / -30.5 / -24.4 | -27.8 / -20.1 / -11.4 | 0.56 / 1.03 / 1.75 | 2730 / 1082 / 378 |  |
| glass, hit | -35.4 / -28.1 / -22.2 | -23.7 / -16.2 / -11.2 | 0.46 / 0.81 / 1.56 | 2517 / 1073 / 348 |  |
| glass, made | -38.3 / -31.0 / -25.0 | -27.9 / -19.3 / -12.9 | 0.64 / 0.77 / 1.06 | 2752 / 1022 / 376 |  |
| glass, roll | -47.7 / -38.9 / -33.9 | -36.5 / -26.2 / -22.1 | 2.35 / 2.77 / 2.77 | 1628 / 923 / 512 |  |
| wood, break | -33.6 / -26.6 / -20.9 | -12.6 / -6.8 / -3.8 | 0.33 / 1.84 / 2.01 | 771 / 446 / 257 |  |
| wood, fall | -39.3 / -31.9 / -25.8 | -21.1 / -13.6 / -8.0 | 0.31 / 0.58 / 0.94 | 727 / 265 / 70 |  |
| wood, hit | -38.1 / -30.0 / -23.8 | -20.0 / -9.4 / -7.0 | 0.13 / 0.29 / 0.51 | 809 / 265 / 77 |  |
| wood, made | -39.4 / -32.2 / -26.3 | -22.4 / -17.2 / -9.3 | 0.50 / 0.68 / 0.86 | 763 / 249 / 111 |  |
| wood, roll | -48.3 / -38.7 / -34.4 | -33.2 / -21.7 / -20.3 | 2.49 / 2.39 / 2.77 | 424 / 231 / 131 |  |
| steel, break | -32.7 / -25.4 / -20.2 | -8.0 / -2.9 / -1.5 | 0.47 / 0.97 / 2.22 | 5412 / 1378 / 498 |  |
| steel, fall | -37.9 / -30.6 / -24.3 | -19.1 / -14.9 / -10.5 | 0.69 / 1.53 / 2.12 | 4232 / 1115 / 289 |  |
| steel, hit | -35.6 / -28.4 / -22.4 | -15.4 / -10.9 / -8.5 | 0.81 / 1.14 / 2.06 | 4571 / 1123 / 311 |  |
| steel, made | -38.2 / -31.4 / -25.1 | -26.5 / -16.6 / -12.8 | 0.89 / 0.76 / 1.11 | 3521 / 1127 / 295 |  |
| steel, roll | -46.9 / -38.8 / -33.1 | -34.4 / -27.5 / -19.1 | 2.49 / 2.78 / 2.78 | 2270 / 684 / 334 |  |
| stone, break | -32.3 / -25.3 / -19.4 | -13.9 / -8.9 / -4.9 | 0.34 / 0.90 / 1.92 | 1089 / 726 / 386 |  |
| stone, fall | -37.4 / -30.1 / -24.3 | -16.7 / -13.5 / -8.4 | 0.29 / 0.62 / 1.07 | 131 / 81 / 53 |  |
| stone, hit | -36.0 / -27.9 / -22.2 | -16.4 / -10.3 / -7.0 | 0.16 / 0.60 / 1.13 | 145 / 80 / 46 |  |
| stone, made | -37.9 / -30.6 / -24.7 | -22.0 / -14.5 / -8.4 | 0.55 / 0.80 / 1.02 | 168 / 80 / 54 |  |
| stone, roll | -46.4 / -38.1 / -32.6 | -28.6 / -23.0 / -16.8 | 2.51 / 2.51 / 2.77 | 237 / 96 / 108 | big higher |
| cloth, break | -39.3 / -31.6 / -25.1 | -19.5 / -12.4 / -4.8 | 0.23 / 0.41 / 0.73 | 408 / 175 / 179 |  |
| cloth, fall | -44.5 / -37.2 / -30.6 | -23.4 / -18.0 / -8.6 | 0.26 / 0.28 / 0.39 | 438 / 249 / 112 |  |
| cloth, hit | -42.4 / -34.7 / -28.6 | -21.1 / -14.6 / -10.6 | 0.12 / 0.22 / 0.36 | 501 / 209 / 105 |  |
| cloth, made | -44.2 / -37.4 / -31.3 | -28.1 / -22.3 / -15.5 | 0.52 / 0.63 / 0.74 | 410 / 230 / 121 |  |
| cloth, roll | -52.8 / -44.6 / -40.5 | -32.2 / -27.4 / -25.0 | 2.46 / 2.45 / 2.78 | 148 / 82 / 63 |  |
| water, break | -35.7 / -28.2 / -22.5 | -22.0 / -16.0 / -11.2 | 0.42 / 0.93 / 2.07 | 2737 / 1611 / 1132 |  |
| water, fall | -41.2 / -33.6 / -27.6 | -22.1 / -14.9 / -9.5 | 0.54 / 0.93 / 1.55 | 9774 / 2562 / 1806 |  |
| water, hit | -38.9 / -31.7 / -25.6 | -22.3 / -19.3 / -12.5 | 0.54 / 0.93 / 1.52 | 2787 / 2984 / 1693 |  |
| water, made | -42.0 / -34.4 / -28.4 | -18.9 / -19.7 / -14.2 | 0.59 / 0.80 / 1.09 | 8543 / 2155 / 1084 |  |
| paper, break | -41.9 / -34.6 / -28.6 | -22.5 / -13.1 / -8.2 | 0.59 / 0.96 / 2.18 | 4357 / 3216 / 2192 |  |
| paper, fall | -47.3 / -40.0 / -33.9 | -26.9 / -21.7 / -18.6 | 0.26 / 0.25 / 0.28 | 3346 / 2582 / 2065 |  |
| paper, hit | -45.2 / -38.3 / -32.0 | -28.4 / -19.7 / -14.4 | 0.12 / 0.18 / 0.28 | 3484 / 2669 / 2207 |  |
| paper, made | -47.5 / -40.6 / -34.6 | -32.3 / -24.7 / -19.8 | 0.53 / 0.57 / 0.67 | 2300 / 2315 / 2236 |  |
| paper, roll | -56.2 / -47.5 / -42.2 | -40.8 / -33.1 / -29.5 | 2.41 / 2.77 / 2.77 | 1784 / 1265 / 804 |  |
| plastic, break | -38.7 / -30.3 / -24.1 | -16.0 / -10.3 / -2.9 | 0.25 / 0.54 / 1.13 | 5782 / 5033 / 2872 |  |
| plastic, fall | -42.5 / -35.3 / -28.8 | -22.7 / -17.6 / -12.6 | 0.31 / 0.51 / 0.88 | 1063 / 409 / 135 |  |
| plastic, hit | -42.2 / -33.7 / -26.9 | -22.4 / -14.1 / -9.3 | 0.08 / 0.16 / 0.27 | 984 / 390 / 157 |  |
| plastic, made | -42.2 / -35.3 / -29.0 | -23.6 / -17.7 / -13.7 | 0.50 / 0.53 / 0.66 | 1021 / 419 / 173 |  |
| plastic, roll | -50.8 / -42.3 / -37.3 | -34.5 / -26.7 / -24.6 | 2.54 / 2.45 / 2.78 | 964 / 466 / 401 |  |

Two of 39 do not follow the size: middle-sized breaking glass lay higher than small in this run (two recordings by turns), and big rolling stone 12 Hz above middle.

### Animals made from words

Pack `calls`, `Calls` in Stuffed.cs. 44 of the 49 animals on the cards have a voice. It calls when it is made and every 11 to 29 s; larger than in nature it calls deeper. Only what is made of flesh: a golden lion is silent.

- **Themselves:** horse, cow, pig, sheep, goat, donkey, camel, dog, cat, lion, wolf, bear, fox, deer, fawn, elephant, chimpanzee, peacock, mouse, rabbit (it thumps), duck, goose, swan, hen, rooster, raven, pigeon, gull, eagle, parrot, owl, frog, whale, dolphin.
- **Relatives:** tiger and leopard the lion, polar bear the grizzly, boar the pig, unicorn and pegasus the horse, dromedary the camel, crocodile an alligator, monkey howler monkeys, zebra short barks made from the horse, panda a goat (pandas bleat), penguin the donkey, higher (the jackass penguin has its name from that).
- **Made here:** the gorilla beats its chest, the snake hisses (noise and nothing else), the dinosaur growls through a paper tube.
- **Silent, as they are in nature:** giraffe, shark, octopus, crab, spider.
- **Sources:** CC0 clips of FSD50K; National Park Service and NOAA (public domain); the film sound library of the University of Southern California on the Internet Archive (CC0 by the licence link of each page: https://archive.org/details/SSE_Library_ANIMALS and its sisters); one CC0 clip of Wikimedia Commons (elephant). That library is made of old film recordings; that nobody else has a claim on them is what the page says, not something that was checked.

### Sounds of deeds

"A singing chair", "a snoring cat", "a dog that waltzes" (docs/VERBS.md). `core/Sound/Rhythm.cs` strings some thirty single sounds together (pack `deeds`, `deeds.py`: one sung note, one ha, one syllable, one tick; voices are synthesis, nobody spoke them). No recording belongs to a word. All 785 words of Verbs.txt were run on a chair and a dog: every one that makes a sound is heard within ten seconds.

| Deed | What is heard | From the thing |
|---|---|---|
| sing, hum, whistle | lines of eight notes, five-tone scale, own tune for each seed; an animal sings with its call | pitch by size, slower when larger |
| play music | the same with a bass, struck glass, metal, wood, stone or a string | the hardest stuff in it |
| laugh, cry, talk | seven falling ha; sobs; nonsense syllables with a rise and fall | pitch and pace by size |
| call, bark, moo | the voice of the animal, or of the one the word names; otherwise a shout | size |
| ring, tick, honk | bell; half a swing of a pendulum half as long as the clock; horn | size |
| sleep, or made asleep | snore in, blow out | size |
| fly, flap | wings, 0.6 to 14 beats a second; only what has wings | size |
| steps | a light knock of what its foot is made of, one on each beat of the body | stuff, size, Beat, Step |
| dance | a quiet drum on the beats of the body, by the score the dancer reads (Moves.Phrase): silent while it holds still, strong after that and where a leap lands; every second beat above 3.1 a second; waltz in three | Beat and score, step, hop |
| eat, clean, build | chewing, brushing, hammering | size, stuff |

For whoever moves things: `sound.Performs(key, no, thing, deed, place, dt, word, name)` in every picture in which it does it. `Behaves(key, thing, place, dt, age, name)` does it for all deeds that go on always; Survival's maker mode and the word room use that, so a deed that waits (when I come near, at night, when touched) is silent there until the modes lane calls Performs. `word` is needed for "moo", "clap", "creak": Deed.Word carries it, the word of Verbs.txt it came from; Behaves hands it over.
Listen: `--scene=stuff --deeds [--say="a singing whale|..."]`, sample `sound_41_deeds.ogg`.

### Off the Earth

`SoundSpace.cs`, pack `space`. On the Earth it gets duller the higher the ears are; when the Earth lets go (`Skies.Out`) a push, the last air that roars past for nine seconds, and then none: no surf, no wind, everything outside 17 dB fainter and dull, one's own mouth and breath through the bones, and every 22 to 48 s a radio (hiss and tones, no voice), never while somebody speaks. What is swallowed sounds by its kind (rock, planet, gas giant, star, cloud, galaxy, hole). After the Sun, and before the star bursts, there is no sound at all for a moment. Staged: `--scene=leave`; a boat that flees: `--scene=flight --r=0.9`.

