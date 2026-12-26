# What players expect: the lists and the numbers

Every list was written by an agent that knew nothing of the game or of our tables, and stored before anything was changed for it. The first number is the only honest one: after that the list is known. Two agents of one kind are no players; the numbers say whether we get better, not how players would find it.

| list | what it asks | first number | after mending for it |
|---|---|---|---|
| round1.tsv, 200 phrases | alone, first, then (in words) | on 363f1696, before any word of control: **104 of 200 (52 %) understood and left alone as expected** (130 understood) | 184 (the words were written with it in sight) |
| round2.tsv, 120 | one letter: alone | **84 understood, 71 left alone as expected (59 %)** | 118, 109 |
| round3.tsv, 120, 100 of them with a verb | thing, deed, about whom, when | **58 understood, right thing 98, a deed found 56 of 100** | 114, 120, 96 |
| verbs1.tsv, 100, each with a verb and what one expects to see | the same | **71 understood, right thing 84, a deed 83** | 91, 95, 95 |

"A deed found" does not say that it is the right one; about whom fitted in 48 and when in 47 of 100 at first, 86 and 83 now, by a rough comparison. Nothing here says what the thing then does in play.

## Is it the right deed? (rounds 4 to 8: the number that counts from now on)

One blind agent writes the wishes; a second one, which has never seen the first nor the game, gets the wish and what we understood **in plain words** (`Phrase.Plain`: "a dog; it breakdances when you come near; it sings") and marks right, half or wrong. Files: roundN.tsv the wishes, roundN_first.tsv what was understood when they were fresh, roundN_judged_first.tsv the marks, roundN_mended.tsv what is understood now.

| list | when | right | half | wrong |
|---|---|---|---|---|
| round 4, 100 | fresh | **45** | 40 | 15 |
| round 4 | after mending, a second judge | 74 | 26 | 0 |
| round 5, 40 | fresh, on the code before the mending (0007bd04) | 19 (48 %) | 14 | 7 |
| round 5 | fresh, after mending for round 4 | **24 (60 %)** | 12 | 4 |
| round 6, 40, whose writer was told to leave out what comes to mind first | fresh, after 5 | **20 (50 %)** | 15 | 5 |
| round 7, 40 | fresh, after 6 | **26 (65 %)** | 13 | 1 |
| round 8, 40 | fresh, after 7 | **26 (65 %)** | 11 | 3 |

- **What the mending is worth for a wish nobody wrote:** on the same 40 fresh wishes 19 right before, 24 after: 5 of the 21 that were not right. On round 4 itself 29 of 55. So about half of what looks mended on a known list is only that list.
- **The goal of 75 % on a fresh list is not met: 65 %.** 40 wishes are few: one more or less is 2.5 points, and two judges do not mark alike.
- The judge reads words. That the thing looks right, or that the world does the deed, is not in these numbers. Later lists repeat favourites (washing machine, lighthouse, my nan); the mended marks after round 4 were not judged again.
- What is still half: conditions the world cannot know (when it boils, when they are rude), one part in another colour (a pink mane), so many legs, several persons who each do something, "with a spinning light".

## What happens in play (play1, play2: modes lane, 2026-12-26)

A blind writer names requests and what one expects to SEE in twenty seconds; `ModesTest tale FILE` plays each with the monster 22 m away and tells the facts; a blind judge marks right, half or wrong. `--wishes=FILE` in the game takes a picture of each.

| list | when | right | half | wrong |
|---|---|---|---|---|
| play1, 60 | before anything was changed | **26 (43 %)** | 19 | 15 |
| play1 | after mending with it in sight, the same judge, not told which was which | 40 (67 %) | 17 | 3 |
| play2, 40, new writer | fresh, after play1 | **24 (60 %)** | 10 | 6 |

play2 was mended for afterwards (tied, perched, under, pulled, "in the air") and not judged again. Two lists of different length by two writers: the step from 43 to 60 is a hint and no proof.
