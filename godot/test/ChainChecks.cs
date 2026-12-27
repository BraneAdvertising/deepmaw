using System; using System.Linq; using System.Numerics; using System.Threading.Tasks; using Deepmaw.Core; using Deepmaw.Core.Body; using Deepmaw.Core.Combat; using Deepmaw.Core.Modes; using static Deepmaw.Tests.T;
namespace Deepmaw.Tests;

/// <summary>Meals in quick succession (core/Body/Mover.Eat.cs): a hungry player in the town for two minutes. How often a bite is given up before the jaws have closed, and how far head and jaw leap from one picture to the next.</summary>
static class ChainChecks
{
    public record struct Got(int Meals, int Begun, int Cut, float Head, float Head999, float Jaw, float Jaw999, float Calm);
    public static Got Hungry(Species sp, float r, float seconds = 120)
    {
        var w = new World(new MatchSetup { Seed = 7, StartR = r }); Populate.Town(w); var f = w.Food; float x0 = 0, z0 = 0; { var g = new Rng(3); for (int i = 0; i < 4000; i++) { float x = g.Range(-250, 250), z = g.Range(-250, 250); if (w.Town.Paved(x, z)) { x0 = x; z0 = z; break; } } }
        var m = w.Add(new Monster(sp, x0, z0, r) { IsPlayer = true, GrowthMul = 0 }); var b = new Brawl(); w.Systems.Add(b); b.Enter(m, Skill.Of(Level.Normal), false); var mv = new Mover(Skin.Bones(sp, r), sp); var ground = new WorldGround(w.Island, w, m); int to = -1; var heads = new System.Collections.Generic.List<float>(); var jaws = new System.Collections.Generic.List<float>(); Vector3 was = default; Quaternion jawWas = default; float since = 0; var no = new System.Collections.Generic.HashSet<int>(); float calm = 0; int landed = 0;
        for (int i = 0; i < seconds * 60; i++)
        {
            since += World.Dt; if (to < 0 || !f.Alive[to] || since > 5) { if (to >= 0 && f.Alive[to]) no.Add(to); to = -1; since = 0; float best = 1e9f; for (int k = 0; k < f.Count; k++) { if (!f.Alive[k] || no.Contains(k) || !m.Whole(f, k, f.Fit(k) / 0.97f)) continue; float q = f.Size[k] / r; if (q < 0.06f || MathF.Abs(f.Y[k] - m.Y) > 1.5f * r) continue; float dx = f.X[k] - m.X, dz = f.Z[k] - m.Z, d = MathF.Sqrt(dx * dx + dz * dz) * (1 + 0.6f * MathF.Abs(Num.AngDiff(m.Yaw, MathF.Atan2(dx, dz)))); if (d < best) { best = d; to = k; } } }
            m.In = default; if (to >= 0) { float dx = f.X[to] - m.X, dz = f.Z[to] - m.Z, d = MathF.Sqrt(dx * dx + dz * dz) + 1e-3f; m.In.MoveX = dx / d; m.In.MoveZ = dz / d; m.In.Run = d > 4 * r; }
            w.Step(); w.Events.Clear(); w.Breaking.Blows.Clear(); w.Breaking.Landed.Clear(); mv.Update(m, ground, m.X, m.Y, m.Z, m.Yaw, m.R, World.Dt, b[0]); if (i < 60) continue;
            var h = mv.Pose.P[mv.Rig.Head] + Vector3.Transform(mv.Rig.Mouth, mv.Pose.Q[mv.Rig.Head]); var jaw = Quaternion.Normalize(mv.Pose.Turn[mv.Rig.Jaw]); if (m.Air) landed = i; if (i > 60 && i > landed + 20 /* a leap and its landing throw the head too */) { heads.Add((h - was).Length()); jaws.Add(2 * MathF.Acos(MathF.Min(1, MathF.Abs(Quaternion.Dot(jaw, jawWas)))) * 57.3f); } if (mv.Morsels == 0) calm++; was = h; jawWas = jaw;
        }
        heads.Sort(); jaws.Sort(); int n = heads.Count; return new(m.Meals, mv.Begun, mv.CutOff, heads[^1], heads[(int)(0.999f * n)], jaws[^1], jaws[(int)(0.999f * n)], calm / (seconds * 60));
    }
    public static void Run()
    {
        var all = (from s in Enum.GetValues<Species>() from r in new[] { 1f, 4, 20, 60 } select (s, r)).ToArray(); var got = new Got[all.Length]; Parallel.For(0, all.Length, new ParallelOptions { MaxDegreeOfParallelism = 4 }, i => got[i] = Hungry(all[i].s, all[i].r));
        for (int i = 0; i < all.Length; i++) { var g = got[i]; Check($"a hungry {all[i].s} of R {all[i].r}, two minutes: hardly a bite is given up before the jaws close, head and jaw do not leap", g.Cut <= 0.05f * g.Begun && g.Head < 0.35f && g.Jaw < 30, $"{g.Meals} meals, {g.Begun} bites, {g.Cut} cut; head at most {g.Head:F2} R a picture (one in 1000 over {g.Head999:F2}), jaw {g.Jaw:F0} deg ({g.Jaw999:F0}); {g.Calm:P0} of the time nothing in the mouth"); }
    }
}
