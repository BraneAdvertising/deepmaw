# Things by name: the plan

The owner, 2026-12-25: "come up with a new innovative solution to generate high quality 3D assets extremely efficiently ... partially deployed in the game that we're developing now, but something that would help you as part of a game engine down the line ... with low draw times and minimal AI involvement in real time."

## The idea in one line
**Not a store of models, and no AI that draws while the player waits, but a workshop of makers that know what they are making.** The AI works beforehand and writes makers (small programs); the game runs them in milliseconds, without internet and without cost.

## What was there before (sources in the log)
- Scribblenauts: things made by hand, one by one. Its designer Liz England calls the story of "driven by data and inheritance" a myth: two levels only (mammal > in water > dolphin), and "every AI, and many other objects, needed tons of custom exceptions" (the vegetarian ate hamburgers). For the adjectives of the second game about 80,000 words were sorted by hand into groups of the same meaning; most were thrown out. **Lesson: exceptions are not the failure of the system, they are half of it. They get a place of their own from the first day.**
- Generators of today (Infinigen and the like): good things, but seconds to minutes each, in Blender. AI that writes such generators: papers of 2026, for training data, not for play.
- AI that makes a mesh from a word: seconds to minutes, a server, no parts, no inside, no sense of what it is made of.
- **Closest to us: RFW-A (arXiv 2610.40333, October 2026):** AI writes ONE generator per kind beforehand, checks and mends it; more than 500 kinds, 402,410 things, $10.62 per kind, then no more AI. So our first half is proven to work and is not our invention. It is made for robots: no running inside a game, no adjectives, its own text says so by leaving them out; time per thing not given. InfiniDream (2610.26853) changes existing generators for new things in up to six rounds.
- **What we have not found anywhere:** makers that run inside the game in about a millisecond, whose parts know what they are for, so that adjectives, breaking, sound, weight and wear all come from the same source. "Not found" is not "does not exist".

## The five inventions we bet on
1. **Parts with a role.** Every part says what it is FOR: carries, stands on, closes, is held, rolls, cuts air, sees, covers, holds inside. Shape alone is worthless for a word like "winged"; a role is a place where something can be fastened.
2. **Adjectives are tools that work on any thing**, never a picture per pair. 300 nouns x 100 adjectives = 30,000 things out of 400 pieces of work; two adjectives, millions. Kinds:
   - matter: wooden, golden, glass, cheese (every part takes the stuff that fits its role: a glass car keeps rubber tyres unless "all glass")
   - measure: huge, tiny, fat, long, thin (by role: legs of a giant table grow thicker than its top, as weight demands)
   - state: rusty, burning, frozen, wet, broken, old, haunted
   - form: spiky, round, twisted, melted, inflated (bends space around the parts)
   - additions: winged, wheeled, armoured, with a hat, on legs (fastened where a role allows it)
   - conduct: angry, sleepy, flying, loud, magnetic (what it does, core rules)
   - how much: very, slightly, half; order counts
   And **relations**: made of, full of, on, with, carrying, pulled by, as big as; and **crosses** (shark-car: the roles of one, the skin and features of the other).
3. **Detail that follows from how it is built.** No picture per thing. Where parts meet there are welds, screws, dowels, seams, stitches, according to the two stuffs; where hands and feet touch it is worn; where water runs it is stained; edges chip as their stuff chips. One surface program for ALL things reads stuff, role, distance to the edge, use and age, and gives finer detail the nearer one looks. So a thing costs kilobytes, all share one material, and a hundred are drawn in few calls.
4. **It builds itself before your eyes.** The coarse thing stands there in the same picture; its parts then fly into place while the finer level is made beside the picture. No waiting, and it is the show.
5. **A workshop that judges itself** (beforehand, not in the game). For every word: AI writes the maker > machine checks (closed, holds together, stands, weight and size in the range of the real one, 200 seeds without a fault, in budget) > pictures from six sides > **a judge that does not know the word says what it sees** > what is not recognised goes back. Nothing gets into the library because its author likes it. What research measured (3DCodeBench, 2026): handing a program its own errors back lifted what ran from 70 to 97 of 100; looking at its own pictures improved the result hardly at all. So: hard checks do the mending, the blind judge only lets in or sends back, and the measured reference (real sizes, photographs) is given BEFORE writing.

## How thousands fit in: cards, not functions (owner's question, 2026-12-25)
A word is a CARD of a few lines (data, one text file per topic), not a function. Code is only written for builders, and there are few of them. A card answers independent questions, because one tree cannot (a whale is a mammal, looks like a fish and lives where a ship is):
1. **is a:** its place in the tree of kinds (lion > big cat > cat family > mammal > animal). Hands down sense and conduct: what it eats, fears, whether it swims. Also the way up for unknown words.
2. **built by:** one of about 60 builders (four-legged, bird, fish, post, box with doors, seat, vehicle on wheels, vessel, dress, dish, tower ...). NOT the same as 1: a lamp post and a road sign share the builder "post", a whale has the builder "fish-shaped".
3. **like:** another card it starts from, with only the differences: lion = like cat, 190 kg, mane, tuft on the tail, sand colour, plain. A tiger = like lion, no mane, stripes.
4. **made of:** stuffs by role (coat: fur short sand; claws: horn). Surface and sound follow from it.
5. **size:** real measures with the source.
6. **does:** lights, rolls, roars, can be climbed; with what strength.
7. **marks:** the two or three things by which people know it (mane!). The workshop checks these first; they must stay visible at the coarsest level.
8. **words:** synonyms, plural, other meanings.
What a card does not say comes from "like", then from the builder, then from the kind. Exceptions stand on the card itself.
Example: `lamp post | is a: street lighting | built by: post | made of: iron painted | size: 4 to 6 m | parts: foot, shaft, arm, lamp | does: lights at night, conducts | marks: lamp on top`.
**Measure:** time and lines per new card. Aim: a new word like an existing one under 10 lines and no code. If more than one card in ten needs code of its own, a builder is missing.
**Order:** by how often people name the thing, builder by builder, not topic by topic at random: one builder opens dozens of words.

## Exceptions from the first day
One plain table beside the makers: (thing or kind, adjective or situation) > what differs, with a reason. Read last, wins always. The workshop proposes entries when a pair fails; every entry that turns up in five kinds becomes a rule instead. Also sorted there: words with two meanings (bat, crane, bank), and a read-through of synonyms by hand, because a word list taken over blindly once gave that game an insult as a synonym for a fruit.

## Words
Known word > maker. Unknown word > a dictionary with kinds (WordNet, licence allows it; keep its notice) up the tree to the next kind that has a maker, with the features its description names (big, striped, metal) put on as adjectives. Then the game says openly what it understood: "zeppelin: made as an airship". Spelling, plurals, synonyms. Not: weapons as goods of the shop window, real persons, names and figures of others, anything indecent; these words give a polite joke.

## Living things
Body plans (four legs, two, wings, fins, snake, many legs) with proportions, skin (fur, scales, feathers) and a gait by rule, as our four monsters already walk. The hardest part: people see at once what is wrong with a face. Start with animals seen from some distance.

## Measures (these decide, not taste)
| | now | step A | step B |
|---|---|---|---|
| words with a maker of their own | 33 street things | 60 | 500 |
| adjectives and relations | 0 | 25 | 100 |
| recognised blind, first answer or its kind | not measured | 80 % | 90 % |
| 200 random pairs adjective + noun: looks and acts as meant | 0 | 70 % | 85 % |
| word to coarse thing in the picture | not measured | within 2 pictures | same |
| word to full detail | 0.7 ms mean, 8 ms most (three meshes, no drawing) | under 50 ms, no picture over 16 ms | same |
| memory per kind | small | under 100 KB | same |
| 300 different things in view | not measured | draw calls by stuff, not by thing | 60 pictures a second on a middling card |

## Who builds it
- **words** (h33/story): language, adjectives and relations as tools, nouns.
- **matter and shape** (h33/city): roles, the shapes still missing (soft and grown forms that flow into each other), the surface program, detail from construction, building itself.
- **living things** (h33/sea): body plans, skins, gaits.
- **workshop and judge** (h33/build): checks, six pictures, blind naming, the table above; never judges what it made itself.
- **play** (h33/modes): Survival with a maker.

## For later games
`core/Make` knows no game and no engine. The same workshop fills streets, shops and worlds of another game: a new game = new words and a new style (proportion, colour, edges), the same makers. That is the part worth owning; drawing, sound and windows stay with Godot.

## Where it can fail
Things known by one exact look (a certain car, a face) are the weakness of makers. Many words are not things (freedom, Tuesday). 500 good words need weeks of work beforehand, whoever does it. And a wide library with no fun in it is a catalogue: Survival must show early that inventing pays.

## Fewer and stronger adjectives (25 December, 22:00 UTC, after the owner's question)

An adjective stays if it changes what a thing does in play, or is seen at the size of a thumb. Kept, about 40 effects: size (tiny, small, big, huge, giant); shape (long, tall, wide, flat, fat, thin), because each is one stretch and matters in play; colours; twelve materials (wood, stone, metal, gold, glass, ice, rubber, paper, wool, marble, clay, crystal); states (burning, frozen, wet, electric, sticky, slippery, glowing, broken, rusty); living (angry, friendly, sleeping, flying). Dropped for now: styles (royal, fancy, elegant, ornate) and fine shades. Near words lead to the kept ones; what is dropped is answered in words. Basis (tools/make/results/3/score3.txt): blind judges saw the adjective in 26 of 80 answers; square, skinny, slim, thick, chubby, high and short were seen by nobody at the mild stretches of that lot. Styles such as royal or elegant were NOT in that lot: dropping them is a judgement (they change nothing in play), not a measurement. Whether the stronger stretches are seen is for the next blind lot to say.


## From flat puppets to nearly real (2026-12-26)
The owner: the 2D game "got away with a lot": basic structures on flat models. "To elevate us from not only 2D to 3D but to something close to realistic, you will need to come up with an engine or something truly innovative."
- **Goal in words:** believable, not photographic: stuff, light, weight and motion as in the world; shapes a little simplified. Marks from near today about 5 of 10, artists' models 8.5.
- **Bet 1, bodies that mean to do something.** Moves (docs/VERBS.md) are what a body WANTS; what one sees is that wish pulled through its weight: springs by the mass and stiffness of each part, contact with the ground, what hangs follows late (ears, tail, lids, cloth, belly). So an elephant, a chair and a jelly do the same dance in three ways that nobody made.
- **Bet 2, sculpted pieces, put together by rules.** Rules alone are good at made objects and weak at faces, paws and folds. A kit of some 200 well-made pieces (heads, paws, hands, hooves, wings, leaves, handles, wheels), free for any use or our own from Blender, each with places to join and dials to bend it; the rules choose, bend, join without a seam, and clothe them in one stuff. At play: no AI, a few tens of MB.
- **Bet 3, a workshop that improves itself, beforehand.** Make, film, blind judge, find the commonest fault, mend the shared piece, again. What ships are only the results.
- **How each is tested:** bet 1: the same dance with and without weight, blind: which looks alive? Bet 2: one dog and one lion, by rules alone and with sculpted head and paws, blind mark from near. If it does not gain 1.5 marks it is dropped.

## Adjectives: what a thing is goes over to whoever comes near (2026-12-27)
The owner on version 12: "I wasn't able to tell if my adjectives were working". One rule instead of a hundred cases:
- **Seen:** each adjective lays one or more of 32 qualities about its thing (`core/Things/Airs.txt`: quality, then its words; words that only set dials get theirs from the dials, `Aura.Of`). Each quality has one look, drawn from the first second as long as the thing stands (`game/Make/FxAirs.cs`). Poison also dyes the thing, a ghost pales.
- **Does:** each quality is a gift to a monster that comes near (`Aura.Gives`, one table: reach, nerve, slowness, seconds, gaze, push): a slow thing slows, a scary one scares, a venomous one poisons, a rich one tempts, a stinking one keeps off, an explosive one goes off. One at a time, every five seconds, weaker the more often it has met the thing (`core/Things/AuraOn.cs`). Current, glue and oil keep the rules they had. A monster that has caught something carries the same look; poison turns it green, frost blue.
- **Told:** the line on the screen says once what the word does, and then what came over the monster.
- **A new word** is one word in Airs.txt. `MakeTest adjectives list` shows for every adjective whether it is seen and does something, `MakeTest aura` what each quality does to a monster in eight seconds.
- Colours and patterns are only looks. What is not understood is named in the note.

**Living things with long hair** (`Life/Shag.cs`): some hundred blades of three triangles with the light of the skin under them, by rule from `hair` of the coat; `skin: shag` says how many. `skin: ape` gives the face of monkeys and apes; `hands: fingers | on fore | ...` hands and gripping feet. A tail thinner than the net of the skin is fine needs `own 1`.

**Things joined with things** (`Wide/Joined.cs`): ways of saying it, put into the forms the reader knows. `MakeTest parts`, `parts fresh`, `parts last`: phrases of three parts and what is missing in them.
