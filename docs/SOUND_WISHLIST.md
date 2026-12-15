# DEEPMAW: sound wishlist

The game already ships these recorded samples in `snd/`: 7 screams, police / ambulance / air-raid sirens, 2 growls, swim, stomp, atomic charge / laser / 2 explosions, and 3 music tracks (`mus_small`, `mus_big`, `mus_breath`). Everything else (bites, crunches, buildings, cars, UI) is synthesized at runtime, and that is where recordings help most.

**Format:** mp3 or ogg, 44.1 or 48 kHz, mono for effects (stereo is fine for music and stingers), trimmed tight with no silence at the start, peaking around -1 dBFS. Name each file as listed and drop it in `snd/`. **Variants** means 2–4 takes of the same sound, which the game picks between at random so repeats don't sound robotic.

**Licensing:** only sounds you made, bought, or that are CC0 / royalty-free with no attribution required. The repo and artifact are public.

## Priority 1: the moments you asked about in this batch

| File | What it is | Length | Variants |
|---|---|---|---|
| `nuke_unlock.mp3` | Stinger for the ATOMIC BREATH unlock screen: Geiger-counter crackle into a deep sub-bass swell and a brass/choir hit | 2.5–3 s | 1 |
| `nuke_ready.mp3` | "Atomic breath ready" alert: rising charged hum with a click/clunk at the end (a reactor arming) | 0.8–1.2 s | 1 |
| `grab.mp3` | Claws or jaws closing on something alive: wet grip, slight squelch | 0.3 s | 3 |
| `struggle.mp3` | Small prey thrashing in a grip: squeaks, flailing, cloth or scale rustle | 0.6–1 s | 3 |
| `gulp.mp3` | Big wet swallow, throat-deep | 0.5–0.8 s | 3 |
| `crunch_bone.mp3` | Bone-and-shell crunch (crabs, dogs, people), juicier than the current synth | 0.3–0.5 s | 4 |
| `monster_swallow.mp3` | Eating a rival monster: long, heavy, multi-part gulp with a muffled roar cut off inside | 1.5–2 s | 1 |
| `monster_death_roar.mp3` | A defeated rival's last roar, fading and pitched down | 2–3 s | 2 |

## Priority 2: endings and cut scenes

| File | What it is | Length |
|---|---|---|
| `end_victory.mp3` | Victory stinger: huge, triumphant, monster-movie brass and timpani | 6–10 s |
| `end_defeat.mp3` | Defeat stinger: low, ominous, falling | 5–8 s |
| `end_universe.mp3` | "You ate the universe": cosmic swell into silence, choir and shimmer | 10–15 s |
| `heli_loop.mp3` | Helicopter rotor, loopable (Survival escape) | 4–8 s loop |
| `heli_flyby.mp3` | Helicopter passing overhead | 3–4 s |
| `survive_escape.mp3` | Survival "made it out": relieved, bittersweet strings | 5–8 s |
| `cine_whoosh.mp3` | Camera-move whoosh for cut-scene transitions | 0.6–1 s (3 variants) |
| `cine_impact.mp3` | Title-card slam ("VICTORY", "DEVOURED") | 1 s |

## Priority 3: everyday quality (heard thousands of times)

| File | What it is | Variants |
|---|---|---|
| `bite_small.mp3` | Quick snap of jaws on small stuff | 4 |
| `building_crumble.mp3` | Concrete collapse with glass and rebar, mid-size | 3 |
| `building_fall_big.mp3` | Skyscraper toppling: long groan, then a rumbling impact | 2 |
| `car_crush.mp3` | Metal crumpling, a glass pop and a horn blip | 3 |
| `car_alarm.mp3` | Car alarm (distant flavour) | 1 |
| `dog_bark.mp3` / `dog_yelp.mp3` | Panicked barking / a yelp when grabbed | 3 / 2 |
| `crowd_panic.mp3` | Loopable crowd screaming and running, far off | 1 loop |
| `tank_fire.mp3` / `jet_pass.mp3` | Military: tank cannon / a jet strafing past | 2 / 2 |
| `heatray_loop.mp3` | Heat ray (F) loop: searing crackling beam, loopable | 1 loop |
| `whirl.mp3` | Tail-spin whoosh | 2 |
| `dash.mp3` | Charge: heavy footfalls accelerating | 2 |
| `splash_big.mp3` | Something huge entering water | 3 |
| `footstep_giant.mp3` | Earth-shaking footfall, different from `stomp` (which is the attack) | 4 |
| `level_up.mp3` | Growth-tier / new-form chime, monstrous rather than cute | 1 |

## Priority 4: Survival mode (playing as a person)

| File | What it is |
|---|---|
| `heartbeat_loop.mp3` | Rising heartbeat when a monster sees you (loopable) |
| `breath_panic.mp3` | Person panting while sprinting (2 variants) |
| `spotted.mp3` | Short horror sting when a monster spots you |
| `lost_you.mp3` | Relief cue when it loses sight of you |
| `footsteps_person.mp3` | Sneakers on pavement (4 variants) |
| `mus_survival.mp3` | Tense music, 2–3 min loop, low and pulsing (the current tense mode uses synth) |

## Music (optional, biggest single lift)

- `mus_story_intro.mp3`: for the upcoming story mode's opening cut scene.
- `mus_space.mp3`: for the space stages (planet / solar system), currently `mus_big`.
- `mus_showdown.mp3`: when PvP opens ("SHOWDOWN").

Send any subset. Each file is wired in as it arrives, and the synth stays as the fallback, so a missing file never breaks anything.
