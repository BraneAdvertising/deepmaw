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

## Things from recipes (the priority)
A thing = a recipe of parts + materials + what it does. Not a finished model.
- **Shape:** a small set of makers (box with bevel, turned profile, pipe along a path, shell, cloth, plant, limb) with numbers for proportion, age and style; three levels of detail and a collision shape come out of the same recipe.
- **Sense:** weight, hardness, burns, floats, conducts, can be eaten, can be sat on, opens, rolls; joints where parts move; where it breaks.
- **Words, later:** a word leads to a recipe, an adjective changes its numbers ("huge", "rusty", "wooden"). Unknown words fall back to the nearest known kind.
- **Measure:** milliseconds from recipe to a thing in the world, triangles, and a look beside a photograph. Aim: under 50 ms, no stutter, no internet, no cost per use.
- **Not the way:** asking a paid generator while the player waits. It costs per thing and needs a server. A free generating model may help US to fill the library beforehand, if licence and training material allow it; to be checked, not assumed.

DEEPMAW gains at once: street things, shops, roofs and vehicles that differ, break along their parts and are food by their real weight.

First step (city lane, 2026-12-25): the makers and about 30 things of the street from recipes, in the game.
