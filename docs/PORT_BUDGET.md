# What a picture of the Godot build may cost

Goal: level High, 1920x1080, a GTX 1660 (6 GB): at most **2 million triangles** and **400 draw calls** in any picture, shadows included, video memory at most 2.5 GB, our own code at most 4 ms, no program built and no collection of generation 2 in play.
The goal is a rule for work, not a measured frame rate: nothing here has run on a real graphics card. Triangles, draw calls and memory do not depend on the card; milliseconds are those of the test machine (4 slow cores).

Measure: `bash tools/port/budget.sh` (all places), `bash tools/port/budget.sh street town` (some), `LEVEL=low`, `WRITE=1` renews the tables below. About two minutes a place.
Compiling: `bash tools/port/programs.sh` plays a match with the bot and must end with RESULT PASS.

## Budget of each lane (High, worst place, triangles / draw calls, shadows included)

| what | files | budget |
|---|---|---|
| monsters, two in the picture | Kaiju/ | 200 k / 50 |
| people, cars, small animals | Street/CrowdView | 250 k / 30 |
| street furniture, signs, lamps | city lane, to come | 150 k / 30 |
| houses, whole and broken | City/ | 350 k / 90 |
| ground of the first island | World/IslandView | 100 k / 40 |
| trees, bushes, grass | World/PlantsView | 300 k / 30 |
| sea, reef, spray, drift | Sea/ | 250 k / 25 |
| islands beyond the first | Scale/IslesView | 150 k / 25 |
| rays, fire, dust, chunks | effects lane, to come | 150 k / 50 |
| interface, sky | Ui/, look | 30 calls |

## How to stay inside

- A MultiMesh is culled as a whole. One that spans the map is drawn whole, and again in each of the four shadow maps: five times its triangles. Use `World/Herd.cs` for many small things (people, cars, benches, lamps, rubble): only what is seen, a rougher mesh by size on the screen, shadows from the near ones only.
- Keep a thing at the same index of its MultiMesh from picture to picture. The engine takes movement from the same index of the last picture; whatever changes places is smeared by FSR. Herd does this.
- A MultiMesh with VisibleInstanceCount 0 is still drawn once by the engine: hide its node while it is empty.
- Join meshes that share a material and never move apart (`Kaiju/KaijuPack.cs`: 616 draw calls to 26).
- Shadows: `CastShadow` stays On where a shadow is wanted; `Look/ShadowGuard.cs` takes it off what is too far from the camera or flat, and gives it back. Never on for things under 0.3 m.
- The ground and the islands are grids with rougher index lists (`IslandView.Square`, `IslesView.Rougher`): the engine picks them by the error on the screen.
- Give every node a real box (CustomAabb), or it is never culled.
- New shaders and materials are drawn once in `Stage.Warm`; else programs.sh fails.
- No `new`, no LINQ and no closures in what runs every picture.

## Measured

<!-- measured -->
The tables that stood here until 17:30 UTC on 2026-12-24 were INVALID: a second Quality node in the measuring scene put some places at Low and left others at High. They are being measured again.
<!-- /measured -->
