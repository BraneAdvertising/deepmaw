# Store page: draft

Written on 2026-12-24 from the code of the Godot version (`godot/`, copy `port-merge`). It replaces section 1 of `docs/STORE.md`, which describes the older Electron version (that one had no online play).
Nothing was built or played for this draft: "in the game" means found in the code or in the logs. **[OWNER]** = only the owner knows or decides.

**Name:** DEEPMAW **[OWNER: trademark search not done, see CHECKLIST.md]**

## Short description

> You hatch in the surf, small enough for a crab to pinch. Eat what is smaller, grow, and take on the beach, the town, the army, the islands and at last the stars. A single-player monster game with a 13-chapter story, free matches against rival giants, and a mode where you are the prey.

(285 characters. Steam asks for plain text of "a few hundred characters" and no time-related text; 300 is our own limit.)

## Long description

> **Start small**
> 1954, somewhere in the Pacific. A bomb test wakes something in a deep trench: you, about 23 centimetres tall. Crabs pinch, dogs bite, people kick. Eat what is smaller than you and you grow. Later you eat the dog.
>
> **What you eat decides what you can do**
> Creatures feed your Atomic Breath, vehicles your Dash, buildings your Stomp, electric things your Heat Ray, and the army your Tail Sweep. Each power has three levels.
>
> **A town that breaks**
> Houses have floors and rooms and come apart piece by piece. Streets have traffic, shops and people who run from you. The police come first, then soldiers, tanks and helicopters.
>
> **Three rivals**
> FERROX is a machine, GORMAUL an ape, SKRITCH a rat. They eat and grow as you do. Whoever is 1.3 times bigger can swallow the other. If you are caught, struggle to get free.
>
> **Into the sea and off the map**
> Dive to hide from everything on land, and leap out of the water. Reefs, wrecks and a trench lie below, and larger hunters too. Outgrow the first island and you eat the next ones, then leave the Earth.
>
> **Ways to play**
> - **Story:** 13 chapters on Easy, Normal or Hard
> - **Duel:** one rival; outgrow it and swallow it
> - **Feast:** no rivals; eat as much as you can before the clock runs out
> - **Free Play:** up to three rivals, your choice of size, weather and time of day
> - **Survival:** you are a person in the street; stay out of sight until the helicopter comes

### Paragraph to add only after two real computers have played together

> **Together**
> Two players in Duel and in the Story, up to four in Feast, Free Play and Survival, three or four in "Last one". One player hosts. In the same house the match appears in a list; over the internet the host sends an address, and the host's router has to allow it.

Why it waits: online play is in the code (`godot/core/Net`, `game/Net`), but was only tried with programs on one machine, never with two real computers, a real router or Windows' firewall (`docs/AI_LOG.md`, `docs/PLAYTEST_PORT.md`). There is no relay server and no invitation through Steam.

## Features

| On the page | Where it is in the code | Limits to know |
|---|---|---|
| 13 story chapters, 3 difficulty levels | `core/Progress/StoryMap.cs`: all 13 `Ready = true` | chapters 1 to 3 took the test player 1:43, 1:13 and 1:54. Do not state a playing time |
| Four playable monsters | `Species`; FERROX opens after chapter 8, GORMAUL and SKRITCH after 9 | the player begins with DEEPMAW only |
| Five powers, three levels each | `game/Ui/Screens.cs` (How to play), `core/Sim/Powers.cs` | |
| Houses break by floors and rooms | `core/City/Breaking.cs`, `House.cs` | |
| Day, sunset, night; clear, rain, storm, mist | `game/Ui/Screens.cs` | chosen in the free modes; the story sets its own |
| Diving, reefs, wrecks, trench, sharks, giant squid | `core/Sea`, `core/Combat/Hunters.cs` | |
| From about 23 cm to a star and a black hole | `core/Scale` | in Free Play this takes long: after 45 minutes 2 of 8 test runs on Easy had reached the end; on Normal the report names none |
| Japanese voices with English subtitles | `assets/story/vo` | **prologue and chapters 1 to 11 only.** No voice file exists for 12 and 13. Do not write "fully voiced" |
| Mouse and keyboard or gamepad, all keys can be changed, vibration | `game/Ui/SettingsPanel.cs` | never tried with a real gamepad |
| Settings: text and subtitle size, colour-blind, camera shake, less motion, flashing off, gore off, hold or press once | same | |

**Boxes to tick at first:** Single-player. Not yet: online or LAN boxes, full controller support, achievements, cloud saves, Steam Deck. No achievements and no Steam connection exist in the code.
**Languages:** English for the interface and subtitles. Do not tick Japanese as full audio while chapters 12 and 13 have no voices.

**Not to be promised:** "hours of play", "realistic physics", any frame rate, "play with friends" (see above), "every fight can be lost" (in Free Play on Normal the test player was never swallowed in 8 matches of 45 minutes).

## Tags

Steam wants at least 5, recommends up to 20, and says the first ones count most ([tags](https://partner.steamgames.com/doc/store/tags)). These names were not compared with Steam's full list; the tag tool shows it. In this order:

Action, Destruction, Singleplayer, Monsters, Third Person, Sandbox, Open World, City, Underwater, Space, Story Rich (weak; test with players), Sci-fi, Gore, Violent, 3D, Controller (after a test), Multiplayer (after the test above), Indie.

## System requirements: ESTIMATES, not measured

No real graphics card, no Windows computer and no Mac has given a result for this version. Every log entry says so. Do not publish the table before the speed test in the package has run on real computers.

| | Minimum (estimate) | Recommended (estimate) | Basis |
|---|---|---|---|
| System | Windows 10, 64-bit | Windows 11, 64-bit | exported for Windows x64; never started there |
| Processor | 4 cores | 6 cores | match rules use a few milliseconds a step on our cloud machine; guess for others |
| Memory | 8 GB | 16 GB | without drawing, the program stayed at 2.1 to 2.3 GB in one hour of matches (`docs/PORT_SPEED.md`); with a card it will need more |
| Graphics | 4 GB, driver with Vulkan, class GTX 1650 / RX 570 | 6 GB, class GTX 1660 SUPER | High is *designed* for the 1660 SUPER (`docs/PORT.md`, `docs/PORT_BUDGET.md`). Reserved picture memory at 1920x1080: Low about 900 MB, High about 1.4 GB (up to 1.6 while loading). The minimum card is a guess |
| Disk | 2 GB | 2 GB | last unpacked size found 527 MB, later packages are larger; the first start writes 407 MB more and the readme asks for 1 GB free |
| Network | none | none | only for playing together |

Vulkan is a must: the readme says a driver without it cannot start the game.
Mac and Linux builds exist, but the Mac file was never started on a Mac and is not notarized by Apple. Tick Windows only.

To replace the estimates: on each test computer double-click `Speed test.cmd` (five to six minutes) and send the table.
