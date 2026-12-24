# Code review of Dec 24 (read only, nothing was run; every point has to be proved before it is mended)


# Interface, saves, settings

Read-only review of godot (HEAD 34788dc8). I only read and searched. Nothing was edited, built or run, so every finding comes from the code and none was seen in play. Worst first.

**1. The pause menu does not stop a solo story chapter**
- **Where:** game/Ui/GameLink.cs:113 (`Tell`), game/Story/StoryGame.cs:57 (`Open`)
- **Cause:** GameLink sets itself to `ProcessMode.Always` (line 22). It gives Main and SurvivalGame `Pausable`, but not StoryGame. "ProcessMode" occurs nowhere in game/Story, so StoryGame inherits Always.
- **Player meets:**
  - After Escape or Alt+Tab the chapter runs on behind the menu, and the hero can be eaten there.
  - During a scene, `StoryGame._Input` (line 59) also takes Enter, Space and A. Those keys skip the scene and are marked handled, so Resume cannot be pressed with keys or pad.
- **Repair:** in `Tell`: `new Deepmaw.Story.StoryGame { ProcessMode = ProcessModeEnum.Pausable, Chapter = ...`. In `Open`: `new StoryGame { ProcessMode = ProcessMode, Chapter = c, ...`. Its UiRoot sets Always itself, and online stories stay Always through their parent.
- **Why tests miss it:** Tour's story step only checks that the menu opens.
- **Sure:** 95 %

**2. Seven settings are never saved**
- **Where:** game/Ui/UiSettings.cs:112-117 (`Table`)
- **Cause:** missing from the table are Flashing, Hints, LookSpeed, InvertLook, Vibration, PressOnce and HoldToTap. No other code writes them.
- **Player meets:** they are back at default after every restart. "Flashing: Off" is a safety setting for photosensitive players.
- **Repair:** add to `Table`:
```
("controls","look_speed",()=>LookSpeed,v=>LookSpeed=Mathf.Clamp(v.AsSingle(),0.25f,2.5f)), ("controls","invert_look",()=>InvertLook,v=>InvertLook=v.AsBool()), ("controls","vibration",()=>Vibration,v=>Vibration=v.AsBool()), ("controls","press_once",()=>PressOnce,v=>PressOnce=v.AsBool()), ("controls","hold_to_tap",()=>HoldToTap,v=>HoldToTap=v.AsBool()), ("game","flashing",()=>Flashing,v=>Flashing=v.AsBool()), ("game","hints",()=>Hints,v=>Hints=v.AsBool()),
```
- **Sure:** 99 %

**3. The solo story ignores look speed, invert look and field of view**
- **Where:** game/Ui/GameLink.cs:53 (`Apply`)
- **Cause:** `Apply` is the only place that hands these to camera and controls. It returns when `game` and `foot` are null, which is the case in the story. StoryGame never reads them, and its camera stays at 55. Vibration (`Shake`) is also called only from GameLink's match loop.
- **Related:** in an online story `joined` is true but `cam` and `controls` were never set. Changing any setting there should throw a null reference inside `UiSettings.Changed`.
- **Repair:**
  - StoryGame: `void Hands(string _) { chase.Fov = UiSettings.Fov - 7; controls.MouseSpeed = 0.0026f * UiSettings.LookSpeed; controls.StickSpeed = 2.6f * UiSettings.LookSpeed; controls.InvertY = UiSettings.InvertLook; }`
  - Call it after `AddChild(ui)`, add `UiSettings.Changed += Hands`, and remove it in a new `_ExitTree` (the class has none).
  - `GameLink.Apply`: after `eyes`/`hands` are chosen, `if (!IsInstanceValid(eyes) || !IsInstanceValid(hands)) return;`
- **Sure:** 95 % for the story, 85 % for the online exception

**4. Double-clicking the icon sets the graphics to Low for good**
- **Where:** game/Safety.cs:20-30
- **Cause:** a second copy started while the first is loading finds `loading.flag` and takes it for a crash. It saves quality = low, marks the automatic choice as done (`Quality.Keep`) and says "The last start did not finish".
- **Repair:**
  - `Loading()`: append the process id: `$"{Time.GetDatetimeStringFromSystem()} {Ui.UiSettings.Quality} {System.Environment.ProcessId}"`.
  - `Begin()`, before `Clear()`: `var p = at.Split(' '); if (p.Length > 2 && int.TryParse(p[2], out int id) && id != System.Environment.ProcessId) try { using var q = System.Diagnostics.Process.GetProcessById(id); if (q.ProcessName == System.Diagnostics.Process.GetCurrentProcess().ProcessName) return; } catch (ArgumentException) { }`
- **Sure:** 90 %

**5. If the controller is not device 0, both sticks are dead in play**
- **Where:** game/Input/Controls.cs:26-29
- **Cause:** these events keep the default `Device = 0`. `UiSettings.Bind` replaces buttons and keys with `Device = -1`, but not the stick axes, zoom or look actions.
- **Player meets:** with a wheel, a virtual pad or a second receiver as device 0, menus and buttons work but walking and looking do not.
- **Probably also:** mouse-wheel zoom is dead for everyone. The 4.8 API has a separate `InputEvent.DeviceIdMouse`, and I believe it is not 0. Try the wheel once.
- **Repair:** first line of `Add`: `e.Device = -1;`. In game/Look/LevelOffer.cs:21 use `UiSettings.Pad` instead of `0`.
- **Sure:** 90 % for the sticks, 60 % for the wheel

**6. Alt+Tab during loading: the match starts without the player**
- **Where:** game/Ui/UiRoot.cs:16 and 49
- **Cause:** `SetPaused` returns while `Busy`, so the focus-lost message is dropped. Nothing checks focus when loading ends.
- **Player meets:** a long first load is when people switch away, and they come back to a running or lost match.
- **Repair:** at the end of the `Busy` setter: `if (!value && Playing && OwnsWindow && DisplayServer.GetName() != "headless" && !GetWindow().HasFocus()) SetPaused(true);`. In a solo story this needs repair 1 too.
- **Sure:** 90 %

**7. Controller unplugged or battery empty: the game plays on**
- **Where:** game/Ui/UiRoot.cs `_Ready`
- **Cause:** there is no `JoyConnectionChanged` handler anywhere. `UiSettings.Pad` is also only updated when switching from keys to pad (UiSettings.cs:73), so vibration can go to an old device number.
- **Repair:**
  - `void Joy(long dev, bool there) { if (!there && UiSettings.PadInUse && dev == UiSettings.Pad) SetPaused(true); }`
  - Add `Input.JoyConnectionChanged += Joy` in `_Ready` and remove it in `_ExitTree`.
  - `Saw`: before the early return, `if (pad == true) Pad = e.Device;`
- **Sure:** 95 % that nothing handles it

**8. "Sound off" (M) does nothing**
- **Where:** game/Ui/UiSettings.cs:34
- **Cause:** the action "mute" is listed and can be rebound, but no code reads it.
- **Repair:** in `UiRoot._Input`, after `Saw(e)`: `if (IsVisibleInTree_() && e.IsActionPressed("mute") && GetViewport().GuiGetFocusOwner() is not LineEdit) { int m = AudioServer.GetBusIndex("Master"); AudioServer.SetBusMute(m, !AudioServer.IsBusMute(m)); }`
  - `IsVisibleInTree_` stands for "this UiRoot is the shown one", for example `Visible`. In a story two UiRoots exist and would otherwise toggle twice.
  - `UiSettings.Apply` resets the mute at the next settings change or chapter.
- **Sure:** 97 %

**9. The window jumps back to monitor 1 and loses its state at every chapter**
- **Where:** game/Ui/UiSettings.cs:142-147, called from UiRoot.cs:24
- **Cause:** every new UiRoot (each chapter, each return from the story) runs `Apply` with the window part. `Monitor` defaults to 0, which need not be the main screen.
- **Player meets:** a window dragged to screen 2 goes back to screen 1, and a maximised one is un-maximised. "Window" mode is also 1600 x 900, too large for a 1366 x 768 laptop.
- **Repair:**
  - UiRoot: `static bool placed;` and `UiSettings.Apply(GetWindow(), OwnsWindow && !placed); placed |= OwnsWindow;`
  - Default `Monitor = -1`, and in `Apply`: `int m = Monitor < 0 ? DisplayServer.GetPrimaryScreen() : Mathf.Clamp(...)`. Show -1 as the primary screen in SettingsPanel.cs:53.
  - After switching to Windowed: `var u = DisplayServer.ScreenGetUsableRect(m); if (w.Size.X > u.Size.X || w.Size.Y > u.Size.Y) { w.Size = u.Size * 9 / 10; w.Position = u.Position + u.Size / 20; }`
- **Sure:** 90 % for the jump, 70 % for the wrong first screen

**10. A read-only or briefly locked save file**
- **Where:** core/Progress/SafeFile.cs:20 and 33
- **Read-only (Windows):** the first save turns the read-only file into `.bak`. Every later save then fails, because a read-only `.bak` cannot be replaced. For progress there is one amber line on the title, for settings nothing.
- **Locked while starting (virus scanner, cloud sync):** `Text` returns null and an older copy or an empty profile is used. Two saves later the good file is gone from `.bak` as well.
- **Repair:**
  - `Write`, before the moves: `foreach (var p in new[] { path, path + ".bak", path + ".broken" }) if (File.Exists(p)) File.SetAttributes(p, FileAttributes.Normal);`
  - `Text`: on IOException retry about 5 times with `Thread.Sleep(60)` before returning null.
- **Sure:** 80 % read-only, 60 % locked file (rare)

**11. Numbers and capitals follow the PC's language**
- **Where:** DEEPMAW.csproj; visible in UiSettings.Length (line 163 on), `:N0` in GameLink and Screens, and `ToUpper()` in Screens.cs:54 and UiStyle.cs:79
- **Player meets:** a German PC shows "1,4 m" and "1.234 eaten", but "1.5 million km" for large sizes. A Turkish PC shows "SETTİNGS" and "SKRİTCH".
- **Files are safe:** saves, settings and the parses I checked are invariant. Only the display is wrong.
- **Repair:** in the csproj PropertyGroup: `<InvariantGlobalization>true</InvariantGlobalization>`. It should also let the game start on a Linux without libicu, where .NET otherwise stops at once.
- **Sure:** 95 % display, 75 % libicu

**12. Two copies at once: the last one to save wins**
- **Where:** game/Progress/Keep.cs:31
- **Cause:** each copy keeps the whole profile in memory and writes all of it, so the other copy's stars and chapters disappear.
- **Repair:** in `Keep`, hold `new FileStream(file + ".lock", FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None)` for the program's life. If it cannot be opened, set `Safe = false`, do not write, and say on the title that the game is already open.
- **Sure:** 95 % that it happens, but it is rare

**Checked and found sound:**
- An empty, cut-off or newer-version save, and a cut-off settings file.
- A damaged coach.cfg only brings the hints back.
- Accents in the user path: all paths go through Godot or .NET Unicode calls.
- Closing the window while loading: the loading flag is cleared and QuitGuard ends the process.
- 4:3 and 32:9 interface scale, by arithmetic only.
- Leaving the menu pages with B or Escape.
- No sound device: the game code has no dependence on one. I am relying on Godot's silent fallback driver.


# Work done every picture

Per-picture review of godot. All paths below are under that folder.

**How far to trust this**
- I only read and searched. Nothing was built, run, measured or changed.
- Every time below is an estimate from reading, meant for ranking. Measure before and after each repair.
- I found no single large mistake. The big loops mostly have early exits already. Each item is worth tenths of a millisecond at most.

## Findings, worst first

**1. game/World/Herd.cs:26 and :83. Whole-capacity uploads, probably with a box recalculated by the engine.**
- **Cost:** `MultimeshSetBuffer` must send the full `InstanceCount`, even when 20 instances are used.
  - Moving herds send every picture they have anything in them. Capacities from the constructors: far people about 5,200, far cars up to 2,400, near people and cars about 1,200, crabs and hares about 2,950. That is roughly 11,000 x 64 B = 0.7 MB, fewer where the number of things caps it.
  - Tree herds (80 B each, about 13,000) send only when their visible set changes, so mostly while the camera moves.
  - From memory of the engine source, not checked for 4.8: this call also recomputes the box over all instances unless `MultiMesh.CustomAabb` is set. The `CustomAabb` on the node does not prevent it.
  - Together about 0.3-0.8 ms.
- **Repair:** in `Make`, add `CustomAabb = all` inside `new MultiMesh { ... }`. As a second step, lower the capacities that are never filled. A full bin drops things, so log `Count` first.
- **Sure:** full upload, yes. Box part, fairly.

**2. game/Street/CrowdView.cs:49-56. People outside the picture are fully worked out.**
- **Cost:** the loop skips only the dead, those inside, and those beyond `Reach`. After that come the animation maths, two `Herd.Put` and `Shelter`, even for people behind the camera. Up to 3000 x 0.15-0.25 us = up to 0.6 ms in the middle of town.
- **Repair:** add to Herd `public bool May(float x, float y, float z, float s)`, returning `d < 3*s || look.Falls(...)` relative to `eye`. After the distance test: `if (!people[0].May(x, c.Y[i], z, 2.5f)) continue;`. `Falls` includes thrown shadows, so none are lost. 2.5 m leaves room for umbrellas.
- **Side effect:** someone coming into view may blend from an old pose for a quarter of a second.
- **Sure:** of the missing test, yes. Of the gain, moderately, because `Falls` costs up to 7 square roots.
- The cars loop (:58-62) has no distance test either. The same repair fits.

**3. game/Kaiju/KaijuView.cs:70, :94, :78, :101. Monsters outside the picture are posed.**
- **Cost:** `Every()` looks only at size in the picture (`seen`), never at whether the body is in it. A large rival behind the camera gets `Mover.Update` plus one `SetBonePoseRotation` engine call per bone, every picture. With 32 fighters near and 60-90 bones (my guess, not counted) that is 2,000-2,900 calls, about 0.3 ms, plus the Mover.
- **Repair:** in `Every()`, keep the fight and air exceptions first. Then return 4 if the body, with a margin of a few R for its shadow, is outside the picture.
- **Also:** :101 reads `mesh.Visible` and `GetBlendShapeValue` back from the engine per face shape. Keep the last sent value in an array in `Body`.
- **Sure:** fairly. Mover also drives footsteps (`Landed`), so check sounds and dust from behind.

**4. core/Street/Furniture.cs:19. All monsters x all items in one step.**
- **Cost:** a spike every 15th step. 32 monsters x about 2,500 items (estimated, not counted) = 80,000 checks, each copying a 36-byte record: about 0.3-0.4 ms, four times a second.
- **Repair:** drop the early return and put `if ((w.Tick + m.Id) % 15 != 0) continue;` in the monster loop. Read items through `CollectionsMarshal.AsSpan(All)` with `ref readonly`.
- **Caution:** this changes which step an item is crushed in. Tests with fixed outcomes and online play must agree on it.
- **Sure:** of the loop, yes. Of the item count, no.

**5. game/Look/Lamps.cs:56-57. Whole-list sort at night, and no early exit by day.**
- **Night:** every 0.15 s all standing poles (over a thousand by the code's own comment) go through `near.Sort()` with the default tuple comparer. Only `Lights` (32 by default) within 110 m are used. About 0.2-0.4 ms every ninth picture.
- **Repair:** add only lamps with d < 110 x 110, and count all standing ones in `total`. Then `far = near.Count > Lights ? (as now) : total > Lights ? 110 : 60`, which gives the same result as today. `Heads()` (:12) also reads `near`, so check that it needs nothing farther.
- **Day:** the exit needs `k > 0`, so at k = 0 the shader parameter and 64 `Visible = false` are sent every picture. Small. Change to `if ((wait -= dt) > 0) return;`; lamps then go out up to 0.15 s later.
- **Sure:** yes.

**6. game/Fx/Puffs.cs:83, game/Fx/Sparks.cs:32 and :69, game/Fx/DebrisView.cs:75. Same as 1, for particles.**
- **Cost:** one living particle sends the whole buffer. Capacities: 3072 puffs, 4096 sparks, 768 chunks, 2 x 1024 debris. That is about 730 KB if all four are active, perhaps 0.2-0.4 ms, exactly during fights. Nothing is sent when empty.
- **Repair:** set `CustomAabb` on the `MultiMesh` itself (Puffs :36, Sparks :16 and :45, DebrisView :29).
- **Sure:** as for 1.

**7. game/Street/CrowdView.cs:64. Small animals have no distance test.**
- **Cost:** `Populate.Town` lays down up to 2,240 animals (1400 + 220 + 620, minus some skipped). Each living one gets `HeightAt`, a sine and a `Put` every picture, though it is only centimetres to decimetres large. About 0.2 ms.
- **Repair:** a Herd method that tests `size * scale * focal / horizontalDistance < until[^1]`, called before `HeightAt`. Horizontal distance is never more than the true one, so nothing visible is lost.
- **Sure:** yes.

**8. game/Ui/GameLink.cs:75-80 and :100. Text and closures 60 times a second.**
- **Cost:** `ToUpper()`, `Time()` and the `Progress` text are rebuilt every picture, but the panels redraw only 15 times a second. `M.Minds.Exists(q => ...)` runs twice per monster: up to 32 x 32 x 2 = 2,000 comparisons plus closures. Little time, but dozens of small objects a picture for the collector.
- **Repair:** run the text and rivals part 15 times a second, keeping dots and marks every picture. Replace `Exists` by one pass that fills a `bool[] hidden`. Cache the upper-case names per species.
- **Same kind:** game/Main.cs:129 builds `hud.Text` and calls `GetRenderingInfo`. I could not settle whether that label shows in normal play.
- **Sure:** yes on the work, low on the time.

**9. core/Street/Crowd.cs:67. 1 MB cleared every third step.**
- **Cost:** `Array.Fill(head, -1)` on 512 x 512 ints, about 50 us plus displaced cache, for at most 3000 people.
- **Repair:** remember each person's cell when linking and reset only those cells next time. Do not shrink `Gw`: cells would alias.
- **Sure:** yes, small gain.

**10. game/World/Herd.cs:30-33 and :58. The camera is read anew for every herd.**
- **Cost:** position, basis and Fov are read twice each per `Begin`, for a few dozen herds. Hundreds of engine calls, perhaps 20-50 us.
- **Repair:** pass one shared `Eye`, filled once a picture, to `Begin`.
- **Sure:** yes, small gain.

**11. game/Look/HeadLamps.cs:21. `SetInstanceTransform` one by one.**
- **Cost:** night only, once per car within `Reach`. Tens of us at most.
- **Repair:** fill a `float[]` and send one `MultimeshSetBuffer`.
- **Sure:** yes, small gain.

**12. game/Street/BoatsView.cs:48-51. Four `Sea.Height` per boat, seen or not.**
- **Cost:** `Fleet` is 22, so about 88 wave evaluations. Small.
- **Repair:** the `May` test from 2 before the heights.
- **Sure:** yes, lowest priority.

## Suggested order
Start with `CustomAabb` (1 and 6): five short edits with no visible effect expected. Then 5 and 7, which should look the same. 2, 3 and 4 gain more but change behaviour slightly.

## Read and judged fine
- **World and town:** FoodView, HouseView.Draw, RocksView.Draw, TownView.Draw, FarTownView.Follow
- **Sea and sky:** SeaLifeView.Follow (distance and view tests first), ReefView.Follow (time budget), the sky's cloud `Step` (one tile at a time)
- **Core:** Breaking.Step, Scurry.Move, Lead.Step (once a second at most)
- **Interface and rest:** MapView.Update (list four times a second), ChaseCamera (search every 0.15 s), Look._Process, SoundView.Tick, SoldierView

ArmyView.Draw builds `"name" + far` strings per unit. I left it out as small.

## Not read
core/Combat steps, core/Ai/Duelist.cs, core/Body/Mover.cs, SeaLife.Step, and the story and online views. Mover and the fight code run for all 32 fighters, so they are the largest gap in this review.



# Rules: bodies, fights, modes

REVIEW of Body, the fight rules and Modes in godot. Everything comes from reading and searching only. I edited, built, ran and committed nothing.

There is no `core/Fight` folder. The fight rules are in `core/Combat` and the rival AI is in `core/Ai`, so I read those. Paths below are relative to godot/.

Seven finds survive, worst first. A to C bite only at very large sizes. F and G are less sure.

**A. Rays hit everything late in the cosmos: core/Combat/Brawl.cs:397-398 (`Meet`), used at :376 (heat ray) and :358 (Atomic Breath)**
- **Cause:** `Meet` returns `1e9f` for "missed", and the callers test `t < len`. The ray length is about 9.1 / 10.7 / 12.4 R at level 1 / 2 / 3, and the Atomic is 1.6 times the level 3 length. Once `len` passes 1e9 m, a miss counts as a hit.
- **Values:** ray from R of about 1.1e8 / 9.3e7 / 8.1e7 m (level 1 / 2 / 3), Atomic from about 5.05e7 m. The ladder's top is 5.42e8 m.
- **In play:** the ray hurts a living opponent wherever it stands, even behind the shooter, so a rival's ray cannot be dodged. The Atomic always lands its full direct hit, and its blast is placed 1e9 m along the line. This is late Free Play in space. Story chapter 13 starts at about 2.6e7 m on the same Match and Brawl, so it is exposed if the sizes there grow past these limits.
- **Repair:** return `float.PositiveInfinity` in place of all three `1e9f` in `Meet`.
- **Sure:** very, on the arithmetic. I found only these two callers in the file.

**B. Rivals go blind late in the cosmos: core/Modes/Mind.cs:87**
- **Cause:** `td = 1e9f, pd = 1e9f, ed = 1e9f` are the starting "nearest" distances, so nobody farther off than 1e9 m is seen as threat, prey or equal. The intended ranges are 9 R (threat) and 12 R (prey, equal).
- **Values:** starts at R of about 8e7 m. At R 5e8 a rival sees only 2 R.
- **In play:** rivals do not flee a player 1.3 times their size until it is on them, do not go for prey, and do not answer a bite or ray from farther off. Seeking still works, because `Choose` has no such limit.
- **Repair:** `td = float.MaxValue, pd = float.MaxValue, ed = float.MaxValue`.
- **Sure:** very, on the arithmetic. The effect on play is inferred.

**C. Torn flesh is lost in space: core/Combat/Brawl.cs:271 (`Drop`)**
- **Cause:** flesh is laid at `w.Island.HeightAt(x, z)`, which is -1e10 in space (core/Scale/Isles.cs:164). `Monster.Eat` (core/Monster/Monster.cs:180) needs `|Food.Y - Y| <= 2R + size`, which is at most about 1.1e9.
- **Values:** every size from R of about 1.3e6 m (`Skies.Leaves`) upward, in Free Play. Chapters 12 and 13 start above that size too.
- **In play:** all flesh from bites, knock-downs (12 % of the mass is shed, 70 % of that dropped) and finishers can never be eaten. `Forage.Pick` ignores height, so rivals can walk to it, stand about 1.2 s, then give up.
- **Repair:** `float y = w.Island.HeightAt(x, z); if (y < -1e9f) y = o.Y;` and pass `y` to `Food.Add`.
- **Sure:** very, for space. Over deep sea the flesh also sinks to the bed, which may be intended.

**D. The glowing core does nothing for a rival: core/Modes/Happenings.cs:23 (`Of`) and :48 (`FoeBoost`)**
- **Cause:** the comment says the match applies `Of(id)`, but a search of godot finds no caller. Only the hero's value is used (:27).
- **In play:** the news says a rival got the core, but it gets none of its 1.25x growth for 24 s.
- **Repair:** in core/Modes/Mind.cs:80, multiply the assigned `M.GrowthMul` by `(g.Happenings?.Of(M.Id) ?? 1)`. Do not do it in `Match.Step`: `Decide` sets the value only every 0.3 s, so it would compound.
- **Sure:** yes, it is dead code. The repair makes rivals a little stronger, so balance needs measuring again.

**E. Bounty paid for somebody else's kill: core/Modes/Happenings.cs:57 (`BountyStep`)**
- **Cause:** when the bounty rival is dead it pays if `g.Kills[g.Hero.Id] > 0`, which counts any earlier kill.
- **In play:** Free Play with 2 or 3 rivals. The hero swallowed A earlier and C swallows bounty B. The player still reads "Bounty earned", and `Won` goes up.
- **Repair:** store `had = g.Kills[g.Hero.Id]` in a field when the bounty starts (`Weak`), then test `> had`.
- **Sure:** yes. The effect is small.

**F. An "untouchable" returning mate can be swallowed: core/Combat/Brawl.cs:195-196 (`Seize`) and core/Modes/Match.cs:107 (`Swallows`)**
- **Cause:** neither looks at `Fighter.Safe`. `Match.Return` (Match.cs:37) gives a returning story mate 4 s of it, and getting up gives 1.5 s.
- **Values:** the mate returns at up to 0.7 of the partner's size, so a rival of 0.91 of the partner or more (ratio 1.3) can seize it at once. That costs one of 3 lives.
- **Repair:** add `|| v.Safe > 0 && v.Down <= 0` to the return-false condition at Brawl.cs:196. The `q > Morsel` line before it, and `Swallows`, would still bypass this and need the same test if safety is meant to be complete.
- **Sure:** medium. The code path is certain, but it may be deliberate, and the repair changes balance.

**G. Host and guest clocks drift apart (outside my folders): core/Sim/World.cs:64 against :69**
- **Cause:** the host does `Time += Dt` in float, while a guest uses `Time = tick * Dt`.
- **Values:** by my hand calculation about +0.34 % between 1024 and 2048 s, so about 3.5 s apart after 34 minutes. It reverses above 2048 s (about -0.39 %).
- **In play:** things that follow `w.Time`, such as ships (`Sail(w.Time)`) and waves, would stand elsewhere on the guest.
- **Repair:** `Tick++; Time = Tick * Dt;`
- **Sure:** medium. I did not run the arithmetic, and I did not follow what the guest code corrects.

**Checked and refuted, or only latent**
- **Match.cs:100:** the Feast `GrowthMul *= Sated` compounds each step for rivals, but both the menu and PartySetup give Feast 0 rivals. It would bite if Feast ever got rivals.
- **Matches that never end:** only Free Play in the city with "No limit" and fighting "Never" (or 0 rivals), which the player chose. Survival always ends. A Duel without limit ends by swallowing.
- **Food slots:** never reused, so the prize cannot turn into another thing.
- **No fault found in:** `Mind` fleeing with `foe = -1`, `Falling` staying true, `StartBite`'s own `1e9f` (reach is at most 9.2e8), the int cast in Collateral (it saturates on net10), and `Mover` slopes in space.

**Read in full; no surviving fault beyond the finds above**
- core/Modes (13 files), core/Body (12 files), core/Monster
- core/Combat: Brawl, Fighter, Tuning, Turns, Finishers, Parts, Collateral
- core/Ai: Duelist, Steer
- core/Sim: Num, World, Powers
- core/Scale: Ladder, Finale

**Clean by topic**
- **Second match:** the state in Match, Brawl, Mind, Survival and Mover is per instance. The mutable statics I found are tuning values, assigned only in test/modes/Program.cs.
- **Determinism:** searching Modes, Combat, Ai, Monster and Sim for System.Math trig, Random, DateTime, Dictionary and HashSet found nothing. Body uses System.Numerics quaternions and a Dictionary of bone names, for the picture only as far as I read. I did not search for rules that read Mover.
- **Numbers:** mass, force and distance products stay finite up to R 5.4e8 m (mass about 7e26). The ladder ends there, so I did not check up to your 1e10 m.

**Not covered**
- **Only parts or search hits:** core/MathF.cs, core/World/Island.cs, core/Food/Food.cs, core/Scale/Skies.cs and Isles.cs, core/Net (PartyNet, FightNet), core/Story (Heavens, StoryRun), core/Play/Lead.cs, core/City, and the menu.
- **Not read:** core/Combat/Army.cs, Hunters.cs and Soldiers.cs.
