using System; using System.Linq; using Deepmaw.Core; using Deepmaw.Core.Combat; using Deepmaw.Core.Modes;
/// <summary>Police and army (core/Combat/Army.cs) against one monster that stands where it is put.</summary>
static class ArmyChecks
{
    sealed class Stage
    {
        public readonly World W; public readonly Brawl B = new(); public readonly Army A; public readonly Monster M; public readonly int[] Count = new int[Enum.GetValues<EventKind>().Length]; public int Hits; public float Walk; public Action<World> Each;
        public Stage(uint seed, float r, ICover cover = null, float x = 0, float z = 0) { W = new World(seed); W.Systems.Add(B); A = new Army(W, B, cover); W.Systems.Add(A); M = W.Add(new Monster(Species.Deepmaw, x, z, r)); B.Enter(M, Skill.Of(Level.Normal), false); }
        public Stage Run(float seconds, Func<bool> until = null) { for (int i = 0; i < 60 * seconds && !(until?.Invoke() ?? false); i++) { if (Walk != 0) { float a = W.Time * 0.35f; M.In.MoveX = MathF.Cos(a); M.In.MoveZ = MathF.Sin(a); M.In.Run = true; } Each?.Invoke(W); W.Step(); foreach (var e in W.Events) { Count[(int)e.Kind]++; if (e.Kind == EventKind.Impact && e.Target >= 0) Hits++; } W.Events.Clear(); } return this; }
        public int Of(Unit k) => A.Units.Count(u => u.Live && u.Kind == k); public int Seen(EventKind k) => Count[(int)k];
    }
    /// <summary>Houses everywhere, except for the first metres round the monster.</summary>
    sealed class Walls : ICover { public bool Blocks(float ax, float ay, float az, float bx, float by, float bz) => true; public bool Solid(float x, float y, float z) => false; public bool House(float x, float z, float reach, out float hx, out float hz, out float half) { hx = hz = half = 0; return false; } }
    /// <summary>One long wall at z = 25, 40 m high.</summary>
    sealed class Wall : ICover { public bool Blocks(float ax, float ay, float az, float bx, float by, float bz) => false; public bool Solid(float x, float y, float z) => MathF.Abs(z - 25) < 3 && y < 40; public bool House(float x, float z, float reach, out float hx, out float hz, out float half) { hx = hz = half = 0; return false; } }

    public static void Run(Action<string, bool, string> Check)
    {
        { var s = new Stage(1, 1.5f).Run(60); Check("army: nobody comes for a small one", s.A.Units.All(u => !u.Live) && s.A.Fired == 0, ""); }
        { var s = new Stage(1, 4).Run(60); Check("army: at R 4 patrols and one unarmed helicopter, no shot", s.Of(Unit.Patrol) > 0 && s.Of(Unit.Eye) == 1 && s.Of(Unit.Tank) == 0 && s.A.Fired == 0 && s.Seen(EventKind.Siren) == 0, $"{s.Of(Unit.Patrol)} patrols"); }
        {
            float first = 0; var s = new Stage(2, 8); s.Run(90, () => { if (first == 0 && s.A.Fired > 0) first = s.W.Time; return false; }); int hit = s.Hits;
            Check("army: at R 8 one siren, then tanks, launchers and gunships that hit who stands still", s.Seen(EventKind.Siren) == 1 && s.Of(Unit.Tank) >= 3 && s.Of(Unit.Launcher) >= 1 && s.Of(Unit.Gunship) >= 1 && first is > 4 and < 45 && hit > 5, $"first shot after {first:F0} s, {s.A.Fired} shots, {hit} hits in {s.W.Time:F0} s, health {s.B.Health(0):F2}");
            Check("army: every shot ends in an impact", s.Seen(EventKind.Shot) - s.Seen(EventKind.Impact) == s.A.Shots.Count(q => q.Live), $"{s.Seen(EventKind.Shot)} and {s.Seen(EventKind.Impact)}");
            var m = new Stage(2, 8) { Walk = 1 }.Run(90); float a = hit / (float)s.A.Fired, b = m.Hits / (float)Math.Max(1, m.A.Fired); Check("army: who keeps moving is hit less often", b < 0.8f * a, $"{a:P0} standing, {b:P0} running");
            s.Run(400); Check("army: it weakens but never fells", s.B.Health(0) >= Army.Spare - 1e-4f && !s.B.Down(0), $"health {s.B.Health(0):F2} after {s.W.Time:F0} s"); Check("army: a body loses no more than a sixth of its mass to it", s.M.Mass > 0.83f * Growth.MassOf(s.M.PeakR), $"{s.M.Mass / Growth.MassOf(s.M.PeakR):P0}");
        }
        {
            var s = new Stage(2, 45).Run(150); Check("army: a giant is annoyed, not worn down", s.B.Health(0) > 0.6f && s.A.Fired > 30 && s.M.Mass > 0.97f * Growth.MassOf(s.M.PeakR), $"R 45: health {s.B.Health(0):F2} after {s.Hits} hits, {s.M.Mass / Growth.MassOf(s.M.PeakR):P0} of its mass");
            var lost = new float[4]; var sizes = new float[] { 17, 20, 30, 45 }; for (int k = 0; k < 4; k++) { var q = new Stage(2, sizes[k]); q.Run(60); float h = q.B.Health(0), sum = 0; q.Each = w => { q.B.Heal(0, 0); if (q.B.Health(0) < h) sum += h - q.B.Health(0); h = q.B.Health(0); if (h < 0.5f) { q.B.Heal(0, 0.5f); h = q.B.Health(0); } }; q.Run(60); lost[k] = sum; } Check("army: no more than a quarter of a giant's health in a minute", lost[1] < 0.27f && lost[2] < 0.27f && lost[3] < 0.27f && lost[1] > 0.03f, string.Join(", ", sizes.Zip(lost, (a, b) => $"R {a}: {b:P0}")));
            var u = new Stage(2, 30); var other = u.W.Add(new Monster(Species.Gormaul, 0, 70, 30, MathF.PI)); u.B.Enter(other, Skill.Of(Level.Normal), true); u.Run(25); int early = u.A.Fired; u.B.Fight(1, 0); u.Each = w => { u.B.Heal(0, 1); u.B.Heal(1, 1); u.M.X = other.X; u.M.Z = other.Z - 70; }; u.Run(45); int mid = u.A.Fired; u.Run(20); Check("army: it leaves two giants to each other after half a minute", early > 0 && mid > early && u.A.Fired == mid, $"{early} shots before, {mid - early} in the first 45 s of the fight, {u.A.Fired - mid} after");
            var t = new Stage(2, 8); t.Run(40); int fired = t.A.Fired, near = t.A.After(0); float d = t.W.Island.CoastAt(1) + 420; t.M.X = MathF.Cos(1) * d; t.M.Z = MathF.Sin(1) * d; t.Run(12); int then = t.A.Fired; t.Run(40); Check("army: it lets go of whoever swims out to sea", near > 0 && fired > 0 && t.A.Fired == then && t.A.After(0) == 0, $"{near} aimed at it on land, {t.A.After(0)} at sea");
        }
        { var s = new Stage(2, 8, new Walls()).Run(90); Check("army: who is not seen is not shot at", s.A.Fired == 0 && s.Of(Unit.Tank) > 0, $"{s.Of(Unit.Tank)} tanks search"); }
        { var s = new Stage(2, 8, new Wall()); int stopped = 0; s.Each = w => { for (int i = 0; i < s.A.Shots.Length; i++) if (s.A.Shots[i].Live && s.A.Shots[i].Z < 21 && s.A.Shots[i].PrevZ > 29) stopped = -999; }; s.Run(120); Check("army: no shell goes through a wall", stopped == 0 && s.A.Fired > 0, $"{s.A.Fired} shots"); }
        {
            var s = new Stage(3, 9); s.Run(60, () => s.Of(Unit.Tank) > 0); var t = s.A.Units.First(u => u.Live && u.Kind == Unit.Tank); int before = s.M.Powers.Have(Power.Sweep); s.M.X = t.X; s.M.Z = t.Z; s.Run(0.5f); Check("army: a tank can be eaten and feeds the tail sweep", !t.Live && s.M.Powers.Have(Power.Sweep) == before + 1, $"{s.M.Powers.Have(Power.Sweep)} meals");
        }
        {
            var s = new Stage(4, 9); s.M.Powers.SetLevel(Power.Ray, 2); s.Run(120, () => s.A.Units.Any(u => u.Live && u.Kind == Unit.Gunship && u.Y > 20 && MathF.Sqrt(u.X * u.X + u.Z * u.Z) < 80)); var h = s.A.Units.First(u => u.Live && u.Kind == Unit.Gunship && u.Y > 20); bool fell = false; float at = 0;
            s.Each = w => { float dx = h.X - s.M.X, dz = h.Z - s.M.Z; s.M.In.Breath = h.Falling < 0; s.M.In.AimYaw = MathF.Atan2(dx, dz); s.M.In.AimPitch = MathF.Atan2(h.Y + 1.3f - s.M.Y - 1.75f * s.M.R, MathF.Sqrt(dx * dx + dz * dz) - 0.95f * s.M.R); if (!fell && h.Falling >= 0) { fell = true; at = w.Time; } }; int wrecks = s.Seen(EventKind.Wreck); s.Run(25, () => !h.Live);
            Check("army: the ray brings a gunship down, and it falls before it breaks", fell && !h.Live && s.Seen(EventKind.Wreck) > wrecks && s.W.Time - at > 0.8f, $"fell for {s.W.Time - at:F1} s");
        }
        {
            var s = new Stage(5, 9); s.M.Powers.SetLevel(Power.Stomp, 3); s.Run(60, () => s.Of(Unit.Tank) > 1); var t = s.A.Units.First(u => u.Live && u.Kind == Unit.Tank); s.M.X = t.X + 14; s.M.Z = t.Z; s.M.In.Stomp = true; int lost = s.A.Lost; s.Run(4, () => !t.Live); Check("army: a stomp breaks what stands near", !t.Live && s.A.Lost > lost, "");
        }
        {
            var s = new Stage(3, 6); s.A.March = true; s.Run(70); int n = s.A.Soldiers.Count(q => q.Live && q.Down < 0), aim = s.A.Soldiers.Count(q => q.Live && q.Aim > 0.8f); float near = s.A.Soldiers.Where(q => q.Live).Min(q => MathF.Sqrt(q.X * q.X + q.Z * q.Z)); Check("soldiers: they come, take aim and fire", n >= 12 && aim >= 3 && s.A.Rifles > 5 && s.Seen(EventKind.Rifle) == s.A.Rifles, $"{n} of them, {aim} aim, {s.A.Rifles} bursts, nearest {near:F0} m");
            var one = s.A.Soldiers.First(q => q.Live && q.Down < 0); s.M.X = one.X; s.M.Z = one.Z; s.Run(0.4f); Check("soldiers: one can be eaten", !one.Live, ""); s.M.X = 0; s.M.Z = 0; s.Run(20); var two = s.A.Soldiers.First(q => q.Live && q.Down < 0); s.M.X = two.X + 9; s.M.Z = two.Z; s.M.Yaw = 0; s.M.Powers.SetLevel(Power.Sweep, 3); s.M.In.Sweep = true; s.Run(1.6f); Check("soldiers: the tail knocks them over", two.Down >= 0 || !two.Live, "");
            var g = new Stage(3, 13); g.A.March = true; g.Run(60); int before = g.A.Soldiers.Count(q => q.Live); g.M.Mass = Growth.MassOf(24); g.M.R = g.M.PeakR = 24; g.Run(90); Check("soldiers: nobody stays to face a giant", before > 0 && g.A.Soldiers.Count(q => q.Live && q.Down < 0) == 0, $"{before} before");
            { int shots = 0, back = 0; for (uint seed = 1; seed <= 4; seed++) { var q = new Stage(seed, 40); for (int i = 0; i < 60 * 90; i++) { q.M.Health = 1; q.W.Step(); foreach (var e in q.W.Events) if (e.Kind == EventKind.Shot && q.A.Units[e.Actor] is { Kind: Unit.Jet } v) { shots++; if (MathF.Cos(Num.AngDiff(v.Yaw, MathF.Atan2(q.M.X - v.X, q.M.Z - v.Z))) < 0.4f) back++; } q.W.Events.Clear(); } }
              Check("a jet fires only at what lies ahead of it", shots >= 10 && back == 0, $"{shots} shots, {back} of them backwards"); }
            { int up = 0, wet = 0; for (uint seed = 1; seed <= 3; seed++) { var q = new Stage(seed, 40); q.M.X = q.M.PrevX = 60 + q.W.Island.R0 * 2; var live = new bool[q.A.Units.Length]; for (int i = 0; i < 60 * 90; i++) { q.M.Health = 1; q.W.Step(); q.W.Events.Clear(); for (int k = 0; k < live.Length; k++) { var v = q.A.Units[k]; if (v.Live && !live[k] && v.Kind == Unit.Gunship && q.W.Island.HeightAt(v.X, v.Z) < 0.5f) { up++; if (v.Y < 30) wet++; } live[k] = v.Live; } } }
              Check("no gunship takes off from the open sea", up > 0 && wet == 0, $"{up} came over the sea, {wet} of them from the water"); }
            var w3 = new World(3); Populate.Town(w3); var b3 = new Brawl(); w3.Systems.Add(b3); var a3 = new Army(w3, b3, w3.Town) { March = true }; w3.Systems.Add(a3); var m3 = w3.Add(new Monster(Species.Deepmaw, 0, 40, 5)); b3.Enter(m3, Skill.Of(Level.Normal), false); int inside = 0, seen = 0; for (int i = 0; i < 60 * 80; i++) { w3.Step(); w3.Events.Clear(); if (i % 60 == 0) foreach (var q in a3.Soldiers) if (q.Live) { seen++; if (w3.Town.Solid(q.X, q.Y + 1, q.Z)) inside++; } } Check("soldiers: in the real town they come and never stand in a wall", a3.Rifles > 0 && inside <= seen / 100, $"{a3.Rifles} bursts, {inside} of {seen} in a wall");
        }
        { double Sum(uint k) { var s = new Stage(k, 12) { Walk = 1 }.Run(80); return s.M.X + s.M.Mass + s.B.Health(0) + s.A.Fired + s.A.Units.Sum(u => u.X); } Check("army: same seed, same army", Sum(6) == Sum(6) && Sum(6) != Sum(7), ""); }
        { var s = new Stage(6, 14) { Walk = 1 }.Run(60); long a = GC.GetAllocatedBytesForCurrentThread(); var c = System.Diagnostics.Stopwatch.StartNew(); s.Run(60); double us = c.Elapsed.TotalMilliseconds * 1000 / 3600; a = GC.GetAllocatedBytesForCurrentThread() - a; Check("army: no garbage, little time", a < 20000 && us < 200, $"{a} bytes in 3600 steps, {us:F0} us a step with the whole world"); }
    }
}
