using System; using System.Collections.Generic; using System.Linq;
using Making;

/// <summary>Things with weight (core/Things) without a game: they fall, come to rest, stack, roll, come apart.</summary>
static class ThingChecks
{
    sealed class Flat : IGround { public float Slope; public float Floor(float x, float y, float z) => Slope * z; public void Walls(ref float x, ref float z, float r, float lo, float hi) { if (x > 20 - r) x = 20 - r; } }
    public static void Run(Action<string, bool, string> check)
    {
        Street.Fill(); var names = Recipes.Names.ToArray(); int awake = 0, sunk = 0, upright = 0; float slowest = 0; string bad = ""; var clock = System.Diagnostics.Stopwatch.StartNew(); long steps = 0;
        foreach (var n in names) foreach (float drop in new[] { 0.02f, 6 })
        {
            var w = new Bodies(new Flat()); var b = w.Put(Recipes.Make(n, 3), new V(0, drop, 0), 0.4f); int t = 0; while (!b.Rests && t < 60 * 20) { w.Step(1 / 60f); t++; steps++; } if (!b.Rests) { awake++; bad += $" {n}@{drop}"; } slowest = MathF.Max(slowest, t / 60f); if (MathF.Abs(b.Foot) > 0.06f) { sunk++; bad += $" {n}:{b.Foot:F2}"; } if (drop < 1 && b.Turn.Up.Y > 0.97f) upright++; else if (drop < 1) bad += $" tips:{n}";
        }
        check("every thing comes to rest on the ground", awake == 0 && sunk == 0, $"{names.Length} things from 2 cm and 6 m: {awake} never rest, {sunk} not on the ground, slowest {slowest:F1} s, {clock.Elapsed.TotalMilliseconds * 1000 / steps:F0} us a step;{bad}"); check("what stands in a street stands when it is put down", upright >= names.Length - 1, $"{upright} of {names.Length}");
        { var w = new Bodies(new Flat()); var l = new List<Body>(); for (int i = 0; i < 5; i++) { var t0 = Recipes.Make("vending machine", 5); var b = w.Put(t0, new V(0, (t0.Size.Y + 0.1f) * i + 0.05f, 0), 0); l.Add(b); for (int t = 0; t < 90; t++) w.Step(1 / 60f); } for (int t = 0; t < 600; t++) w.Step(1 / 60f); check("five of the same stand on each other", l.All(b => b.Rests) && l[4].Foot > 3.9f * 2 * l[0].Half.Y, $"top one's foot at {l[4].Foot:F2} m of {8 * l[0].Half.Y:F2}, {l.Count(b => b.Rests)} rest"); }
        { var w = new Bodies(new Flat { Slope = -0.07f }); var a = w.Put(Recipes.Make("trolley", 5), new V(-3, 0, 0), 0); var c = w.Put(Recipes.Make("bollard", 5), new V(3, 0, 0), 0); for (int t = 0; t < 240; t++) w.Step(1 / 60f); check("on wheels it rolls down a street, without it stays", a.At.Z > 3 && MathF.Abs(c.At.Z) < 0.4f, $"{a.At.Z:F1} m ({a.Thing.Use}, v {a.Speed.Z:F2}, up {a.Turn.Up.Y:F2}, size {a.Half.X:F2} {a.Half.Z:F2}, awake {!a.Rests}) and {c.At.Z:F2} m in 4 s"); }
        { var w = new Bodies(new Flat()); var b = w.Put(Recipes.Make("bench", 5), new V(0, 0, 0), 0); w.Step(1 / 60f); float all = b.Weight; int n = w.Strike(b, b.Centre, 5e5f); w.Step(1 / 60f); float left = w.All.Sum(q => q.Weight); for (int t = 0; t < 600; t++) w.Step(1 / 60f); check("a great blow takes it apart and the pieces come to rest", n > 1 && left > 0.6f * all && w.All.All(q => q.Rests || q.Speed.Length < 0.6f), $"{n} pieces, {left:F0} of {all:F0} kg, {w.All.Count(q => q.Rests)} of {w.All.Count} rest, fastest {w.All.Max(q => q.Speed.Length):F2}, {string.Join(" ", w.All.Where(q => !q.Rests).Select(q => $"{q.Thing.Parts[0].Name} {q.Half.X:F2}x{q.Half.Y:F2}x{q.Half.Z:F2} y{q.At.Y:F2} s{q.Spin.Length:F1}"))}"); }
        { string Go() { var w = new Bodies(new Flat()); for (int i = 0; i < 12; i++) { w.Put(Recipes.Make(names[i * 2], (uint)i), new V(0.4f * (i % 3), 3 + 2 * i, 0.3f * (i % 2)), i); } ulong h = 0; for (int t = 0; t < 600; t++) { w.Step(1 / 60f); foreach (var b in w.All) h = (h ^ (ulong)BitConverter.SingleToInt32Bits(b.At.X + b.At.Y * 3 + b.Turn.Up.X)) * 1099511628211; } return $"{h:x}, {w.All.Count(b => b.Rests)} of {w.All.Count} rest"; } var a = Go(); check("a heap falls the same way twice", a == Go(), a); }
    }
}
