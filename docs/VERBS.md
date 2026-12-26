# What a thing is told to do: verbs

The owner, 2026-12-26: "Part of this needs to be procedural to the point of handling complex requests without you predicting every single combination ... if someone were to say, I want a dog that dances, or a dancing dog, that may produce a dog that does a particular kind of dance." And: "a user could also call for a 'breakdancing dog' which would produce a different dance." His examples are never the list.

**State before (sixteen phrases tried on 6af97065):** no verb was understood. "dancing dog", "a chair that runs away from me", "a dog that breathes fire", "a cake that explodes when touched" all gave the plain thing and "I do not know what ... means here"; "a cat chasing a mouse" gave a mouse.

## The idea: parts that multiply, not builders that add up
A phrase is **thing x deed x whom it is about x when x how**. Each is a short list; together they are millions of requests, and none of them was thought of beforehand.
1. **Thing:** about 510 recipes, 21,000 more words by kin. Known.
2. **Deed (core/Make/Deed.cs, Verb):** some 45 kinds that differ in what happens in the world. A new kind is code; we expect few more.
3. **How it moves (Moves):** 14 numbers on roles of a body (what stands, what swings, what is the trunk), for ANY body. Dance, waltz, breakdance, shiver, bow, backflip are rows in core/Make/Verbs.txt, not animations. A chair has four legs that step; a lamp nods with its head; what has no limbs squashes and tips.
4. **About whom:** maker, foe, the nearest of a kind ("a dog that chases cats"), itself, ground, sky.
5. **When:** always, when touched, when near, hurt, at night, in water, when told, once, now and then.
6. **How much:** slowly, wildly, a little, badly; moods too ("a sad breakdancing dog" is a breakdance some way towards sad).

**Words nobody wrote down:** as with nouns, a dictionary with kinds (WordNet) leads an unknown verb up its tree to the nearest one that has a row (jitterbug > dance, saunter > walk, devour > eat). What the unknown word adds (its gloss: "fast", "on the hands") may turn some numbers. The game says what it made of it.

**Two and more at once:** "a giant frozen dog that breakdances when I come near and sings badly" is one thing, two adjectives, two deeds with their own When and How. Deeds run side by side as long as they do not need the same limbs; otherwise the first one named wins and the other takes turns.

**When it cannot:** rule 8 of docs/USES.md. A whale that breakdances flops about; that is the joke and not a fault.

**Lean:** no picture files, no animation files, nothing learned at run time. Text tables; one step of one thing under 0.05 ms; no garbage while it moves.

## Who builds what
- **story:** the grammar ("X that does Y", "Y-ing X", "X doing Y to Z", "when", "until", "and"), verbs by kin, How words. Every phrase ends as Thing.Deeds.
- **anim:** Moves on any body: animals by their bones, lifeless things by the jobs of their parts, whole bodies without limbs by tipping, hopping and squashing.
- **modes:** deeds that do something in the world (Doings), in DEEPMAW's Survival; what they mean to the monster (a dancing dog draws its eyes, a singing one its ears).

## Test
100 phrases with verbs written by somebody who does not know the tables, and what they expect to see. Films without words before a blind judge: "what does it do?" Goal 70 % for the deed, 50 % for which dance.
