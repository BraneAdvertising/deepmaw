# DEEPMAW on a real engine: decisions, first goal, who owns what

The owner (2026-12-24): "I think it's time we ported this over to a more scalable, reliable platform. My friend recommended Unity but I'm not sure. I want to be able to run this with great graphics despite my system limitations if possible." The final word on the engine is the owner's. Until then we build the first goal in Godot, with the rules of the game in plain C# that would also run in Unity.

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
7. Assets: only our own from this repo (`kaiju/`, `snd/`, `docs/art`) or made here. Nothing bought, nothing downloaded without a clear free licence written down in godot/LICENSES.md.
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
