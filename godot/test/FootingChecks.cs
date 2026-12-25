using System; using System.IO; using System.Linq; using System.Numerics; using Deepmaw.Core; using Deepmaw.Core.Body; using Deepmaw.Core.Motion; using static Deepmaw.Tests.T;
namespace Deepmaw.Tests;

/// <summary>core/Motion/Footing.cs, first by itself, then in the four monsters: whoever stops keeps its feet where they stand.</summary>
static class FootingChecks
{
    public static void Run()
    {
        {   // by itself: a body that slows down as exp(-6 t) is foretold to where it really comes to rest
            float v = 5, x = 0, was = 5, worst = 0; const float dt = 1 / 60f; float told = 0; for (int i = 0; i < 240; i++) { v *= MathF.Exp(-6 * dt); if (i == 5) { float k = Footing.Braking(was, v, dt); told = x + v * Footing.Coasts(k, 9); worst = MathF.Abs(k - 6); } x += v * dt; was = v; }
            Check("footing: the way of a braking body is foretold", worst < 0.01f && MathF.Abs(told - x) < 0.05f && Footing.Braking(1, 2, dt) == 0 && Footing.Coasts(0, 0.4f) == 0.4f, $"told {told:F3}, came to rest at {x:F3}");
            float d = Footing.Drop(new Vector3(0.6f, 1, 0), 1); Check("footing: a joint comes down until the limb reaches", MathF.Abs(new Vector3(0.6f, 1 - d, 0).Length() - 1) < 1e-4f && Footing.Drop(new Vector3(0, 0.5f, 0), 1) == 0, $"by {d:F3}");
        }
        string root = BodyChecks.Root(); if (root == null) return;
        foreach (var sp in Enum.GetValues<Species>()) foreach (float r in new[] { 1f, 4, 20, 100 })
        {
            string file = $"{root}/assets/kaiju/{sp.ToString().ToLowerInvariant()}_f{Growth.Form(r)}.glb"; if (!File.Exists(file)) continue; var rig = BodyChecks.Load(file, sp); float worst = 0, settled = 0; string where = "";
            foreach (bool runs in new[] { false, true }) for (int go = 200; go < 240; go += 8)
            {
                var w = new World(5); var m = w.Add(new Monster(sp, 0, 0, r)); var mv = new Mover(rig, sp) { Bare = true }; var g = new BodyChecks.Plane { H = (_, _) => Island.Plate }; var foot = new Vector3?[4]; float last = 0;
                for (int i = 0; i < go + 240; i++)
                {
                    m.In.MoveZ = i < go ? 1 : 0; m.In.Run = runs; m.Step(w, World.Dt); w.Events.Clear(); m.Y = Island.Plate; m.Air = false; m.Depth = 0; mv.Update(m, g, m.X, m.Y, m.Z, m.Yaw, m.R, World.Dt); if (i < go) continue;
                    for (int k = 0; k < 4; k++) { var l = rig.Limbs[k]; if (!l.Walks) continue; if (!mv.Feet[k].Down) last = (i - go) / 60f; if (!mv.Planted(k)) { foot[k] = null; continue; } var p = mv.ToWorld(mv.Pose.P[l.End] + Vector3.Transform(l.Fore ? new(0, (sp == Species.Gormaul ? 0.046f : 0) - l.Home.Y, 0) : l.Ball, mv.Pose.Q[l.End])); if (foot[k] is { } was) { float d = new Vector2(p.X - was.X, p.Z - was.Z).Length() / r; if (d > worst) { worst = d; where = $"limb {k}, {(i - go) / 60f:F2} s after a {(runs ? "run" : "walk")}"; } } else foot[k] = p; }
                }
                settled = MathF.Max(settled, last);
            }
            Check($"footing: {sp.ToString().ToUpper()} R {r} stops without dragging a foot", worst < 0.03f, $"most {worst:F3} R in ten stops ({where}); the last step is over after {settled:F1} s");
        }
    }
}
