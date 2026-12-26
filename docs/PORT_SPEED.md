# The processor's side of the port, measured in whole matches (speed lane)

Two tools; the card's side is `tools/port/budget.sh` (ultra lane).
- `dotnet run -c Release --project godot/test/perf` : the rules without the engine, system by system, five matches, PASS / FAIL, about 15 s. One match cold: `-- --mode=free --r=8 --minutes=3`, with the rehearsal: add `--rehearse`.
- `bash tools/port/match.sh free:0.4 free:8 duel:5` : the whole game without a window, every view timed with `Lap` (`Lap.Mark("name")` after a part), and what the longest pictures did.

**What the numbers mean.** Measured on a 4-core cloud machine without a graphics card. Good anywhere: ranking, garbage, which part made a long picture. Only for old against new on one machine: the milliseconds. Not in them: the engine's own work for the card, uploads, drawing. Two matches run at the same time in match.sh, so single long pictures can come from the machine: believe one only if it comes back.

## Memory, split by who holds it (2026-12-26, 84bdc06e, Free Play R 8, software card, 320 x 180)
| MB | Low | High | how known |
|---|---|---|---|
| Whole program here | 6,800 | 13,400 | measured |
| The software card's own copies and code | about 3,400 | about 5,900 | allocations sampled; the sampling misses 1.2 to 2 GB, whose owner is not known |
| On the card, which the software card keeps in main memory | 804 | 1,139 | the engine's count |
| Engine: its copies of the shaders | about 700 | about 2,700 | sampled, less its own count and less what the list of pictures had fetched itself |
| Engine: all else | 434 | 483 | its own count |
| C# | 110 to 260 | 100 to 270 | .NET's count |

**A player's PC, estimated, not measured:** main memory Low about 1.8 GB, High about 3.8 GB, each plus what the real driver keeps. That is the game without any driver, about 1.1 GB (1.5 GB measured headless, where the engine keeps the pictures in main memory as well), and the shader copies. Aims: 3 GB of main memory is met on Low and Medium and missed on High and Ultra; 2.5 and 5 GB on the card are met (the largest seen was 2.4 GB, Ultra at 2560 x 1440 while loading).
**What the shader copies go by:** the number of shaders, not their length. One shader on High costs 42 to 96 MB, an ordinary one about 40, the ground of the town 96 (loaded one at a time, `WHO_STEP=16384`). A match of Free Play holds 78, nearly all used there (`--cardlist` names them). They cannot be let go: the engine's Vulkan driver frees them only with the shader.
`tools/port/shadersize.py` ranks our shaders by their text written out; good for one shader before against after, not for the megabytes.
**Pictures:** 244 of 259 are compressed for the card, 257 have small sizes. Largest: numbers of the made things 64 MB (now 16 in Free Play, grows; the Maker takes all 64 while it loads), town fronts 2 x 27, monsters 245 on High and 133 on Low for all four species. Uncompressed and not worth much: prints 16, milky way 11, covered car 3 x 5, title 8, logo 8.
**Trap:** `--cardlist` itself fetches every mesh into main memory: 700 MB more in the engine's count afterwards.

## State of 2026-12-26, morning: a night of new things (86fd1320 against e67c4d37)
Free Play 200 s, seed 7, High, without a window, one run each, before this morning's mends, old > new:
| R | middle picture ms | 99 % | over 8 ms, of 12,000 | garbage KB/s |
|---|---|---|---|---|
| 0.6 | 2.15 > 2.09 | 3.33 > 3.68 | 3 > 8 | 153 > 185 |
| 4 | 2.43 > 2.65 | 3.97 > 4.74 | 15 > 20 | 255 > 284 |
| 8 | 2.32 > 2.59 | 5.39 > 5.47 | 17 > 22 | 273 > 311 |
| 60 | 1.65 > 1.93 | 5.16 > 6.42 | 12 > 67 | 713 > 702 |
| 300 | 1.46 > 1.68 | 4.50 > 4.52 | 39 > 48 | 1038 > 1154 |
| 3,000 | 0.76 > 1.02 | 4.55 > 4.74 | 15 > 31 | 1148 > 1202 |
| four in one fight, R 6 (120 s) | 2.38 > 2.55 | 3.76 > 3.73 | 7 > 6 of 7,200 | 238 > 227 |
| four in one fight, R 60 (120 s) | 2.68 > 2.04 | 4.74 > 5.35 | 14 > 11 of 7,200 | 349 > 395 |

- **The longest pictures were collections, and my tests had hidden how long.** They ran with `DOTNET_GCgen0size=0x2000000`; the shipped game has .NET's own setting, which here lets 40 to 50 MB of live meshes gather and then stands still for 47 to 65 ms every half minute. `Look/Breath.cs` collects every 8 MB while somebody plays: 2 to 6 ms. Longest picture at R 8 65 > 9 ms (twice). **Measure without that variable from now on.**
- **Maker, 40 things** (`match.tscn -- --mode=maker --things=40`): the rules built a whole camp fire four times a second for a dragon's breath (Told.What). Pictures over 8 ms 58 > 15 of 3,600, longest 52 > 17 ms, garbage of the rules 3,150 > 80 KB/s.
- **Whale herds** (e4ddb998) in the rules: Isles.Step R 300 0.045 > 0.103, mended to 0.079; R 3,000 0.045 > 0.143, mended to 0.110. The rest is the moving of 230 to 420 whales near a giant.
- **Falling houses:** town and houses 0.19 > 0.28 ms at R 8, garbage 77 > 125 KB/s: more floors come down. Left.
- **Memory, programs, start of a match:** level. R 8, 320 x 180, software card: Low 6.1 > 6.2 GB and 379 programs, High 11.5 > 11.8 GB and 587 > 589, none built in play. Maker on High 10.3 GB, 458 programs, none in play.
- **Low:** the sea was a quarter of all triangles; it has a net of its own now. Street R 3 839 > 751 thousand triangles, over the town 948 > 817 thousand.
- **Trap:** `budget.sh` built without the optimiser and left that build behind; `dotnet build -p:Optimize=true` afterwards does not build anew. Numbers were 2.4 times too high. The script is mended; with other scripts use `-t:Rebuild`.

## Memory: variants of shaders (2026-12-25, night)
Free Play, R 8, software card, whole program, one run each. Version 10 (caa5791c) takes the same as h33/join9 (de6e8808): 13.57 GB with 693 programs, and 13.38 GB at 663, killed while loading. The join is not the cause.
**Who holds it** (join9, High, 13.5 GB; `tools/port/who.c` samples one allocation in about 256 KB with its call stack, 9.6 GB of the 13.5 were caught): about 6.9 GB the software driver's own copies of the shaders, which no player has; about 2.5 GB the engine itself, outside its own count of 459 MB. By its source (4.8, rendering_device_driver_vulkan.cpp, `respv_stage_shaders`) Godot keeps a parsed copy of every variant of every such shader on any Vulkan card, so players very probably have this one. It goes with **shader files x variants**, not with programs.
**Variants:** a shader has 8 in the base group and 20 more in the advanced group. The second is built for ALL shaders as soon as one thing asks for it: subsurface scattering (merely WRITING `SSS_STRENGTH`, even 0), motion vectors (FSR 2, TAA), screen reflections, SDFGI, lightmaps. We have about 83 shaders in a match.
**Mended (49159ac3):** `street/person.gdshader` wrote `SSS_STRENGTH = 0.0`, which drew nothing. `godot/test/ShaderChecks.cs` keeps it out. On join9, 320 x 180, before > after:
| | whole program | loading | programs | shader store on disk |
|---|---|---|---|---|
| Low | 10.1 > 5.8 GB | 157 > 82 s | 488 > 372 | 57 > 13 MB |
| High | killed at 13.6 > 10.8 GB (highest 11.2) | not finished > 185 s | 698 (not finished) > 574 | 55 > 57 MB |

High gains less because FSR 2 asks for the same group. Pictures the same: docs/art/port/speed_people_sss.jpg. 
**After the mend, by level** (same place, 320 x 180, one run each; "without" = bilinear with FXAA, as on Low):
| | whole program | loading | programs | card | shader store |
|---|---|---|---|---|---|
| Title, High | 3.5 GB | | 98 | 496 MB | 12 MB |
| Low, R 0.4 / R 8 | 5.6 / 5.9 GB | 52 / 54 s | 373 / 372 | 936 / 823 MB | 13 MB |
| Medium, R 8, with FSR 2 / without | 10.4 / 6.0 GB | 120 / 70 s | 545 / 427 | 897 / 842 MB | 57 / 13 MB |
| High, R 8, with FSR 2 / without | 11.1 / 6.4 GB | 133 / 68 s | 577 / 428 | 1137 / 1073 MB | 57 / 13 MB |
| Ultra, R 0.4, with FSR 2 | 11.0 GB | 163 s | 573 | 1391 MB | 57 MB |

Held by the engine and the game's own native part, as far as the sampling caught it: Low 0.9 GB, High 2.8, High without FSR 2 0.9. The rest is mostly the software driver.
**Proposal, not done:** Low and Medium without FSR 2, High and Ultra with it. Picture: docs/art/port/speed_fsr2_levels.jpg (above Medium, below High; left with, right without): without it edges are a little more jagged and faces and distant things softer, on Medium more than on High. Not judged: shimmer while moving, which is what FSR 2 is best at; its time on a real card.
**Not known:** what a real PC takes. The goals (4 GB, Low 2 GB) are not confirmed. "deep" and R 8 on Ultra were not measured, nor the card's share at real window sizes.

## State of 2026-12-25: a day of new things measured (75af9ee8 against 496cb9d5)
**Processor side**, Free Play, 60 s, seeds 7 and 11, the two states in turn on one machine, old > new:
| R | middle picture ms | 99 % | over 8 ms, of 7200 | garbage KB/s | longest |
|---|---|---|---|---|---|
| 0.4 | 1.8 > 2.4 | 3.5 > 3.5 | 0 > 0 | 68 > 76 | 5 > 7 |
| 8 | 2.2 > 3.1 | 5.4 > 8.5 | 16 > 118 | 770 > 1,790 | 17 > 26 |
| 20 | 2.7 > 3.4 | 10.5 > 12.4 | 150 > 229 | 1,110 > 3,320 | 33 > 51 |
| 100 | 1.8 > 1.8 | 3.4 > 3.7 | 2 > 1 | 240 > 310 | 9 > 8 |
| 700 | 0.8 > 1.1 | 7.5 > 8.3 | 76 > 67 | 1,660 > 1,780 | 17 > 25 |
| 20 000 | 0.5 > 0.8 | 5.2 > 6.0 | 11 > 9 | 1,500 > 1,690 | 10 > 9 |
| 1 million | 0.5 > 0.9 | 5.5 > 6.0 | 27 > 43 | 1,630 > 1,940 | 11 > 11 |

Mended: every new piece of rubble copied the index of all food (up to 36 ms); the verdict on a house stood behind its meshes in the common worker pool (steps of 20 to 30 ms); each falling lump had three large meshes to work in. After it, R 8 and 20: garbage 330 and 520 KB/s, over 8 ms 98 of 14,400 (347 before). What is left there are collections of 15 to 20 ms.
**Never put long work into the common pool (`Task.Run`) while a match runs:** the rules wait for theirs at a set step. `HouseView.Masons` has threads of its own.
**Nobody sees it, nobody works it out:** `Herd.May` and `Herd.Tiny` ask before the work whether a thing can be in the picture or throw a shadow into it. `MORE="--checkmay --spin" bash tools/port/match.sh free:8` proves that nothing is lost (0 of 34 million). People and cars 0.81 > 0.59 ms at R 8.
**Drawn side** (1280 x 720), old > new:
| place, level | triangles | draw calls | on the card |
|---|---|---|---|
| street R 3, Low | 786 > 820 k | 218 > 219 | 518 > 540 MB |
| Medium | 981 k > 1.03 M | 270 > 272 | 670 > 692 |
| High | 1.34 > 1.39 M | 360 > 359 | 877 > 899 |
| Ultra | 1.83 > 1.88 M | 379 > 378 | 1024 > 1045 |
| fight R 8, High | 1.63 > 1.74 M | 393 > 397 | 994 > 1016 |
| isles R 100, High | 1.21 > 1.26 M | 263 > 268 | 824 > 843 |

More: isles (95 > 119 k, in the fight 165 > 276 k), things of the street (76 > 102 k), people (187 > 194 k).
**Drawing programs in loading**, High, R 3: 610 (75af9ee8), 672 (2c43bb56), 679 (fe5eb465); warm-up with an empty driver cache 506 > 537 s on the software card.

## State of 2026-12-24, 23:45
**Warm-up of chapter 11 against chapter 10** (High, 320 x 180, software card, driver cache empty): up to the same stop of the tour 328.0 and 327.8 s, the same 330 programs while unveiling and 84 after it. The long one of the online lane did not come back; what the lanes merged since has cured it. With the cache filled chapter 11 takes 75 s. Chapters 12 and 13 not measured.
**Ten minutes of Free Play from R 0.3** (`PLAY=600 bash tools/port/match.sh free:0.3`, processor side, 32 MB budget for collections): 36,000 pictures, middle 1.8 ms, 99 % 3.4 to 3.7. Over 12 ms: 7 in the first run (longest 22.5), 3 in the second (14.6). Second run, with every rule timed: one collection and two times falling houses (`Breaking`, 11 to 12 ms at R 55 to 80). First run: three with a collection, four in the rules, not split. Something else was computing beside the second run, so part of its times is not the game's.
**The package**, 431 MB as a zip (348 before the last merge), of that in MB: town pictures 74, monster pictures 68, translated shaders 55 (new, for the first start), sound of the game 41, the engine 37, monster shapes 36, the option "New music" 35 (26 of it new), sea animals 10. Twice in it: 0.8 MB. Taken out: pictures of two jellies whose model is gone, 9 MB. What could go: the option "New music" as a separate file (35 MB).
**From the double click, first start** (Low, 1280 x 720, software card, nothing prepared): pictures packed 16.5 s, about 3 s more to the set-up screen; START to the world standing 5.1 s, largest parts rules 1.55, isles 0.70, other monsters 0.61; then the programs, 121 s on this card. Nothing cut in this round.

## State of 2026-12-24, late evening: memory on the card, programs, the first minute
**What lies on the card**, MB at rest at 1280 x 720, counted by the engine (`tools/port/memory.sh <name> <seconds> --quality=low --mode=free --r=1 --cardlist=130`, one at a time, nothing beside it):
| | title | town, R 1 | second sea, R 300 | continents, R 60 000 |
|---|---|---|---|---|
| Low | 475 | 848 | 657 | 603 |
| Medium | 479 | 998 | not measured | 775 |
| High | 541 | 1266 (1354 while loading) | 1034 | 970 |
| Ultra | 627 | 1406 (1561) | not measured | 1107 |

At the sizes people play at, MB at rest (highest seen while loading): 1920 x 1080 Low 902 in the town, 653 in space; Medium 1121 (1246); High 1419 (1560) in the town, 1129 at R 40, 1143 (1294) in space. 2560 x 1440 Ultra: up to 2364 while loading; at rest not measured, the machine ran out of memory. The goals were 2, 3, 5 and 8 GB.
**Why a drawn game takes 7 to 13 GB here** (corrected on 2026-12-25; "16 MB of machine code for each program", which stood here, was a guess and wrong: executable memory is 27 to 44 MB in all): see "Memory: variants of shaders" below.
**Largest on Low in the town:** monsters 219 MB (331 before: Low and Medium read their pictures from 2048 on, `Look/Sized.cs`), town pictures 117, shapes 94, pictures made by the game 48, herds 37, sky 20. Largest single ones: the town's facades 27 + 27, ground and walls 4 x 16, sea foam and leaves sheet 16, milky way 11 (not packed), clouds 9, grass map 8, title picture 8 and logo 8 (both stay in the match, not packed).
**Loading goes through the chosen level and those below it** (`Quality.Wanted`), not all four: Low builds 357 programs instead of 513. A higher level chosen later is prepared behind a page with a bar (`Stage.Higher`); online it changes at once.
**No programs after the start:** 23 came in the first two seconds, with the first coral or starfish loaded from the disk. The engine orders programs when a mesh is loaded, and only for features of the picture already in use, so one model of each of the five kinds of material is loaded after the tour (`SeaAnimal.First`). programs.sh passes at R 1, 12, 40, 300, 5000 and 30 000 000. Found with the engine's `--verbose`, which names every file it loads.
**The first 60 s of a match:** twelve starts (R 0.3, 1.1, 4, 12), 43,200 pictures, processor side: longest 32 ms.
**Space bodies:** 17 to 30 ms more than a plain ball of picture height at 1080p on four cores. Leaving out fine steps of the noise was tried: not faster, and Low lost relief; taken out again.
**The first start on a new PC**, packed game, software card, all caches empty: pictures and monsters 20 s (its bar moves with every picture); then START to READY 8 to 9 s, and the drawing programs: 272 s on Low; High was cut off after 7 minutes; with the caches filled 118 s on High. Seconds of the software card; what a real card takes is not known, only the number: 375 programs on Low, about 620 on High. **The bar does not move all the time:** the first picture builds most programs in one go and nothing can be drawn meanwhile (59 of 105 s with filled caches, 85 of 169 with empty ones). Measured before `Unveil` (another lane), which now shows the parts of the world one after the other and counts them; the bar follows it. Not measured again.

## State of 2026-12-24, night
**Leftover engine handles** (what waits for .NET's finalizers, and makes a collection long). Two makers, both gone; a new one is found with `MORE=--handles=names bash tools/port/match.sh free:60000` (part by part) or `--census=40` in the soak (everything, sound included):
| | before | after |
|---|---|---|
| left per second, match.sh, R 60 000 / R 12 | about 1,600 / 890 | 100 / 40 |
| waiting after 40 s of the whole game, R 12 | 28,700 | 170 |
| most waiting at a collection in play | 157,959 | below 800 |
| longest collection in play, this machine's large budget | 101 and 152 ms | none over 40 ms in an hour |
| with a budget like a PC's (32 MB, `DOTNET_GCgen0size=0x2000000`) | 25 to 33 ms | 11 to 17 ms |

They were: the moving flesh (`KaijuView.Flesh`: three arrays wrapped anew for every material of every monster in every picture) and the held sounds (`SoundView.Hold`: the bus by plain text in every picture). My first figure for the effects, 420 a second, was the counting itself.
**The repaired GodotSharp.dll** (pc lane, tools/port/keepalive, version 6b3b155b) costs nothing measurable: middle picture 2.53 -> 2.56 ms at R 12, 1.90 -> 1.88 at R 60 000, three runs each in turn, equal runs differ by up to 0.3 ms. Leftover handles the same.
**Memory: nothing leaks.** Two hours in the packed game, the same six matches four times (`MORE='--again --each=300' bash tools/port/soak.sh 120 12,60,1.1,130,2600,60000`), everything collected after each match, MB in rounds 1 / 2 / 3 / 4:
| after the match from R | whole program | engine, in use | let go, kept by the C library | C# held | engine objects |
|---|---|---|---|---|---|
| 12 | 1529 / 2116 / 2222 / 2214 | 841 / 873 / 873 / 873 | 190 / 539 / 583 / 597 | 319 / 395 / 392 / 367 | 13043 / 13187 / 13184 / 13182 |
| 130 | 2019 / 2114 / 2143 / 2154 | 609 / 612 / 612 / 612 | 736 / 821 / 853 / 871 | 342 / 356 / 344 / 335 | 12756 / 12760 / 12758 / 12766 |
| 60 000 | 1969 / 2089 / 2169 / 2182 | 625 / 626 / 626 / 627 | 748 / 814 / 839 / 857 | 493 / 502 / 526 / 515 | 14919 / 14913 / 14909 / 14913 |

What grew by 150 MB was memory that the game had let go of and the C library (Linux) had not given back. `Log.GiveBack` now does that behind the loading picture: 280 to 840 MB a match in 0.1 to 0.2 s; after the same matches the program holds 1.2 to 1.7 GB instead of 1.5 to 2.25. On Windows only the .NET half of it works; how its heap behaves is not known.
**The card's memory** (the same package drawn at 320 x 180, High, software card, matches of 3 s from R 12 and R 60 000 in turn), rounds 1 / 2 / 3: 982.1 / 1064.2 / 1064.2 MB after R 12, 938.9 / 939.6 / 939.6 after R 60 000. The 82 MB of the second round come with 30 more resources and then stay as they are.
**Loading:** the grass map asked a million places about every garden, 0.50 s; now the gardens are drawn in one by one beside the rest of the loading, every place the same (GrassChecks). The sea's two tiles are made on other threads and kept, 0.18 s. Packed game, High, 1920x1080, software card: READY 7.5 -> 4.9 and 5.7 s (two runs). START from the menu pressed at once, without a card: 2.9 s, then 1.9 s of waiting for the reef and the rehearsal, which is over sooner for whoever stays in the menu longer. What is left is spread or is the pictures on their way to the card.

## State of 2026-12-24, evening
**One hour of play** (`tools/port/soak.sh`, packed game, no window, 12 matches one after the other, starts from R 1.1 to 60 000, twice round): the whole program stays between 2.1 and 2.3 GB from the third match on; the second round lies about 150 MB above the first. Middle picture 0.8 to 2.9 ms, 99 % 2.9 to 7.1, over 8 ms 89 of 212 389, over 40 ms three (two at the first picture of a Continents match, one collection).
- **Memory grew by 1 GB a minute among falling houses** (10 GB after 42 minutes). Cause: my own change of this morning. An array given to the engine (`a[i] = array`) is a copy in the engine's memory until .NET collects; with arrays used again .NET hardly ever collects, and it cannot see how much hangs on them. Now `using Variant v = array;` and `mesh.Dispose()` once the node has it.
- **The army in the late stages** cost 2.5 to 3.3 ms a step, up to 190 ms a picture on one seed: lines of sight tested a point every 3 m over 60 km. Now only where houses stand: 0.01 ms, the same answers on 3000 lines (godot/test/SightChecks.cs).
- **Values read back by name in every picture** (GetShaderParameter, GetMeta, GetBusIndex) made up to 5000 engine handles a second and collections of 45 to 115 ms. Keep such a value in a field.
- Collections, with a budget like an ordinary PC's (32 MB): 25 to 33 ms, two or three a minute among falling houses. A smaller budget halves that, but the packed game ignores the setting.

**The first start** (`tools/port/firststart.sh`): 200 pictures and 16 monsters in about 14 s on 4 cores, 377 MB of pictures. Tried: an empty folder, a file cut short, killed after 3, 9 and 13 s, closed half way, a full disk, a folder that may not be written, no place at all. It writes into the player's folder, else beside the game, else into the folder for passing files; if none takes them there is a page with the reasons and "Try again".

**Loading and the card's memory** (High, 1920x1080, `--load`, direct start without the title): READY 7.9 s in a working copy, 7.5 in the packed game, both with the software card taking in the pictures. In the working copy 3.7 s are the monsters, which the packed game has joined; there the rest is spread: stage 0.9, isles 0.9, others 0.9, people 0.7, rules 0.6, plants 0.6. The card holds about 870 MB before the picture buffers: monsters 434, town and ground 136, isles 111, picture settings 59, sky 41. The rehearsal and the translation beside the loading cost nothing measurable.
**The two long pictures after the start** come only in the first match of a program, and the engine builds no drawing program in them: the software card has not drawn that view yet. The loading tour now ends with it: 10.8 -> 2.5 s and 2.1 -> 2.2 s there. Whether a real card has such pictures at all is not known.

## State of 2026-12-24, midday (port/next 564077bc and what is below; the older tables further down are from the morning)
**The exported game** (Linux build, no window, 60 s, houses, army, hunters, sea life, 73 islands in it):
| match | middle ms | 99 % | longest | over 4 ms of 3600 | garbage KB/s |
|---|---|---|---|---|---|
| free, R 8 (twice) | 1.31, 1.38 | 2.5, 2.7 | 6.6, 6.7 | 6, 5 | 85 |
| free, R 40 | 1.01 | 2.2 | 10.4 | 9 | 169 |
| duel, R 5 | 1.20 | 1.7 | 6.2 | 4 | 49 |

Dearest: rules 0.32 to 0.41 ms, plants 0.19 to 0.38, sea 0.18 to 0.22, people and cars 0.2. The longest pictures are "other events" (splashes, sound, drift, sea life, effects, army, debris, camera), at the same moments in both runs: probably the first time each kind of event is handled; not split further.
**What the merges cost in the rules** (godot/test/perf, quiet machine, PERF PASS): SeaLife 0.01 to 0.03 ms a step, Army up to 0.015, Breaking up to 0.018, Hunters and Isles next to nothing; the crowd went from 0.21 to 0.24 to 0.37. R 40: longest step 5.1 and 1.9 ms, 212 to 215 KB/s. The 20.7 ms and 340 KB/s of the lead's loaded machine did not come back here.
**What they cost in the views:** garbage was back at 740 to 830 KB/s. `Main.Arg` asked the engine for the command line several times in every picture (now read once), and new code used plain texts for names (now `Names.Of`). 85 in the exported game.

**After the merge of the afternoon** (port/next with 18 more kinds of houses): R 40 made 408 KB/s and failed. Every blow beside a house that took no room built the whole house as rooms and threw it away; Town.cs keeps the last 12 of those now. 51 KB/s, every match ends the same as before. godot/test/perf now counts only what is thrown away, not what is kept.

**Loading**, START to READY (`--load` prints LOAD lines, every part with time and memory): working copy with raw pictures 9.0 s, of that monsters 5.7; exported game 3.8 s, monsters 0.8. Then the drawing tour, which only a real card can time.
- Joining the 150 to 180 meshes of each form cost 2.2 s at every start. Nearly all of it is reading meshes back from the engine, so threads did not help (tried, taken out). `tools/port/game.sh` now joins them once (KaijuBake.cs, 2.4 s, 54 MB in the package) and the game loads them joined. Same picture (mean difference 0.09 of 255).
- Next: isles 0.4 to 0.7 s, sea 0.4, plants 0.2. All on the main thread except the shapes of the isles.

**Memory**
| | main memory | card |
|---|---|---|
| exported game without a renderer, 20 s of play | **883 MB** at most | none |
| exported game, High, 320x180, software card, after the tour | 7.3 GB | 828 MB (pictures 556, buffers 191) |
| one test picture, working copy, software card | 6.5 GB | 749 MB |

So the game itself stays far below 2.5 GB. The 5.5 GB on top come with drawing on the software card (its memory and probably its translated shaders), which no player has. For us it means: **two pictures at a time on 16 GB, not three.** The card's number is without the picture buffers of 1920x1080.

## The package (zip for Windows, 2026-12-24 afternoon)
| | zipped MB | |
|---|---|---|
| sea animals' models | 186 -> 8 | a fresh copy never wrote their pictures, so Godot put them uncompressed into the models. `tools/port/pictures.py` takes them out before the import |
| 61 of 92 sea animals | in the above | never loaded by the game: `tools/port/unused.py` leaves them out (they stay in git) |
| pictures of monsters and sea animals | 281 -> 53 | they go in as small .webp and .jpg files (`tools/port/slim.py`); the player's PC packs them once |
| monsters' models | 104 -> 24 | plain .glb instead of joined and imported scenes; joined at the first start |
| .NET | 38 -> 22 | `tools/port/prune` takes out what cannot be reached from our code, and the debugger's files |

**The first start** (game/Look/Prepared.cs, core/Pack/Blocks.cs, KaijuBake.cs): a page with a bar, 9 s for 160 pictures on 4 cores and about 4 s for 16 monsters, once for each version of the pictures. It writes 407 MB into the player's folder (%APPDATA%/DEEPMAW-game). With too little space there it says so and closes.
- Packing in C#: 0.07 to 0.6 s a picture on one core. Error against the original 37 to 50 dB, the engine's own encoder 35 to 48 on the same ten pictures: better on 5, equal on 2, worse on 3 (by at most 2.7 dB). `res://demo/pack.tscn` measures it.
- Joined from a plain .glb or from the editor's import: all 16 forms have the same points, normals, bones, shapes and parts (`res://demo/forms.tscn`; two different forms fail it).
- A build takes about 2 minutes instead of 10 or more: the slow import of the fine form is gone, and with it tools/port/textures.py.

**First events:** the first sound, blast or splash cost 3 to 7 ms because .NET translates a method at its first call. `Look/Beforehand.cs` does all 8371 methods on another thread while the match loads (1.5 s). Pictures over 4 ms at R 40: 8 -> 1 of 2700; longest 10 to 11 -> 5.7 ms.
**Behind the title** (`Ui/Ahead.cs`, `Common`) now begin: that translation, the rehearsal, the recordings, the pictures of town, sky, sea and effects, plants, army, fish and big sea animals. Measured before the big sea animals were on the list: START to READY 4.1 -> 3.5 s in a working copy without a window.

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
