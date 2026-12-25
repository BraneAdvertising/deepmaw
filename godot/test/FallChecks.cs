using System; using System.Linq; using System.Threading.Tasks; using Deepmaw.Core; using Deepmaw.Core.Body;
namespace Deepmaw.Tests;
/// <summary>A felled one lies stretched out, away from the blow, on the ground and not in it, about where it stood (core/Body/Mover.Fall.cs). `-- lie` prints the table.</summary>
public static class FallChecks
{
    public static void Run()
    {
        var jobs = (from s in new[] { Species.Gormaul, Species.Ferrox, Species.Skritch } from k in new[] { (n: "ahead", x: 0f, z: -3f), (n: "its left", x: -3f, z: 0f), (n: "behind", x: 0f, z: 3f) } select (s, k)).ToArray(); var got = new (float low, float high, float length, float broad, float moved, float under, System.Numerics.Vector2 head)[jobs.Length]; Parallel.For(0, jobs.Length, i => got[i] = LieTell.Of(jobs[i].s, jobs[i].k.x, jobs[i].k.z));
        foreach (var s in jobs.Select(j => j.s).Distinct())
        {
            var mine = Enumerable.Range(0, jobs.Length).Where(i => jobs[i].s == s).ToArray(); bool tall = s != Species.Skritch; float way = mine.Min(i => { var k = jobs[i].k; float l = MathF.Sqrt(k.x * k.x + k.z * k.z); return (got[i].head.X * k.x + got[i].head.Y * k.z) / l; }), high = mine.Max(i => got[i].high), size = mine.Min(i => MathF.Max(got[i].length, got[i].broad)), under = mine.Max(i => got[i].under), moved = mine.Max(i => got[i].moved);
            T.Check($"{s} felled from ahead, from the side, from behind: stretched out on the ground, about where it stood" + (tall ? ", head away from the blow" : ""), size > 2.8f && high < 1.6f && size > 2.2f * high && under < 0.1f && moved < 0.6f && (!tall || way > 0.4f), $"at least {size:F1} R long or broad, at most {high:F2} high, {under:P0} of the skin under the ground, trunk moved {moved:F2}" + (tall ? $", head at least {way:F2} R beyond the hips" : ""));
        }
    }
}
