using System; using System.Numerics; using Deepmaw.Core; using Deepmaw.Core.Body; using Deepmaw.Core.Combat;
namespace Deepmaw.Tests;
static class BehindTable
{
    /// <summary>`-- behind`: DEEPMAW bites from behind: height of the hips against rest, and how far each hind foot stands behind them.</summary>
    public static void Print()
    {
        foreach (var v in Enum.GetValues<Species>()) foreach (float turn in new[] { 0.15f, MathF.PI }) { string line = ""; int c = 0; float low = 9; GripTable.Of(Species.Deepmaw, v, 1, 8, turn, each: (t, a, b, fa, fb) => { if (fa.Attack == Attack.None || fa.Phase != Phase.Hold) return; var h = a.Pose.P[a.Rig.Hips]; float y = h.Y / a.Rig.At[a.Rig.Hips].Y; low = MathF.Min(low, y); if (c++ % 8 == 0) { var hw = a.ToWorld(h); float f0 = (hw.Z - a.Feet[0].At.Z) / 8, f1 = (hw.Z - a.Feet[1].At.Z) / 8; line += $" {y:F2}({f0:F1} {f1:F1})"; } }); Console.WriteLine($"{(turn < 1 ? "behind" : "front "),-6} {v,-8} lowest {low:F2} :{line}"); }
    }
}
