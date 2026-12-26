# From version 8 to Steam

Written 2026-12-25 for the owner's question: "what is your exact plan of action from here until you believe this is ready to publish in Steam?" The number of versions is an estimate. A version ships when its gate is met, not on a date. After each one the owner plays; what the owner finds goes before the next version's own list.

| Version | Content | Gate |
|---|---|---|
| **9 Feel** | No more one-second zoom when growing (9, 13). Eaten rivals stay gone (20). Eating while small is forgiving (3), sizes make sense and trees fall (4, 5). Heat ray steady, far, up and down (6). Free Play options back (2). Blood by monster (10). No divots in the sea, faster giant swimming, warning of attacks from below, no town edge under water (14, 11, 12). First new DEEPMAW walk if the trial is good (1). Cheat page. | Each point played before and after; as good as the web version or better in the numbers of docs/WEB_MEASURES.md; the seven checks that failed in version 8 pass or are explained |
| **10 Movement** | All four monsters: walk, run, turn, stop, bite, latch on, tear, swallow, struggle, fall, get up, swim, each with its own character (1, 7, docs/MOTION.md). Houses break when touched, not before (8). Traffic that does not jam. | The owner says the movement is right. Four grey silhouettes can be told apart by movement alone |
| **11 The big sizes** | No shaking at 27 mi (15). Continents that are eaten in visible bites (16). No floating giants (17). One Earth and a solar system that makes sense (18). Nothing breaks when diving in space (19). Steps and speed of giants. | One climb from hand size to the end without a stretch of over a minute with nothing new, and without a visible fault |
| **12 Balance of the modes** | Duel, Feast, Survival, Free Play played for feel. Difficulty by level, length, hints, endings. Sound levels by ear. The old story only so far that nothing crashes or blocks a chapter (owner, 2026-12-25). | Each mode played through; Normal won 55 to 70 % by the test player |
| **13 Looks and speed** | Graphics: light, materials, water, city, effects, one art direction. Then speed on weaker PCs and the real minimum computer. | 60 pictures a second at High on a middle card, 30 at Low on the weakest; needs real computers |
| **14 Together** | Online on two real PCs, and PC with Mac. The friend who does not come back in. Clocks. A match of 30 minutes. | Two people in two homes finish a match |
| **15 Release candidate** | Only faults are mended. Saves, first start, odd PCs, controller, all settings, Mac signing, installation by Steam. | Several people outside the project play an hour each with no crash and no blocked progress |

Versions 9 to 15 are seven steps. Some may be joined (11 with 12, 14 with 15), some may need a second try; movement is the likeliest.

## Runs beside it, because it takes calendar time
1. Papers (docs/RIGHTS.md): sources of the 84 recordings and voices, and of the DEEPMAW, FERROX and SKRITCH models. This blocks a sale. Without papers those pieces have to be replaced.
2. Name check of DEEPMAW, price, age questions, company or private person as the seller.
3. Steam account and the fee of 100 dollars (OWNER; needs identity, bank and tax data, which only the owner enters).
4. Store page: text, pictures and film from the real game, from version 11 on; the page is best up early to collect wishlists.
5. Steam's AI question has to be answered truthfully: content players see or hear that was made with AI tools must be named.

## Steam's own clock (read 2026-12-25 in Valve's documentation)
- The "coming soon" page has to be up at least two weeks before release.
- Reviews of the page typically take 3 to 5 business days; hand it in 7 business days ahead. The build is reviewed as well.
- A waiting time after the fee is paid: 21 days on Valve's Steam Direct page, 30 in older guides. To be checked in the account.
- So: pay the fee and put up the page around version 11 or 12, not at the end.

## When I would say "ready"
All 20 points of docs/FEEDBACK36.md closed by the owner, not by us. No crash in ten hours of play by others. Minimum computer measured. Papers complete. The owner's yes.

## Who tests until then (owner, 2026-12-25)
"I probably won't human test the game until this is all nearly polished." So: no package for the owner per version any more; packages are built at milestones as a check of loading and export. The play lane judges each state as a buyer would (docs/POLISH.md, by area, 0 to 10), and its lowest areas are worked on first. "Nearly polished" = every area at 8 or more, all 20 points of FEEDBACK36 closed or better on film, no crash in ten hours of test players, long tests green. What no lane can judge: a real graphics card, sound by ear, how it feels in the hand. That stays unproven until somebody plays.

## The new story (owner, 2026-12-25)
"Maybe don't focus so much on making sure the story is perfect right now. Down the line, I will be asking you to rebuild the story so it is much more robust and fun." So: no balancing or polish of the 13 chapters taken over from the web version; only crashes and blocked chapters are mended. The rebuild starts when the owner asks for it, with an outline for them first. Kept for it: the measuring tool of the story lane, the chapter engine, the test player. Its place among the versions is open: before the release if the release shall have it.

## Survival with a maker (owner's idea, 2026-12-25)
Typed things against monsters, a kind of Survival; plan in docs/TOOLKIT.md. Step A (30 words, one street) after the word maker of the story lane has been judged; it is also the test for the later game.

## After DEEPMAW
What we build is meant to serve later games: docs/TOOLKIT.md. The first piece, things made from recipes, already serves this one.

## Every playable version from 11 on (owner, Dec 26): Windows and Mac together
Built from the same commit, same protocol number, and Windows with Mac in one match is a must. Before a package goes out: godot/test/same and the things of the Maker (same phrase and seed, same thing) also for arm64 under qemu, bit for bit; mac_check.py; new libraries (voice) for Windows, Intel Mac and Apple Mac or not at all. Open until a person has done it: the first start on a real Mac, and one full match between the two. Without notarization (paid Apple account) the player has to allow the first start by hand.
