using System; using Deepmaw.Core; using static Deepmaw.Tests.T;
namespace Deepmaw.Tests;

/// <summary>Deep sea for every size (core/Sea/Deeps.cs). The owner of version 12: "I'm not seeing a lot of deep sea".</summary>
static class DeepChecks
{
    public static void Run()
    {
        string said = ""; bool ok = true, land = true; float edge = 0, lower = 0; foreach (uint seed in new uint[] { 7, 1, 3 })
        {
            var w = new World(new MatchSetup { Seed = seed }); w.Isles = new Isles(w, true); var isle = w.Island; float sx = 0, sz = isle.CoastAt(MathF.PI / 2); said += $"seed {seed}: ";
            /* share of the sea within reach (40 s of swimming, 700 m at least) deeper than one and three heights of the hero, and how far from the start the first water of three heights is */
            foreach (var (R, one, three, far) in new[] { (4f, 70, 50, 300f), (20, 60, 4, 700), (60, 35, 6, 1500), (130, 35, 9, 4000), (400, 25, 5, 9000) })
            {
                float H = 2.286f * R, reach = MathF.Max(700, 40 * Growth.Speed(R)), near = 1e9f; int n = 0, a = 0, b = 0; for (int j = 0; j < 160; j++) for (int i = 0; i < 160; i++) { float dx = (2 * (i + .5f) / 160 - 1) * reach, dz = (2 * (j + .5f) / 160 - 1) * reach, d = MathF.Sqrt(dx * dx + dz * dz); if (d > reach) continue; float h = -isle.HeightAt(sx + dx, sz + dz); if (h <= 0) continue; n++; if (h > H) a++; if (h > 3 * H) { b++; near = MathF.Min(near, d); } }
                ok &= 100f * a / n > one && 100f * b / n > three && near < far; said += $"R {R:F0} {100 * a / n} and {100 * b / n} %, {near:F0} m; ";
            }
            foreach (var o in w.Isles.All) if (o.Unit < 2) for (int i = 0; i < 4000; i++) { float x = (i * 0.61803f % 1 * 2 - 1) * o.Half * 0.99f, z = (i * 0.75488f % 1 * 2 - 1) * o.Half * 0.99f, y = Isles.Ground(o, x, z), q = isle.HeightAt(o.X + x, o.Z + z); if (y > 0 && q < y - 0.05f) { land = false; lower = MathF.Max(lower, y - q); } }
            for (int i = 0; i < 4000; i++) { float t = (i % 1000) / 500f - 1, h = isle.Half; var (x, z, nx, nz) = (i / 1000) switch { 0 => (t * h, h, 0f, 1f), 1 => (t * h, -h, 0f, -1f), 2 => (h, t * h, 1f, 0f), _ => (-h, t * h, -1f, 0f) }; edge = MathF.Max(edge, isle.HeightAt(x + nx, z + nz) - isle.HeightAt(x + 12 * nx, z + 12 * nz)); }
        }
        Check("deep water for every size, near the start and between the islands", ok, said); Check("no land and no beach is lower for it, and nothing breaks off at the edge of the first island's ground", land && edge < 25, $"lower by {lower:F2} m, steepest {edge:F1} m in 11 m");
    }
}
