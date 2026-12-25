using System; using System.Linq; using System.Numerics; using System.Threading.Tasks; using Deepmaw.Core; using Deepmaw.Core.Body; using Deepmaw.Core.Combat; using Deepmaw.Core.Modes;
namespace Deepmaw.Tests;
/// <summary>DEEPMAW's fight by clips (core/Body/Mover.Blows.cs): no joint jumps, the claws end on the other one, and the clips change nothing in the rules.</summary>
public static class BlowChecks
{
    sealed class Flat : IGround { public float HeightAt(float x, float z, float y) => Island.Plate; }
    /// <summary>The largest turn of a joint in one step (degrees) outside of a snap, which joint and when; how near the claws came to the skin while they struck (R); the sum of where both stand.</summary>
    static Vector3 V0(Monster m) => new(m.X, m.Y + m.R, m.Z);
    static (float jump, string where, float claw, float sum, string how, float deepest) Run(string act, float r, uint look = 1, bool plain = false)
    {
        string how = ""; float deepest = 0;
        for (uint seed = 5; seed < 60; seed++)
        {
            bool gets = act is "hit" or "fall", ape = act is "hook" or "slam" or "punch"; bool lands = act is "claw" or "hook" or "slam" or "punch"; var w = new World(seed); var b = new Brawl(); w.Systems.Add(b); Species other = act == "claw" ? Species.Ferrox : ape ? Species.Deepmaw : Species.Gormaul; var A = w.Add(new Monster(gets ? other : act == "punch" ? Species.Ferrox : ape ? Species.Gormaul : Species.Deepmaw, 0, 0, r) { IsPlayer = !lands }); var V = w.Add(new Monster(gets ? Species.Deepmaw : other, 0, 0.86f * Tuning.Reach(r, r), r, MathF.PI)); b.Enter(A, Skill.Of(Level.Normal), lands || act == "hit"); b.Enter(V, Skill.Of(Level.Normal), false); A.Powers.SetLevel(Power.Sweep, 2);
            Skin sa = lands && !plain ? Skin.Of(A.Species, r) : null, sv = lands && !plain ? Skin.Of(V.Species, r) : null; Mover ma = new(sa?.Rig ?? Skin.Bones(A.Species, r), A.Species, look), mv = new(sv?.Rig ?? Skin.Bones(V.Species, r), V.Species, look + 50); var g = new Flat(); if (act == "slam") ma.Strokes = 2; var me = gets ? mv : ma; var was = new Quaternion[me.Pose.Turn.Length]; how = ""; deepest = 0; float jump = 0, claw = 9, sum = 0; string where = ""; bool done = false, skip = false; int quiet = 0;
            for (int i = 0; i < 60 * 14 && quiet < 40; i++)
            {
                A.In = default; V.In = default; if (i == 60) { if (act == "tail") A.In.Sweep = true; else A.In.Bite = true; if (act == "fall") b[1].Health = 0.02f; if (act == "quick") b[1].NoHold = 1; } foreach (var m in w.Monsters) { m.Air = false; m.Depth = 0; } w.Step(); w.Events.Clear(); foreach (var m in w.Monsters) m.Y = m.PrevY = Island.Plate; var f = b[0];
                if (i == 60 && (lands || act == "hit") && f.Attack != Attack.Blow) { skip = true; break; }
                ma.Bites(mv, A, b[0], b[1]); ma.Update(A, g, A.X, A.Y, A.Z, A.Yaw, A.R, World.Dt, b[0]); mv.Bitten(b[1].Holder >= 0 ? ma : null, b[1], b[0]); mv.Update(V, g, V.X, V.Y, V.Z, V.Yaw, V.R, World.Dt, b[1]); sum += A.X + A.Z + V.X + V.Z + b[1].Health;
                bool busy = f.Busy || b[1].Fall > 0 || b[1].Down > 0 || b[1].Stun > 0 || A.RootedFor > 0; if (i > 62) { done |= busy; quiet = busy ? 0 : quiet + 1; }
                /* a snap: the strike itself, the moment of the hit and the rip */ bool snap = f.Attack != Attack.None && (f.Phase == Phase.Reach && f.T > f.Wind - 0.03f || f.Phase == Phase.Hold && (f.T < 0.15f || f.PhaseU > 0.64f && f.PhaseU < 0.95f)) || f.Phase == Phase.Recoil && f.T < 0.1f || f.SweepT >= f.SweepWind && f.SweepT < f.SweepWind + f.SweepTurn || w.Time - b[1].HurtAt < 0.2f;
                foreach (int k in new[] { me.Rig.Hips, me.Rig.Spine1, me.Rig.Spine2, me.Rig.Chest, me.Rig.Neck1, me.Rig.Neck2, me.Rig.Head, me.Rig.Limbs[2].Upper, me.Rig.Limbs[3].Upper }) { var q = me.Pose.Turn[k]; float deg = 114.6f * MathF.Acos(MathF.Min(1, MathF.Abs(Quaternion.Dot(q, was[k])))); if (i > 40 && !snap && deg > jump) { jump = deg; where = $"{me.Rig.Names[k]} at {w.Time - 1:F2} s, {f.Attack} {f.Phase} {f.PhaseU:F2}"; } was[k] = q; }
                if (lands && !plain && f.Attack == Attack.Blow && (f.Phase == Phase.Hold || act != "claw" && f.Phase == Phase.Reach && f.T > f.Wind)) { var pa = sa.Pose(ma); var pv = sv.Pose(mv); for (int k = 0; k < pa.Length; k += act == "claw" ? 1 : 6) if (f.Phase == Phase.Hold && (sa.Rig.Names[sa.Main[k]].StartsWith("claws") || sa.Rig.Names[sa.Main[k]].StartsWith("hand"))) for (int j = 0; j < pv.Length; j += 2) claw = MathF.Min(claw, (pa[k] - pv[j]).Length() / r); how = ma.TellHand; int inside = 0, all = 0; for (int k = 0; k < pa.Length; k += act == "claw" ? 12 : 40) if ((act == "claw" || i % 2 == 0) && sa.Counts[k] && !sa.Rig.Names[sa.Main[k]].Contains("arm") && !sa.Rig.Names[sa.Main[k]].StartsWith("hand") && !sa.Rig.Names[sa.Main[k]].StartsWith("claws")) { all++; if ((pa[k] - V0(V)).Length() < 3 * r && sv.Winding(pv, pa[k]) > 0.5f) { inside++; deepest = MathF.Max(deepest, sv.Far(pv, pa[k]) / r); } } if (act != "claw" && i % 2 == 0) for (int k = 0; k < pv.Length; k += 45) if (sv.Counts[k] && sv.Rig.Names[sv.Main[k]] is "head" or "jaw" && sa.Winding(pa, pv[k]) > 0.5f) deepest = MathF.Max(deepest, sa.Far(pa, pv[k]) / r); }
            }
            if (!skip && done) return (jump, where, claw, sum, how, deepest);
        }
        return (99, "never came", 9, 0, "", 9);
    }
    static readonly string[] acts = { "latch", "quick", "claw", "tail", "hit", "fall", "hook", "slam", "punch" };
    /// <summary>`-- blows`: every act with 8 looks of the Mover (its chance) at 4 sizes.</summary>
    public static void Print()
    {
        foreach (var act in acts) foreach (float r in new[] { 2f, 8, 30, 120 }) { var x = new (float jump, string where, float claw, float sum, string how, float deepest)[8]; Parallel.For(0, 8, k => x[k] = Run(act, r, (uint)(1 + 7 * k))); var w = x.MaxBy(q => q.jump); var c = x.MaxBy(q => q.claw); Console.WriteLine($"{act,-6} R {r,3}: {string.Join(" ", x.Select(q => q.jump.ToString("F1")))}   worst {w.where}" + (act is "claw" or "hook" or "slam" or "punch" ? $"\n        claws {string.Join(" ", x.Select(q => q.claw.ToString("F2")))}  body {string.Join(" ", x.Select(q => q.deepest.ToString("F2")))}   {c.how}" : "")); }
    }
    public static void Run()
    {
        /* chance hardly matters, the size does: four sizes, a second look at the smallest; all 8 with `-- blows` */
        var jobs = (from act in acts from r in new[] { 2f, 8, 30, 120 } from look in new uint[] { 1, 8 } where (look == 1 || r == 2) && (act is not ("hook" or "slam" or "punch") || look == 1 && (r is 2 or 30)) select (act, r, look)).ToArray(); var got = new (float jump, string where, float claw, float sum, string how, float deepest)[jobs.Length]; Parallel.For(0, jobs.Length, i => got[i] = Run(jobs[i].act, jobs[i].r, jobs[i].look));
        foreach (var act in acts) { int w = Enumerable.Range(0, jobs.Length).Where(i => jobs[i].act == act).MaxBy(i => got[i].jump); T.Check($"{(act is "hook" or "slam" ? "GORMAUL" : act == "punch" ? "FERROX" : "DEEPMAW")}'s clip, {act}: no joint jumps", got[w].jump <= 12, $"at most {got[w].jump:F1} degrees a step (R {jobs[w].r}, look {jobs[w].look}, {got[w].where})"); }
        { int w = Enumerable.Range(0, jobs.Length).Where(i => jobs[i].act == "claw").MaxBy(i => got[i].claw); T.Check("its claws come down on the other one", got[w].claw < 0.1f, $"{got[w].claw:F2} R at worst (R {jobs[w].r}, look {jobs[w].look}, {got[w].how})"); w = Enumerable.Range(0, jobs.Length).Where(i => jobs[i].act == "claw").MaxBy(i => got[i].deepest); T.Check("and the rest of it stays out of the other one", got[w].deepest < 0.2f, $"{got[w].deepest:F2} R deep at worst (R {jobs[w].r})"); }
        { var ape = Enumerable.Range(0, jobs.Length).Where(i => jobs[i].act is "hook" or "slam" or "punch").ToArray(); int w = ape.MaxBy(i => got[i].claw); T.Check("the fists of GORMAUL and FERROX land on the other one while the rules strike", got[w].claw < 0.1f, $"{got[w].claw:F2} R at worst ({jobs[w].act}, R {jobs[w].r}, {got[w].how})"); w = ape.MaxBy(i => got[i].deepest); T.Check("and neither body goes far into the other, from the strike on, heads counted", got[w].deepest < 0.25f, $"{got[w].deepest:F2} R deep at worst ({jobs[w].act}, R {jobs[w].r})"); }
        static float Size(string act) => act is "hook" or "slam" or "punch" ? 2 : 8; Mover.FightClips = false; float sums = 0, plain = 0; try { var flat = new float[acts.Length]; Parallel.For(0, acts.Length, k => flat[k] = Run(acts[k], Size(acts[k]), plain: true).sum); for (int k = 0; k < acts.Length; k++) { plain += flat[k]; for (int i = 0; i < jobs.Length; i++) if (jobs[i] == (acts[k], Size(acts[k]), 1u)) sums += got[i].sum; } } finally { Mover.FightClips = true; } T.Check("the rules do not know of the clips", sums == plain, $"{sums} and {plain}");
    }
}
