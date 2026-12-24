# The sea: what is wrong with it, worst first (round 33, sea lane)

Seen through the player's own camera (tools/dev/sea.js), medium, 960x540, seed 7. "Before" is cebb3a3.

| # | Fault before | State |
|---|---|---|
| 1 | The beach sea cost 4.3 to 9.5 times the frame of the old build (software renderer) | Medium has a plain sea: 1.28 / 1.19 / 1.26 / 1.11 at R 0.1 / 0.76 / 3 / 20 (asked: 1.3). High 1.96 / 1.89 / 1.46 at R 0.1 / 0.76 / 20. Low as the old build. SEAQ in js/game.js, ?sea=old, plain, full |
| 2 | Under water everything is one flat turquoise | done for day: light from above, dark below, shafts, a real surface seen from below; night and bigger worlds not looked at |
| 3 | The sea floor ends in dark steps at 18 m depth | done |
| 4 | Sand: flat, grey, a faint weave, bright at night | relief, weed, shells, damp band; darker at night. Weed still looks cut out with scissors |
| 5 | Glitter near the lens is a broad white blob | smaller, broken patches; at R 0.15 still patches rather than sparkles |
| 6 | Slivers of sky in the seam of the near sea (white dashes on the horizon) | done |
| 7 | Waves only spill | High and Ultra: a wave stands up green with a white edge (docs/art/r33/sea_medium_high.jpg); a full barrel not seen. Medium: they spill |
| 8 | Storm surf is tame. Cause: js/weather.js raises the sea only for a story chapter that brings its own weather; in a free-play storm the gale stayed 0 | done: the shore reads the wind of any storm; heaving sea, white caps, big surf (seen at R 0.76 and 8) |
| 9 | Fish look like toys: rays are flat plates, bodies are balls | done: docs/art/r33/sea_fish.jpg. Turtle, seal, squid and jellies are still the old models |
| 10 | Hard white puffs near the sea | not the sea: the growth effect (Game.onEvolve), set off by my picture tool when it changes the size |
| 11 | Corals stand alone on bare sand, little life in them | open |
| 12 | The shore line far along the beach is stepped | not looked at again |
| 13 | Footprints, drying line | done, seen at R 0.76: docs/art/r33/sea_monster.jpg |
| 14 | DEEPMAW dived: the hind legs are bent up, feet above the back | done (js/kaijuAnim.js swimLimb), SKRITCH too; docs/art/r33/sea_swim_pose.jpg |
| 15 | Brown clouds under water look like dust; bubbles or silt belong there | open |
| 16 | Monster and sea: no wake at R 2, thin lines and a honeycomb patch at R 20; surf went through the legs | done |
| 18 | Foam pink at sunset, dull grey in a storm, gone in a night storm | done: docs/art/r33/sea_foam.jpg (top left: before) |
| 19 | Under water a fine woven grid lies on the sand | open: two sheets of ground fight for the same depth |
| 17 | Later worlds: corrugated, regular waves | done, seen in tier 1 |

Tools: `tools/dev/lab.sh TAG mood weather [R]` opens a page that stays open, `tools/dev/job.sh TAG name 'return await V(0.76,"stand")'` sets a view and takes a picture; `tools/dev/sea_cost.js` compares two checkouts.

## Life under water, cheapest looking first (round 33, deep lane)

Judged on 24 pictures through the player's own camera: reef, slope and deep, day and night, at R 0.8, 3 and 12 (medium, seed 7). "Before" is 8b32cd8.

| # | Fault before | State |
|---|---|---|
| D1 | The sea bed is a bare flat floor: at 8 m a few cobbles on a desert, at 19 m nothing, at R 12 one ten-sided boulder | open |
| D2 | A fine dotted weave lies over the bed in shallow water (it is on the land's own mesh, not on the sea floor's) | open |
| D3 | Little lives at R 3 and R 12; at R 0.8 over the deep a crowd of hammerheads and dolphins in every direction, dark and flat | open |
| D4 | Small fish are toys: one flat colour, blobs for heads, eyes with corners, fins of cardboard | done on the web: painted skins, scales, round eyes, thin fins (js/seatex.js, js/fishbody.js, js/seafauna.js; docs/art/r33/deep_fish.jpg). Everything else in this list goes to the Godot version: tools/port/sea_life |
| D5 | Kelp is a string of flat yellow diamonds, sea grass is triangles, sea fans are umbrellas, table corals have a saw edge | open |
| D6 | Night is the day with less light: bright teal, no glow in the water | open |
| D7 | From a few metres down the surface is a pattern of big dark ovals; shafts of light are flat ribbons | open |
| D8 | Old models made of balls and sticks: turtle, seal, squids, jellies, anglerfish, gulper, vampire squid, dumbo, rattail, snailfish | open |
| D9 | A school is a cloud of fish that all point the same way and slide; nothing hunts them | open |
| D10 | The giants (js/leviathan.js) | looked at last |
