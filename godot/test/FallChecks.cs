using System; using System.Linq; using System.Threading.Tasks; using Deepmaw.Core; using Deepmaw.Core.Body; using Deepmaw.Core.Combat; using Deepmaw.Core.Modes;
namespace Deepmaw.Tests;
/// <summary>A felled one lies stretched out, away from the blow, on the ground and not in it, about where it stood (core/Body/Mover.Fall.cs). `-- lie` prints the table.</summary>
public static class FallChecks
{
    public static bool Tell = Environment.GetEnvironmentVariable("TELL") != null;
    sealed class Flat : IGround { public float HeightAt(float x, float z, float y) => Island.Plate; }
    /// <summary>Getting up: how long a fist stands on the ground while the trunk rises over it, how much of the skin is in the ground at worst, how high the free hand flies over the head, the quickest bone in R a step; all while it rises.</summary>
    static (float props, float under, float over, float jump, float low, string quick) Rise(Species s, float kx, float kz, float r = 8)
    {
        var w = new World(5); var b = new Brawl(); w.Systems.Add(b); var m = w.Add(new Monster(s, 0, 0, r)); b.Enter(m, Skill.Of(Level.Normal), false); var k = Skin.Of(s, r); var mv = new Mover(k.Rig, s, 1); var g = new Flat(); System.Numerics.Vector3[] was = null; int props = 0, all = 0; float under = 0, over = -9, jump = 0, end = 0; string quick = "";
        for (int i = 0; i < 420; i++)
        {
            if (i == 60) { m.KnockX = kx * r; m.KnockZ = kz * r; b[0].FallTime = b[0].Fall = Deepmaw.Core.Combat.Tuning.FallTime(s, r); } if (i >= 60 && i < 240) b[0].Down = 5; else if (i >= 240) b[0].Down = 0; mv.Update(m, g, 0, Island.Plate, 0, 0, r, World.Dt, b[0]); if (i < 240 || i > 370) continue;
            var P = mv.Pose.P; var hands = k.Rig.Limbs.Where(l => l.Fore).Select(l => P[l.End].Y).ToArray(); float chest = P[k.Rig.Chest].Y; all++; if (hands.Min() < 0.3f && chest > 0.55f && chest < 1.5f) props++; if (chest is > 0.6f and < 1.4f) over = MathF.Max(over, hands.Max() - P[k.Rig.Head].Y); var now = P.ToArray(); if (was != null) for (int j = 0; j < now.Length; j++) { float d = (now[j] - was[j]).Length(); if (d > jump) { jump = d; quick = $"{k.Rig.Names[j]} at {i - 240}"; } } was = now;
            if (i % 6 == 0) { var p = k.Pose(mv).Where((_, j) => k.Counts[j]).ToArray(); float x = p.Count(q => q.Y < Island.Plate - 0.08f * r) / (float)p.Length; if (Deepmaw.Tests.FallChecks.Tell) { var o = k.Pose(mv); var low = Enumerable.Range(0, o.Length).Where(j => k.Counts[j] && o[j].Y < Island.Plate - 0.08f * r).GroupBy(j => k.Rig.Names[k.Main[j]]).OrderByDescending(e => e.Count()).Take(3).Select(e => e.Key); Console.WriteLine($"   {i - 240}: {x:P0} {string.Join(" ", low)}"); } under = MathF.Max(under, x); } end = chest;
        }
        return (props / 60f, under, over, jump, end, quick);
    }
    public static void Run()
    {
        var jobs = (from s in new[] { Species.Gormaul, Species.Ferrox, Species.Skritch } from k in new[] { (n: "ahead", x: 0f, z: -3f), (n: "its left", x: -3f, z: 0f), (n: "behind", x: 0f, z: 3f) } select (s, k)).ToArray(); var got = new (float low, float high, float length, float broad, float moved, float under, System.Numerics.Vector2 head)[jobs.Length]; Parallel.For(0, jobs.Length, i => got[i] = LieTell.Of(jobs[i].s, jobs[i].k.x, jobs[i].k.z));
        foreach (var s in jobs.Select(j => j.s).Distinct())
        {
            var mine = Enumerable.Range(0, jobs.Length).Where(i => jobs[i].s == s).ToArray(); bool tall = s != Species.Skritch; float way = mine.Min(i => { var k = jobs[i].k; float l = MathF.Sqrt(k.x * k.x + k.z * k.z); return (got[i].head.X * k.x + got[i].head.Y * k.z) / l; }), high = mine.Max(i => got[i].high), size = mine.Min(i => MathF.Max(got[i].length, got[i].broad)), under = mine.Max(i => got[i].under), moved = mine.Max(i => got[i].moved);
            T.Check($"{s} felled from ahead, from the side, from behind: stretched out on the ground, about where it stood" + (tall ? ", head away from the blow" : ""), size > 2.8f && high < 1.6f && size > 2.2f * high && under < 0.1f && moved < 0.6f && (!tall || way > 0.4f), $"at least {size:F1} R long or broad, at most {high:F2} high, {under:P0} of the skin under the ground, trunk moved {moved:F2}" + (tall ? $", head at least {way:F2} R beyond the hips" : ""));
        }
        foreach (var s in new[] { Species.Gormaul, Species.Ferrox }) foreach (var (n, x, z) in new[] { ("ahead", 0f, -3f), ("its left", -3f, 0f), ("behind", 0f, 3f) }) { var q = Rise(s, x, z); T.Check($"{s} felled from {n} gets up over one arm, not like the fall backwards", q.props > 0.25f && q.under < 0.12f && q.over < 0.6f && q.jump < 0.3f && q.low > 1.1f, $"on its fist {q.props:F2} s, {q.under:P0} of the skin in the ground at worst, the free hand {q.over:F2} R over the head once he is propped, quickest bone {q.jump:F2} R a step ({q.quick}), breast at {q.low:F2} R at the end"); }
    }
}
