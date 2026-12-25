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
