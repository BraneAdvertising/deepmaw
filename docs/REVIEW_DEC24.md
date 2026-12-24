# Code review of Dec 24 (read only, nothing was run; every point has to be proved before it is mended)


# Texts a player sees

# DEEPMAW text review (read-only: nothing edited, built or run)

**How to use the table**
- A script checked that every "old" text sits exactly on the line given. Every "new" text is the same length or shorter.
- `\n` and `{...}` are literal code. Paths are relative to `godot/` unless they start with `tools/`.
- **[V]** = recorded voice line. The recording is found by an exact match on the line's text or caption in `snd/vo/lines.json`. Change the matching entry there too, or the line goes silent.
- `godot/game/Net/PartyPages.cs` has its own older wording. The menu switches those pages off (`OwnPages = false`), so I left it out.

**Found while checking facts (from reading the code only, not run)**
- **Seven settings look like they are never saved:** Look speed, Invert look, Vibration, Hold/Press once, Quick presses, Flashing and Hints. The save table at `game/Ui/UiSettings.cs:114-116` does not list them, and I found no other place that saves them. Someone who turns Flashing off for health reasons would get it back at the next start.
- **How to play gives wrong heights:** forms change at R 1.8 / 6 / 17 times 2.3, which is about 4, 14 and 39 m, not 5, 13 and 30 (row 1).
- **"Eat what is smaller than you" is not true:** the limit is 1.25 R against a height of 2.3 R, so about half your height. The HUD's own "eats up to" line shows this (rows 4-6).

## A. Table, worst first

| # | File:line | Old | New | Why |
|---|---|---|---|---|
| 1 | game/Ui/Screens.cs:61 | `{UiSettings.Length(5)}, {UiSettings.Length(13)} and {UiSettings.Length(30)}` | `{UiSettings.Length(4)}, {UiSettings.Length(14)} and {UiSettings.Length(39)}` | untrue numbers |
| 2 | game/Story/StoryGame.cs:152 | `You have fallen too often.` | `Not this time.` | also shown when police catch you or a rival swallows you, so untrue |
| 3 | game/Look/LevelOffer.cs:17 | `"Back" : "F9"` | `"View" : "F9"` | no "Back" button on today's pads, and the rest of the game says View. Better: `UiSettings.PadName((int)JoyButton.Back)`, which also gives Share on PlayStation |
| 4 | game/Ui/Screens.cs:61 | `Touch anything smaller than you to eat it, and you grow. Bite what is too big to swallow.` | `Touch things up to half your size to eat them and grow. Bite whatever is too big to eat.` | untrue |
| 5 | core/Progress/StoryMap.cs:32 | `Touch what is smaller than you to eat it.` | `Touch things half your size to eat them.` | untrue, stiff |
| 6 | game/Ui/Coach.cs:22 | `Touch things *smaller than you* to eat them. *You grow.*` | `Touch things *half your size* to eat them. *You grow.*` | same |
| 7 | game/Story/StoryGame.cs:145 | ` in a moment. Three times in all, for both of you, and it is over` | ` in a moment. Lives you share: Three` | unreadable; "Three" must stay, the code replaces it |
| 8 | core/Progress/StoryMap.cs:64 | `Smash the checkpoints on the red line` | `Smash the roadblocks on the red line` | the goal says roadblocks; "checkpoint" is also the save point |
| 9 | core/Progress/StoryMap.cs:90 | `Atomic breath on a downed FERROX` | `Blast FERROX while it is down` | goal has no verb (also a copy in UiDemo.cs) |
| 10 | game/Ui/Coach.cs:34 | `Your first claw is full: ` | `Your power is ready: ` | nobody knows what a "claw" is |
| 11 | game/Ui/Coach.cs:39 | ` fill this claw: *` | ` unlock *` | gives "Cars unlock Dash" |
| 12 | game/Ui/Screens.cs:61 | `Food fills your claws. ` | `Food unlocks powers. ` | same |
| 13 | game/Ui/Hud.cs:86 | `"hold it "` and `"again and again "` | `"hold "` and `"tap fast "` | urgent text; now reads "[click] tap fast to break free" |
| 14 | game/Ui/PartyScreen.cs:19 | `Who eats the most? Whoever is swallowed comes back after five seconds.` | `Eat the most before 60% of the island is gone. Swallowed? You return.` | the end of the match was never explained |
| 15 | game/Ui/Screens.cs:81 | `Choose the rivals, their number and your size` | `Choose your rivals. Grow until you are a star` | Free Play had no stated goal |
| 16 | game/Ui/Screens.cs:111 | `Type the address your friend sees in the pause menu.` | `Type the address your friend sent you.` | the host copies it in the lobby |
| 17 | core/Progress/StoryMap.cs:48 | `Stay out of the torchlight.` | `Avoid the flashlights.` | a US torch is a burning stick |
| 18 | game/Ui/Coach.cs:30 | `You hardly grow here. The *white sign* leads to where there is much for your size.` | `Not much left here. The *white sign* points to more food for your size.` | stiff |
| 19 | game/Ui/Coach.cs:31 | `The *gold sign* leads to what the goal asks for.` | `The *gold sign* points to your next goal.` | stiff |
| 20 | game/Ui/Coach.cs:37 | `a manhole brings you elsewhere.` | `a manhole gets you away.` | stiff |
| 21 | game/Ui/Coach.cs:28 | `Get houses between you and them, or go under water, until they lose you.` | `Hide behind buildings or dive until they lose you.` | too long during a chase |
| 22 | game/Ui/Coach.cs:26 | `follow the *gold sign* to the *column of light* and eat it before the others do.` | `follow the *gold sign* and eat it before your rivals do.` | too long |
| 23 | game/Ui/Coach.cs:27 | `is a rival that is worn out. Bring it down for a reward.` | `marks a tired rival. Knock it down for a reward.` | stiff |
| 24 | game/Ui/Hud.cs:73 | `"Breath"` | `"Energy"` | the stamina bar clashes with Atomic Breath |
| 25 | game/Ui/Hud.cs:68 | `("jump", "Dive")` | `("jump", "Leap")` | "Dive" means going under water everywhere else |
| 26 | game/Ui/GameLink.cs:147 | `Not ready after all` | `Not ready yet` | odd |
| 27 | game/Ui/GameLink.cs:147 | `"Begin now" : "Begin"` | `"Start now" : "Start"` | the set-up screens say START |
| 28 | game/Ui/GameLink.cs:147 | `Begin alone, a friend may come later` | `Start alone, a friend can join later` | same |
| 29 | game/Ui/GameLink.cs:146 | `The host begins the match.` | `The host starts the match.` | same |
| 30 | game/Ui/GameLink.cs:145 | `"Free place"` | `"Open slot"` | not native |
| 31 | game/Ui/GameLink.cs:145 | `"line cut"` | `"offline"` | not native; tools/port/net_test contains the same words, check it |
| 32 | game/Ui/GameLink.cs:156 | `No word for some seconds` | `Waiting for a signal` | not native |
| 33 | game/Ui/GameLink.cs:159 | `You watch {Who(o.Id)}. ` and `: the next one` | `Watching {Who(o.Id)}. ` and `: next player` | not native |
| 34 | game/Ui/GameLink.cs:159 | `You were swallowed. You come back small` | `Swallowed. You will come back small` | shorter |
| 35 | game/Ui/GameLink.cs:188 | `In the same house: the match stands in your friend's list. If not, they type ` | `Same house: the match shows up in your friend's list. If not, they type ` | "stands in" |
| 36 | game/Ui/GameLink.cs:193 | `Elsewhere: your provider puts several homes behind one address, so nobody can reach you directly. Let your friend open the match, or use a free private network such as Tailscale on both computers.` | `Elsewhere: your internet provider shares one address between homes, so nobody can reach you. Let your friend host the match, or install Tailscale (free) on both computers.` | clearer |
| 37 | game/Ui/PartyScreen.cs:20 | `The connection to the host was lost. This is what your computer knew.` | `Lost connection to the host. These are the last known results.` | odd |
| 38 | game/Ui/PartyScreen.cs:20 | `You have fallen too often.` | `Knocked down too often.` | "fallen" sounds like tripping |
| 39 | game/Story/StoryGame.cs:132 | `ONE MORE FALL AND IT IS OVER` | `ONE MORE KNOCKDOWN ENDS IT` | same word everywhere |
| 40 | game/Ui/Words.cs:58 | `Win without falling once` | `Win without going down` | same |
| 41 | game/Ui/GameLink.cs:270 | `Times you fell` | `Knocked down` | same |
| 42 | game/Ui/Words.cs:59 | `Be chased once at most` | `One chase at most` | stiff |
| 43 | game/Ui/Words.cs:18 | `From now on you can hurt each other` | `You can hurt each other now` | stiff |
| 44 | game/Story/StoryGame.cs:133 | `slim pickings` | `on dry land` | the check is "out of the water"; the player needs that fact |
| 45 | core/Progress/StoryMap.cs:114 | `Kill a rival kaiju` | `Kill a rival` | "kaiju" and "rival" both used; rival wins |
| 46 | core/Progress/StoryMap.cs:130 | `Eat the last kaiju` | `Eat the last rival` | same |
| 47 | game/Look/LevelOffer.cs:17 | `is too much for this computer here.` | `is running slowly here.` | "computer here" is not native |
| 48 | game/Look/Readying.cs:21 | `The first time the pictures are prepared for your graphics card. This can take a minute or two, and the bar may stand still.` | `Preparing the graphics for your video card. The first time can take a minute or two, and the bar may pause.` | "pictures" sounds like photos |
| 49 | game/Look/Prepared.cs:47 | `Preparing the pictures for your graphics card.\nOnly at the first start.` | `Unpacking the graphics for your PC.\nOnly the first time.` | same words as row 48 for a different wait, which makes "only" look false |
| 50 | game/Ui/GameLink.cs:290 | `Your computer is still preparing the pictures.` | `Your computer is still preparing the graphics.` | same |
| 51 | game/Look/Prepared.cs:71 | ` MB of prepared pictures on this computer once, and none of these folders took them:` | ` MB of game data on this computer, but could not write to any of these folders:` | unclear error |
| 52 | game/Safety.cs:29 | `The last start did not finish, so the graphics are on Low now.\nSettings, Picture brings them back.` | `The game did not finish loading last time, so graphics are now Low.\nChange: Settings, Picture.` | stiff |
| 53 | game/Safety.cs:40 | `DEEPMAW cannot draw on this computer yet` | `DEEPMAW cannot run on this computer yet` | "draw" is odd |
| 54 | game/Safety.cs:43 | `Cards from about 2016 on can do it. A log for asking is in ` | `Most cards since 2016 support it. The log file is in ` | not native |
| 55 | tools/port/pack/README.txt:22 | `"The driver does not offer Vulkan": install the newest graphics driver` | `"DEEPMAW cannot run on this computer yet": install the newest driver` | quote the headline players see (goes with row 53) |
| 56 | tools/port/pack/README.txt:59 | `"Your friend has another version": both unpack the same file again.` | `"different versions of the game": both unpack the same file again.` | the game never says the old quote |
| 57 | tools/port/pack/README.txt:65 | `Settings, Graphics: Low, Medium, High, Ultra. It changes at once.` | `Settings, Picture, Graphics: Low, Medium, High or Ultra.` | wrong path; a new level can mean another wait. README-mac.txt:17 has the same path error |
| 58 | tools/port/pack/README.txt:20 | `Easiest to begin with: Free Play.` | `Best place to start: Story.` | Story chapter 1 teaches the game |
| 59 | tools/port/pack/README.txt:44 | `When your friend stands in the list: Begin.` | `When your friend is in the list: Start.` | goes with row 27 |
| 60 | tools/port/pack/README-mac.txt:7 | `DEEPMAW.app lies beside it.` | `DEEPMAW.app appears.` | not native |
| 61 | game/Ui/SettingsPanel.cs:80 | `"Colour-blind"` | `"Color-blind"` | US spelling |
| 62 | game/Ui/SettingsPanel.cs:67 | `"Press once"` | `"Toggle"` | the usual word |
| 63 | game/Ui/SettingsPanel.cs:67 | `"Quick presses"` | `"Rapid taps"` | unclear |
| 64 | game/Ui/SettingsPanel.cs:61 | `Toggle("New music", "Off", "On"` | `Toggle("Tracks", "Old", "New"` | "Off" sounds like no music |
| 65 | game/Ui/SettingsPanel.cs:55 | `"Size of text"` | `"Text size"` | native order |
| 66 | game/Ui/UiSettings.cs:34 | `"Sound off"` | `"Mute"` | it also turns sound back on |
| 67 | game/Ui/Screens.cs:145 | `(4, "Frenzy")` | `(4, "Wild")` | Frenzy is already the combo meter |
| 68 | game/Ui/Screens.cs:217 | `Score, a new best` | `New best score` | native order |
| 69 | game/Ui/Screens.cs:79 | `closed to the game.` | `write-protected.` | unclear |
| 70 | game/Ui/Screens.cs:61 and game/Ui/Coach.cs:42 | `Electric things: ` and `Street lamps and power poles` | `Streetlights: ` and `Streetlights and power poles` | one name, US word |
| 71 | game/Ui/CreditsPage.cs:32 | `Head("Licences")` | `Head("Licenses")` | US spelling; line 33 has "MIT licence" too. The file LICENCES.txt is made by game.sh and mac.sh |
| 72 | game/Look/SpeedTest.cs:86, 89, 90 | `pictures a second` | `frames per second` | the usual word |
| 73 | SettingsPanel.cs:46; Words.cs:26, 34; GameLink.cs:76, 85, 231, 235, 248; SurvivalGame.cs:151; StoryGame.cs:133, 144 | space before `%` in shown text | no space (`60%`) | US style, and the story goals already write 80% |
| 74 | core/Story/StoryTexts.cs:59 **[V]** | `Torch on it now.` | `Light on it now.` | British; needs a new recording |
| 75 | core/Story/StoryTexts.cs:27 **[V]** | `The press were told nine.` | `The press was told nine.` | British; new recording |
| 76 | core/Story/StoryTexts.cs:21 **[V]** | `Swim between the flags.` | `Stay in the shallows.` | a British/Australian beach rule, the joke is lost in the US; new recording |
| 77 | core/Story/StoryTexts.cs:36 and StoryRun.cs:196 **[V]** | ` Ascend."` | `"` | sounds like an order, but there is no key for it; trim the audio |
| 78 | core/Story/StoryRun.cs:266 **[V]** | `Code Grey, ground floor. Code Grey is not` | `Code Gray, ground floor. Code Gray is not` | sounds the same, spelling only |
| 79 | core/Story/Voyage.cs:16 (twice) **[V]** | `CANCELLED` | `CANCELED` | US spelling, sounds the same |
| 80 | core/Story/StoryTexts.cs:16, 22, 24, 26, 28, 30, 34 **[V]** | captions starting `70 cm. ` / `3.7 m. ` / `7 m. ` / `18 m. ` / `46 m. ` / `70 m. ` / `276 m. ` | drop the number, keep the joke | with Imperial on, the goal shows feet and the caption shows meters. Change the caption only; the voice still says meters |

`godot/test/story/Program.cs` contains some of the lines in rows 75, 77, 78 and 80, so update that test with them.

**Too close to another company's work (owner's decision)**
- **"Atomic Breath"** is the best-known move of a very famous Japanese kaiju, and AGENTS.md says nothing may be Godzilla-like by name.
  - `Gamma Breath` is one letter shorter, and `Gamma` for the HUD's `Atomic`. No recorded line uses the word "atomic".
  - Places: UiSettings.cs:33, GameLink.cs:265, Screens.cs:61, StoryMap.cs:88 and 112, StoryGame.cs:135 and 137, HudState.cs, both READMEs. UiDemo.cs and PORT_LOOK.md also repeat goal texts.
- **`1954 · SOMEWHERE IN THE PACIFIC`** (core/Story/Scenes.cs:23, [V]): a 1954 atomic test that wakes a sea monster is that film's year and premise. Use `SOMEWHERE IN THE PACIFIC` and cut the audio.
- "EVENT HORIZON" and "THREE TITANS" are common enough words. I would keep them.

The deadpan newsreel and ticker humor works well. I would not touch it beyond the rows above.

## B. Ten places where a new player will likely be stuck

1. **Powers.** Locked slots show only "Vehicles", "Electric" or "at 12 m". A power needs both food and size, and that is never said. Add to How to play: "Eat the food named under a slot, then grow to the size shown."
2. **Shift does two things.** The hint says "Hold to run", while Settings and the HUD call the same key "Dash". Hint when Dash unlocks: "Hold Shift to run. Tap it to dash."
3. **Survival controls.** The keys change meaning (Q flare, E use, C crouch, Space leap) and How to play has nothing about it. Add a line: "On foot: E use, Q flare, C crouch, Space leap, Shift sprint."
4. **How Free Play ends.** Nothing on screen says you have to outgrow the Earth and eat 80% of the universe. First notice: "Outgrow the city, the sea, the Earth. Eat it all."
5. **Leaving the city (Free Play, chapters 9-10).** "Ascend" has no button. Say: "Swim out to sea. Keep eating to rise."
6. **Chapter 7, "Ambush prey from below" and "Ram FERROX from below".** The keys are missing. Say: "Hold C to dive, swim under a boat, then bite."
7. **Chapter 8, knocking FERROX down three times.** The status only says "knock it down". Say: "Bite and tail-sweep FERROX until it falls. Three times."
8. **Chapter 11, "Step off the Earth".** It sounds like an action but happens by itself once you are big enough and a rival is dead. Say: "Kill a rival, then keep growing."
9. **Rival panel, "1.10×, need 1.3×".** The numbers have no label. Say: "Grow a bit more to swallow it", or for a knocked-down rival: "Down: swallow it now". A downed rival can be swallowed at 1.12×, and the game never tells you.
10. **Frenzy meter and playing online.** The ×2 to ×10 meter is never explained. Say: "Eat fast to keep the frenzy going." In the lobby, "Friend elsewhere" does not read like a button that opens your router. Say "Invite online", with the line "Press it, copy the address, send it to your friend." If you rename it, change GameLink.cs:196 and 202, OnlineGame.cs:35 and both READMEs together.

**Not verified:** how any text looks or fits on screen, the works listed in the credits file, words painted into textures, and the README's "eleven places" and "five to six minutes" for the speed test.


# Rivals, sea hunters, army, street

REVIEW: Combat, Ai, Street, Sea/SeaLife (godot/core)

I only read and searched. Nothing was edited, built, run or committed, so no find has been reproduced and no repair compiled. The percentages are my own judgement. Line numbers were read before my context was compacted, so look at the line again before you edit.

- **Paths:** all are under godot/core/
- **Folders:** soldiers and vehicles live in Combat (Army.cs, Soldiers.cs). SeaLife is Sea/SeaLife.cs, and there is no Army folder. Finds 1-3 are in Modes/Mind.cs, the other reviewer's folder, because that code drives the rivals.
- **Overlap:** none of these 14 is in the "bodies, fights, modes" or "world, city, story" parts of docs/REVIEW_DEC24.md, as far as I read them (long lines were cut off).

## Finds, worst first

**1. Modes/Mind.cs:55 (Flee): a fleeing rival walks towards its chaser**
- **Cause:** movement is `away - 1.3 * edge * radial`. `edge` is 1 when Inland <= 20 and R <= 30. `Island.Inland` measures from the FIRST island's coast only, so this covers the home beach, the open sea and every other island.
- **In play:** if the hero stands on the land side, the sum is about 0.3 long and points at the hero. The rival comes to him at walking pace. Below 0.6 health, 75 % dive instead, which hides part of it.
- **Repair:** slide along the coast, and drop the rule far from home:
```csharp
float I = w.Island.Inland(M.X, M.Z), edge = I < -80 ? 0 : Num.Smooth(120, 20, I) * Num.Smooth(60, 30, M.R);
float ax = dx / l, az = dz / l, ux = M.X / r, uz = M.Z / r, o1 = ax * ux + az * uz;
if (edge > 0 && o1 > 0) { float sd = az * ux - ax * uz >= 0 ? 1 : -1; ax += edge * o1 * (-ux - uz * sd); az += edge * o1 * (-uz + ux * sd); }
M.In.MoveX = ax; M.In.MoveZ = az;
```
- **Sure:** about 88 %, by arithmetic.

**2. Modes/Mind.cs:26 (AtGrips): a rival pushes at a house wall with the hero behind it**
- **Cause:** the comment says no house lies between the two, but only distance is tested (1.5 x Reach, about 3.6 R for equals). `Steer.Bend` is off while AtGrips, and line 101 keeps the fight going while the distance is under 7 R.
- **In play:** worst for small rivals that cannot break houses. They push on for as long as the hero stays there.
- **Repair:** append `&& (g.Cover == null || !g.Cover.Blocks(M.X, M.ChestY, M.Z, o.X, o.ChestY, o.Z))`.
- **Sure:** about 85 %.

**3. Modes/Mind.cs:97 (prey branch): several rivals go for the hero at once**
- **Cause:** there is no `Taken` test here, although Mind.Company.cs:5 says "Never two on the hero".
- **In play:** Free Play with 2-3 rivals. Every rival at least 1.3 x the hero's size within 12 R + 140 m comes together. Turns.cs limits their bites, but `Match.Swallows` and `Seize` ignore turns.
- **Repair:** start the condition with `prey != null && !(prey.IsPlayer && pd > 3 * M.R && Taken(prey)) && (...)`.
- **Sure:** about 90 % on the code. It makes the game easier, so measure balance again.

**4. Ai/Duelist.cs:53, 113, 115 and Mood.Ray at 77-78: rays fired into a house, straight at the hidden hero**
- **Cause:** nothing tests the line of sight before Ray is chosen. A fight can start at up to 12 R + 30 m.
- **In play:** the rival burns a wall for 1.3-2.8 s and shows it knows where the hero is. FERROX does this most.
- **Repair:** add this as the last condition at the three places:
```csharp
static bool Clear(Brawl g, Monster m, Monster o) => m.R > 12 /* bores through */ || g.Walls == null || !g.Walls.Blocks(m.X, m.Y + 1.75f * m.R, m.Z, o.X, o.ChestY, o.Z);
```
  In Mood.Ray, stop when `a.Beam.Lit && a.Beam.Wall && a.RayTime > 0.6f && m.R <= 12`.
- **Sure:** about 88 %.

**5. Combat/Hunters.cs:77: sharks and whales slide over other islands**
- **Cause:** "not onto the beach" steers to `Atan2(h.X, h.Z)`, away from the first island's middle. On the near side of any other island that points inland, and Y = floor + 0.12 L lifts the animal onto the land.
- **Repair:** try `want ± k * 0.5f` for k = 1..6 and take the first direction where `Water(...) >= 0.12f * L + 0.5f`. Keep today's direction only as the fallback.
- **Sure:** about 85 %.

**6. Ai/Duelist.cs:128-129 (Sense) and :60 (Tell): some answers come in 0 s**
- **Cause:** a missed or finished bite, or a dropped guard, is answered in the same 1/60 s step. The chance per opening is 0.1 + 0.9 x Wit: Easy 19 %, Normal 33 %, Hard 86 %.
- **In play:** the rival's own bite wind-up softens it (Normal about 0.55 s at R 5). The normal danger path does wait: Easy 0.47 s, Normal 0.40 s.
- **Repair:** add a field `float gap;`, then `if (!open) { punished = false; gap = 0; } else if ((gap += dt) >= 0.35f * a.Skill.Read && turnNow && ...)`. In Tell, wait `0.35f * Read` after Braced drops.
- **Sure:** 90 % on the fact, 60 % that players notice.

**7. Combat/Hunters.cs:89: every bite on a sea hunter counts twice**
- **Cause:** the test is `a.BitAt >= w.Time - 1.5f * dt`, and Brawl steps before Hunters, so it is true in the bite's own step and the next.
- **Values:** damage is 0.48 x strong instead of 0.24. The animal flees after 2 bites and dies after 3, instead of 3 and 5.
- **Repair:** `>= w.Time - 0.5f * dt`. If balance was fitted with the doubling, also raise 0.24 to 0.48.
- **Sure:** about 95 %.

**8. Combat/Soldiers.cs:58-66: soldiers stand still behind houses or at the water line**
- **Cause:** `s.Angle` is fixed at deployment. One who arrives without a line of sight stands there and never fires. The target search also has no offshore limit (`Army.Threat` has one), so they gather at the shore after a swimmer.
- **Repair:** in the Look block add `if (best != null && !s.Sees && !s.Runs && s.Speed < 1) s.Angle += (id & 1) == 0 ? 0.35f : -0.35f;`. In the search, skip targets with `q.Wade > 0.85f && w.Island.Inland(q.X, q.Z) < -Offshore`.
- **Sure:** about 88 %.

**9. Street/Crowd.cs:120-122: traffic jams for ever at rubble**
- **Cause:** rubble above 0.5 m on the lane sets `free = 0`, and nothing turns the car.
- **Repair:** set `bool barred` when rubble is found with `a <= 4`, and use `barred || !Road(...)` in both tests of line 122, so the car turns round as at a street's end.
- **Sure:** about 80 %. I did not check City/Mounds.cs for whether mounds ever go away.

**10. Ai/Duelist.cs:146 (Shore): the first-island error again, for fighters under R 45**
- **In play:** "home" is the world's origin, so on another island a rival can back into the sea.
- **Repair:** use the rule only when `w.Island.Inland(m.X, m.Z) > -80`. Elsewhere turn towards the foe if the foe stands on land.
- **Sure:** about 80 %, minor.

**11. Combat/Army.cs:194 (Jet): a jet that has passed fires backwards through itself**
- **Values:** it starts 900 m off at 110 m/s with a 5 s reload, so the second rocket falls just after it has passed.
- **Repair:** add `&& MathF.Cos(Num.AngDiff(v.Yaw, MathF.Atan2(m.X - v.X, m.Z - v.Z))) > 0.5f`.
- **Sure:** about 90 %, cosmetic.

**12. Combat/Army.cs:133-140, 183: gunships take off from the open sea when the target swims**
- **Cause:** they start at `max(0, ground) + 0.3` and stand there for 3 s.
- **Repair:** where `HeightAt(x, z) < 0.5f`, start at height `45 + 2 * m.R` with `Age = 3`, set after the reset on line 141.
- **Sure:** about 90 %, cosmetic.

**13. Combat/Brawl.cs:384-389 (Clear): cost of long rays**
- **Values:** it feels the way every 1.5 m, per firing monster and step. R 100 at level 3 is about 1,270 m (845 `Solid` calls), R 230 about 1,900 m. It is skipped only above 3,000 m, and the code's own comment reports up to 16 ms before that limit.
- **Repair:** pass the ray's width, step by `Math.Clamp(0.25f * width, 1.5f, 6)`, and set `lo = t - step`.
- **Sure:** of the counts. I measured no time.

**14. Fixed limits below 32 fighters**
- **Cause:** `Match.Falls/Kills/wasDown/gone` (Modes/Match.cs:51, 114) and `Mind.grudge` (Modes/Mind.cs:20) have 16 places, so the 17th monster throws IndexOutOfRange at Match.cs:97. `Brawl.Sweep` line 305 has `i < 31`, so fighter 31 cannot be hit by a tail.
- **Repair:** make the arrays 64 long and use `i < 32`.
- **Sure:** certain, but not reachable today. The menus allow at most 7 monsters (4 online players + 3 rivals).

## Refuted or fine
- **Targets:** dead ones are filtered out, and Turns.cs lets one attacker bite at a time.
- **Size ratios:** I found none at which a bite, sweep, dash or ray can never hit.
- **Late cosmos:** the `1e9f` ray fault in REVIEW_DEC24.md is a separate matter and still stands.
- **Bad numbers:** I found no way to NaN in the files I read.
- **Vehicles** do not see or shoot through houses, and chases end.
- **Second match:** no code in core or game writes the tuning statics I searched for.

## Cost per step at 32 fighters
These are hand counts, not measurements.
- Duelist and Turns about 2,000 tests, vehicles about 2,000, soldiers about 3,000.
- Crowd about 35,000 distances, SeaLife about 13,000.
- Nothing stands out except the ray in find 13.

## Open
- **Seeking through houses:** Mind.cs:104 (Seek) refreshes the hero's true place every 0.3 s through houses. I left it out of the finds because it may be intended. Changing it also needs an "arrived, not found, go and eat" rule.
- **Not checked:** whether one Brawl is reused in an online rematch.



# Rules: what nobody had read

Read-only review of the left-out parts of godot/core. Nothing was edited, built or run. Every find comes from reading only and none was reproduced. All paths are under godot/. I checked REVIEW_DEC24.md and found none of these seven in it.

## Finds, worst first

**1. A story checkpoint is never written to disk when it is made**
- **Where:** core/Story/StoryRun.cs:274 (`Save`) and game/Story/StoryGame.cs:147.
- **Cause:** `StoryRun.Save` only sets `Profile.Check = Checked = c` in memory. StoryGame calls `Keep.Save()` only when a chapter is won (:147) and on "From the start" (:154). The other callers of `Keep.Save` / `Keep.Finish` are the end of an ordinary match, the story pages of the menu, and `Tell`, where it erases the checkpoint. The Quit path saves nothing.
- **In play:** chapter 10, "Outgrow the ISLES" (5,914 m) is reached and the checkpoint made. The player goes to the title and quits, or the game crashes. At the next start the checkpoint is gone and chapter 10 begins again at its entry size (276 m by default). It survives only if something else happens to save first. `Tries++` in `Lose` (:282) is lost the same way.
- **Repair:** in StoryGame add a field `Checkpoint kept;` and put this in `Panel()` just before the Lost/Won line:
  `if (Run.Checked != kept) { kept = Run.Checked; if (dir == null && bot == null && (Linked == null || Run.Profile == Keep.Now)) Keep.Save(); }`
- **Sure:** 97 %. I searched every `Keep.` call in game/.

**2. Opening any chapter from the list deletes the checkpoint of the chapter in progress**
- **Where:** game/Ui/GameLink.cs:113 (`Tell`) and core/Story/StoryRun.cs:274.
- **Cause:** `if (!goOn && save.Check != null) { save.Check = null; Progress.Keep.Save(); }`. The chapter list passes `goOn = false`.
- **In play:** with a checkpoint in chapter 10, clicking chapter 2 to replay it silently erases the chapter 10 checkpoint and writes that to disk. A checkpoint made during the replay would overwrite it as well.
- **Repair, three parts:**
  - In `Tell`: `if (!goOn && save.Check?.Chapter == id) {...}`
  - In `StoryRun.Save`, replace the last statement: `Checked = c; if (Profile.Check == null || Profile.Check.Chapter == Chapter.Id || !Profile.Done.Contains(Chapter.Id)) Profile.Check = c;`
  - In StoryGame.cs:152, so that a replay can still offer its own checkpoint: `check = Run.Profile.Check?.Chapter == Chapter.Id ? Run.Profile.Check : Run.Checked`
- `Rewards.Finish` already clears only the checkpoint of its own chapter, so it needs no change.
- **Sure:** 97 %.

**3. "Swallow every rival" is given without swallowing every rival**
- **Where:** core/Modes/Stars.cs:16, `new(Goal.SwallowAll, kills >= g.Setup.Rivals.Count)`.
- **In play:**
  - With 0 rivals, 0 >= 0 is true. Any Free Play match that ends, also by the clock or a defeat, gives the star and the lasting medal.
  - In the wide world rivals come back after 120 s, so swallowing the same one twice counts as two.
- **Repair:** count different victims:
  `var eaten = new HashSet<int>(); foreach (var n in g.Notices) if (n.What == News.Swallowed && n.Who == g.Hero.Id) eaten.Add(n.Whom);`
  then `new(Goal.SwallowAll, g.Setup.Rivals.Count > 0 && eaten.Count >= g.Setup.Rivals.Count)`.
  `Rewards.Of` reads the same notices the same way. The only `Notices.Clear` I found is in Rehearsal.
- **Sure:** 97 % for 0 rivals. About 85 % for the double count: I did not check that a returning rival keeps its id.

**4. In space the hero can dive without a bottom and is safe from every rival there**
- **Where:** core/Monster/Monster.cs:161-163 (`Fall`) and core/Monster/Monster.Dive.cs:26.
- **Cause:** in space the ground is -1e10 and `sea = 1.25 R`, so `Depth` is about 1e10 and `deep` is always true.
- **In play:** holding dive in chapters 12 and 13, or in Free Play off the Earth, sinks the hero at half its pace for as long as the key is held. Below about 1.2 R it is `Hidden`, so rivals ignore it. Beyond 1.6 R nobody can swallow it, and it can eat almost nothing. It is not a trap: on release it rises at 0.4 of its pace, so coming up takes about 1.25 times as long as going down.
- **Intent:** the port notes say of the web version's swimming "not in space".
- **Repair:** `bool deep = Depth > 1.27f * R && g > -1e9f;`
- **Watch for:** `deep` is used again lower in `Fall`, for the plunge after a jump. In space that part would then set `Vy = 0`, which looks right to me.
- **Sure:** 85 %. I found nothing that masks `In.Down` in space.

**5. "Restart" in the pause menu does not restart a story chapter**
- **Where:** game/Story/StoryGame.cs:32 with :27.
- **Cause:** Restart calls `Open(Chapter, null)`, but `_Ready` then does `From ??= save.Check` when the checkpoint belongs to this chapter. "From the start" on the defeat screen sets the checkpoint to null first, for this very reason.
- **In play:** after a checkpoint, Restart goes back to the checkpoint and never to the chapter's start.
- **Repair:** `ui.Restarted += () => { if (dir == null && bot == null && save.Check?.Chapter == Chapter.Id) { save.Check = null; Keep.Save(); } Open(Chapter, null); };`
  If going to the checkpoint is what you want, rename the button instead.
- **Sure:** 95 % about the behaviour. Whether it is intended is your call.

**6. Free Play in "The city" can be set up so that it never ends**
- **Where:** core/Modes/Match.cs:139-147 (`Judge`).
- **In play:** choose Free Play, "The city", no time limit (the default), and either 0 rivals or "Fighting starts: Never". The 90 % devoured ending is for Feast only, there is no clock, and with Truce = float.MaxValue nobody can be swallowed. The only way out is the pause menu. The match then keeps `Ending.None`, so `Rewards.Of` records nothing: no stars, score or tallest.
- **Repair:** in the devoured line use
  `(Setup.Kind == ModeKind.Feast || Setup.Kind == ModeKind.Free && !Wide && (Minds.Count == 0 || Setup.Truce > 1e9f)) && Devoured >= 0.9f`
- **Sure:** 95 % about the logic. It may be meant as a sandbox.

**7. Skipping in the first 0.4 s of a scene silences it without skipping it (small)**
- **Where:** game/Story/StoryGame.cs:62 and core/Story/StoryRun.cs:128.
- **Cause:** `SceneRun.Skip` refuses before 0.4 s, but `film.Skipped(); voice.Hush();` run anyway. They remove the title card and stop the voice.
- **In play:** a player still pressing a button when a scene starts sees it run on without its card and first line.
- **Repair:** let `StoryRun.Skip()` return bool (false on both early returns). In the solo branch: `else if (!Run.Skip()) { GetViewport().SetInputAsHandled(); return; }`
- **Sure:** 90 %.

## Dropped after checking
- **`Profile.Num` clamps at 1e18:** harmless. No saved value gets that high. Chapter 13 has only one required goal, so it never makes a checkpoint, and `Tallest` uses the true size, not the told one.

## Suspected, not proven
- `Suburb.Branch` avoids gardens but not the `taken` areas, so a side street could be painted through a warehouse row. Farm lanes avoid only paved ground and could cross another farm. Both would be mostly cosmetic.
- `Rewards.Finish` overwrites the entry of the next chapter on a replay, also with a smaller hero. The comment there suggests this is intended.
- `MoveK` is 0 while a monster is headless, so one that loses its head under water would hang there until that ends. I did not check whether this can happen.

## Read and found clean
- **Story:** Scenes and Scene (line counts match the texts, cues survive a skip, no scene that hangs), Crossings, StoryTexts, Voice.
- **City:** Doors, FarHouses, FarPlan, Joiner, Kinds, and Suburb apart from the above. No endless loop, and no far blocks in each other or in water.
- **Others:** Pack, Play, Sound, SafeFile (beyond what REVIEW_DEC24 has), Fingerprint, Rehearsal, MatchSetup.
- **MathF:** sine and cosine give NaN from |x| >= 1e9. `Sea.Height` guards at 1e8, and I found no other caller with such large values in what I read.
- **State into a second match:** the mutable statics are tuning values, the kit cache, `StoryNet.Voice` and the rehearsal counter. None carries play over.

**Read only in part, so not vouched for:** City/Ruin.cs (most of it; no fault seen), City/KitData (generated data, first parts only), Story/StoryPilot.cs (only the start of its lines; a test player).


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



# Online code against broken packets

Read-only review of godot/core/Net and godot/game/Net. Nothing was built, run or edited. The checkout moved while I read (merges by others). Line numbers match core/Net and game/Net as of 8896f791, unchanged at 1f5280cb. "Sure" means read in the code and its callers, not reproduced.

## Windows and Mac: was broken, repaired by 8896f791
- **Before:** `NetConst.Build` was the module id. The online lane's log says it measured four publishes of one source and got four ids, so a Windows and a Mac player would have been refused ("different versions").
- **Now:** a target in core/Core.csproj hashes the text of all core sources, sorted, with folder and line endings ignored. NetTypes.cs:153 uses `SourcePrint.Number`. By reading, this is right: game.sh and both halves of mac.sh get the same number from the same core sources. I did not measure it.
- **What remains:**
  - Any package built before 8896f791 refuses every newer one, and its Windows and Mac files refuse each other. Rebuild both.
  - The hash includes comments. If game.sh and mac.sh run on different commits and any core file differs, the players refuse each other.
  - Smallest guard: at the end of both scripts, print `grep -o 'Number = [0-9]*' core/obj/ExportRelease/net10.0/SourcePrint.cs`, and release only if the two are equal.

## Findings, worst first

**1. A friend who leaves and comes back is out for good after being swallowed (Feast, Free).** core/Net/PartyNet.cs:105, 111, 75; WorldSim.cs:42
- `_goneFor[actor] = true` is set when a player leaves with a goodbye, or 60 s after a cut line. It is never cleared.
- `Join` gives the returning player, or a new one in that seat, the same body. With 2 seats (the menu's default) it is always the same body.
- Left in the lobby and came back: plays normally, but the first swallowing is final. The screen says "You come back small", with a 1 that never ends.
- Left during play and came back when no unused seat is left: the body is dead at once and stays dead.
- Related: whoever joins in the 3 s countdown never gets `_lived`, so they do not come back either and are missing from the result.
- Repair in `Sat`, replacing the last `if`:
```
_goneFor[actor] = false; Monster m = World.Monsters[actor]; if (!m.Alive && !_lived[actor]) m.Alive = true;
bool on = Stage is PartyPhase.Play or PartyPhase.Countdown;
if (on && !_lived[actor]) Dress(m, Spot(actor), Match!.Setup.StartR);
else if (on && !m.Alive && Returns && _back[actor] <= 0) _back[actor] = ComeBack;
```
- Sure: very. I saw no test for leaving and coming back in Parties.cs.

**2. Dead or silent connections fill the host's few places; friends cannot come in or come back.** game/Net/PeerTransport.cs:22, 30, 55; core/Net/HostSession.cs:102
- ENet gets `guests + 2` places, which is 3 in a duel. A connection that never says Hello is never dropped.
- With "Friend elsewhere" open, three silent strangers block the match for as long as they stay.
- It can also happen without strangers. `Drop` disconnects politely, and with `SetTimeout(32,130000,180000)` a dead line should keep its place for 2 to 3 minutes. Two or three cut lines in that time, and the friend's 40 s of trying find no place.
- Repair:
  - `CreateServer(port, guests + 16, 2)`.
  - `DisconnectPeer(peer, true)` in `Drop`. Every caller has already called `Leave`.
  - In `HostSession`, note the tick at `Connected` for each peer, forget it when seated or `Gone`, and `Drop` whoever is unseated after 10 s. Refused guests then go too, after they have had their answer.
- Sure: very for the missing Hello limit; fairly for how long ENet keeps a dead place (engine knowledge, not checked).

**3. One guest that never finishes loading stops the host from starting, for ever.** HostSession.cs:51, 79; PartyNet.cs:68 (`AnyLoading` in `Start`)
- The 120 s limit counts silence, but a loading guest keeps sending inputs, and those renew `LastHeard`. If its world build throws, or it is hostile, `Awake` never comes. The button stays on "A friend is still loading" and there is no kick.
- Repair: add `Came` to `Guest`, set it to `Tick` in `Hello`, and use `Loading => seat > 0 && _g[seat].In && !_g[seat].Awake && Tick - _g[seat].Came < 180 * NetConst.Rate`.
- Sure: very for the logic; how often it happens is unknown.

**4. The host closes the window: guests see "Connection lost" for up to 40 s instead of the result.** game/Net/OnlineGame.cs:229, 65
- `Farewell` only queues the result and the goodbye, then the program ends. The menu's Leave is fine because it waits 0.4 s.
- Repair: `if (what == NotificationWMCloseRequest) { Farewell(); _t?.Flush(); OS.DelayMsec(100); }`
- Sure: fairly. It rests on ENet throwing away its queue on close; test it once with two programs.

**5. The list of matches in the house goes stale.** game/Net/LanFinder.cs:25; game/Ui/Screens.cs:128; OnlineGame.cs:85
- Found matches never expire, and the list is redrawn only when their number changes. A closed match stays clickable ("nobody answers"). One seen as full stays greyed out after a place is free. Any device in the house can also grow the list without limit.
- Repair: store the time of the last answer, remove entries older than 4 s in `Update`, take at most 32, and redraw when a text of name, players and seats changes instead of `Count`.
- Sure: very.

**6. The host crashes while the next match is being made: guests wait 2 to 3 minutes without a word.** core/Net/GuestSession.cs:54
- After `Again` the guest is `Connecting`, which has no time limit of its own. "Waiting for" and "Trying again" are not shown in that state. Only ENet's 130 to 180 s ends it.
- Repair: before the return in line 54, `if (State == GuestState.Connecting && (_knocking += Math.Min(seconds, 1)) > 90) State = GuestState.Lost;`
- Sure: very that there is no limit. The 90 s is a guess; it must be longer than the slowest host's loading.

**7. A hostile guest can grow the host's memory and delay everybody's changes.** HostSession.cs:109-110; core/Net/TownNet.cs:26, 32
- Each `Card` with a new name and each `Doubt` about a damaged house adds lasting entries to `_log`, with no limit on the rate. They go to every guest and to all who join later, at most 4 packets a step, so real changes queue behind them.
- Repair: a counter per guest for `Card`, ignored above 40 and reduced by 1 every 15 ticks. In `Doubted`, ignore a house that was answered less than 120 ticks ago.
- Sure: very for the growth. It needs a guest who is already seated.

**8. A hostile host can freeze or break a guest's game.** TownNet.cs:64 (`Become`); WorldSim.cs (`Show`, `PredictBody`)
- A negative room number (`e.B >> 16`) indexes outside the house. It throws before `_hitAt` moves on, so it throws again in every picture. The species from the snapshot is cast unchecked, and arrays are indexed with it.
- Repair: `if (from < 0 || id >= ...) return;` in `Become`, and `Math.Clamp(a.Species, 0, 3)` in `Show` and `PredictBody` (after the `Walker` check).
- Sure: very for the first, fairly for the second. Low priority.

## Looked for and not found
- **Lengths and indexes from guests:** `BitReader` gives zeros and `Bad` at the end. Names, ticks, acks, house numbers and species are checked or clamped before use.
- **Endless loop from a packet:** every `while (r.Bool())` ends on `Bad`, and `VarU` stops at 32 bits.
- **An exception that ends the host's match:** I found no guest packet that throws. The lane's own test sends 20 000 rubbish packets, but against the stand-in world (ToySim), not WorldSim.
- **A guest moving others' monsters:** inputs, cards and look-back go by the sender's connection only. The seat token is random and never sent to other guests. Oversized movement is cut to length 1 in Monster.cs:66.
- **Host stands still:** guests see "Waiting for" after 2 s, count as lost after 15 s, try for 40 s, then get their own result.
- **By design, worth knowing:** when no other seat is free, a newcomer can take the place kept for a cut friend, together with that friend's body (last loop in `Hello`). It lets a friend who restarted the game come back, so I would leave it.

If time is short, do 1, 2 and 3 first.



# Shaders: bad numbers

Shader review of godot. I read every shader in shaders/ and speedtest/shaders/, plus most of the C# that feeds the candidates. It was reading only: nothing was run, built or changed. No fault below has been seen on screen and no replacement has been compiled.
Paths are relative to godot/shaders/.

"Certain" means the maths allows the invalid input and nothing upstream prevents it. How often it shows depends on the card.
Cause of 1-4: the dot of two unit vectors can round to 1.0000001, so 1 - dot is a hair below 0. That hits single pixels where a surface faces the eye exactly.

## A. NaN, certain, worst first

1. **sea/sea.gdshader:71** (feeds the pow at :94)
   - When: looking steeply down on water. The player's pitch goes to 1.35 rad (game/Input/Controls.cs:42), so the point straight below can be in the picture.
   - Seen: fres turns NaN and goes into colour and emission, giving a flickering white ball on the sea.
   - Fix: `float nv = clamp(dot(normalize(mix(Ns, vec3(0.0, 1.0, 0.0), 0.6 + 0.3 * melt)), Vw), 0.02, 1.0);`

2. **scale/orb.gdshader:24** (feeds the pows at :24, :63, :64, :66)
   - When/seen: the middle of any planet, moon, rock or star. NaN times air = 0 is still NaN.
   - Fix: `mu = clamp(dot(N, VIEW), 0.0, 1.0)`

3. **look/far_sea.gdshaderinc:7** (feeds SPECULAR at :9)
   - When/seen: the sea point right below the eye, from high up or space.
   - Fix: `float nv = clamp(dot(up, v), 0.02, 1.0)` in place of `max(dot(up, v), 0.02)`; the rest of the line stays.

4. **sea_life/jelly.gdshader:13**
   - When/seen: every clear animal has a point facing the lens; alpha and emission turn NaN.
   - Fix: `float rim = pow(max(1.0 - abs(dot(normalize(NORMAL), VIEW)), 0.0), 2.2);`

5. **story/beam.gdshader:6** (police torches)
   - When: `far` is clamped only in the vertex stage. The cone is 10 m high (game/Story/PoliceView.cs:15), so far is exactly 1 on its end ring and can interpolate past it. blend_add.
   - Fix: replace `pow(1.0 - far, 1.7)` with `pow(max(1.0 - far, 0.0), 1.7)`

6. **look/bolt.gdshader:18**
   - When: Bolt.cs:16 sets UV.x to exactly +-1 at the ribbon's edge. Additive and bright.
   - Fix: `halo = pow(max(1.0 - x, 0.0), 3.0)`

7. **kaiju_jet.gdshader:8**
   - When: the tip of the jet; FerroxJets.cs:13 gives y exactly 0..1. Additive.
   - Fix: `fade = pow(max(1.0 - along, 0.0), 1.6)`

8. **pow(negative, 2.0) over whole areas.** Undefined by the language, but many compilers turn it into x*x, so it can look right on one card and break on another. Add `float hump(float a) { return exp(-a * a); }` to both files, then:
   - scale/cloud.gdshader:21 (half of every comet tail): dust `hump((off - 0.22 * along * along) / (0.05 + 0.22 * max(along, 0.0)))`, gas `hump(off / (0.025 + 0.05 * max(along, 0.0)))`
   - scale/cloud.gdshader:26 (inside of a sun's arcs): `hump((length(u - m) - size) * 130.0)`
   - scale/cloud.gdshader:35 (burst stars): `shell = hump((in_ - 0.93) * 6.5), shock = hump((in_ - 1.10) * 34.0)`
   - scale/orb.gdshader:13 (inside of craters): `rim = hump((d - 1.05) * 4.0)`
   - scale/orb.gdshader:41 (Jupiter's spot): `hump((r - 1.12) * 5.0)`
   - scale/orb.gdshader:64 (rim of the black hole): `hump((mu - 0.16) * 16.0)`

9. **sea/life.gdshader:28** (very likely)
   - When: far from the origin, a pixel on a near animal is smaller than the float step of world position (about 1 mm at 10 km, 8 mm at 100 km). The derivatives become 0 or parallel, and normalize gives NaN.
   - Seen: white sparks on fins.
   - Fix: compute the face normal in view space with a guard. Declare in this order: `vec3 n = normalize(wn), fc = mat3(INV_VIEW_MATRIX) * cross(dFdy(VERTEX), dFdx(VERTEX)), face = dot(fc, fc) > 1e-30 ? normalize(fc) : n` and keep the remaining declarations.

## B. Certain, but not NaN

10. **city/ground.gdshader:106 and :111**
    - When: the texture size passed to lay() changes with distance, so uv = position / size(distance) shears.
    - Seen: meadow 20-80 m and beach 12-60 m from the lens looks squeezed and slides as the camera moves. Worse the further one is from the town's middle.
    - Fix :106: `lay(2.0, 3.0, 1.0, g, gn); lay(2.0, 9.0, smoothstep(20.0, 80.0, dist), g, gn);`
    - Fix :111: `lay(3.0, 1.6, 1.0, s, sn); lay(3.0, 6.0, smoothstep(12.0, 60.0, dist), s, sn);`
    - Cost: three more texture reads for each.

11. **city/front.gdshaderinc:12 and :19** (same pattern in speedtest/shaders/building.gdshader:34, :41)
    - When/seen: fwidth of a fract() value jumps at the wrap, giving a faint 1-2 pixel line between bays and storeys.
    - Fix :12: `w = fwidth(g) * vec2(half_w * 2.0 / bays, 3.5) + 0.004`
    - Fix :19: `w = fwidth(g.x) * half_w * 2.0 / n + 0.004`

## C. Possible, less sure

- **sin/cos slightly outside -1..1** (Intel cards; from memory, not checked).
  - sea/beach.gdshaderinc:18: `k = max(0.5 + 0.5 * sin(ph + 0.45 * sin(ph)), 0.0)`
  - Wrap the base of the pow in `max(..., 0.0)` in kaiju_space.gdshaderinc:13, scale/cloud.gdshader:43 (twice), fx/ray.gdshader:22, sea/jelly.gdshader:7, sea/specks.gdshader:10 (twice).
- **sea/drift.gdshader:12**, low to medium: age can round to 1. `pow(max(1.0 - d.x, 0.0), 1.4)`
- **look/sky.gdshader:27**, medium: 0/0 straight down, only at extreme height (about 3.7e10 m, or 3.7e7 m once the Earth is swallowed). `fine = max(min(1.0, 0.42 * sqrt(max(1.0 - dip * dip, 0.0)) / max(dip, 0.05)), 1e-4)`
- **sea/sea.gdshader:32**, uncertain: with the sea some 4 million m from the origin, p + e == p, so the normal is NaN; normals are coarse from about 1 million m. `e = max(0.10 + 0.012 * away, 1e-6 * max(abs(p.x), abs(p.y)))`. I did not check whether the hero can be that far out while waves are drawn.
- **Unguarded normalize**, low: scale/orb.gdshader:15, story/beach.gdshader:24, street/person.gdshader:48. Use the guard rock and coral have: `vec3 m = abs(d) * n - g; return dot(m, m) > 1e-30 ? normalize(m) : n;`. sea/sea.gdshader:88 needs the same kind of guard on its cross product.
- **Very low**: scale/orb.gdshader:48, exact pole of Mars, `normalize(p.xz + 1e-6)`. fx/ray.gdshader:28, looking exactly along the ray.
- **look/pool.gdshader:7**: on the lowest quality level Lights = 0, so `real` = 0 (Lamps.cs:56) and smoothstep gets equal edges. That is undefined, though in practice it gives 1, which is wanted. Safe: `k = smoothstep(real * 0.65, real * 0.95 + 0.01, distance(c, CAMERA_POSITION_WORLD))`
- **Missing bend**, medium: sea/splash, sea/spray and sea/thrown do not follow the bent sea. It matters only above 250 m eye height; a splash 5 km off can hang up to about 39 m above the water. Include `../look/ball.gdshaderinc`, then:
  - splash:25: `vec3 at = ball(MODEL_MATRIX[3].xyz) + c`
  - spray:8: `vec4 c = VIEW_MATRIX * vec4(ball(MODEL_MATRIX[3].xyz), 1.0)`
  - thrown:9: end with `VERTEX = bend(VERTEX, MODEL_MATRIX);`
- **Mip seams**: lay() inside the pavement/road branches of city/ground.gdshader may give thin seams at kerbs on some cards.

## D. Checked and refuted

- look/dome.gdshader:21-22 (0/0 when cv = 0): cover is never below 0.44 (Look.cs:86), so cv stays at about 0.14 or more.
- city/isle.gdshader:38, city/dust, ruin, puff, shore, blast, deck, mist, rain, grass, plant, rock, car: inputs are clamped, flat or guarded.
- look/beam.gdshader (head lamps) is already repaired.
- street/person.gdshader:29, division by k: the crowd sends at least 0.02, and 1 for far figures (CrowdView.cs:55). Not checked for CastView, eaten people, or fx/soldier.gdshader:21.
- Loops: every one has a constant or uniform limit.
- Other shaders without bend (story/*, plants/leaffall, sea/coral, sea_life/*, prints) seem to be seen only from low or close, where the drop is about 0. I did not prove this for each.
- smoothstep with reversed edges is used on purpose throughout. Formally undefined, works in practice.

Do 1-7 first: small clamps that cannot change a valid pixel. Item 8 should look the same wherever it already works; 10 and 11 change the picture, so compare before and after.



# Views and memory

Read-only review of World, City, Street, SeaLife, Story and Look in godot. Nothing was edited, built, run or committed. Everything below comes from reading the code; nothing was seen on a screen. Paths are relative to that godot folder.

Six finds survived my own refutation, worst first. The first two share one cause.

**1. game/Story/StoryGame.cs:57 `Open`: the old chapter clears statics the new one has just set**
- **Cause:** `GetParent().AddChild(n); QueueFree();` runs the new chapter's whole `_Ready` first. The old `_ExitTree` runs at the end of that picture. "Try again", "From the checkpoint", restart in the pause menu and "Next chapter" all go this way.
- **What the player sees:**
  - **a) Hospital chapter ("mercy") played again:** it rains inside the hospital wherever the roof is hidden from the picture. The new WardView sets `Rain.RoofSize` (Story/WardView.cs:111), then the old one sets it to zero (:113). It is set nowhere else.
  - **b) Any chapter opened from another:** every piece of debris laid down during play is drawn twice, as the proper chunk plus a plain tinted ball. Stage.cs:23 sets `DebrisView.On = true`, then the old view sets it false (Fx/DebrisView.cs:20). `FoodView.Late` reads it live and takes the debris as well.
- **It should also show in the log:** the "TWO Quality nodes" error (Look/Quality.cs:80), because the old Quality is still in the tree and not yet queued for deletion.
- **Repair** (one picture later, old one out first):
```csharp
bool opening;
void Open(Chapter c, Checkpoint from)
{
    if (opening) return; opening = true; Input.MouseMode = Input.MouseModeEnum.Captured;
    Callable.From(() => { var p = GetParent(); p.RemoveChild(this); QueueFree(); p.AddChild(new StoryGame { Chapter = c, From = from, Name = "Story" }); }).CallDeferred();
}
```
- **Sure:** very, about the order and both statics. GameLink.Stop and OnlineGame.cs:128 already call `RemoveChild` first, so only the single-player story has this. The deferred call is there because `Open` is called from a button inside the node being removed; I have not run it.

**2. game/Look/Ball.cs:31 `Again()` is called only from IslesView.cs:42: the bent Earth of a space match stays for a chapter without far islands**
- **What the player sees:** they leave the Earth in Free Play, or play the space chapters, then start chapter 9 (or another chapter without Isles) in the same program. Once the camera is above 250 m, the city bends round the old point and sinks away or curls up. Below 250 m nothing shows.
- **Cause:** `Ball.Top`, `shrink` and `mouth` are static. `World.Isles` is made in the story only by Voyage and Heavens, so StoryGame.cs:30 creates no IslesView in the other chapters. `Ball.Follow` still runs from Stage.Draw. Chapter 9 ends at a hero of 276 m (R = 120), whose camera arm is about 580 m, so by my arithmetic the eye is near 300 m.
- **Repair:** first thing in `Stage._Ready` (World/Stage.cs:23): `Ball.Again(); Deck.Off = false;`. Stage is added before IslesView and before `NoEarth` in both Main and StoryGame, so nothing set later is lost.
- **Sure:** high on the stale state, fairly high on the visible effect. It needs that order of play, so it is rare.

**3. game/City/DustView.cs:10: dust of breaking houses vanishes at far towns**
- **What the player sees:** at most towns of the first sea, the dust is missing when the camera looks away from the first island, and comes back when it turns.
- **Cause:** the box is fixed at ±4000 m round the origin. HouseView also breaks the houses of far towns, which lie about 2.9 to 33 km out (Isles.cs: 34 to 386 units of about 86 m).
- **Repair:** `CustomAabb = new Aabb(new Vector3(-6e4f, -200, -6e4f), new Vector3(1.2e5f, 3000, 1.2e5f));` (FarPeople and FarCars already use ±6e4).
- **Sure:** high.
- **Same pattern outside my folders, callers not checked:** Fx/DebrisView.cs:29, Fx/ArmyView.cs:19 and Fx/SoldierView.cs:21 (±3000); Fx/Sparks.cs:17 and :46, Fx/Puffs.cs:37 (±5000); Sea/Drift.cs:24 (±4000). Debris, sparks and puffs matter most, because they also come from houses.

**4. game/Look/Quality.cs:103 `Refresh()`: shadows blink for one picture when rain or mist begins or ends**
- **What the player sees:** all sun shadows go coarse for one picture.
- **Cause:** `Refresh` sets the shadow distance to the level's maximum (800 m on High). Look.cs:156-157 calls it whenever `WantAir` or `WantSsr` flips. That is after `Stage.Draw` -> `Look.Fit` set the fitted distance (from 60 m) in the same picture, because the parent's `_Process` runs before the child's.
- **Repair:** in `Refresh` use `sun.DirectionalShadowMaxDistance = MathF.Min(sun.DirectionalShadowMaxDistance, l.ShadowFar);`. `Fit` sets the right value every picture anyway.
- **Check first:** FarLook.cs:10 reads this distance once as its base; see that it still gets a sensible value.
- **Sure:** high on the order, medium on how noticeable it is.

**5. game/World/Stage.cs:61-71 `Warm`: no try/finally**
- **What the player sees:** only if the loading tour throws: the match starts at the tour's last stop (perhaps 22 h and rain, or another quality level). `look.Warming` stays true, so mist, clouds and the far sea are drawn all the time.
- **Cause:** Main and StoryGame both catch the exception and go on, but nothing is put back.
- **Repair:** wrap the tour loop in `try { ... } finally { look.Warming = false; look.Hour = hr; look.Now = sky; q.Set(was); cam.GlobalTransform = at; EmptyGuard.Loading = false; }`.
- **Sure:** certain by reading; I know of nothing that makes it throw today.

**6. game/Story/WardView.cs `Apply`: a hidden wall that breaks is not seen falling (small)**
- **Cause:** a wall hidden for the camera is set to ShadowsOnly. Once it is down, `Draw` skips it (`if (q.Down) continue`), so it falls as a shadow only.
- **Repair:** in `Apply`, after `m.Reparent(this)`: `m.CastShadow = GeometryInstance3D.ShadowCastingSetting.On;`.
- **Sure:** high that it happens; it may even be wanted when the wall is right before the lens.

**VisibilityRangeEnd, every use in the tree**
- No further case of today's fault in my folders.
- **Ranges that allow for the piece's size:** Lamps, FarTownView, TownView.
- **One object each:** HouseView, SeaAnimal, CordonView, WreckView.
- **Already repaired:** ShoreView and CastView.
- **Scale/IslesView.cs:50 and IsleTrees.cs:46:** look wide enough, but I checked them only roughly.

**Suspected and refuted**
- Home-island nodes used after the island is swallowed: they are only hidden, never freed.
- Far houses drawn both whole and broken in the story: StoryGame does call `stage.Far(isles)`.
- SeaCast and ReefCast boxes: that life exists only round the first island (half width 980 m), and it stops when the island is gone. School is used only by a demo.
- AbyssView ring and ReelStage cloud boxes fit.
- CastView missing a figure for a late medic or officer: both are added beforehand.
- Static events (`Quality.Changed`, `Quality.Higher`, `KaijuView.Chewed`) are all unsubscribed.
- Worker threads in HouseView and MoundView only build ArrayMeshes and hand them over through queues, with exceptions caught.

**Read and clean apart from the finds above**
- **World:** Stage, Herd, PlantsView, RocksView, LeafFall, Blown, IslandView, FoodView, Surfaces, Unveil, MeshTools.
- **City:** HouseView, DustView, MoundView, TownView, FarTownView, FarTown.
- **Street:** CrowdView, FarPeople, FarCars, FurnitureView, Umbrellas, PeopleSet, AnimalsView, BoatsView, Guests, BeachCrab.
- **SeaLife:** all four views.
- **Story:** all views, VoiceBox and StoryGame.
- **Look:** Look, Quality, Lamps, ShadowGuard, EmptyGuard, LevelOffer, Sized, Ball, Deck, Rain, Mist, FarSea, SkyDome, Bolt, HeadLamps, FootShade, Readying, Prepared, Beforehand, QualityRules.

**Not read, or only skimmed**
- **Not opened:** World/PlantMeshes, Mesher and LookStandIn; City/TownShapes; Street/CarShapes and StreetShapes; Look/Lap, Names, Race, Soak and SpeedTest; all demos.
- **Skimmed:** Look/Tones, CardBook and PlainMaterials; the end of Story/FilmView.
- **Shaders:** only the lines a find needed.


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


# Rules: world, city, story

Read-only review of `godot/core`. Everything here comes from reading. Nothing was built, run or edited, so no find has been reproduced. The review took longer than 15 minutes, and part of the area is unread (list at the end). All paths below are under that core folder.

**No goal was found that is truly impossible.** Six finds survive, worst first. Only the first is serious.

## Finds

**1. Chapter 11 (WORLDBREAKER): after a retry, a goal that is already ticked must be done again, and nothing says so**
- **Where:** `Story/StoryRun.cs:82`, `:182` and `:207`; `Story/Voyage.cs:14` and `:57`.
- **What happens:**
  - Kill a rival, get the checkpoint, lose, then retry from the checkpoint.
  - The checkpoint brings back "Kill a rival kaiju" as done (StoryRun.cs:44). `new Voyage` starts with `Killed = 0` and both rivals alive.
  - Above R = 1.02 x `Ladder.Stages[4].From` (about 1.204e6 m), `Held` turns true and `Appetite` sets `GrowthMul = 0`.
  - "Step off the Earth" needs 1.1 x that stage (about 1.299e6 m), so the hero stops growing and cannot leave until a rival is killed again.
  - The only hint is the radio line "Big enough. Pick a rival. Either will do."
- **Second effect:** if the player kills the other rival this time, `Gone` holds both species. `Other` (StoryRun.cs:27) uses the first match, so the rival just killed returns as the companion in chapters 12 and 13.
- **Repair:** in `Voyage`:
```csharp
public void Restore(List<Species> gone) { foreach (var k in Match.Minds) if (gone.Contains(k.M.Species)) { k.M.Alive = false; burnt = 1; foreach (var o in Match.Minds) if (o.M.Alive) Match.Kept = o.M.Id; Match.Setup.Again = 0; Match.Setup.Truce = float.MaxValue; break; } }
```
  In `StoryRun`, directly after line 82 creates the Voyage:
```csharp
if (c.Id == "world" && From != null && From.Got.Contains("kill")) Voyage.Restore(Entry.Gone);
```
  `Now()` will then add the same species to `Gone` a second time. `Other` is not affected by that.
- **Certainty:** high. Only Fort, Abyss and Reactor have a `Restore` call, and I found no other place that sets this state.

**2. Online: the host's clock drifts from the guest's**
- **Where:** `Sim/World.cs:64` (`Time += Dt`) against `:69` (`Time = tick * Dt`).
- **What happens:**
  - The host adds up in float; the guest multiplies.
  - Worked out by hand: from 1024 to 2048 s the host gains 0.34 %, about 3.5 s in all. From 2048 to 4096 s it loses about 0.39 %.
  - Ships (`Scale/Isles.cs:179`) and sea animals (`Sea/SeaLife.cs`) are placed from `Time` alone.
  - About 34 minutes in, a ship at 5-9 m/s lies some 20-30 m from where the guest sees it, and a shark or shoal some 5-9 m. A small guest then bites at something that is not there on the host.
- **Repair:** `Tick++; Time = Tick * Dt;`
- **Certainty:** high on the arithmetic, medium on how much a player notices. The guest uses `World.At` throughout, and my search of Net and Modes found nothing that corrects the clock.
- **Watch out:** this changes the host's course slightly, so stored fingerprints or seed-based tests may move.

**3. Chapter 5: roadblocks broken before a checkpoint stand again after a retry**
- **Where:** `Story/StoryRun.cs:181` (`Math.Max(counts[0], Cordon.Down)`).
- **What happens:** with 2 of 3 restored, all blocks are back and `Down` starts at 0. The next two smashed blocks do not move the counter; the third does. The goal can still be met.
- **Repair:** add to `Cordon` the method below, and call `Cordon.Restore(counts[0])` when `From != null`, as Fort does.
```csharp
public void Restore(int n) { foreach (var b in Blocks) if (Down < n && !b.Broken) { b.BrokeAt = 0; Down++; } }
```
  Guards and jeeps of those blocks would still be standing, so remove them too if that looks wrong.
- **Certainty:** high, small effect.

**4. Chapters 2 and 12: a restored count drops back to 0**
- **Where:** `Story/StoryRun.cs:189` (`counts[3] = Shore.Frightened`) and `:182` (`counts[0] = Heavens.Planets`).
- **What happens:** the checkpoint stores the number, and the first step overwrites it with the new object's 0. Partial progress on frightened people or planets is lost. The goals can still be met, because the people and planets are back too.
- **Repair:** keep the restored number as a base, e.g. `counts[3] = fright0 + Shore.Frightened`, with `fright0` taken from `From.Counts`. Do the same for planets.
- **Certainty:** high that it happens, small effect. For planets, starting over may be intended, since they all return.

**5. Chapter 11: one atomic wave can kill both rivals**
- **Where:** `Story/Voyage.cs:51`. `Killed > 0` is tested once per wave, not once per rival.
- **What happens:** if both lie downed inside the same blast, both die. `Kept` stays unset until a newcomer arrives after 60 s. Leaving the Earth before that records nobody in `Gone`, although "two monsters remain" is the story.
- **Repair:** add `break;` after the `w.Emit(EventKind.Death, ...)` in the inner loop.
- **Certainty:** high from the code, but rare in play.

**6. Two players, chapter 2: the friend's scares do not count**
- **Where:** `Story/Shore.cs:221` (`&& who == 0`).
- **What happens:** people the friend frightens never raise the counter. The hero alone can still finish the goal.
- **Repair:** drop `&& who == 0`.
- **Certainty:** certain from the code, but it may be intended.

## Not proven, listed only so nobody assumes they were cleared
- **Chapter 5, `Story/Garrison.cs:126`:** `Need` is at least 3 even if fewer than 3 roadblocks were laid out, which would make the goal impossible. Up to 9 are laid, and I know of no seed that gives fewer than 3. A safe clamp is `Math.Min(Need, Blocks.Count)`.
- **Chapter 8:** in the 4.4 s between the reactor's death and the win, a last fall may still count as a loss, because Lose is tested before Win. I did not check whether the blast hurts the hero.
- **Chapter 9:** a stalemate looks possible if the city is bare and a rival is 1.0-1.3 x the hero's size. Flesh torn off in fights probably resolves it.

## Checked and refuted
- **Chapter 5 running out of soldiers:** a soldier leaves the list only when his food entry is gone, and I found nothing but eating that removes it. About 33 are there at the start; 12 are needed.
- **State carried into a second match:** every try builds a new World and StoryRun. The mutable static fields I found are tuning values, a kit cache, per-thread scratch memory and a rehearsal counter. Only test programs write the tuning values.
- **Unordered iteration:** the only loop over a Dictionary or HashSet that my name-based search found is `Play/Lead.cs:73`. It only picks a direction hint.

## Read and found clean
- **Scale:** Ladder, Skies, Finale, Isles (a few lines not seen). Numbers hold up to 1e10 m.
- **Sim:** World (apart from find 2), Num, Powers, Frenzy.
- **Monster and Food:** Growth, Monster, Food.
- **Progress:** StoryMap, Rewards.
- **Story:** Heavens, Titans, Reactor, Fort, Abyss, Downtown, Hospital, Police, Garrison, Voyage, StoryRun and nearly all of Shore, apart from the finds above.
- **City:** Breaking, Statics, House, Mounds, Lumps, Town.cs up to line 203.
- **Sea and World:** Sea.cs, SeaLife (apart from find 2), Island, Scurry.
- **Street:** Crowd.cs, but not the other parts of that class.

## Not read
- **Story:** most of Scenes, Crossings, StoryPilot, StoryTexts, Voice.
- **City:** Doors, FarHouses, FarPlan, Joiner, Kinds, KitData, Ruin, Suburb.
- **Sea, World, Street:** all files not named above.
- **Whole folders:** Sound, Ai, Pack, and Play except a few lines of Lead.
- **Other:** Progress/Profile (a few lines seen) and SafeFile; Sim/Fingerprint, Rehearsal, MatchSetup; Monster's Dive part.

These files were covered only by the searches for static fields and unordered loops.
