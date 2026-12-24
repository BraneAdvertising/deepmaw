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
| 10 | Diver coming up | hidden until it is up | afloat at once | same depth (0.1 m at rest, 0.4 m while rising, R 3), same moment |
| 11 | Place of a running friend (R 3) | 2.1 m behind | the same | 0.25 to 0.5 m: the way of a report is measured (round trip) and guessed ahead |
| 11 | Heat ray | as long as its own copy's heat lasts | the same | as long as it burns on the owner's PC |
| 4 | A third person with the same code | whoever comes last may take the seat | builds a world and waits | the first keeps the seat, the third reads that the match is full |
| 4 | The guest loads its page again | a statue for ever: the new page counts as alive | may join a match that has begun | after 3 s a wild monster takes over; the guest reads that a match is on |
| 12 | Pause | friend stands still without a word | the same | told once: YOUR FRIEND PAUSED |
| 5 | Quality levels | own | is switched to the host's level: a phone had to draw a PC's Medium | each keeps its own; if one of them is a phone both build the phone's smaller map (Low to High build the same city; Ultra not checked) |
| 6 | Houses | 3 of 16 damaged ones differed by more than a quarter after 27 s | one stood that was gone on the host's PC | both tell what is left, the lesser counts, about 2 s later (js/networld.js NetHouses) |
| 9 | Match clock | runs | a slow PC falls behind: fighting opens later, other weather | set by the host |
| 13 | Bytes a second | about 10 000 in a duel, 5 000 in co-op | about 3 000 (duel), 900 (co-op) | 10 400 and 6 100 with everything above; the settings are no longer repeated during the match. Largest report 775 bytes in a duel, 1622 in co-op with four monsters, limit 4096 |

Alike from the start: health, mass, beam, limbs the host took off, bites, dive depth, buildings of the city (same number and places).

## Rules
- A player's own PC says where that player is, what it does, and what the world does to it and feeds it (guest: `s.w`, js/networld.js).
- The host says everything between monsters: blows, rays, atomic blasts, falls, limbs, levels, swallows, the clock, tiers, the end.
- Counters, never single messages: a lost report must lose nothing. Totals start anew with each tier (the units change).
- Every report must stay under 4096 bytes; a bigger one is refused by the platform and nobody is told. The tests fail at any refusal.

## Different from a match against the computer, the same on both sides
- No shoving match, throw or held bite (js/clinch.js, js/holds.js, js/melee_grab.js are off online), no slow motion.
- The giants of the sea take health but no limbs.

## Not alike, left so
- People, cars, soldiers, fish and sharks: each PC has its own. A friend can be seen hurt by something that is not there.
- A PC below 20 pictures a second runs its own monster slower (a step is at most 50 ms); the clock is set right, the pace is not.

Tests: tools/test/net_fight.js, net_line.js, net_world.js (PART=world, tier), net_houses.js, net_coop.js, net_again.js, net_mix.js (Q=low,medium / low,mobile).
