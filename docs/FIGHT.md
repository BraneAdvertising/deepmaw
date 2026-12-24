# The fight lane: what is wrong, in order

Looked at on 263d1e3 with `tools/dev/fight.js` (staged moments through the player's own camera; one browser, many scenes): 25 strips of 12 to 16 frames, all four species, R 2 / 8 / 20 / 70, street, open ground, sea surface, under water; walk-in, chomp, exchange, grab, whirl, knock-down, loss of arm, leg, tail, head, and automatic matches.

## Ranked list
1. **The camera shows the player's own back.** The hero is long and stands between the lens and the rival. Outside a chomp the rival is hidden in most frames (GORMAUL against FERROX at R 20: 13 of 16; knock-down at R 8: 12 of 12; R 70: 16 of 16). A torn-off arm, a fall, a wind-up: nobody sees them.
2. **Bodies go through each other.** Two monsters are two circles round a point under the jaws. Everything behind and beside that point has no substance: whoever turns sweeps its whole trunk through the other one, heads sit inside chests, FERROX and SKRITCH end inside each other (distance 0.3 R).
3. **Blows without contact or answer.** Only the chomp touches. A quick bite is a snap at the air; hands never strike. The one that is hit slides away upright: its body does not bend where it was hit, its feet do not brace.
4. **The picture turns red.** Every hit to the player floods the whole frame with red for half a second, exactly when there is something to see. The victim of a sweep turns into a flat beige silhouette (hit flash).
5. **Two heat rays that meet make an atomic explosion, every seven seconds if they like.** In 5 automatic matches of 13 s: 4 mushroom clouds. The fight disappears in it.
6. **Injury looks painted on.** Below half health the whole hide changes to a second texture: red and cream stripes on SKRITCH and DEEPMAW, flat orange patches on GORMAUL. The real wounds of the biting engine drown in it.
7. **No weight in a clash.** They walk into each other and stop. Nobody pushes, nobody gives way, no foot digs in, no furrow, no dust under a body that is shoved four of its own lengths.
8. **Repetition.** One attack with the jaws, one sweep. GORMAUL, who should wrestle and pound, bites like DEEPMAW.
9. **Bodies turn like tops.** A rival of 18 m with one leg turns half round in a second.
10. **Under water both are stiff logs** nose to nose; at the surface the splash hides the bite.
11. **Losses are hard to read**: the piece is small and dark on dark ground, the stump is not shown to the player (see 1), the headless body is good but far away.
12. **Glows**: green and turquoise fog balls over the fighters at every bite and dash.

## What good looks like (checked by numbers in tools/test/clinch.js where possible)
- Both fighters in the picture, the rival at most a third covered, in at least 9 of 10 frames of a fight.
- The trunks of two bodies never overlap by more than a tenth of R outside a hold; a hand that strikes ends on the skin.
- A blow bends the body at the place where it lands and moves the feet over the ground with a trace.

## What was built against it (by number)
| Files | What |
| --- | --- |
| js/contact.js (2, 10) | Every rigged body is about fifteen balls on its posed bones, sized by the skin. Two bodies push each other apart where they touch, the lighter one further, and speed into the other one is taken away. The big sea animals too (`seaContacts`). |
| js/blows.js (3, 7, 8) | A bite that cannot take hold is a blow now: GORMAUL hook, backhand, hammer, uppercut, shove; FERROX piston jab with a rocket behind the elbow, hammer, hook, uppercut, shove; SKRITCH rake (three quick ones), pounce; DEEPMAW head-butt, ram, claws. The hand ends on the skin and stays there for the impact, then the other one is thrown. `jolt`: the struck body bends where it was hit, away from the blow, and rocks back, slower with size. `skid`: braced feet, dust, tracks. |
| js/clinch.js (7) | Shoving match: out of a clash of jaws, or when two bodies stay pressed together and both walk. |
| js/holds.js (8) | FERROX grips with both claws and tears; the piece stays in its claw and is thrown away (it eats no flesh). GORMAUL lifts the other one over its head and throws it. |
| js/melee.js | In the water DEEPMAW rolls once about its own length with what it holds. A small word tells the player why a bite missed. |
| js/meleecam.js (1) | The duel view: while a rival is being fought the lens stands aside, further the nearer the rival is. Steering is not touched. |
| js/game.js (4, 5) | Red picture at 42 %; the atomic clash of two rays only when one of the two is below half health and at most every 100 s, else the knot bursts and throws both back. |
| js/kaijuAnim.js, js/combat_core.js (6, 12) | The second skin of the pack shows at 16 % at most; torn lumps are dark flesh, not lamps. |
| js/duel.js, js/ai.js | Closer rings, shorter rests, the ray on a clock (it opens a fight or breaks it up), longer rounds when only two are left, rivals find each other under water, a roar after a limb. |

Pictures from the player's camera: `node tools/dev/fight.js '[{"a":"deepmaw","b":"gormaul","R":8,"act":"bot","at":"street"}]'`. Automatic duels with numbers: `node tools/dev/duels.js '{"n":8,"R":6}'`.

## Numbers (automatic duels, R 6, tools/dev/duels.js; the bot plays the player's side and never walks off to heal)
| Rival | Duels | Median | Quartiles | Bot won / lost / 180 s over | Time within reach |
| --- | --- | --- | --- | --- | --- |
| Normal | 26 | 57 s | 42, 86 | 4 / 19 / 3 | 62 % |
| Normal, health scale 0.65 instead of 0.6 | 26 | 64 s | 39, 107 | 6 / 18 / 2 | 61 % |
| Normal, both sides may walk off | 23 | over 180 s | 134, - | 6 / 3 / 14 | 46 % |
| Hard, bot with perfect reflexes | 12 | 83 s | 66, - | 3 / 5 / 4 | 45 % |
| Brutal, bot with perfect reflexes | 12 | 48 s | 39, 134 | 6 / 5 / 1 | 48 % |
| Hard, old build 263d1e3 | 8 | over 180 s | - | 2 / 0 / 6 | 1 % |
| Brutal, old build | 8 | over 180 s | - | 0 / 0 / 8 | 0 % |

The spread from run to run is large: two runs of the same setting differed by 10 to 60 s in the median. On the old build the two stood apart and burned each other.

FISSION, Normal, the clumsy pilot of h33/play, on a trial merge of both branches: before 0 of 4 won (after 65 to 166 s; 85 to 100 % of the damage was the heat ray). Ray with a pause (2.4 s on, 5 s of steam): 0 of 4, 128 to 386 s. Also 0.7 of its damage (not kept): 3 of 4 won after 173 to 219 s, the fourth ran out of time at 420 s with the boss at 2 %.

FISSION after h33/play retuned it (5d9ff34), trial merge with 0978453, which keeps the constants that tuning was made on (rayBoss 0.6, bossHp 0.72) and the pause of the ray: 2 of 4 won (195 and 310 s), 1 lost (124 s), 1 out of time at 420 s with the boss at 69 %. The same without the pause: 0 of 3 won (lost after 67 and 218 s, one out of time with the boss at 3 %); a fourth run gave no result. Small samples.

## Win rates by species (both sides the same brain and level, both may walk off; 24 duels a level, 240 s at most; won-lost-undecided)
| Level | DEEPMAW | GORMAUL | SKRITCH | FERROX | Median length |
| --- | --- | --- | --- | --- | --- |
| Easy | 5-3-4 | 1-5-6 | 5-1-6 | 2-4-6 | 212 s |
| Normal | 5-5-2 | 3-6-3 | 4-4-4 | 5-2-5 | 179 s |
| Hard | 6-6-0 | 6-5-1 | 7-4-1 | 4-8-0 | 131 s |
| Brutal | 3-5-4 | 5-5-2 | 3-5-4 | 7-3-2 | 129 s |
| all, of the decided ones | 50 % | 42 % | 58 % | 51 % | |

One level alone has 6 to 12 decided duels per species: too few to call any of them unbalanced. Nothing was tuned on it. For a verdict per level about a hundred are needed.

FISSION on Normal with tools/dev/bouts.js on the code of 099d323: 4 of 6 won (157 to 247 s), 2 lost (119 and 143 s).
