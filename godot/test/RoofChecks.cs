using System; using System.IO; using System.Numerics; using Deepmaw.Core; using Deepmaw.Core.Body; using static Deepmaw.Tests.T;
namespace Deepmaw.Tests;

/// <summary>The drawn body stands where the rules have it: on roofs too (core/Body/WorldGround.cs).</summary>
static class RoofChecks
{
    public static void Run()
    {
        var d = new DirectoryInfo(AppContext.BaseDirectory); while (!Directory.Exists(Path.Combine(d.FullName, "assets/kaiju"))) d = d.Parent;
        foreach (var sp in Enum.GetValues<Species>())
        {
            var rig = BodyChecks.Load($"{d.FullName}/assets/kaiju/{sp.ToString().ToLowerInvariant()}_f1.glb", sp); var w = new World(5); Populate.Town(w); var t = w.Town; int best = -1; for (int i = 0; i < t.Buildings.Count; i++) { var h = t.Buildings[i]; if (h.H < 16 && MathF.Min(h.W, h.D) > 16 && (best < 0 || h.H < t.Buildings[best].H)) best = i; }
            var b = t.Buildings[best]; float top = b.Y + b.H; const float r = 3; var m = w.Add(new Monster(sp, b.X, b.Z, r)); m.Y = m.PrevY = top; var g = new WorldGround(w.Island, w, m); var mv = new Mover(rig, sp); float street = w.Island.HeightAt(b.X, b.Z), off = 0, foot = 0; m.In.MoveX = 1;
            for (int i = 0; i < 40; i++) { m.Step(w, World.Dt); w.Events.Clear(); if (m.Air || m.Y < top - 0.1f) break; mv.Update(m, g, m.X, m.Y, m.Z, m.Yaw, r, World.Dt); off = MathF.Max(off, MathF.Abs(mv.Root.Y - top) / r); for (int k = 0; k < 4; k++) if (rig.Limbs[k].Walks && mv.Feet[k].Down) foot = MathF.Max(foot, MathF.Abs(mv.Feet[k].At.Y - top) / r); }
            Check($"roof: {sp.ToString().ToUpper()} is drawn on the roof it stands on, not in the house", top - street > 2 && off < 0.35f && foot < 0.35f, $"a roof {top - street:F1} m up, body {off:F2} R off it, a standing foot {foot:F2} R");
        }
    }
}
