using System; using Deepmaw.Core; using Deepmaw.Core.Modes; using static Deepmaw.Tests.T;
namespace Deepmaw.Tests;
/// <summary>The light at the foot of a wall (core/Modes/Shelter.cs) keeps its word in the real town: whoever crouches beside it is out of sight of a monster behind that wall.</summary>
static class ShelterChecks
{
    public static void Run()
    {
        var w = new World(new MatchSetup { Seed = 7 }); Populate.Town(w); var t = w.Town; var I = w.Island; var feet = new Shelter.Foot[Shelter.Ways]; var r = new Random(3); int spots = 0, near = 0, tried = 0, hid = 0, tall = 0, tallHid = 0, wrong = 0, open = 0; double ms = 0;
        for (int k = 0; k < 60000 && near < 400; k++)
        {
            float x = r.NextSingle() * 400 - 200, z = r.NextSingle() * 400 - 200, y = I.HeightAt(x, z); if (y < 0.4f || t.Solid(x, y + 1, z)) continue; spots++; var c = System.Diagnostics.Stopwatch.StartNew(); int n = Shelter.Look(t.Solid, null, x, y, z, feet); ms += c.Elapsed.TotalMilliseconds; if (n == 0) { open++; continue; } near++;
            for (int i = 0; i < feet.Length; i += 3)
            {
                var f = feet[i]; if (!f.There) continue; float dx = (f.X - x) / f.Far, dz = (f.Z - z) / f.Far; if (MathF.Abs(MathF.Sqrt((f.X - x) * (f.X - x) + (f.Z - z) * (f.Z - z)) - f.Far) > 0.05f || !t.Solid(f.X + 0.1f * dx, y + 0.9f, f.Z + 0.1f * dz)) wrong++;
                float go = 0; for (float d = f.Far + Shelter.Thick; d < 60; d += 1) if (!t.Solid(x + dx * d, y + 0.9f, z + dz * d)) { go = d + 2; break; } if (go == 0) continue; float mx = x + dx * go, mz = z + dz * go, my = I.HeightAt(mx, mz); tried++; if (t.Blocks(mx, my + 1.9f * 1.3f, mz, x, y + 0.9f, z)) hid++; tall++; if (t.Blocks(mx, my + 1.9f * 5, mz, x, y + 0.9f, z)) tallHid++;
            }
        }
        Check("shelter: every light stands at a wall (a way that grazes a corner may miss it)", 500 * wrong <= tried && near >= 100, $"{wrong} wrong, {near} places by a wall of {spots}, {open} with none");
        Check("shelter: a small monster behind that wall does not see who crouches there", hid >= 0.98 * tried && tried > 500, $"{hid} of {tried}; one of 9.5 m (head) {tallHid} of {tall}");
        Check("shelter: quick enough for ten times a second", ms / spots < 2, $"{ms / spots:F3} ms each");
    }
}
