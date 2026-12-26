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
## Rounds 9 to 14 (100 wishes each): 80 % is not reached

| list, 100 wishes | right | half | wrong | what was new in the code |
|---|---|---|---|---|
| round 9 | **64** | 31 | 5 | |
| round 10 | **57** | 39 | 4 | rules from round 9 |
| round 11 | **57** | 36 | 7 | rules from round 10 |
| round 12 | **71** | 26 | 3 | the grammar (Wide/Grammar.cs) |
| round 13 | **59** | 36 | 5 | rules from round 12 |
| round 14 | **38** | 53 | 9 | rules from round 13, 60 adjectives |

Three rounds before the grammar: 178 of 300 (59 %). Three after it: 168 of 300 (56 %). **Whether the grammar helped on unseen wishes is therefore not shown.** A comparison of old and new code on the same list was only made for the last step:

- **Same list, same judge, old code against new** (calibration_key.tsv: a = round 14 with the code of round 13, b = round 13's first answers, c = round 14's answers that differ; calibration_judged.tsv the marks; 219 lines shuffled, the judge did not know which was which): round 14 **39 with the old code, 39 with the new**. The new rules changed 19 of 100 answers: 1 better, 2 worse, 16 marked the same. Both worse ones came from rules that reached too far; narrowed afterwards, not judged again.
- **The judges are steady:** the second marked 92 of 100 lines of round 13 and 93 of round 14 like the first (round 13: 62 instead of 59).
- **So the list is what differs.** In round 14 short wishes were 18 of 34, middle ones 20 of 37, long ones **0 of 29**. Long ones there are scenes: three actors, each with a deed, tied by "while", "until", "so that".
- **What this says about the way we go:** a rule written for a missed sentence mends that sentence and hardly any that nobody has seen. More rules of this kind will not bring 80 %. What would have to be there for long wishes is several actors in one wish, each with its own deeds, place and condition. The short misses are mostly things that do not exist yet (snowstorm, fog, northern lights, bagpipes, sauna, hammock) or two known things joined in a way of their own (tornado of socks, frog of tin that is wound up).

## From round 15 on: two lists

**A** (100): what people really type, 1 to 8 words. The goal is there: 80 % right, under 5 % wrong. **B** (40): long and odd wishes. Files: a15.tsv, b15.tsv the wishes; _first the code before (5905ebb0), _new the code after (bea1d8aa: nouns by class, weather, several actors); _judged both marks and the reason, one blind judge, lines shuffled.

| list | code before | code after | answers that changed |
|---|---|---|---|
| A, 100 | **65** right, 22 half, 13 wrong | **65**, 22, 13 | 1 |
| B, 40 | 0 right, 33 half, 7 wrong | 1, 32, 7 | 9 |

- **The goal is not reached, and the new means did not move list A.** They do what they were made for (docs in core/Make, checks in test/make), but few of these wishes needed them.
- **What A misses, counted by me from the reasons of the 35 lines, so roughly:** about 15 are things that do not exist and get a stand-in (otter, stapler, saxophone, samosa, stethoscope, pogo stick, tuk tuk, combine harvester, x-ray machine, concrete mixer, kangaroo, sloth, bagpipes, coconut, a rainbow that is no slide); 3 are the limit of twelve; about 10 are faults of reading (sunglasses "in", glow in the dark, six juggling monks, jelly read as jolly); the rest is mixed.
- So on short wishes more **things** help more than more grammar. The faults of reading in this list were mended afterwards; that is not measured on unseen wishes.

## Round 16, list A only: after the first 75 most wished things

Four blind writers wrote 100 short wishes each (w1.tsv to w4.tsv); what they wanted and we lacked became cards (Cards/often.txt, ten animals at the end of Cards/animals.txt). A blind reader who saw only pictures named them (things1_asked.txt, things1_seen.tsv): 58 of 65 right or near enough at the first guess, by my count. Then a new list by a fifth writer, one blind judge, old code (5905ebb0) and new shuffled together:

| list A, 100 | right | half | wrong | answers that changed |
|---|---|---|---|---|
| round 16, code before | 69 | 21 | 10 | |
| round 16, code after | **77** | 20 | **3** | 11: seven from wrong to right, two from half to right, one from right to half |

- **Under 5 % wrong is reached on this list, 80 % right is not (77).** One list of 100: some points up or down are chance; round 15 stood at 65 with the old code, round 16 at 69.
- Things did in one step what six rounds of rules did not. The misses left: the limit of twelve or of size (5 camels, 20 clowns), clothes that lie beside instead of being worn (crocodile in wellies), places (a river, the sea, a field, a grandmother's kitchen), a moat, the ice cream van as a van with an ice cream.
- Not judged again after their last change: sloth, raccoon, koala, capybara, hyena, poppadom, didgeridoo. Sloth and raccoon are still not good.

## Round 17, list A only: after 35 more things, two animals and orders

New writer, new list (a17.tsv), one blind judge, old code (13630c2f) and new shuffled together. First answers stored before the list was read.

| list A, 100 | right | half | wrong | answers that changed |
|---|---|---|---|---|
| round 17, code before | 71 | 22 | 7 | |
| round 17, code after | **77** | 18 | **5** | 7 (6 judged better: four half to right, two wrong to right) |

- **80 % right is not reached (77, the same as round 16), and 5 % wrong is on the edge, not under it.** Only 7 of 100 answers changed.
- The 23 misses by class: a known thing taken for a wider one (camper van, walrus, moose, llama, electric eel, bakery, mango tree, rice cooker, pirate ship, nuns, kids: 11); more than the most allowed (2); a word after the verb read as stuff or lost (ice skating, fishing, yoga, in a line: 4); clothes not worn (1); others (red button, ladder to the moon, football match, something scary, full of tulips: 5).
- Blind reader of the 37 new things (things2_*.tsv, first picture, made before the last corrections; things2b_*.tsv, twelve again after them): 29 of 37 named right at the first guess in the first picture; wheel, avocado, chilli and hamster were corrected and then named right, which makes 33, by my count. Not: coil of wire (garden hose), library (bank), wig (raspberry), goose (swan). Named right but badly made: hamster 3 of 10, chilli 4, peanut 4, avocado 5.

## Round 18, list A only: narrower words

New writer, new list (a18.tsv), one blind judge, code of de7a63d5 and new (c60780ac) shuffled together. First answers stored before the list was read.

| list A, 100 | right | half | wrong | answers judged differently |
|---|---|---|---|---|
| round 18, code before | 81 | 18 | 1 | |
| round 18, code after | **85** | 14 | **1** | four from half to right |

- **80 % right and under 5 % wrong are both reached on this list.** But the code before stood at 81 on it, and at 77 on list 17: this list was easier. What this round itself brought is 4 points; one more list has to show whether 80 holds.
- What is left: numbers over the limit (3), clothes beside instead of worn (tutu), a deed read as going there (sliding on ice, walking seven dogs, floating down the street), raining things (cupcakes), sumo, cherry blossom, samovar, stork, "wooden bridge" where the word is taken without a note.
- Blind reader (things3_*.tsv): 12 of 12 named right at the first guess. Marks 5 to 8 of 10, but **hamster 3** ("reads as no clear animal"): still not good.
