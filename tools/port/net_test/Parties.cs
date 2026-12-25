#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Deepmaw.Core;
using Deepmaw.Core.Modes;
using Deepmaw.Net;

namespace Deepmaw.NetTest;

/// <summary>Whole matches with every end, over a bad line: lobby, countdown, play, the same result on every PC, and another match.</summary>
public static class Parties
{
    sealed class Table
    {
        public readonly BadLine L = new() { Delay = 0.15, Jitter = 0.03, Loss = 0.03 }; public PartySetup P; public World W; public WorldSim S; public HostSession H; public readonly BadLine.End?[] E = new BadLine.End?[3]; public readonly GuestSession?[] G = new GuestSession?[3]; public readonly WorldSim?[] Q = new WorldSim?[3]; public readonly int[] Began = { -1, -1, -1 }, Ended = { -1, -1, -1 }, News = new int[3]; public int HostBegan = -1, HostEnded = -1; public Func<int, WorldSim, Monster, Command>? Think; public bool[] Yes = new bool[4]; public bool Out;
        public Table(PartySetup p) { P = p.Fit(); W = P.Build(); S = new WorldSim(W, true, null, P); H = new HostSession(L.Host, S, P.Players, 0, Bytes()); Wire(); }
        byte[] Bytes() => P.Write(); void Wire() { S.SeenBy = H.SeenBy; S.Waiting = H.Waiting; }
        public void Come(int k) { E[k] ??= L.Guest(LateWord); Open(k); }
        public bool LateWord = true; public ulong[] Token = { 9, 10, 11 }; public string[] Called = { "Bo", "Cy", "Di" }; public uint[] Home = { 5, 6, 7 };
        void Open(int k) { var late = new Late(); var g = new GuestSession(E[k]!, late, k + 1, Token[k]) { Home = Home[k] }; g.Card(k + 1, Called[k]); G[k] = g; Q[k] = null; g.Welcomed = () => { PartySetup p = PartySetup.Read(g.Match)!; late.Real = Q[k] = new WorldSim(p.Build(), false, null, p) { Own = g.Actor }; }; }
        public void Again() { P.Seed++; W = P.Build(); S = new WorldSim(W, true, null, P); H = new HostSession(H, S, Bytes()); Wire(); HostBegan = HostEnded = -1; Array.Fill(Began, -1); Array.Fill(Ended, -1); }
        PlayerInput In(int seat, WorldSim s, int actor) { if (actor < 0 || actor >= s.World.Monsters.Count) return default; PlayerInput p = s.Frozen || Think == null ? default : WorldSim.Pack(Think(seat, s, s.World.Monsters[actor])); if (Yes[seat]) p.Buttons |= WorldSim.Yes; return p; }
        public void Run(double secs, Func<bool>? until = null)
        {
            for (double end = L.Now + secs; L.Now < end && !(until?.Invoke() ?? false);)
            {
                L.Now += 1 / 60.0; if (!Out) { H.Closed = S.Shut; H.Input = In(0, S, H.ActorOf(0)); H.Step(); W.Events.Clear(); W.Breaking.Blows.Clear(); W.Breaking.Landed.Clear(); if (S.Stage == PartyPhase.Play && HostBegan < 0) HostBegan = H.Tick; if (S.Stage == PartyPhase.Over && HostEnded < 0) HostEnded = H.Tick; }
                for (int k = 0; k < 3; k++)
                {
                    if (G[k] is not { } g) continue; if (Q[k] is { } q && g.State == GuestState.Playing) g.Input = In(k + 1, q, g.Actor); g.Update(1 / 60.0); if (g.State == GuestState.Again) { Open(k); continue; }
                    if (Q[k] is not { } s) continue; if (g.State == GuestState.Playing) { s.Show(g); s.World.Events.Clear(); s.World.Breaking.Blows.Clear(); s.World.Breaking.Landed.Clear(); } else s.HostGone(g.State == GuestState.Ended); if (s.Stage == PartyPhase.Play && Began[k] < 0) Began[k] = (int)Math.Floor(g.ViewTick); if (s.Stage == PartyPhase.Over && Ended[k] < 0) Ended[k] = (int)Math.Floor(g.ViewTick); News[k] = s.Match!.Notices.Count;
                }
            }
        }
        public string Result(WorldSim s) => s.End + ": " + string.Join(", ", s.Standings.Select(q => $"{q.Place}. {(q.Player ? "player" : "rival")} {q.Actor} {q.Species}{(q.Alive ? "" : " out")} R {q.PeakR:0.0} ate {q.Devoured:0} kills {q.Kills} falls {q.Falls}"));
        public IEnumerable<int> Guests => Enumerable.Range(0, 3).Where(k => G[k] != null && Q[k] != null);
    }
    sealed class Late : INetSim
    {
        public WorldSim? Real; ActorState none; public void Step(int t, ReadOnlySpan<PlayerInput> i) { } public int ActorCount => 0; public bool There(int i) => false; public ref ActorState Actor(int i) => ref none; public int Join(int s, int k) => 0; public void Leave(int s) { } public int TakeEvents(Span<WorldEvent> x) => 0; public void Apply(in WorldEvent e) => Real!.Apply(e); public void PredictOwn(ref ActorState s, in PlayerInput p, int t) => Real!.PredictOwn(ref s, p, t); public void Between(ref ActorState a, in ActorState q, double v) => Real!.Between(ref a, q, v); public ushort Presses => 0; public bool Urgent => false; public void Extra(int seat, ref BitWriter w, int bits) { } public void TakeExtra(ref BitReader r, int tick, int now) => Real!.TakeExtra(ref r, tick, now); public int Doubt() => Real!.Doubt(); public void Doubted(int id) { } public void Card(int seat, int species, string name) { }
    }
    static Command To(Monster m, float x, float z, bool run = true) { x -= m.X; z -= m.Z; float d = MathF.Sqrt(x * x + z * z) + 0.01f; return new Command { MoveX = x / d, MoveZ = z / d, Run = run }; }
    /// <summary>goes on after the same prey for three seconds: small animals run, and who takes another one in every step gets none</summary>
    static readonly Dictionary<Monster, (int prey, long until)> after = new();
    static Command Eat(WorldSim s, Monster m) { Food f = s.World.Food; if (after.TryGetValue(m, out var q) && q.prey < f.Count && f.Alive[q.prey] && s.World.Tick < q.until && f.Size[q.prey] <= m.MaxFood) return To(m, f.X[q.prey], f.Z[q.prey]); int e = Near(s, m); if (e < 0) return default; after[m] = (e, s.World.Tick + 180); return To(m, f.X[e], f.Z[e]); }
    static int Near(WorldSim s, Monster m) { Food f = s.World.Food; int prey = -1; float best = 1e9f; for (int i = (int)(s.World.Tick / 300 % 7) /* the same seventh of the things for five seconds, or it turns from one to the next and arrives nowhere */; i < f.Count; i += 7) { if (!f.Alive[i] || f.Hidden[i] || f.Size[i] > m.MaxFood || f.Size[i] < 0.1f * m.R) continue; float d = (f.X[i] - m.X) * (f.X[i] - m.X) + (f.Z[i] - m.Z) * (f.Z[i] - m.Z); if (d < best) { best = d; prey = i; } } return prey; }

    /// <summary>Whole matches over a bad line: 150 to 180 ms each way, 5 % lost, and in the middle nothing at all for five seconds.</summary>
    public static void Long(Action<bool, string, string> ok)
    {
        foreach (var (kind, guests, rivals) in new[] { (PartyKind.Duel, 1, 0), (PartyKind.Feast, 3, 0), (PartyKind.Free, 3, 2), (PartyKind.Last, 3, 2) })
        {
            var t = new Table(new PartySetup { Kind = kind, Players = guests + 1, Rivals = rivals, Length = 90, Truce = 10, StartR = 3 }); t.L.Loss = 0.05; for (int k = 0; k < guests; k++) t.Come(k); t.Run(5, () => t.S.Seated == guests + 1); t.Run(1.5); t.S.Start(); t.Think = (seat, s, m) => Eat(s, m); t.Run(5); foreach (int k in t.Guests) t.G[k]!.LargestShare = 0; int begun = t.Guests.Sum(k => t.G[k]!.Corrections); t.Run(40);
            int before = t.Guests.Sum(k => t.G[k]!.Corrections); double sum0 = t.Guests.Sum(k => t.G[k]!.CorrectionSum); float share0 = t.Guests.Max(k => t.G[k]!.LargestShare); int pic0 = t.Guests.Sum(k => t.G[k]!.Pictures), starved0 = t.Guests.Sum(k => t.G[k]!.Starved);
            t.L.Cut = true; t.Run(5); float quiet = t.Guests.Max(k => t.G[k]!.Silence); t.L.Cut = false; t.Run(3); int hole = t.Guests.Sum(k => t.G[k]!.Corrections) - before; float share1 = t.Guests.Max(k => t.G[k]!.LargestShare); int after = t.Guests.Sum(k => t.G[k]!.Corrections); if (Environment.GetEnvironmentVariable("WHERE") != null) for (int q = 0; q < 12; q++) { int c0 = t.G[0]!.Corrections; double s0 = t.G[0]!.CorrectionSum; t.Run(1); var hm = t.W.Monsters[1]; var gm = t.Q[0]!.World.Monsters[1]; Console.WriteLine($"   {q} corrections {t.G[0]!.Corrections - c0} sum {t.G[0]!.CorrectionSum - s0:0.00} R {hm.R:0.00} {gm.R:0.00} at {hm.X:0.0},{hm.Z:0.0} guest {gm.X:0.0},{gm.Z:0.0} in {hm.In.MoveX:0.0},{hm.In.MoveZ:0.0} missing {t.H.InputTrouble(1)} {t.G[0]!.Clock}"); } t.Run(60, () => t.S.Stage == PartyPhase.Over); t.Run(3); string r = t.Result(t.S); if (Environment.GetEnvironmentVariable("WHERE") != null) { Console.WriteLine($"   host {t.S.Stage} {r}"); foreach (int k in t.Guests) Console.WriteLine($"   guest {k} {t.G[k]!.State} {t.Q[k]!.Stage} {t.Result(t.Q[k]!)} clock {t.G[k]!.Clock}"); } int late = t.Guests.Sum(k => t.G[k]!.Corrections) - after;
            ok(t.S.Stage == PartyPhase.Over && t.Guests.Count() == guests && t.Guests.All(k => t.G[k]!.State == GuestState.Playing && t.Q[k]!.Stage == PartyPhase.Over && t.Result(t.Q[k]!) == r), $"bad line, {kind}, {guests + 1} players: all stay in, the same result on every PC", $"silent for {quiet:0.0} s; for each guest {(before - begun) / 40.0 / guests:0.00} corrections a second before the hole, {hole / (double)guests:0.0} in it and the three seconds after, {late / 40.0 / guests:0.00} a second later; largest {share0:0.00} of the body's radius before, {share1:0.00} with the hole; pictures that had to wait {100.0 * starved0 / Math.Max(1, pic0):0.0} % before");
        }
    }
    public static void Run(Action<bool, string, string> ok)
    {
        Table T(PartySetup p, int guests, string name) { Console.WriteLine($"-- {name}; 150 to 180 ms each way, 3 % lost"); var t = new Table(p); for (int k = 0; k < guests; k++) t.Come(k); t.Run(4, () => t.S.Seated == guests + 1); t.Run(1.5); return t; }
        void Same(Table t, PartyEnd why, string more = "")
        {
            t.Run(3); string r = t.Result(t.S); ok(t.S.End == why && t.S.Standings.Count >= 2 && t.Guests.All(k => t.Result(t.Q[k]!) == r), "it ends the same on every PC" + more, r + (t.Guests.All(k => t.Result(t.Q[k]!) == r) ? "" : "   BUT " + string.Join(" | ", t.Guests.Select(k => t.Result(t.Q[k]!)))));
            ok(t.Guests.All(k => t.Began[k] >= 0 && Math.Abs(t.Began[k] - t.HostBegan) <= 1), "  began at the same step", $"{t.HostBegan} and {string.Join(" ", t.Guests.Select(k => t.Began[k]))}");
        }
        {   // duel by swallowing, then another one
            var t = T(new PartySetup { Kind = PartyKind.Duel, Truce = 2, StartR = 3 }, 1, "duel, the smaller one is swallowed"); ok(t.S.Stage == PartyPhase.Lobby && t.S.Frozen, "nobody moves in the lobby", ""); t.Yes[1] = true; t.Run(1.5); ok(t.S.Roster[1].Yes && t.Q[0]!.Roster[1].Yes && !t.S.Roster[0].Yes, "the lobby shows who is ready, on both PCs", ""); t.Yes[1] = false; ok(t.S.Start(), "start", "");
            t.Think = (seat, s, m) => { Monster o = s.World.Monsters[1 - m.Id]; return seat == 0 ? To(m, o.X, o.Z) with { Bite = s.World.Tick % 40 == 0 } : To(m, o.X, o.Z); }; t.Run(5); Monster big = t.W.Monsters[0]; big.Mass *= 12; big.R = Growth.RadiusOf(big.Mass); t.Run(90, () => t.S.Stage == PartyPhase.Over); Same(t, PartyEnd.Swallowed); ok(t.S.Standings.Count > 0 && t.S.Standings[0].Actor == 0 && t.Ended[0] == t.HostEnded, "  the swallower has won, shown at the same step", $"{t.HostEnded} and {t.Ended[0]}");
            t.Yes[0] = true; t.Run(1); ok(!t.S.AllYes, "one alone gets no rematch", ""); t.Yes[1] = true; t.Run(1.5); ok(t.S.AllYes && t.Q[0]!.AllYes, "both want another one", ""); t.Again(); Array.Clear(t.Yes); t.Run(5); bool lobby = t.S.Seated == 2 && t.S.Stage == PartyPhase.Lobby && t.Q[0] is { Stage: PartyPhase.Lobby }; t.S.Start(); t.Run(6); ok(lobby && t.G[0]!.State == GuestState.Playing && t.Q[0]!.Stage == PartyPhase.Play && t.G[0]!.Seat == 1 && WorldSim.ListOf(t.Q[0]!.World) == WorldSim.ListOf(t.W), "the rematch runs, in a new town, everybody in the old seat", $"seed {t.P.Seed}");
        }
        {
            var t = T(new PartySetup { Kind = PartyKind.Feast, Players = 2 }, 1, "feast for two, one is swallowed"); t.S.Start(); t.Run(6); Monster a = t.W.Monsters[1], b = t.W.Monsters[0]; a.Mass *= 60; a.R = Growth.RadiusOf(a.Mass); for (int i = 0; i < 900 && b.Alive; i++) { b.X = a.X + MathF.Sin(a.Yaw) * a.R; b.Z = a.Z + MathF.Cos(a.Yaw) * a.R; t.Run(1 / 60.0); } t.Run(3); Same(t, PartyEnd.LastStanding, ": the host is swallowed, the guest has won"); ok(t.S.Standings[0].Actor == 1, "  who is left is first", "");
        }
        { var t = T(new PartySetup { Kind = PartyKind.Duel, Length = 12, Truce = 60 }, 1, "duel by the clock"); t.S.Start(); double crab = 0; int crabs = 0; t.Think = (seat, s, m) => { if (seat != 1) return default; Food mine = s.World.Food, his = t.W.Food; for (int i = 0; i < mine.Count; i++) if (mine.Kind[i] == (byte)FoodKind.Animal && mine.Alive[i] && his.Alive[i] && MathF.Abs(his.X[i] - m.X) + MathF.Abs(his.Z[i] - m.Z) < 10) { crab += Math.Sqrt(Math.Pow(mine.X[i] - his.X[i], 2) + Math.Pow(mine.Z[i] - his.Z[i], 2)); crabs++; } return Eat(s, m); }; t.Run(30, () => t.S.Stage == PartyPhase.Over); Same(t, PartyEnd.Time); ok(t.S.Standings[0].Actor == 1, "  the bigger one has won", $"ate {t.S.Standings[0].Eaten}"); ok(crabs > 100 && crab / crabs < 0.6, "  the crabs run on the guest as on the host", $"{crab / Math.Max(1, crabs):0.00} m apart on average, the guest's clock is ahead; meals {t.Q[0]!.MealsRight} right, {t.Q[0]!.MealsWrong} given back"); float left = t.S.Match!.Left, seen = t.Q[0]!.Match!.Left; ok(Math.Abs(left - seen) < 0.1f, "  same clock", $"{left:0.00} {seen:0.00}"); }
        {
            var t = T(new PartySetup { Kind = PartyKind.Free, Rivals = 2, Players = 4, Length = 60, Truce = 3, StartR = 4 }, 3, "free play, three guests, two rivals, one is swallowed"); t.S.Start(); t.Think = (seat, s, m) => Eat(s, m); t.Run(10); ok(t.W.Monsters.Count == 6 && t.Guests.All(k => t.Q[k]!.World.Monsters.Count(m => m.Alive) == 6), "six monsters on every PC", "");
            Monster a = t.W.Monsters[0], b = t.W.Monsters[2]; a.Mass *= 60; a.R = Growth.RadiusOf(a.Mass); b.X = b.PrevX = a.X + MathF.Sin(a.Yaw) * a.R; b.Z = b.PrevZ = a.Z + MathF.Cos(a.Yaw) * a.R; for (int i = 0; i < 600 && b.Alive; i++) { b.X = a.X + MathF.Sin(a.Yaw) * a.R; b.Z = a.Z + MathF.Cos(a.Yaw) * a.R; t.Run(1 / 60.0); } bool dead = !b.Alive; t.Run(9); ok(dead && !b.Alive && t.S.Stage == PartyPhase.Play && t.S.BackIn(2) < 0 && t.Guests.All(k => !t.Q[k]!.World.Monsters[2].Alive && t.Q[k]!.BackIn(2) < 0) && t.G[1]!.State == GuestState.Playing, "swallowed: out for good and watching, as in the web version, on every PC", "");
            t.Run(90, () => t.S.Stage == PartyPhase.Over); Same(t, PartyEnd.Time, ", order by what was eaten"); ok(t.S.Standings.Zip(t.S.Standings.Skip(1)).All(q => q.First.Alive && !q.Second.Alive || q.First.Alive == q.Second.Alive && (!q.First.Alive || q.First.Devoured >= q.Second.Devoured)), "  the order is right", ""); ok(t.News.All(n => n > 0), "  news reached the guests", string.Join(" ", t.News) + " of " + t.S.Match!.Notices.Count);
        }
        { var t = T(new PartySetup { Kind = PartyKind.Feast, Players = 2 }, 1, "feast until enough is eaten"); t.S.Start(); t.Think = (seat, s, m) => Eat(s, m); t.Run(8); t.Come(1); t.Run(3); ok(t.G[1]!.State == GuestState.Refused, "a third is refused at a table for two", t.G[1]!.State + " " + t.G[1]!.Why); t.G[1] = null; Food f = t.W.Food; for (int i = 0; i < f.Count; i++) if (f.Alive[i] && (i * 7919L) % 100 < 85) f.Remove(i); t.W.Breaking.Wrecked = 1e9; t.Run(8, () => t.S.Stage == PartyPhase.Over); Same(t, PartyEnd.Eaten); ok(Math.Abs(t.S.Match!.Devoured - t.Q[0]!.Match!.Devoured) < 0.002f, "  same share", $"{t.S.Match.Devoured:0.000} {t.Q[0]!.Match!.Devoured:0.000}"); }
        {
            var t = T(new PartySetup { Kind = PartyKind.Last, Players = 3, Truce = 2, StartR = 4 }, 2, "last one standing, three players"); t.S.Start(); t.Run(6); t.Come(2); t.Run(3); ok(t.G[2]!.State == GuestState.Refused, "nobody new while it runs", t.G[2]!.Why.ToString()); t.G[2] = null; void Kill(int who) { Monster a = t.W.Monsters[0], b = t.W.Monsters[who]; a.Mass = MathF.Max(a.Mass, 60 * b.Mass); a.R = Growth.RadiusOf(a.Mass); for (int i = 0; i < 900 && b.Alive; i++) { b.X = a.X + MathF.Sin(a.Yaw) * a.R; b.Z = a.Z + MathF.Cos(a.Yaw) * a.R; t.Run(1 / 60.0); } }
            Kill(2); t.Run(7); ok(t.S.Stage == PartyPhase.Play && !t.W.Monsters[2].Alive && t.S.BackIn(2) < 0 && t.Q[1]!.BackIn(2) < 0 && t.G[1]!.State == GuestState.Playing, "who is out stays out and goes on watching", ""); Kill(1); t.Run(3); Same(t, PartyEnd.LastStanding); ok(string.Join(" ", t.S.Standings.Select(q => q.Actor)) == "0 1 2", "  the later out, the better", string.Join(" ", t.S.Standings.Select(q => q.Actor)));
        }
        { var t = T(new PartySetup { Kind = PartyKind.Feast, Players = 3 }, 2, "the host goes home"); t.S.Start(); t.Think = (seat, s, m) => Eat(s, m); t.Run(15); t.S.Finish(PartyEnd.HostLeft); t.H.Step(); t.H.Close(); string r = t.Result(t.S); t.Out = true; t.Run(3); ok(t.S.Standings.Count == 3 && t.Guests.All(k => t.Q[k]!.Stage == PartyPhase.Over && t.Result(t.Q[k]!) == r), "everybody has the result", r); }
        { var t = T(new PartySetup { Kind = PartyKind.Feast, Players = 2 }, 1, "the host's PC goes off"); t.S.Start(); t.Run(8); t.Out = true; t.Run(19); ok(t.Q[0]!.Stage == PartyPhase.Over && t.Q[0]!.End == PartyEnd.LineLost && t.Q[0]!.Standings.Count == 2, "the guest has a result of what it knew", t.Result(t.Q[0]!)); }
        { var t = T(new PartySetup { Kind = PartyKind.Duel }, 1, "the other one goes home"); t.S.Start(); t.Run(8); t.G[0]!.Bye(); t.Run(2); ok(t.S.Stage == PartyPhase.Over && t.S.End == PartyEnd.PlayersLeft && t.S.Standings[0].Actor == 0, "who stays has won", t.Result(t.S)); }
        {
            var t = T(new PartySetup { Kind = PartyKind.Duel }, 1, "the friend's PC still loads"); t.S.Loading = t.H.Loading; t.G[0]!.Busy = true; t.E[0]!.Vanish(); t.G[0] = null; t.Run(2); t.E[0] = null; t.Come(0); t.G[0]!.Busy = true; t.Run(20); bool held = !t.S.Start() && t.S.AnyLoading && t.S.Stage == PartyPhase.Lobby; t.G[0]!.Busy = false; t.Run(1); bool goes = t.S.Start(); t.Run(1.5); double a0 = t.S.StartsIn, b0 = t.Q[0]!.StartsIn; t.Run(3); ok(held && goes, "the host cannot begin before the friend has loaded", ""); ok(Math.Abs(a0 - b0) < 0.4 && t.S.Stage == PartyPhase.Play && t.Q[0]!.Stage == PartyPhase.Play, "  then both start together", $"{a0:0.0} and {b0:0.0} s to go");
        }
        foreach (var (how, away, token) in new[] { ("the line was away for 50 s", 50, 9ul), ("the game was started anew after 40 s", 40, 777ul) })
        {
            var t = T(new PartySetup { Kind = PartyKind.Duel }, 1, how); t.S.Start(); t.Run(6); Monster m = t.W.Monsters[1]; m.R = m.PeakR = 9; m.Mass = Growth.MassOf(9); m.Powers.SetLevel(Power.Ray, 3); t.Run(2); t.E[0]!.Vanish(); t.G[0] = null; t.Run(away); float x = m.X, z = m.Z, r = m.R; bool kept = m.Alive && t.S.Stage == PartyPhase.Play;
            t.Called[1] = "Eve"; t.Come(1); t.Run(4); bool out1 = t.G[1]!.State == GuestState.Refused; t.G[1] = null; t.E[1] = null; t.Token[0] = token; t.Home[0] = 88; /* by name here */ t.E[0] = null; t.Come(0); t.Run(4); var q = t.Q[0]; Monster? own = q != null && t.G[0]!.Actor == 1 ? q.World.Monsters[1] : null; ok(kept && out1 && own is { Alive: true } && t.G[0]!.State == GuestState.Playing && MathF.Abs(own.R - r) < 0.3f && MathF.Abs(own.X - x) + MathF.Abs(own.Z - z) < 1 && own.Powers.Level(Power.Ray) == 3 && t.S.Stage == PartyPhase.Play, "  it takes its own monster again, a stranger did not get it", $"kept {kept}, stranger refused {out1}, R {own?.R:0.0} of {r:0.0}, {(own == null ? -1 : MathF.Abs(own.X - x) + MathF.Abs(own.Z - z)):0.0} m from where it stood, Ray {own?.Powers.Level(Power.Ray)}");
        }
        foreach (double away in new[] { 3.0, 20, 50 })
        {
            var t = T(new PartySetup { Kind = PartyKind.Feast, Players = 4 }, 2, $"the program is killed and started anew after {away} s, by one who never typed a name"); t.S.Start(); t.Run(6); int me = t.G[0]!.Actor; Monster m = t.W.Monsters[me]; m.R = m.PeakR = 5; m.Mass = Growth.MassOf(5); t.Run(2);
            t.E[0]!.Vanish(); t.G[0] = null; t.Run(away); t.E[0] = null; t.Called[0] = ""; t.Token[0] = 4321; t.Come(0); t.Run(4); ok(t.G[0]!.State == GuestState.Playing && t.G[0]!.Actor == me && t.W.Monsters.Count == 3 && m.Alive && MathF.Abs(m.R - 5) < 0.3f, "  its own monster again, no second one", $"actor {t.G[0]!.Actor} of {t.W.Monsters.Count}, R {m.R:0.0}");
        }
        {
            var t = T(new PartySetup { Kind = PartyKind.Feast, Players = 3 }, 2, "a friend goes for more than a minute and comes again"); t.S.Start(); t.Run(6); int me = t.G[0]!.Actor; Monster m = t.W.Monsters[me]; t.E[0]!.Vanish(); t.G[0] = null; t.Run(85); bool gone = !m.Alive && t.S.Stage == PartyPhase.Play; t.E[0] = null; t.Come(0); t.Run(4); ok(gone && t.G[0]!.State == GuestState.Playing && t.G[0]!.Actor == me && m.Alive && t.S.BackIn(me) == 0 && t.Q[0]!.World.Monsters[me].Alive, "its place had run out: it begins anew, small, and plays", $"gone {gone}, alive {m.Alive}");
            Monster a = t.W.Monsters[0]; a.Mass *= 60; a.R = Growth.RadiusOf(a.Mass); for (int i = 0; i < 900 && m.Alive; i++) { m.X = a.X + MathF.Sin(a.Yaw) * a.R; m.Z = a.Z + MathF.Cos(a.Yaw) * a.R; t.Run(1 / 60.0); } t.E[0]!.Vanish(); t.G[0] = null; t.Run(85); t.E[0] = null; t.Come(0); t.Run(4); ok(!m.Alive && t.S.BackIn(me) < 0 && t.S.Stage == PartyPhase.Play, "swallowed, gone and come again: still out", $"alive {m.Alive}, {t.S.Stage}");
        }
        { var t = T(new PartySetup { Kind = PartyKind.Duel }, 1, "a line cut for twenty seconds"); t.S.Start(); t.Run(8); t.E[0]!.Vanish(); t.G[0] = null; t.Run(20); bool waits = t.S.Stage == PartyPhase.Play && t.S.Roster[1].Waiting; t.E[0] = null; t.Come(0); t.Run(4); ok(waits && t.S.Stage == PartyPhase.Play && t.Q[0]!.Stage == PartyPhase.Play && t.G[0]!.Actor == 1, "the match waits, who returns plays on", $"clock {t.S.Match!.Elapsed:0.0} and {t.Q[0]!.Match!.Elapsed:0.0} s"); }
    }
}
