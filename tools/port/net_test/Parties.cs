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
        public void Come(int k) { E[k] ??= L.Guest(); Open(k); }
        void Open(int k) { var late = new Late(); var g = new GuestSession(E[k]!, late, k + 1, (ulong)k + 9); G[k] = g; Q[k] = null; g.Welcomed = () => { PartySetup p = PartySetup.Read(g.Match)!; late.Real = Q[k] = new WorldSim(p.Build(), false, null, p) { Own = g.Actor }; }; }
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
        { var t = T(new PartySetup { Kind = PartyKind.Duel, Length = 12, Truce = 60 }, 1, "duel by the clock"); t.S.Start(); double crab = 0; int crabs = 0; t.Think = (seat, s, m) => { if (seat != 1) return default; Food mine = s.World.Food, his = t.W.Food; for (int i = 0; i < mine.Count; i++) if (mine.Kind[i] == (byte)FoodKind.Animal && mine.Alive[i] && his.Alive[i] && MathF.Abs(his.X[i] - m.X) + MathF.Abs(his.Z[i] - m.Z) < 10) { crab += Math.Sqrt(Math.Pow(mine.X[i] - his.X[i], 2) + Math.Pow(mine.Z[i] - his.Z[i], 2)); crabs++; } return Eat(s, m); }; t.Run(30, () => t.S.Stage == PartyPhase.Over); Same(t, PartyEnd.Time); ok(t.S.Standings[0].Actor == 1, "  the bigger one has won", $"ate {t.S.Standings[0].Eaten}"); ok(crabs > 100 && crab / crabs < 0.6, "  the crabs run on the guest as on the host", $"{crab / Math.Max(1, crabs):0.00} m apart on average, the guest's clock is ahead; meals {t.Q[0]!.MealsRight} right, {t.Q[0]!.MealsWrong} given back"); float left = t.S.Match!.Left, seen = t.Q[0]!.Match!.Left; ok(Math.Abs(left - seen) < 0.1f, "  same clock", $"{left:0.00} {seen:0.00}"); }
        {
            var t = T(new PartySetup { Kind = PartyKind.Free, Rivals = 2, Players = 4, Length = 60, Truce = 3, StartR = 4 }, 3, "free play, three guests, two rivals, one is swallowed and comes back"); t.S.Start(); t.Think = (seat, s, m) => Eat(s, m); t.Run(10); ok(t.W.Monsters.Count == 6 && t.Guests.All(k => t.Q[k]!.World.Monsters.Count(m => m.Alive) == 6), "six monsters on every PC", "");
            Monster a = t.W.Monsters[0], b = t.W.Monsters[2]; a.Mass *= 60; a.R = Growth.RadiusOf(a.Mass); b.X = b.PrevX = a.X + MathF.Sin(a.Yaw) * a.R; b.Z = b.PrevZ = a.Z + MathF.Cos(a.Yaw) * a.R; float had = 0; for (int i = 0; i < 600 && b.Alive; i++) { had = b.R; b.X = a.X + MathF.Sin(a.Yaw) * a.R; b.Z = a.Z + MathF.Cos(a.Yaw) * a.R; t.Run(1 / 60.0); } bool dead = !b.Alive; double at = t.L.Now; t.Run(2); float wait = t.S.BackIn(2); var waits = t.Guests.Select(k => t.Q[k]!.BackIn(2)).ToArray(); t.Run(8, () => b.Alive); double took = t.L.Now - at; float now = b.R; t.Run(1.5); ok(dead && b.Alive && Math.Abs(took - 5) < 0.1 && Math.Abs(now / Math.Max(4, had / 3) - 1) < 0.05 && t.Guests.All(k => t.Q[k]!.World.Monsters[2].Alive), "swallowed: back after five seconds at a third of the size", $"{took:0.00} s, R {had:0.0} -> {now:0.0}"); ok(waits.All(w => Math.Abs(w - wait) < 0.8), "  every PC shows how long it takes", $"{wait:0.0} s, guests {string.Join(" ", waits.Select(w => w.ToString("0.0")))}");
            t.Run(90, () => t.S.Stage == PartyPhase.Over); Same(t, PartyEnd.Time, ", order by what was eaten"); ok(t.S.Standings.Zip(t.S.Standings.Skip(1)).All(q => q.First.Devoured >= q.Second.Devoured), "  the order is right", ""); ok(t.News.All(n => n > 0), "  news reached the guests", string.Join(" ", t.News) + " of " + t.S.Match!.Notices.Count);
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
        { var t = T(new PartySetup { Kind = PartyKind.Duel }, 1, "a line cut for twenty seconds"); t.S.Start(); t.Run(8); t.E[0]!.Vanish(); t.G[0] = null; t.Run(20); bool waits = t.S.Stage == PartyPhase.Play && t.S.Roster[1].Waiting; t.E[0] = null; t.Come(0); t.Run(4); ok(waits && t.S.Stage == PartyPhase.Play && t.Q[0]!.Stage == PartyPhase.Play && t.G[0]!.Actor == 1, "the match waits, who returns plays on", $"clock {t.S.Match!.Elapsed:0.0} and {t.Q[0]!.Match!.Elapsed:0.0} s"); }
    }
}
