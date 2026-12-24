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

## Everything together (60 s of Free Play, optimised build)
0.7 to 0.9 ms a picture in the middle, 99 % 1.3 to 1.4 ms, 180 KB of garbage a second, no collection in 60 s. (The web version needs 22 to 36 ms of script on the owner's PC; other machine, and the web figure contains three.js' work for the card, so this is not a like for like comparison.)

| part | ms a picture | what can be long in it |
|---|---|---|
| rules | 0.30 to 0.34 | 1.4 to 1.8 |
| sea (SeaView) | 0.23 to 0.27 | 5, seen in one of two matches |
| under water, reef, drift | 0.04 to 0.09 | 2.8, once |
| people and cars (CrowdView) | 0.09 | 4.9, once |
| monsters (KaijuView) | 0.06 | 0.3 |
| plants (PlantsView) | 0.03 | **12.6 and 5.4 at R 8**, cause not looked into; the most garbage, 116 KB a second at R 8 |

## Cut: the first time of everything
.NET translates a method when it first runs. In a cold program the first step took 15 to 30 ms and first events up to 11 ms. `core/Sim/Rehearsal.cs` plays two short hidden matches on another thread while the world loads (about 1.4 s of background work): the longest step of a match afterwards was 1.4 to 4.4 ms (six runs). Off with `--norehearsal`. It covers the rules, not the views.
Also: the controls no longer make 14 name objects in every picture.

## A mistake to avoid
A 20 ms step showed up in every first measurement. It was the measuring loop: .NET swaps a long-running loop for a better version while it runs. Measuring loops carry `[MethodImpl(AggressiveOptimization)]`. And `dotnet build` makes a Debug build in which the rules cost twice as much; match.sh builds with `-p:Optimize=true`.
