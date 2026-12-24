using System; using System.IO; using System.Numerics; using Deepmaw.Core; using Deepmaw.Core.Body; using Deepmaw.Core.Combat; using static Deepmaw.Tests.T;
namespace Deepmaw.Tests;

/// <summary>GORMAUL strikes with a closed fist and stands on his knuckles (kaiju lane; core/Body/Mover.Eat.cs, Serve).</summary>
static class HandChecks
{
    sealed class Flat : IGround { public float HeightAt(float x, float z, float y) => Island.Plate; }
    public static void Run()
    {
        var d = new DirectoryInfo(AppContext.BaseDirectory); while (d != null && !Directory.Exists(Path.Combine(d.FullName, "assets/kaiju"))) d = d.Parent; if (d == null) { Check("hands: models found", false, ""); return; }
        foreach (float r in new[] { 1f, 8, 90 })
        {
            var rig = BodyChecks.Load($"{d.FullName}/assets/kaiju/gormaul_f{Growth.Form(r)}.glb", Species.Gormaul); var w = new World(5); var m = w.Add(new Monster(Species.Gormaul, 0, 0, r)); var b = new Brawl(); b.Enter(m, Core.Modes.Skill.Of(Core.Modes.Level.Normal), false); var f = b[0]; var mv = new Mover(rig, Species.Gormaul); var g = new Flat(); int bone = rig.Find("x_finger_1_L");
            float Bent() => 2 * MathF.Acos(Math.Clamp(MathF.Abs(mv.Pose.Turn[bone].W), 0, 1)) * 57.3f; void Go(int n) { for (int i = 0; i < n; i++) mv.Update(m, g, m.X, Island.Plate, m.Z, m.Yaw, r, World.Dt, f); }
            Go(60); float rest = Bent(); f.Attack = Attack.Blow; f.Phase = Phase.Reach; f.Wind = 0.5f; f.Contact = 0.7f; f.T = 0.45f; Go(60); float blow = Bent(); f.Attack = Attack.None; Go(120); float after = Bent();
            Check($"hands: GORMAUL R {r} stands on his knuckles and strikes with a fist", bone >= 0 && rest is > 50 and < 65 && blow is > 50 and < 65 && after is > 50 and < 65, $"fingers {rest:F0}, {blow:F0} and {after:F0} degrees");
        }
    }
}
