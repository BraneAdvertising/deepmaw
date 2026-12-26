using System; using System.Numerics; using Deepmaw.Core; using Deepmaw.Core.Body; using Deepmaw.Core.Combat; using Deepmaw.Core.Modes;
namespace Deepmaw.Tests;
/// <summary>The one big wind-up of each monster (Mover.Loom.cs): far from how it stands, still for the rest of the warning, gone when the blow lands. A rival winds up for as long as the rules say.</summary>
static class LoomChecks
{
    sealed class Flat : IGround { public float HeightAt(float x, float z, float y) => 0; }
    public static void Run()
    {
        string all = ""; float least = 9, most = 0, left = 0; bool rules = true;
        foreach (var s in Enum.GetValues<Species>()) foreach (float r in new[] { 2f, 8f, 20f })
            {
                Vector3[] Of(bool looms, float share, out float loomed, out float after)
                {
                    var m = new Monster(s, 0, 0, r); var rig = Outline.Of(s, m.Form).Rig; var mv = new Mover(rig, s, 1) { Looms = looms, Strokes = 2 }; var g = new Flat(); var b = new Brawl(); var w = new World(3); w.Systems.Add(b); m = w.Add(m); b.Enter(m, Skill.Of(Level.Normal), true); var o = w.Add(new Monster(s, 0, 2 * r, r)); b.Enter(o, Skill.Of(Level.Normal), true); var other = new Mover(rig, s, 2); other.Update(o, g, 0, 0, 2 * r, MathF.PI, r, World.Dt, b[1]); var f = b[0]; f.Victim = 1;
                    for (int i = 0; i < 90; i++) { mv.Bites(other, m, f, b[1]); mv.Update(m, g, 0, 0, 0, 0, r, World.Dt, f); } if (share < 0) { loomed = after = 0; return (Vector3[])mv.Pose.P.Clone(); }
                    f.Attack = s == Species.Deepmaw ? Attack.Chomp : Attack.Blow; f.Phase = Phase.Reach; f.Wind = 0.4f * (0.95f + 2.1f * Tuning.Big(r)); f.Contact = f.Wind + 0.13f * Tuning.BlowTime(r); f.T = 0; Vector3[] at = null; loomed = 0;
                    while (f.T < f.Contact) { f.T += World.Dt; mv.Bites(other, m, f, b[1]); mv.Update(m, g, 0, 0, 0, 0, r, World.Dt, f); if (at == null && f.T >= share * f.Wind) { at = (Vector3[])mv.Pose.P.Clone(); loomed = mv.Loomed; } } after = mv.Loomed; return at;
                }
                var names = Outline.Of(s, new Monster(s, 0, 0, r).Form).Rig.Names; float Off(Vector3[] a, Vector3[] b) { float d = 0; for (int i = 0; i < a.Length; i++) if (!names[i].Contains("tail")) d = MathF.Max(d, (a[i] - b[i]).Length()); return d; }
                var stands = Of(true, -1, out _, out _); var early = Of(true, 0.65f, out float k, out float after1); var late = Of(true, 0.95f, out _, out _); float big = Off(stands, late), moves = Off(early, late); least = MathF.Min(least, big); most = MathF.Max(most, moves); left = MathF.Max(left, after1); if (r == 8) all += $"{s} {big:F2} and {moves:F2}, "; if (k < 0.99f) rules = false;
            }
        T.Check("each monster winds up far for its heaviest blow", rules && least > 0.6f, $"at least {least:F2} R from how it stands (at R 8, far and then still moving: {all.TrimEnd(' ', ',')})"); T.Check("and holds it still for the last third of the warning", most < 0.25f, $"no joint but the tail's moves more than {most:F2} R"); T.Check("and nothing is left of it when the blow lands", left < 0.01f, $"{left:F2}");
    }
}
