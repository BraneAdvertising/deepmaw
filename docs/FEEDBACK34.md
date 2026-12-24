# Owner's feedback on the beta of 2026-12-24 04:26 UTC (code cb29614), word for word

* switching between graphics quality crashes the game
* maybe it's just my computer, but Ultra is barely playable. The graphics load, but once I got to about the size of a house, the shaders get completely got wrecked
* Sometimes, monsters seem like they can spawn next to me
* the new laser, at least on deepmaw, looks too thin. it was way better before. It would be cool if the thickness of the laser depended on which level of the ability you have unlocked (level 1, thin, level 3 thick)
* holding the laser down and destroying buildings does not produce a very good sound. it just sounds like thousands of small ticks, removes background noise like police cars and sirens
* on all graphics levels, there's some sort of weird black separater between the beach and the ocean and also on the land side
* two stalls (record below)
* "I think it's time we ported this over to a more scalable, reliable platform. My friend recommended Unity but I'm not sure. I want to be able to run this with great graphics despite my system limitations if possible."
* "the ape monster is just horrible. It looks terrible and doesn't even really look like an ape. Reference photo of something better attached. I also attached a reference for when it's just a little kaiju so you have a better sense of how it scales with size." -> docs/art/ref/gormaul_titan.webp (giant), docs/art/ref/gormaul_small.webp (small)

## Computer
GeForce GTX 1660 SUPER (6 GB), Direct3D 11 through ANGLE, 12 cores, 32 GB, 1640 x 923, desktop app of Claude (Chromium 156).

## What the record says (Free Play, High)
- JavaScript time per frame (governor "cpu", p90) 22 to 36 ms against a budget of 16.7 ms, frames p90 33.4 ms. Seven steps down in resolution and effects did not change it. So the main thread is the limit, not the graphics card.
- The governor's history starts anew about 150 s into play (level 7, then level 1 at "4.6s"), which fits a switch of the graphics level by the owner. 0.6 s before the record of the first stall: stepMs 1937 at R 8.4; programs 178 -> 188, geometries 775 -> 829. The second stall (gapMs 2034) is the same event seen one frame later.
- The session did not close normally: last state at R 52, t 251 s, 35 fps, heap 1083 MB, 251 programs, 1362 stolen voices.
- setQuality() (js/game.js) changes renderer.shadowMap.type between Ultra and the rest, sets up the composer again and changes shadow settings while the world stays. Suspicion, not proven: every program of the world is compiled again in one go.
