# Sound of the Godot version: where it comes from, and what is still open

State of 2026-12-24. Every clip with title, author, link and licence: `godot/LICENSES.md`. How it is built: `docs/SOUND.md`.

| Pack in godot/assets/sound | What is in it | Made by | Origin |
|---|---|---|---|
| voices, steps, town, flesh, loops | monsters, feet, people, brick, eating, falling houses, crash, car alarm, sirens, ray, charge, swimming, atomic blast | tools/port/sound/free.py | CC0 clips from FSD50K and synthesis |
| cues, extra | blows, splashes, glass, guns, whooshes, horns, trees, projector | tools/port/sound/bake.js | synthesis of js/audio.js, rendered without any recording; guns, jet, glass and steel from CC0 clips |
| beds | rubble, surf, traffic, city, wind, rain, gulls, helicopter, engine | tools/port/sound/bake.js | CC0 clips and synthesis |
| music | five tracks with the layers hunted, fight, giant, and a call of victory | tools/port/sound/music.py | written and synthesised here |
| **music_old** | the five tracks of the web version | (earlier bake.js) | **open** |

Neither script that makes the shipped packs reads the folder snd/ any more (bake.js still has the old parts `voices`, `steps`, `music` for the web version's files; they are not run and not shipped).

## Still open, for the owner

1. **music_old.pak.** It is only read with `--music=old` ("Old music.cmd" beside the Windows game), so that the owner can compare. Before a sale: prove its origin, or delete music_old.pak and music_old.json and that file. Nothing else needs a change.
2. **The spoken lines** in `godot/assets/story/vo/` (and the web version's `snd/vo/`): speakers or service, and its terms for sale, are not known. Not touched by the sound lane: free replacement would mean new speakers.
3. **CC0 is what the uploader said.** The data set's entry was read for every clip, the pages on freesound.org were not opened. Clips that name foreign sources, or none that can be believed, were left out.
4. **The web version** still plays everything in `snd/`, with the same open questions (table in docs/SOUND.md).
5. **The title screen has no music yet**; the track for it exists (`mus_menu`).
