using System; using System.IO; using System.Numerics; using Deepmaw.Core; using Deepmaw.Core.Body; using Deepmaw.Core.Combat; using Deepmaw.Core.Modes;
namespace Deepmaw.Tests;
/// <summary>Where the mouth of the picture is while it breathes fire at a tilt, in radii: `-- mouth`. The rules' ray starts there (Brawl.Mouth).</summary>
static class MouthTable
{
    sealed class Flat : IGround { public float HeightAt(float x, float z, float y) => Island.Plate; }
    public static (float ahead, float up, float side, float tilt, float turn) Of(Species sp, float r, float pitch, float yaw)
    {
        var d = new DirectoryInfo(AppContext.BaseDirectory); while (!Directory.Exists(Path.Combine(d.FullName, "assets/kaiju"))) d = d.Parent; var rig = BodyChecks.Load($"{d.FullName}/assets/kaiju/{sp.ToString().ToLowerInvariant()}_f{Growth.Form(r)}.glb", sp);
        var w = new World(5); var m = w.Add(new Monster(sp, 0, 0, r)); m.Powers.SetLevel(Power.Ray, 1); var b = new Brawl(); w.Systems.Add(b); b.Enter(m, Skill.Of(Core.Modes.Level.Normal), false); var mv = new Mover(rig, sp); var g = new Flat(); var f = b[0];
        for (int i = 0; i < 200; i++) { f.Heat = 1; m.In = default; m.In.Breath = true; m.In.AimYaw = yaw; m.In.AimPitch = pitch; m.Yaw = 0; m.GuardYaw = float.NaN; b.Step(w, World.Dt); m.Yaw = 0; m.Step(w, World.Dt); m.Yaw = 0; m.X = m.Z = 0; w.Events.Clear(); m.Y = Island.Plate; m.Air = false; m.Depth = 0; mv.Update(m, g, m.X, m.Y, m.Z, 0, r, World.Dt, f); }
        var q = mv.MouthAt; var fwd = mv.ToWorld(mv.Pose.P[rig.Head] + Vector3.Transform(rig.Mouth, mv.Pose.Q[rig.Head]) + Vector3.Transform(Vector3.UnitZ, mv.Pose.Q[rig.Head])) - q; return (q.Z / r, (q.Y - m.Y) / r, q.X / r, MathF.Atan2(fwd.Y, MathF.Sqrt(fwd.X * fwd.X + fwd.Z * fwd.Z)), MathF.Atan2(fwd.X, fwd.Z));
    }
    /// <summary>How far, in radii, the rules' ray (RayAim.Mouth) starts from the mouth in the picture, at worst.</summary>
    public static (float off, string who) Worst()
    {
        float most = 0; string who = ""; foreach (Species s in Enum.GetValues<Species>()) foreach (float p in new[] { -1.15f, -0.8f, -0.4f, 0, 0.4f, 0.8f, 1.1f, 1.4f }) foreach (float yaw in new[] { 0, 0.8f }) { var o = Of(s, 8, p, yaw); RayAim.Mouth(s, 0, 0, 0, 1, 0, yaw, p, out float x, out float y, out float z); float d = new Vector3(x - o.side, y - o.up, z - o.ahead).Length(); if (d > most) { most = d; who = $"{s} aim {p} turned {yaw}"; } } return (most, who);
    }
    public static void Print() { foreach (Species s in Enum.GetValues<Species>()) foreach (float r in new[] { 2f, 8, 30 }) { Console.WriteLine($"{s} R {r}"); foreach (float p in new[] { -1.2f, -0.8f, -0.4f, 0, 0.4f, 0.8f, 1.1f, 1.4f }) { var o = Of(s, r, p, 0); var t = Of(s, r, p, 0.8f); Console.WriteLine($"  aim {p,5:F1}: mouth {o.ahead:F2} ahead, {o.up:F2} up, head at {o.tilt:F2};  turned 0.8: {t.ahead:F2} ahead {t.side:F2} aside {t.up:F2} up, head {t.tilt:F2} / {t.turn:F2}"); } } }
}
public static class MouthChecks { public static void Run() { var (off, who) = MouthTable.Worst(); T.Check("the ray of the rules starts at the mouth of the picture", off < 0.3f, $"at most {off:F2} radii beside ({who})"); } }
