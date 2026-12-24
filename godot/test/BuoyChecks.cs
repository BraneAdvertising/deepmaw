using System; using System.IO; using System.Numerics; using Deepmaw.Core; using Deepmaw.Core.Body; using static Deepmaw.Tests.T;
namespace Deepmaw.Tests;

/// <summary>A floating body rides the waves in the picture (core/Body/Mover.Swim.cs, Buoy).</summary>
static class BuoyChecks
{
    sealed class Bed : IGround { public float HeightAt(float x, float z, float y) => -400; }
    public static void Run()
    {
        var d = new DirectoryInfo(AppContext.BaseDirectory); while (!Directory.Exists(Path.Combine(d.FullName, "assets/kaiju"))) d = d.Parent; const float dt = World.Dt;
        foreach (var sp in Enum.GetValues<Species>())
        {
            (float heave, float tip, float jump) One(float r, float high)
            {
                var rig = BodyChecks.Load($"{d.FullName}/assets/kaiju/{sp.ToString().ToLowerInvariant()}_f{Growth.Form(r)}.glb", sp); var m = new Monster(sp, 0, 0, r) { Depth = 390, Y = -1.25f * r }; var mv = new Mover(rig, sp); var g = new Bed(); float time = 0, lo = 9e9f, hi = -9e9f, tlo = 9, thi = -9, was = 0, jump = 0;
                if (high > 0) mv.Sea = (x, z) => high * MathF.Sin(z / (2.4f * r) + time * 1.1f * MathF.Sqrt(8 / r)); for (int i = 0; i < 1800; i++) { time += dt; mv.Update(m, g, 0, m.Y, 0, 0, r, dt); var f = Vector3.Transform(Vector3.UnitZ, mv.Pose.Q[rig.Hips]); float t = MathF.Asin(f.Y); if (i > 600) { lo = MathF.Min(lo, mv.Root.Y / r); hi = MathF.Max(hi, mv.Root.Y / r); tlo = MathF.Min(tlo, t); thi = MathF.Max(thi, t); jump = MathF.Max(jump, MathF.Abs(mv.Root.Y - was) / r); } was = mv.Root.Y; }
                return (hi - lo, (thi - tlo) * 57.3f, jump);
            }
            {   // it runs off an edge of the sea bed: the rules let it fall, the picture lets it swim on at the surface
                var rig = BodyChecks.Load($"{d.FullName}/assets/kaiju/{sp.ToString().ToLowerInvariant()}_f3.glb", sp); const float r = 300; var m = new Monster(sp, 0, 0, r) { Depth = 390, Y = -1.25f * r }; var mv = new Mover(rig, sp) { Sea = (_, _) => 0 }; var g = new Bed(); for (int i = 0; i < 600; i++) mv.Update(m, g, 0, m.Y, 0, 0, r, dt);
                float level = mv.Root.Y / r, high = 0; m.Air = true; m.Y += 0.85f * r; m.Vy = 0; for (int i = 0; i < 90; i++) { m.Vy = -4 * i * 0.5f; mv.Update(m, g, 0, m.Y, 0, 0, r, dt); high = MathF.Max(high, mv.Root.Y / r - level); }
                Check($"afloat: {sp.ToString().ToUpper()} of 300 m does not hang in the air when it runs off an edge of the sea bed", high < 0.15f, $"at most {high:F2} R above where it floats");
            }
            var calm = One(8, 0); var sea = One(8, 1.5f); var big = One(40, 1.5f);
            Check($"afloat: {sp.ToString().ToUpper()} rides the waves, lies still without them, and a giant hardly feels them", sea.heave > 0.1f && sea.heave < 0.8f && sea.tip > calm.tip + 4 && sea.jump < 0.03f && calm.heave < 0.02f && big.heave < 0.35f * sea.heave, $"8 m in waves of 3 m: up and down {sea.heave:F2} R, bow and stern {sea.tip:F0} degrees (calm {calm.tip:F0}); 40 m: {big.heave:F2} R");
        }
    }
}
