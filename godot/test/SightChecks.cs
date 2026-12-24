using System; using System.Diagnostics; using Deepmaw.Core;
namespace Deepmaw.Tests;

/// <summary>Lines of sight through the town (Town.Blocks): the short way gives the answers of the long one, near and far.</summary>
static class SightChecks
{
    static bool Slow(Town t, float ax, float ay, float az, float bx, float by, float bz) { float dx = bx - ax, dy = by - ay, dz = bz - az, l = MathF.Sqrt(dx * dx + dz * dz); int n = Math.Max(1, (int)(l / 3)); for (int i = 1; i < n; i++) { float u = i / (float)n; if (t.Solid(ax + dx * u, ay + dy * u, az + dz * u)) return true; } return false; }
    public static void Run()
    {
        var w = new World(new MatchSetup { Seed = 7 }); Populate.Town(w); var t = w.Town; var r = new Rng(5); int other = 0, blocked = 0; const int N = 3000; double fast = 0, slow = 0;
        for (int i = 0; i < N; i++)
        {
            float R(float a) => r.Range(-a, a); float far = i % 3 == 0 ? 400 : i % 3 == 1 ? 3000 : 60000, ax = R(1000), az = R(1000), ay = r.Range(1, 60), bx = R(far), bz = R(far), by = i % 5 == 0 ? ay : r.Range(1, 0.5f * far); if (i % 7 == 0) bx = ax; if (i % 11 == 0) (ax, ay, az, bx, by, bz) = (bx, by, bz, ax, ay, az);
            long t0 = Stopwatch.GetTimestamp(); bool a = t.Blocks(ax, ay, az, bx, by, bz); long t1 = Stopwatch.GetTimestamp(); bool b = Slow(t, ax, ay, az, bx, by, bz); slow += Stopwatch.GetElapsedTime(t1).TotalMilliseconds; fast += (t1 - t0) * 1000.0 / Stopwatch.Frequency; if (a != b) other++; if (b) blocked++;
        }
        T.Check("lines of sight: the short way answers like the long one", other == 0 && blocked > N / 10 && blocked < N * 9 / 10, $"{other} of {N} differ, {blocked} blocked, {slow:F0} -> {fast:F0} ms");
        // blows: a house the box test leaves out must be one in which no room would have gone
        IHouses h = t; Span<int> gone = stackalloc int[4096]; int wrong = 0, out_ = 0, hits = 0; for (int i = 0; i < N; i++)
        {
            int id = r.Int(t.Buildings.Count); var b = t.Buildings[id]; float R(float a) => r.Range(-a, a); float q = i % 4 == 0 ? 60 : 6, ax = b.X + R(b.W), ay = b.Y + r.Range(-5, b.H + 20), az = b.Z + R(b.D), bx = ax + R(q), by = ay + R(q), bz = az + R(q), rad = i % 5 == 0 ? r.Range(5, 60) : r.Range(0.5f, 8); bool may = h.Reaches(id, ax, ay, az, bx, by, bz, rad); int k = new House(id, b).Carve(ax, ay, az, bx, by, bz, rad, gone); if (k > 0) hits++; if (!may) out_++; if (!may && k > 0) wrong++;
        }
        T.Check("blows: only houses out of reach are left closed", wrong == 0 && out_ > N / 5 && hits > N / 10, $"{wrong} wrong of {N}, {out_} left closed, {hits} hit");
    }
}
