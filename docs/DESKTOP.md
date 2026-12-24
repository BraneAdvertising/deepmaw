# DEEPMAW as a desktop app

The folder `desktop/` turns the game into a program for Windows and Linux that runs without the internet. It uses the **same files** as the web version (`index.html`, `js/`, `lib/`, `kaiju/`, `snd/`): nothing is copied into a second code base, and there is still no build step for the game. The shell is Electron (free, open source): Chromium, one window, one small program around it.

## Try it (Windows)

**With a packed build** (`DEEPMAW-win32-x64.zip`, about 285 MB):
1. Unpack the zip (right-click, *Extract all*). Do not start the game from inside the zip.
2. Double-click `DEEPMAW.exe`.
3. Windows shows a blue "Windows protected your PC" window, because the program is not signed. Click *More info*, then *Run anyway*. This happens once.

For playtests use `DEEPMAW with all chapters.cmd` in the same folder: every story chapter is open and the cheat panel is in the pause menu, like the beta.

**From the source folder:** install Node.js 22 or newer from nodejs.org, then double-click `desktop\play-from-source.cmd`. The first start downloads Electron (about 130 MB).

Keys of the app: **F11** or **Alt+Enter** full screen / window. **F12** saves a picture to Pictures / DEEPMAW. **Quit** is on the title screen and in the pause menu.

**Take the browser save along:** in the browser version (beta for now) open Settings, press *Copy my save for the PC app*; in the app open Settings, press *Bring my save from the browser*, then *Paste it*.

## Build it

```bash
cd desktop
npm install          # Electron, the packer and the fuse tool, pinned versions
npm start            # the game from the source folder, with developer tools allowed
npm run pack         # dist/DEEPMAW-win32-x64 and dist/DEEPMAW-linux-x64   (pack:win, pack:linux for one of them)
npm run pack -- --zip
```
Both systems are packed from any one of them; Wine is not needed. Downloads: registry.npmjs.org, github.com and release-assets.githubusercontent.com. `desktop/dist` and `node_modules` are git-ignored.

Sizes (round 33): game files 191 MB (models 144, sounds 44), Windows folder 500 MB / zip 284 MB, Linux folder 458 MB / zip 261 MB. Electron itself is the other 270 to 310 MB.

## What tied the game to claude.ai or to a browser

| Where | What | In the app |
|---|---|---|
| `js/net.js` | online play uses `window.claude.use('room')` | not there: refused at once, the Together page says so. On the web, joining a room now also gives up after 25 s (it could wait for ever) |
| `kaiju/assets.json`, `js/kaijuModel.js` | the `.glb` models are uploaded assets on claude.ai | read from `resources/game/kaiju`. The app serves the game as `app://localhost`, and the loader already treats "localhost" as "has its own models" |
| Outside requests, CDN, web fonts | none: three.js is in `lib/`, sounds in `snd/`, fonts are the system's | every request that is not `app://localhost` is blocked and logged. Chromium itself fetched a spelling dictionary from a Google server at the first start; that is off now, and no name resolves in the app at all |
| `localStorage` (`dm_*` keys) | settings, story, records, hero | a save file; localStorage is only the copy the game reads |
| Pointer lock, Escape | the browser swallows the first Escape to free the mouse | see "Escape" below |
| Fullscreen | the page only offers it on phones | Settings: Full screen / Window, F11, Alt+Enter |
| Sound | browsers wait for a click | starts by itself, also for a player with only a gamepad |
| Loss of focus | the game pauses on `blur`; not if the focus went while a world was loading | pauses in both cases and goes silent |
| `navigator.clipboard`, `wakeLock`, vibration | optional everywhere | clipboard for the save; the app keeps the screen awake while it has the focus |
| `meta name="claude:search"` in `index.html` | text for claude.ai's search | taken out when the app is packed |
| Address flags (`?beta=1`, `?q=`, `?tier=`...) | for tests | cannot be typed in the app; `--beta` on the command line sets that one |

**The platform layer is `js/platform.js`.** It runs before `js/main.js`. Without `window.dmDesktop` (every web page) it does nothing, except in the beta, where it adds the *Copy my save for the PC app* link to Settings. `js/channel.js` decides that, as for the other beta features.

### Saves
- Windows: `%APPDATA%\DEEPMAW\saves\save.json`. Linux: `~/.config/DEEPMAW/saves/save.json`.
- Written to a temporary file, flushed to the disk, then renamed over the old one; the save before it stays as `save.bak.json`. A checksum finds damage: then the game takes the good copy, tells the player, and keeps the bad file as `save.damaged.json`.
- **Older saves** (Settings) goes back to an earlier one. They lie in `backups/` beside `saves/`: the first save of each day (ten days) and the save as it was just before chapters were lost (ten). They are also the last resort when every file in `saves/` is damaged.
- An import keeps the old save as `save.before-import.json` too.
- Not in the save, because they belong to one computer: display settings (`display.json`), drawn monster portraits, the flight recorder. `log.txt` in the same folder holds errors and the graphics card's name: ask for it with bug reports.

### Display
- **Full screen** is a borderless window over the whole screen. Chromium has no "exclusive" full screen, so there is no third mode; switching to another program is instant.
- **Resolution** 100 / 85 / 70 / 55 % scales the picture inside the window; menus stay sharp. It multiplies with the graphics level's own limit and with the automatic governor.
- **Monitor** (only with more than one): numbered from left to right. Full screen returns to the chosen one at the next start and when it is plugged in again; if it is gone the game moves to one that is there. F11 in a window goes full screen on the monitor the window is on.
- The game follows the monitor's refresh rate. **Frame limit** offers the rates that divide it evenly (144: 72, 48, 36; 60: 30), so every picture stays equally long. The governor is told about it and does not take it for a slow computer. Title screen and pause draw at about 60.

### When it goes wrong
- **Crash:** the game process starts again by itself, the title screen says so and offers the report. A second crash within three minutes asks: safe start, normal start or quit.
- **Report:** `crashes/crash-<time>.txt` in the data folder (`%APPDATA%\DEEPMAW`, `~/.config/DEEPMAW`): reason, version, computer, end of the log, the game's flight recorder; the player's home folder is written as `~`. The newest ten stay. `crashes/dumps` holds Chromium's memory pictures for a developer. Nothing is sent.
- **Cut off** (killed, power cut): `running.json` was still there, so the next start says it and writes a report.
- **Safe start:** `--safe`, or offered after two starts in a row that never reached the title screen. Window, low graphics, 55 % resolution; the player's own display settings stay in the file until changed.
- **No answer** for 20 s: a question, wait, start again or quit.

### Graphics card
The app asks Chromium for the fast card on laptops with two, ignores Chromium's list of "bad" drivers, and shows the name of the card in use at the bottom of Settings. Drawing without the card brings a warning; no WebGL 2 at all brings a message that says what to install, not a black window.
If a laptop still picks the slow card: Windows Settings, System, Display, Graphics, add `DEEPMAW.exe`, *High performance*.

### Security
Context isolation and sandbox on, no Node in the page, one preload file with a dozen checked calls. Files are served read only from the game folder. A content policy allows scripts from that folder only. No navigation, no new windows, no downloads. Developer tools and remote debugging are off in packed builds (`--dm-test` turns them on for the tests). The program cannot be used as a bare Node, and runs only code from its own archive.
Not switched on: Electron's check of that archive's integrity on Windows. It cannot be tried here, and a mistake would stop the game from starting.

### Escape
Escape opens the pause menu and frees the mouse in one press, as in the browser. Escape or P again goes back into the game **with** the mouse captured, and a new game captures it from the first frame: the app asks Chromium for it on the player's behalf, where a browser would want a click. With a gamepad in use the mouse stays free.

## Online play outside claude.ai

`js/net.js` already keeps the link apart from the match. A transport is an object with four things: `send(state)` (the newest state replaces the last), `onPeers(fn)`, `leave()`, `kind`; `connect(code, kind)` chooses it. The state is one JSON object of roughly 1 to 3 KB, 20 times a second; events are repeated in the last ten, so lost packets do no harm. A new transport therefore needs **no change to the match itself**.

| | Peer to peer with a manual code (WebRTC) | Steam networking |
|---|---|---|
| Cost | free, no account, no server of ours | free with a Steam app (fee per game, developer account) |
| How players meet | host sends a long text (about 400 to 1500 characters) by chat, the friend sends one back, both paste | Steam's friend list and invites, or a lobby with today's four-letter code |
| Works through home routers | often. It needs a public STUN server to learn its own address (an outside request, today blocked: `host-resolver-rules` in `desktop/src/main.js` would need an exception) and still fails for a share of players, as there is no relay. On one home network it works without any of that | nearly always: Valve relays the traffic and hides the addresses |
| Browser and desktop together | yes, if the web page's policy allows it (claude.ai: not checked) | desktop only |
| In `js/net.js` | `rtcTransport()`: one `RTCPeerConnection`, one data channel `{ordered:false, maxRetransmits:0}`; `send` only while `bufferedAmount` is small; repeat the last state every 400 ms for a newcomer (as `bcTransport` does). Offer and answer take two pastes, so `netOpen` in `js/main.js` needs a second step in the menu | `steamTransport()`: the same four things over the preload bridge; the packets themselves in `desktop/src/services_steam.js`. States above about 1200 bytes should be sent as reliable messages or split |
| Also needed | a version check: `V` is there, but the two sides must run the same game version, or their worlds differ | the same |

**Advice:** do not build the manual code now. Two long pastes are a poor first impression, and some friends would still not connect. For a Steam release go straight to Steam networking. If a test between two PCs is wanted before that, `rtcTransport` on one home network is the cheapest proof (a day of work, no outside request).

## A store release: what is missing

1. **Try it on real Windows computers.** Nothing here has run on Windows or on a real graphics card yet: one NVIDIA, one AMD, one Intel laptop, one with two cards, a 144 Hz monitor, a 4K monitor at 150 %, a gamepad.
2. **Code signing**, or Windows warns every player outside Steam (a yearly certificate, paid). Programs started by Steam normally do not show that warning.
3. **Steam**: account, one-time fee per game, app id, store page, depot. Then `desktop/src/services_steam.js` behind the interface in `desktop/src/services.js`:
   - achievements: `achieve('chapter_<id>')` already arrives for every finished chapter, also for old progress;
   - cloud saves: Steam Auto-Cloud on `%APPDATA%/DEEPMAW/saves`, pattern `save.json`; no code. The app reads the file only at the start, so synchronising before the start is enough;
   - overlay: known to be troublesome with Electron. It may need extra Chromium switches (`switches()` is there for that). `onOverlay` already pauses the game.
4. **Licence papers.** three.js (MIT) and Electron / Chromium notices are in the folder (`LICENSE`, `LICENSES.chromium.html`, the header of `lib/three.module.min.js`); a credits page inside the game is missing. The origin and licence of every file in `snd/` and `kaiju/` must be written down: the repo has no such list. Steam asks how AI-made content was used, and asks about violence.
5. **Online play** (above), or a store page that says "single player".
6. **Languages** and remappable keys: none yet. Steam Deck: the Linux build should start there, the text size on its small screen has not been looked at.
7. **Size**: Electron is more than half of the download. Tauri (the system's own web view) would save about 100 MB of zip but brings a different browser engine per system; not worth it for a game this close to the limits of WebGL.
8. macOS: needs a Mac and a paid signing account; not prepared.

## Tests

`node tools/test/desktop.js` serves the packed file layout to Chromium through the app's own server code. `APP=1 node tools/test/desktop.js` runs the packed Linux app itself (needs `npm run pack:linux` and Xvfb). Both block or refuse everything outside. `APP=1 PART=bad` kills, crashes and hangs the packed app and checks what the player finds afterwards. By hand: `tools/dev/app.js` starts it with a window manager (`miniwm.py`) and takes pictures, `tools/dev/xkey.py` presses real keys.
