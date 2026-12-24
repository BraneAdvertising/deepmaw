# The PC game: what a buyer would miss, ranked (h33/pc)

Found by building the Linux app (`npm run pack:linux`), starting it under Xvfb and reading desktop/ and js/platform.js. How things work and how to build: docs/DESKTOP.md. The store page and the way to a release: docs/STORE.md.

| # | What is missing | State |
|---|---|---|
| 1 | **A crash leaves the player alone.** One line in log.txt, a system dialog a gamepad cannot press, no report to send, no notice at the next start, no gentle start when the game crashes while starting, nothing at all when the game hangs | done: starts again by itself, says so, report in `crashes/`, safe start after two failed starts or with `--safe`, question after 20 s without an answer |
| 2 | **One copy of the save, seconds old.** A save that is whole but wrong (a new story begun by mistake, a bad import) overwrites the only copy a moment later. No way back in the game, no way to find the folder | done: Settings, *Older saves*: one a day (10) and one before chapters are lost (10) |
| 3 | **Several monitors.** Full screen opens wherever the window last stood; no choice; what happens when a monitor is unplugged was never written | done, but only the choosing is tested; no second monitor here |
| 4 | **High refresh rates.** The only limits are 60 and 120: 60 on a 144 Hz monitor shows frames for 2, 3, 2, 3 refreshes (it stutters). Title screen and pause menu draw as fast as the monitor for nothing | done: limits divide the refresh rate evenly, menus about 60; not seen on a fast monitor |
| 5 | **Gamepad.** Pulling the cable or an empty battery does not pause. No rumble. The mouse arrow stays on the picture. PlayStation pads read "A B X Y" | done: `js/rumble.js`, `js/pad.js`, test `pad.js`; no real gamepad has been tried |
| 6 | **Graphics level** starts at Medium on every computer, from an old laptop to the newest card | done: until the player chooses, the level follows the card's name (`cardLevel` in `js/device.js`); the classes are a guess, no card has been measured. A change from or to Low offers to load the game again, as Low has its own models |
| 7 | **Quit** only on the title screen, two steps from a running game | done: *Quit game* in the pause menu, asks first |
| 8 | **Credits and licences** cannot be read in the game | done for three.js, Electron and Chromium (`js/credits.js`); sounds, voices, music and models need the owner: docs/STORE.md |
| 9 | **Size:** 261 MB (Linux) and 284 MB (Windows) to download | looked at, nothing done: every model and sound file is used, Electron is half of it. The stronger compression that stores use brings Linux from 262 to 224 MB by itself. Less would mean smaller textures or music |
| 10 | **Screenshots:** no key in the app itself | done: F12 saves to Pictures / DEEPMAW |
| 11 | The page's meta text names another company's title | done: taken out of the packed app |
| 12 | Full screen was never seen working (Xvfb has no window manager) | done: `tools/dev/miniwm.py`, full screen and back work |
