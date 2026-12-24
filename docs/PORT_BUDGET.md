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
Whole picture (! = over the goal):

| place | triangles | draw calls | shadow triangles | shadow calls | video memory |
|---|---|---|---|---|---|
| beach, R 0.4 | 1.08 M | 248 | 112 k | 68 | 988 MB (761 textures, 147 buffers) |
| street, R 0.8 | 1.81 M | 322 | 884 k | 165 | 994 MB (761 textures, 153 buffers) |
| street, R 3 | 2.07 M ! | 333 | 1.20 M | 206 | 962 MB (739 textures, 142 buffers) |
| street, R 8 | 2.10 M ! | 348 | 1.19 M | 222 | 931 MB (718 textures, 133 buffers) |
| over the town, R 20 | 849 k | 230 | 115 k | 73 | 620 MB (420 textures, 119 buffers) |
| isles, R 100 | 987 k | 209 | 264 k | 34 | 590 MB (395 textures, 114 buffers) |
| under water, R 3 | 1.34 M | 282 | 364 k | 111 | 966 MB (739 textures, 146 buffers) |
| fight with ray, R 8 | 1.95 M | 367 | 1.03 M | 220 | 1113 MB (889 textures, 144 buffers) |
| street, night, rain | 826 k | 227 | 199 k | 99 | 732 MB (511 textures, 141 buffers) |

Share of each view (triangles / calls, found by hiding it):

| place | views |
|---|---|
| beach, R 0.4 | PlantsView 252 k / 58 (shadow 5 k / 40), IslesView 214 k / 11 (shadow 0 / 0), SeaView 190 k / 5 (shadow 0 / 0), CrowdView 180 k / 14 (shadow 6 k / 4), IslandView 159 k / 48 (shadow 78 k / 9), KaijuView 41 k / 25 (shadow 22 k / 3), TownView 32 k / 47 (shadow 0 / 0), Lamps 10 k / 20 (shadow 0 / 0), Fx 0 / 7 (shadow 0 / 4), DebrisView 0 / 10 (shadow 0 / 8) |
| street, R 0.8 | CrowdView 702 k / 34 (shadow 480 k / 16), IslesView 339 k / 14 (shadow 161 k / 4), PlantsView 240 k / 62 (shadow 45 k / 44), TownView 198 k / 102 (shadow 147 k / 73), SeaView 190 k / 5 (shadow 0 / 0), IslandView 73 k / 37 (shadow 29 k / 13), KaijuView 41 k / 25 (shadow 22 k / 3), Lamps 19 k / 14 (shadow 0 / 0), Fx 0 / 7 (shadow 0 / 4), DebrisView 0 / 10 (shadow 0 / 8) |
| street, R 3 | CrowdView 712 k / 18 (shadow 519 k / 20), IslesView 383 k / 10 (shadow 246 k / 6), PlantsView 363 k / 61 (shadow 168 k / 44), SeaView 190 k / 5 (shadow 0 / 0), TownView 186 k / 101 (shadow 185 k / 97), IslandView 77 k / 37 (shadow 61 k / 24), KaijuView 41 k / 25 (shadow 22 k / 3), Lamps 8 k / 6 (shadow 0 / 0), Fx 0 / 7 (shadow 0 / 4), DebrisView 0 / 10 (shadow 0 / 8) |
| street, R 8 | CrowdView 644 k / 2 (shadow 484 k / 16), IslesView 360 k / 12 (shadow 199 k / 5), PlantsView 360 k / 62 (shadow 160 k / 44), SeaView 190 k / 5 (shadow 0 / 0), TownView 156 k / 102 (shadow 176 k / 101), IslandView 147 k / 53 (shadow 124 k / 40), KaijuView 90 k / 26 (shadow 50 k / 4), Lamps 13 k / 10 (shadow 0 / 0), Fx 0 / 7 (shadow 0 / 4), DebrisView 0 / 10 (shadow 0 / 8) |
| over the town, R 20 | IslesView 207 k / 16 (shadow 0 / 0), SeaView 190 k / 5 (shadow 0 / 0), CrowdView 128 k / 10 (shadow 17 k / 6), PlantsView 127 k / 39 (shadow 15 k / 22), IslandView 82 k / 42 (shadow 40 k / 9), KaijuView 65 k / 13 (shadow 25 k / 2), TownView 31 k / 72 (shadow 18 k / 28), Lamps 16 k / 20 (shadow 0 / 0), Fx 0 / 5 (shadow 0 / 2), DebrisView 0 / 6 (shadow 0 / 4) |
| isles, R 100 | IslesView 460 k / 34 (shadow 186 k / 6), SeaView 190 k / 5 (shadow 0 / 0), PlantsView 134 k / 25 (shadow 0 / 8), IslandView 128 k / 70 (shadow 53 k / 12), KaijuView 65 k / 13 (shadow 25 k / 2), TownView 6 k / 47 (shadow 0 / 0), Fx 0 / 5 (shadow 0 / 2), DebrisView 0 / 6 (shadow 0 / 4) |
| under water, R 3 | PlantsView 291 k / 62 (shadow 62 k / 44), ReefView 272 k / 22 (shadow 75 k / 4), IslandView 255 k / 57 (shadow 142 k / 22), IslesView 202 k / 8 (shadow 42 k / 1), SeaView 190 k / 5 (shadow 0 / 0), KaijuView 49 k / 26 (shadow 30 k / 4), CrowdView 46 k / 8 (shadow 2 k / 4), TownView 24 k / 61 (shadow 11 k / 20), SeaLifeView 7 k / 2 (shadow 0 / 0), Lamps 2 k / 7 (shadow 0 / 0), Fx 0 / 7 (shadow 0 / 4), DebrisView 0 / 10 (shadow 0 / 8) |
| fight with ray, R 8 | CrowdView 647 k / 2 (shadow 484 k / 16), PlantsView 360 k / 62 (shadow 160 k / 44), SeaView 190 k / 5 (shadow 0 / 0), TownView 164 k / 102 (shadow 176 k / 101), IslesView 158 k / 7 (shadow 0 / 0), IslandView 147 k / 53 (shadow 124 k / 40), KaijuView 142 k / 49 (shadow 88 k / 7), Lamps 13 k / 10 (shadow 0 / 0), Fx 480 / 8 (shadow 240 / 4), DebrisView 0 / 10 (shadow 0 / 8) |
| street, night, rain | SeaView 190 k / 5 (shadow 0 / 0), CrowdView 179 k / -2 (shadow 84 k / 8), IslesView 141 k / 6 (shadow 0 / 0), PlantsView 98 k / 38 (shadow 13 k / 20), TownView 97 k / 68 (shadow 83 k / 56), KaijuView 27 k / 12 (shadow 7 k / 1), IslandView 19 k / 28 (shadow 12 k / 8), Lamps 17 k / 18 (shadow 0 / 0), Fx 0 / 5 (shadow 0 / 2), DebrisView 0 / 6 (shadow 0 / 4) |

Work of our own code in one picture, milliseconds, on the test machine with drawing off (garbage: of the main thread; the last column: collections of generation 0/1/2 in the time played):

| place | mean | median | 99 % | longest | garbage | collections |
|---|---|---|---|---|---|---|
| beach, R 0.4 | 3.38 | 3.21 | 4.85 | 31.4 | 12.3 KB | 0/0/0 |
| street, R 0.8 | 3.73 | 3.39 | 6.11 | 39.8 | 12.3 KB | 0/0/0 |
| street, R 3 | 3.88 | 3.51 | 13.85 | 32.4 | 14.2 KB | 0/0/0 |
| street, R 8 | 4.24 | 3.84 | 20.83 | 33.6 | 18.6 KB | 1/1/1 |
| over the town, R 20 | 4.99 | 4.86 | 16.97 | 38.7 | 20.5 KB | 1/1/1 |
| isles, R 100 | 3.82 | 3.21 | 14.98 | 29.8 | 40.3 KB | 1/1/1 |
| under water, R 3 | 3.90 | 3.49 | 7.20 | 40.9 | 12.3 KB | 0/0/0 |
| fight with ray, R 8 | 4.91 | 4.19 | 30.38 | 36.1 | 14.4 KB | 0/0/0 |
| street, night, rain | 4.24 | 3.89 | 7.20 | 34.3 | 13.6 KB | 0/0/0 |

By part:

| place | parts |
|---|---|
| beach, R 0.4 | rules 0.975 (worst 1.93, 0.0 KB), rules: Crowd 0.900 (worst 1.86, 0.0 KB), sea 0.804 (worst 1.91, 1.6 KB), people and cars 0.576 (worst 28.61, 0.0 KB), under water, reef, drift 0.497 (worst 24.91, 0.0 KB), plants 0.346 (worst 22.37, 0.1 KB), monsters 0.054 (worst 0.17, 0.0 KB), isles 0.043 (worst 8.95, 0.0 KB), rules: SeaLife 0.036 (worst 0.17, 0.0 KB) |
| street, R 0.8 | people and cars 1.439 (worst 37.31, 0.0 KB), rules 0.998 (worst 2.50, 0.0 KB), rules: Crowd 0.922 (worst 2.25, 0.0 KB), sea 0.806 (worst 2.14, 1.6 KB), plants 0.199 (worst 0.77, 0.1 KB), under water, reef, drift 0.078 (worst 0.58, 0.0 KB), monsters 0.056 (worst 0.21, 0.0 KB), isles 0.053 (worst 19.60, 0.0 KB), rules: SeaLife 0.037 (worst 0.30, 0.0 KB) |
| street, R 3 | people and cars 1.195 (worst 28.14, 0.0 KB), rules 1.060 (worst 4.29, 1.2 KB), rules: Crowd 0.963 (worst 2.18, 0.0 KB), sea 0.819 (worst 1.80, 1.6 KB), plants 0.253 (worst 26.03, 0.1 KB), effects 0.194 (worst 27.88, 0.0 KB), town, houses 0.086 (worst 27.39, 2.1 KB), under water, reef, drift 0.077 (worst 0.24, 0.0 KB), monsters 0.055 (worst 0.21, 0.0 KB) |
| street, R 8 | people and cars 1.270 (worst 30.86, 0.0 KB), rules 1.247 (worst 15.49, 1.7 KB), rules: Crowd 1.125 (worst 5.39, 0.0 KB), sea 0.817 (worst 3.09, 1.6 KB), plants 0.271 (worst 27.10, 0.1 KB), effects 0.236 (worst 23.34, 0.0 KB), town, houses 0.123 (worst 22.93, 5.7 KB), under water, reef, drift 0.084 (worst 6.22, 0.0 KB), isles 0.055 (worst 7.94, 0.0 KB) |
| over the town, R 20 | rules 1.765 (worst 33.36, 3.0 KB), rules: Crowd 1.542 (worst 10.66, 0.0 KB), sea 1.159 (worst 8.87, 1.6 KB), people and cars 0.747 (worst 5.07, 0.0 KB), plants 0.351 (worst 14.89, 0.1 KB), effects 0.306 (worst 25.68, 0.0 KB), town, houses 0.246 (worst 31.83, 5.8 KB), isles 0.110 (worst 13.28, 0.0 KB), under water, reef, drift 0.104 (worst 4.34, 0.0 KB) |
| isles, R 100 | rules 1.526 (worst 16.87, 18.9 KB), rules: Crowd 1.066 (worst 13.56, 0.0 KB), sea 1.030 (worst 24.75, 1.6 KB), plants 0.336 (worst 16.06, 0.5 KB), people and cars 0.269 (worst 4.33, 0.0 KB), rules: SeaLife 0.242 (worst 10.39, 0.0 KB), rules: Breaking 0.171 (worst 15.60, 18.9 KB), town, houses 0.153 (worst 24.07, 10.2 KB), effects 0.141 (worst 7.95, 0.0 KB) |
| under water, R 3 | rules 1.100 (worst 3.19, 0.0 KB), rules: Crowd 1.002 (worst 3.03, 0.0 KB), sea 0.983 (worst 2.94, 1.6 KB), under water, reef, drift 0.687 (worst 38.27, 0.0 KB), people and cars 0.564 (worst 33.78, 0.0 KB), plants 0.337 (worst 35.62, 0.1 KB), monsters 0.072 (worst 2.26, 0.0 KB), rules: SeaLife 0.053 (worst 0.25, 0.0 KB), isles 0.041 (worst 1.97, 0.0 KB) |
| fight with ray, R 8 | people and cars 1.360 (worst 32.13, 0.0 KB), rules 1.239 (worst 4.27, 0.4 KB), rules: Crowd 1.123 (worst 2.17, 0.0 KB), sea 0.928 (worst 2.89, 1.6 KB), effects 0.740 (worst 31.64, 1.3 KB), plants 0.267 (worst 1.83, 0.1 KB), monsters 0.113 (worst 1.33, 0.1 KB), under water, reef, drift 0.091 (worst 0.58, 0.0 KB), rules: SeaLife 0.048 (worst 0.26, 0.0 KB) |
| street, night, rain | rules 1.252 (worst 3.00, 0.9 KB), rules: Crowd 1.146 (worst 2.81, 0.0 KB), people and cars 1.073 (worst 30.24, 0.0 KB), sea 1.053 (worst 2.91, 1.6 KB), plants 0.258 (worst 1.06, 0.1 KB), effects 0.214 (worst 28.80, 0.0 KB), under water, reef, drift 0.090 (worst 1.12, 0.0 KB), monsters 0.066 (worst 0.23, 0.0 KB), town, houses 0.062 (worst 24.48, 1.9 KB) |
<!-- /measured -->
