using System; using System.Collections.Generic; using System.Linq; using System.Numerics; using System.Threading.Tasks; using Deepmaw.Core; using Deepmaw.Core.Body; using Deepmaw.Core.Combat; using Deepmaw.Core.Modes;
namespace Deepmaw.Tests;
/// <summary>One bites the other (owner's point 7): how far the teeth are from the skin while they hold, and how deep one body stands in the other, measured on the skins as they are drawn. `-- grip [size ...]`</summary>
static class GripTable
{
    /// <summary>As it was before the two had hold of each other: for the comparison.</summary>
    public static bool Old;
    sealed class Flat : IGround { public float HeightAt(float x, float z, float y) => Island.Plate; }
    /// <summary>In radii of the smaller one. Gap: from the farther of the two rows of teeth to the skin, mean and worst. Body: deepest point of either body in the other without the biter's head; Head: its head and jaw. Slide: how far the mouth wanders over the skin while it holds. Where: what goes deepest.</summary>
    public record struct Grip(float Gap, float WorstGap, float Body, float Head, float Slide, float MeanBody, float MeanHead, int Pictures, string Where, string More = "");
    public static Grip Of(Species a, Species v, float ratio, float r = 8, float turned = MathF.PI, uint seed = 5, Action<float, Mover, Mover, Fighter, Fighter> each = null, Action<double, bool> timed = null, bool lies = false)
    {
        var w = new World(seed); var b = new Brawl { Claws = false }; w.Systems.Add(b); float rv = r * ratio; var A = w.Add(new Monster(a, 0, 0, r) { IsPlayer = true }); var V = w.Add(new Monster(v, 0, 0.86f * Tuning.Reach(r, rv), rv, turned)); b.Enter(A, Skill.Of(Level.Normal), false); b.Enter(V, Skill.Of(Level.Normal), false); Skin sa = Skin.Of(a, r), sv = Skin.Of(v, rv); Mover ma = new(sa.Rig, a, 1), mv = new(sv.Rig, v, 2); var g = new Flat(); float small = MathF.Min(r, rv);
        void Draw() { if (!Old) ma.Bites(mv, A, b[0], b[1]); else if (b[0].Attack != Attack.None) ma.Aim(b[0].Phase == Phase.Hold && b[0].Site != Part.Trunk ? mv.PlaceOf(b[0].Site) : mv.Nearest(new(A.X, A.Y, A.Z)), b[1].Down > 0); ma.Update(A, g, A.X, A.Y, A.Z, A.Yaw, A.R, World.Dt, b[0]); if (!Old) mv.Bitten(ma, b[1], b[0]); mv.Update(V, g, V.X, V.Y, V.Z, V.Yaw, V.R, World.Dt, b[1]); }
        void Step(bool bite) { if (lies) { b[1].Down = 5; b[1].FallTime = 0.5f; } A.In = default; V.In = default; A.In.Bite = bite; if (bite) { b[0].String = a == Species.Gormaul ? 2 : 1; b[0].BitAt = w.Time; } /* the blow of its string that is a bite, not a punch */ foreach (var m in w.Monsters) { m.Air = false; m.Depth = 0; } w.Step(); foreach (var m in w.Monsters) m.Y = m.PrevY = Island.Plate; w.Events.Clear(); }
        for (int i = 0; i < 60; i++) { Step(false); Draw(); } bool go = true; float mb = 0, mh = 0, gap = 0, worst = 0, body = 0, head = 0, slide = 0; int n = 0, since = 0; string where = "", more = ""; Vector3? first = null;
        for (int i = 0; i < 60 * 12; i++)
        {
            Step(go); go = b[0].Attack == Attack.None && i < 30; b[1].Health = MathF.Max(b[1].Health, 0.5f); b[1].FreeAt = -1; { long at = System.Diagnostics.Stopwatch.GetTimestamp(); Draw(); timed?.Invoke(System.Diagnostics.Stopwatch.GetElapsedTime(at).TotalMilliseconds, b[0].Attack != Attack.None && (b[0].Phase == Phase.Hold || b[0].T > b[0].Wind)); } if (timed != null) { if (b[0].Attack == Attack.None && i > 60) break; continue; } each?.Invoke(i * World.Dt, ma, mv, b[0], b[1]); bool holds = b[0].Phase == Phase.Hold && b[0].Attack != Attack.None && !b[0].Torn; if (!holds) { if (n > 0) break; continue; }
            if (since++ < 6 || since % 5 != 0) continue; var pa = sa.Pose(ma); var pv = sv.Pose(mv); n++;
            float Row(List<int> row) { if (row.Count == 0) return 0; float best = 1e9f; object key = new(); Parallel.ForEach(row.Where((_, k) => k % 3 == 0), k => { float d = sv.Far(pv, pa[k]); lock (key) best = MathF.Min(best, d); }); return best; }
            float ru = Row(sa.Upper) / small, rl = Row(sa.Lower) / small, gp = MathF.Max(ru, rl); var mo = ma.MouthAt; more = $"up {ru:F2} low {rl:F2} mouth {sv.Far(pv, mo) / small * (sv.Winding(pv, mo) > 0.5f ? -1 : 1):F2} {ma.Tell}"; gap += gp; worst = MathF.Max(worst, gp); (float, int) da = Deep(sa, pa, sv, pv, k => !Jaws(sa.Rig, sa.Main[k])), dh = Deep(sa, pa, sv, pv, k => Jaws(sa.Rig, sa.Main[k])), dv = Deep(sv, pv, sa, pa, _ => true, k => !Jaws(sa.Rig, sa.Main[k]));
            mb += MathF.Max(da.Item1, dv.Item1) / small; mh += dh.Item1 / small; void Say(string who, Skin s, (float d, int k) q, ref float most) { if (q.d / small > most) { most = q.d / small; } } if (da.Item1 / small > body && da.Item1 >= dv.Item1) where = $"biter's {sa.Rig.Names[sa.Main[da.Item2]]}"; else if (dv.Item1 / small > body) where = $"prey's {sv.Rig.Names[sv.Main[dv.Item2]]}"; Say("", sa, da, ref body); Say("", sv, dv, ref body); if (dh.Item1 / small > head) more += $" headbone {sa.Rig.Names[sa.Main[dh.Item2]]}"; Say("", sa, dh, ref head);
            var mouth = ma.MouthAt; int near = 0; float bd = 1e9f; if (first == null) { for (int k = 0; k < pv.Length; k++) if ((pv[k] - mouth).LengthSquared() < bd) { bd = (pv[k] - mouth).LengthSquared(); near = k; } nearest = near; first = mouth - pv[near]; } else slide = MathF.Max(slide, (mouth - pv[nearest] - first.Value).Length() / small);
        }
        return new(n == 0 ? 9 : gap / n, worst, body, head, slide, mb / MathF.Max(1, n), mh / MathF.Max(1, n), n, where, more);
    }
    /// <summary>For a look at one skin: where its teeth stand at rest and in the pose, seen from the mouth.</summary>
    public static void Teeth() { foreach (var s in Enum.GetValues<Species>()) { var k = Skin.Of(s, 8); var mouth = k.Rig.At[k.Rig.Head] + k.Rig.Mouth; string Box(List<int> l) { Vector3 lo = new(9), hi = new(-9); foreach (int i in l) { lo = Vector3.Min(lo, k.Rest[i] - mouth); hi = Vector3.Max(hi, k.Rest[i] - mouth); } return $"{l.Count} from {lo:F2} to {hi:F2}"; } Console.WriteLine($"{s}: upper {Box(k.Upper)}; lower {Box(k.Lower)}; head {k.Rig.At[k.Rig.Head]:F2} jaw {k.Rig.At[k.Rig.Jaw]:F2} mouth {mouth:F2} points {Hide.Of(k.Rig)?.Count}"); var mv = new Mover(k.Rig, s); var w = new World(1); var m = w.Add(new Monster(s, 0, 0, 8)); for (int i = 0; i < 30; i++) mv.Update(m, new Flat(), 0, Island.Plate, 0, 0, 8, World.Dt); var p = k.Pose(mv); float near = 9; foreach (int i in k.Upper) near = MathF.Min(near, (p[i] - mv.MouthAt).Length() / 8); Console.WriteLine($"   posed: nearest upper tooth {near:F2} from the mouth"); } }
    /// <summary>What the two bodies cost while they hold each other, both together, in ms a picture, and the most a single picture took.</summary>
    public static (double mean, double most, double alone) Cost() { double sum = 0, most = 0, calm = 0; int n = 0, c = 0; for (int round = 0; round < 3; round++) { long last = 0; Of(Species.Gormaul, Species.Skritch, 1, each: null, timed: (ms, holds) => { if (round == 0) return; if (holds) { sum += ms; n++; most = Math.Max(most, ms); } else { calm += ms; c++; } }); _ = last; } return (sum / Math.Max(1, n), most, calm / Math.Max(1, c)); }
    [ThreadStatic] static int nearest;
    static bool Jaws(Rig r, int b) { for (; b >= 0; b = r.Parent[b]) if (b == r.Head) return true; return false; }
    /// <summary>The deepest of the wanted points of one skin inside the other. on: which part of the other may be hit.</summary>
    static (float, int) Deep(Skin a, Vector3[] pa, Skin b, Vector3[] pb, Func<int, bool> of, Func<int, bool> on = null)
    {
        Vector3 lo = new(1e9f), hi = new(-1e9f); foreach (var p in pb) { lo = Vector3.Min(lo, p); hi = Vector3.Max(hi, p); } float most = 0; int at = 0; object key = new();
        Parallel.For(0, pa.Length / 2, h => { int k = 2 * h; if (!a.Counts[k] || !of(k)) return; var p = pa[k]; if (p.X < lo.X || p.Y < lo.Y || p.Z < lo.Z || p.X > hi.X || p.Y > hi.Y || p.Z > hi.Z || b.Winding(pb, p) < 0.5f) return; if (on != null) { float bd = 1e30f; int q = 0; for (int i = 0; i < pb.Length; i++) { float d2 = (pb[i] - p).LengthSquared(); if (d2 < bd) { bd = d2; q = i; } } if (!on(q)) return; } float d = b.Far(pb, p); lock (key) if (d > most) { most = d; at = k; } }); return (most, at);
    }
    public static void Print(float[] sizes)
    {
        var all = Enum.GetValues<Species>(); float gs = 0, bs = 0, hs = 0, wb = 0, wg = 0, wh = 0; int n = 0; Console.WriteLine("in radii of the smaller one: gap mean / worst | body in body mean / worst | head in body mean / worst | mouth slides");
        foreach (float q in sizes) foreach (var a in all) foreach (var v in all) { var g = Of(a, v, q); Console.WriteLine($"{a,8} on {v,-8} x{q:F1}: {g.Gap:F2} / {g.WorstGap:F2} | {g.MeanBody:F2} / {g.Body:F2} | {g.MeanHead:F2} / {g.Head:F2} | {g.Slide:F2}   ({g.Pictures} pictures) {g.Where} | {g.More}"); gs += g.Gap; bs += g.MeanBody; hs += g.MeanHead; wb = MathF.Max(wb, g.Body); wg = MathF.Max(wg, g.WorstGap); wh = MathF.Max(wh, g.Head); n++; }
        foreach (var (what, turn, down) in new[] { ("from behind", 0.15f, false), ("from the side", 1.6f, false), ("lying", MathF.PI, true) }) { float g1 = 0, b1 = 0, h1 = 0, w1 = 0; foreach (var a in all) foreach (var v in all) { var g = Of(a, v, 1, 8, turn, lies: down); g1 += g.Gap / 16; b1 += g.MeanBody / 16; h1 += g.MeanHead / 16; w1 = MathF.Max(w1, g.WorstGap); if (g.Gap > 0.2f || g.Pictures < 3) Console.WriteLine($"   {what}: {a} on {v} gap {g.Gap:F2}, {g.Pictures} pictures | {g.More}"); } Console.WriteLine($"{what}, x1: gap {g1:F3}, worst {w1:F2}, body {b1:F3}, head {h1:F3}"); }
        var cost = Cost(); Console.WriteLine($"both bodies {cost.mean:F2} ms a picture while they hold, at most {cost.most:F2}, {cost.alone:F2} else"); Console.WriteLine($"MEAN gap {gs / n:F3}, body {bs / n:F3}, head {hs / n:F3}; WORST gap {wg:F2}, body {wb:F2}, head {wh:F2}");
    }
}
public static class GripChecks
{
    public static void Run()
    {
        var list = new[] { (Species.Deepmaw, Species.Gormaul, 1f), (Species.Ferrox, Species.Deepmaw, 1f), (Species.Gormaul, Species.Ferrox, 1f), (Species.Skritch, Species.Deepmaw, 1f), (Species.Skritch, Species.Skritch, 0.6f), (Species.Deepmaw, Species.Deepmaw, 1.3f) }; float gap = 0, body = 0, worst = 0, deep = 0; string who = "";
        foreach (var (a, v, q) in list) { var g = GripTable.Of(a, v, q); gap += g.Gap / list.Length; body += g.MeanBody / list.Length; deep = MathF.Max(deep, g.Body); if (g.WorstGap > worst) { worst = g.WorstGap; who = $"{a} on {v} x{q}"; } if (g.Pictures < 3) worst = 9; }
        T.Check("the teeth lie on the skin of who is bitten (0.40 R off on these pairs before they had hold of each other)", gap < 0.08f && worst < 0.25f, $"{gap:F3} R on average, {worst:F2} at worst ({who})"); T.Check("and hardly anything of the two bodies stands in the other", body < 0.08f && deep < 0.35f, $"{body:F3} R on average, {deep:F2} at worst");
    }
}
