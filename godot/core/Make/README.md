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
- `Wide/Wish.cs`: adjectives work on the finished parts of any recipe; a recipe need not know of them. Tyres, lamps and windows keep their stuff.
- `Wide/Forms.cs`: more shapes: Blob (soft bodies), Loft (rings), Slab (outlines), Many (one small shape many times), Stretched.
- For a game: `Words.Read(text, out recipe, out understood)`, `Words.Near(typed, 8)` (offers while typing), `Words.Understand(text).Make(seed)`. A Thing tells `Weight, Burns, Floats, Food, Conducts`, and 0 to 1 `Hard, Slip, Stick, Bright, Loud, Spring, Current`, `Alight` (burns from the start), `Price`. All of it follows from parts and stuffs, never from the name: a chair made of ice is slippery.
- `Act.cs`: what a thing does because of its stuff: how hard it lands, what comes off or goes to shards, lift in water, fire. No engine.
- To see: `demo/make_room.tscn` (type a word; left click a blow, right click a flame), `demo/make_sheet.tscn --words="cow,red car" --shot=x.png` (a sheet without names).
- Test helpers: `MakeTest say "pink elephant"`, `MakeTest each [recipe]` (milliseconds, triangles, weight, size).

## Living things (Life/)

Twelve animals: horse, cow, dog, cat, elephant, giraffe, crocodile, snake, spider, eagle, penguin, whale. `Animals.Fill()` enters them among the recipes, so `Recipes.Make("horse", 7)` gives a Thing that stands still. To let it move:

```csharp
var beast = Animals.Make("horse", seed, size: 1);      // Thing, roles, legs, rows of bones
var mesh = beast.Thing.Draw(0); var bind = beast.Bind(mesh);   // once: a second bone and its share for every point
var mover = new Mover(beast) { X = 3, Z = 4 };
mover.Step(1 / 60f, speed, steer, (x, z) => height);   // each step; makes no garbage. mover.Now: one pose for every part, from rest to the world
Beast.Bend(mesh, bind, mover.Now, points, normals);    // or the same two-bone sum in a vertex program
```

- **Drawing an animal** (Animals.cs): the outline seen from the side in metres, slice by slice (z and y of the upper edge, of the lower edge, half the width), and where one bone ends. A leg is the same from hip to sole, with four joints. Wings and fins are slices too. The parts share the slices at a joint and are bent together, so nothing gapes.
- **Skin** (Coat.cs): colours, pattern, size of the pattern, share of the second colour. `Coat.At` gives the colour of any place at rest; the mesh carries it in its points.
- **Gait** (Gait.cs): only from leg length, speed and gravity: length of stride, share of time a foot is down, order of the feet (walk, trot, gallop), beats of a wing, strokes of a tail. An animal made ten times as large steps about three times as slowly by itself. `Gait.Cruise` and `Gait.Hurry` are its own two paces.
- **Footing** (Mover): a foot stays where it came down; hips stoop, in front and behind apart, until each foot that stands is in reach; soles follow the slope. A snake follows the way its head took.
- **Roles** (`Beast.Roles`, one for each part): Carries, StandsOn, Steps, Sees, Bites, CutsAir, CutsWater, Hears, Grips, Swings, Covers, Head, Neck, Stabs.
- **Pictures without the game**: `dotnet run -c Release --project godot/test/make -- film out.png horse,cow walk 6` (stand, walk, hurry, rough; `turn=` degrees, `far=` metres, `seed=`, `level=`).
