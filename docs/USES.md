# Made things do what one made them for

The owner, 2026-12-26: "what would make this system work and be interesting to play would be generating objects that operate as you would expect the user is intending to use them, or at least operate in a way one would want. For the ladder with wings example, a user may draw such an item to climb onto the ladder and use it to fly away." His examples (wings, a rock, a car, an animal, a building) are examples, not the list. **A list of five verbs is the wrong answer to this.**

## The measure
Not "how many verbs work" but: **a player names a thing, and what it then does by itself, and what it does when one uses it, is what the words made them expect.** See "The expectation test" below.

**Corrected by the owner the same day:** "Users may generate objects to have something happen passively. In the winged ladder example, I would expect that ladder to behave passively and slowly ascend with flapping wings. A user has to grab on quickly to catch it. Unless you said something like 'domesticated winged ladder with saddle and reins'." An earlier version of this file said that every thing waits for its maker and is steered by whoever is on it. That was wrong.

## The rules
1. **A thing has a nature, and it lives it from the first second, whether anybody touches it or not.** The nature follows from what it is and from the words. Four kinds, and everything between:
   - *Lies there* (rock, ladder, piano): does nothing until something happens to it.
   - *Does its thing* (winged ladder, burning barrel, ringing clock, bouncy sofa, balloon): goes on by itself, without a goal, in a way one can read and use: the winged ladder rises slowly with beating wings and drifts.
   - *Has a will* (lion, angry toaster, scared piano): wants something, by its mood; it owes its maker nothing.
   - *Made to be operated* (car, boat, crane, lamp with a switch): stands ready until somebody works it.
2. **The words set how far it obeys.** Nothing said: its nature. Tame, domesticated, trained, loyal, my, remote-controlled, and parts for control ("with saddle and reins", a leash, a steering wheel, a handle, a switch) hand it over, by the part: with a saddle one stays on, with reins one steers, on a leash it follows, with a switch it goes on and off. Wild, angry, haunted take it away, even from a car. So "winged ladder" is a chance to be caught, and "domesticated winged ladder with saddle and reins" is a mount.
3. **What a body can do to a thing** follows from places on it, never from its name: grab it and hang on, take it, get on it, get into it, push it, open it, set it off. Any thing has several of these, moving things too.
4. **Being carried is not steering.** Whoever hangs on, stands on or sits in a thing goes where it goes; steering needs rule 2. What is held in the hand is the holder's: umbrella while falling: glide; fan: blow.
5. **Things join.** What is tied, stuck, loaded or set on another thing brings its abilities along: tie a balloon to a sofa and the sofa has it.
6. **Adjectives are abilities as well,** not only looks: winged, wheeled, bouncy, sticky, burning, electric, angry, friendly, giant.
7. **The likely wish first.** One key does the most probable thing, and its word is shown before it is pressed ("Grab on", "Throw", "Get in"; "Fly" only where one steers); holding the key shows the others. Probable = what the thing does best, times what helps now: a monster close by puts getting away and hitting first; water ahead puts floating first; a height puts climbing and gliding first. Seat, handle and door in front of the eye count more than those behind.
8. **When it cannot work, it fails in a way one understands and can laugh at:** wings too small for a piano: it hops, flaps and sinks. Never: nothing happens.
9. Strength, height, time and price follow weight, size and stuff, so that a fly-away ladder is a way out for a while and not the end of the game.

Weapons stay out (docs/THINGS.md); what one holds can be swung, thrown or pointed all the same.

## Words never change the player (the owner, Dec 26)

The player stays a normal, rather helpless person. What is made does the rest.
- An order about oneself ("make me fly", "make me invisible", "turn me into a dragon") brings nothing and costs nothing. The line says what would help: "Words make things, they never change you. Try: wings on a backpack." (core/Make/Wide/Yourself.cs)
- A thing said to change the player ("a wand that makes me big") comes as the plain thing, with a note. "A cape that makes me fly" is a cape with wings.
- "Make me a sandwich", "heal me", "a robot that protects me" and everything said about others stay as they were.
- What has two shoulder straps and weighs at most 25 kg is put on the back. If it can fly (wings, jetpack, propeller, balloons), jump takes off, jump or run climbs, crouch sinks. After landing it is still on. It tires after about 40 seconds in the air and recovers on the ground. Taken off in the air, one falls.
- Test: SeatChecks (match), ExpectChecks (phrases), `net_test wears` (a guest, with delay and loss).

## The expectation test (beforehand, not in the game)
- 200 phrases: the likely nouns, half of them with an adjective or "with ...", none chosen because it already works; among them 30 pairs that differ only in who is in charge (winged ladder / domesticated winged ladder with saddle and reins; lion / tame lion on a leash; car / haunted car).
- A judge that knows nothing of the game is asked for each: "You are a person on foot, chased by a giant monster (or: at a cliff; at the shore). You have just typed this and it appears. What does it do by itself in the first ten seconds, if you do not touch it? What do you do with it, and what happens then?" Two answers a phrase, written down BEFORE anything is built, and never changed afterwards.
- The answers are sorted by what they ask of the game. **What is asked for most is built first**; this decides the order, not our taste.
- A machine then plays each phrase: left alone, does it do what was expected; does the first key do what was wished? Share met: first number now, goal 80 % of each; every one that fails still answers by rule 8.
- New phrases for every later round, so that we do not learn the test by heart.

## Order
1. The list of expectations (cheap: words only). 2. Natures (rule 1) and the words that change them (rule 2). 3. Bodies: grab, stand, sit, hold, be carried, also by things that move (rules 3, 4). First film: the winged ladder rises by itself, she runs, jumps, catches the last rung and is carried off; then the same with saddle and reins, steered. 4. What the list asks for most. 5. Joining things. 6. The key that offers the likely wish. Balance after each with the pilots.
