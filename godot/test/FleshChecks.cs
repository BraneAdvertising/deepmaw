using System; using System.IO; using Deepmaw.Core; using Deepmaw.Core.Body; using static Deepmaw.Tests.T;
namespace Deepmaw.Tests;

/// <summary>Belly, throat, thighs and flanks swing on after a stop, longer on a larger body (core/Body/Mover.Flesh.cs).</summary>
static class FleshChecks
{
    sealed class Flat : IGround { public float HeightAt(float x, float z, float y) => Island.Plate; }
    public static void Run()
    {
        var d = new DirectoryInfo(AppContext.BaseDirectory); while (!Directory.Exists(Path.Combine(d.FullName, "assets/kaiju"))) d = d.Parent; const float dt = World.Dt;
        foreach (var sp in Enum.GetValues<Species>())
        {
            (float most, float calm, bool sane) One(float r)
            {
                var rig = BodyChecks.Load($"{d.FullName}/assets/kaiju/{sp.ToString().ToLowerInvariant()}_f{Growth.Form(r)}.glb", sp); var w = new World(5); var m = w.Add(new Monster(sp, 0, 0, r)); var mv = new Mover(rig, sp); var g = new Flat(); float most = 0, calm = 0; bool sane = true;
                float Off() { float q = 0; for (int i = 0; i < Mover.Softs; i++) { var v = mv.SoftBy[i]; q = MathF.Max(q, MathF.Sqrt(v.X * v.X + v.Y * v.Y + v.Z * v.Z)); } return q; }
                m.In.MoveZ = 1; m.In.Run = true; for (int i = 0; i < 940 /* then it grows bored and moves again */; i++) { if (i == 600) m.In = default; m.Step(w, dt); w.Events.Clear(); m.Y = Island.Plate; m.Air = false; m.Depth = 0; mv.Update(m, g, m.X, m.Y, m.Z, m.Yaw, r, dt); float o = Off(); sane &= o < 0.0751f; if (i is > 300) most = MathF.Max(most, o); if (i > 600 && o > 0.004f) calm = (i - 600) * dt; }
                return (most, calm, sane);
            }
            var a = One(1.4f); var b = One(20); bool machine = sp == Species.Ferrox;
            Check($"flesh: {sp.ToString().ToUpper()} {(machine ? "is of metal: nothing wobbles" : "swings with every step and settles after a stop, the larger one later")}", machine ? a.most == 0 && b.most == 0 : a.most > 0.008f && b.most > 0.008f && a.sane && b.sane && b.calm > a.calm && b.calm < 9, $"{a.most:F3} and {b.most:F3} R, still after {a.calm:F1} s at 1.4 m, {b.calm:F1} s at 20 m");
        }
    }
}
