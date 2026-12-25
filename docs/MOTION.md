# Movement and animation of all four monsters: the new way

The owner, 2026-12-25, after the first play: "Movement isn't just a Deepmaw problem. We need far better movement and animations across all monsters."

**Finding.** The 16 models hold one clip each, a joint test. Every step, bite, blow and swim stroke is worked out by formulas in godot/core/Body (Mover*.cs, some 130 kB). Formulas give clean joints but no acting: no anticipation, no weight, no follow-through, the same rhythm for four different animals. More tuning of the same numbers is not the answer.

## Three layers
1. **Clips with acting.** Key poses by hand in Blender on OUR skeletons, one file a species: `godot/assets/kaiju/motion/<species>.*`. They carry the shape of a move.
2. **Contact, on top of the clip.** Planted feet stay where they stand (Feet.cs), hips and spine follow the ground, jaws and hands reach the real point on the other's surface (fight lane). It corrects the clip and never replaces it.
3. **Weight.** Springs for tail, belly, neck, ears, jaw and arms; lean in curves and when braking; slower and heavier with size (web: js/weight.js).

The rules (core) stay in charge of time and place: a clip is stretched to the rules' phases (wind-up, hit, recovery), so the blow lands on the picture in which the rules strike. Motion is picture only: nothing in a match, online or in the sums ("same") may depend on it. Old formulas stay as fall-back until a species' clip is better in the strips; then they go.

## Clips each species needs, in this order
A. stand and breathe, start, walk, run or dash, stop, turn on the spot left and right, turn while walking, up and down hill, small body and giant (own timing)
B. bite low, bite high, latch on, tear and jerk, swallow, being held and struggling, blow taken (front, sides, back), knocked down, lying, getting up, roar, ray, sweep, stomp, jump, land
C. wade, swim at the surface, dive, leap out of the water; idle habits; win; die

## Who
| Species | Lane | Character |
|---|---|---|
| the shared layer, and DEEPMAW | anim | heavy sea reptile on two legs: long slow steps, low head, tail as counterweight, sudden snap |
| FERROX | audio | machine: mass moved by motors, stops hard and settles, the feet clamp, no softness, torso turns apart from the legs |
| GORMAUL | online | ape: knuckle walk, gallop, up on two legs to fight, shoulders lead, drags and throws |
| SKRITCH | speed | rat: quick, low, nervous; bounding run, sits up, sniffs, sudden stillness; a giant one gets heavy as well |
| contact between two bodies (point 7) | fight | uses the clips of group B |

Files: the shared layer is written by the anim lane alone. Everybody else works in their species' own files and tells anim what the layer lacks.

## Motion from others
Community work first, but only with a licence that allows sale and passing on inside a game, read at its SOURCE and noted in the credits (tools/port/credits.py).
- To check first: 100STYLE (said to be CC BY 4.0, people), Quaternius animation library (said to be CC0, people), CMU (said to be free; read their own terms), UFSC locomotion (free in products, not to be resold as data). Useful as timing and body language for FERROX and upright GORMAUL.
- NOT usable: LaFAN1 and Bandai Namco (not for commercial use). Leave out share-alike sets (HDM05, Vienna horses).
- For reptile and rat we found no set with clear terms: animate by hand, from published gait studies (footfall order, duty factor, Froude number).
- No copying of a move from an existing film, game or character.

## Judged by
- Strips of 12+ pictures over 1 to 2 s from the side, at a quarter from the front, and as the player sees it from behind; port before, web, port after.
- Numbers: a planted foot slides under 0.02 R; share of time with no foot on the ground no more than the gait asks for (walk: 0); steps a second by size not above the web's; no joint jumps more than 12 degrees in a 60th of a second except in a snap; blends without a pop between any two clips.
- Four silhouettes beside each other, walking in grey: one must tell who is who by movement alone.
- The play lane says when a move is good, not its author.

## Trial before the mass
First 90 minutes: ONE move done properly with all three layers, walk, start, stop and turn for each species. The lead looks at the four strips. Only when they are plainly better than the web's does everybody go on to groups B and C. If hand-made clips are not better, we say so and look for another way, before 60 more are made.
