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
            (float heave, float tip, float jump, float bend) One(float r, float high)
            {
                var rig = BodyChecks.Load($"{d.FullName}/assets/kaiju/{sp.ToString().ToLowerInvariant()}_f{Growth.Form(r)}.glb", sp); var m = new Monster(sp, 0, 0, r) { Depth = 390, Y = -1.25f * r }; var mv = new Mover(rig, sp); var g = new Bed(); float time = 0, lo = 9e9f, hi = -9e9f, tlo = 9, thi = -9, was = 0, jump = 0, b0 = 9, b1 = -9;
                if (high > 0) mv.Sea = (x, z) => high * MathF.Sin(z / (2.4f * r) + time * 1.1f * MathF.Sqrt(8 / r)); for (int i = 0; i < 1800; i++) { time += dt; mv.Update(m, g, 0, m.Y, 0, 0, r, dt); var f = Vector3.Transform(Vector3.UnitZ, mv.Pose.Q[rig.Hips]); float t = MathF.Asin(f.Y); if (i > 600) { lo = MathF.Min(lo, mv.Root.Y / r); hi = MathF.Max(hi, mv.Root.Y / r); tlo = MathF.Min(tlo, t); thi = MathF.Max(thi, t); jump = MathF.Max(jump, MathF.Abs(mv.Root.Y - was) / r); } was = mv.Root.Y; float chest = MathF.Asin(Math.Clamp(Vector3.Transform(Vector3.UnitZ, mv.Pose.Q[rig.Chest]).Y, -1, 1)) - t; if (i > 600) { b0 = MathF.Min(b0, chest); b1 = MathF.Max(b1, chest); } }
                return (hi - lo, (thi - tlo) * 57.3f, jump, (b1 - b0) * 57.3f);
            }
            {   // it runs off an edge of the sea bed: the rules let it fall, the picture lets it swim on at the surface
                var rig = BodyChecks.Load($"{d.FullName}/assets/kaiju/{sp.ToString().ToLowerInvariant()}_f3.glb", sp); const float r = 300; var m = new Monster(sp, 0, 0, r) { Depth = 390, Y = -1.25f * r }; var mv = new Mover(rig, sp) { Sea = (_, _) => 0 }; var g = new Bed(); for (int i = 0; i < 600; i++) mv.Update(m, g, 0, m.Y, 0, 0, r, dt);
                float level = mv.Root.Y / r, high = 0; m.Air = true; m.Y += 0.85f * r; m.Vy = 0; for (int i = 0; i < 90; i++) { m.Vy = -4 * i * 0.5f; mv.Update(m, g, 0, m.Y, 0, 0, r, dt); high = MathF.Max(high, mv.Root.Y / r - level); }
                Check($"afloat: {sp.ToString().ToUpper()} of 300 m does not hang in the air when it runs off an edge of the sea bed", high < 0.15f, $"at most {high:F2} R above where it floats");
            }
            {   // each of the four in its own way: hands over the water, sweep of the tail, sweep of the hands fore and aft, roll of the body
                var rig = BodyChecks.Load($"{d.FullName}/assets/kaiju/{sp.ToString().ToLowerInvariant()}_f{Growth.Form(8)}.glb", sp); const float r = 8; var m = new Monster(sp, 0, 0, r) { Depth = 390, Y = -1.25f * r }; var mv = new Mover(rig, sp) { Sea = (_, _) => 0 }; var g = new Bed(); float v = Growth.Speed(r) * 0.8f, hand = -9, tail0 = 9, tail1 = -9, fore = -9, aft = 9, roll = 0, eyes = 0; m.SpeedNow = v; m.Vz = v;
                for (int i = 0; i < 1200; i++) { m.Z += v * dt; mv.Update(m, g, m.X, m.Y, m.Z, 0, r, dt); if (i < 600) continue; foreach (var l in rig.Limbs) if (l.Fore) { var h = mv.Pose.P[l.End]; hand = MathF.Max(hand, mv.ToWorld(h).Y / r); fore = MathF.Max(fore, h.Z); aft = MathF.Min(aft, h.Z); } if (rig.Tail.Length > 0) { float x = mv.Pose.P[rig.Tail[^1]].X; tail0 = MathF.Min(tail0, x); tail1 = MathF.Max(tail1, x); } float Tilt(int b) => MathF.Abs(MathF.Asin(Math.Clamp(Vector3.Transform(Vector3.UnitX, mv.Pose.Q[b]).Y, -1, 1))) * 57.3f; roll = MathF.Max(roll, Tilt(rig.Hips)); eyes = MathF.Max(eyes, Tilt(rig.Head)); }
                float sweep = tail1 - tail0, pull = fore - aft; bool own = sp switch { Species.Gormaul => hand < 0.05f && pull > 0.8f /* a breast stroke, both hands together: the body stays level */, Species.Ferrox => pull < 0.35f, Species.Skritch => hand < 0.25f && pull > 0.3f && sweep > 0.8f, _ => sweep > 1.2f && pull < 0.5f };
                Check($"afloat: {sp.ToString().ToUpper()} swims in its own way and rolls with the stroke", own && (sp == Species.Gormaul ? roll < 6 : roll > 2) && roll < 32, $"hands up to {hand:F2} R over the water, they sweep {pull:F2} R, the tail {sweep:F2} R; body rolls {roll:F0} degrees, head {eyes:F0}");
            }
            var calm = One(8, 0); var sea = One(8, 1.5f); var big = One(40, 1.5f);
            Check($"afloat: {sp.ToString().ToUpper()} rides the waves, lies still without them, and a giant hardly feels them", sea.heave > 0.1f && sea.heave < 0.8f && sea.tip > calm.tip + 4 && sea.jump < 0.03f && calm.heave < 0.02f && big.heave < 0.35f * sea.heave, $"8 m in waves of 3 m: up and down {sea.heave:F2} R, bow and stern {sea.tip:F0} degrees (calm {calm.tip:F0}); 40 m: {big.heave:F2} R");
            if (sp != Species.Ferrox) Check($"afloat: {sp.ToString().ToUpper()} bends over the waves, it is no board", sea.bend > calm.bend + 5 && sea.bend < calm.bend + 30, $"chest against hips {sea.bend:F0} degrees in waves, {calm.bend:F0} without");
        }
    }
}
