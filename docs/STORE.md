# Towards a store: page draft, pictures, papers, checklist

A draft for the owner. Nothing here has been uploaded and no account exists. **[OWNER]** marks what only the owner can know or decide. The store rules are those of Steam, read on 2026-12-24 in Valve's own documentation (links at the end); check them again before use. How the app works and is built: docs/DESKTOP.md.

## 1. The page

**Name:** DEEPMAW **[OWNER: check that the name is free as a trademark and in the store]**

**Short text** (plain text, "a few hundred characters", no dates or prices):

> Crawl out of the surf no longer than a hand. Eat. Grow. Walk through the city that hunted you, then the islands, then the Earth. A giant monster game about appetite, from the first crab to the last star.

**Long text:**

> **You begin as food.**
> A bomb test in the 1950s wakes something small in a deep trench. It is hungry, and it is you. Crabs pinch, dogs bite, people kick. Then you are bigger than the dog.
>
> **Everything you eat makes you larger.**
> Pigeons, people, cars, houses, towers, islands. What was a wall an hour ago is now a mouthful. The world does not end where the city does: it goes on to the sea, the continents, the planets and beyond.
>
> **A city that comes apart.**
> While you are small you walk through front doors and eat the furniture. When you are large you take the house. Bite out the ground floor and what stands on it comes down.
>
> **You become what you eat.**
> Vehicles teach you to dash, buildings to stomp, power lines feed a heat ray. Eat enough life and you learn to hold your breath until it glows.
>
> **Others are hungry too.**
> A machine built to stop you, an ape, a rat. They grow, they hunt, they fight tooth and tail, and what is bitten off is gone for a while. Be a third larger than your rival and you can swallow it whole. So can they.
>
> - Story in 13 chapters, from the tide pool to the end of the universe, with Japanese voices and English subtitles
> - Duel, Feast and Free Play with up to three rivals, the weather and hour you want
> - Survival: play as a person, outlast the monsters and reach the helicopter
> - Dive, hide and hunt in a sea with reefs, a twilight zone and a trench
> - Mouse and keyboard or gamepad with rumble

Before use, check every line against the build that is sold. Online play is **not** in the PC version, so the page must say *Single-player* only and must not mention playing together. **[OWNER: price, languages, date]**

**Tags to consider:** Action, Destruction, Monsters, Open World, Physics, Singleplayer, Third Person, Sandbox.
**Features to tick:** Single-player. *Full controller support* only after a whole session with a real pad, the first start included: the two questions the app asks through Windows itself (safe start, "does not answer") need a mouse. *Achievements* and *Cloud saves* only once built (docs/DESKTOP.md).

## 2. Requirements (UNMEASURED: estimates, not to be published before test runs)

No real graphics card and no Windows computer has run this game yet. The figures are derived from sizes and card classes, not from play.

| | Minimum (guess) | Recommended (guess) |
|---|---|---|
| System | Windows 10 64-bit | Windows 11 64-bit |
| Processor | 4 cores | 6 cores |
| Memory | 8 GB | 16 GB |
| Graphics | a card with 4 GB, class of a GTX 1650 or RX 570 | class of an RTX 3060 or RX 6600 |
| Disk | 600 MB (measured: Windows folder 500 MB, Linux 459 MB) | the same |

To replace the guesses: Settings, *Performance test*, on each test computer at 1920x1080 and at its own resolution, for Low, Medium and High. Minimum is the weakest computer that holds 30 pictures a second on Low in the city at a large size; recommended holds 60 on High. The log file names the card.

## 3. Content

Facts for the questionnaire; the age rating follows from the owner's answers.
- **Violence:** monsters eat people, animals and each other. People are small figures and vanish when eaten. Monsters lose limbs and pieces, which grow back; their blood takes the colour of each monster's glow **[OWNER: look at it once more in the final build]**. *Gore: Off* in Settings takes away bite marks and most of the blood; the splash when a rival is swallowed stays (js/eatfx.js does not ask the setting). Mend that before promising it.
- **A hospital** is attacked in chapter 4, with staff and patients. Police and soldiers are eaten.
- **Nuclear weapons:** a 1950s test in the opening, atomic blasts as an attack.
- **Flashing light:** blasts and lightning. The aim in the code is at most three full-screen flashes a second, softer with reduced motion. This is not a medical test; carry the usual photosensitivity warning.
- None by design: sex, nudity, drugs, gambling, purchases, chat, advertising, collected data. The app makes no connection at all.

**Text for the page:** "DEEPMAW shows cartoon-like and fantasy violence: giant monsters eat people and animals, bite pieces out of each other and destroy cities, a hospital among them. It contains atomic explosions and flashing light. Bite marks and blood can be switched off. **[true only once the splash above is mended]**"

## 4. Use of AI (must be disclosed)

Steam asks about two kinds: content made with AI tools beforehand that players see or hear ("pre-generated"), and content made while the game runs ("live-generated"). Tools that only make the work faster are "not the focus" of the question. Draft, to be completed truthfully:

> The program code of DEEPMAW, and with it the buildings, plants, vehicles, effects and synthesised sounds that the code draws and plays, was written with the help of an AI assistant and directed and reviewed by **[OWNER]**.
> Story and texts: **[OWNER: written by whom, with which help]**.
> Monster models and their textures: **[OWNER: how they were made; the files name "Littoral / kaiju forge" as their generator]**.
> Japanese voices: **[OWNER: actors, or which speech service]**.
> Music: **[OWNER]**. Recorded sound effects: **[OWNER]**.
> Store pictures: screenshots of the game. Logo: **[OWNER]**.
> Nothing is generated by AI while the game runs.

## 5. Papers

| What | Known | Missing |
|---|---|---|
| three.js, Electron, Chromium | licence texts in the game (Settings, *Credits and licences*) and in the folder | nothing |
| `kaiju/` models and textures | came into the repo with round 28; `kaiju/NOTES.md` describes the baking in Blender | **[OWNER]** who or what made them, right to sell |
| `snd/*.mp3` effects | the wish list asked for own, bought, or CC0 files; no list proves it | **[OWNER]** origin and licence of each file |
| `snd/mus_*.mp3` | nothing | **[OWNER]** origin, right to sell, right to appear in videos of players |
| `snd/vo/` voices | texts in docs/VOICE_LINES.md | **[OWNER]** speakers or service, and its terms for sale |
| Letters | the system's own fonts, none shipped | nothing |

Files whose origin cannot be shown should be replaced before a sale. Names to be thanked go into `MADE` in `js/credits.js`.

## 6. Pictures

| Picture | Size | Rule |
|---|---|---|
| Header capsule | 920 x 430 | required |
| Small capsule | 462 x 174 | required; also shown at 184 x 69 and 120 x 45, so the logo alone |
| Main capsule | 1232 x 706 | not marked as required in what was read; make it anyway |
| Vertical capsule | 748 x 896 | required |
| Screenshots | at least 1920 x 1080, 16:9 | five or more, play only, no added text; four must suit all ages |
| Page background | 1438 x 810 | optional, calm and dark |
| Library capsule | 600 x 900 | required |
| Library header | 920 x 430 | required; the store header is used if missing |
| Library hero | 3840 x 1240 | required, no text at all; the important part within the middle 860 x 380 |
| Library logo | 1280 wide and/or 720 high, PNG | required, transparent |
| Shortcut icon | 256 x 256 or 512 x 512, ICO or PNG | required |
| App icon | 184 x 184, JPG | required |
| Trailer | up to 1920 x 1080, 30 or 60 fps, H.264 and AAC, 5,000 kbit/s or more | required; play first |

Capsules carry the game's name and nothing else: no quotes, no other text.

**Staged scenes** (in play, High or Ultra, at 3840 x 2160 on a real card; F12 saves the picture):
1. **The surf line.** Chapter 1, R 0.2, day: a crab larger than the hero, the sea behind. *All ages.*
2. **The shop.** R 1.5, evening, rain: head through a shop front, lit rooms, wet street. *All ages.*
3. **The street.** R 8, sunset, camera low: houses at shoulder height, cars fleeing, dust. *All ages if nobody is being eaten.*
4. **The tower falls.** R 20, day: ground floor bitten out, the tower leaning over the next roof. *All ages.*
5. **Two giants.** Duel, R 20, night: DEEPMAW and GORMAUL locked together, fires behind them.
6. **The cordon.** Chapter 5, morning mist: tanks, tracers, helicopters around the hero.
7. **From below.** Diving, R 30: a lure in the dark, a ship's hull above. *All ages.*
8. **Too big for the map.** Isles, day: islands no larger than the feet. *All ages.*
9. **The last meal.** Chapter 12: a planet in front of the jaws. *All ages.*

Library hero: scene 7 without the HUD, the lure in the middle. Capsules: the head from the front, lure lit, logo below. **Trailer** (about 60 s): one unbroken growth, scenes 1, 2, 3, 4, 5, 8, 9, seven seconds each, no words, then the logo.

## 7. Checklist

**Before anything is paid**
- [ ] Papers of section 5 complete
- [ ] The game runs on real Windows computers: NVIDIA, AMD, Intel, a laptop with two cards, 144 Hz, 4K at 150 %, two monitors
- [ ] A whole story with a real gamepad; sound judged by ear
- [ ] Requirements measured (section 2)
- [ ] Decision: sell without online play, or build it first

**Store**
- [ ] Partner account and tax papers **[OWNER]**; 100 US dollars for each game, returned after 1,000 dollars of sales
- [ ] Page, pictures, trailer, content survey with the AI text
- [ ] Page sent for review at least 7 working days before it should appear (review usually 3 to 5)
- [ ] Page public as *Coming soon* for at least two weeks

**Build**
- [ ] `version` in desktop/package.json, `npm run pack`, all of `desktop.js` (PART=menu, play, bad)
- [ ] The folder of each system uploaded as it is, not the zip: the store compresses by itself
- [ ] Start options: `DEEPMAW.exe`; a second one with `--safe`, named "Safe start". Never `--beta`
- [ ] Cloud saves: `%APPDATA%/DEEPMAW/saves`, only `save.json`. Not `backups`, `crashes` or `display.json`
- [ ] Build reviewed, installed from the store on a computer that never had the game, started without internet

**After release**
- [ ] An address for crash reports **[OWNER]**: players find the file through *Show the report* or in `%APPDATA%\DEEPMAW\crashes`
- [ ] The build before this one kept, to go back to

Not found in the documents read: the exact limit of the short text, the length of a build review, and any waiting time between paying the fee and release.

Sources: [store pictures](https://partner.steamgames.com/doc/store/assets/standard), [library pictures](https://partner.steamgames.com/doc/store/assets/libraryassets), [icons](https://partner.steamgames.com/doc/store/assets/community), [trailer](https://partner.steamgames.com/doc/store/trailer), [content survey](https://partner.steamgames.com/doc/gettingstarted/contentsurvey), [description](https://partner.steamgames.com/doc/store/page/description), [coming soon](https://partner.steamgames.com/doc/store/coming_soon), [release](https://partner.steamgames.com/doc/store/releasing), [fee](https://partner.steamgames.com/doc/gettingstarted/appfee). The sizes of the vertical capsule, screenshots, main capsule and background were read from a summary of the first page, not word for word.
