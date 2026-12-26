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

## Moving by numbers: how it is built (core/Make/Life/Dancer.cs, Limbs.cs)
- **A dance has a score** (`Score` in core/Make/Deed.cs, the lines with `|` in Verbs.txt): `name: numbers | beats what=changes | beats what=changes`. Parts follow one another; what a part does not name stays as in the row. When eight beats or more are over it all comes again the other way round. `beat=0.02` in a part is a freeze. A score belongs to its row (`Moves.Phrase`); "slowly" and "wildly" work on the parts too; a row that starts from another word ("dance ...") does not take over its score.
- **Signs that say how:** `sway` below 0: the hips go round, head and shoulders keep their place. `bob` below 0: up on its toes. `step` below 0: the feet are thrown out in front (tap, can-can).
- Film on a street of the town: `res://demo/street.tscn -- --shot=out.png --series=120 --every=0.0668 --eye=0,40 --up=2.6 --pitch=-0.17 --near=5.8 --deep=3 --gap=1.95 "--dancers=monkey:ballet;chair:tango"`.
- **Weight** (core/Make/Life/Weight.cs): the pose worked out is what the body *wants*; it is shown pulled through springs, one for each number of the trunk and one for each bone or limb that hangs, stiffer for what is short and hard, slacker for what is long, heavy or loose. Always on; `dancer.Weighs = false` shows the bare wish. Feet that stand are set after the trunk's springs, so they keep their place. In the film tool a deed ending in `!` is without weight: `MakeTest.dll dance out.png "dog:dance!;dog:dance" 9`. Picture: docs/art/port/anim49_weight.jpg.
- `var d = new Dancer(thing); d.Step(dt, moves, also);` then `d.Now[i]` holds for every part the way from rest to now. Any Thing. In the game: `Walker` (game/Make/Walker.cs) does it by itself when `Thing.Deeds` has a Move; `walker.Moves = ...` overrules them. `Dancer.Of(deeds, ...)` picks what its hour is (When).
- **Living things** keep their bones: feet step and stand, forelegs become arms when it rears, wings, fins, ears, tail and the arms of an octopus do what "limbs that hang free" do. **The others** are taken apart by place, size and job, never by name: legs, rails between them, arms, a head on top, lids and doors. What has none of it rocks, hops, bends and flattens.
- **Tip:** 0.4 leans far back, 0.75 on its back, 1 on its head. With Hop above a half it turns over in the air instead and lands on its feet. **Nod:** slow ones bow the whole body, quick ones only the head. **Go:** to and fro on a line, in a circle when it turns as well; below 0 backwards, feet flat. **Snap:** a stop on each beat.
- **Two ways at once** go side by side when they need different limbs (feet, trunk, head, free limbs); otherwise they take turns, five seconds each.
- **Until the grammar fills Thing.Deeds,** `Phrase.Of(text)` reads ways of moving that stand before the thing ("breakdancing dog", "tap dancing chair"); it steps back when `Words.Understand` brings deeds of its own.
- **See it:** `dotnet run -c Release --project godot/test/make -- dance out.png "dog:dance;chair:waltz" 9`; in the engine `demo/make_room.tscn -- --film=dir --say="breakdancing dog"`.

## Test
100 phrases with verbs written by somebody who does not know the tables, and what they expect to see. Films without words before a blind judge: "what does it do?" Goal 70 % for the deed, 50 % for which dance.
