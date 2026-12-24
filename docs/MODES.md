# The modes lane: Duel, Feast, Free Play, Survival

Whole matches with the menu's defaults, played by the pilot of `tools/dev/play_page.js` (for Survival a person who hides) and written down by
`tools/dev/modes.js` (a line a minute: sizes, what each rival did, who met whom, what was said, the longest quiet stretch). `node tools/dev/modes.js duel|solo|free|survival '{"max":600}'`.

## What happened, minute by minute (on 7818647, Normal, one or two matches each)

The first recording of 24 December had a fault (the pilot could not turn its head); this is the second one, with a pilot that can.

**Survival, 5:00, two monsters.** The person stood in the street and did nothing (this one is from the first recording: nobody needs to turn to stand still).
0:00 to 0:40 truce. 1:00 monsters 330 and 654 m away. 1:25 DEEPMAW's third form. 2:05 DEEPMAW swallows GORMAUL 400 m away. 3:00 one monster left, 78 m tall, 406 m away. 4:00 it is 185 m tall. 4:15 its ray, meant for something else, kills the person.
Hunted: never. Seen: never. "Close calls 0". From 8 R (18 m tall, reached before 2:00) a monster no longer cares for people at all, by rule.

**Free Play, two rivals, fighting after 5:00.** 0:00 to 3:10 the rivals stay 380 to 1300 m away; they grow in step with the hero to within a few percent (8.2 / 8.3 / 7.6 at 3:00, 13.7 / 13.4 / 12.9 at 4:00). At 3:30 they walk past each other in the middle of town as if the others were not there: "forage" is all they ever do before 5:00.

**Feast, 27:00, island.** 0:04 to 1:31 nothing said, nothing met (2.5 m to 5 m tall). 1:50 to 7:00 the good part, building on building. 7:00 to 9:08 another 7 000 points on 265 000: the frenzy cannot keep up any more. 9:08 the island is eaten: victory, a third of the clock used. No goal, no medal, nothing that says whether 272 009 is good.

**Duel, 8:00, GORMAUL.** The best of the four: contact in every minute from 0:31 to the end, a head and an arm lost and regrown, GORMAUL swallowed at 4:14. Another match (play.js, SKRITCH) was lost at 1:44 to a rival a third bigger. But a beaten rival's flight has no plan, and nothing tells the matches apart afterwards.

## Ranked: what is dull or broken
1. **Survival has no threat.** Nobody hunts, and the monsters outgrow the game in two minutes. There is nothing to do but stand, and no tool to escape with.
2. **Rivals do not seek anybody.** Outside about 25 body lengths they eat. In Free Play the first meeting is an accident.
3. **Feast has no goals** on the way, and its last minutes are the weakest.
4. **Nothing in the world happens** that would make somebody change direction, or bring two monsters to one place.
5. **No reason to come back**: one number (frenzy score), no medals, no record per mode that says what to beat, no memory of the rival.
6. **Rivals are all the same outside a fight**: a rat, an ape and a robot walk from house to house in the same way.
7. Free Play cannot begin big, or in another world, and events cannot be called up to look at them.

## What was built against it
| Point | Files | What |
| --- | --- | --- |
| 1 | js/escape.js, js/survivor.js | When nothing has happened for 60 / 36 / 20 s (Wary, Hungry, Relentless) one monster catches the scent and searches near the person ("SEARCHING · 33 m" on its plate). Only what it sees starts a hunt; it stands and roars 1.5 s first and runs 8.7 m/s after you at most. They grow toward a limit that rises with the clock (R 9 at the end) instead of to 200 m. Ways out: car alarm (E), flares (Q; two, more in police cars, ambulances, fire engines), manholes (E; not on Low and phones, which have no lids). |
| 2, 6 | js/instinct.js, js/ai.js | After a while of eating a rival picks somebody (grudge, hurt, near, beatable; also other rivals) and goes there. SKRITCH nearly always and DEEPMAW often by ambush: crouched behind a house beside your way, off the map ("OUT OF SIGHT"), then the jump. Hurt and out of your sight it slips off the map. Blows, falls, limbs and stolen prizes add to a grudge; a full one is said out loud and brings it back. GORMAUL is quick to take offence, SKRITCH greedy. How your duels against each species ended is remembered (dm_rivals). |
| 3, 4 | js/events.js | One thing at a time, a pause of 34 to 56 s between: a glowing core in a street (eaten: faster growth for 24 s, health, powers; rivals run for it too), a bounty on a worn-out or outgrown rival, a dare against the clock. Pin, map, line under the clock. `?event=prize`, `bounty` or `dare` brings one after five seconds. |
| 5 | js/medals.js, js/combo.js | Three stars a match, all three named on the end card, also the missed ones; the best result stands on the mode's button; Duel shows your tally against that species. |
| 7 | js/ui.js | Free Play: fighting after 2:00 by default and the rivals 420 m along the shore ("After 3 to 5 min" is the old way). |

## The same matches afterwards (one each, the pilot now runs for a core; the spread between matches is large, so read these as examples)
| Mode | Before | After |
| --- | --- | --- |
| Duel, longest stretch with nothing said and nobody near | 17 s | 24 and 28 s |
| Free Play, the same | 68 s | 42 s |
| Free Play, seconds within 12 body lengths of a rival, minutes 3 / 4 / 5 | 0 / 24 / 32 | 61 / 59 / 34 |
| Feast, longest quiet stretch | 87 s | 27 to 33 s |
| Feast, island eaten after | 9:08 | 8:13 and 7:29 |
