using System; using System.Collections.Generic; using System.Numerics; using System.Threading.Tasks; using Deepmaw.Core; using Deepmaw.Core.Body; using Deepmaw.Core.Combat; using Deepmaw.Core.Modes;
namespace Deepmaw.Tests;
/// <summary>How far out DEEPMAW's tail comes while it sweeps, by the body the rules and the eye see (Outline): in front of it, and all round. `-- reach`</summary>
public static class TailChecks
{
    /// <summary>In R: the farthest any part of the tail comes within 25 degrees of straight ahead; the least of eight directions all round, the back left out; how many degrees it is behind (+) the turn by which the rules strike when it passes the front; the quickest a tail bone turns against the one before it, outside of the turn itself.</summary>
    public static (float front, float round, float late, float worst) Of(float r, bool clips, bool left, uint look = 1)
    {
        var w = new World(5); var b = new Brawl(); w.Systems.Add(b); w.Fights = b; var m = w.Add(new Monster(Species.Deepmaw, 0, 0, r)); b.Enter(m, Skill.Of(Level.Normal), false); m.Powers.SetLevel(Power.Sweep, 2); var shape = Outline.Of(m.Species, m.Form); var mv = new Mover(shape.Rig, m.Species, look); Mover.FightClips = clips; var ground = new Flat(); var far = new float[8]; float late = 0; float yaw0 = m.Yaw; float frontAt = 0; var was = new Quaternion[shape.Rig.Parent.Length]; float worst = 0; bool seen = false;
        for (int i = 0; i < 60 * 12; i++)
        {
            m.In = default; m.Y = m.PrevY = Island.Plate; m.Air = false; if (i == 60) { m.In.Sweep = true; } w.Step(); w.Events.Clear(); m.Y = m.PrevY = Island.Plate; var f = b[0]; if (f.SweepT >= 0 && !seen) { seen = true; } f.SweepLeft = left; mv.Update(m, ground, m.X, m.Y, m.Z, m.Yaw, m.R, World.Dt, f); var P = mv.Pose;
            for (int k = 0; k < was.Length; k++) { float ang = 2 * MathF.Acos(MathF.Min(1, MathF.Abs(Quaternion.Dot(was[k], P.Turn[k])))) * 57.3f; if (i > 40 && shape.Rig.Names[k].StartsWith("tail") && (f.SweepT < f.SweepWind || f.SweepT > f.SweepWind + f.SweepTurn)) if (ang > worst) { worst = ang; Where = $"{shape.Rig.Names[k]} step {i} sweep {f.SweepT:F2} of {f.SweepWind:F2}+{f.SweepTurn:F2}+{f.SweepEnd:F2}"; } was[k] = P.Turn[k]; }
            if (f.SweepT < f.SweepWind || f.SweepT > f.SweepWind + f.SweepTurn * 1.05f) { if (seen && f.SweepT < 0 && i > 70) break; continue; }
            float u = Num.Clamp01((f.SweepT - f.SweepWind) / f.SweepTurn), gone = u * u * (3 - 2 * u) * 360;
            foreach (var p in shape.Parts) { if (p.Limb != Core.Combat.Part.Tail) continue; foreach (var e in new[] { p.A, p.B }) { var q = mv.ToWorld(P.P[p.Bone] + Vector3.Transform(e, P.Q[p.Bone])); float x = q.X - m.X, z = q.Z - m.Z, d = MathF.Sqrt(x * x + z * z) / r + p.R, at = Num.AngDiff(yaw0, MathF.Atan2(x, z)) * 57.3f; int s = (int)MathF.Floor((at + 360 + 22.5f) / 45) % 8; far[s] = MathF.Max(far[s], d); if (MathF.Abs(at) < 25 && d > frontAt) { frontAt = d; late = gone - 180 - at * (left ? 1 : -1); } } }
        }
        float least = 9; for (int s = 0; s < 8; s++) if (s != 4) least = MathF.Min(least, far[s]); return (frontAt, least, late, worst);
    }
    public static string Where; sealed class Flat : IGround { public float HeightAt(float x, float z, float y) => Island.Plate; }
    /// <summary>Whom the rules strike the tail must be seen to reach, and houses break where it is seen (City/Breaking).</summary>
    public static void Run()
    {
        float front = 9, round = 9, worst = 0; foreach (float r in new[] { 8f, 30, 120 }) foreach (bool left in new[] { true, false }) { var x = Of(r, true, left); front = MathF.Min(front, x.front); round = MathF.Min(round, x.round); worst = MathF.Max(worst, x.worst); }
        T.Check("DEEPMAW's tail comes round long: 1.6 R out in front of it and to all sides (R 8, 30, 120)", front >= 1.6f && round >= 1.6f, $"{front:F2} R in front, {round:F2} at least"); T.Check("and no tail bone jumps before and after the turn", worst < 12, $"at most {worst:F1} degrees a step");
    }
    public static void Print() { foreach (bool clips in new[] { false, true }) foreach (float r in new[] { 2f, 8, 30, 120 }) foreach (bool left in new[] { true, false }) { var x = Of(r, clips, left); Console.WriteLine($"clips {clips,-5} R {r,3} left {left,-5}: in front {x.front:F2} R, all round at least {x.round:F2} R, {x.late:F0} degrees behind the rule, joints {x.worst:F1} a step {Where}"); } Mover.FightClips = true; }
}
