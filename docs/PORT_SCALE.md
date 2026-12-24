# The size ladder in the port: from a street to the whole Earth without a change of world

## What the web does
Six worlds. Every world is played at radius 1.4 to 30 (the city: 0.1 to 120). At 276 m, 5.91 km, 127 km, 2716 km and in space the web builds the next world in slices, divides all numbers by the ratio (85.7 at 276 m) and swaps world, sea, light and entities in one frame (js/scale.js). Rounds 27 and 28 were spent on hiding that swap: about forty things had to be carried over one by one, and the owner still felt it "around 300 m".
Reasons for the swap there: laws tuned for radii of 1.4 to 30, and one thread that cannot hold two worlds.

## What the port does: no swap
In the web's own table the heights go up exactly with the radius from 0.23 m to 2716 km (exponent 1). So up to the end of the Earth its worlds are one world in different units.
1. **Metres stay metres.** No floating origin and no rescaling up to 2716 km: what a 32-bit number can tell apart grows with the distance, and so does the hero. At the rim of the isles (48 km) it is 4 mm, for a hero of 276 m and more (computed; seen in play only up to 1.5 km of height).
2. **The laws slide.** `core/Scale/Ladder.cs`: speed, digestion and the worth of a meal go over from one stage's law to the next between 1x and 4x the size at which the stage begins. They depend on size alone: nothing happens at 276 m, and nothing has to be agreed between two PCs.
3. **The next place is already there.** `core/Scale/Isles.cs`: 81 islands (11 with towns), about 2000 islets and 150 ships out to 48 km, from the seed, made while loading. In a street they are a line on the horizon. Later they are food.
4. **What is eaten is known from World.Food alone** (a second grid for things over 20 m). Ground heights, houses on an island and its picture follow from it. Online play sends the index of what was eaten already.
5. **The first island is one of them.** The city stays as it is. From 1.03 km up it can be swallowed whole, with everything on it.
6. **Air and light grow evenly** (`game/Scale/FarLook.cs`): haze, reach of shadows, dark corners. No threshold.

## The other stages
| stage | heights | what is needed |
|---|---|---|
| Isles | 276 m to 5.91 km | done in a first form |
| Archipelago | to 127 km | Done in a first form: the same recipe 21 times larger, 73 lands of 10 to 66 km out to 1000 km, forests and cities on them as food for whoever is still smaller than a land. The places are known from the start (106 ms with the isles), so indices never change during play. Only the pictures are made later, on other threads from 529 m of height on, and handed to the card in pieces, at most a few ms a picture. |
| Continents | to 2716 km | Done: 60 lands of 200 to 1400 km out to 0.93 of the way to the other pole. The rules stay flat, the picture lies on the look lane's ball (game/Look/Ball.cs) |
| Leaving the Earth | R 1300 km | core/Scale/Skies.cs. The planets stand round the Earth's top, and until then that top is wherever the largest one stands, as a sky goes along with whoever walks. Then the ball is let go and lies there as one more thing to swallow (from R 5100 km on) |
| Solar system, cosmos | above | Done WITHOUT the change of unit that was planned here: the same recipe twice more, in the same metres, 21 times larger each. Planets stand far closer and stars are far smaller than in truth; only the height that is told runs ahead (Ladder.Height: 3 billion km, then the universe). Largest place 1e10 m, largest mass 1e27: a 32-bit number holds both |
| The end | 80 % of the cosmos, or R 542 000 km | core/Scale/Finale.cs and game/Scale/FinaleView.cs: star, burst, hole, everything falls in, 23 s |

## Is a moving origin needed?
Not on Earth, as far as I can compute it. A position is stored to 6 cm at 1000 km from the middle. Whoever gets there is at least 2.5 km of radius, and one point of the picture is then about 12 m wide: the error is some 200 times smaller. At the rim of the continents (21,000 km) it is 2 m against points of 260 m. A small monster far out would shake (4 mm at 48 km, 6 cm at 1000 km), so nobody small should be put down there. If it is needed one day: shift by whole multiples of 65,536 m in the step the host names.

## The same world on every computer
Whether an islet exists is decided by comparing rounded numbers, and the system's own sine may differ in the last digit from PC to PC. `core/MathF.cs` (online lane) takes the place of the system functions in all of core: made of plain sums, the same everywhere. `godot/test/scale` compares the world of seed 5 with a fixed fingerprint: run it once on Windows. Whoever adds things to the world while it is made: inside core `MathF` is the right one, elsewhere it is the system's.

## For the other lanes
- **core / pc:** `World.Isles = new Isles(World, open)` after the city is filled. `open` false: islands are only a view (Duel, Feast, Survival; Free Play has `Setup.Far` = true). Large heroes grew too slowly: the web's lateK and lateGov (from R 8 up) were missing and are in now.
- **city:** buildings must go when `Isles.HomeThere` is false; hang their view into `IslesView.OfHome`. Between 70 and 276 m the hero needs your buildings as food.
- **sea:** only the first island has surf. `SeaView.NoCoast()` is called when it is swallowed. The sea now reaches 130 km.
- **look:** `FarLook` changes whatever sun and environment it finds. Replace it if your light does this itself. Far towns have no light at night yet.
- **online:** build Isles on both PCs with the same `open`. Swallowing the first island removes about 7500 small things in one step: both PCs can derive that from the island's index. Check that positions out to 48 km and radii to 2571 m fit your numbers.
- **interface:** the map shows only the first island; it has to zoom out from about 100 m up. "World scale" in the set-up screen would set `open`.

## Check it
`dotnet run -c Release --project godot/test/scale` (rules, about 20 s), and in the engine
`$GODOT --path godot -- --strip=<folder> --bot --r=26 --size=640x360` (a picture at each height, twelve in a row compared across 276 m).
