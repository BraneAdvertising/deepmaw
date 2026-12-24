# The PC game: what a buyer would miss, ranked (h33/pc)

Found by building the Linux app (`npm run pack:linux`), starting it under Xvfb and reading desktop/ and js/platform.js. How things work and how to build: docs/DESKTOP.md. The store page and the way to a release: docs/STORE.md.

| # | What is missing | State |
|---|---|---|
| 1 | **A crash leaves the player alone.** One line in log.txt, a system dialog a gamepad cannot press, no report to send, no notice at the next start, no gentle start when the game crashes while starting, nothing at all when the game hangs | open |
| 2 | **One copy of the save, seconds old.** A save that is whole but wrong (a new story begun by mistake, a bad import) overwrites the only copy a moment later. No way back in the game, no way to find the folder | open |
| 3 | **Several monitors.** Full screen opens wherever the window last stood; no choice; what happens when a monitor is unplugged was never written | open |
| 4 | **High refresh rates.** The only limits are 60 and 120: 60 on a 144 Hz monitor shows frames for 2, 3, 2, 3 refreshes (it stutters). Title screen and pause menu draw as fast as the monitor for nothing | open |
| 5 | **Gamepad.** Pulling the cable or an empty battery does not pause. No rumble. The mouse arrow stays on the picture. PlayStation pads read "A B X Y" | open |
| 6 | **Graphics level** starts at Medium on every computer, from an old laptop to the newest card | open |
| 7 | **Quit** only on the title screen, two steps from a running game | open |
| 8 | **Credits and licences** cannot be read in the game | open |
| 9 | **Size:** 261 MB (Linux) and 284 MB (Windows) to download | open |
| 10 | **Screenshots:** no key in the app itself | open |
| 11 | The page's meta text names another company's title | open |
| 12 | Full screen was never seen working (Xvfb has no window manager) | open |
