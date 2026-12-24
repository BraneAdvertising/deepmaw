# The processor's side of the port, measured in whole matches (speed lane)

Two tools; the card's side is `tools/port/budget.sh` (ultra lane).
- `dotnet run -c Release --project godot/test/perf` : the rules without the engine, system by system, five matches, PASS / FAIL, about 15 s. One match cold: `-- --mode=free --r=8 --minutes=3`, with the rehearsal: add `--rehearse`.
- `bash tools/port/match.sh free:0.4 free:8 duel:5` : the whole game without a window, every view timed with `Lap` (`Lap.Mark("name")` after a part), and what the longest pictures did.

**What the numbers mean.** Measured on a 4-core cloud machine without a graphics card. Good anywhere: ranking, garbage, which part made a long picture. Only for old against new on one machine: the milliseconds. Not in them: the engine's own work for the card, uploads, drawing. Two matches run at the same time in match.sh, so single long pictures can come from the machine: believe one only if it comes back.

## Rules alone (seed 7, warm)
| match | middle ms a step | 99 % | longest, 3 runs |
|---|---|---|---|
| free, R 0.4 | 0.22 to 0.23 | 0.34 to 0.44 | 2.2 to 2.9 |
| free, R 8 | 0.21 to 0.23 | 0.35 to 0.45 | 1.0 to 3.5 |
| free, R 40 | 0.22 to 0.26 | 0.32 to 0.45 | 0.7 |
| duel, R 5 | 0.20 to 0.23 | 0.28 to 0.40 | 1.1 to 1.5 |
| feast, R 1 | 0.20 to 0.21 | 0.30 to 0.35 | 0.7 to 1.8 |

Garbage 0.1 to 0.3 KB a second, no collection. The crowd (2400 people, 260 cars) is about 95 % of it, everything else together about 0.01 to 0.03 ms. Nothing here is worth cutting. (Table from before falling houses came in; with them: middle 0.24 to 0.27 ms, longest 0.6 to 2.1, garbage up to 210 KB a second.)

## Everything together, with falling houses (Free Play from R 8, 60 s, project folder, one match at a time)
Middle 1.1 ms a picture, 99 % 1.9, longest 7.1, 3 of 3600 pictures over 4 ms, garbage 263 KB a second, 1 collection.
The web version needs 22 to 36 ms of script on the owner's PC. Other machine, and that figure contains three.js' work for the card: not like for like.

Most expensive now, for each lane:
| part | ms a picture | longest | garbage KB/s | lane |
|---|---|---|---|---|
| rules (mostly the crowd) | 0.34 | 3.5 | 84, from broken houses | core, city |
| sea (SeaView, SeaWake) | 0.20 | 3.0 | 0 | sea |
| people and cars (CrowdView, Herd) | 0.20 | 0.5 | 0 | ultra |
| plants (PlantsView, Herd) | 0.14 | 0.5 | 0 | ultra |
| effects (Fx) | 0.10 | 1.2 | 0 | fx |
| monsters (KaijuView) | 0.07 | 0.6 | 0 | kaiju |
| isles, under water, reef | 0.06 | 1.5 | 0 | sea, scale |
| town, houses (HouseView, dust) | 0.03 | 1.6 | 151 | city |

Nothing here is worth more work before the card's side is known on a real PC. When houses fall, single parts take about 4 ms now and then, each time another one: probably the worker threads crowding this machine's four cores (not proven).

## What was cut
1. **The exported game ran its rules unoptimised.** .NET optimizes only a configuration called "Release"; the engine exports as "ExportRelease", so core/Core.csproj was built like a debug version in every game handed out so far. One line in Core.csproj. Any further plain .NET project the game refers to needs the same line.
2. **First times.** .NET translates a method when it first runs: 15 to 30 ms for the first step, up to 11 ms for later firsts. `core/Sim/Rehearsal.cs` plays two short hidden matches on another thread while the world loads (1.4 s of background work): longest step of the rules afterwards 1.4 to 4.4 ms (six runs). Off with `--norehearsal`.
3. **Names.** `SetShaderParameter("wind", v)` makes a new StringName each time, about 70 000 a minute; that fits single pictures of 9 to 13 ms which came with 3 to 5 MB of garbage at once and went away with the names (that it is the engine's list of live objects growing is an inference). Use `Names.Of("wind")` (game/Look/Names.cs) for everything set in every picture.
4. **Broken houses.** HouseView packed each new mesh on the main thread (up to 9 ms) into new arrays large enough to start a full collection. Both now happen on the worker thread, with arrays that are lent and taken back. Same match, loops still swapped in both: pictures over 4 ms 234 -> 21 to 34 of 3600, 99 % 5.5 -> 2.6 to 3.6 ms, houses 0.40 -> 0.04 ms, full collections 17 -> 1 a minute. Same instant with a torn house drawn by old and new code: mean difference 1.1 of 255; two runs of the old code differ by 15.
5. **Loops** are translated for good when they first run (`TieredCompilationQuickJitForLoops=false` in DEEPMAW.csproj), instead of being swapped once in the middle of a match. Three pairs in the exported game: longest 7.0 to 8.9 -> 3.1 to 4.1 ms, middle 0.69 -> 0.85 to 0.99. Taken because a stutter is felt and 0.2 ms are not. It works only in the exported game; match.sh sets the same thing for the project folder. (Exported figures are from before falling houses came in.)

## Mistakes to avoid
- A 20 ms step showed up in every first measurement: it was the measuring loop itself being swapped. Such loops carry `[MethodImpl(AggressiveOptimization)]`.
- `dotnet build` makes a debug build in which the rules cost twice as much; match.sh builds with `-p:Optimize=true`.
- What the project folder shows is not what players get: measure once in the exported game (it refuses a scene path and leaves demo/ out, so a throwaway build needs the scene copied to game/ and set as main scene).

## Not measured
Uploads and drawing, a real PC, Windows, the exported game with falling houses, Story and Survival, more than 76 s with the views, growing from the city into the isles with the views.
