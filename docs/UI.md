# The interface: what is wrong, ranked (h33/ui)

Pictures of every screen before any change: `docs/art/r33/ui/before_menus.jpg`, `before_play.jpg`, `before_big_screens.jpg`, `before_phone.jpg`. Made with `tools/dev/screens.js` (any size, any tag) and `tools/dev/usheet.py`.

| # | Where | What is wrong | State |
|---|---|---|---|
| 1 | 2560x1440, 3440x1440, 4K | Nothing grows with the screen. On a 4K monitor without Windows scaling the health plate is as wide as 10 % of the picture and the pause menu's letters are 12 pixels high | Fixed: everything on the screen grows with it (1 at 720p, 1.2 at 1080p, 1.6 at 1440 lines, 2.4 at 4K), Text size Small / Normal / Large on top; the minimap is drawn with as many dots as it has |
| 2 | Pause menu | One card holds 3 actions, 10 settings in a running line of text and a table of keys. Labels stand at the end of the line above their buttons. It looks like another game than the title screen | Fixed: the title screen's list (Resume, Restart, Settings, How to play, Quit) over the stopped game, by mouse, keys and gamepad |
| 3 | Settings | Missing for a PC release: changing keys, separate volumes, subtitle size, colour-blind safe markers, less motion, camera shake, field of view, frame limit, an explanation of the graphics levels. The title screen and the pause menu each have their own copy | Fixed: one panel for the title screen and the pause menu, four short pages. Missing: changing gamepad buttons |
| 4 | Set-up of Duel, Feast, Free Play, Survival | 10 to 20 questions at once, cut off at the bottom of a 720p screen, labels stuck to the row above. Someone who only wants to fight has to look through all of it | Fixed: three to five questions, all visible at 720p; the rest behind More options |
| 5 | First minutes | A box of three lines of keys for 28 s and then nothing. Nobody is told what a grey claw with "Life 0/120" means, or which things count | Fixed: one line at a time over the claws (move, look, eat, bite, what fills which claw, a rival you can swallow, a rival to run from), gone when done, never shown again. The claws say Creatures, Vehicles, Buildings, Army, Electric |
| 6 | How to play | About 600 words in one scrolling card, one paragraph on diving alone has 200 | Fixed: five short points; the keys are under Settings, Controls |
| 7 | End screen | At 4K and 1440p the title is cut off by its own card (see picture); ten numbers of the same weight | Fixed: three big numbers, the rest small. (The cut title was the picture taken in the middle of its animation) |
| 8 | Phone, How to play | The "Got it" button is empty: white letters on white | Fixed (light letters on a light button, also on the cheats) |
| 9 | Phone, play | The countdown chip and the big words lie over the rivals' plates; the Atomic button lies over the ray button | Fixed: chip and words stand beside the rivals; the Atomic button has its own place. The buttons RAY and SWEEP now have the names of the powers |
| 10 | Settings on a phone | Five graphics levels in three rows | Fixed: one row |
| 11 | All cards in play | The light "hatchling" skin of the HUD (cream, rounded, comic) next to a dark photorealistic world. A question of taste | Choice 1 below |
| 12 | Title screen | The right two thirds are nearly black; the monster is hard to make out | Choice 2 below |

## Choices for the owner (nothing is switched on)

1. **HUD in play**: `docs/art/r33/ui/choice_hud.jpg`, left as it is, right a plain dark one in the look of the menus. To try it: add `?hud=b` to the address. Computer screens only so far. Recommended: the right one. It covers less of the picture and looks the same as the menus; the price is that the HUD no longer changes its look as the monster grows.
2. **Title screen**: `docs/art/r33/ui/choice_title.jpg`, left as it is, right with light on the monster. To try it: `?title=b`. Recommended: the right one.

## Still open

- Changing the buttons of a gamepad (Steam does it for its players).
- The checklist of the story keeps its cream card in the present HUD.
- On a phone the first lesson (three bubbles) and the coach are two different looks.
- Nobody new to the game has tried the coach.
