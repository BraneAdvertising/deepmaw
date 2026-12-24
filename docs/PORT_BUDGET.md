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
Level read back from the game while measuring: high at 0.85.

Whole picture (! = over the goal):

| place | triangles | draw calls | shadow triangles | shadow calls | video memory |
|---|---|---|---|---|---|
| beach, R 0.4 | 1.38 M | 417 ! | 176 k | 60 | 1056 MB (667 textures, 189 buffers) |
| street, R 0.8 | 1.38 M | 403 ! | 269 k | 122 | 1056 MB (667 textures, 189 buffers) |
| street, R 3 | 1.31 M | 356 | 357 k | 140 | 1040 MB (657 textures, 184 buffers) |
| street, R 8 | 1.47 M | 380 | 397 k | 137 | 1027 MB (647 textures, 178 buffers) |
| over the town, R 20 | 1.53 M | 297 | 298 k | 78 | 975 MB (607 textures, 168 buffers) |
| isles, R 100 | 1.21 M | 262 | 203 k | 56 | 968 MB (600 textures, 170 buffers) |
| under water, R 3 | 1.47 M | 396 | 239 k | 45 | 1047 MB (658 textures, 189 buffers) |
| fight with ray, R 8 | 1.65 M | 397 | 457 k | 140 | 1154 MB (748 textures, 207 buffers) |
| street, night, rain | 1.36 M | 403 ! | 316 k | 138 | 1050 MB (667 textures, 184 buffers) |
| battle, everything, R 14 | 1.82 M | 571 ! | 480 k | 253 | 1391 MB (813 textures, 310 buffers) |
| over the town, R 30 | 1.53 M | 273 | 310 k | 48 | 978 MB (607 textures, 169 buffers) |
| over the town, R 60 | 1.36 M | 311 | 311 k | 88 | 976 MB (607 textures, 169 buffers) |
| across the sea, R 60 | 1.53 M | 345 | 315 k | 107 | 1007 MB (607 textures, 199 buffers) |
| across the sea, R 100 | 1.52 M | 365 | 323 k | 114 | 1022 MB (607 textures, 218 buffers) |
| across the sea, R 150 | 1.35 M | 385 | 315 k | 118 | 975 MB (595 textures, 182 buffers) |

Share of each view (triangles / calls, found by hiding it):

| place | views |
|---|---|
| beach, R 0.4 | CrowdView 295 k / 33 (shadow 74 k / 16), PlantsView 260 k / 31 (shadow 42 k / 16), SeaView 215 k / 5 (shadow 0 / 0), IslesView 201 k / 44 (shadow 0 / 0), IslandView 189 k / 48 (shadow 35 k / 9), TownView 117 k / 187 (shadow 480 / 4), KaijuView 53 k / 25 (shadow 22 k / 3), FurnitureView 31 k / 16 (shadow 784 / 8), Lamps 10 k / 20 (shadow 0 / 0), AnimalsView 2 k / 6 (shadow 2 k / 4) |
| street, R 0.8 | CrowdView 316 k / 45 (shadow 96 k / 24), SeaView 215 k / 5 (shadow 0 / 0), PlantsView 201 k / 15 (shadow 18 k / 4), IslesView 179 k / 42 (shadow 0 / 0), TownView 162 k / 160 (shadow 49 k / 60), IslandView 124 k / 35 (shadow 66 k / 11), FurnitureView 64 k / 36 (shadow 15 k / 16), KaijuView 53 k / 25 (shadow 22 k / 3), AnimalsView 21 k / 8 (shadow 2 k / 4), Lamps 17 k / 12 (shadow 0 / 0) |
| street, R 3 | PlantsView 245 k / 22 (shadow 57 k / 12), SeaView 215 k / 5 (shadow 0 / 0), CrowdView 179 k / -1 (shadow 98 k / 24), IslandView 130 k / 29 (shadow 92 k / 17), IslesView 95 k / 26 (shadow 0 / 0), FurnitureView 76 k / 44 (shadow 26 k / 24), TownView 71 k / 126 (shadow 62 k / 60), KaijuView 53 k / 25 (shadow 22 k / 3), AnimalsView 18 k / 4 (shadow 0 / 0), Lamps 8 k / 6 (shadow 0 / 0) |
| street, R 8 | PlantsView 241 k / 23 (shadow 56 k / 12), CrowdView 239 k / 2 (shadow 111 k / 24), SeaView 215 k / 5 (shadow 0 / 0), IslesView 168 k / 40 (shadow 0 / 0), IslandView 141 k / 34 (shadow 104 k / 21), KaijuView 109 k / 26 (shadow 50 k / 4), TownView 84 k / 121 (shadow 59 k / 56), FurnitureView 72 k / 38 (shadow 16 k / 16), Lamps 13 k / 10 (shadow 0 / 0), AnimalsView 13 k / 4 (shadow 0 / 0), Fx 242 / 6 (shadow 192 / 4) |
| over the town, R 20 | CrowdView 289 k / 33 (shadow 57 k / 24), PlantsView 251 k / 22 (shadow 58 k / 12), SeaView 215 k / 5 (shadow 0 / 0), IslandView 211 k / 55 (shadow 90 k / 22), IslesView 205 k / 54 (shadow 0 / 0), TownView 156 k / 49 (shadow 31 k / 4), KaijuView 109 k / 26 (shadow 50 k / 4), FurnitureView 68 k / 22 (shadow 12 k / 8), Lamps 16 k / 20 (shadow 0 / 0), AnimalsView 6 k / 4 (shadow 0 / 0), Fx 244 / 6 (shadow 192 / 4) |
| isles, R 100 | IslesView 301 k / 94 (shadow 88 k / 32), IslandView 243 k / 76 (shadow 51 k / 18), SeaView 215 k / 5 (shadow 0 / 0), PlantsView 207 k / 9 (shadow 0 / 0), TownView 113 k / 41 (shadow 14 k / 2), KaijuView 109 k / 26 (shadow 50 k / 4), CrowdView 3 k / 2 (shadow 0 / 0) |
| under water, R 3 | PlantsView 293 k / 25 (shadow 90 k / 12), ReefView 271 k / 22 (shadow 75 k / 4), SeaView 215 k / 5 (shadow 0 / 0), IslandView 195 k / 48 (shadow 36 k / 13), SeaLifeView 123 k / 43 (shadow 0 / 0), IslesView 122 k / 40 (shadow 0 / 0), TownView 93 k / 145 (shadow 7 k / 4), CrowdView 75 k / 9 (shadow 0 / 0), KaijuView 60 k / 26 (shadow 30 k / 4), FurnitureView 11 k / 6 (shadow 0 / 0), AnimalsView 4 k / 2 (shadow 0 / 0), BoatsView 2 k / 12 (shadow 2 k / 8), Lamps 2 k / 7 (shadow 0 / 0) |
| fight with ray, R 8 | CrowdView 260 k / -2 (shadow 110 k / 24), PlantsView 251 k / 23 (shadow 62 k / 12), SeaView 215 k / 5 (shadow 0 / 0), IslesView 183 k / 39 (shadow 0 / 0), KaijuView 179 k / 43 (shadow 102 k / 7), IslandView 141 k / 34 (shadow 104 k / 21), FurnitureView 88 k / 38 (shadow 14 k / 16), TownView 50 k / 125 (shadow 64 k / 56), Lamps 13 k / 10 (shadow 0 / 0), AnimalsView 11 k / 4 (shadow 0 / 0), Fx 1 k / 8 (shadow 528 / 4) |
| street, night, rain | CrowdView 244 k / 16 (shadow 85 k / 24), PlantsView 232 k / 23 (shadow 50 k / 12), SeaView 215 k / 5 (shadow 0 / 0), IslesView 160 k / 39 (shadow 0 / 0), IslandView 139 k / 38 (shadow 99 k / 19), TownView 102 k / 136 (shadow 45 k / 60), FurnitureView 61 k / 32 (shadow 13 k / 12), KaijuView 53 k / 25 (shadow 22 k / 3), AnimalsView 22 k / 8 (shadow 2 k / 4), Lamps 17 k / 18 (shadow 0 / 0), Fx 242 / 6 (shadow 192 / 4) |
| battle, everything, R 14 | PlantsView 279 k / 28 (shadow 80 k / 16), IslesView 214 k / 43 (shadow 0 / 0), KaijuView 209 k / 53 (shadow 137 k / 11), IslandView 175 k / 37 (shadow 87 k / 20), CrowdView 166 k / -52 (shadow 41 k / 20), SeaView 162 k / 4 (shadow 0 / 0), HouseView 79 k / 67 (shadow 32 k / 118), FurnitureView 78 k / 34 (shadow 14 k / 12), DebrisView 23 k / 5 (shadow 18 k / 4), ArmyView 18 k / 19 (shadow 13 k / 8), Lamps 15 k / 20 (shadow 0 / 0), AnimalsView 7 k / 4 (shadow 0 / 0), Fx 5 k / 8 (shadow 4 k / 4), TownView -91190 / 42 (shadow 54 k / 40) |
| over the town, R 30 | IslesView 288 k / 59 (shadow 80 k / 4), PlantsView 271 k / 25 (shadow 67 k / 12), IslandView 217 k / 54 (shadow 78 k / 18), SeaView 215 k / 5 (shadow 0 / 0), CrowdView 207 k / 9 (shadow 0 / 0), TownView 157 k / 55 (shadow 34 k / 4), KaijuView 109 k / 26 (shadow 50 k / 4), FurnitureView 41 k / 6 (shadow 0 / 0), Lamps 15 k / 22 (shadow 0 / 0), HouseView 6 k / 4 (shadow 256 / 2), Fx 244 / 6 (shadow 192 / 4) |
| over the town, R 60 | PlantsView 315 k / 51 (shadow 96 k / 28), IslesView 301 k / 87 (shadow 87 k / 28), IslandView 234 k / 67 (shadow 52 k / 21), SeaView 215 k / 5 (shadow 0 / 0), TownView 125 k / 42 (shadow 25 k / 3), KaijuView 109 k / 26 (shadow 50 k / 4), CrowdView 57 k / 9 (shadow 0 / 0), HouseView 5 k / 10 (shadow 640 / 4), Lamps 3 k / 10 (shadow 0 / 0) |
| across the sea, R 60 | IslesView 279 k / 71 (shadow 80 k / 8), PlantsView 255 k / 35 (shadow 50 k / 16), IslandView 245 k / 50 (shadow 85 k / 19), CrowdView 192 k / 13 (shadow 2 k / 4), SeaView 162 k / 4 (shadow 0 / 0), TownView 117 k / 47 (shadow 31 k / 12), KaijuView 109 k / 26 (shadow 50 k / 4), HouseView 107 k / 66 (shadow 18 k / 44), FurnitureView 38 k / 10 (shadow 0 / 0), Lamps 16 k / 17 (shadow 0 / 0) |
| across the sea, R 100 | PlantsView 282 k / 31 (shadow 66 k / 12), IslesView 276 k / 72 (shadow 80 k / 8), IslandView 268 k / 62 (shadow 81 k / 24), SeaView 162 k / 4 (shadow 0 / 0), HouseView 154 k / 106 (shadow 13 k / 62), CrowdView 118 k / 9 (shadow 0 / 0), KaijuView 109 k / 26 (shadow 50 k / 4), TownView 105 k / 33 (shadow 33 k / 4), FurnitureView 23 k / 2 (shadow 0 / 0), Lamps 6 k / 15 (shadow 0 / 0) |
| across the sea, R 150 | IslesView 326 k / 113 (shadow 97 k / 33), PlantsView 272 k / 40 (shadow 53 k / 20), IslandView 253 k / 61 (shadow 74 k / 23), SeaView 162 k / 4 (shadow 0 / 0), TownView 143 k / 43 (shadow 35 k / 4), KaijuView 109 k / 26 (shadow 50 k / 4), HouseView 45 k / 80 (shadow 6 k / 34), CrowdView 31 k / 6 (shadow 0 / 0), Lamps 3 k / 8 (shadow 0 / 0) |

Work of our own code in one picture, milliseconds, on the test machine with drawing off (garbage: of the main thread; the last column: collections of generation 0/1/2 in the time played):

| place | mean | median | 99 % | longest | garbage | collections |
|---|---|---|---|---|---|---|
| beach, R 0.4 | 5.42 | 5.25 | 7.34 | 28.6 | 0.9 KB | 0/0/0 |
| street, R 0.8 | 4.76 | 4.62 | 5.98 | 34.1 | 0.9 KB | 0/0/0 |
| street, R 3 | 5.89 | 5.38 | 18.47 | 31.0 | 1.2 KB | 0/0/0 |
| street, R 8 | 5.59 | 5.33 | 25.64 | 28.5 | 4.4 KB | 0/0/0 |
| over the town, R 20 | 6.50 | 5.72 | 26.12 | 44.7 | 21.6 KB | 0/0/0 |
| isles, R 100 | 8.37 | 5.87 | 40.32 | 68.2 | 50.9 KB | 2/2/1 |
| under water, R 3 | 5.25 | 4.91 | 24.77 | 29.2 | 1.0 KB | 0/0/0 |
| fight with ray, R 8 | 5.82 | 5.54 | 25.74 | 26.8 | 2.7 KB | 0/0/0 |
| street, night, rain | 5.99 | 5.32 | 26.44 | 29.7 | 2.6 KB | 0/0/0 |
| battle, everything, R 14 | 8.27 | 7.38 | 29.96 | 65.6 | 8.6 KB | 3/3/1 |
| over the town, R 30 | 6.93 | 5.84 | 29.00 | 43.6 | 24.0 KB | 1/1/1 |
| over the town, R 60 | 9.09 | 6.62 | 36.43 | 61.1 | 19.1 KB | 1/1/1 |
| across the sea, R 60 | 5.21 | 4.98 | 8.67 | 33.0 | 3.9 KB | 0/0/0 |
| across the sea, R 100 | 5.60 | 5.33 | 8.68 | 32.1 | 2.9 KB | 0/0/0 |
| across the sea, R 150 | 4.36 | 4.15 | 5.98 | 25.2 | 1.0 KB | 0/0/0 |

By part:

| place | parts |
|---|---|
| beach, R 0.4 | people and cars 1.490 (worst 2.27, 0.1 KB), rules 1.355 (worst 1.96, 0.0 KB), rules: Crowd 1.246 (worst 1.82, 0.0 KB), sea 0.753 (worst 1.12, 0.0 KB), under water, reef, drift 0.623 (worst 19.76, 0.0 KB), plants 0.616 (worst 21.71, 0.0 KB), isles 0.281 (worst 22.50, 0.0 KB), town, houses 0.129 (worst 0.21, 0.0 KB), monsters 0.085 (worst 0.17, 0.4 KB) |
| street, R 0.8 | people and cars 2.030 (worst 30.32, 0.1 KB), rules 1.001 (worst 1.57, 0.0 KB), rules: Crowd 0.890 (worst 1.40, 0.0 KB), sea 0.747 (worst 1.17, 0.0 KB), plants 0.311 (worst 0.62, 0.0 KB), isles 0.238 (worst 2.37, 0.0 KB), town, houses 0.159 (worst 0.60, 0.0 KB), under water, reef, drift 0.106 (worst 0.29, 0.0 KB), monsters 0.087 (worst 0.14, 0.4 KB) |
| street, R 3 | people and cars 2.014 (worst 25.48, 0.4 KB), rules 1.454 (worst 2.37, 0.0 KB), rules: Crowd 1.340 (worst 2.27, 0.0 KB), sea 0.820 (worst 10.85, 0.0 KB), plants 0.504 (worst 24.14, 0.0 KB), effects 0.327 (worst 24.12, 0.1 KB), isles 0.260 (worst 1.98, 0.0 KB), town, houses 0.228 (worst 1.47, 0.0 KB), under water, reef, drift 0.123 (worst 0.34, 0.0 KB) |
| street, R 8 | people and cars 2.046 (worst 24.94, 0.1 KB), rules 1.351 (worst 1.87, 0.1 KB), rules: Crowd 1.235 (worst 1.71, 0.0 KB), sea 0.743 (worst 1.44, 0.0 KB), plants 0.414 (worst 20.87, 0.0 KB), effects 0.313 (worst 1.82, 0.1 KB), isles 0.253 (worst 1.26, 0.0 KB), town, houses 0.220 (worst 1.45, 3.3 KB), under water, reef, drift 0.097 (worst 0.26, 0.0 KB) |
| over the town, R 20 | people and cars 2.059 (worst 34.91, 0.1 KB), rules 1.580 (worst 6.37, 0.3 KB), rules: Crowd 1.415 (worst 6.02, 0.0 KB), sea 0.855 (worst 8.76, 0.0 KB), plants 0.536 (worst 2.77, 0.0 KB), effects 0.509 (worst 39.08, 0.1 KB), town, houses 0.337 (worst 5.92, 20.1 KB), isles 0.333 (worst 5.34, 0.0 KB), monsters 0.117 (worst 1.40, 0.4 KB) |
| isles, R 100 | rules 2.729 (worst 20.25, 24.4 KB), rules: Crowd 1.813 (worst 18.44, 0.0 KB), people and cars 1.587 (worst 27.97, 0.1 KB), sea 1.131 (worst 56.64, 0.0 KB), plants 0.725 (worst 9.55, 0.0 KB), effects 0.702 (worst 36.85, 0.1 KB), isles 0.630 (worst 40.26, 0.0 KB), town, houses 0.498 (worst 14.93, 25.4 KB), rules: Breaking 0.414 (worst 9.78, 24.4 KB) |
| under water, R 3 | people and cars 1.364 (worst 25.05, 0.1 KB), rules 0.998 (worst 1.68, 0.0 KB), sea 0.881 (worst 21.06, 0.0 KB), rules: Crowd 0.874 (worst 1.51, 0.0 KB), under water, reef, drift 0.842 (worst 20.68, 0.1 KB), plants 0.427 (worst 0.95, 0.0 KB), isles 0.235 (worst 0.40, 0.0 KB), effects 0.179 (worst 21.35, 0.1 KB), town, houses 0.165 (worst 0.33, 0.0 KB) |
| fight with ray, R 8 | people and cars 1.835 (worst 23.05, 0.1 KB), rules 1.387 (worst 2.06, 0.0 KB), rules: Crowd 1.262 (worst 1.87, 0.0 KB), sea 0.730 (worst 1.30, 0.0 KB), effects 0.574 (worst 21.52, 0.8 KB), plants 0.525 (worst 21.30, 0.0 KB), isles 0.246 (worst 1.41, 0.0 KB), town, houses 0.202 (worst 0.33, 0.0 KB), monsters 0.145 (worst 0.39, 0.7 KB) |
| street, night, rain | people and cars 2.051 (worst 25.15, 0.1 KB), rules 1.452 (worst 3.10, 0.0 KB), rules: Crowd 1.334 (worst 2.94, 0.0 KB), sea 0.822 (worst 1.41, 0.0 KB), plants 0.419 (worst 1.14, 0.0 KB), effects 0.416 (worst 23.88, 0.1 KB), isles 0.264 (worst 0.78, 0.0 KB), town, houses 0.226 (worst 0.67, 1.7 KB), under water, reef, drift 0.131 (worst 0.67, 0.0 KB) |
| battle, everything, R 14 | rules 2.000 (worst 18.18, 0.4 KB), people and cars 1.927 (worst 26.96, 0.2 KB), rules: Crowd 1.631 (worst 17.77, 0.0 KB), effects 1.601 (worst 31.33, 1.5 KB), sea 0.945 (worst 31.68, 0.0 KB), plants 0.498 (worst 25.23, 0.0 KB), town, houses 0.397 (worst 6.08, 0.4 KB), isles 0.366 (worst 12.58, 0.0 KB), monsters 0.259 (worst 4.83, 0.8 KB) |
| over the town, R 30 | people and cars 1.965 (worst 39.38, 0.1 KB), rules 1.826 (worst 16.91, 0.5 KB), rules: Crowd 1.567 (worst 9.60, 0.0 KB), sea 0.870 (worst 9.41, 0.0 KB), plants 0.657 (worst 35.46, 0.0 KB), effects 0.518 (worst 23.92, 0.1 KB), isles 0.404 (worst 5.46, 0.0 KB), town, houses 0.379 (worst 6.93, 21.9 KB), rules: Breaking 0.130 (worst 15.18, 0.5 KB) |
| over the town, R 60 | rules 2.621 (worst 38.20, 2.7 KB), people and cars 2.083 (worst 15.33, 0.1 KB), rules: Crowd 1.986 (worst 13.60, 0.0 KB), sea 1.269 (worst 14.42, 0.0 KB), plants 1.046 (worst 24.58, 0.0 KB), isles 0.747 (worst 46.23, 0.0 KB), town, houses 0.635 (worst 12.27, 15.3 KB), rules: Breaking 0.345 (worst 36.39, 2.7 KB), effects 0.246 (worst 8.68, 0.1 KB) |
| across the sea, R 60 | rules 1.523 (worst 2.35, 2.8 KB), people and cars 1.445 (worst 24.24, 0.1 KB), rules: Crowd 1.277 (worst 1.89, 0.0 KB), sea 0.780 (worst 28.32, 0.0 KB), plants 0.551 (worst 22.83, 0.0 KB), town, houses 0.239 (worst 0.45, 0.0 KB), isles 0.236 (worst 0.88, 0.0 KB), effects 0.200 (worst 0.79, 0.1 KB), under water, reef, drift 0.096 (worst 0.82, 0.0 KB) |
| across the sea, R 100 | rules 1.791 (worst 2.94, 1.8 KB), people and cars 1.358 (worst 2.26, 0.1 KB), rules: Crowd 1.353 (worst 2.31, 0.0 KB), sea 0.895 (worst 25.21, 0.0 KB), plants 0.483 (worst 1.18, 0.0 KB), isles 0.315 (worst 19.30, 0.0 KB), effects 0.245 (worst 23.78, 0.1 KB), town, houses 0.237 (worst 0.73, 0.0 KB), rules: SeaLife 0.234 (worst 0.67, 0.0 KB) |
| across the sea, R 150 | rules 1.430 (worst 2.11, 0.0 KB), rules: Crowd 1.007 (worst 1.57, 0.0 KB), people and cars 0.917 (worst 1.53, 0.1 KB), sea 0.749 (worst 2.22, 0.0 KB), plants 0.398 (worst 0.71, 0.0 KB), isles 0.285 (worst 9.23, 0.0 KB), rules: SeaLife 0.224 (worst 0.41, 0.0 KB), town, houses 0.206 (worst 0.32, 0.0 KB), rules: Scurry 0.140 (worst 0.34, 0.0 KB) |
<!-- /measured -->

### Before and after, 2026-12-24 (real High, level read back; software card, so only counts, never frame rates)

| place | before | after | where the first number is from |
|---|---|---|---|
| street, R 3 | 2.22 M / 729 | 1.31 M / 356 | 7b115f25 |
| street, R 8 | 2.16 M / 718 | 1.47 M / 380 | city lane, 052cba3b |
| over the town, R 20 | 2.49 M / 581 | 1.53 M / 297 | speed test, 7b115f25 |
| over the town, R 60 | 1.99 M / 366 | 1.36 M / 311 | 7d886ab8, when a part of the savings was in already |
| across the sea, R 100 | 2.46 M / 472 | 1.52 M / 365 | as above |
| battle, R 14 | 2.88 M / 594 | 1.82 M / 571 | 6492e083 (stability lane, earlier: 2.94 M / 1029) |

Other lanes' work is in these differences too. The other places have no valid number from before. The battle row is from the run just before f6012fe3, with the same drawing.

Still over 400 calls: battle 571, beach 417, street R 0.8 403, rain 403.
- Battle: 118 of the 571 calls were the shadows of about 30 torn houses. The city lane has joined them since (HouseView.Together) and measured 486 calls, 2.14 million triangles, at 960x540 and without the savings of f6012fe3. Both together have not been measured.
- Beach: the houses are 187 calls in pieces of 200 m. From above they are one herd a kind already; low down that would take away the hiding of whole pieces behind houses.

