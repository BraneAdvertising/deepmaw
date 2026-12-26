# What outlives DEEPMAW

The owner, 2026-12-25: what we build here should serve later games too, some day almost as an engine of our own. The next idea: a 3D game in which the player names a thing and it appears and works. For that, making good 3D things quickly, almost procedurally, is a priority. DEEPMAW comes first; this is kept in mind while building it.

## Where we stand on "our own engine"
We keep Godot underneath (free, MIT, source open: we may change it) and build our own layer on top. Drawing, sound, input, windows, export to each system are what an engine costs years for, and none of it is what makes our games special. What is ours: a world from 20 cm to space, things that break and are eaten, bodies that move by rule, the same result on every PC, and things made from recipes.

## Rules for every lane, from now on
1. New general work goes where it knows nothing of DEEPMAW: no monster names, chapters or sizes of this game in it; those are handed in.
2. No rebuilding for this alone. When a part is touched anyway, the general half is parted from the game's half.
3. `godot/core` stays free of the engine. That is what makes it portable.
4. Every general part has a test that runs without the game.
5. Origin and licence of everything borrowed stay in godot/LICENSES.md, or the layer cannot be used again.

**What a made thing is good for, and how that is tested: docs/USES.md.** **The whole plan for things by name (nouns, adjectives, detail, workshop, measures): docs/THINGS.md. Where the two differ, THINGS.md holds.**

## Things from recipes (the priority)
A thing = a recipe of parts + materials + what it does. Not a finished model.
- **Shape:** a small set of makers (box with bevel, turned profile, pipe along a path, shell, cloth, plant, limb) with numbers for proportion, age and style; three levels of detail and a collision shape come out of the same recipe.
- **Sense:** weight, hardness, burns, floats, conducts, can be eaten, can be sat on, opens, rolls; joints where parts move; where it breaks.
- **Words, later:** a word leads to a recipe, an adjective changes its numbers ("huge", "rusty", "wooden"). Unknown words fall back to the nearest known kind.
- **Measure:** milliseconds from recipe to a thing in the world, triangles, and a look beside a photograph. Aim: under 50 ms, no stutter, no internet, no cost per use.
- **Not the way:** asking a paid generator while the player waits. It costs per thing and needs a server. A free generating model may help US to fill the library beforehand, if licence and training material allow it; to be checked, not assumed.

DEEPMAW gains at once: street things, shops, roofs and vehicles that differ, break along their parts and are food by their real weight.

First step (city lane, 2026-12-25): the makers and about 30 things of the street from recipes, in the game.

## First use in play: a maker in Survival (owner's idea, approved 2026-12-25; step A begun)
"You're a character who can use some omnipowerful tool that can generate anything in an attempt to help you fight the monsters." A kind of Survival beside today's (hide, flare, helicopter), not in its place.
- **What is there:** a person on foot, monsters that hear, look, search and chase, lures (flare, car alarm), one to four people online (core/Modes/Survival.cs, core/Net/FootNet.cs). Of a made thing: weight, hardness, burns, floats, food, conducts, what one can do with it, joints, how it breaks (core/Make).
- **What is missing:** (1) words and enough things (story lane, begun); (2) made things as bodies in the world: they stand, fall, roll, block, are eaten; (3) a small set of effects on monsters; today a person cannot hurt or hold one; (4) monsters that take notice of things; (5) typing in the middle of a chase; (6) balance.
- **Rule 1, consequences come from properties, never from the name.** Heavy and dropped from above: stuns. Low and hard before the feet: trips. Food: lures. Burns: fire that is feared. Conducts, with a current: shocks. Bright or loud: draws eyes. Slippery, sticky: slides, holds. Climb, ride, float: a way out. So a new word works at once, and two things together do what they would do.
- **Rule 2, everything has a price.** A charge that refills; the price goes with size and strength; the same word twice in a row costs more, so that inventing pays.
- **Rule 3, typing slows time** (alone) and offers near words; with a gamepad a wheel of the last and of proposed things. Together, time does not slow: one makes, the others cover.
- **Not:** guns first (it would be one more shooter, and they would beat every other word), names or characters of others.
- **Online:** only word, seed and place go over the line; every PC makes the same thing.
- **Steps:** A one monster, one street, 30 words, all properties of rule 1. Stop there and judge whether it is fun. B a few hundred words, all four monsters, sizes. C together, waves, goals (hold out, drive off, trap one).
