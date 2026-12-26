using System; using System.Collections.Generic; using System.Linq; using Deepmaw.Core; using Deepmaw.Core.Ai; using Deepmaw.Core.Combat; using Deepmaw.Core.Modes; using Deepmaw.Core.Play;
/// <summary>How long two stand chest to chest without anything happening: `-- still`. Something: one of them is struck, a piece comes off, a blow, a leap or a sweep begins, one is thrown or falls. By what they were in the middle of when it had lasted 1.5 s.</summary>
static class Still
{
    public static (float share, float longest, string by, int parts) Count(float r, int n, bool person = true)
    {
        float near = 0, idle = 0, longest = 0; int parted = 0; var by = new Dictionary<string, int>(); object l = new(); System.Threading.Tasks.Parallel.For(0, n, new System.Threading.Tasks.ParallelOptions { MaxDegreeOfParallelism = 4 }, i =>
        {
            var hero = (Species)(i % 4); var foe = (Species)((i % 4 + 1 + i / 4 % 3) % 4); var s = Setup.Duel((uint)(i + 900), foe, Level.Normal); s.Hero = hero; s.StartR = r; s.Army = false; var w = new World(new MatchSetup { Seed = s.Seed, StartR = r, Rules = s }); Populate.Town(w); var b = new Brawl(); var g = w.Match = new Match(w, s, b, w.Town); var p = new HumanPilot(g, s.Seed); var P = g.Hero; var Q = g.Minds[0].M; string was = ""; float since = 0, a0 = 0, a1 = 0, a2 = 0; int parts = 0; var mine = new Dictionary<string, int>();
            while (g.Ending == Ending.None && w.Time < 300)
            {
                p.Step(w); w.Step(); w.Events.Clear(); var a = b[P.Id]; var v = b[Q.Id]; float d = MathF.Sqrt((P.X - Q.X) * (P.X - Q.X) + (P.Z - Q.Z) * (P.Z - Q.Z)); string now = $"{a.Hurts} {v.Hurts} {a.Torn}{v.Torn} {a.Attack != Attack.None}{v.Attack != Attack.None} {a.SweepT >= 0}{v.SweepT >= 0} {a.DashT > 0}{v.DashT > 0} {a.Flying}{v.Flying} {a.Down > 0}{v.Down > 0} {a.Stomping}{v.Stomping} {a.Beam.Lit}{v.Beam.Lit}";
                if (d > 1.1f * (P.R + Q.R) || a.Down > 0 || v.Down > 0) { since = 0; was = now; continue; } a0 += World.Dt; if (now != was) { since = 0; was = now; continue; } float b0 = since; since += World.Dt; if (since > 1.5f) { a1 += World.Dt; if (b0 <= 1.5f) { string k = a.Lock >= 0 ? "lock" : a.Attack == Attack.Seize || v.Attack == Attack.Seize ? "seize" : a.Phase == Phase.Hold && a.Attack != Attack.None || v.Phase == Phase.Hold && v.Attack != Attack.None ? "hold" : a.Attack != Attack.None ? "own blow" : v.Attack != Attack.None ? "its blow" : $"nothing ({b.Head(Q.Id).Mood})"; mine[k] = mine.GetValueOrDefault(k) + 1; } } a2 = MathF.Max(a2, since);
            }
            parts = b.Head(Q.Id).Parted; lock (l) { near += a0; idle += a1; longest = MathF.Max(longest, a2); parted += parts; foreach (var (k, c) in mine) by[k] = by.GetValueOrDefault(k) + c; }
        });
        return (idle / near, longest, string.Join(", ", by.OrderByDescending(x => x.Value).Select(x => $"{x.Key} {x.Value}")), parted);
    }
    public static void Print() { foreach (float r in new[] { 1f, 8, 20, 100 }) { var q = Count(r, 24); Console.WriteLine($"R {r}: beyond 1.5 s with nothing happening {100 * q.share:F1} % of the time chest to chest, longest {q.longest:F1} s; {q.by}; broke off {q.parts / 24f:F1} a duel"); } }
}
