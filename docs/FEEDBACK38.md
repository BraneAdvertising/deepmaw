# Feedback 38: the owner's notes on version 13 (28 December)

Word for word, with a picture ([v13_earth_ring.webp](art/port/v13_earth_ring.webp)):

1. "ring around earth to show glowing is broken (see attached image)"
2. "typing is completely unplayable. I just typed "tree" and my whole game lagged out. how do I give you the log with errors and stuff that you wanted?"

## 1. The ring: done
Once the Earth is let go, the sky went on working out the upright and the horizon of a ball under the hero, while the Earth stands where it was left (game/Look/Ball.cs `Follow`). The rim hung beside the Earth and far too wide. Now the place of the ball comes first. Seen in pictures from three places in space, old and new ([v14_earth_ring.webp](art/port/v14_earth_ring.webp)).
In the same picture: the thin straight blue line was the Earth's own way round the Sun, drawn through the Earth (it fades there now, and any such line fades near the eye); the white dots all over the sea were ice floes smaller than a point of the picture (shaders/look/banks.gdshaderinc: gone from about 5,000 km up).

## 2. Typing: done, cause shown
- All things from recipes share one store on the graphics card (game/Make/Depot.cs, 64 MB). A match put 12 MB in and never gave them back. The owner's log: 24 to 65.5 MB over the chapters 1 to 8, then a match with typing. Four matches in one start, version 13: 12.5, 24.8, 36.9, 49.4 MB; now 12.0, 12.6, 12.1, 11.9.
- A typed thing that found no room pointed at the numbers of another thing. The drawing program took from them how many seams a part has and went round that loop for every point of the picture. Test with a full store on the software card: 1.0 to 4.2 s a picture after the word was made, 0.3 to 0.4 s with room.
- Now: a match gives its models back; a thing without room is drawn plainly and at normal speed (tested with a full store: no slow picture); the loop has an upper limit; no row of a thing that still stands is given away.
- Three drawing programs of typed things were built at the first word; they are built while loading now (325 + 2 in play before, 328 + 0 now).
- The log says when pictures are slow (`SLOW`, every 5 s at most: how long, what was typed last, store, memory). Version 13 wrote only standstills of 5 s down.
- `tools/port/rounds.sh` fails when the store grows from match to match; `ModesTest typing <words>` tells what each letter costs.

Whether this was also the "fire engine with rockets" freeze of version 12 is likely (same store, same loop) but not shown.
