using System; using System.Linq; using Making; using static Deepmaw.Tests.T;
namespace Deepmaw.Tests;

/// <summary>The plant maker (core/Make/Plant.cs) by itself: the same numbers give the same plant, nothing is torn, three levels keep to their triangles and to the same outline.</summary>
static class MakePlantChecks
{
    static float High(Plant p) => p.Points.Max(v => v.Y); static float Wide(Plant p) => p.Points.Max(v => MathF.Sqrt(v.X * v.X + v.Z * v.Z));
    public static void Run()
    {
        (string, Func<int, Plant>, float tall, int[] most)[] all = { ("fir", Plant.Fir, 10.4f, new[] { 1300, 202, 60, 26 }), ("oak", d => Plant.Tree(Plant.OakTree, d), 7.3f, new[] { 1300, 560, 180, 26 }), ("oval", d => Plant.Tree(Plant.OvalTree, d), 7.3f, new[] { 1300, 560, 180, 26 }), ("vase", d => Plant.Tree(Plant.VaseTree, d), 7.3f, new[] { 1300, 560, 180, 26 }), ("birch", d => Plant.Tree(Plant.BirchTree, d), 4.3f, new[] { 950, 400, 106, 20 }), ("bush", Plant.Bush, 1.3f, new[] { 600, 210, 76, 14 }) };
        string told = ""; bool same = true, sound = true, few = true, tall = true; foreach (var (name, make, high, most) in all) for (int d = -1; d < 3; d++)
            {
                var a = make(d); var b = make(d); same &= a.Points.SequenceEqual(b.Points) && a.Extra.SequenceEqual(b.Extra); sound &= a.Points.Count % 3 == 0 && a.Points.Count == a.Normals.Count && a.Points.Count == a.Extra.Count && a.Points.Count == a.Step.Count && a.Points.All(v => float.IsFinite(v.X + v.Y + v.Z)) && a.Normals.All(v => MathF.Abs(v.Length - 1) < 0.01f);
                few &= a.Triangles <= most[d + 1]; tall &= MathF.Abs(High(a) / high - 1) < (d == 2 ? 0.3f : 0.13f); told += $"{name}{d} {a.Triangles} {High(a):F1} m; ";
            }
        Check("plants from numbers: the same twice, whole, no more triangles than agreed, as tall as the game reckons", same && sound && few && tall, told);
        bool steps = true; string how = ""; foreach (var (name, make, _, _) in all) { for (int d = -1; d < 2; d++) { var a = make(d); var b = make(d + 1); float Leaf(Plant p, bool there) { float sum = 0; for (int i = 0; i < p.Points.Count; i++) if (p.Extra[i].X >= 1 && p.Extra[i].X < 2.97f) { float g = there ? p.Step[i].Grow : 1; sum += p.Extra[i].Y * p.Extra[i].Y * g * g; } return sum; } float x = Leaf(a, true) / Leaf(b, false); steps &= MathF.Abs(x - 1) < 0.08f; how += $"{name}{d} {x:F2}; "; } }
        Check("where the rougher mesh takes over, the finer one has as much leaf left as it", steps, how);
        var kin = Enumerable.Range(1, 40).Select(i => Plant.Tree(Plant.OakTree with { Seed = (uint)i }, 0)).ToArray(); float lo = kin.Min(High), hi = kin.Max(High), w0 = kin.Min(Wide), w1 = kin.Max(Wide); int ids = kin.Min(p => p.Extra.Where(e => e.X >= 1).Select(e => e.X).Distinct().Count());
        Check("another seed is another oak, none a dwarf or a giant, every one with leaves on all its limbs", kin.Select(p => p.Points[^1]).Distinct().Count() == 40 && lo > 5.5f && hi < 9.5f && w0 > 2 && w1 < 5 && ids >= 6, $"40 oaks {lo:F1} to {hi:F1} m tall, {w0:F1} to {w1:F1} m to the outermost leaf, at least {ids} clumps");
        var young = Plant.Tree(Plant.OakTree with { Age = 0.3f }, 0); var clock = System.Diagnostics.Stopwatch.StartNew(); for (int i = 0; i < 50; i++) Plant.Tree(Plant.OakTree with { Seed = (uint)i }, 0); double ms = clock.Elapsed.TotalMilliseconds / 50;
        Check("a young tree has fewer limbs, and a tree is made quickly", young.Triangles < kin[4].Triangles && ms < 50, $"{young.Triangles} against {kin[4].Triangles} triangles; {ms:F1} ms a tree");
        Plant.AddRecipes(); var oak = Recipes.Make("oak", 5, 1); var again = Recipes.Make("oak", 5, 1); var birch = Recipes.Make("birch", 3, 1); int Pieces(float force) => oak.Break(new V(0, 0.4f, 0), force).Count;
        Check("a tree as a thing from a recipe: it weighs, burns and floats, holds a push and breaks under a blow", oak.Weight == again.Weight && oak.Weight is > 200 and < 3000 && birch.Weight < 0.4f * oak.Weight && oak.Burns && oak.Floats && Pieces(50) == 1 && Pieces(1e7f) > 5 && oak.Draw(2).Triangles < oak.Draw(0).Triangles, $"oak {oak.Weight:F0} kg in {oak.Parts.Count} parts, birch {birch.Weight:F0} kg; 50 N {Pieces(50)} piece, 10 MN {Pieces(1e7f)} pieces");
    }
}
