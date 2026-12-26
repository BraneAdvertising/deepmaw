using System; using System.Collections.Generic; using System.Linq; using System.Threading.Tasks; using Deepmaw.Core; using Deepmaw.Core.Combat; using Deepmaw.Core.Modes; using Deepmaw.Core.Play;
/// <summary>Free Play with three rivals and the play lane's test player: who fights whom, and how a fight of three or four goes. `-- crowd 12`</summary>
static class Crowd
{
    public sealed class Sum { public float Time, Opened, Hero, Any, Rivals, Three, HeroTwo, Both, Quiet; public int Glory, Joined, Quarrels, Left, Eaten, Blows, Struck, Thirds, Won, Seized, Matches; public float[] Attack = new float[4]; public void Add(Sum o) { Time += o.Time; Opened += o.Opened; Hero += o.Hero; Joined += o.Joined; Glory += o.Glory; Quarrels += o.Quarrels; Left += o.Left; Eaten += o.Eaten; Any += o.Any; Rivals += o.Rivals; Three += o.Three; HeroTwo += o.HeroTwo; Both += o.Both; Blows += o.Blows; Struck += o.Struck; Thirds += o.Thirds; Won += o.Won; Seized += o.Seized; Matches += o.Matches; } }
    static bool Busy(Fighter a) => a.Attack != Attack.None && a.Phase != Phase.Recoil || a.SweepT >= 0 || a.DashT > 0 || a.Stomping || a.Beam.Lit;
    public static Sum Free(int n, float most = 600, Level level = Level.Normal, int from = 0)
    {
        var all = new Sum(); Parallel.For(1, n + 1, new ParallelOptions { MaxDegreeOfParallelism = 4 }, i =>
        {
            uint seed = (uint)(i + from); var s = Setup.Free(seed, 3, level); var w = new World(new MatchSetup { Seed = seed, StartR = s.StartR, Rules = s }); Populate.Town(w); var b = new Brawl(); var g = w.Match = new Match(w, s, b, w.Town); var p = new HumanPilot(g, seed); var q = new Sum { Matches = 1 }; var P = g.Hero;
            while (g.Ending == Ending.None && w.Time < most)
            {
                p.Step(w); w.Step(); int k = w.Monsters.Count; bool any = false, riv = false; int on = 0, busy = 0; for (int j = 0; j < k; j++) if (b[j] is { } a && a.M.Alive && a.Foe >= 0 && w.Monsters[a.Foe].Alive) { float d = MathF.Sqrt(MathF.Pow(a.M.X - w.Monsters[a.Foe].X, 2) + MathF.Pow(a.M.Z - w.Monsters[a.Foe].Z, 2)); if (d > 8 * MathF.Max(a.M.R, w.Monsters[a.Foe].R)) continue; any = true; if (a.Foe != P.Id) riv = true; else { on++; if (Busy(a)) busy++; } }
                bool three = false; for (int v = 0; v < k; v++) { int c = 0; for (int j = 0; j < k; j++) if (b[j] is { } a && a.M.Alive && a.Foe == v) c++; if (c > 1 || c == 1 && b[v] is { } y && y.Foe >= 0 && b[y.Foe] is { } z && z.Foe != v) three = true; }
                q.Time += World.Dt; if (g.Open && g.Minds.Count(m => m.M.Alive) > 1) q.Opened += World.Dt; /* as long as there are two: who is swallowed is gone for the match */ if (on > 0) q.Hero += World.Dt; if (any) q.Any += World.Dt; if (riv) q.Rivals += World.Dt; if (three) q.Three += World.Dt; if (on > 1) { q.HeroTwo += World.Dt; if (busy > 1) q.Both += World.Dt; }
                foreach (var e in w.Events) if (e.Kind is EventKind.Hurt or EventKind.Tear && e.Target >= 0) { q.Blows++; if (e.Actor == P.Id) q.Struck++; } else if (e.Kind == EventKind.Seize && e.Target == P.Id) q.Seized++; w.Events.Clear();
            }
            if (g.Ending == Ending.Won) q.Won++; foreach (var m in g.Minds) { q.Joined += m.Joined; q.Glory += m.Glory; q.Quarrels += m.Quarrels; q.Left += m.Left; q.Eaten += g.Kills[m.M.Id]; } lock (all) all.Add(q);
        });
        return all;
    }
    /// <summary>Somebody who guards for two seconds and drops it for one, over and over: how many of the rival's attacks run into the guard, and how often does it wait?</summary>
    public static (float into, float waits, float used) Guarded(Level l, int n)
    {
        int into = 0, waits = 0, rushes = 0, bites = 0; Parallel.For(0, n, new ParallelOptions { MaxDegreeOfParallelism = 4 }, i =>
        {
            var w = new World((uint)i + 1); var b = new Brawl(); var P = w.Add(new Monster(Species.Deepmaw, 0, 0, 5, 0) { IsPlayer = true, R = 6, Mass = Growth.MassOf(6), PeakR = 6 }); b.Enter(P, Skill.Of(Level.Normal), false); var m = w.Add(new Monster((Species)(i % 4), 0, 25, 5, MathF.PI) { R = 6, Mass = Growth.MassOf(6), PeakR = 6 }); foreach (var p in new[] { Power.Ray, Power.Sweep, Power.Dash }) m.Powers.SetLevel(p, 1); b.Enter(m, Skill.Of(l), true); b.Fight(m.Id, 0); w.Systems.Add(b); int into1 = 0, all = 0; bool was = false;
            while (w.Time < 90) { P.In = default; P.In.Guard = w.Time % 3 < 2; P.GuardYaw = MathF.Atan2(m.X - P.X, m.Z - P.Z); b[0].Health = MathF.Max(b[0].Health, 0.6f); w.Step(); w.Events.Clear(); bool now = b[1].Attack is Attack.Chomp or Attack.Blow or Attack.Throw or Attack.Quick && b[1].Phase == Phase.Hold; if (now && !was) { all++; if (b[0].Braced) into1++; } was = now; }
            lock (P) { } System.Threading.Interlocked.Add(ref into, into1); System.Threading.Interlocked.Add(ref bites, all); System.Threading.Interlocked.Add(ref waits, b.Head(1).Waited); System.Threading.Interlocked.Add(ref rushes, b.Head(1).Rushes);
        });
        return (into / (float)Math.Max(1, bites), waits / (float)Math.Max(1, rushes), bites / (float)n);
    }
    public static void Run(Action<string, bool, string> Check)
    {
        /* the heavy bite means to hit a guard: here only the quick ones count */ Brawl.FierceOften = Brawl.FierceGuarded = 0; var nrm = Guarded(Level.Normal, 48); var hrd = Guarded(Level.Hard, 48); var brt = Guarded(Level.Brutal, 48); Brawl.FierceOften = 0.22f; Brawl.FierceGuarded = 0.55f; Check("wit: the better the level, the more often it waits for the guard to drop", hrd.waits > 1.5f * nrm.waits && brt.waits > hrd.waits && hrd.into < nrm.into, $"waits in {nrm.waits:P0} / {hrd.waits:P0} / {brt.waits:P0} of its attacks on Normal, Hard, Brutal; into the guard {nrm.into:P0} / {hrd.into:P0} / {brt.into:P0} of its hits, hits {nrm.used:F0} / {hrd.used:F0} / {brt.used:F0}");
        var one = Gang(1, 32); var two = Gang(2, 32); var three = Gang(3, 32);
        Check("company: two or three on one take turns", two.both < 0.06f && three.both < 0.06f, $"strike at once {two.both:P0} and {three.both:P0} of the time");
        Check("company: more of them are more dangerous, but not twice as much", two.len < one.len && three.len < one.len && three.len > 0.5f * one.len, $"one that stands still is down after {one.len:F0} / {two.len:F0} / {three.len:F0} s against one, two, three");
        Check("company: who waits stands well back, and not beside the one who attacks", two.far > 1.5f && two.apart > 1.2f, $"{two.far:F1} reaches away, {two.apart * 57.3f:F0} degrees from the attacker; of three {three.far:F1} and {three.apart * 57.3f:F0}");
        var r = Free(40, 500); /* 14 matches swung between 38 and 52 % with the same rules */ Check("company: rivals fight each other about a third of the time, at most 42 %, and two on the hero stay rare", r.Rivals > 0.2f * r.Opened && r.Rivals < 0.42f * r.Opened && r.HeroTwo < 0.02f * r.Time, $"{r.Rivals / r.Opened:P0} since the truce ended; two on the hero {r.HeroTwo / r.Time:P1}"); Check("company: they join each other's fights, and leave when it goes badly", r.Joined > 2 && r.Left > 2, $"joined {r.Joined}, quarrels {r.Quarrels}, left {r.Left} in {r.Matches} matches");
    }
    public static void Print(int n, Level l = Level.Normal) { var r = Free(n, 600, l); Console.WriteLine($"{r.Matches} Free Play with three rivals, {r.Won} won, {r.Time / r.Matches:F0} s each: somebody fights {r.Any / r.Time:P0} of the time, rivals each other {r.Rivals / r.Time:P0} ({r.Rivals / r.Opened:P0} since the truce ended), the hero {r.Hero / r.Time:P0}, joined {r.Joined}, quarrels {r.Quarrels}, left {r.Left}, winners that came for the hero {r.Glory}, rivals swallowed {r.Eaten}, three or more in one fight {r.Three / r.Time:P0}, two on the hero {r.HeroTwo / r.Time:P1}, of that both strike at once {r.Both / MathF.Max(0.1f, r.HeroTwo):P0}; blows {r.Blows / (float)r.Matches:F0} a match, on the hero {r.Struck / (float)r.Matches:F0}, seized {r.Seized}"); }
    /// <summary>All against one at once, on the plain: does the one get a chance to answer? Foes n on number 0, no other minds.</summary>
    public static (float both, float gap, float len, float hits, float apart, float far) Gang(int foes, int n)
    {
        var L = new (float both, float gap, float len, float hits, float apart, float far)[n]; Parallel.For(0, n, new ParallelOptions { MaxDegreeOfParallelism = 4 }, i =>
        {
            var w = new World((uint)i + 1); var b = new Brawl(); var P = w.Add(new Monster(Species.Deepmaw, 0, 0, 5, 0) { IsPlayer = true, R = 6, Mass = Growth.MassOf(6), PeakR = 6 }); b.Enter(P, Skill.Of(Level.Normal), false); for (int k = 0; k < foes; k++) { float a = k * Num.Tau / foes; var m = w.Add(new Monster((Species)(1 + (k + i) % 3), MathF.Sin(a) * 30, MathF.Cos(a) * 30, 5, a + MathF.PI) { R = 6, Mass = Growth.MassOf(6), PeakR = 6 }); foreach (var p in new[] { Power.Ray, Power.Sweep, Power.Dash }) m.Powers.SetLevel(p, 1); b.Enter(m, Skill.Of(Level.Normal), true); b.Fight(m.Id, 0); } w.Systems.Add(b);
            float busy = 0, one = 0, last = 0, apart = 0, far = 0; int seen = 0; int hits = 0; var gaps = new List<float>(); while (w.Time < 90 && b[0].Falls == 0) { w.Step(); int c = 0; for (int k = 1; k <= foes; k++) if (Busy(b[k])) c++; for (int k = 1; k <= foes; k++) if (foes > 1 && w.Time > 6 && b.Waits(k) && b.TurnOf(b[0]) is > 0 and var h) { var A = w.Monsters[k]; var B = w.Monsters[h]; seen++; apart += MathF.Abs(Num.AngDiff(MathF.Atan2(A.X - P.X, A.Z - P.Z), MathF.Atan2(B.X - P.X, B.Z - P.Z))); far += MathF.Sqrt((A.X - P.X) * (A.X - P.X) + (A.Z - P.Z) * (A.Z - P.Z)) / Tuning.Reach(6, 6); } if (c > 0) one += World.Dt; if (c > 1) busy += World.Dt; foreach (var e in w.Events) if (e.Kind is EventKind.Hurt or EventKind.Tear && e.Actor == 0) { hits++; gaps.Add(w.Time - last); last = w.Time; } w.Events.Clear(); }
            L[i] = (busy / MathF.Max(0.1f, one), gaps.Count == 0 ? 0 : gaps.Average(), w.Time, hits, apart / Math.Max(1, seen), far / Math.Max(1, seen));
        });
        return (L.Average(x => x.both), L.Average(x => x.gap), L.Average(x => x.len), L.Average(x => x.hits), L.Average(x => x.apart), L.Average(x => x.far));
    }
}
