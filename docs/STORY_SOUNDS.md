# DEEPMAW story mode: sounds

What story mode needs to hear, which recorded file in `snd/` already fits, how each sound is made today, and the code change that would switch it to a recording.

**How this was checked.** By reading the code at commit `3f780f7` (line numbers below are from that commit) and probing the files with `ffprobe`. No game code was changed and nothing was run in a browser. Files were matched by name, length and how the code already uses them. Nobody listened to them for this document, so "best existing file" is a best guess until someone hears it in the game.

## 1. How recorded sound works today

Every recording is an `.mp3` in `snd/`, fetched and decoded into memory by name. The loaders build the path as `../snd/<name>.mp3`, so a new file must be an `.mp3` and its file name is its sound name.

### Loaders (where a new file name has to be added)

| Loader | Where | When it loads | Stored in |
|---|---|---|---|
| Core list | `GameAudio.loadSamples()`, `js/audio.js:129` | Once, when audio starts. Every mode. | `audio.smp[name]` |
| `COMMON` | `js/sndbank.js:5`, loaded by `BANK.prep(g)` | Start of every match (`Game.begin()`, `js/game.js:319`) | `audio.smp[name]` |
| `SURV` | `js/sndbank.js:6`, loaded by `prep(g)` | Only when `cfg.mode === 'survival'` | `audio.smp[name]` |
| `SPECIES[palKey]` | `js/sndbank.js:7`, loaded by `prep(g)` | For each monster in `g.monsters` at match start | `audio.smp[name]` |
| `BANK.want(n)` | `js/sndbank.js:12` | On demand, one file. Used by `prep`. | `audio.smp[name]` |
| Tracks | `GameAudio.loadTrack(n)`, `js/audio.js:190` | On demand (score, menu music, stingers) | `audio.trk[name]` |

Story chapters run as `cfg.mode: 'solo'` with `cfg.story` set to the chapter id (`storyCfg`, `js/story.js:52`). **There is no story list yet**, so a story chapter gets the core list, `COMMON` and the species files of its monsters, and nothing else.

A file that has not arrived (or does not exist) is a silent no-op: `want()` swallows the failed fetch, and every player below returns `null` when the buffer is missing. That makes it safe to merge file names before the recordings exist. The one exception is tracks: see change C13.

### Players

| Function | File | What it does |
|---|---|---|
| `play(name, x, z, vol, R, src)` | `js/audio.js:297` | The front door. Asks `bankPlay` first, then the recorded stomp and growl, then the crowd cues (`cue`), then the synth table `K`. An unknown name is silent. |
| `bankPlay(name, x, z, vol, R, src)` | `js/sndbank.js:40` | A `switch` on the cue name. Returning `true` means "handled, skip the synth". This is where a named cue is pointed at a recording. |
| `sample(name, x, z, vol, rate, off, dur, ref)` | `js/audio.js:134` | One-shot at a place in the world, quieter with distance. `off` and `dur` play a slice. `x = null` plays it un-placed. |
| `flat(n, vol, rate, off, dur)` | `js/sndbank.js:24` | One-shot with no place, straight to the master (stings, UI, the survivor's body). |
| `bigSmp(name, x, z, vol, off, fade, rate)` | `js/audio.js:149` | One-shot on its own loud bus (charge, beam, blasts). |
| `loopTo(n, v, tc, flat)` | `js/sndbank.js:32` | A looped file whose level follows `v`. Call it every frame. `v = 0` fades it out; it is never destroyed. |
| `cue('siren' \| 'scream' \| ...)` | `js/audio.js:491` | Crowd and traffic cues. `siren` and `scream` use recordings when loaded. |
| `svSting(kind, d)` | `js/sndbank.js:108` | The SPOTTED and LOST YOU stings, loud, with the score pulled down under them. |
| `stinger(n)` | `js/audio.js:215` | A one-off piece of music from `snd/<n>.mp3`. Loads it itself through `loadTrack`. |
| `menuMusic(on)` | `js/sndbank.js:121` | Loops `mus_menu.mp3`. |

Cut-scenes reach all of this without new code: `{ do: 'sfx', name: '<cue>' }` calls `audio.play` (`js/cine.js:272`) and `{ do: 'stinger', name: '<track>' }` calls `audio.stinger` (`js/cine.js:273`).

`police.js` does not use named cues for its own sounds. `shotSfx`, `radioSfx` and `doorSfx` build the sound directly from `audio.out`, `audio.noise` and `audio.tone`.

## 2. Inventory of `snd/`

69 files, 35.9 MB. All are loaded by some list; none is orphaned.

| File | Length | Size | Format | Loaded by | Played by |
|---|---|---|---|---|---|
| `airraid.mp3` | 77.26 s | 1509 KB | 24 kHz stereo | core | `airraid()` loop at the city tower |
| `ambulance.mp3` | 17.54 s | 343 KB | 24 kHz stereo | core | `cue("siren")`, 40 % of sirens, an 8 s slice |
| `ape_death.mp3` | 2.04 s | 64 KB | 44.1 kHz mono | `SPECIES.gormaul` | `apedeath` |
| `ape_growl_l.mp3` | 8.83 s | 276 KB | 48 kHz stereo | `SPECIES.gormaul` | idle growl, large |
| `ape_growl_m.mp3` | 1.54 s | 48 KB | 44.1 kHz stereo | `SPECIES.gormaul` | idle growl, medium |
| `ape_growl_s.mp3` | 17.04 s | 333 KB | 24 kHz stereo | `SPECIES.gormaul` | idle growl, small |
| `ape_roar_l1.mp3` | 5.33 s | 166 KB | 48 kHz mono | `SPECIES.gormaul` | `roar` (large) |
| `ape_roar_l2.mp3` | 5.33 s | 166 KB | 48 kHz mono | `SPECIES.gormaul` | `roar` (large) |
| `ape_roar_m1.mp3` | 5.59 s | 109 KB | 24 kHz stereo | `SPECIES.gormaul` | `roar` |
| `ape_roar_m2.mp3` | 8.04 s | 251 KB | 48 kHz stereo | `SPECIES.gormaul` | `roar` |
| `atomic.mp3` | 6.45 s | 202 KB | 44.1 kHz stereo | core | `beamSnd()` heat ray |
| `boat_big.mp3` | 4.22 s | 82 KB | 24 kHz stereo | `COMMON` | `boatHorn` (R > 1) |
| `boat_small.mp3` | 1.28 s | 40 KB | 44.1 kHz stereo | `COMMON` | `boatHorn` |
| `bone1.mp3` | 0.58 s | 18 KB | 48 kHz stereo | `COMMON` | `bones` |
| `bone2.mp3` | 0.43 s | 14 KB | 48 kHz stereo | `COMMON` | `bones` |
| `bone3.mp3` | 0.82 s | 26 KB | 48 kHz stereo | `COMMON` | `bones` |
| `bot_charge.mp3` | 4.73 s | 92 KB | 24 kHz stereo | `SPECIES.ferrox` | `chargeLayers()` |
| `bot_hurt.mp3` | 1.54 s | 48 KB | 44.1 kHz stereo | `SPECIES.ferrox` | `hurt` |
| `bot_idle.mp3` | 38.11 s | 744 KB | 24 kHz stereo | `SPECIES.ferrox` | `bankAmbient()` hum loop, hero only |
| `bot_ready.mp3` | 1.20 s | 23 KB | 24 kHz stereo | `SPECIES.ferrox` | `botready` (menu) |
| `bot_step_l.mp3` | 2.26 s | 70 KB | 48 kHz stereo | `SPECIES.ferrox` | `step` (large) |
| `bot_step_m.mp3` | 1.20 s | 38 KB | 48 kHz stereo | `SPECIES.ferrox` | `step` |
| `car_alarm.mp3` | 10.56 s | 330 KB | 48 kHz mono | `COMMON` | `carAlarm` |
| `cine_impact.mp3` | 1.51 s | 47 KB | 48 kHz stereo | `COMMON` | `cine_impact` |
| `cine_whoosh.mp3` | 2.12 s | 66 KB | 44.1 kHz stereo | `COMMON` | `cine_whoosh` |
| `crowd_panic.mp3` | 22.07 s | 690 KB | 44.1 kHz stereo | `COMMON` | `bankAmbient()` crowd loop |
| `crumble.mp3` | 7.11 s | 222 KB | 44.1 kHz stereo | `COMMON` | `collapse`, `crumble` |
| `dm_growl_l.mp3` | 8.59 s | 269 KB | 44.1 kHz stereo | `SPECIES.deepmaw` | idle growl when big |
| `end_defeat.mp3` | 10.03 s | 313 KB | 44.1 kHz stereo | `COMMON` | `lose` |
| `grab.mp3` | 2.04 s | 64 KB | 48 kHz stereo | `COMMON` | `grab` |
| `grab_growl.mp3` | 5.59 s | 109 KB | 24 kHz stereo | `COMMON` | `grab` (not FERROX) |
| `grow.mp3` | 3.19 s | 100 KB | 44.1 kHz stereo | `COMMON` | `tier` |
| `growl.mp3` | 7.51 s | 147 KB | 24 kHz stereo | core | `play("roar")`, `play("hurt")`, idle growl |
| `growl2.mp3` | 77.11 s | 2410 KB | 48 kHz stereo | core | idle growl (6 s slices) |
| `gulp.mp3` | 0.63 s | 20 KB | 44.1 kHz mono | `COMMON` | `gulp` |
| `heartbeat.mp3` | 0.79 s | 15 KB | 24 kHz stereo | `SURV` | `survTick()` loop |
| `laser_init.mp3` | 3.02 s | 94 KB | 48 kHz stereo | `COMMON` | `laserInit()` |
| `level_up.mp3` | 3.03 s | 95 KB | 44.1 kHz stereo | `COMMON` | `levelup` |
| `lost_you.mp3` | 5.88 s | 184 KB | 44.1 kHz stereo | `SURV` | `svSting("lost")` |
| `mus_big.mp3` | 69.14 s | 2161 KB | 48 kHz stereo | track | score, big hero |
| `mus_breath.mp3` | 33.75 s | 1055 KB | 44.1 kHz stereo | track | `stinger()` on first atomic breath |
| `mus_menu.mp3` | 122.04 s | 3814 KB | 44.1 kHz stereo | track | `menuMusic()` |
| `mus_small.mp3` | 183.58 s | 5737 KB | 48 kHz stereo | track | score, small hero |
| `mus_space.mp3` | 222.04 s | 6939 KB | 44.1 kHz stereo | track | score, tier 4+ |
| `mus_survival.mp3` | 97.20 s | 3038 KB | 48 kHz stereo | track | score, survival |
| `nuke_charge.mp3` | 5.04 s | 158 KB | 44.1 kHz stereo | core | `nukeCharge()` |
| `nuke_ex1.mp3` | 2.52 s | 79 KB | 48 kHz stereo | core | `nukeBoom()` |
| `nuke_ex2.mp3` | 3.60 s | 113 KB | 44.1 kHz stereo | core | `nukeBoom()` |
| `nuke_laser.mp3` | 4.03 s | 126 KB | 48 kHz stereo | core | `nukeLaser()` |
| `nuke_wind.mp3` | 2.69 s | 64 KB | 44.1 kHz stereo | `COMMON` | `chargeLayers()` |
| `panic1.mp3` | 7.55 s | 236 KB | 44.1 kHz stereo | `SURV` | `survTick()` loop (winded) |
| `panic2.mp3` | 8.15 s | 255 KB | 44.1 kHz stereo | `SURV` | `survTick()` loop (running) |
| `police.mp3` | 5.41 s | 169 KB | 44.1 kHz stereo | core | `cue("siren")`, 60 % of sirens |
| `pvp.mp3` | 1.31 s | 41 KB | 44.1 kHz stereo | `COMMON` | `pvp` |
| `rat_roar.mp3` | 2.30 s | 72 KB | 44.1 kHz stereo | `SPECIES.skritch` | `roar` |
| `rat_roar_s.mp3` | 4.23 s | 132 KB | 44.1 kHz stereo | `SPECIES.skritch` | `roar` (small) |
| `scream.mp3` | 2.14 s | 67 KB | 48 kHz stereo | core | `cue("scream")` |
| `scream_m2.mp3` | 2.38 s | 74 KB | 48 kHz stereo | core | `cue("scream")` |
| `scream_m3.mp3` | 4.66 s | 146 KB | 48 kHz stereo | core | `cue("scream")` |
| `scream_w1.mp3` | 2.35 s | 46 KB | 24 kHz stereo | core | `cue("scream")` |
| `scream_w2.mp3` | 1.75 s | 55 KB | 48 kHz mono | core | `cue("scream")` |
| `scream_w3.mp3` | 8.11 s | 254 KB | 48 kHz stereo | core | `cue("scream")` |
| `scream_w4.mp3` | 2.26 s | 70 KB | 48 kHz mono | core | `cue("scream")` |
| `spot_far.mp3` | 15.91 s | 497 KB | 48 kHz stereo | `SURV` | `svSting("spot")` |
| `spot_mid.mp3` | 10.94 s | 342 KB | 48 kHz stereo | `SURV` | `svSting("spot")` d < 40 |
| `spot_near.mp3` | 13.10 s | 410 KB | 48 kHz stereo | `SURV` | `svSting("spot")` d < 15 |
| `step_person.mp3` | 0.53 s | 16 KB | 48 kHz stereo | `SURV` | `survTick()` footsteps |
| `stomp.mp3` | 1.88 s | 59 KB | 44.1 kHz stereo | core | `play("step")`, `play("quake")` |
| `swim.mp3` | 22.07 s | 690 KB | 44.1 kHz stereo | core | `ambient()` swim loop |

Notes on the inventory:

- `ape_roar_l1.mp3` and `ape_roar_l2.mp3` are the same file, byte for byte. The large GORMAUL roar has one take, not two.
- `heartbeat.mp3` is a human heartbeat for survival mode, not a hospital heart monitor.
- `swim.mp3` is the surface swimming loop. It is the nearest thing to water ambience, but it is not an underwater sound.

## 3. What story mode needs

"Today" is one of: **recorded** (a file plays), **synthesized** (built from oscillators and noise), **missing** (nothing plays, or no code asks for it). The last column names the function to change, the file it is in, and the loader list for the file name. `Cn` refers to the code in section 4.

### Sounds `js/police.js` makes today (chapter 3)

| Need | Best existing file | Today | Change to use the recording |
|---|---|---|---|
| Pistol shot | none | synthesized: `Police.shotSfx`, `js/police.js:63` | Record `pd_shot1.mp3`, `pd_shot2.mp3`. Guard at the top of `shotSfx` (C4). Loader: `STORY.wanted` (C0). |
| Police radio chatter | none | synthesized: `Police.radioSfx`, `js/police.js:58`, on every `say()` | Record `pd_radio1..3.mp3`. Guard at the top of `radioSfx` (C3). Loader: `STORY.wanted`. |
| Car door open / slam | none | synthesized: `Police.doorSfx`, `js/police.js:64` | Record `car_door_open.mp3`, `car_door_slam.mp3`. Guard at the top of `doorSfx` (C5). Loader: `STORY.wanted`. |
| Cruiser siren | `police.mp3` (5.4 s) | recorded, but mixed up: `Police.tick` calls `audio.play('siren')` (`js/police.js:268`), and `cue('siren')` (`js/audio.js:498`) picks `ambulance.mp3` for 40 % of sirens | No new file. New cue `sirenPolice` in `bankPlay`, `js/sndbank.js` (C2), and `js/police.js:268` asks for it. Loader: none (core list). |
| SPOTTED / LOST YOU sting | `spot_near.mp3`, `spot_mid.mp3`, `spot_far.mp3`, `lost_you.mp3` | missing in story: `Police.onSpot` (`js/police.js:242`) and the lost-you code (`:276`) call `svSting`, but the four files are in `SURV` and only load in survival mode, so the call is silent (unless a survival match was played earlier in the same session) | No new file. Add the four names to `STORY.wanted` (C0). No other change. |

### The "Sound effects wanted" list in `docs/STORY.md`

| Need | Best existing file | Today | Change to use the recording |
|---|---|---|---|
| Police radio chatter | none | synthesized | See above (C3). |
| Siren "whoop" | `police.mp3` is a full wail, not a whoop | missing as a separate sound | Record `pd_whoop.mp3`. Cue `whoop` in the one-shot table (C6). Fire it where the cruiser pulls in, next to the `skid` cue at `js/police.js:116`. Loader: `STORY.wanted`. |
| Car door open / slam | none | synthesized | See above (C5). |
| Pistol shot | none | synthesized | See above (C4). |
| Taser | none | missing: no taser in `police.js`. A synth `zap` cue exists (`_zap`, `js/audio.js:367`, used for jellyfish) | Record `pd_taser.mp3`. Cue `taser` in the one-shot table (C6). Loader: `STORY.wanted`. |
| Megaphone "freeze" | none | missing | Record `pd_megaphone.mp3`. Cue `megaphone` (C6), fired from `Police.onSpot`, `js/police.js:238`. Loader: `STORY.wanted`. |
| Ambulance siren (chapter 4) | `ambulance.mp3` (17.5 s) | recorded, but only as the random 40 % of every `siren` cue | No new file. Cue `sirenAmb` in `bankPlay` (C2); the hospital system asks for it. Loader: none (core list). |
| Hospital PA chime | none | missing (chapter 4 is not in this worktree) | Record `hosp_chime.mp3`. Cue `paChime` (C6). Loader: `STORY.mercy`. |
| Heart monitor beep | none (`heartbeat.mp3` is a body heartbeat) | missing | Record `ecg_beep.mp3` as a loop. `loopTo('ecg_beep', v, 0.4, false)` from the hospital system (C12). Loader: `STORY.mercy`. |
| Flatline | none | missing | Record `ecg_flatline.mp3`. Cue `flatline` (C6), fired when a patient is eaten. Loader: `STORY.mercy`. |
| Military klaxon | `airraid.mp3` (77 s) | recorded as the city air-raid siren: `Game` calls `audio.airraid` (`js/game.js:577`) once a monster reaches R 2, in story chapters too. No base klaxon. | Record `mil_klaxon.mp3` as a loop. `loopTo('mil_klaxon', v, 0.5, false)` from the base system (C12). Loader: `STORY.cordon`, `STORY.fort`. |
| Base PA announcement | none | missing | Record `base_pa1.mp3`, `base_pa2.mp3`. Cue `basePA` (C6). Loader: `STORY.fort`. |
| Rifle burst | none | missing (soldiers are not in this worktree) | Record `rifle_burst1.mp3`, `rifle_burst2.mp3`. Cue `rifle` (C6), or the same guard as `shotSfx` (C4) in the soldier module. Loader: `STORY.cordon`, `STORY.fort`. |
| Helicopter rotor close-up | none | missing: helicopters are silent (no audio call in `heli()`, `js/reactions.js:316`) | Record `heli_rotor.mp3` as a loop. `loopTo('heli_rotor', v, 0.3, false)` with the nearest helicopter's distance (C12). Loader: `STORY.cordon`, `STORY.fort`; move to `COMMON` if every mode should hear it. |
| Underwater ambience | `swim.mp3` (22 s) as a stand-in | recorded for the surface only: `GameAudio.ambient`, `js/audio.js:183`. No dive state exists in this worktree. | Record `uw_ambience.mp3` as a loop. `loopTo('uw_ambience', under ? 0.35 : 0, 0.5)` next to the swim loop in `ambient()` (C12). Loader: `STORY.deep`. |
| Bubbles | none | missing | Record `uw_bubbles.mp3`. Cue `bubbles` (C6). Loader: `STORY.deep`. |
| Sonar ping | none | missing | Record `sonar_ping.mp3`. Cue `sonar` (C6). Loader: `STORY.deep`. |
| Surfacing splash | none | synthesized: `splash` and `bigsplash` (`js/audio.js:343`), fired from `js/water_fx.js:67` | Record `surface_splash.mp3`. Case `bigsplash` in `bankPlay` (C11). Loader: `STORY.deep`, `STORY.fission`; or `COMMON` for every mode. |
| Robot servo whine | `bot_idle.mp3` (38 s hum), `bot_step_m.mp3`, `bot_step_l.mp3` | recorded, hero only: `bankAmbient` loops `bot_idle` only when the player is FERROX. A rival FERROX has recorded steps and hurt, but no hum. | No new file for the hum: new `BANK.rivalHum(m)` in `js/sndbank.js`, called from the chapter module (C9). Loader: `SPECIES.ferrox` already loads for a FERROX present at match start; add the names to `STORY.fort` for the Proto that walks in mid-chapter. Optional `bot_servo.mp3` for a true whine. |
| Robot roar | none (`bot_charge.mp3` is the closest machine sound) | recorded with the wrong voice: `roar` has GORMAUL and SKRITCH branches only (`js/sndbank.js:44`), so FERROX falls through to `growl.mp3`, DEEPMAW's growl (`js/audio.js:304`) | Record `bot_roar.mp3`. FERROX branch in `case 'roar'`, `js/sndbank.js` (C7). Loader: `SPECIES.ferrox`. Also pass the monster in the cut-scene roar, `js/cine.js:270` (C8). |
| Newsreel 1950s music | none | missing: the prologue plays under the normal score | Record `mus_newsreel.mp3`, at most 7 s. `{ do: 'stinger', name: 'mus_newsreel' }` in the first prologue shot, `js/story.js:130`, and add the name to the list in `trkMissed`, `js/audio.js:191` (C13). Loader: none (`stinger` loads it). |
| Countdown | none | synthesized: the `ui` blip, three times (`beep`, `js/story.js:127`) | Record `count_beep.mp3`. Change `beep` in `Story.prologue`, `js/story.js:127` (C14). Loader: `STORY.spawn`. |
| Prologue "grow" swell | `grow.mp3` (3.2 s) | missing by mistake: `js/story.js:135` plays the cue name `grow`, which is not a cue (`grow.mp3` plays under the name `tier`), so it is silent | No new file. Change `name: 'grow'` to `name: 'tier'` at `js/story.js:135` (C1b). Loader: none (`COMMON`). |
| Gull calls | none | synthesized, and probably unheard: `_gull`, `js/music.js:493`, is part of the synth score's ambience, which is shut down once the recorded score loads | Record `gull1.mp3`, `gull2.mp3`. Timer in `bankAmbient`, `js/sndbank.js` (C10). Loader: `STORY.spawn`, `STORY.beach`. |
| Dog bark | none | missing: a dog's bite plays the synth `chomp` | Record `dog_bark1.mp3`, `dog_bark2.mp3`. Cue `bark` (C6), fired at the attack in `js/combat_world.js:169` (C10). Loader: `STORY.beach`. |
| Crab clicks | none | synthesized: `pinch` (`_pinch`, `js/audio.js:366`), fired from `js/combat_world.js:169` | Record `crab_click.mp3`. Case `pinch` in `bankPlay` (C10). Loader: `STORY.spawn`, `STORY.beach`. |
| Supernova boom | `nuke_ex1.mp3` + `nuke_ex2.mp3` as a stand-in | missing (chapter 13 is not in this worktree). The stand-in plays today through `audio.nukeBoom(x, z)`. | Record `supernova.mp3`. Cue `supernova` in `bankPlay`, falling back to `nukeBoom` (C15). Loader: `STORY.horizon`. |
| Black hole drone | none | missing | Record `bh_drone.mp3` as a loop. `loopTo('bh_drone', v, 1.5)` from the ending (C12). Loader: `STORY.horizon`. |
| Credits music | `mus_menu.mp3` (122 s) | missing (no credits yet) | No new file needed: `g.audio.stopScore(); g.audio.menuMusic(true);` when the credits start. The game must have left the `play` update by then, because `Game` calls `audio.score()` every frame (`js/game.js:573`) and that restarts the score. With a new `mus_credits.mp3`: `g.audio.stinger('mus_credits')` plus the `trkMissed` list (C13). Loader: none. |

One more synthesized police sound is not on the wanted list: the tyre skid when a cruiser pulls in (`js/police.js:116`, the `skid` cue in `js/audio.js:517`). It could take a recording through a `case 'skid'` in `bankPlay` the same way as C10.

## 4. The code changes

None of this is applied. Each block follows the project rules: `/* */` comments only, and a `/* STORY:sounds */` mark on hooks in shared files.

### C0. The story loader list (do this first)

`js/sndbank.js`, after the `SPECIES` line:

```js
const PD = ['spot_near', 'spot_mid', 'spot_far', 'lost_you', 'pd_radio1', 'pd_radio2', 'pd_radio3', 'pd_whoop', 'pd_shot1', 'pd_shot2', 'pd_taser', 'pd_megaphone', 'car_door_open', 'car_door_slam'];
const BOT = SPECIES.ferrox.concat(['bot_servo']);
const STORY = {   /* STORY:sounds chapter id (cfg.story) -> the extra files that chapter can play */
  spawn: ['count_beep', 'gull1', 'gull2', 'crab_click'],
  beach: ['gull1', 'gull2', 'crab_click', 'dog_bark1', 'dog_bark2'],
  wanted: PD,
  mercy: PD.concat(['hosp_chime', 'ecg_beep', 'ecg_flatline']),
  cordon: ['rifle_burst1', 'rifle_burst2', 'heli_rotor', 'mil_klaxon'],
  fort: ['rifle_burst1', 'rifle_burst2', 'heli_rotor', 'mil_klaxon', 'base_pa1', 'base_pa2'].concat(BOT),
  deep: ['uw_ambience', 'uw_bubbles', 'sonar_ping', 'surface_splash'].concat(BOT),
  fission: ['surface_splash'].concat(BOT),
  horizon: ['supernova', 'bh_drone'],
};
```

`js/sndbank.js`, in `prep(g)`, after the `SURV` loop:

```js
{ const sc = g.cfg && g.cfg.story; if (sc) for (const n of STORY[sc] || []) this.want(n); }   /* STORY:sounds */
```

### C1. SPOTTED and LOST YOU stings in chapter 3

Done by C0 alone: `spot_near`, `spot_mid`, `spot_far` and `lost_you` are in `STORY.wanted`. `Police.onSpot` already calls `svSting`.

### C1b. The prologue swell

`js/story.js:135`:

```js
{ t: 1.5, do: 'sfx', name: 'tier', who: 'hero' }   /* was name: 'grow', which is not a cue; 'tier' plays grow.mp3 */
```

### C2. Police and ambulance sirens, each with its own recording

`js/sndbank.js`, new case in `bankPlay`:

```js
case 'sirenPolice': case 'sirenAmb': { const amb = name === 'sirenAmb', n = amb ? 'ambulance' : 'police', b = S[n]; if (!b) { this.cue('siren', x, z, vol, R); return true; }
  if (gap('si' + n, 2.5)) this.sample(n, x, z, 0.9 * Math.max(0.5, vol) * clamp(5 / (this.cam.R || 1), 0.1, 1), 1, amb ? rnd(0, 9) : 0, amb ? 8 : Math.min(5.3, b.duration), 120 + 10 * (this.cam.R || 1)); return true; }
```

`js/police.js:268`: `g.audio.play('siren', best.x, best.z, 0.7, 1)` becomes `g.audio.play('sirenPolice', best.x, best.z, 0.7, 1)`. The hospital system calls `g.audio.play('sirenAmb', x, z, 0.7, 1)` for its ambulances.

### C3. Radio chatter

`js/police.js:59`, in `radioSfx`, right after `if (!a || !P) return;`:

```js
{ const n = 'pd_radio' + (1 + ((Math.random() * 3) | 0)); if (a.smp && a.smp[n] && a.flat) { a.flat(n, 0.6, 0.96 + 0.08 * Math.random()); return; } }   /* STORY:sounds recorded radio; the synth below is the fallback */
```

### C4. Pistol shot

`js/police.js:63`, in `shotSfx`, right after `if (!a) return;`:

```js
{ const n = Math.random() < 0.5 ? 'pd_shot1' : 'pd_shot2'; if (a.smp && a.smp[n]) { a.sample(n, x, z, 0.9, 0.94 + 0.12 * Math.random(), 0, 0, 60 + 8 * a.cam.R); return; } }   /* STORY:sounds */
```

### C5. Car door

`js/police.js:64`, in `doorSfx`, right after `if (!a) return;`:

```js
{ const n = close ? 'car_door_slam' : 'car_door_open'; if (a.smp && a.smp[n]) { a.sample(n, x, z, close ? 0.8 : 0.5, 0.95 + 0.1 * Math.random()); return; } }   /* STORY:sounds */
```

### C6. One table for the simple one-shots

`js/sndbank.js`, next to `STORY`:

```js
const ONE = { whoop: ['pd_whoop'], taser: ['pd_taser'], megaphone: ['pd_megaphone'], paChime: ['hosp_chime'], flatline: ['ecg_flatline'], basePA: ['base_pa1', 'base_pa2'], rifle: ['rifle_burst1', 'rifle_burst2'], bubbles: ['uw_bubbles'], sonar: ['sonar_ping'], bark: ['dog_bark1', 'dog_bark2'] };   /* STORY:sounds cue name -> takes */
```

`js/sndbank.js`, at the top of `bankPlay`, before the `switch`:

```js
if (ONE[name]) { const n = pick(ONE[name]); if (S[n] && gap(name, name === 'rifle' ? 0.15 : 0.8)) { if (x == null) this.flat(n, 0.8 * vol); else this.sample(n, x, z, vol, rnd(0.96, 1.04), 0, 0, 90 + 10 * this.cam.R); } return true; }   /* STORY:sounds */
```

Any system then plays one with `g.audio.play('megaphone', x, z, 1)`, and a cut-scene with `{ do: 'sfx', name: 'basePA' }`. These cues are silent until the file exists. A system that wants a synth fallback keeps its own, as in C4.

### C7. Robot roar

`js/sndbank.js`, in `case 'roar':`, before `return false;`:

```js
if (sp === 'ferrox' && S.bot_roar) { this.sample('bot_roar', x, z, 0.95 * vol, clamp(1.2 - 0.35 * B, 0.8, 1.1), 0, 0, 90 + 12 * this.cam.R); return true; }
```

and add `'bot_roar'` to `SPECIES.ferrox`.

### C8. Cut-scene roars use the species voice

`js/cine.js:270`, in the `roar` action: `ctx.g.sfx('roar', m.x, m.z, ev.vol ?? 1, m.R)` becomes `ctx.g.sfx('roar', m.x, m.z, ev.vol ?? 1, m.R, m)`. Without the last argument a GORMAUL or SKRITCH roaring in a cut-scene uses `growl.mp3` instead of its own `ape_roar_*` or `rat_roar*` file. No new recording.

### C9. Hum for a FERROX that is not the hero

`js/sndbank.js`, new method on `BANK`:

```js
/** a FERROX that is not the hero: its hum by distance. Call once a frame; null or a dead monster fades it out. */
rivalHum(m) { const d = m ? Math.hypot(m.x - this.cam.x, m.z - this.cam.z) : 0; this.loopTo('bot_idle', m && m.alive ? 0.3 / (1 + Math.pow(d / (60 + 10 * this.cam.R), 1.5)) : 0, 0.8, false); },
```

Chapter module, each tick: `if (g.audio.rivalHum) g.audio.rivalHum(g.monsters.find((m) => m.palKey === 'ferrox' && !m.isPlayer));` and once with `null` when the chapter is removed.

### C10. Crab, dog, gull

`js/sndbank.js`, new case in `bankPlay`:

```js
case 'pinch': if (S.crab_click) { if (gap('pc', 0.25)) this.sample('crab_click', x, z, 0.6 * vol, rnd(0.9, 1.15)); return true; } return false;
```

`js/combat_world.js:169`, before `G.sfx(p.sfx, ...)`:

```js
if (e.k.ai === 'animal' && /dog/i.test(e.k.name || '')) G.sfx('bark', e.x, e.z, 0.7, e.size);   /* STORY:sounds */
```

`js/sndbank.js`, in `bankAmbient`, before the `if (sp === 'ferrox')` line:

```js
if (S.gull1 && this._sc.tier === 0 && R < 1.2) { this.gullT = (this.gullT ?? 6) - dt; if (this.gullT <= 0) { this.gullT = rnd(9, 22); this.sample(pick(['gull1', 'gull2']), null, null, 0.18, rnd(0.92, 1.1)); } }   /* STORY:sounds */
```

### C11. Surfacing splash

`js/sndbank.js`, new case in `bankPlay`:

```js
case 'bigsplash': if (S.surface_splash) { if (gap('sp', 0.6)) this.sample('surface_splash', x, z, vol, clamp(1.3 - 0.5 * B, 0.7, 1.3), 0, 0, 90 + 12 * this.cam.R); return true; } return false;
```

### C12. Loops (heart monitor, klaxon, rotor, underwater, black hole)

One pattern, called every frame from the system that owns the sound:

```js
const a = g.audio; if (a && a.loopTo) a.loopTo('heli_rotor', near ? 0.5 / (1 + Math.pow(d / (50 + 8 * a.cam.R), 1.6)) : 0, 0.3, false);
```

`loopTo` starts the loop the first time the level is above zero and the file has loaded. It never stops a loop by itself, so the system must call it with `0` from its `remove()`, or the loop follows the player back to the menu. The fourth argument `false` puts it on the effects bus; leave it out for an un-placed loop (underwater ambience, black hole drone).

### C13. Music one-offs (newsreel, credits)

`js/audio.js:191`, in `trkMissed`, add the new names to the list:

```js
if (!['mus_breath', 'mus_menu', 'mus_space', 'mus_survival', 'mus_newsreel', 'mus_credits'].includes(n)) this.trkFail = true;
```

This matters. A track that fails to load and is not on that list sets `trkFail`, which switches the game to the fallback synth score. Add the names before any code asks for the files.

`js/story.js:130`, first prologue shot, in `on`: `{ t: 0.05, do: 'stinger', name: 'mus_newsreel' }`. A stinger cannot be stopped early and holds the other sound effects down while it plays, so keep the file at 7 s or less (the countdown ends and the blast fires 7.4 s in).

### C14. Countdown

`js/story.js:127`:

```js
const beep = () => { const a = g.audio; if (a && !(a.flat && a.flat('count_beep', 0.8))) a.play('ui', null, null, 1); };   /* recorded beep; the ui blip is the fallback */
```

### C15. Supernova

`js/sndbank.js`, new case in `bankPlay`:

```js
case 'supernova': if (S.supernova) { this.bigSmp('supernova', x, z, 1); return true; } this.nukeBoom(x, z, 0); return true;
```

## 5. Files still worth recording

Drop each into `snd/` under exactly this name. With C0 and the matching change merged, the game picks it up on the next load. Keep one-shots short and mono: every file is decoded into memory in full, and phones are the limit.

Most valuable first:

| File name | What | Length | Used by |
|---|---|---|---|
| `pd_shot1.mp3`, `pd_shot2.mp3` | Pistol shot, two takes | under 1 s | C4 |
| `pd_radio1.mp3`, `pd_radio2.mp3`, `pd_radio3.mp3` | Police radio: squelch, a garbled phrase, squelch. No clear words, since the text is shown on screen. | 1 to 2 s | C3 |
| `car_door_open.mp3`, `car_door_slam.mp3` | Car door | under 1 s | C5 |
| `bot_roar.mp3` | FERROX roar: metallic, a horn or siren quality | 3 to 5 s | C7 |
| `heli_rotor.mp3` | Helicopter rotor, close, steady, loopable | 4 to 8 s | C12 |
| `rifle_burst1.mp3`, `rifle_burst2.mp3` | Three-round rifle burst | under 1 s | C6 |
| `pd_megaphone.mp3` | Megaphone squawk or a short "freeze" | 1 to 2 s | C6 |
| `pd_whoop.mp3` | A single siren whoop | about 1 s | C6 |
| `pd_taser.mp3` | Taser crackle | about 1 s | C6 |
| `hosp_chime.mp3` | Hospital PA chime, two or three notes | 1 to 2 s | C6 |
| `ecg_beep.mp3` | Heart monitor, a few steady beeps, loopable | 2 to 4 s | C12 |
| `ecg_flatline.mp3` | Flatline tone | 2 to 3 s | C6 |
| `mil_klaxon.mp3` | Base klaxon, loopable | 2 to 4 s | C12 |
| `base_pa1.mp3`, `base_pa2.mp3` | Base PA announcement, muffled | 2 to 4 s | C6 |
| `uw_ambience.mp3` | Underwater ambience, loopable | 10 to 20 s | C12 |
| `uw_bubbles.mp3` | A burst of bubbles | 1 to 2 s | C6 |
| `sonar_ping.mp3` | Sonar ping with its tail | 2 to 3 s | C6 |
| `surface_splash.mp3` | A large body breaking the surface | 2 to 3 s | C11 |
| `bot_servo.mp3` | Servo whine, for FERROX turning or aiming (optional: `bot_idle.mp3` covers the hum) | 1 to 2 s | not wired yet |
| `mus_newsreel.mp3` | 1950s newsreel fanfare | 7 s at most | C13 |
| `count_beep.mp3` | Countdown beep | under 0.5 s | C14 |
| `gull1.mp3`, `gull2.mp3` | Gull calls | 1 to 2 s | C10 |
| `dog_bark1.mp3`, `dog_bark2.mp3` | Dog bark | under 1 s | C6, C10 |
| `crab_click.mp3` | Crab claw click | under 0.5 s | C10 |
| `supernova.mp3` | Supernova boom, long tail | 5 to 8 s | C15 |
| `bh_drone.mp3` | Black hole drone, loopable | 10 to 20 s | C12 |
| `mus_credits.mp3` | Credits music (optional: `mus_menu.mp3` can stand in) | 60 to 120 s | C13 |
| `ape_roar_l2.mp3` | A real second take of the large GORMAUL roar, to replace the duplicate | about 5 s | already wired |

Not needed: a police siren (`police.mp3`), an ambulance siren (`ambulance.mp3`), an air-raid siren (`airraid.mp3`), and the SPOTTED and LOST YOU stings all exist already.

## 6. Problems found on the way

These are bugs or gaps in today's sound, separate from the swaps above.

1. **Chapter 3 stings are silent.** `police.js` calls `svSting`, but the files only load in survival mode. Fixed by C0.
2. **The prologue's "grow" cue is silent.** `grow` is a file name, not a cue name. Fixed by C1b.
3. **Police cruisers sometimes sound like ambulances.** The shared `siren` cue picks the ambulance recording 40 % of the time. Fixed by C2.
4. **FERROX roars with DEEPMAW's voice**, and in cut-scenes so do GORMAUL and SKRITCH. Fixed by C7 and C8.
5. **A missing music file changes the whole score.** See C13.
6. **`whoosh` is not a cue.** `js/combat_world.js:170` plays it and nothing sounds. Not a story sound; listed so it is not lost.
7. **`ape_roar_l1.mp3` and `ape_roar_l2.mp3` are identical.**
