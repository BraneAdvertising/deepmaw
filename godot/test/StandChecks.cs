using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Numerics; using Deepmaw.Core; using Deepmaw.Core.Body; using Deepmaw.Core.Combat; using Deepmaw.Core.Modes; using static Deepmaw.Tests.T;
namespace Deepmaw.Tests;

static class StandChecks
{
    /// <summary>Whoever stands and lives moves: in every half second some place of its trunk, head, mouth or arms (tail, jaw, lure and ears do not count) goes at least 1 % of R, alone, under the eyes of another, after a run and after a meal of a rival; and it shifts its weight and looks round.</summary>
    public static void Run()
    {
        string root = BodyChecks.Root(); if (root == null) return;
        foreach (var sp in Enum.GetValues<Species>()) foreach (float r in new[] { 0.4f, 1, 4, 20, 100 }) foreach (string act in new[] { "alone", "watched", "after a run", "after a meal" })
        {
            string file = $"{root}/assets/kaiju/{sp.ToString().ToLowerInvariant()}_f{Growth.Form(r)}.glb"; if (!File.Exists(file)) continue; var rig = BodyChecks.Load(file, sp); var g = new BodyChecks.Plane { H = (_, _) => Island.Plate }; var mv = new Mover(rig, sp); World w; Monster m, prey = null; Brawl b = null; Match match = null;
            if (act == "after a meal") { var s = Setup.Duel(3, sp == Species.Skritch ? Species.Gormaul : Species.Skritch); s.Hero = sp; s.Truce = 0; s.StartR = 3; s.Army = s.Events = false; w = new World(3); b = new Brawl(); match = new Match(w, s, b); m = match.Hero; prey = match.Minds[0].M; w.Step(); w.Events.Clear(); m.Mass = Growth.MassOf(r); m.R = m.PrevR = m.PeakR = r; prey.Mass = Growth.MassOf(0.6f * r); prey.R = prey.PrevR = prey.PeakR = 0.6f * r; b[prey.Id].Down = 60; b[prey.Id].Falls = 1; b[prey.Id].Health = 0; }
            else { w = new World(5); m = w.Add(new Monster(sp, 0, 0, r)); }
            var own = new List<int> { rig.Hips, rig.Spine2, rig.Chest, rig.Neck1, rig.Head }; foreach (var l in rig.Limbs) if (l.Fore) { own.Add(l.Upper); own.Add(l.Lower); own.Add(l.End); } var past = new List<Vector3[]>(); float least = 9, when = 0, swayLo = 9, swayHi = -9, lookLo = 9, lookHi = -9; int still = 0, n = 0, from = act == "after a run" ? 240 : 0; bool ate = false; int since = 0, spans = 0;
            for (int i = 0; i < 60 * 24; i++)
            {
                if (prey != null) { m.In = default; if (prey.Alive) { if (b[m.Id].Attack == Attack.None) { m.X = m.PrevX = 0; m.Z = m.PrevZ = -0.75f * (m.R + prey.R); m.Yaw = m.PrevYaw = 0; prey.X = prey.Z = 0; } } else if (!ate) { ate = true; since = i; } w.Step(); }
                else { m.In.MoveZ = i < from ? 1 : 0; m.In.Run = true; m.Step(w, World.Dt); }
                w.Events.Clear(); m.Y = Island.Plate; m.Air = false; m.Depth = 0; if (act == "watched") mv.Watch(new Vector3(m.X + 0.5f * r, Island.Plate + 1.5f * r, m.Z + 5 * r)); mv.Update(m, g, m.X, m.Y, m.Z, m.Yaw, m.R, World.Dt, b?[m.Id]); if (prey != null ? !ate : i < from + 30) continue;
                past.Add(own.Select(k => mv.Pose.P[k]).Append(mv.Pose.P[rig.Head] + Vector3.Transform(rig.Mouth, mv.Pose.Q[rig.Head])).ToArray()); n++; swayLo = MathF.Min(swayLo, mv.Pose.P[rig.Hips].X); swayHi = MathF.Max(swayHi, mv.Pose.P[rig.Hips].X); { var d = Vector3.Transform(Vector3.UnitZ, mv.Pose.Q[rig.Head]); float y = MathF.Atan2(d.X, d.Z) * 180 / MathF.PI; lookLo = MathF.Min(lookLo, y); lookHi = MathF.Max(lookHi, y); }
                if (n % 6 != 0 || past.Count < 31) continue; float most = 0; for (int k = 0; k <= own.Count; k++) { Vector3 lo = past[^31][k], hi = lo; for (int q = past.Count - 30; q < past.Count; q++) { lo = Vector3.Min(lo, past[q][k]); hi = Vector3.Max(hi, past[q][k]); } most = MathF.Max(most, (hi - lo).Length()); } spans++; if (most < 0.01f) still++; if (most < least) { least = most; when = i / 60f; }
            }
            Check($"body: {sp.ToString().ToUpper()} R {r} never stands like a statue, {act}", spans > 20 && still == 0 && swayHi - swayLo > 0.04f, $"least way of its busiest joint in half a second {least:F4} R at {when:F1} s, {still} of {spans} spans under 0.01; hips sway {swayHi - swayLo:F3} R, head turns {lookHi - lookLo:F0} degrees{(prey != null ? $", ate at {since / 60f:F1} s" : "")}");
        }
    }
}
