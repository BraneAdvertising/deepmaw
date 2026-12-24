# Houses and how they die: ranked by how cheap it looks

From strips taken at R 3 and 12 (`tools/dev/bstrip.js`: bite, tail, ray, fall, look; from outside or through the player's camera), build 7818647.

| # | What looks cheap | State |
|---|---|---|
| 1 | A tower with its middle eaten out stands for ever on one row of rooms | done: js/stress.js weighs what is left; it groans, sheds dust, then falls |
| 2 | A big bite leaves a square hole and no dust; what flies to the mouth is crumpled foil | done: round bite (js/building.js eatBlock), a real piece of the front (js/breakup.js bit), dust and late pieces round the bite |
| 3 | The ray turns whole 3 m panels dark, with ruler-straight borders, and the edges are cold at once | done: js/scorch.js, soft soot and edges that glow and cool |
| 4 | A house cut off at its foot hovers for half a second over a clean lawn, its ground floor gone in one frame | done: js/breakup.js crush, the storey is squashed as the house comes down on it |
| 5 | Rubble is one carpet of equal slabs, no piece of the house is recognisable in it | done for big pieces: js/breakup.js settle, up to 7 lie crooked in the heap for about a minute, a monster that walks into one brings it down (no food, no collision) |
| 6 | Falling pieces sink into the ground whole | done, see 5; one in five and small ones still sink |
| 7 | Ground floors: the street door is a white hole 3 m wide | done: js/doors.js, frames, leaves, lamps, transoms, a porch for houses. Shop windows are still flat |
| 8 | Rooms laid open: bare pale walls, their colour changing every 3 m | colour done (one paint per room, by what it is for); few things in them: open |
| 9 | R 40: a tower as high as the monster blinks out of existence | better: its upper part is torn off whole, the rest drops as real masses. From behind the hero little of it is seen: open |
| 10 | Doorways between rooms are gaps up to the ceiling | done, in torn houses only |
| 12 | Lawn where a ground floor is gone | done: Building.footing |
| 11 | At night the glowing edges look pale (peach, not orange) | open |
