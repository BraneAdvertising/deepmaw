using System; using System.Collections.Generic; using System.Globalization; using System.Linq; using Deepmaw.Core; using Deepmaw.Core.Play; using static Deepmaw.Tests.T;
namespace Deepmaw.Tests;

/// <summary>The distances on the signs (core/Play/Telling.cs): along every way to a goal they fall evenly, in both sets of units, to nothing.</summary>
static class TellingChecks
{
    static readonly (string word, double m)[] units = { ("billion light years", 9.4607e24), ("million light years", 9.4607e21), ("light years", 9.4607e15), ("AU", 1.495978707e11), ("million km", 1e9), ("million mi", 1609.344e6), ("km", 1000), ("mi", 1609.344), ("cm", 0.01), ("ft", 0.3048), ("in", 0.0254), ("m", 1) };
    static double Read(string s) { if (s == "") return 0; foreach (var (word, m) in units) if (s.EndsWith(" " + word)) return double.Parse(s[..^(word.Length + 1)], NumberStyles.Any, CultureInfo.InvariantCulture) * m; throw new Exception("cannot read " + s); }
    /// <summary>Half of the last place that is written, and a little for the float.</summary>
    static double Digit(string s) { foreach (var (word, m) in units) if (s.EndsWith(" " + word)) return (s.IndexOf('.') is >= 0 and var p ? s.IndexOf(' ') - p == 3 ? 0.0051 : 0.051 : 0.51) * m; return 0; }
    public static void Run()
    {
        var bad = new List<string>(); int ways = 0, looks = 0; double worst = 0; var shown = new List<string>();
        void Way(World w, string what, float x, float y, float z, float r, float gx, float gy, float gz, float size)
        {
            ways++; double first = Telling.Away(w, x, z, r, gx, gz, gy - y, size), dx = gx - (double)x, dy = w.Isles.Skies.Out ? gy - (double)y : 0, dz = gz - (double)z, all = Math.Sqrt(dx * dx + dy * dy + dz * dz), way = all - r - size; if (way <= 0) return; double[] was = { double.MaxValue, double.MaxValue };
            for (int i = 0; i <= 200; i++)
            {
                double go = way * i / 200 / all; float hx = (float)(x + dx * go), hy = (float)(y + dy * go), hz = (float)(z + dz * go); double told = Telling.Away(w, hx, hz, r, gx, gz, gy - hy, size), off = Math.Abs(told - first * (1 - i / 200.0)) / first; worst = Math.Max(worst, off); looks++;
                if (off > 0.004) { bad.Add($"{what}: step {i} {told:E2} of {first:E2}"); return; }
                for (int k = 0; k < 2; k++) { double said = Read(Telling.Distance(told, k == 1)); if (said > was[k] + Digit(Telling.Distance(told, k == 1)) /* 0.3 AU, then 45 million km: both are rounded */ || Math.Abs(said - told) > Digit(Telling.Distance(told, k == 1))) { bad.Add($"{what}: said {Telling.Distance(told, k == 1)} for {told:E3}, before {was[k]:E3}"); return; } was[k] = said; }
            }
            if (shown.Count < 40) shown.Add($"{what} {Telling.Distance(first, false)} = {Telling.Distance(first, true)}");
        }
        World Make(float r) { var w = new World(5); Scatter.Fill(w); w.Isles = new Isles(w, true); w.Add(new Monster(Species.Deepmaw, 300, 0, r) { IsPlayer = true }); w.Step(); w.Step(); return w; }
        var ground = Make(1); foreach (float r in new[] { 0.4f, 1.1f, 8, 30, 100, 700, 2500, 2e4f, 1.05e5f, 1.05e6f }) foreach (float away in new[] { 6f, 60 }) Way(ground, $"R {r:G4}, {away} R off", 300, 0, 0, r, 300 + 0.6f * away * r, 0, 0.8f * away * r, 0.7f * r);
        var space = Make(4e6f); var s = space.Isles.Skies; var m = space.Monsters[0];
        foreach (var o in s.Orbs.Skip(1).Take(Skies.NamedTo)) Way(space, Skies.NameOf(o), m.X, 0, m.Z, 0.9f * o.Size, s.TopX + o.X, o.Y, s.TopZ + o.Z, o.Size);
        foreach (float r in new[] { 1.4e6f, 4e6f, 6e7f, 5e8f }) Way(space, $"a rival, R {r:G3}", m.X, 0, m.Z, r, m.X + 9 * r, 0.4f * r, m.Z - 5 * r, 0.8f * r);
        foreach (var o in s.Orbs.Where(o => o.Kind is OrbKind.Galaxy or OrbKind.Hole or OrbKind.Cluster).Where((_, i) => i % 9 == 0).Take(24)) Way(space, o.Kind.ToString(), m.X, 0, m.Z, 0.9f * o.Size, s.TopX + o.X, o.Y, s.TopZ + o.Z, o.Size);
        Check("signs: along every way to a goal the told distance falls evenly to nothing, in metres and in feet, R 0.4 to the cosmos", bad.Count == 0 && ways > 50, $"{ways} ways, {looks} places, at most {100 * worst:F2} % off a straight line; {string.Join("; ", bad.Take(4))}");
        double near = Telling.Away(space, m.X, m.Z, 4e6f, m.X + 3e7f, m.Z), on = Telling.Away(space, m.X - 4e6f, m.Z, 4e6f, m.X + 3e7f, m.Z), grown = Telling.Away(space, m.X, m.Z, 4.4e6f, m.X + 3e7f, m.Z);
        Check("signs: at R 4 million one step of R changes a distance by one R, and growing does not lengthen it", Math.Abs((on - near) / (near / 2.6e7) / 4e6 - 1) < 0.02 && grown < near, $"{Telling.Distance(near, false)}, one R farther {Telling.Distance(on, false)}, 10 % larger {Telling.Distance(grown, false)}");
        Console.WriteLine("     " + string.Join("; ", shown.Where((_, i) => i % 3 == 0)));
    }
}
