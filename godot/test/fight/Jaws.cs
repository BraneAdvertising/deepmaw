using System; using System.Collections.Generic; using System.Linq; using System.Threading.Tasks; using Deepmaw.Core; using Deepmaw.Core.Combat; using Deepmaw.Core.Modes; using Deepmaw.Core.Play;
/// <summary>Whole matches of the test player of the play lane (core/Play/HumanPilot.cs): how often is the hero seized, standing or lying beaten, and how often does it get away? `-- jaws 48 [free]`</summary>
static class Jaws
{
    public static (int stood, int stoodOut, int lay, int layOut, int asked, int won, int matches, float ahead) Of(int n, bool free, Level level = Level.Normal, bool taps = true)
    {
        int stood = 0, stoodOut = 0, lay = 0, layOut = 0, asked = 0, won = 0; var ahead = new List<float>();
        Parallel.For(1, n + 1, new ParallelOptions { MaxDegreeOfParallelism = 4 }, i =>
        {
            uint seed = (uint)i; var s = free ? Setup.Free(seed, 3, level) : Setup.Duel(seed, (Species)(seed % 4), level); var w = new World(new MatchSetup { Seed = seed, StartR = s.StartR, Rules = s }); Populate.Town(w); var b = new Brawl(); var g = w.Match = new Match(w, s, b, w.Town);
            var p = new HumanPilot(g, seed); var r = new Random(i); var P = g.Hero; bool down = false, held = false; float next = 0, freeAt = -9; int by = -1;
            while (g.Ending == Ending.None && w.Time < 900)
            {
                p.Step(w); /* that player lets go of the keys while it lies; a person taps when the screen says so */
                if (taps && b.Held(P.Id) && b.Down(P.Id)) { if (!held) { held = true; next = w.Time + 0.3f + 0.3f * r.NextSingle(); } if (w.Time >= next) { P.In.Bite = true; next = w.Time + 0.14f + 0.1f * r.NextSingle(); } } else held = false;
                w.Step(); lock (ahead) foreach (var e in w.Events)
                {
                    if (e.Kind == EventKind.Seize && e.Target == P.Id) { down = b.Down(P.Id); by = e.Actor; if (b[P.Id].Hope(b[by].Hold)) asked++; if (down) lay++; else stood++; }
                    if (e.Kind == EventKind.Free && e.Actor == P.Id && e.Target == by && by >= 0) { if (down) layOut++; else stoodOut++; freeAt = w.Time; }
                }
                w.Events.Clear(); if (freeAt > 0 && w.Time > freeAt + 2 && by >= 0) { var o = w.Monsters[by]; lock (ahead) ahead.Add(MathF.Sqrt((o.X - P.X) * (o.X - P.X) + (o.Z - P.Z) * (o.Z - P.Z)) / o.R); freeAt = -9; by = -1; }
            }
            if (g.Ending == Ending.Won) lock (ahead) won++; lock (ahead) if (!free) { Heads.Add(b.Head(1)); Wins.Add((w.Monsters[1].Species, g.Ending == Ending.Won)); }
        });
        ahead.Sort(); return (stood, stoodOut, lay, layOut, asked, won, n, ahead.Count == 0 ? 0 : ahead[ahead.Count / 2]);
    }
    /// <summary>One level as the play lane wrote the player, with what one sees of the rival's wit. `-- level 80 Hard`</summary>
    public static void One(Level l, int n)
    {
        Heads.Clear(); Wins.Clear(); var a = Of(n, false, l, false); float p = a.won / (float)n; int S(Func<Deepmaw.Core.Ai.Duelist, int> f) => Heads.Sum(f); int r = Math.Max(1, S(h => h.Rushes)); string by = string.Join(", ", Wins.GroupBy(x => x.s).OrderBy(x => x.Key).Select(x => $"{x.Key} {100 * x.Count(y => y.won) / x.Count()}"));
        Console.WriteLine($"{l,-7} won {p:P1} +- {MathF.Sqrt(p * (1 - p) / n):P1} (against {by}); openings used {S(h => h.Punished) / (float)Math.Max(1, S(h => h.Openings)):P0}, of its attacks too early {S(h => h.Early) / (float)r:P0}, waits before a guard {S(h => h.Waited) / (float)r:P1}, runs into one {S(h => h.IntoGuard) / (float)r:P1}, attacks {r / (float)n:F0} a duel");
    }
    static readonly List<Deepmaw.Core.Ai.Duelist> Heads = new(); static readonly List<(Species s, bool won)> Wins = new();
    /// <summary>Duels in the town on every level, with the player as the play lane wrote it (nothing pressed while it lies) and with taps. `-- levels 80`</summary>
    public static void Levels(int n) { foreach (Level l in Enum.GetValues<Level>()) { var a = Of(n, false, l, false); var b = Of(n, false, l); float p = a.won / (float)n, q = b.won / (float)n; Console.WriteLine($"{l,-7} won {p:P0} as written, {q:P0} with taps while it lies (one standard error {MathF.Sqrt(p * (1 - p) / n):P0})"); } }
    public static void Print(int n, bool free) { var r = Of(n, free); Console.WriteLine($"{r.matches} {(free ? "Free Play" : "duels")}, {r.won} won: seized standing {r.stood}, got away {r.stoodOut}; seized lying {r.lay}, got away {r.layOut}; the screen asked for taps {r.asked} times; two seconds after, {r.ahead:F1} radii of the eater between them"); }
}
