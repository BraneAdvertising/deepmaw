# Effects and the army: what looks cheapest, ranked

Judged from strips of moments through the player's own camera (`tools/dev/fxshot.js`, R 3 to 8, day and night) and from close up (`tools/dev/fxclose.js`), build 7818647. Status at the bottom is kept up to date.

1. **The army is made of hedges and balls.** Tanks: green boxes with a leafy grain, a gun fixed to the hull. Launcher: two white posts. Helicopter: a black ball with sticks. Jet: a paper dart. The camera sees them for minutes.
2. **Nobody sees a shot.** A tank fires without blast, smoke or dust; the shell is a thin stick; a rocket has no body and hardly a trail. Hits are a yellow puff.
3. **What blows up turns into white gems.** A tank or car leaves big pale crystals and a dark slab. (Cause of the white: a bug in the shader of all loose pieces, see below.)
4. **A helicopter that is hit simply becomes a ball of fire.** It does not fall.
5. **Fireballs are popcorn:** equal bright and dark dots; they do not read as one rolling mass.
6. **Flashes are flat pale discs** pasted over the picture.
7. **Cinders are orange confetti,** square tiles with hard edges, one brightness, all going out together.
8. **Fires are separate candle flames** on a street, not a fire with a base.
9. **The heat ray on a house is quiet:** a white line that ends in the wall; no glare on the front, little fire, hardly any smoke or falling glowing bits; after it a hole without a burning edge.
10. **The atomic breath:** the mushroom is good; the seconds before it (ground dust drawn in, shock front running through the streets, windows bursting in its path) are thin.
11. **Soldiers** (story) fire yellow sticks and stand in the open; jeeps keep an old box shape; no trucks; warships only exist from tier 1 on.
12. **Craters are flat stickers;** a big blast leaves the road level.
13. **Dust does not hang in the streets** after a blast; only collapses have it.

## Status

| # | State | Where | What is left |
|---|---|---|---|
| 1 | done | js/model_army.js, js/army.js | soldiers, jeep, ships; tracks do not run; wheels of the launcher do not turn |
| 2 | done: muzzle flame, smoke, dust off the road, recoil of gun and hull; tracers; rockets with flame and trail; back blast; a small fireball, chips and a jet of earth where they hit | js/army.js | no marks of shells on the monster's hide |
| 3 | done: burnt hull, thrown turret, burnt cars, launcher and helicopter wrecks that smoulder and stay (26 at most, 8 on Low) | js/army.js, js/shards.js | wrecks cannot be eaten for mass; no wreck for a jet |
| 4 | done: it spins down burning for two to four seconds and blows up where it lands, also into a house; jets fall along their path | js/army.js | |
| 5 | done | js/smoke_draw.js (fireball), one more read of the noise per pixel of fire | |
| 6 | done | js/smoke_draw.js (kind 4) | |
| 7 | done: small flecks that go out one by one | js/envfx.js | |
| 8 | better: wider tongues, twice as many | js/smoke_draw.js, js/destroy.js | |
| 9 | done: fire and hot gas thrown back, molten drops, smoke, the hole burns on for 9 to 16 s (up to 1.6 times longer and much bigger for a giant) | js/rayfx.js, one line in js/moves.js | the edge of the hole does not glow |
| 13 | done for blasts of 3.4 m and up (tank, lorry, bus, depot): a small front of dust that runs along the open street | js/destroy.js explode | |
| 10 | looked at again close up: ball, stem and cap hold; the ring of the shock front is a hard white band | js/nuke.js (fight lane) | open |
| 11 | done: soldiers with limbs, kit, helmet and rifle, both hands on it; rounds that travel instead of a line; an armoured patrol car for the jeep | js/model_soldier.js, js/npc.js, js/military.js, js/model_army.js patrol | police and doctors keep the box figures (the police aim with one arm out sideways: the same wrong sign in js/npc.js); no army lorries; ships only from tier 1 on |
| 12 | done for blasts of 3.4 m and up: plates of road stand in a broken ring round the scorch mark for 70 to 110 s | js/destroy.js craterRim | the ground itself stays flat |

## A bug found on the way
Every loose piece in the game (rubble, chips, shards, falling blocks) was drawn **white times its texture**: js/shards.js asked for `USE_INSTANCING_COLOR` in the fragment shader, which three.js r170 only defines in the vertex shader (the fragment shader gets `USE_COLOR`). Repaired in one line. The colours that had been tuned by eye against the bug may now be a little dark: the buildings lane should look at its rubble again.
