# Store pictures and trailer: list of shots

**None of these commands was run.** They were put together from the scripts and the words the game understands (`Main.cs`, `GameLink.cs`, `StoryGame.cs`, `Strip.cs`). The town is made anew from its seed, so place (`--at=x,z`), direction (`--yaw`, 0 to 6.28) and second (`--after`) need trying. Lines marked * use a place or value found in the logs.

## Rules

- [Pictures](https://partner.steamgames.com/doc/store/assets/standard): at least 5, 1920x1080 or more, 16:9, **only play**; at least four marked as suitable for all ages, those without gore or violence. Pictures with HUD show play best; `--hud` adds it in matches, story pictures have it already.
- [Trailer](https://partner.steamgames.com/doc/store/trailer): up to 1920x1080, 30 or 60 pictures a second, H.264 and AAC, 5,000 kbit/s or more. The first one mostly play. Many watch without sound and only a few seconds.
- No recording without papers in the trailer (`docs/RIGHTS.md`). Safe choice: Settings, Sound, *New music: On*, and check that no owner's effect is heard.
- **Children in view:** look at every street picture; 8 of 100 passers-by are child figures.

## Before you start

`bash tools/port/setup.sh` once. `shot.sh` puts its own size first: the size goes in `SIZE=`, **not** `--size`. `story_shots.sh` and `space.sh` use `S=`. Raise the time limit (`T=`, for `space.sh` `LIMIT=`), as large pictures are slow on a machine without a graphics card. Run one at a time, and not while something is being measured. `O` is a folder of your choice, e.g. `O=/tmp/store`.

## Ten pictures

| # | Shows | All ages | Command |
|---|---|---|---|
| 1 | **Chapter 1, the beach.** 30 cm tall among crabs, buckets and cones, skyline behind | yes, if nothing is being eaten | `S=1920x1080 T=600 bash tools/port/story_shots.sh $O spawn play:5,play:20,play:40 --bot --quality=ultra` |
| 2 | **Rain at night,** ankle-high before lit shops, wet street* | yes | `SIZE=1920x1080 T=600 bash tools/port/shot.sh $O/2.png --quality=ultra --r=0.4 --hour=23 --weather=rain --at=0,60 --after=4` |
| 3 | **The street at sunset,** as tall as a house, people and cars fleeing | look first | `SIZE=1920x1080 T=600 bash tools/port/shot.sh $O/3.png --quality=ultra --r=4 --hour=17.5 --at=0,60 --after=5` |
| 4 | **Among the towers at night,** lit windows, rain* | yes | `SIZE=1920x1080 T=600 bash tools/port/shot.sh $O/4.png --quality=ultra --r=12 --hour=22 --weather=rain --at=0,60 --after=6` |
| 5 | **Duel** with GORMAUL in the town, HUD on* | no | `SIZE=1920x1080 T=900 bash tools/port/shot.sh $O/5.png --quality=ultra --hud --mode=duel --bot --after=186` |
| 6 | **Heat ray and army:** burning houses, tanks, soldiers* | no | `SIZE=1920x1080 T=900 bash tools/port/shot.sh $O/6.png --quality=ultra --mode=free --battle=1 --r=14 --at=0,-60 --yaw=0.2 --hour=17.6 --after=30` |
| 7 | **Chapter 5, the line of soldiers** round the city | no | `S=1920x1080 T=900 bash tools/port/story_shots.sh $O cordon play:15,play:40,play:70 --bot --quality=ultra` |
| 8 | **Under water,** open deep sea* | yes, if no hunt is seen | `SIZE=1920x1080 T=600 bash tools/port/shot.sh $O/8.png --quality=ultra --mode=free --r=3 --at=-11685,2534 --keys=dive --hour=11 --after=8` |
| 9 | **Too big for the island:** forests and towns at the feet | yes | `SIZE=1920x1080 T=600 bash tools/port/shot.sh $O/9.png --quality=ultra --mode=free --r=300 --hour=15 --after=6` |
| 10 | **Off the Earth,** then among planets* | yes, if no fight | `S=1920x1080 LIMIT=1800 bash tools/port/space.sh $O/space ultra 700000,3e6,1.5e7` (saves one picture for each size) |

Spare: Survival as a person, only from the menu: `bash tools/port/play.sh $O/surv Hunt,Survival,start --most=120 --every=10 --win=1920x1080`. Look at it first: in play round 1 the person was an orange capsule; later rounds call people and cars real.

What older pictures of these scenes tell us (`docs/art/port/`):
- `look_16_rain.jpg` (2, 4): strong, nearly ready. At R 3 near cars dissolve into dots, so avoid that size.
- `story_1c.jpg` (1): good, but five empty grey power boxes; the bright first step is weaker than 40 s.
- `matches_town.jpg` (5): red lumps of flesh lie over the monsters; never mark it for all ages.
- `space_climb.jpg` (10): rivals crowd behind the hero; the first island is a blue spot with rings on the ball. Take it again after the latest repairs.
- `story_12.jpg`: the panels at the top left ran over the clock in chapter 13. Check before using a chapter 12 or 13 picture with HUD.

Pictures from the software renderer show the real game, but take the final ones on the owner's PC in play: there movement, shadows and Ultra can be judged.

## Trailer, 45 seconds

**The repository has no tool that makes a video.** `tools/dev/reel.sh` makes strips of small still pictures (480x270 each): good for planning, useless as footage. The scripts also run without sound. So: **record real play on the owner's Windows PC** with a free recorder such as OBS Studio, 1920x1080, 60 pictures a second, then cut with a free program.

The packaged game understands start words after `--` (as in `Speed test.cmd`). Not tried on Windows:
`DEEPMAW.exe -- --play --mode=free --r=8 --hour=17.5 --quality=ultra`
The story scenes start from the menu; the demo scenes are not in the package.

| Time | Shot | How to get it on the PC | Plan it with |
|---|---|---|---|
| 0:00 to 0:04 | Tiny monster runs from a crab on the beach, HUD on | Story, chapter 1 | picture 1 |
| 0:04 to 0:08 | First bites; it grows; crab eaten | the same | `bash tools/dev/reel.sh eat "deepmaw 0.4 eat,run"` |
| 0:08 to 0:13 | Rainy night street, between cars, under shop windows | `--mode=free --r=0.4 --hour=23 --weather=rain` | picture 2 |
| 0:13 to 0:18 | Sunset, walking through a house: floors come down | `--mode=free --r=8 --hour=17.5` | `SCENE=res://demo/city.tscn SIZE=1920x1080 bash tools/port/shot.sh $O/house.png --r=8 --after=6 --hour=17` |
| 0:18 to 0:24 | Army arrives; heat ray across the street | `--mode=free --battle=1 --r=14 --at=0,-60 --yaw=0.2 --hour=17.6` (leads the monster by itself) | picture 6 |
| 0:24 to 0:30 | Duel: bite, throw, rival down | `--mode=duel` | picture 5; `bash tools/dev/reel.sh won "deepmaw 8 won"` |
| 0:30 to 0:34 | Dive, then the leap out of the sea | `--mode=free --r=3 --at=-11685,2534`, hold dive, then jump | `bash tools/port/shot.sh $O/leap.png --mode=free --r=3 --at=-11685,2534 --keys=breach --after=8` |
| 0:34 to 0:38 | Islands at the feet | `--mode=free --r=300` | picture 9 |
| 0:38 to 0:42 | The Earth behind it, planets before it | `--mode=free --r=2000000` | picture 10 |
| 0:42 to 0:45 | Black, the name DEEPMAW | logo **[missing]** | |

The black hole of the ending is left out on purpose: do not give the end away. Words on screen are not needed. Leave out: people being eaten close up, child figures, the hospital, bright white flashes one after another.

## Still needed, no command makes them

Logo (transparent PNG), header 920x430, small 462x174, main 1232x706, vertical 748x896, library 600x900, hero 3840x1240 without any text, icons 184x184 and 256x256 ([store](https://partner.steamgames.com/doc/store/assets/standard), [library](https://partner.steamgames.com/doc/store/assets/libraryassets), [icons](https://partner.steamgames.com/doc/store/assets/community)). Capsules must be [fit for age 13](https://partner.steamgames.com/doc/store/assets/rules) and carry the name only. For the head from the front: `SCENE=res://demo/pair.tscn SIZE=3840x2160 T=900 bash tools/port/shot.sh $O/face.png --who=deepmaw --r=8 --hour=22 --near=1`.
