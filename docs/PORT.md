# DEEPMAW on a real engine: decisions, first goal, who owns what

The owner (2026-12-24): "I think it's time we ported this over to a more scalable, reliable platform. My friend recommended Unity but I'm not sure. I want to be able to run this with great graphics despite my system limitations if possible." DECIDED by the owner on 2026-12-24: "unless you find a better alternative, I'm good with Godot and Blender. You can also lean on open source SFX for things that are lacking." The web version gets repairs only.

## Why
- Owner's record (docs/FEEDBACK34.md): 22 to 36 ms of JavaScript per frame on one thread, budget 16.7 ms; seven steps down in graphics did not help. GTX 1660 SUPER, 6 GB, 12 cores. A page has one thread for simulation AND for handing work to the card.
- 512 files at most per published page, no control over compiling shaders, 1 GB of memory at R 50.

## Why Godot 4.8 with C# (measured in our cloud machines on 2026-12-24)
- Free, open source, no account, no sign-in: every session can install, run, draw and build. Godot drew DEEPMAW's GLB with 4000 towers, shadows, occlusion and fog on a software card; a C# project was built and exported as a Windows .exe on Linux in under 10 s.
- Unity Personal has to be activated by signing in through Unity Hub; its manual names no command-line way (docs.unity3d.com/Manual/ManagingYourUnityLicense.html). Our sessions could not run it.
- Known price: C# projects cannot run in a web browser. The web version stays as it is and gets repairs only.

## First goal ("slice"): one complete piece that beats the web version on the owner's computer
The first island, day, sunset, night and rain. DEEPMAW hatches on the beach and grows from R 0.4 to R 60: walk, swim, eat people, cars, trees and buildings, bite, tail sweep, heat ray with levels 1 to 3; police and army; one rival (GORMAUL). Buildings break floor by floor. 60 frames per second at 1640 x 923 on a GTX 1660 SUPER, 3 GB of video memory at most, no stall over 50 ms in play. Numbers we cannot measure here (real card) are measured by the owner with a built-in speed test.

## Rules
1. Everything of the port lives in the folder `godot/` (and `tools/port`). Each lane pushes only to the branch its session has had all along (table) and works in its own folders; the lead merges them into `port/next`. Merge port/next into yours often.
2. `godot/core/`: plain C#, no `using Godot`, System.Numerics only. All rules, numbers, AI, damage, growth, story. Fixed step 60 Hz, seeded random, no allocation per step in hot paths, data in arrays (struct of arrays), work split with Parallel where it is safe. `godot/game/`: the thin Godot side that draws and plays what core says.
3. Units, sizes, names and numbers are those of the web version (metres, R, tiers), so tuning carries over. When you port a rule, name the js file and line in a comment. Port what a function is FOR, in readable lines; do not transliterate the long lines, and do not carry over workarounds for the browser.
4. Many things: MultiMesh / RenderingServer with distance bands, never one node per person, car or window. Use what the engine has (occlusion culling, LOD, FSR upscaling, volumetric fog, decals, GPU particles, Jolt physics for a limited number of large pieces) before writing our own.
5. Every shader and particle effect is drawn once during loading (pipeline precompilation), never first in play.
6. Quality levels are data in one file and can be switched in play without a hitch. High is the level for a GTX 1660 SUPER.
7. DO NOT BUILD FROM SCRATCH WHAT GOOD FREE WORK ALREADY GIVES US (the owner's explicit wish). Look first, build only what is missing or what makes DEEPMAW special. Code: MIT, BSD, Apache-2.0, zlib, CC0. Assets: CC0 first, CC-BY when it is clearly better (credit goes into the game's credits). Never NonCommercial, NoDerivatives, ShareAlike, GPL, "editorial", "personal use", or anything without a licence you have read at its source. Nothing that costs money, needs an account, a key or credits. Write every item into `godot/LICENSES.md` BEFORE it is committed: name, author, link, licence, version or date, files, what we changed; copy the licence text beside code. Read downloaded code before it runs (no network access, no install scripts, no hidden binaries without a public source); unpack archives into a new empty folder. Keep only the files we use, sized for the budget. All of it has to look like ONE game: same scale, same light, same texture density.
8. Each lane has a small scene of its own, `godot/demo/<lane>.tscn`, that runs alone, takes pictures (`-- --shot=<file>`) and prints numbers. Never wait for another lane: use a stand-in.
9. Tests: `dotnet test` style checks for core without the engine, plus demo pictures looked at by eye. Say what was not verified. Log in docs/AI_LOG.md, pictures in docs/art/port/ (JPEG, at most 400 KB).
10. No recreations of existing games or characters. No model names of AI in code or commits. Push after each change, only to your own branch.

## Lanes
| lane | branch | owns | job |
|---|---|---|---|
| core | h33/pc | project.godot, csproj, godot/core/{Sim,World,Monster,Food}, godot/game/{Main,Camera,Input}, export, tools/port | skeleton within the first half hour: loop, growth, eating, walking, camera, input (mouse, keys, gamepad), settings, speed test, Windows build |
| city | h33/build | godot/core/City, godot/game/City, shaders/city | the island, streets, buildings with floors and rooms, breaking apart, rubble, trees, props; web: js/city.js, kinds*.js, destroy.js, entities.js |
| look | h33/sky | godot/game/Look, shaders/look, quality levels | sun, sky, clouds, rain, night, fog, exposure, glow, materials for wet and dry ground, sharp picture; the look of the whole |
| kaiju | h33/anim | godot/game/Kaiju, godot/core/Body | the four GLB monsters, walk, swim, bite, roar, tail sweep, heavy feet, body parts that come off and grow back, wounds |
| sea | h33/nature | godot/game/Sea, shaders/sea | ocean, shore, waves on the beach, wet sand, under water, splashes |
| fight | h33/fight | godot/core/{Combat,Ai}, godot/game/Fx | bites, holds, health, heat ray, explosions, fire, police and army, the rival's behaviour |

## Difficulty: numbers to carry over (web version, measured with a bot on 2026-12-24; table in docs/PLAYTEST.md)
Source: js/story_diff.js `SDIFF`, js/story_late.js `pace`. A new engine changes how a fight goes, so take these as the start and measure again; the targets are what counts.

| | Easy | Normal | Hard |
|---|---|---|---|
| damage the hero takes, everywhere | x 0.6 | x 1 | x 1.3 |
| rivals' AI on the ladder easy, normal, hard, brutal | one step down | as the chapter says | one step up |
| chapters 9 to 11: above this many times the hero's size a rival hardly grows | 1.05 | 1.22 | 1.7 |
| FERROX (ch. 8): its heat ray / its blows, on top of the first row | 0.35 / 0.8 | 1.45 / 1.45 | 1.45 / 1.45 |
| FERROX: effect of the hero's blows on it | 1.35 | 0.84 | 0.78 |
| FERROX: AI, temper | normal, 0.5 | hard, 0.9 | brutal, 0.95 |
| the hero's knock-down at which the fight is lost | 6 | 3 | 3 |
| FERROX fight won by the bot | 3 of 3 | 6 of 8 | 5 of 13 |
| target | almost always | 60 to 70 %, 2 to 4 minutes | rarely |

Rivals' size at the start, times the hero's: ch. 9 GORMAUL 0.82, SKRITCH 0.79; ch. 10 and 11 0.9 and 0.9; ch. 12 0.9; ch. 13 0.74. Two rules that came out of play: (1) nobody eats while an introduction runs, on every showing, the retry included; (2) a monster set down in a world stands at least `minGap` away (js/apart.js: 8 x (R1 + R2) + 25 m in the city, 10 x (R1 + R2) in the larger worlds).
Known weakness, do not copy: outside chapter 8 the levels differ in health lost, not in chapters lost.

## Free sources checked from our machines on 2026-12-24
| what | where | licence | state |
|---|---|---|---|
| photographed surfaces, skies, props (877 textures, 522 models) | polyhaven.com, api.polyhaven.com | CC0 | download works |
| surfaces, whole facades | ambientcg.com (api/v2) | CC0 | download works |
| low-detail models | quaternius.com | CC0 by its own page, check per pack | reachable |
| people | makehumancommunity.org (exported characters CC0, check) | see site | reachable |
| models, textures, sounds of many authors | opengameart.org | per item, filter CC0 / CC-BY | reachable |
| sounds | freesound.org (originals need an account: use only what is offered without one, and only if its terms allow it), data sets on huggingface.co | per item | reachable |
| ocean, waves by spectrum on the card | github.com/2Retr0/GodotOceanWaves | MIT (read) | reachable |
| terrain | github.com/TokisanGames/Terrain3D | MIT (reported) | reachable |
| sky, clouds | Sky3D (TokisanGames), "Clouds for Little Planets" (Godot asset library 5396) | MIT (reported) | check |
| breaking things | Destronoi, Voxel Destruction, Destruction (Godot asset library), github.com/Jummit/godot-destruction-plugin | MIT | check on 4.8 |
| rooms behind windows | interior mapping shader in the Godot asset library | MIT (reported) | check |
| modelling, sculpting, baking, rigging | Blender as a Python module: pip install bpy==5.3.1 (Python 3.13) | GPL tool, what it makes is ours | installs from PyPI |
Not reachable from here: kenney.nl, poly.pizza, sonniss.com. Claude's "3D Builds" makes CAD parts for real objects (STEP, STL, 3MF: no textures, no skeleton, not meant for game art), so it is not used.

## The skeleton (STEP A, runs since 2026-12-24 05:25 UTC)
`bash tools/port/setup.sh; . ~/.dmport/env.sh; dotnet build godot/DEEPMAW.csproj; $GODOT --path godot --import` (once), then
- rules without the engine: `dotnet run --project godot/test` (prints PASS / FAIL),
- a picture: `bash tools/port/shot.sh out.png --r=8 --after=4 --bot --hour=17` (25 to 40 s; plays ahead without drawing, then draws the last frames), your own scene with `SCENE=res://demo/x.tscn`.
- If Godot says "VK_KHR_xlib_surface not found", or "switching to OpenGL", the pictures are NOT from the real renderer: run setup.sh again (it now installs Mesa's software card, apt package mesa-vulkan-drivers). Pictures must say "Vulkan ... Forward+".

How it hangs together: `core/Sim/World.cs` holds everything of a match and steps at 60 Hz; add yours with `World.Systems.Add(ISystem)`. Bodies of the city: `World.Obstacles` (IObstacles). Things to eat: `Food` (arrays plus a grid). What happened: `World.Events`, read by the views, cleared each frame. `Monster.In` (Command) is all a player, a computer or a guest can do. `game/Main.cs` wires views; each view gets `Blend` to stand between two steps. The stand-ins to replace: LookStandIn (look), SeaView and shaders/sea_standin (sea), IslandView, FoodView, Scatter (city, street), KaijuView (kaiju). Keep their constructor shape or change Main.cs in one line and say so.

**Checks**: one file per lane beside `godot/test/Program.cs`: a static class with a name ending in `Checks` and `public static void Run()`; it is found by itself. Do not edit `Program.cs`. Slow or separate sets get a folder with a project of their own.

## The town in the game (core lane, 2026-12-24)
- `Populate.Town(world)` (core/World/Populate.cs) fills a match with the real town; `Scatter.Fill` is the old stand-in and stays only for Survival and the online scene.
- `core/City/Town.cs`: the plan. `World.Town.Buildings[i]` (place, size, Shape, Skin, Seed, Down), `Near(x, z, r, span)` = houses near a point without garbage, `Paved`, `Meadow` (may grass stand here), `Solid / Blocks / House` (= Modes.ICover), walls and roofs for every body (World.Obstacles). Storeys are 3.5 m high, windows every 2.5 to 3.4 m.
- `core/City/TownFall.cs`: stop-gap, a house up to 1.25 R comes down whole and feeds a little (EventKind.Break, Target = house). The buildings lane replaces it. `TownView.Show(house, false)` hides one house so that somebody else can draw it.
- **Towns on the far islands** (city lane): `core/City/FarPlan.cs`, one for each island with a town: `World.Isles.All[i].Plan` (null elsewhere). `Plan.Streets`: a list of `Street(X0, Z0, X1, Z1, Half)`, metres from the middle of the island (add `Isle.X`, `Isle.Z`); a piece runs from one crossing to the next, 66 m; `Half` 4 = middle line to kerb, one lane each way, then pavement up to 6.4 m; the last piece may be the road to the beach (`Half` 3.6, no pavement). `Plan.Of(x, z)`: 0 nothing, 1 houses, 2 park, 3 square. `Plan.Harbour`, `Plan.Moored`: quays and ships. Ground: `World.Island.HeightAt`. The houses are `World.Town.Buildings` from `Town.Here` on, in blocks (`Town.FarBlocks`, `core/City/FarHouses.cs`); rubble as at home (`World.Breaking.Mounds`). Seen in `game/City/FarTownView.cs`, painted by `shaders/scale/isle.gdshader`.
- **Doors** of the first town: `Town.Doors`, `Town.Open(door)` (`core/City/Doors.cs`).
- `core/Street/Crowd.cs`: 2400 people and 260 cars as entries of World.Food. 0.2 ms a step, no garbage.
- `game/World/Stage.cs`: everything of the world that is not a kaiju, the sea or the interface. Main makes one. Distances come from `game/Look/Quality.cs` (graphics lane).
- `Main`: `--at=x,z --yaw= --pitch= --quality= --play=seconds` for tests. A plain start draws everything once at every level behind a dark sheet.
- The game for Windows: `bash tools/port/game.sh`.

**Quitting and background work (project.godot, `threading/worker_pool/low_priority_thread_ratio=0.75`): do not remove.** The engine's default gives background work 30 % of its threads, one on a 4-core computer; with enough different materials that one waits for itself and the game never closes.

**Who sets what in the picture:** `Look/Quality.cs` alone sets the window's resolution and upscaling, shadow map, shadow splits, and which effects are on. `Look/Look.cs` sets sun, sky, air, tones, rain, wetness, lamps, and follows Quality's level (`SkyLevels.cs`). `Stage.Draw` calls `Look.Fit` for the reach of shadows and haze. Keep `LightAngularDistance` at 0: a wide sun shows as dots with the cheap shadow filter.

## The Mac file (tools/port/mac.sh)
`bash tools/port/setup.sh templates mac` once, then `bash tools/port/mac.sh`: godot/out/mac/DEEPMAW-mac.zip, about 372 MB, about two minutes on 4 cores. No Mac, no Apple account, no cost.
- One app for Apple's and Intel's processors. Godot exports the Intel half; the arm64 engine from the template is joined to it and .NET for arm64 is published beside it, because Godot refuses an arm64 export without a second copy of 457 pictures in ETC2/ASTC. The Mac reads BC7 and S3TC on both kinds of processor: the engine asks the card (supportsBCTextureCompression) and unpacks them itself if not.
- Signed ad hoc with rcodesign (free, MPL-2.0, only a tool), without Apple's hardened runtime, with the rights .NET needs. Not notarized: the player has to allow the first start in System Settings (pack/README-mac.txt).
- The renderer is Metal on Apple's processors, Vulkan through MoltenVK on Intel's (the engine's own choice). The translated shaders are not in this file: translating for Metal needs Apple's tools, so the first start is longer.
- Save folder: ~/Library/Application Support/DEEPMAW-game. Needs macOS 14: that is what .NET 10 supports; the libraries themselves would allow 13 (arm64) and 12 (Intel).
- Together, Mac with Windows: the core has its own sine, power and so on and no fused multiply-add. godot/test/same for arm64 under qemu (one processor, TieredCompilation=0): all eight sums, up to 120 s of a duel, bit for bit the stored ones. More under "Windows with a Mac" below.
- `tools/port/mac_check.py` checks structure, processors, signatures, seal, plist. Never started on a real Mac.

## Windows with a Mac (ARM), one match
No Mac was at hand. This is what the code, an emulated ARM processor and a processor without its special instructions tell.

**What host and guest each work out for themselves and expect to be equal:** the island, the town, trees, street furniture and crowds from the seed; the falling of houses after the host's word of a blow (which rooms hold, what falls, heaps, where lumps lie); people and cars between two words of the host; the own body between two snapshots (only a guess, the host sets it right); a made thing from its words and seed; ships, weather and hour from the clock; islands and lands of the later sizes. The host compares the rooms of houses with a sum and sends the whole house when one differs. Everything else is the host's word.

| Danger | State |
|---|---|
| Sine, power, logarithm of the system differ in the last bit between Windows, Linux and macOS | the core has its own (`core/MathF.cs`), worked out from + - * /; `godot/test/same` reads the finished core and fails if the system is asked |
| Multiply and add in one step (ARM always can, old PCs cannot) | the compiler of .NET does not do it by itself; asking for it fails the same test |
| `System.Numerics`: its turns take the system's sine, some of it multiplies and adds in one step | used for poses, scenes, pictures and the host's own touch. A guest used it in one place, the rest of the lumps of a fallen house: own arithmetic since step 30. A check in `same` guards it, checks in net_test houses and hunts see that a guest works out no pose |
| Vectors of another width (`Sea/Herds.cs`) | only a comparison, the same result at any width |
| Numbers out of range made whole | .NET 9 and later cuts them off alike everywhere |
| Sorting equal keys, order of dictionaries, `Random` with a seed | managed code of the same .NET on every system; nothing in the rules uses the hash of a string |
| Language and time zone of the PC | `InvariantGlobalization`; no date in the rules |
| Upper and lower case in file names | the rules read no files, their texts lie inside the core |
| Threads | results go to fixed places or are waited for at a fixed step |
| Number of the build at the door (`NetConst.Build`) | from the text of the core's sources: the core built for osx-arm64 and for Linux carry the same. A Mac with the same version is let in |

**Measured** (`tools/port/arm.sh`): net_test as an arm64 program under qemu against Intel, line for line, with all sums, corrections and metres: 32 phrases of the maker, houses (85 lines), fights of four (97), Hunted (22), the story's first chapters for two (49), the maker (37), modes and endings (99), sizes (3): no line differs. The same on Intel without AVX and FMA (houses, fights, Hunted) and without any special instruction (houses, fights, Hunted, sizes, story). Host and guests are both in these runs, so a mixed match has the same numbers on both sides. A switch that shifts results by one last bit was not built: the functions it would shift are the core's own and equal by definition, and the runs above are real other processors' results instead of made-up ones.

**Not proven without a real Mac:** that the game starts there at all; that .NET on macOS makes the same code for ARM as on Linux (the same compiler, not tried); whether the engine sets the processor to treat the tiniest numbers as zero in the thread of the rules; the Mac's firewall and its question about the local network (without the permission the match list stays empty, and a code in the house may fail too); microphone and voices; UPnP from a Mac; speed.

## Community work first (the owner, 2026-12-24)

OWNER'S RULE, in force from now on: community work first. Before you write or rework a visual effect, look for what others have already solved, also for other engines (Unity, Unreal, three.js, plain GLSL/HLSL), and start from that instead of from nothing.
How: (1) search with neutral words (never the game's name or the owner's), at most 20 minutes, three candidates. (2) Read the LICENCE file itself. Code or assets may be ported or copied only under MIT, BSD, Apache 2.0, zlib, CC0 or public domain; CC BY for assets with credit. Never copy from GPL, NC, ND, "no licence", or Shadertoy pages without their own licence (their default is non-commercial): there only the idea and the published paper count, in your own code. (3) Compare it with ours in the running game, same view, side by side, and take the better one; saying "ours stays, because ..." with the picture is a good result too. (4) Every line that came from others: godot/LICENSES.md with author, link, licence, version, and the notice where it is asked for. (5) It must keep our rules: size from 20 cm to space, the bent world, no drawing program built in mid-play, frame budget per level.

Music and effects: the owner chose the web version's music and effects by hand and wants them in the game. They are the default; the new clips fill gaps. The owner says they may be used commercially; source and licence text of each are still to be added before a sale.
