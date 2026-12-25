using System; using System.Linq; using Deepmaw.Core; using static Deepmaw.Tests.T;
namespace Deepmaw.Tests;

/// <summary>Continents are eaten in pieces (core/Scale/Bites.cs): what one sees of them can be bitten, and what is gone stays gone.</summary>
static class BitesChecks
{
    static World Make() { var w = new World(5); Scatter.Fill(w); w.Isles = new Isles(w, true); return w; }
    public static void Run()
    {
        var w = Make(); var lands = w.Isles.All.Where(o => o.Bites != null).ToArray(); var f = w.Food; int points = 0, bare = 0, far = 0; double area = 0; var r = new Rng(9);
        foreach (var o in lands) { area += o.Bites.Food.Count * (double)o.Bites.Wide * o.Bites.Wide; for (int i = 0; i < 400; i++) { float x = r.Range(-1.3f, 1.3f) * o.R0, z = r.Range(-1.3f, 1.3f) * o.R0; if (o.Inland(x, z) < 0) continue; points++; if (o.Bites.At(x, z) < 0) bare++; } foreach (int e in o.Bites.Food) if (MathF.Sqrt(f.X[e] * f.X[e] + f.Z[e] * f.Z[e]) > 1.05f * Isles.Reach3) far++; }
        double share = area / (Math.PI * Isles.Reach3 * Isles.Reach3); var kinds = lands.SelectMany(o => o.Bites.What).GroupBy(k => k).ToDictionary(g => g.Key, g => g.Count());
        Check("continents: every point of the land belongs to a piece, and none lies beyond the edge of the map", bare < 0.01f * points && far == 0 && share > 0.12, $"{bare} of {points} points without a piece, {far} pieces out of reach, {lands.Length} lands on {share:P0} of the map");
        Check("continents: fields, forests, mountains, ice and cities, enough of each", kinds.Count == Bites.Kinds && kinds.Values.All(n => n > 200), string.Join(", ", kinds.Select(k => $"{k.Key} {k.Value}")));
        Check("continents: whoever is 241 km high (R 105 km) can bite every one of them", lands.All(o => o.Bites.Size < Growth.EatMax * 105000), $"largest piece {lands.Max(o => o.Bites.Size) / 1000:F0} km");

        var big = lands.OrderByDescending(o => o.R0).First(); float whole = f.Mass[big.Food]; int mid = big.Bites.At(0, 0); var m = w.Add(new Monster(Species.Deepmaw, big.X - 6e5f, big.Z, 105000) { IsPlayer = true }); int most = 0; bool dry = w.Island.HeightAt(big.X, big.Z) > 0;
        for (int i = 0; i < 600; i++) { m.In = default; m.In.MoveX = 1; m.In.Run = true; w.Step(); most = Math.Max(most, w.Events.Count(e => e.Kind == EventKind.Eat)); w.Events.Clear(); }
        int gone = big.Bites.Food.Count - big.Bites.Left, wet = 0, stands = 0; for (int k = 0; k < big.Bites.Food.Count; k++) { float x = big.X + big.Bites.X[k], z = big.Z + big.Bites.Z[k]; float h = w.Island.HeightAt(x, z); if (!big.Bites.There(k)) { if (h < 0) wet++; } else if (h > 0) stands++; }
        Check("continents: on its way across it bites a lane through the land; the sea lies there, the rest stands", dry && gone >= 12 && wet == gone && stands > 0.99f * big.Bites.Left /* a few seeds lie on the waterline */ && m.R > 105000 && w.Isles.There(big.Food), $"{gone} pieces gone in 10 s, {wet} of them sea, {stands} of {big.Bites.Left} others dry, at most {most} meals in a step, R {m.R:F0}");
        Check("continents: what was bitten off is missing in the whole", MathF.Abs(f.Mass[big.Food] / whole - big.Bites.Left / (float)big.Bites.Food.Count) < 0.001f, $"{f.Mass[big.Food] / whole:P1} of its mass left");
        Check("continents: a forest or a city goes down with its ground", big.Patches.All(k => { var p = w.Isles.Patches[k]; return !(f.Alive[p.Food] && big.Bites.Gone(p.X - big.X, p.Z - big.Z)); }), "");

        var v = Make(); for (int i = 0; i < f.Count && i < v.Food.Count; i++) if (!f.Alive[i] && Bites.Is(f.Kind[i])) v.Food.Remove(i); v.Step(); int other = 0; for (int i = 0; i < 4000; i++) { float x = big.X + r.Range(-1.3f, 1.3f) * big.R0, z = big.Z + r.Range(-1.3f, 1.3f) * big.R0; if (v.Island.HeightAt(x, z) != w.Island.HeightAt(x, z)) other++; }
        Check("continents: a guest who is told only which things are gone has the same land", other == 0, $"{other} of 4000 places differ");
        {   /* outgrown: the rules forget the Earth, the picture may not */
            var q = Make(); var o = q.Isles.All.Where(b => b.Bites != null).OrderByDescending(b => b.R0).First(); for (int i = 0; i < 40; i++) q.Food.Remove(o.Bites.Food[i]); q.Step(); q.Add(new Monster(Species.Deepmaw, 300, 0, 4e6f) { IsPlayer = true }); q.Step(); q.Step(); var all = q.Isles.All.Where(b => b.Bites != null).ToArray(); int there = all.Count(b => q.Isles.There(b.Food)), pits = Enumerable.Range(0, o.Bites.Food.Count).Count(i => !o.Bites.There(i));
            var c = q.Isles.Patches.First(k => k.City && all.Any(b => b.Patches.Contains(q.Isles.Patches.IndexOf(k)))); var on = all.First(b => b.Patches.Contains(q.Isles.Patches.IndexOf(c))); Check("continents: from outside the Earth a city still stands on its land", q.Island.HeightAt(c.X, c.Z) < -1e9f && MathF.Abs(Isles.Ground(on, c.X - on.X, c.Z - on.Z) - c.Y) < 1, $"{Isles.Ground(on, c.X - on.X, c.Z - on.Z):F0} m, the city {c.Y:F0} m");
            Check("continents: whoever starts larger than the Earth, or has just outgrown it, sees its lands and what was bitten off", q.Isles.Skies.Out && there == all.Length && pits == 40 && !q.Food.Alive[o.Food], $"{there} of {all.Length} lands, {pits} of 40 bites");
        }
        foreach (int e in big.Bites.Food) f.Remove(e); w.Step(); Check("continents: with its last piece the land is no more", !w.Isles.There(big.Food) && w.Island.HeightAt(big.X, big.Z) < 0, "");
    }
}
