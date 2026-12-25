using System; using Deepmaw.Core; using Deepmaw.Core.Modes; using Deepmaw.Core.Play; using static Deepmaw.Tests.T;
namespace Deepmaw.Tests;

/// <summary>The sign that leads to food or to what a goal asks for (core/Play/Lead.cs).</summary>
static class LeadChecks
{
    public static void Run()
    {
        var w = new World(7); Populate.Town(w); int good = 0, houses = 0, n = 0; var lead = new Lead();
        foreach (float r in new[] { 0.6f, 1.2f, 3, 6, 9, 14 }) for (int k = 0; k < 4; k++)
            {
                float th = 0.4f + k * 1.57f, d = w.Island.CoastAt(th) - 12; var m = new Monster(Species.Deepmaw, MathF.Cos(th) * d, MathF.Sin(th) * d, r); n++;
                if (!lead.Find(w, m, out float x, out float z)) continue; float mass = 0, wide = MathF.Max(40, 7 * r); for (int i = 0; i < w.Food.Count; i++) if (w.Food.Alive[i] && w.Food.Size[i] < m.MaxFood && MathF.Abs(w.Food.X[i] - x) < wide && MathF.Abs(w.Food.Z[i] - z) < wide) mass += w.Food.Mass[i];
                foreach (var b in w.Town.Buildings) if (MathF.Abs(b.X - x) < wide && MathF.Abs(b.Z - z) < wide) { houses++; break; }
                if (r >= Breaking.BiteR || mass > 0.05f * m.Mass) good++;
            }
        Check("lead: from every coast and at every size there is a place with food", good == n, $"{good} of {n}, {houses} at houses");
        {
            var v = Make(3, 1); var m = v.Monsters[0]; for (int i = 0; i < 60 * 30 && !lead.On; i++) { v.Step(); lead.Step(v, m); v.Events.Clear(); } bool stood = lead.On; float t = v.Time;
            float lx = lead.X, lz = lead.Z; if (stood) { m.X = m.PrevX = lx; m.Z = m.PrevZ = lz; for (int i = 0; i < 90; i++) { v.Step(); lead.Step(v, m); v.Events.Clear(); } } Check("lead: who stands still is shown a place, and the sign goes when it is reached", stood && t > 15 && !lead.On, $"after {t:F0} s");
            { var q = Make(3, 1); var h = q.Monsters[0]; var slow = new Lead(); for (int i = 0; i < 60 * 27; i++) { q.Step(); q.Events.Clear(); if (i % 150 == 0) slow.Step(q, h); } Check("lead: with a picture every two and a half seconds it comes as well", slow.On, ""); }
            lead.Reset(); var u = Make(4, 1); bool shown = false; var e = u.Monsters[0]; for (int i = 0; i < 60 * 40; i++) { u.Step(); e.Gain(e.Mass * 0.02f / 60); lead.Step(u, e); shown |= lead.On; u.Events.Clear(); } Check("lead: who grows is left alone", !shown, "");
        }
        {
            var v = new World(5); Scatter.Fill(v); v.Isles = new Isles(v, true); int there = 0, all = 0; string words = ""; for (float r = 20; r < 4e8f; r *= 3)
            {
                var m = v.Monsters.Count > 0 ? v.Monsters[0] : v.Add(new Monster(Species.Deepmaw, 300, 0, r) { IsPlayer = true }); m.R = m.PrevR = m.PeakR = r; m.Mass = Growth.MassOf(r); m.Stomach = 0; v.Step(); v.Events.Clear(); lead.Reset(); all++; bool on = false; for (int i = 0; i < 60 * 25 && !on; i++) { m.R = m.PrevR = r; m.Mass = Growth.MassOf(r); m.Stomach = 0; v.Step(); v.Events.Clear(); lead.Step(v, m); on = lead.On; }
                bool space = v.Isles.Skies.Out; if (on && lead.What.Length > 0 && (!space || lead.What is "Asteroids" or "Moons" or "Planets" or "Stars" or "The Sun" or "Star clusters" or "Nebulae" or "Galaxies" or "The Earth" or "A black hole")) there++; words += $"{r:0} {(on ? lead.What : "nothing")}, ";
            }
            {   /* jumps from size to size: the sign follows at once, to something one can see and swallow */
                var q = new World(5); Scatter.Fill(q); q.Isles = new Isles(q, true); var h = q.Add(new Monster(Species.Deepmaw, 3000, 0, 30) { IsPlayer = true }); var sign = new Lead(); string bad = "", told = ""; foreach (float r in new[] { 53f, 700, 1.9e4f, 1.05e5f, 53 }) { h.R = h.PrevR = h.PeakR = r; h.Mass = Growth.MassOf(r); bool on = sign.Outward(q, h); float s = 0; for (int i = 0; i < q.Food.Count; i++) if (q.Food.Alive[i] && q.Food.X[i] == sign.X && q.Food.Z[i] == sign.Z) s = q.Food.Size[i]; if (on && (!sign.Isle || s < Lead.Seen * r || s > h.MaxFood)) bad += $"{r}: {s}; "; if (!on && r < 1e5f) bad += $"{r}: none; "; told += $"R {r}: {(on ? $"{sign.What}, {s / r:0.00} R, {MathF.Sqrt((sign.X - h.X) * (sign.X - h.X) + (sign.Z - h.Z) * (sign.Z - h.Z)) / r:0} R away" : "nothing")}; "; }
                Check("lead: after a jump in size the sign points at an island one can see", bad == "", bad + told);
            }
            Check("lead: from the town to the galaxies there is always a next place", there == all, words);
        }
        {
            var m = new Monster(Species.Deepmaw, 0, 0, 2); bool any = Lead.Nearest(w, m, k => k == (int)FoodKind.Person, out float x, out float z); float best = 1e9f; for (int i = 0; i < w.Food.Count; i++) if (w.Food.Alive[i] && w.Food.Kind[i] == (byte)FoodKind.Person) best = MathF.Min(best, MathF.Sqrt(w.Food.X[i] * w.Food.X[i] + w.Food.Z[i] * w.Food.Z[i]));
            Check("lead: the nearest thing a goal counts", any && MathF.Abs(MathF.Sqrt(x * x + z * z) - best) < 0.01f && !Lead.Nearest(w, m, _ => false, out _, out _), $"{best:F0} m");
            var clock = System.Diagnostics.Stopwatch.StartNew(); for (int i = 0; i < 20; i++) lead.Find(w, m, out _, out _); Check("lead: a look over the whole island is short", clock.Elapsed.TotalMilliseconds / 20 < 8, $"{clock.Elapsed.TotalMilliseconds / 20:F2} ms, once in ten seconds");
        }
    }
}
