# Is a duel a good game? (fight lane, 26 December 2026)

Asked by the lead: one duel at R 1, 8, 20 and 100 with each species, through the eye of the player, judged as a game.
Pictures: docs/art/port/duel_r1.jpg, duel_r8.jpg, duel_r20.jpg, duel_r100.jpg (two rows of eight a duel, 0.3 s apart, low quality).

**What the numbers are worth.** They come from the test player (`HumanPilot`), not from people. It sees a claw after 0.25 to 0.5 s, overlooks four in ten, guards two times in three and steps aside otherwise. Before: 288 duels on Normal. Now: 144 on Normal, so a share won is good to about 4 points, by size or by hero to about 8. After that table two factors were moved a little (Hard 1.36 to 1.33, R 1 1.72 to 1.62); not measured again.

    cd godot; dotnet build -c Release test/fight
    dotnet run --no-build -c Release --project test/fight -- duels 9 Normal   # the table
    ... -- dodge        # who gets away, by size, distance and reaction
    ... -- duelfit 40   # fits the factors of the levels
    ... -- side 250     # does the first in the list have an advantage

## The five worst points, and what became of them

| | before | now |
|---|---|---|
| **1. No turn: who fell first had lost** | wins after falling first 6 % | 22 % |
| duels in which nobody ever takes the lead from the other (health and falls) | 68 % | 51 % |
| lead changes a duel, by damage / by health | 0.32 / 0.55 | 0.65 / 1.05 |
| length (median, after the truce) | 85 s | 133 s |
| **2. The rival's ray decided it, mostly from behind** | 45 % of its damage | 19 % |
| health it takes a duel at R 8 / 20 / 100 | 53 to 67 % | 20 / 42 / 31 % |
| **3. All four heroes were biters: share of the bite** DEEPMAW / FERROX / GORMAUL / SKRITCH | 55 / 68 / 43 / 65 % | **65** / 36 / 0 / 58 % |
| **4. An answer did not pay** a guard, health in the next 4 s | +4.6 % | +6.2 % |
| a step aside is hit all the same | 69 % | 32 % |
| the bite is announced at R 1 | 0.43 to 0.55 s | 0.62 to 0.67 s |
| **5. Little reason for more than the bite** its share of the player's damage | 57 % | 41 % |

1. **A turn.** Getting up throws the other back and gives seven seconds of fury (hits 1.25 times), with a roar and a ring of dust. The first fall leaves 70 % health and does not make one easier to swallow; only later falls do. A computer no longer heals five times as fast in the middle of a fight; that was a fault. From the fourth minute on hits count for more.
2. **The ray** is announced, reaches less far for a rival, loses strength with distance, and a guard takes about two thirds of it.
3. **Four ways to use the same key.** GORMAUL punches, punches, throws. FERROX punches, then presses. SKRITCH hits 1.4 times as hard from the side or from behind. DEEPMAW holds and feeds: its bite heals it.
4. **Answers.** Who misses, or bites into a guard, stands open for a moment: it staggers, the screen says "Open: strike now", and the blow into it counts 1.6 times and dazes. Walking away from a raised claw is now a step back without turning round. Who is running in at that moment brakes twice as hard, and the rival leaps only as far as the player stood nearest. Reaction that still gets away: standing 0.4 s; running in 0.3 s up to R 8 and 0.4 s from R 20 (before this rule 0.2 s).
5. **More than the bite.** A leap breaks a guard; a sweep that hits nobody opens the one who swept.
6. **Each big move beats one that can be seen coming** (only where a person fights; computers among themselves keep the old rules). A **sweep** beats a **leap**: the leaper crouches and backs away first, runs up against the body, staggers, and the tail hits it. A **leap** beats a **ray** (the breath is drawn with the head far back) and a guard. A **ray** beats a **sweep** (whoever swings stands still for some two seconds). Each counts as an answer into an opening: 1.6 times, dazed. The sign on the rival shows the key that beats it while that key is ready. The same holds the other way round, for the rival. `test/fight -- beats`.
7. **No long knot.** From R 6 to 45 a hold and a shoving match last three quarters as long (only where a person fights). A badly hurt rival (below 35 % health) breaks off, gets room and comes back with a warning. `test/fight -- still`.

## The lead's questions

- **Wind-up, hit, consequence?** Every blow is announced (0.65 s at R 1, 1.2 s at R 100) and has hold, push, picture and sound. The missing piece was a consequence for the one who misses.
- **Can one read the rival and answer?** Yes by the rules and by the words on the screen. Guard is the safe answer. A step gets away two times in three but on average still loses a little (-1.4 % health in the next 4 s; doing nothing -4.2 %).
- **Do the four fight differently?** FERROX and GORMAUL clearly. **DEEPMAW and SKRITCH still live by the bite;** DEEPMAW more than before, since feeding rewards it. What differs is how: DEEPMAW stays in front and holds, SKRITCH goes for the flank.
- **Has a fight a turn?** More often than before, but **half the duels still have none.** That is the largest point left.

## Two old faults found on the way

- The first in the list had an advantage: 53.3 of 100 even duels (3000), online that is the host. They now take turns in going first: 50.2.
- Two jaws that locked were decided by an old clock whenever the second in the list had begun it.

## Shares won (goal 80 / 62 / 41 / 22)

Easy 81, Normal 60, Hard 35 (then eased a little), Brutal 23. These rest on factors on the damage in duels against a person only (`DuelEdge`, `HeroEdge`, `RivalEdge`, `SizeEdge` in core/Combat/Openings.cs): hidden balance, and not evidence that the fight is fair by itself. The largest is on Easy (2.5).

## Left open

- At R 8 among high houses the camera looks at roofs for a second at a time (duel_r8.jpg, GORMAUL): the camera belongs to the core lane.
- In the pictures at R 1 the two are small, and which arm goes up is hard to see; there the words and the ring have to do it.
- Not tried by hand, by ear, or on a real graphics card.
