# Feedback 39: the owner's notes on version 14 (28 December)

Word for word:

> a few notes on v14, mostly on typing now that I can do that:
> * the patch you put in fixed the lag problem thank you
> * objects still do not look GREAT. they look OK at best and often fall back to something I did not want.
> * pressing "M" while typing muted the game
> * objects do not interact properly with the game or with the character or with each other properly yet. For example, I cannot run into cars with a car I made. A dog does not chase a cat. I cannot "use" a magic wand. Logic of generated typed things does not make sense yet either. A plane tries to "fly" with wings that flap for example.
>
> I know you are working on a lot so I'm just putting these notes here for now

The examples are examples (docs/VERBS.md): what is asked for is the class behind each, not these five words.

## State
1. Lag: confirmed fixed by the owner on his PC (GTX 1660 SUPER).
2. Looks and wrong things: OPEN. Found on the way: "paper plane" and "glider" are the same thing, a body with a fork and wheels. Needed: a way to see what players type and get a fall-back for, a sheet of the 300 likeliest words judged blind, and an honest "I don't know that word" with the nearest offers instead of a wrong thing.
3. M while typing: changed (game/Ui/UiRoot.cs), also while writing in the text chat. Not tried with a real key press yet.
4. Interaction:
   - A made car against street cars: OPEN. Suspected from reading, to be shown first: made things ask only for the walls of houses (core/Things/Bodies.cs `IGround.Walls`); the cars of the street belong to the food list and the kerb list, which that does not know. Wanted: both get dented, pushed, thrown, by weight and speed; also lamps, trees, people, benches.
   - Dog and cat: OPEN. The rule is there (core/Modes/Maker/Between.cs) and fires in the tests (3 and 9 m, both orders), but only within 11 m; beyond that a dog does not see a cat. Not looked at in the drawn game. Wanted: seen from across a street, a chase one can recognise (barking, the cat runs up a tree or on a car).
   - Magic wand: OPEN. Look at what "use" does with a wand in the hand; a wand without further words has to do something by itself.
   - Plane: changed (core/Things/Nature.cs). Wings beat only on living things or when made of something soft (feather, leather, cloth, paper ...). plane, jet, biplane, glider: still; bird, bat, dragon, butterfly, car with wings: beat. "steel wings" still come out as feathers.
5. The class behind 4: a table of who meets what (made thing x street car, person, animal, monster, house, water, other made thing) and what must happen, each cell a test that looks at the movement, not only at the event told.
