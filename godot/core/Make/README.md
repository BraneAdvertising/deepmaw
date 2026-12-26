# Make: things from recipes

A recipe is a function that puts parts on a bench. A part is a shape of one material in its place, held by another part. From the parts follow the picture at three levels, what a body meets, the weight, whether it burns, floats or conducts, and where it breaks.

```csharp
Recipes.Add("stool", b => {
    var seat = b.Turn("seat", "wood", new V(0, 0.45f, 0), new[] { (0.17f, 0f), (0.18f, 0.03f) });
    for (int k = 0; k < 3; k++) { float a = k * 2.094f; b.Bar("leg", "steel", new V(0.12f * MathF.Cos(a), 0.45f, 0.12f * MathF.Sin(a)), new V(0.2f * MathF.Cos(a), 0, 0.2f * MathF.Sin(a)), 0.012f); }
});
var stool = Recipes.Make("stool", seed: 7, age: 0.5f);   // Weight, Floats, Solid(), Break(...), Draw(level)
```

- Shapes (`Makers.cs`): Box (bevel, taper), Turned (a profile), Pipe (along a path), Shell (a skin over a grid), Leaves. A new shape needs `Draw` and `Bounds`, nothing else.
- Materials (`Stuff.cs`) by name. Every point of a mesh knows its material, a mark (what is written there) and its part.
- Knows nothing of any game or engine. Only `MathF` (sine and the like, the same on every PC; godot/core/MathF.cs) comes from outside. No `System.MathF`, no `System.Numerics`: two PCs must come to the same thing.
- Namespace `Making` (the folder is Make). Put a recipe inside another with `Bench.Set`. `Thing.Pieces()` gives the parts that stay together when it breaks. A bridge to an engine is small: godot/game/Make/Shown.cs with one shader for all materials.
- Tests without a game: `dotnet run -c Release --project godot/test/make`.

## From a word to a thing

```csharp
Words.Fill();                                        // while loading, some 60 ms
var f = Words.Understand("a tiny old red wooden boat");   // Recipe, Wish (size, stretch, stuff, colour, glow, rust), Age, Style, Count, Sure, Note
var boat = f.Make(seed: 7);
```

- `Words.cs`: names and other names (`Wide/Names.txt`, by hand), plurals, compounds, adjectives, numbers; nouns without a recipe go to their nearest kin (`Wide/Kin.txt`, drawn from WordNet by tools/make/kin.py); slips of the finger. It never fails, and `Note` says what was guessed. No weapons: they give a flower.
- `Wide/`: makers by family (seats, cases, turned vessels, cars, hulls, houses, beasts, birds, fish ...) and the recipes that use them. A new name for a thing is a word in Names.txt ("puppy > small dog"); a new thing of a known family is mostly one line of numbers.
- `Wide/Tidy.cs` comes first: how people begin ("can i have a"), slips in little words and nouns, "but its friendly", "fire breathing". `Wide/Likes.txt`: a noun that is another thing with something to it, said as a player would ("apple tree: tree* full of apples"): the cheapest way to a new noun. `Wide/Real.txt`: words of the language, which are never taken for a slip of another (WordNet, from its counted texts).
- `Deed` (Verbs.txt, Told.cs): Verb, About, Object, When, Moves; and Word (the word of the table: "tickle" for a hold), Of (the object as it was said: "tiny golden eggs"), Whom (done to that kind while Object is what comes out: "turns a frog into a cake"), At and Prep (where: "off" a "table"; At may also be a word of scenery that is no recipe: street, water, roof of the world as it is). `Wish.Nots`: what it was told not to do.
- `Wide/Wish.cs`: adjectives work on the finished parts of any recipe; a recipe need not know of them. Tyres, lamps and windows keep their stuff.
- `Wide/Forms.cs`: more shapes: Blob (soft bodies), Loft (rings), Slab (outlines), Many (one small shape many times), Stretched.
- `Wide/Adjectives.txt`: the adjectives that are kept, few and strong, the words that lead to them (~ : something else, the player is told), and those that cannot be done yet. One stays only if it changes what a thing does or is seen at the size of a thumb.
- `Wide/Meanings.txt`: what words mean, on eleven dials from -1 to 1 (danger, courage, speed, strength, weight, size, mood, age, shine, magic, noise). A new word is one line and works on every thing. `Wide/Meaning.cs`: how each kind (living, vehicle, food, building, thing) answers a dial; a new thing gets all words by its kind. Words of degree (super, very, slightly, not ...) act on the next adjective. A game reads `Danger, Courage, Speed, Strength` (-1 to 1), `Poison, Loud, Sharp, Mood`. `Kindled`: whoever draws it calls `Fx.Set(node, State.Burning, ...)`.
- `Wide/Change.cs`: what adds something (flying, wheeled, legged, hatted, spiky, a face, burning, frozen, wet, electric, sticky, slippery) or changes the form (melted, inflated, broken, old, striped, spotted), and relations ("a cat on a piano", "a bathtub full of frogs", "a robot with a balloon"). They measure the finished thing (rays against its mesh) and know no recipe. A game reads `Slip, Stick, Current, Spring, Sharp, Alight, Flies, Mood` of the Thing.
- For a game: `Words.Read(text, out recipe, out understood)`, `Words.Near(typed, 8)` (offers while typing), `Words.Understand(text).Make(seed)`. A Thing tells `Weight, Burns, Floats, Food, Conducts`, and 0 to 1 `Hard, Slip, Stick, Bright, Loud, Spring, Current`, `Alight` (burns from the start), `Price`. All of it follows from parts and stuffs, never from the name: a chair made of ice is slippery.
- `Act.cs`: what a thing does because of its stuff: how hard it lands, what comes off or goes to shards, lift in water, fire. No engine.
- To see: `demo/make_room.tscn` (type a word; left click a blow, right click a flame), `demo/make_sheet.tscn --words="cow,red car" --shot=x.png` (a sheet without names).
- Test helpers: `MakeTest say "pink elephant"`, `MakeTest each [recipe]` (milliseconds, triangles, weight, size).

## Cards (Cards.cs, Cards/<topic>.txt)

A word is a card of a few lines, not a function. A name at the start of a line opens a card, lines further in say `key: value`, a value runs on over lines that begin with a number or `|`, `#` is a remark. Every topic can use the loader:

```csharp
Cards.Builder("four-legged", (card, bench) => ...);   // code: few of these
Cards.LoadOwn("animals");                              // Cards/animals.txt; each card with a known builder is now a recipe
card.Text("made of"); card.Number("legs.long", 1); card.Fields("ear").Numbers("line");
```

`like: cat` hands everything down that the card does not say itself. `mane: none` takes a line away, `tall: *1.2` multiplies, `ear/r: 0.03 0.01` changes one field of a line. `Cards.Faults` lists what was wrong, with file and line. Common keys: is a, built by, like, made of, size, marks, words (other names, `puppy > small dog`).

## Living things (Life/, Cards/animals.txt)

`Animals.Fill()` enters them among the recipes; `Recipes.Make("horse", 7)` gives a Thing that stands still, `thing.Alive` its bones. To let it move:

```csharp
var beast = Animals.Make("horse", seed, size: 1, wish: null);
var mesh = beast.Thing.Draw(0); var bind = beast.Bind(mesh);   // once: a second bone and its share for every point
var mover = new Mover(beast) { X = 3, Z = 4 };
mover.Step(1 / 60f, speed, steer, (x, z) => height);   // each step; makes no garbage. mover.Now: one pose for every part, from rest to the world
Beast.Bend(mesh, bind, mover.Now, points, normals);    // or the same two-bone sum in a vertex program
```

- **A new animal** is nearly always a card: like which one, how tall at the shoulder, some proportions (trunk.long, neck.tilt, head.snout, legs.thick, tail.tilt ...; all of them stand at the top of the file), a coat, and its marks. If it has another outline: slices seen from the side in metres (z and y of the upper edge, of the lower edge, half the width) and where one bone ends. The verbs of a line (chain, fix, spike, ball, legs, stalk, eyes, teeth, ruff, arms ...) are in Outline.cs.
- **What it does standing**: `mover.Does = Doing.Look, Doing.Eat or Doing.Lie`; it gets up by itself before it walks. `mover.Flee(x, z)` steers away from a place, `mover.Aloft` lets a winged one fly.
- **Wishes**: colour, stuff, size and stretch, glow, stripes, spots, wings, wheels, anger work on every one of them (Coat.Dress, Outline.Wings, Body.Board).
- **Skin** (Coat.cs): colours, pattern, size of the pattern, share of the second colour. `Coat.At` gives the colour of any place at rest; the mesh carries it in its points.
- **Gait** (Gait.cs): only from leg length, speed and gravity: length of stride, share of time a foot is down, order of the feet (walk, trot, gallop), beats of a wing, strokes of a tail. An animal made ten times as large steps about three times as slowly by itself. `Gait.Cruise` and `Gait.Hurry` are its own two paces.
- **Footing** (Mover): a foot stays where it came down; hips stoop, in front and behind apart, until each foot that stands is in reach; soles follow the slope. A snake follows the way its head took.
- **Roles** (`Beast.Roles`, one for each part): Carries, StandsOn, Steps, Sees, Bites, CutsAir, CutsWater, Hears, Grips, Swings, Covers, Head, Neck, Stabs.
- **Pictures without the game**: `dotnet run -c Release --project godot/test/make -- film out.png horse,cow walk 6` (stand, walk, hurry, rough; `turn=` degrees, `far=` metres, `seed=`, `level=`).

## Matter and shape (city lane)

- **Jobs** (`Jobs.cs`): what a part is for. `Job`, flags: Carries, Stands, Seat, Closes, Held, Rolls, Flies, Sees, Covers, Holds, Lights, Cuts, Shows, Adorns. Found from joint, place, stuff and the words of the part's name when the thing is finished; `Bench.Does(part, Job.X)` where the guess is wrong.
- **Sockets**: `thing.Socket(Side.Top | Front | Back | Left | Right | Under | Inside | Grip)`: place, direction outward, up, room in metres, the part that carries it. `Is` false: there is no such place. Front is +Z.
- **Seams** (`Built.cs`): where two parts meet and what one sees there (weld, screws, dowels, stitches, mortar, seal, or only the dark of the corner), from the two stuffs.
- **Carved** (`Carved.cs`): bodies put together, melted into one another, cut out of each other; sharp edges stay sharp. `Blob` (Wide/Forms.cs) for what has no edges at all.
- **Lighter**: takes triangles away where nobody misses them. `Thing.Draw` does it by itself above 6000 / 1600 / 800 triangles.
- **Pack** (`Pack.cs`): a whole thing as one row of numbers. In the engine: `Depot` holds the rows, `Medley` draws any number of different things in one call (one more for glass, one for each ring of the shadow map), `Order` makes a thing on a worker while it builds itself in the picture, `Medley.Warm` once while loading. One program: `shaders/make/all.gdshaderinc`.

```csharp
var o = new Order(() => Recipes.Make("kiosk", 7), 0.2f);          // when the word is known
if (o.Poll(now)) medley.Put(0, o.Goods, a, 1, true, o.Since(now)); // every picture, between Begin and End
```

**Things as cards** (`Cards/things.txt`, builder `Wide/Assembled.cs`): a new thing of plain shapes needs no code. Write a card (the grammar is at the head of the file), build, run `MakeTest each "<name>"` and `MakeTest workshop "<name>" 3`, look at it on the sheet.

## One call for everything a phrase asks for (Wide/Party.cs, Wide/Plain.cs)

```csharp
var party = Party.Of("two dogs chasing a cat", seed);                                       // beside the picture: some ms for each thing
foreach (var m in party.Members) Put(m.Thing, spot + Turned(m.At), turn + m.Turn);           // three things, side by side, metres from the spot
foreach (var e in party.Errands) Start(e.Who, e.Deed, e.Whom, e.Brings);                     // Members[Who] does Deed to Members[Whom] (-1: see Deed.About); Brings.Make(seed) is what comes out, flies or is brought
```

`party.Note`: at most a few words on what was not understood, or empty. `party.Plain`: all that was understood ("a dog; it sings when you come near"). `Phrase.Make` alone makes only the first thing.

## From a sentence to clauses (Wide/Tidy.cs, Grammar.cs, Cue.cs, Feature.cs, Told.cs)
In this order: **Tidy** puts slips right and turns whole ways of speaking into one form (`Ways`: "until they laugh", "X but he is a Y", "smoke coming out of", "small enough to", "driven by"; Likes.txt: a fairy is a tiny glowing person with wings). **Grammar** cuts the sentence with a small lexicon of parts of speech (Real.txt: n, v, a, r; made by tools/make/speech.py) into the thing, its clauses with whom each speaks of, and what stands beside it. **Cue** reads a condition as who and what. **Feature** reads parts: "a pink mane", "two heads". **Told** makes the deeds. What none of them can use is said in Note.
- Deed also has Word, Of, Whom, At, Prep, Until, Times, Like, Part, Cue. Cue is a recipe with When.Meets; "~verb" is what the maker or the thing itself does; "=clause" is something the world cannot sense. The world acts on When, and on Cue with Meets; Whom, At, Until, Times, Like and Part are only said in Plain so far.
- A sentence is put right at most twice (Words.Understand, turns): a note that came back each time once made it call itself without end.
- How well it does on wishes nobody has seen: docs/expect/README.md.

## How much one may ask for (Wide/Limits.cs, Wide/Sizes.txt)
**Limits** is the only place that reads numbers (digits, words, dozen, million, "a ton of", endless, "and fifty more", "500 metres tall", "ten times bigger", "for forty people", "as big as the moon") and the only table of what is allowed. Every lane takes its numbers from there.
- A phrase may cost `Limits.Phrase` (12). A thing costs 1 up to 1.2 m and 8000 triangles, more in proportion: twelve penguins, three elephants, two buses. What is in it, on it, with it and beside it shares the same 12. `Limits.Most(recipe, size, left)` says how many, `Limits.Cost(thing)` what one costs.
- Parts: heads up to 5, arms up to 8, what lives keeps its own legs and wings. Seats: `Limits.MostSeats(recipe)`: its own places if it has three or more, else 4 on something narrow, 8 on something wide; `Wish.Seats` goes to `Thing.Seats`. Size: 12 times its own, at most 120 m.
- Nothing is refused. The line ("Two buses. 50 would not fit.") is in `Phrase.Note` and alone in `Phrase.Limit`, so it can be shown while one types.
- `Purse` counts what stands in the world: 40 for one player, 120 for the match. `Add` names the things that have to go, the one nobody used for longest first; `Use` when somebody holds, rides or hits it; `Remove` when it is gone. Nobody calls it yet: that is for whoever puts the things into the world.
- Sizes.txt is written by `MakeTest sizes godot/core/Make/Wide/Sizes.txt`. A new recipe, or one that changed by more than a quarter, needs it run again; the check "Sizes.txt fits the things" says so.

## What things do by themselves, and for whoever holds them (core/Things/Nature.cs; docs/USES.md)

```csharp
var bodies = new Bodies(ground); var doings = new Doings(bodies, ground, scene);   // scene: water, and where maker, foe and food are
var ladder = bodies.Put(Words.Understand("winged ladder").Make(7), foot, turn);    // each step: doings.Step(dt); bodies.Step(dt);
if (doings.Reach(hands, 1.2f, out var on, out var place, g => g == Grasp.Hang)) doings.Take(who, 70, on, place);
var r = doings.Find(who);  // r.At, r.Speed: where they are carried; r.Ahead, r.Turn, r.Up: what they ask; heard only if r.Steers
V speed = doings.Let(who);
```

- `Nature.Of(thing)`: Manner (Lies, Does, Wills, Waits), what it Can, its Rein (who is in charge), Lift in kilograms, Pace, and the places where one can hang, stand, sit, go in, or take it into the hands.
- Words set `Thing.Rein` and `Thing.Does`; everything else follows from the parts.
- `Ongoing` (doings.Of(body)): Beat of the wings, Strains, After (whom it goes for): for picture and sound.

## Places for more than one, and who is at the helm (core/Things/Places.cs)

A made thing says itself how many it carries. `doings.Of(body).Nature.Places[i]`: `How` (Sit, Enter, Stand, Hang, Take), `At` (in the numbers of the thing), `Post` (Helm or Along). The helm, if there is one, is number 0 (`Nature.Helm`, else -1). The list is the same on every computer that made the thing from the same words and seed.

```csharp
int i = doings.Free(body, from);            // the helm if it is free and the thing obeys, else the nearest free place; -1: full
var r = doings.Board(who, 70, body, i);      // who >= 0: a person. null: somebody is there. Board(thing, body, i): a made thing takes the place (its name: Doings.Name(thing) = -1 - Id)
doings.Move(who, place); doings.HandOver(from, to); V speed = doings.Let(who);          // change the place; the helm to another; leave
doings.At(body, i); doings.Helm(body); doings.Riding(who); doings.Holding(who); doings.Aboard(body);   // a person can ride and hold a thing at once
```

- **State to send:** for each `doings.Riders`: Who, On.Id, Place, and Ahead, Turn, Up of the one with `Steers`. Everything else follows. Where a rider is: `r.At`, how fast: `r.Speed`.
- `Thing.Seats` ("for three", "with one seat") and `Thing.Driverless` are set by `Plan.Of(words, seed, beast)` (core/Modes/Maker/Plan.cs), which every computer has to use for a request; `beast` is the monster's R and only counts for things put over it.
- Nobody at the helm: a car rolls out, a carpet glides down, what lives or is wild goes its own way with everybody on it. Load slows (`Burden`) and keeps wings from lifting.
