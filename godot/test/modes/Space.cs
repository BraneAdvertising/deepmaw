using System; using System.Collections.Generic; using System.Linq; using System.Text; using Deepmaw.Core; using Deepmaw.Core.Modes; using Deepmaw.Core.Combat;
/// <summary>The solar system in Free Play, from the last steps on the Earth: "space [n] [skill]" on the command line.</summary>
static class Space
{
    public static World Start(uint seed, float r, out Match g) { var s = Setup.Free(seed); s.StartR = r; var w = new World(new MatchSetup { Seed = seed, Rules = s }); Populate.Town(w); w.Isles = new Isles(w, s.Far); w.Systems.RemoveAll(q => q.GetType().Name == "SeaLife"); g = w.Match = new Match(w, s, new Brawl(), w.Town); return w; }
    static bool Solar(Orb o) => o.Kind != OrbKind.Earth && MathF.Sqrt(o.X * o.X + o.Z * o.Z) < Skies.Reach4;
    public static string Census(uint seed) { var w = Start(seed, 1.25e6f, out _); var l = w.Isles.Skies.Orbs.Where(Solar).ToList(); return $"seed {seed}: " + string.Join(", ", l.GroupBy(o => o.Kind).OrderBy(k => k.Key).Select(k => $"{k.Count()} {k.Key}")) + $"; planets that are no planet of ours {l.Count(o => o.Kind == OrbKind.Planet && o.Form > 7)}; mass of all {l.Sum(o => (double)w.Food.Mass[o.Food]) / Growth.MassOf(Skies.U4):F0}"; }
    public static string Run(uint seed, float skill)
    {
        var w = Start(seed, 1.25e6f, out var g); var p = new Pilot(g, skill, seed); var h = g.Hero; float u = Skies.U4, next = 2; var b = new StringBuilder($"seed {seed}:"); var sky = w.Isles.Skies; var named = Enumerable.Range(0, Skies.NamedTo).ToList(); float last = 0, wait = 0; int had = 0;
        while (g.Ending == Ending.None && w.Time < 1500 && h.R < Ladder.Stages[5].From) { p.Step(w); w.Step(); w.Events.Clear(); if (h.Eaten != had) { had = h.Eaten; last = w.Time; } wait = MathF.Max(wait, w.Time - last); foreach (int n in named.ToArray()) if (!w.Food.Alive[sky.Orbs[n].Food]) { named.Remove(n); b.Append($" [{Skies.NameOf(sky.Orbs[n])} {h.R / u:F1}]"); } if (h.R > next * u) { b.Append($" {next:F1}u {w.Time:F0}s"); next *= 1.6f; } }
        return b.Append($" | {g.Ending} at {h.R / u:F1}u after {w.Time:F0} s, longest wait {wait:F0} s, not eaten: {string.Join(" ", named.Select(n => Skies.NameOf(sky.Orbs[n])))}").ToString();
    }
    static readonly string[] Names = { "dive", "jump", "dash", "stomp", "sweep", "ray", "atomic", "run", "dive and jump", "bite" };
    static void Press(Monster m, int key, bool first)
    {
        m.In = default; m.In.MoveX = 1; switch (key) { case 0: m.In.Down = true; break; case 1: m.In.Jump = true; break; case 2: m.In.Dash = first; break; case 3: m.In.Stomp = first; break; case 4: m.In.Sweep = first; break; case 5: m.In.Breath = true; break; case 6: m.In.Atomic = first; break; case 7: m.In.Run = true; break; case 8: m.In.Down = m.In.Jump = true; break; default: m.In.Bite = true; break; }
    }
    /// <summary>Every key for four seconds, then nothing for four, on the Earth, while it is left, and beyond. Returns what was wrong.</summary>
    public static string Keys(out string told)
    {
        var bad = new StringBuilder(); float most = 0, jolt = 0; foreach (float r in new[] { 9e5f, 1.29e6f, 1.35e6f, 3e6f, 1.2e7f, 6e7f, 3e8f }) for (int key = 0; key < Names.Length; key++)
            {
                var w = Start(3, r, out var g); foreach (var q in g.Minds) q.M.Alive = false; var m = g.Hero; for (int p = 0; p < 5; p++) m.Powers.SetLevel((Power)p, 3);
                for (int i = 0; i < 30; i++) { m.In = default; w.Step(); w.Events.Clear(); } string at = $"{Names[key]} at R {r:E1}";
                for (int i = 0; i < 480; i++)
                {
                    if (i < 240) Press(m, key, i == 0); else { m.In = default; m.In.MoveX = 1; } if (i == 100 && r == 1.29e6f) { m.R = 1.31e6f; m.Mass = Growth.MassOf(m.R); /* the Earth is let go with the key held */ }
                    float y = m.Y; bool was = m.Space; w.Step(); foreach (var e in w.Events) if (e.Actor == m.Id && (m.Space ? e.Kind is EventKind.Splash or EventKind.Jump or EventKind.Land : e.Kind == EventKind.Splash && r > 1e6f)) { bad.Append($" {e.Kind} by {at};"); break; } w.Events.Clear();
                    if (!m.Space) continue; most = MathF.Max(most, MathF.Abs(m.Y) / m.R); if (was) jolt = MathF.Max(jolt, MathF.Abs(m.Y - y) / m.R); if (m.Hidden || m.Air || !float.IsFinite(m.X + m.Y + m.Z)) { bad.Append($" hidden or in the air: {at};"); break; }
                }
                if (m.Space && MathF.Abs(m.Y) > 0.15f * m.R) bad.Append($" does not come back: {at}, {m.Y / m.R:F2} R;"); if (r > 1.28e6f && !m.Space) bad.Append($" never left the Earth: {at};");
            }
        told = $"at most {most:F2} R from the plane, {jolt:F3} R in a step"; if (most > 1.05f * Monster.FloatMost) bad.Append(" too far;"); if (jolt > 0.06f) bad.Append(" too fast;"); return bad.ToString();
    }
}
