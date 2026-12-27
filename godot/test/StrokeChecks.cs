using System; using System.IO; using System.Numerics; using Deepmaw.Core; using Deepmaw.Core.Body; using static Deepmaw.Tests.T;
namespace Deepmaw.Tests;

/// <summary>GORMAUL at the surface. The owner of version 12: "his hands flail above the water, at least at larger sizes".</summary>
static class StrokeChecks
{
    public static void Run()
    {
        string root = BodyChecks.Root(), said = ""; bool ok = true; if (root == null) return; float was = 0;
        foreach (float r in new[] { 4f, 20, 100, 400 })
        {
            string file = $"{root}/assets/kaiju/gormaul_f{Growth.Form(r)}.glb"; if (!File.Exists(file)) continue; var rig = BodyChecks.Load(file, Species.Gormaul); var w = new World(5); var m = w.Add(new Monster(Species.Gormaul, 0, 0, r)); var mv = new Mover(rig, Species.Gormaul); var g = new Bed { Deep = -40 * r };
            float most = 0, tilt = 0, lo = 999, hi = -999, fast = 0, head = 9; int n = 0, above = 0, both = 0; float s0 = 0, t0 = 0; int len = (int)(60 * (12 + 8 * MathF.Sqrt(r / 4))); var last = new Vector3[2];
            for (int i = 0; i < len; i++)
            {
                float v = m.Speed; m.In.MoveZ = 1; m.Depth = 40 * r; m.Y = -1.25f * r; m.Air = false; m.SpeedNow = v; m.Vz = v; m.Z += v / 60; mv.Update(m, g, m.X, m.Y, m.Z, 0, r, World.Dt); if (i < 360) { s0 = mv.Stroke; t0 = i; continue; }
                n++; int up = 0; for (int k = 0, a = 0; k < rig.Limbs.Length; k++) { var l = rig.Limbs[k]; if (!l.Fore) continue; float y = mv.ToWorld(mv.Pose.P[l.End]).Y / r; most = MathF.Max(most, y); if (y > 0.05f) up++; var at = mv.Pose.P[l.End]; if (n > 1) fast = MathF.Max(fast, (at - last[a]).Length() * 60); last[a++] = at; } if (up > 0) above++; if (up > 1) both++;
                var chest = mv.Pose.P[rig.Chest] - mv.Pose.P[rig.Hips]; float p = MathF.Atan2(chest.Y, chest.Z) * 57.3f; lo = MathF.Min(lo, p); hi = MathF.Max(hi, p); head = MathF.Min(head, mv.ToWorld(mv.Pose.P[rig.Head] + Vector3.Transform(rig.Mouth, mv.Pose.Q[rig.Head])).Y / r); tilt = hi - lo;
            }
            float beat = (mv.Stroke - s0) * 60 / (len - 1 - t0), high = 100f * above / n; ok &= high < 45 && most < 0.75f && both == 0 && tilt < 14 && head > 0 && (was == 0 || beat < 0.8f * was) && beat < 0.55f; was = beat;
            said += $"R {r:F0}: a hand above the water {high:F0} % of the time (both {100f * both / n:F0} %), up to {most:F2} R, {60 * beat:F1} strokes a minute, hands at most {fast:F1} R a second, trunk {lo:F0} to {hi:F0} degrees, mouth {head:F2} R over it, swims {m.Speed / r:F2} R a second; ";
        }
        Check("GORMAUL swims with a heavy, calm stroke, his arms mostly under water", ok && said != "", said);
    }
    sealed class Bed : IGround { public float Deep; public float HeightAt(float x, float z, float y) => Deep; }
}
