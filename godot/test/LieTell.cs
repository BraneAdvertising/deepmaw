using System; using System.Linq; using Deepmaw.Core; using Deepmaw.Core.Body; using Deepmaw.Core.Combat; using Deepmaw.Core.Modes;
namespace Deepmaw.Tests;
/// <summary>`-- lie`: how a felled one lies: lowest point of its skin over the ground, height, length and breadth, all in R; the middle of its trunk against where it stood.</summary>
static class LieTell
{
    sealed class Flat : IGround { public float HeightAt(float x, float z, float y) => Island.Plate; }
    public static (float low, float high, float length, float broad, float moved, float under, System.Numerics.Vector2 head) Of(Species s, float kx, float kz, float r = 8, uint look = 1)
    {
        var w = new World(5); var b = new Brawl(); w.Systems.Add(b); var m = w.Add(new Monster(s, 0, 0, r)); b.Enter(m, Skill.Of(Level.Normal), false); var k = Skin.Of(s, r); var mv = new Mover(k.Rig, s, look); var g = new Flat(); System.Numerics.Vector3 Mid() { var a = mv.ToWorld(mv.Pose.P[k.Rig.Spine2]); return a; } System.Numerics.Vector3 was = default;
        for (int i = 0; i < 300; i++) { if (i == 60) { was = Mid(); m.KnockX = kx * r; m.KnockZ = kz * r; b[0].FallTime = b[0].Fall = Tuning.FallTime(s, r); } if (i >= 60) b[0].Down = 5; mv.Update(m, g, 0, Island.Plate, 0, 0, r, World.Dt, b[0]); }
        var p = k.Pose(mv).Where((_, i) => k.Counts[i]).ToArray(); var now = Mid(); Last = mv.Bedded; float low = p.Min(q => q.Y) - Island.Plate; return (low / r, (p.Max(q => q.Y) - Island.Plate) / r, (p.Max(q => q.Z) - p.Min(q => q.Z)) / r, (p.Max(q => q.X) - p.Min(q => q.X)) / r, new System.Numerics.Vector2(now.X - was.X, now.Z - was.Z).Length() / r, p.Count(q => q.Y < Island.Plate - 0.06f * r) / (float)p.Length, HeadOf(mv));
    }
    static System.Numerics.Vector2 HeadOf(Mover m) { var a = m.ToWorld(m.Pose.P[m.Rig.Head]) - m.ToWorld(m.Pose.P[m.Rig.Hips]); return new(a.X / 8, a.Z / 8); }
    static float Last; public static void Print() { foreach (var s in new[] { Species.Deepmaw, Species.Gormaul, Species.Ferrox, Species.Skritch }) foreach (var (n, x, z) in new[] { ("from ahead", 0f, -3f), ("from its left", -3f, 0f), ("from behind", 0f, 3f) }) { var q = Of(s, x, z); Console.WriteLine($"{s,-8} {n,-14} lowest {q.low:F2} highest {q.high:F2} length {q.length:F2} breadth {q.broad:F2} trunk moved {q.moved:F2} in the ground {q.under:P0} bedded {Last:F2}"); } }
}
