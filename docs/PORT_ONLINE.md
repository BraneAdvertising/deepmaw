# Online play in the Godot version

Two to four players. One of them is the host: that PC alone runs the world. No server of ours, nothing to pay.

## How it works
| part | file | what |
|---|---|---|
| packing | godot/core/Net/Bits.cs, Snapshot.cs | values of any number of bits; a frame is sent as the difference to one the receiver is known to have, places guessed from the speed first |
| host | HostSession.cs | 60 steps a second; plays each guest's input at its own tick; 20 snapshots a second to each guest; the list of lasting changes (house lost a floor, thing eaten) once, reliable, in order, and to late comers from the beginning |
| guest | GuestSession.cs | the own body moves at once with the host's own rule (`PredictOwn`) and is set right when the host's word differs; everybody else is drawn a moment in the past between two states that really were |
| fairness | HostSession.SeenBy | a bite or blow is judged by what the biter saw, at most 0.4 s back |
| seats | HostSession | full, wrong version, closed: said so; who loses the line has 60 s to come back into the same body, meanwhile the computer plays it; also with the game started anew: known by a random number each PC keeps (`GuestSession.Home`), else by name; at once, if the old line is silent for 1.5 s |
| the real world | WorldSim.cs | joins core/Sim, Monster and Food to the sessions; a guest guesses with Monster.Move, the very code the host walks with; what is eaten is found by comparing the list of things with the last step |
| wire | godot/game/Net/PeerTransport.cs | any of Godot's MultiplayerPeers; ENet by address now |
| to play | godot/game/Net/OnlineGame.cs, demo/online_game.tscn | the page (host, matches in this house, an address) and the game with the core lane's own views |
| same house | godot/game/Net/LanFinder.cs | the guest calls into the local network, hosts answer: no address to type |

### What other lanes have to keep in mind
1. What moves a body belongs into `Monster.Move` (walking, falling, swimming), read only from the body, its command, the island and the obstacles. A guest runs it several times for one step when it sets itself right: no counting, no dice in there. New state that steers the walk needs a field in `ActorState` (now: knock-back, weight, stride, planted feet).
2. Things are known by their number in `Food`: both PCs have to add the same things in the same order. Things added during a match (torn flesh, prizes) are sent by `WorldSim` by itself, in their order. Things that move: see People and cars.
3. Houses: see the next section. Whatever breaks rooms goes through `Breaking.Strike` on the host; it is sent by itself.
4. Bites and blows of a player (core/Combat): judge them with `HostSession.SeenBy`. Done for core/Combat (next section).
5. Both PCs make the list of things from the seed; a guest compares number, kinds, order and the houses' shapes with the host's on joining (WorldSim.ListOf). So that two systems compute alike, core has its own sine, power and the like (godot/core/MathF.cs); godot/test/same checks it, and the game prints the sums with `-- --same`: two PCs that print the same can play together. Not yet compared on Windows.
6. Whatever `Monster.Move` reads from the step before must be in `ActorState` (the depth of the water was missing), and what depends on time must ask `World.Time`: a guest sets it for every step it guesses. MoveK, TurnK, GuardYaw and SpeedMul are sent since fights are online.
7. The list of changes only grows (about 2 bytes for an eaten thing); it can start anew when a tier ends.

## Fights (core/Net/FightNet.cs)
The host alone runs `Brawl`. It sends no running clocks but steps of the match: "this hold began at 583", "it is up again at 906". Every PC shows a thing when its own picture gets to that step, so news that comes late by a different amount on every line does not matter as long as it comes before the picture does (a guest draws the others 0.3 to 0.6 s in the past anyway).
- **A body that is held, thrown, dazed, down or in a shoving match belongs to the fight.** Its own player sees it where and when everybody else does; in all other moments it answers at once. The change from one to the other is a glide.
- **The own keys** are answered in the same picture: `Brawl.Ask` starts the swing, sweep, dash; the host's word replaces it a moment later. The swing waits at its end until the picture has come to what the host says of it. About one shown bite in eight was refused in the check: the monster was already held or dazed, and its player could not know yet.
- **Judging:** for a guest's choice of victim, the moment its jaws close, and its ray, the others stand for that instant where this guest saw them (`Brawl.Eyes`), at most 0.4 s and one body radius back.
- A press whose packet comes too late counts in the next step instead of being lost, and is never played twice.
- **Moments** (blow, throw, tear, quake, ...) come as events with their step and reach `World.Events` of every PC when its picture is there. Newcomers do not get old ones.
- Swallowing between players: the numbers of `Modes.Match` for a duel; who is swallowed is out for good in Duel, Last and Survive; Feast and Free: see the table. Which online modes there are and how they end is for the modes lane to say.
- **For pictures and sounds:** read `WorldSim.Brawl[id]` (the `Fighter`), on host and guest alike. Attack, phase, T, Down, Fall, Holder, Beam, Parts are filled on a guest too. Not filled: Computer minds (Say), Chomps, Hits, `Powers.Have`.

Compared: every beginning and end, step by step, bots of equal size with powers of level 2.

| check | line, each way | compared | falls, holds, throws, shoving | sweeps, rays, bites |
|---|---|---|---|---|
| four Godot programs, R 3, 40 s | 150 to 180 ms, 3 % lost | 138 to 146 per guest | 0 steps apart, none missing | 0 steps apart |
| net_test, R 3 / R 14 / R 5 with growth, 120 s each | 150 to 180 ms, 3 % lost | all | 0 steps apart, none missing | at most 2 % more than one step apart; what lasts under five steps may not be shown |

A guest's data in a fight: about 20 kbit/s, largest packet 306 bytes. The own body in a fight is set right 5 to 7 times a second, by up to 7 m at R 3 (a throw one has not heard of yet); drawn, it moves at most 1.2 m from one picture to the next. There were no throws in the four-program run; net_test had a few.

## Houses (core/Net/TownNet.cs)
The host sends every hit that took rooms (`Breaking.Told`), on a grid of 1.6 cm, with its step. Every PC strikes the same and works out with core/City/Breaking what hangs free, what gives way and when. Nobody sends rooms.
- A guest's houses run at the step its picture shows, and only as far as all changes are known (a snapshot says how many there were).
- The changes of the last 10 steps go out again with every snapshot, so a lost packet is made good after 50 ms instead of a round trip. Before that the houses were behind the picture in 15 % of the pictures at 150 ms and 3 % lost, now in none.
- In case a PC computes differently: once a second the host sends a sum of every house that changed, and of four others in turn. A guest whose sum differs asks for that house and gets it room by room. Tried by taking five rooms away on one PC: mended after about a second. In all other runs it was never needed.
- Where a landing mass strikes comes from the host; the way it falls is each PC's own picture.
- From R 1.92 a body eats its way, so a guest's guess walks through walls it does not yet know to be open.
- A new hit: call `Strike` on the host in the step in which it happens, before or after `Breaking.Step`, both are right.

## People and cars (core/Net/CrowdNet.cs)
Who is eaten is a lasting change by its number in `Food`. Where they walk, every PC works out with the same core/Street/Crowd in the step of its own body; with every snapshot the host gives the true place of 16, near this guest first, the rest in turn.
What one eats oneself vanishes in the same picture and comes back if the host does not confirm it (in the checks: 811 shown at once, 1 given back). Things of 20 m and more and rocks wait for the host. What others eat vanishes when the word is here, up to half a second before their jaws get there in the picture.

## Police, army, hunters of the sea (core/Net/ArmyNet.cs)
Only the host moves them. Ten times a second it tells where the living vehicles and hunters are; a guest shows them between two such words, at the step its picture shows. A shot is told once, with place and speed, and flies on every PC by the rule of core/Combat/Army.cs until the word of its impact. For pictures and sounds: `WorldSim.Army` and `WorldSim.Hunters`, filled on host and guest alike; the events (Siren, Shot, Impact, Wreck, Fin, Lunge, Maul, Beaten) come through `World.Events` at their step.
Four Godot programs, R 8, 150 to 180 ms, 3 % lost: vehicles 0.2 m off on average, 1.6 m at most, 2 or 3 of about 2 100 looks there on one side only; 44 to 48 shots and impacts per guest, all at the same step. net_test up to R 16 with 20 vehicles: at most 20 m off once. The hunters are sent the same way, but no check has seen one yet; nor a wreck or a siren.

net_test `forces`, 150 to 180 ms, 3 % lost, 120 s: siren, a tank and a flying machine destroyed, 22 moments of hunters (seen, about to bite, bite): all on both guests at their step and place; hunters 0.36 m off on average, 2.3 at most.

Compared (bots that walk through the town; net_test `houses`, net_proof.js `TOWN=1`):

| check | line, each way | rooms | people and cars |
|---|---|---|---|
| net_test, R 9, 60 s, a third guest comes after 30 s | 150 to 180 ms, 3 % lost | 89 houses, 6 786 rooms; list compared after every step, 9 177 times: always the same | 129 eaten, the same; within 8 R of a player 0.4 m off on average, 0.6 % by more than 3 m |
| four Godot programs, R 8 | 150 to 180 ms, 3 % lost | 59 houses; list compared twice a second, 59 or 60 times per guest: always the same | 79 people and 19 cars eaten, the same |

About 60 to 80 kbit/s to a guest in the town with the army, about a third of it for people and cars. Largest packet 1 146 bytes.

## A match from lobby to result (core/Net/PartyNet.cs)
The host chooses mode, hour, weather, rivals and length before it opens the lobby, because every guest builds its world from them (`PartySetup`, sent with the welcome). Then: Lobby, Countdown (3 s, everybody stands still), Play, Over.

| mode | players | swallowed | ends |
|---|---|---|---|
| Duel | 2 | has lost | one swallowed, or 8 minutes: the bigger one wins |
| Feast | 2 to 4 | the host chooses (`PartySetup.Out`): hatches again after 10 s, far from its eater, at half the eater's size and never larger than it was, 5 s untouchable, its score counts on (default); or out for good. Computer rivals are always gone for good | one left, no player left, 60 % of the island eaten, or 12 minutes; who is left first, then by food eaten |
| Free | 2 to 4, 0 to 3 rivals | as Feast | as Feast |
| Last | 3 or 4, 0 to 3 rivals | out, watches the others | one left, no player left, or 12 minutes |
| Survive | 2 to 4 people on foot, 1 to 3 monsters | out, watches a friend | the helicopter leaves (after 5 minutes and 45 s), all who can still come are in it, or nobody is left |

A host who leaves ends the match with a result for all. If its program dies, each guest shows what it knew. A guest whose line is cut is waited for 60 s; its program knocks again by itself every 8 s for 40 s (`Rejoining`), builds the world anew and plays on; checked with real programs, a cut of 18 s in a duel (PARTY=cut). One who says goodbye is gone at once. Fewer than two people: over. New players may come into a running Feast or Free, not into Duel or Last. When all say yes at the end, the same people play again in a new world.

For an interface, the same on every PC:
- `OnlineGame`: `Party`, `Rules` (the WorldSim, null without a match), `Me`, `Watched`, `Round` (counts up with a rematch: the world is a new one then), `HostGone`; to call: `Host(PartySetup)`, `Yes` (ready, later rematch), host only `StartMatch()`. `OwnPages = false` keeps the plain pages of `PartyPages.cs` away.
- `Rules`: `Stage`, `StartsIn`, `Roster[seat]` (In, Waiting, Yes, Species, Actor), `Seated`, `AllYes`, `BackIn(actor)` (0 it is there, seconds until it hatches, -1 it is out), `Hatches`, `EatenBy(actor)`, `Match` (Left, Elapsed, Devoured, Notices), `End`, `Standings` (best first).

## Survival together (core/Net/FootNet.cs, core/Modes/Survival.cs)
People are not monsters: they are actors of their own (number 24 + seat). A guest guesses its own person ahead with the same `Survival.Walk` the host runs; use, flare, manhole, who is hunted and who is down are the host's word, told with their step. The guest's `Survival` is never stepped but filled, so `SurvivalGame.cs` and the HUD read the same object as alone (`OnlineGame.Walk`).
Only together: a monster that walks over somebody it does not hunt knocks them down; they bleed for 30 s, a friend within 2.4 m who holds the use key helps them up in 3 s (js/coop.js). Swallowed is out for good. The web version had a health bar as well (debris, cars); the port has none, alone or together.
Checked: net_test `foot` (three matches, 30 or 150 ms and more each way, 3 % lost): the friend 0.02 m off on average, 0.14 at most; the monsters 0.05 m; who is hunted, cars, flares, falls and the table the same on both; about 35 kbit/s. Two real programs: PARTY=foot.

## The maker for two to four (core/Net/MakeNet.cs, Helm.cs, core/Modes/Maker/Shared.cs)
All of you are makers, or some are makers and others play the monsters (chosen in the lobby; somebody has to be a maker). The rules are those of the maker alone and run on the host only.
- **A request travels as words.** Guest to host: the phrase and the place. Host to all: phrase, seed, size of the first monster, place, whose. Each PC works out the same `Plan` and makes the things itself, beside the picture. Whoever adds dice, the clock or the machine's language to core/Make or Plan.cs breaks this: `net_test prints`, `make`, `plans` find it.
- Each maker has a charge, a memory of words and seeds of its own (`ChargeOf`, `SeedOf`, `Price(plan, person)`). A no of the host comes back as `Denied`.
- Things that move are in the snapshots (`Things`/`TakeThings`), breaking, vanishing, sitting on one another, ropes and deeds with an aim are events (`It`). A new way of changing a thing in place (larger, another colour) needs a word here; size is there already.
- **Places.** Who sits where is the host's word: two who press in the same step get two places. Everybody on a thing is placed from the thing as it is shown on that PC, so nobody trembles or slides.
- **The driver steers without delay** (Helm.cs): the host tells its whole motion, the driver's PC works out the steps since then with the same `Doings` and `Bodies`, and plays them again when it was wrong, as with one's own body. Flare key: hand over the helm. A line that is silent for 2 s frees the helm (`Silent`): the driver goes along if there is a place, else gets off.
- Checked by net_test `make`, `rides`, `plans` (150 to 180 ms each way, 3 % lost) and `net_pages.js maker` (three real programs, typed through the real line).

## Hunted: Survival with a player as the monster (core/Modes/Prey.cs, core/Net/PreyNet.cs, game/Modes/HuntView.cs)
Host a match, Survival, Who is the monster: One of us (`PartySetup.Hunted`). Somebody offers in the lobby, else it goes by turns (`Turn`), the next one in each round. 360 s, 30 s before it may bite, then the helicopter. The host chooses its size (`Bulk`): R 1.2, 4 or 14; it at most doubles in a round.
- **Seen** (`Prey.Sight`, host alone, each step): within 120 m, on the screen of the monster's player (a cone from behind the monster along its view), and a free line from its head to at least two of head, chest and hips of the person (`core/Modes/Sight.cs`, `Sight.Open`, the one rule for players, the computer's monsters and, through `Round` and `Inside`, the light at the foot of what hides: houses, made things, cars up to the lower edge of their windows, vans, buses, lorries, closed fences, hedges, kiosks, skips, big trunks, other monsters; one looks through a picket fence); not in a manhole, not crouching in the water. Any house wall counts as shut, shop windows too: the town does not know glass. Glow full after 0.4 s in sight, gone at once.
- **Aim**: among those who glow fully within four times the reach of the bite; the use key goes to the next one. A held person can be bitten to every side; otherwise only before the jaws.
- **Who is told**: glow and aim only the monster's seat (`Glows`, `Locks`), "you are seen" only that person (`Spotted`). The places of all bodies go to every PC as in every match, for picture and sound: a changed game could read them.
- **Not shown**: names and dots of people to whoever plays the monster (in the Maker as well); dot, arrow and panel of the monster to the people.
- Hooks for effects and sound: `SurvivalGame.Glow(person)`, `Lock()`, `Spotted()`, `HuntView.Stung` (once, when one begins to be seen).

## The story for two (core/Net/StoryNet.cs, PoliceNet.cs, WardNet.cs, GarrisonNet.cs, AbyssNet.cs, core/Story)
Chapters 1 to 13, all of them, from the menu (Together, Story; `StoryGame.Together` is the last chapter offered). The host plays its own hero with its own save; the friend is a second DEEPMAW beside it, as big as the hero at the start of the chapter, and keeps no save.
- Together: what either of them eats counts for the goals, the taller one counts for the height, both have their own health, falls of both count against the same limit. The host skips scenes. A friend who leaves is taken out, the host plays on alone; whoever comes late or again starts beside the hero. The two walk through each other (`World.Mates`: doors are narrow, and pushing bodies are what a guest guesses worst: 264 corrections in chapter 4 before, 4 after) and do each other no harm.
- Whoever hunts them (animals, police, guards, soldiers, the machine) minds the nearer one that is on its feet (`ShoreLife.Nearer`). Both have to do it: leave the circle of the police, leave the quarantine of chapter 5, be in the sea at the end of chapter 6. Being down beside an officer loses the chapter alone; for two only when the other one is not on its feet either.
- The host runs the chapter (`StoryRun`, with `Friend`). A guest's `StoryRun` has `Follows` and is moved by events: scene, skip, goal, line, end, a wall, a roadblock, a building, a fence post, each with its step. The scenes themselves run on every PC.
- The small animals move on every PC by the same rules; the host sets up to 14 near a player right with each snapshot. Officers, cars, the people of the hospital, ambulances and soldiers are moved by the host alone and told in turn, four or five times a second, more often while they walk; a guest shows them between two such words. Their shots are light and noise on a guest, the health is the host's word.
- Chapter 7: each lies in wait, comes up from below and rams for itself. The machine goes for whom it sees or feels; it has lost them only when both are hidden, and its sonar hears either. Boats go round a point: centre, width and way are told once, then every PC sails them alike. Chapter 8: the machine stays with the one it fights until that one is down or the other is less than half as far; blows of both count, either may give the last Atomic Breath, both grow by it.
- Chapters 9 to 13 run on the match rules (`Core.Modes.Match`, with `Second` = the friend): the rivals mind both, what either swallows counts. Who is swallowed comes back after six seconds beside the other one, at most 0.7 of its size, safe for four seconds; the third time in all (as many as falls are allowed) it is lost, or when both are gone at once. A meal makes more of the smaller of the two (up to six times, `StoryRun.Catch`): without that one of four test pairs lost chapter 10, which alone is always won. The news of the match go to the guest as in Free Play.
- The clock of the chapter is the host's on both PCs, however slow the pictures are.
- Chapters 11 to 13: the bigger of the two is the measure (what a rival grows to, when the Earth lets go, when the Sun fits). At the end of 13 the bigger one becomes the star; the other one falls into the hole with everything else, and the chapter is won for both. `Tale.Star` tells the guest when it began, the picture follows from the seconds since.
- Places and sizes are whole numbers (`NetConst.Pack`): exact to a millimetre up to 1900 km (sizes 116 km), beyond that steps of a six-millionth of the value, up to the end of the cosmos.
- Chapters 5 to 13 have a fight of their own, 5, 6 and 9 an army too; `WorldSim.Brawl` and `WorldSim.Army` are those then. The machine of chapter 6 is a body in the snapshot like any other.
- Lines reach a guest by themselves (as a number when they stand in `StoryTexts.Lines()`, as text otherwise). A new scene has to stand in `StoryRun.SceneIds` and `TellScene`, or a guest does not see it.

Checked (net_test `tale`, `wanted`, `mercy`, `cordon`, `fort`, `deep`, `fission`, `titans`, `isles`, `beyond` (11 to 13), `gulped` (swallowed and back), each chapter won by two test players, up to 180 ms each way, 3 % lost): same scenes, goals and lines on both; animals 0.02 to 0.06 m off on average, police 0.11 m, hospital 0.01 m, soldiers 0.03 m; 36 to 76 kbit/s. Alone the chapters give the same numbers as before (StoryTest `play`). Real programs: PARTY=story, police, ward, ring, base.

## Measured
In one process, simulated time, four players and three rivals (tools/port/net_test), bytes with all headers:

| line, each way | own body set right | inputs there in time | others shown | each guest down / up, bytes a second |
|---|---|---|---|---|
| 5 to 7 ms, no loss | never | 100 % | 133 ms ago | 2 800 / 620 |
| 60 to 90 ms, 2 % lost | once in 17 s, at most 0.4 m | 99.5 % | 333 ms ago | 3 100 / 620 |
| 120 to 180 ms, 10 % lost | once in 10 s, at most 0.55 m | 98.8 % | 633 ms ago | 3 000 / 620 |

Bites at the very edge of the reach, 60 to 80 ms each way: 6 of 157 hit when judged by the present, all when judged by what the biter saw.
A host's step costs about 1 microsecond and 7 bytes of memory for the net itself.

With the real rules (three players, 40 s, eating, running, jumping): own body set right by at most 1 cm at R 0.4, 2 cm at R 12 (60 to 90 ms, 3 % lost), 3 cm at R 40 (100 to 150 ms, 5 % lost); at rest everybody stands at exactly the same place; the same things are eaten everywhere; 1 500 to 2 600 bytes a second to a guest.

Real programs, real island (REAL=1): one host and three guests, R 3, 60 to 90 ms, 3 % lost: same world on all four, same places, largest packet about 125 bytes. Own body set right by 0.4 to 0.8 m at most when the players keep apart.

**The wide sea** (core/Scale, 10 257 things in the test world): a giant of R 600 swallows the first island: 7 800 changes, alike on both PCs after 0.3 s, under 10 KB for that; ships at most 1.6 m apart. A giant eats the ground it stands on and a guest hears of it a round trip later: its body is set right by up to 0.45 of its radius then.

**Weak spot: bodies that touch.** Two of R 3 that push each other: 3 corrections a second, the largest 1.2 m (rules alone); four programs whose players run for the same meals: up to 1.5 m in three runs (up to 3.1 m before the guess met the others at their newest reported place instead of where they are drawn). The picture eases it away in about a tenth of a second. The fight lane's holds and throws must therefore not be guessed: while `Rooted` or held, a guest follows the host.

Real programs, stand-in world (tools/port/net_proof.js): one host and three guests, four Godot processes on one machine over ENet, the guests through a UDP line of 60 to 90 ms each way with 3 % lost: same world on all four at the end, corrections at most 0.45 m, 1 to 2 % of inputs late, largest packet 202 bytes, a fifth player is refused. Local search: found and joined in one test on one machine.

NOT verified: two machines, a home router, the firewall question Windows asks at the first hosting, a real line, two PCs that really compute differently (Windows and Linux), other species than DEEPMAW online (no models yet), the name tags over friends by eye, a gamepad on the page.

## A PC that stands still, a line that is cut

| where | silent for 2 s | given up after | then |
|---|---|---|---|
| lobby | the row says "does not answer" | 60 s, both sides | the guest knocks again by itself for 120 s |
| the first knock | "No answer yet, still trying…" | 60 s (the engine itself gives up after 30, so it knocks again) | what to check: match open, firewall, "Friend elsewhere" |
| loading (the island, the first pictures) | "loading…"; the host cannot begin before everybody has loaded | 120 s | as in the lobby |
| match | "Waiting for Bo…" on the host, "Waiting for Ana…" on the guest | 15 s, both sides | "Connection lost, trying again… 40" on the guest, "Bo has lost the connection, the place is kept for a minute" on the host; back in the same body |

If nobody answers within the 40 s the guest gets the result page of what its computer knew. Checked with programs that were held for 12 and 24 seconds: `node tools/port/net_pages.js <game> silent`; what everybody reads in Duel, Feast and Survival with up to four, when one comes late, leaves, or the host goes: the same script with `duel`, `feast`, `survive`, `hostleaves`.

## How friends find each other for free
| way | cost | what friends do | state, source |
|---|---|---|---|
| same house | none | "Find" | built (LanFinder) |
| address | none | the host opens UDP 47623 in the router and tells friends the address | built. Does not work behind a provider's shared address (CGNAT) |
| router opens the port itself (UPnP) | none | the host presses "Friend elsewhere" in the lobby, "Copy the address", and sends it | built (Door.cs), checked against a stand-in for a router (tools/port/net_door.js: opens, only rules without an end, says no, provider shares the address, no router), not with a real one. Many routers have it off: the lobby says so and what to do. Nothing is opened without the button. The rule is made for ten minutes and renewed every five while the match is open; it is taken out when the match or the program ends, and after a crash it runs out by itself within ten minutes. Routers that only take rules without an end: the port is written down (user://door.txt) and the next match on that PC takes a left rule out |
| own private network, e.g. Tailscale | free personal plan ("for free, indefinitely", tailscale.com/pricing, read 2026-12-24) | both install it, then as "address" | nothing to build; needs an account there |
| **Steam: invite a friend** | the relay network costs us nothing extra that we found; the game itself costs 100 USD once per app, credited back after 1000 USD of revenue (partner.steamgames.com/doc/gettingstarted/appfee) | click on the friend | **recommended for the release.** Connections between players on Steam go through Valve's relays, no ports, addresses hidden (partner.steamgames.com/doc/features/multiplayer/steamdatagramrelay). Only for Steam partners; the open source library of Valve has no access to the relays (same page) |
| Epic Online Services | said to be free with relay, also outside Steam | needs a plugin and a registration | only read in a forum (forum.godotengine.org/t/.../93807); Epic's own page could not be read from here: check before relying on it |
| a relay of our own | a rented machine | a code | ruled out: costs money |

Recommendation: address and same house now, UPnP as a small extra, Steam when the owner has an app there. For Steam a plugin that offers a MultiplayerPeer (GodotSteam and others; licence and C# support not checked yet) fits PeerTransport without changing the sessions. The owner has to decide on the Steam account; nothing here creates one.

## Try it
```
bash tools/port/setup.sh && . ~/.dmport/env.sh     # setup.sh is on port/next
(cd godot && dotnet build DEEPMAW.csproj && $GODOT --headless --path . --import)
$GODOT --path godot demo/online_game.tscn           # the real island
$GODOT --path godot demo/online.tscn                # stand-in world: H host, J join a match in this house; WASD, shift, left mouse button
$GODOT --path godot demo/online_game.tscn -- --join=192.168.1.20
(cd tools/port/net_test && dotnet run -c Release)   # rules, bad lines, rubbish, memory: about 15 s
node tools/port/net_proof.js $PWD/godot 60 30 3   # real programs: about 30 s
REAL=1 EXTRA="--r=3" node tools/port/net_proof.js $PWD/godot 60 30 3
FIGHT=1 REAL=1 EXTRA="--r=3" node tools/port/net_proof.js $PWD/godot 150 30 3   # they fight: about a minute
TOWN=1 REAL=1 EXTRA="--r=8" node tools/port/net_proof.js $PWD/godot 150 30 3    # they walk through houses
PARTY=1 node tools/port/net_proof.js $PWD/godot 150 30 3    # whole matches, every end: about 7 minutes; one of them: PARTY=last
```
