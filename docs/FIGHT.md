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
