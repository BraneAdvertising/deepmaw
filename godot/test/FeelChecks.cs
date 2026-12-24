using System; using System.IO; using System.Linq; using System.Numerics; using Deepmaw.Core; using Deepmaw.Core.Body; using Deepmaw.Core.Combat; using Deepmaw.Core.Modes;
namespace Deepmaw.Tests;
/// <summary>How each species and size starts, stops, turns and takes a blow; printed whole with `dotnet run --project godot/test -- feel`.</summary>
static class FeelChecks
{
    sealed class Flat : IGround { public float HeightAt(float x, float z, float y) => Island.Plate; }
    public static void Run()
    {
        var d = new DirectoryInfo(AppContext.BaseDirectory); while (!Directory.Exists(Path.Combine(d.FullName, "assets/kaiju"))) d = d.Parent; const float dt = World.Dt;
        if (Environment.GetCommandLineArgs().Length > 1) Console.WriteLine("species      R | 90% pace s | stands s, way R | half turn s | nod at start, stop (deg) settles s | blow: head R, hips R, back in s | hips lowest at start, stop, turn, blow (share of rest)");
        bool print = Environment.GetCommandLineArgs().Length > 1; foreach (var sp in Enum.GetValues<Species>()) { float wasT = 0, wasTurn = 0; foreach (float r in new[] { 1.4f, 8, 40 })
        {
            var rig = BodyChecks.Load($"{d.FullName}/assets/kaiju/{sp.ToString().ToLowerInvariant()}_f{Growth.Form(r)}.glb", sp); var w = new World(5); var m = w.Add(new Monster(sp, 0, 0, r)); var b = new Brawl(); w.Systems.Add(b); b.Enter(m, Skill.Of(Core.Modes.Level.Normal), false); var mv = new Mover(rig, sp); var g = new Flat(); var f = b[0];
            float hip = 9, H0 = rig.Rest[rig.Hips].Y; float Low() { float q = hip / H0; hip = 9; return q; } void Go() { b.Step(w, dt); m.Step(w, dt); w.Events.Clear(); m.Y = Island.Plate; m.Air = false; m.Depth = 0; mv.Update(m, g, m.X, m.Y, m.Z, m.Yaw, r, dt, f); hip = MathF.Min(hip, mv.Pose.P[rig.Hips].Y); }
            float Lean() { var a = mv.Pose.P[rig.Chest] - mv.Pose.P[rig.Hips]; return MathF.Atan2(a.Y, a.Z) * 57.3f; } Vector3 Head() => (mv.ToWorld(mv.Pose.P[rig.Head]) - new Vector3(m.X, m.Y, m.Z)) / r; Vector3 Hips() => mv.Pose.P[rig.Hips];
            for (int i = 0; i < 240; i++) Go(); Low(); float rest = Lean(), top = 0, t90 = 0, nod = 0; m.In.MoveZ = 1; for (int i = 0; i < 360; i++) { Go(); top = MathF.Max(top, m.SpeedNow); if (m.SpeedNow < 0.9f * m.Speed && t90 == 0 || i == 0) { } else if (t90 == 0) t90 = i * dt; if (i < 60) nod = MathF.Abs(Lean() - rest) > MathF.Abs(nod) ? Lean() - rest : nod; }
            float l1 = Low(); m.In.MoveZ = 0; float x0 = m.X, z0 = m.Z, still = 0, set = 0, dip = 0; for (int i = 0; i < 480; i++) { Go(); if (m.SpeedNow > 0.03f * top) still = i * dt; float l = Lean() - rest; if (MathF.Abs(l) > MathF.Abs(dip)) dip = l; if (MathF.Abs(l) > 1.5f) set = i * dt; } float way = MathF.Sqrt((m.X - x0) * (m.X - x0) + (m.Z - z0) * (m.Z - z0)) / r;
            float l2 = Low(); float yaw = m.Yaw, turn = 0; m.In.MoveZ = -1; for (int i = 0; i < 900; i++) { Go(); if (MathF.Abs(Num.AngDiff(m.Yaw, yaw + MathF.PI)) < 0.2f) { turn = i * dt; break; } } m.In.MoveZ = 0; float l3 = Low(); for (int i = 0; i < 300; i++) Go(); /* before it gets bored */ Low();
            var h0 = Head(); var p0 = Hips(); f.HurtAt = w.Time + 1; { float k = 1.6f * r / Growth.Inertia(r); m.KnockX = k; m.KnockZ = -k; } /* the same push as before for this size, as Brawl gives it */ float hm = 0, pm = 0, back = 0; for (int i = 0; i < 360; i++) { Go(); float a = (Head() - h0).Length(), c = (Hips() - p0).Length(); hm = MathF.Max(hm, a); pm = MathF.Max(pm, c); if (a > 0.06f) back = i * dt; }
            float l4 = Low(); if (print) Console.WriteLine($"{sp,-8} {r,5} | {t90,6:F2} | {still,5:F2} {way,5:F2} | {turn,6:F2} | {nod,6:F1} {dip,6:F1} {set,5:F2} | {hm,5:F2} {pm,5:F2} {back,5:F2} | {l1:F2} {l2:F2} {l3:F2} {l4:F2}");
            T.Check($"feel: {sp.ToString().ToUpper()} R {r} starts, stops, turns and is hit without sitting down, slower than a smaller one", t90 >= wasT && turn > wasTurn && l1 > 0.42f && l2 > 0.55f && l3 > 0.42f && l4 > 0.6f && hm > 0.04f && hm < 0.9f, $"pace {t90:F2} s, round {turn:F2} s, hips {l1:F2} {l2:F2} {l3:F2} {l4:F2}, head moves {hm:F2} R at a blow"); wasT = t90; wasTurn = turn;
        } }
    }
}
