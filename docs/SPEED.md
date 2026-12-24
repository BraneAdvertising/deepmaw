# Speed: what was measured, ranked, and what was done (h33/speed)

## What the numbers mean
The machine has no graphics card: pictures are drawn by the processor.
- **Meaningful here**: milliseconds of a step and of the script part of render (measured with the draw calls switched off), garbage per second, bytes fetched, bytes held on the graphics card (counted at the WebGL calls), draw calls, triangles, programs linked in play, bytes sent to the card in one frame. The milliseconds are those of this processor; compare old with new, not with a player's PC.
- **Not meaningful here**: frames per second, the time of drawing, shader compile time, seconds of loading (most of it is software drawing), what the governor does.
- **Only a real graphics card can tell**: fill rate, compile time in its driver, the stutter of a texture upload, whether the memory fits.

## How to measure again (each about a minute, alone on the machine)
- `node tools/dev/perf_load.js` : from the click to play per mode, bytes, graphics memory (`MODES=free,duel,solo,survival,all4,big,tier1`).
- `node tools/dev/perf_step.js` : step, render and garbage at sizes and tiers, with the functions they come from (`CASES=r1,r8,r40,t1`).
- `node tools/dev/perf_hitch.js` : the longest frames of a match played by the bot and what they did (`CFG='{"startR":45}'`).

## Before (0abe16e, Medium, 960x540)
| case | step ms (median / 95 % / longest) | render script ms | garbage MB/s | draw calls |
|---|---|---|---|---|
| city R 1 | 4.9 / 7.3 / 22.6 | 9.6 / 13.6 / 21.9 | 52 | 528 |
| city R 8 | 7.8 / 11.7 / 27.2 | 11.7 / 16.8 / 41.4 | 68 | 575 |
| city R 40 | 14.2 / 20.5 / 33.4 | 11.7 / 15.1 / 34.8 | 142 | 583 |
| tier 1 | 17.2 / 23.5 / 33.8 | 13.3 / 20.6 / 28.1 | 205 | 577 |
| tier 2 | 4.3 / 8.2 / 20.7 | 9.0 / 14.7 / 22.2 | 43 | 395 |
| tier 3 | 2.9 / 7.1 / 11.5 | 11.3 / 20.5 / 29.1 | 35 | 454 |
| tier 4 | 5.1 / 13.8 / 19.0 | 7.6 / 19.4 / 25.3 | 25 | 200 |
| tier 5 | 3.4 / 9.5 / 22.6 | 6.3 / 15.8 / 29.7 | 19 | 198 |

The tiers ran two browsers side by side, the city one alone.

Loading: the title screen fetches 222 files, 14.9 MB (9.3 MB of it one monster form); Free Play 9.4 MB more, Duel 4.4 MB more.
Graphics memory: title 341 MB of textures; Free Play at R 1.1 236 MB; bot match at R 2.6 409 MB; three monsters at R 70 to 81 **892 MB of textures and 365 MB of buffers**.
Hitches, bot from R 1.1 (75 s of play, 4474 frames): longest frame 783 ms, 27 over 50 ms. Bot from R 45 (50 s, 2984 frames): longest 895 ms, 69 over 50 ms, 11 programs linked in play.

## Ranked
1. **Graphics memory of large monsters** (892 MB): ten 2048 maps per form, a second form loaded ahead.
2. **The first frames of play** (0.8 to 0.9 s): the first step builds sea life and the deepest point of the sea, the first picture sends 20 to 69 MB of textures and reads back every program, all after the loading screen has begun to go.
3. **Tier 1**: 17 ms a step, 205 MB of garbage a second, nearly all of it asking for the height of the sea floor for things that drift.
4. **Garbage everywhere**: 11 to 18 MB/s because three.js works out the program of two-sided see-through materials anew, twice per object and frame; 9 to 12 MB/s in Entities.write.
5. **Programs linked in play** at large sizes (11).
6. **Entities.cull** 2.2 to 2.7 ms a frame, updateMatrixWorld 1.0 to 2.6 ms.
7. Loading: 193 script files one by one; the title fetches a large form.
