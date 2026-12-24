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

Garbage 0.1 to 0.3 KB a second, no collection. The crowd (2400 people, 260 cars) is about 95 % of it, everything else together about 0.01 to 0.03 ms. Nothing here is worth cutting. `Breaking` (falling houses) is not in the match yet and is not measured.

## Everything together: the exported game (Linux build, no window, 60 s of Free Play from R 8)
| | before | now |
|---|---|---|
| middle of a picture | 0.86 to 1.02 ms | 0.85 to 0.99 |
| 99 % | 1.65 to 2.25 | 1.25 to 1.36 |
| longest | 6.3 to 7.1 (*) | 3.1 to 4.1 |
| rules | 0.53 to 0.66 | 0.33 to 0.38 |
| garbage | 180 KB a second (project folder) | 15 |

(*) "before" already has the rehearsal and the kept names; without the names single pictures took 9 to 13 ms (project folder).
The web version needs 22 to 36 ms of script on the owner's PC. Other machine, and that figure contains three.js' work for the card: not like for like.

Most expensive now, for each lane (run from the project folder, ms a picture):
| part | ms | lane |
|---|---|---|
| rules (95 % crowd) | 0.26 to 0.30 | core |
| sea (SeaView, SeaWake) | 0.19 to 0.24 | sea |
| people and cars (CrowdView) | 0.07 to 0.08 | ultra, being rewritten |
| monsters (KaijuView) | 0.05 | kaiju |
| under water, reef, drift | 0.04 | sea |
| plants (PlantsView) | 0.01, about 0.5 whenever a tree is eaten or the camera has moved 4 m | ultra, being rewritten |
| text | 0.007 and 11 of the 15 KB/s of garbage | interface |

The longest picture left is the first meal of a new sort ("food events", 2 to 3 ms, once). None of this is worth more work before the card's side is known on a real PC.

## What was cut
1. **The exported game ran its rules unoptimised.** .NET optimizes only a configuration called "Release"; the engine exports as "ExportRelease", so core/Core.csproj was built like a debug version in every game handed out so far. One line in Core.csproj. Any further plain .NET project the game refers to needs the same line.
2. **First times.** .NET translates a method when it first runs: 15 to 30 ms for the first step, up to 11 ms for later firsts. `core/Sim/Rehearsal.cs` plays two short hidden matches on another thread while the world loads (1.4 s of background work): longest step of the rules afterwards 1.4 to 4.4 ms (six runs). Off with `--norehearsal`.
3. **Names.** `SetShaderParameter("wind", v)` makes a new StringName each time, about 70 000 a minute; that fits single pictures of 9 to 13 ms which came with 3 to 5 MB of garbage at once and went away with the names (that it is the engine's list of live objects growing is an inference). Use `Names.Of("wind")` (game/Look/Names.cs) for everything set in every picture.
4. **Loops** are translated for good when they first run (`TieredCompilationQuickJitForLoops=false` in DEEPMAW.csproj), instead of being swapped once in the middle of a match. Three pairs in the exported game: longest 7.0 to 8.9 -> 3.1 to 4.1 ms, middle 0.69 -> 0.85 to 0.99. Taken because a stutter is felt and 0.2 ms are not. It works only in the exported game; from the project folder set DOTNET_TC_QuickJitForLoops=0.

## Mistakes to avoid
- A 20 ms step showed up in every first measurement: it was the measuring loop itself being swapped. Such loops carry `[MethodImpl(AggressiveOptimization)]`.
- `dotnet build` makes a debug build in which the rules cost twice as much; match.sh builds with `-p:Optimize=true`.
- What the project folder shows is not what players get: measure once in the exported game (it refuses a scene path and leaves demo/ out, so a throwaway build needs the scene copied to game/ and set as main scene).

## Not measured
Uploads and drawing, a real PC, Windows, `Breaking`, Story and Survival, more than 76 s with the views, growing from the city into the isles with the views.
