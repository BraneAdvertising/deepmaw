using System; using System.Linq; using System.Numerics; using System.Threading.Tasks; using Deepmaw.Core; using Deepmaw.Core.Body; using Deepmaw.Core.Combat; using Deepmaw.Core.Modes; using static Deepmaw.Tests.T;
namespace Deepmaw.Tests;

/// <summary>A much smaller rival is swallowed (core/Body/Mover.Devour.cs): it goes from where it stood to the mouth and down in one movement, no faster than a throw.</summary>
static class DownChecks
{
    sealed class Flat : IGround { public float HeightAt(float x, float z, float y) => Island.Plate; }
    /// <summary>jump: the farthest its middle goes in a picture, in R of the eater, against the eater's own way; time: from the grab until nothing is left of it; left: how much of it still stood out of the lips when it vanished.</summary>
    public static (float jump, float time, float left, float at, bool headFirst, float turn, float start) Of(Species eater, Species prey, float ratio, bool runs, float r = 53)
    {
        var w = new World(5); var b = new Brawl(); w.Systems.Add(b); float rv = r / ratio; var A = w.Add(new Monster(eater, 0, 0, r) { IsPlayer = true }); var V = w.Add(new Monster(prey, 0, 40 * r, rv, 2)); b.Enter(A, Skill.Of(Level.Normal), false); b.Enter(V, Skill.Of(Level.Normal), false); var ma = new Mover(Skin.Bones(eater, r), eater, 1); var mv = new Mover(Skin.Bones(prey, rv), prey, 2); var g = new Flat(); float jump = 0, left = 1, at = 0, time = 0, turn = 0, start = 0; bool head = false; Vector3 was = default, rootWas = default; Quaternion turned = default; bool dead = false;
        for (int i = 0; i < 60 * 6; i++)
        {
            A.In = default; V.In = default; if (runs) { A.In.MoveZ = 1; A.In.Run = true; } if (i == 60) { V.X = V.PrevX = 0.5f * r; V.Z = V.PrevZ = A.Z + 1.05f * r; } foreach (var m in w.Monsters) { m.Air = false; m.Depth = 0; } w.Step(); w.Events.Clear(); A.Y = A.PrevY = Island.Plate; if (i < 60) V.Y = V.PrevY = Island.Plate;
            if (i >= 60 && !dead && b.Seize(0, 1)) { dead = true; V.Alive = false; b.Rest(0); ma.Devours(mv); }
            if (b[0].Attack == Attack.Seize) ma.Bites(mv, A, b[0], b[1]); ma.Update(A, g, A.X, A.Y, A.Z, A.Yaw, A.R, World.Dt, b[0]); mv.Bitten(dead || b[1].Holder >= 0 ? ma : null, b[1], b[0]); if (!dead || ma.Dines(mv)) mv.Update(V, g, V.X, V.Y, V.Z, V.Yaw, V.R, World.Dt, b[1]); if (i < 59) continue;
            var P = mv.Pose; var hips = P.P[mv.Rig.Hips]; var mid = mv.Carried > 0 ? mv.CarryAt + Vector3.Transform(hips * rv, mv.CarryTurn) : mv.ToWorldOf(hips); var q = mv.Carried > 0 ? mv.CarryTurn : Quaternion.CreateFromAxisAngle(Vector3.UnitY, mv.Yaw); if (i > 60) { float d = ((mid - was) - (i > 61 ? ma.Root - rootWas : default)).Length() / r; if (d > jump) { jump = d; at = time; } if (i == 61) start = d; turn = MathF.Max(turn, 2 * MathF.Acos(MathF.Min(1, MathF.Abs(Quaternion.Dot(q, turned)))) * 57.3f); } was = mid; turned = q; rootWas = ma.Root;
            if (i >= 60) { time += World.Dt; var hd = mv.Carried > 0 ? mv.CarryAt + Vector3.Transform(P.P[mv.Rig.Head] * rv, mv.CarryTurn) : default; if (mv.Lips.W > 0.5f) { if (left == 1) head = Vector3.Distance(hd, ma.Gullet) < Vector3.Distance(mid, ma.Gullet); int outside = P.P.Count(p => Vector3.Dot(p - new Vector3(mv.Lips.X, mv.Lips.Y, mv.Lips.Z), mv.Into) < -0.05f); left = MathF.Min(0.99f, outside / (float)P.P.Length); } }
            if (dead && !ma.Dines(mv)) break;
        }
        return (jump, time, left, at, head, turn, start);
    }
    public static void Run()
    {
        var all = (from s in Enum.GetValues<Species>() from q in new[] { 2.5f, 4, 8, 12 } from runs in new[] { false, true } select (s, q, runs)).ToArray(); var got = new (float jump, float time, float left, float at, bool headFirst, float turn, float start)[all.Length];
        Parallel.For(0, all.Length, i => got[i] = Of(all[i].s, (Species)((i / 2 + 1) % 4), all[i].q, all[i].runs)); float thrown = MathF.Sqrt(2 * Growth.Gravity(53) * 2 * 53) / 53 / 60; // what it takes to throw something up to its own mouth
        for (int i = 0; i < all.Length; i++) { var x = got[i]; Check($"{all[i].s} swallows a {(Species)((i / 2 + 1) % 4)} {all[i].q} times smaller{(all[i].runs ? ", running" : "")}: one movement from the ground down the throat, head first, no faster than a throw", x.jump < 0.14f && x.time is > 1.2f and < 2.2f && x.left < 0.15f && x.headFirst && x.turn < 25, $"at most {x.jump:F3} R a picture at {x.at:F2} s (a throw to its mouth: {thrown:F3}), first {x.start:F3}, {x.time:F2} s, {x.left:P0} of it outside at the end, head first {x.headFirst}, turned at most {x.turn:F0} deg a picture"); }
    }
}
