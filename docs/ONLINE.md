# Online: what host and guest each see

Measured with two real Chromium browsers that go through the real menus and the real room code of js/net.js; only the room itself is a stand-in (tools/test/netlib.js) that keeps the documented rules
of the platform's room: whole state at most 4096 bytes of JSON (a bigger one is refused, and js/net.js swallows the refusal), sent at most 30 times a second, one delivery per picture, frozen objects.
**The real service cannot be reached from here: nothing below is verified on it.** World simulated without pictures at Low unless stated.

Rank 1 = spoils the match. "Before" is h33/next 7818647.

| Rank | Item | Host sees (before) | Guest sees (before) | Now |
|---|---|---|---|---|
| 1 | Joining: a monster is chosen while the room still answers | room opened twice; the forgotten link says "lobby" all match long | host flips between "lobby" and "play": sometimes the match never starts (2 of about 7 starts here) | one attempt at a time (js/main.js) |
| 2 | Guest is knocked down | guest lies for 2.6 s and can be swallowed | nothing: it stands, walks and bites | same fall, same length, same loss of mass |
| 2 | What the world does (cars, shells, falling walls, sharks, food): simulated on each PC, never quite alike | adds up what ITS copies do to the guest | a shark that bites it does nothing, health falls from things that are not there, a meal may not count | the PC of the player it happens to counts it, the host adds it up (js/networld.js) |
| 3 | The army's steps, crowds, incidents (js/siege.js) | there | missing | on both, each PC its own |
| 3 | Line cut or stalled | friend walks on the spot, its ray burns on, no word for 30 s | the same | after 0.45 s it stands still, after 2.5 s both are told, and again when it is back |
| 4 | Host's page in the background | world stands still | plays on against a statue, clock frozen | the host's world goes on in small steps from the timer (a browser may slow that to once a minute after 5 minutes hidden and silent) |
| 5 | Friend leaves | guest stands there for 30 s | 30 s of nothing, then the end | at once if it says goodbye, 8 s if it vanishes, 30 s if it is only silent |
| 6 | A friend who stands still sends identical reports | may count as silent (depends on the service) | the same | every report carries a number |
| 7 | Tail sweep / other casts | sweep, victim staggers | no sweep if the copy's tail is a little shorter there | repeated whatever the copy's own counters say |
| 8 | Limb the guest's PC alone took off | whole | gone for 1.2 s, with a message | only the host's word takes limbs off |
| 9 | Ability levels | once | the same level announced twice or more | once |
| 10 | Diver coming up | hidden until it is up | afloat at once | same depth, same moment |
| 11 | Place of a running friend (R 3) | 2.1 m behind | the same | 0.25 to 0.5 m: the way of a report is measured (round trip) and guessed ahead |
| 11 | Heat ray | as long as its own copy's heat lasts | the same | as long as it burns on the owner's PC |
| 12 | Pause | friend stands still without a word | the same | told once: YOUR FRIEND PAUSED |
| 13 | Bytes a second in a duel | sends about 10 000 | sends about 3 000 | see the log |

Alike from the start: health, mass, beam, limbs the host took off, bites, dive depth, buildings of the city (same number and places).

Still to be compared: see the end of this file.
