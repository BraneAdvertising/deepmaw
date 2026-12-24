# The city at eye level: what gives it away, ranked by gain per cost

Judged from the player's own camera at R 0.3, 0.76, 2, 5 and 12 (`tools/dev/city_shots.js`), build f916f6f. Status is kept up to date at the bottom.

1. **Cars are folded paper.** Flat faces, a 1980s wedge, no wheel arches, tyres stuck on the outside, one toy colour each. They stand in almost every picture, two metres from the camera.
2. **Lorries are blank white boxes** with cloudy patches (the grain meant for concrete). No name, no doors, no dirt.
3. **The kerbs are missing.** Every kerb face was wound the wrong way and never drawn: the pavement floats and a line of green meadow shows under it.
4. **Pavements are empty.** Two people in a whole street of a big city; nobody in a group, nobody holding anything.
5. **Shops have no names.** White dashes on a blue band, neon pink and cyan bars, all the same.
6. **Houses are barns.** Slit windows of a factory in corrugated steel, no frames, no porch.
7. **Greens are neon.** Lawns, crowns and hedges are one hue, brighter than the sunlit walls; every tree is a ball on a stick; the lawn is a painted floor.
8. **The street has no things.** Between the lamps there is nothing: no signs, bikes, cafe tables, bins with bags, crates, scaffolds, road works, papers, leaves.
9. **Things do not touch the ground.** In the shade of the towers a car or a bench has no dark under it.
10. **Every wall is a grid.** No fire stairs, air conditioners, pipes, window boxes.
11. **Wrecks are clean.** A kicked car lies on its roof with every window whole; a lamp falls like a plank.
12. **People are stiff.** Arms at the side whatever they do: watching, filming, fleeing, in the rain.
13. A blue board on every lamp post (removed).

What other lanes own: the wet and dry road surface, puddles on a dry day (js/surfaces.js), light, contact shadows in screen space, colour grade (ultra).

## Status after this lane's work (round 33)

| # | Done | Where | What is left |
|---|---|---|---|
| 1 | curved bodies, arches, printed door lines, plates, turning wheels, dirt, washed colours | js/model_veh.js, js/print.js | nobody sits in a car; the inside is not modelled; fire engine and jeep keep more of the old shapes |
| 2 | eight invented companies, roller doors, van lettering, bus adverts | js/print.js | the back of every lorry carries the same graffiti |
| 3 | kerb faces turned the right way, kerb stones | js/city.js, js/cityPlan.js | |
| 4 | about twice as many people outdoors: pairs, talkers, guests, bench sitters | js/streetlife.js | side streets at the edge stay quiet |
| 5 | 24 invented shops, hanging signs | js/textures.js, js/building.js | no goods in the windows |
| 6 | clapboard, sash windows, shutters, window boxes | same | no porch, no fence |
| 7 | quieter greens, hue per tree, grass near the hero (R below 5) on the city's lawns | js/model_props.js, js/streetlife.js | the meadows outside the city have no grass and are greener (js/world.js, shore lane) |
| 8 | 17 kinds of things | js/kindsStreet.js | no overhead cables |
| 9 | soft dark under cars, furniture, trees, people within 70 m | js/streetlife.js | not under houses |
| 10 | fire stairs, air conditioners, window boxes, roller doors; storeys of glass and punched windows at a human scale | js/building.js, js/textures.js | |
| 11 | three steps of crumpling, broken glass, door, bonnet, bumper, hub caps, alarm, steam, fire; bent poles; leaves | js/wreckage.js, js/model_fx.js | the shadow of a crumpled car is still that of a whole one; the light pool of a bent lamp stays |
| 12 | knees, elbows, poses: film, point, hands on the head, sit, run, umbrella | js/model_fx.js, js/model_life.js, js/reactions.js | nobody carries a child or a bag in the hand |
| 13 | (second pass) up close people have a modelled head with painted face, ears and hair, hands with fingers, folds, and a step that sinks and sways | js/model_people.js, js/model_life.js, js/print.js, js/reactions.js | four painted faces, each calm, staring or screaming; no blinking; skin is matte |
| 14 | (second pass) office blocks: stone and glass lobbies, louvred plant floors, heavy corners, ledges, fins on some fronts | js/building.js, js/textures.js | the lobbies are painted, not modelled; no dirt streaks of their own |
| 15 | (second pass) one blow per car pane with spokes, broken rings and a hole, whole panes gone on wrecks; rounder wheels on cars, lorries, motorbikes and bicycles | js/model_fx.js, js/model_veh.js, js/kindsStreet.js | |
| 16 | (part 2) from above: roofs of six kinds with seams, patches, dirt along the parapet, gardens, cooling towers, aerials, washing; tower crowns (pyramid, dome, wedge, masts), screens with a line of light; road arrows, parking bays, bus lanes; printed roof billboards | js/building.js, js/city.js, js/kindsStreet.js | footprints are unchanged (food); no pools on roofs |
| 17 | (part 2) no window grid over a whole tall face: `look()` composes each front from two kinds of window, blind shafts, belts and panels; lamps burn by floors and rooms; weather in strips | js/building.js | a front is composed per 3 m bay, not finer |
| 18 | (part 2) torn buildings: cables, pipes, ducts, lamps on one wire, curtains, desks and sofas on the brink; dust and glass for a few seconds after a blow | js/torn.js, js/rim.js | the furniture on the brink does not slide or fall |
| 19 | (part 2) grass on the meadows near the hero; the shadow of a crumpled car or a bent pole is its own | js/streetlife.js, js/model_fx.js, js/entities.js | the meadow's ground colour is js/world.js terrainColor (T_GRASS, T_GRASS2) |
| 20 | (part 3) speed: the shadow pass draws only what the sharp map covers (every batch keeps those things first), blocks a little way off cast as boxes, near cars cast their plain shape, tiny things leave the picture, people off the screen move every fourth step, one object layout, no temporary objects for matrices | js/entities.js, js/shadowproxy.js, js/cityfar.js | frame time was measured on a software renderer only |
| 21 | (part 3) the wet street at night mirrors the real lamp heads and signals, each a broken streak | js/surfaces.js, js/nightlight.js, js/trafficViz.js | car lamps and shop signs have no streak of their own |
| 22 | (part 3) things and people slide out of torn floors, late pieces of ceiling, curtains of dust, cloth and cables swing, a falling tower breaks its neighbours' windows | js/torn.js, js/surfaces.js (TILE.CLOTH) | slabs do not bend before they break |
| 23 | (part 3) places: big wheel, match in the stadium, works, cranes, tower being built | js/places.js, js/kindsCity.js | no bridge; the crane on the tower vanishes with the cell it stands on |

Wanted from other lanes: a drier road by day (js/surfaces.js: large puddles under a clear sky), a less green meadow (js/world.js).
