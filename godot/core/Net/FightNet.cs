#nullable enable
using System;
using System.Collections.Generic;
using Deepmaw.Core;
using Deepmaw.Core.Combat;
using Deepmaw.Core.Modes;

namespace Deepmaw.Net;

/// <summary>
/// Fights online. The host alone runs core/Combat/Brawl. It does not send running clocks but the ticks at which things began and will end; every PC shows them when its own picture has reached that tick,
/// so a fall, a hold or a blow begins and ends on the same step everywhere, however late the news came. A body that is held, thrown, dazed or down belongs to the fight: its own player sees it where the others see it.
/// </summary>
public sealed partial class WorldSim
{
    /// <summary>the fight; in a chapter that has one of its own (5 and 6) that one</summary>
    public Brawl Brawl { get; private set; } = new();
    private readonly Fighter?[] _f = new Fighter?[NetConst.MaxActors]; private static readonly Skill Human = new(1, 1, 0, 0.3f, 0.12f, 0, 1, 1);
    public ushort Presses => Bite | Sweep | Dash | Stomp | Atomic | Jump;
    /// <summary>host: what a seat's player saw of an actor when it pressed (HostSession.SeenBy)</summary>
    public Func<int, int, ActorState>? SeenBy;
    /// <summary>host: swallowing, and coming back after it; seconds until then</summary>
    public float ComeBack = 5; public readonly int[] Swallowed = new int[NetConst.MaxActors];

    private void Enter(Monster m, bool computer) { if (m.Id >= NetConst.MaxActors) return; Brawl.Enter(m, Story != null && !computer ? Story.Own : Human, computer); _f[m.Id] = Brawl[m.Id]; _c[m.Id] = new Count(); }

    // ---------------------------------------------------------------- host
    /// <summary>What the last step left of every clock of a fighter: a clock that has grown was set anew, and only then its end is worked out.</summary>
    private sealed class Count { public float Down, Fall, Stun, Prone, Safe, Dash, Lock; public int Act = -1, Vic = -1, Holder = -1, LockWith = -1, Falls; public bool Flying, Ray, Charge, Sweep; public readonly float[] Wait = new float[Powers.Count]; }
    private readonly Count[] _c = new Count[NetConst.MaxActors];
    /// <summary>The tick at which a clock that loses Dt a step is over. Counted, not divided: a sum of 1/60 is not exactly a second.</summary>
    private int _handed = -1;
    public bool Urgent { get { if (_tick == 0) return false; int n = ActorCount; for (int i = 0; i < n; i++) { ref ActorState a = ref _a[i]; if (a.HeldAt == _tick || _handed == _tick || a.LockAt == _tick || a.DownAt == _tick || a.DownEnd == _tick || a.Health == -_tick || a.ActAt == _tick && (a.Act & 7) != 0) return true; } return false; } }
    private static int EndOf(int tick, float left) { int n = 0; while (left > 0 && n < 100000) { left -= World.Dt; n++; } return tick + n; }
    private static void Watch(ref int at, ref int end, ref float was, float left, int tick)
    {
        if (left > 0 && left > was - 0.5f * World.Dt) /* set anew, or held where it is */ { if (!(was > 0)) at = tick; end = EndOf(tick, left); } else if (left <= 0 && end > tick) end = tick; was = left;
    }
    private static int Ticks(float s) => Math.Clamp((int)MathF.Ceiling(s * NetConst.Rate - 1e-3f), 0, 1023); private static int Long(float s) => Math.Clamp((int)MathF.Ceiling(s * NetConst.Rate - 1e-3f), 0, 4095);
    private static int Six(int a, int b, int c) => (a & 63) | (b & 63) << 6 | (c & 63) << 12; private static int Six(int v, int k) { int i = v >> 6 * k & 63; return i == 63 ? -1 : i; }

    private void TakeFight(int i, ref ActorState a)
    {
        Monster m = World.Monsters[i]; Powers p = m.Powers; int tick = _tick, none = 0; a.MoveK = (int)MathF.Round(m.MoveK * 1000); a.TurnK = (int)MathF.Round(m.TurnK * 1000); a.GuardYaw = float.IsNaN(m.GuardYaw) ? 65536 : Turn16(m.GuardYaw); a.Speedy = (int)MathF.Round(m.SpeedMul * 1000); a.Eaten = m.Eaten;
        Fighter? f = _f[i]; Count? c = _c[i]; if (f == null || c == null) { a.Health = (int)MathF.Ceiling(m.Health * 1000); if (c != null) { int fell = a.DownAt; Watch(ref fell, ref Unsafe(ref a, D_DownEnd), ref c.Down, m.Downed, tick); a.DownAt = fell; } a.Tied = Six(-1, -1, -1); a.LimbsA = a.LimbsB = -1; a.Strength = 0xffffff; a.By = Six(-1, -1, 0); return; }
        if (m.Alive) a.Health = Math.Clamp((int)MathF.Ceiling(f.Health * 1000), 0, 1000); else if (a.Health >= 0) a.Health = -tick; a.Heat = (int)(f.Heat * 1000); if (f.Computer) a.Flags |= (int)ActorFlags.Computer; if (f.Down > 0) a.Flags |= (int)ActorFlags.Down;
        int down = a.DownAt; Watch(ref down, ref Unsafe(ref a, D_DownEnd), ref c.Down, f.Down, tick); if (f.Falls > c.Falls) down = tick; c.Falls = f.Falls; a.DownAt = down; a.Falls = f.Falls; Watch(ref none, ref Unsafe(ref a, D_FallEnd), ref c.Fall, f.Fall, tick);
        Watch(ref Unsafe(ref a, D_StunAt), ref Unsafe(ref a, D_StunEnd), ref c.Stun, f.Stun, tick); Watch(ref Unsafe(ref a, D_ProneAt), ref Unsafe(ref a, D_ProneEnd), ref c.Prone, f.Prone, tick); Watch(ref none, ref Unsafe(ref a, D_SafeEnd), ref c.Safe, f.Safe, tick); Watch(ref Unsafe(ref a, D_DashAt), ref Unsafe(ref a, D_DashEnd), ref c.Dash, f.DashT, tick); Watch(ref none, ref Unsafe(ref a, D_LockEnd), ref c.Lock, f.HeatLock, tick);
        int act = (int)f.Attack | (int)f.Phase << 3; if (f.Attack == Attack.None) act = 0;
        if (act != c.Act || f.Attack != Attack.None && f.T <= World.Dt * 0.5f || f.Victim != c.Vic || f.Flying != c.Flying) { c.Act = act; c.Vic = f.Victim; c.Flying = f.Flying; a.ActAt = tick; a.Times = Long(f.Wind) | Long(f.Contact) << 12; a.Times2 = Long(f.Hold) | Long(f.Recoil) << 12; }
        a.Act = act | (int)f.Site << 5 | (f.Torn ? 256 : 0) | (f.Missed ? 512 : 0) | (f.Braced ? 1024 : 0) | (f.Flying ? 2048 : 0) | (f.SweepLeft ? 4096 : 0) | (f.Stomping ? 8192 : 0) | (f.Beam.Lit ? 16384 : 0) | (f.Beam.Lit && f.Beam.Wall ? 32768 : 0) | (f.Attack == Attack.Seize && f.Finish != Core.Combat.Finish.None ? 65536 : 0) | (f.Bare > 0 ? 1 << 17 : 0) | (f.Fury > 0 ? 1 << 18 : 0) | Math.Clamp((int)MathF.Ceiling(f.Warns * 31), 0, 31) << 19 /* what it announces: a guest has to read it as well */ | f.String % 6 << 24 | (f.Fierce && f.Attack == Attack.Chomp ? 1 << 27 : 0) | (f.Warns > 0 ? (int)f.Coming << 28 : 0);
        if (f.Holder != c.Holder) { if (c.Holder < 0 || f.Holder < 0) a.HeldAt = tick; else _handed = tick; /* from one pair of jaws into another: it was held all the while. Told as a new hold, a guest that lost the word in between showed it free for four steps */ c.Holder = f.Holder; } if (f.Lock != c.LockWith) { c.LockWith = f.Lock; a.LockAt = tick; } a.Tied = Six(f.Victim, f.Holder, f.Lock); a.By = Six(f.HurtBy, f.ThrownBy, 0); a.HurtAt = f.HurtAt < 0 ? 0 : (int)MathF.Round(f.HurtAt * NetConst.Rate);
        a.Pulls = Math.Clamp((int)(f.Pulls * 4), 0, 4095) | Math.Clamp((int)(f.PullsNeeded * 4), 0, 4095) << 12;
        bool sw = f.SweepT >= 0; if (sw && !c.Sweep) { a.SweepAt = tick; a.SweepTimes = Ticks(f.SweepWind) | Ticks(f.SweepTurn) << 10 | Ticks(f.SweepEnd) << 20; } else if (!sw && c.Sweep) a.SweepTimes = Cut(a.SweepTimes, tick - a.SweepAt + 1); c.Sweep = sw;
        bool ray = f.RayTime > 0; if (ray != c.Ray) { c.Ray = ray; a.RayAt = ray ? tick : -tick; } a.RayYaw = ray || f.Charge >= 0 ? Turn16(f.AimYaw) : 0; a.RayPitch = ray || f.Charge >= 0 ? (int)MathF.Round(f.AimPitch * 1000) : 0; a.RayLen = f.Beam.Lit ? Q(f.Beam.Length) / 64 * 64 : 0;
        bool ch = f.Charge >= 0; if (ch != c.Charge) { c.Charge = ch; a.ChargeAt = ch ? tick : -tick; }
        float[] L = f.Parts.Length, S = f.Parts.Strength; a.LimbsA = B(L[0]) | B(L[1]) << 8 | B(L[2]) << 16 | B(L[3]) << 24; a.LimbsB = B(L[4]) | B(L[5]) << 8; int st = 0; for (int k = 0; k < 6; k++) st |= (int)MathF.Ceiling(S[k] * 15) << 4 * k; a.Strength = st;
        int lv = 0; for (int k = 0; k < Powers.Count; k++) lv |= p.Level((Power)k) << 2 * k; a.Levels = lv; for (int k = 0; k < Powers.Count - 1; k++) Watch(ref none, ref Unsafe(ref a, D_Wait0 + k), ref c.Wait[k], p.Cooldown((Power)k), tick);
    }
    private static int B(float v) => v >= 1 ? 255 : Math.Clamp((int)(v * 255), 0, 254);
    private static int Cut(int times, int left) { int a = Math.Min(times & 1023, left); left -= a; int b = Math.Min(times >> 10 & 1023, left); left -= b; int c = Math.Min(times >> 20 & 1023, left); return a | b << 10 | c << 20; }
    private const int D_DownEnd = 32, D_FallEnd = 33, D_StunEnd = 34, D_ProneEnd = 35, D_SafeEnd = 36, D_DashEnd = 37, D_LockEnd = 44, D_Wait0 = 49, D_StunAt = 57, D_ProneAt = 58, D_DashAt = 59;
    private static ref int Unsafe(ref ActorState a, int field) => ref ActorState.At(ref a, field);
    private static void PutFight(Monster m, in ActorState a) { m.MoveK = a.MoveK * 0.001f; m.TurnK = a.TurnK * 0.001f; m.GuardYaw = a.GuardYaw == 65536 ? float.NaN : a.GuardYaw * (Num.Tau / 65536); m.SpeedMul = a.Speedy * 0.001f; }

    /// <summary>For a moment the others stand where this seat's player saw them. One that has moved on by more than its own size is not brought back: what is bitten must still be about there.</summary>
    private void Eyes(int id, bool on)
    {
        if (SeenBy == null || id >= NetConst.MaxActors) return; int seat = _seat[id]; if (seat <= 0) return; int n = Math.Min(World.Monsters.Count, NetConst.MaxActors);
        for (int i = 0; i < n; i++)
        {
            Monster m = World.Monsters[i]; if (i == id || !m.Alive) continue; if (!on) { (m.X, m.Z, m.R, m.Mass, m.Y, m.Yaw) = _keep[i]; continue; }
            _keep[i] = (m.X, m.Z, m.R, m.Mass, m.Y, m.Yaw); ActorState s = SeenBy(seat, i); float x = NetConst.At(s.X), z = NetConst.At(s.Z), dx = x - m.X, dz = z - m.Z, d = MathF.Sqrt(dx * dx + dz * dz), k = d > m.R ? m.R / d : 1; if (d > 12 * m.R + 4) k = 0; m.X += dx * k; m.Z += dz * k;
        }
    }

    // ---------------------------------------------------------------- who swallows whom, between players (the numbers are the ones of Modes.Match)
    private readonly float[] _back = new float[NetConst.MaxActors]; private float _look;
    private sealed class Rules : ISystem { public WorldSim S = null!; public void Step(World w, float dt) => S.Arena(dt); }
    private void Arena(float dt)
    {
        var L = World.Monsters; int n = Math.Min(L.Count, NetConst.MaxActors); bool look = (_look -= dt) <= 0; if (look) _look = 0.5f;
        for (int i = 0; i < n; i++)
        {
            Monster a = L[i]; if (!a.Alive) { if (_back[i] > 0 && (_back[i] -= dt) <= 0) Again(i); continue; } if (_f[i] == null) continue;
            if (look && _f[i]!.Computer) { int foe = -1; float best = 60 * a.R + 60; for (int j = 0; j < n; j++) { Monster b = L[j]; if (j == i || !b.Alive) continue; float d = MathF.Sqrt((b.X - a.X) * (b.X - a.X) + (b.Z - a.Z) * (b.Z - a.Z)); if (d < best) { best = d; foe = j; } } if (foe >= 0) Brawl.Fight(i, foe); else Brawl.Rest(i); }
            if (Brawl.Down(i)) continue;
            for (int j = 0; j < n; j++)
            {
                Monster b = L[j]; if (i == j || !b.Alive || _f[j] == null || Brawl.Falling(j)) continue; bool has = Brawl.Seizes(i, j); float need = !Brawl.Down(j) ? Match.Swallow : Match.DuelNeed(_f[j]!.Falls); if (!has && a.R < need * b.R) continue; float dx = b.X - a.X, dz = b.Z - a.Z;
                if (!has && (dx * dx + dz * dz > MathF.Pow(1.15f * a.R + 0.6f * b.R, 2) || MathF.Abs(Num.AngDiff(a.Yaw, MathF.Atan2(dx, dz))) > 1.1f) || !Brawl.Seize(i, j)) continue;
                b.Alive = false; a.Gain(0.9f * b.Mass); Swallowed[j]++; _back[j] = ComeBack; World.Emit(EventKind.Death, b.X, b.Y, b.Z, b.R, j, i);
            }
        }
    }
    /// <summary>a swallowed one comes back as small as it began</summary>
    private void Again(int i)
    {
        Monster m = World.Monsters[i], s = _make(_seat[i] >= 0 ? _seat[i] : i, (int)m.Species); m.R = m.PeakR = m.PrevR = s.R; m.Mass = s.Mass; m.Stomach = 0; m.Form = s.Form; m.X = m.PrevX = s.X; m.Z = m.PrevZ = s.Z; m.Y = m.PrevY = MathF.Max(World.Island.HeightAt(m.X, m.Z), -0.72f * m.R); m.Yaw = m.PrevYaw = s.Yaw;
        m.Vx = m.Vy = m.Vz = m.KnockX = m.KnockZ = m.RootedFor = 0; m.GuardYaw = float.NaN; m.MoveK = m.TurnK = m.Health = 1; m.Air = false; m.Alive = true; bool pc = _f[i]!.Computer; Skill sk = _f[i]!.Skill; Brawl.Enter(m, sk, pc); _f[i] = Brawl[i]; _f[i]!.Safe = 3;   /* its clocks (_c) stay: they notice that everything has ended */
    }

    // ---------------------------------------------------------------- moments: what is heard and seen for an instant
    private static bool IsMoment(EventKind k) => k is EventKind.Bite or EventKind.Hurt or EventKind.Death or EventKind.Unlock or EventKind.Boom /* a car in the ray, a base's hall, a robot torn open */ || k is >= EventKind.Blow and <= EventKind.Fizzle || Theirs(k) || k is EventKind.Seize or EventKind.Counter or EventKind.Shake /* a tree that stands: only the host knew */;
    /// <summary>moments of the army and of the hunters of the sea: Actor is no monster</summary>
    private static bool Theirs(EventKind k) => k is EventKind.Siren or EventKind.Shot or EventKind.Impact or EventKind.Wreck or EventKind.Fin or EventKind.Lunge or EventKind.Maul or EventKind.Beaten;
    private void Moments(int from)
    {
        var L = World.Events; for (int i = from; i < L.Count; i++) { SimEvent e = L[i]; if (!IsMoment(e.Kind) || e.Actor < 0 && !Theirs(e.Kind)) continue; int vx = 0, vy = 0, vz = 0; if (e.Kind is EventKind.Shot or EventKind.Impact) ShotBook.Add((e.Kind == EventKind.Shot, _tick)); if (e.Kind == EventKind.Shot) Aim(e.Actor, ref vx, ref vy, ref vz); _new.Add(new WorldEvent { Kind = (byte)(WorldEvent.Moment + (int)e.Kind), A = e.Actor + 1 | e.Target + 1 << 8, B = _tick, C = Q(e.X), D = Q(e.Z), E = NetConst.Pack(e.Size, 256), F = Theirs(e.Kind) || e.Kind is EventKind.Blast or EventKind.Quake or EventKind.Boom ? NetConst.Pack(e.Y, 32) : 0, G = vx, H = vy, I = vz }); }
    }
    private readonly List<WorldEvent> _soon = new(64);
    /// <summary>guest: moments shown so far, and how many came after their time</summary>
    public int Shown, LateMoments;
    private static bool Mine(EventKind k) => k is EventKind.Bite or EventKind.Sweep or EventKind.Dash or EventKind.Ray or EventKind.Charge;   // my own key: the picture did not wait for the host
    private void Play(double view)
    {
        PartyFollows(view);
        for (int i = 0; i < _soon.Count; i++)
        {
            WorldEvent e = _soon[i]; if (e.B > view) continue; _soon.RemoveAt(i--); if (e.Kind == PNews) { Told(e, view); continue; } int who = (e.A & 255) - 1, whom = (e.A >> 8) - 1; EventKind k = (EventKind)(e.Kind - WorldEvent.Moment); bool other = Theirs(k); if (view - e.B > 60 || !other && (uint)who >= (uint)World.Monsters.Count) { LateMoments++; continue; } if (who == Own && Mine(k)) continue;
            if (view - e.B > 2) LateMoments++; Shown++; float x = NetConst.At(e.C), z = NetConst.At(e.D); if (other) { Act(k, who, whom, x, NetConst.Unpack(e.F, 32), z, e); World.Emit(k, x, NetConst.Unpack(e.F, 32), z, NetConst.Unpack(e.E, 256), who, whom); continue; } Monster at = World.Monsters[(uint)whom < (uint)World.Monsters.Count && k is EventKind.Blow ? whom : who]; World.Emit(k, x, k is EventKind.Blast or EventKind.Quake or EventKind.Boom ? NetConst.Unpack(e.F, 32) : k is EventKind.Quake or EventKind.Down or EventKind.Up or EventKind.Dash or EventKind.Sweep ? at.Y : at.ChestY, z, NetConst.Unpack(e.E, 256), who, whom);
        }
    }

    // ---------------------------------------------------------------- guest
    /// <summary>a: the state just before the moment that is drawn, q: one after it. Whatever had begun by then is taken over; what is still to come is not told yet.</summary>
    public void Between(ref ActorState a, in ActorState q, double view)
    {
        if (a.Species == Walker) { PersonBetween(ref a, q, view); return; } const int alive = (int)ActorFlags.Alive; if ((q.Flags & alive) == 0 && (a.Flags & alive) != 0 && -q.Health <= view) { a.Flags = q.Flags; a.Health = q.Health; }
        if (q.ActAt <= view) { a.Act = q.Act; a.ActAt = q.ActAt; a.Times = q.Times; a.Times2 = q.Times2; a.Tied = a.Tied & ~63 | q.Tied & 63; } else if (q.ActAt == a.ActAt) a.Act = q.Act;
        if (q.HeldAt <= view && (q.HeldAt != a.HeldAt || Six(q.Tied, 1) == Six(a.Tied, 1)) /* whose jaws: the next state tells of a change only when it is there */) { a.HeldAt = q.HeldAt; a.Tied = a.Tied & ~(63 << 6) | q.Tied & 63 << 6; a.Pulls = q.Pulls; } if (q.LockAt <= view) { a.LockAt = q.LockAt; a.Tied = a.Tied & ~(63 << 12) | q.Tied & 63 << 12; }
        if (q.DownAt <= view) { a.DownAt = q.DownAt; a.DownEnd = q.DownEnd; a.FallEnd = q.FallEnd; a.Falls = q.Falls; if (a.Health >= 0 && q.Health >= 0) a.Health = q.Health; } if (q.StunAt <= view) { a.StunAt = q.StunAt; a.StunEnd = q.StunEnd; } if (q.ProneAt <= view) { a.ProneAt = q.ProneAt; a.ProneEnd = q.ProneEnd; } if (q.DashAt <= view) { a.DashAt = q.DashAt; a.DashEnd = q.DashEnd; }
        if (q.SweepAt <= view) { a.SweepAt = q.SweepAt; a.SweepTimes = q.SweepTimes; } if (Math.Abs(q.RayAt) <= view) { a.RayAt = q.RayAt; a.RayYaw = q.RayYaw; a.RayPitch = q.RayPitch; a.RayLen = q.RayLen; } if (Math.Abs(q.ChargeAt) <= view) { a.ChargeAt = q.ChargeAt; a.RayYaw = q.RayYaw; a.RayPitch = q.RayPitch; }
    }
    /// <summary>at this tick the body is not its player's to move</summary>
    private static bool Bound(in ActorState a, int t) => t >= a.DownAt && t < a.DownEnd || t >= a.StunAt && t < a.StunEnd || t >= a.ProneAt && t < a.ProneEnd || Six(a.Tied, 1) >= 0 || Six(a.Tied, 2) >= 0 || (a.Act & 2048) != 0 || (a.Act & 7) != 0 && (a.Act >> 3 & 3) == (int)Phase.Hold && (Attack)(a.Act & 7) is Attack.Chomp or Attack.Throw or Attack.Seize;

    /// <summary>a fighter as it was at a tick, from a state</summary>
    private void Fill(Fighter f, in ActorState a, int t)
    {
        const float dt = World.Dt; Monster m = f.M; f.Health = Math.Max(0, a.Health) * 0.001f; f.Heat = a.Heat * 0.001f; f.Falls = a.Falls; f.Down = t >= a.DownAt ? MathF.Max(0, a.DownEnd - t) * dt : 0; f.Fall = f.Down > 0 ? MathF.Max(0, a.FallEnd - t) * dt : 0; if (a.FallEnd > a.DownAt) f.FallTime = (a.FallEnd - a.DownAt) * dt; f.Stun = t >= a.StunAt ? MathF.Max(0, a.StunEnd - t) * dt : 0; f.Prone = t >= a.ProneAt ? MathF.Max(0, a.ProneEnd - t) * dt : 0; f.Safe = MathF.Max(0, a.SafeEnd - t) * dt; f.DashT = t >= a.DashAt ? MathF.Max(0, a.DashEnd - t) * dt : 0; if (a.DashEnd > a.DashAt) f.DashFor = (a.DashEnd - a.DashAt) * dt; f.HeatLock = MathF.Max(0, a.LockEnd - t) * dt;
        f.Attack = (Attack)Math.Min(a.Act & 7, (int)Attack.Seize); f.Phase = (Phase)Math.Min(a.Act >> 3 & 3, 2); f.Site = (Part)Math.Min(a.Act >> 5 & 7, 6); f.Torn = (a.Act & 256) != 0; f.Missed = (a.Act & 512) != 0; f.Braced = (a.Act & 1024) != 0; f.Flying = (a.Act & 2048) != 0; f.SweepLeft = (a.Act & 4096) != 0; f.Stomping = (a.Act & 8192) != 0; f.Finish = (a.Act & 65536) != 0 ? Brawl.Way(m.Species) : Core.Combat.Finish.None; f.Bare = (a.Act & 1 << 17) != 0 ? dt : 0; f.Fury = (a.Act & 1 << 18) != 0 ? dt : 0; f.Warns = (a.Act >> 19 & 31) / 31f; f.String = a.Act >> 24 & 7; f.Fierce = (a.Act & 1 << 27) != 0; f.Coming = (Core.Combat.Coming)Math.Min(a.Act >> 28 & 3, 2);
        f.Wind = (a.Times & 4095) * dt; f.Contact = (a.Times >> 12 & 4095) * dt; f.Hold = (a.Times2 & 4095) * dt; f.Recoil = (a.Times2 >> 12 & 4095) * dt; f.T = f.Attack == Attack.None ? 0 : MathF.Min(MathF.Max(0, t - a.ActAt + (f.Phase == Phase.Reach ? 1 : 0)) * dt, f.Phase == Phase.Reach ? f.Contact : f.Phase == Phase.Hold ? f.Hold : f.Recoil);
        f.Victim = Known(Six(a.Tied, 0)); if (f.Victim < 0) f.Attack = Attack.None; f.Holder = Known(Six(a.Tied, 1)); f.Lock = Known(Six(a.Tied, 2)); f.LockT = f.Lock >= 0 ? MathF.Max(0, t - a.LockAt) * dt : 0; f.HurtBy = Known(Six(a.By, 0)); f.ThrownBy = Known(Six(a.By, 1)); f.HurtAt = a.HurtAt > 0 ? a.HurtAt * dt : -99; f.Pulls = (a.Pulls & 4095) / 4f; f.PullsNeeded = (a.Pulls >> 12 & 4095) / 4f;
        f.SweepWind = (a.SweepTimes & 1023) * dt; f.SweepTurn = (a.SweepTimes >> 10 & 1023) * dt; f.SweepEnd = (a.SweepTimes >> 20 & 1023) * dt; int st = t - a.SweepAt + 1; f.SweepT = a.SweepAt > 0 && st > 0 && st < (a.SweepTimes & 1023) + (a.SweepTimes >> 10 & 1023) + (a.SweepTimes >> 20 & 1023) ? st * dt : -1;
        f.Charge = a.ChargeAt > 0 && t >= a.ChargeAt ? (t - a.ChargeAt) * dt : -1; if (f.M.Id != Own) f.RayTime = a.RayAt > 0 && t >= a.RayAt ? (t - a.RayAt + 1) * dt : 0; if (f.M.Id != Own) { f.AimYaw = a.RayYaw * (Num.Tau / 65536); f.AimPitch = a.RayPitch * 0.001f; Light(f, a); }
        for (int k = 0; k < 6; k++) { int v = (k < 4 ? a.LimbsA >> 8 * k : a.LimbsB >> 8 * (k - 4)) & 255; f.Parts.Show(k, v == 255 ? 1 : v / 255f, (a.Strength >> 4 * k & 15) / 15f); }
        Powers p = m.Powers; for (int k = 0; k < Powers.Count; k++) { p.SetLevel((Power)k, a.Levels >> 2 * k & 3); if (k < 4) p.SetWait((Power)k, MathF.Max(0, a[D_Wait0 + k] - t) * dt); }
        m.Health = f.Health; m.Downed = f.Down; m.Eaten = a.Eaten; p.SetActive(Power.Ray, f.Beam.Lit); p.SetActive(Power.Sweep, f.SweepT >= 0); p.SetActive(Power.Dash, f.DashT > 0); p.SetActive(Power.Stomp, f.Stomping); p.SetActive(Power.Atomic, f.Charge >= 0);
    }
    private int Known(int id) => id < World.Monsters.Count ? id : -1;
    private static void Light(Fighter f, in ActorState a)
    {
        Monster m = f.M; ref Beam b = ref f.Beam; b.Lit = f.RayTime > 0 && a.RayLen > 0; if (!b.Lit) return; int level = Math.Clamp(f.RayLevel, 1, 3); float s = MathF.Sin(f.AimYaw), c = MathF.Cos(f.AimYaw), cp = MathF.Cos(f.AimPitch); RayAim.Mouth(m, f.AimYaw, f.AimPitch, out b.X, out b.Y, out b.Z); b.Yaw0 = f.AimYaw; b.Pitch0 = f.AimPitch; b.Level = level; b.Width = Tuning.RayWidth[level - 1] * m.R; b.Length = NetConst.At(a.RayLen); b.ToX = b.X + s * cp * b.Length; b.ToY = b.Y + MathF.Sin(f.AimPitch) * b.Length; b.ToZ = b.Z + c * cp * b.Length; b.Hit = -1; b.Wall = (a.Act & 32768) != 0;
    }

    // the own monster: what its player pressed is shown at once, until the host has spoken about that tick
    private int _askAt = -1; private ushort _held; private bool _struck, _dead; private float _bound; private ActorState _guessed;
    /// <summary>Guest, once per picture: the own fighter. While the fight has hold of the body, it is drawn at the moment at which the others are drawn; otherwise in its player's present.</summary>
    private void OwnFight(GuestSession g, Monster m, Fighter f, float seconds)
    {
        int view = (int)Math.Floor(g.ViewTick); bool seen = g.Seen(g.Actor, out ActorState s, out float sx, out float sy, out float sz), dead = seen && (s.Flags & (int)ActorFlags.Alive) == 0, bound = seen && (dead || !m.Alive || Bound(s, view)); if (seen) { if (!dead && _dead) _bound = 1; m.Alive = !dead; _dead = dead; } float apart = MathF.Sqrt((sx - m.X) * (sx - m.X) + (sz - m.Z) * (sz - m.Z)); _bound = Math.Clamp(_bound + (bound ? seconds : -seconds) * Math.Clamp(10 * m.R / (apart + 0.01f), 1.5f, 7), 0, 1);   /* the farther the two places lie apart, the slower from one to the other */ if (!seen) _bound = 0; if (dead) _bound = 1;
        if (_bound > 0) { float u = _bound * _bound * (3 - 2 * _bound); m.X = m.PrevX = Num.Lerp(m.X, sx, u); m.Y = m.PrevY = Num.Lerp(m.Y, sy, u); m.Z = m.PrevZ = Num.Lerp(m.Z, sz, u); m.Yaw = m.PrevYaw = m.Yaw + Num.AngDiff(m.Yaw, s.Yaw * (Num.Tau / 65536)) * u; }
        Frame news = g.Latest; int t = g.Tick; ActorState a = news.Tick >= 0 && (news.Present >> g.Actor & 1) != 0 ? news.A[g.Actor] : s; if (news.Tick >= _askAt) _askAt = -1; Ahead(ref a, t);
        if (bound) { Fill(f, s, view); f.RayTime = 0; f.Beam.Lit = false; _askAt = -1; _held = g.Input.Buttons; m.In = Unpack(g.Input); return; }
        if (seen && (a.ActAt > view && (a.Act >> 3 & 3) != 0 || Bound(a, t) || a.DownAt > view)) { /* the host already knows how it went; this picture is not there yet: hold the swing at its end, stand */ ActorState q = s; if ((q.Act & 7) != 0 && (q.Act >> 3 & 3) == 0) Fill(f, q, q.ActAt + (q.Times >> 12)); else Fill(f, q, view); }
        else if (_askAt < 0) Fill(f, a, t); else { Fill(f, a, t); Put(f, _guessed, t); }
        f.Rest -= seconds; bool strikes = f.Attack != Attack.None; if (_struck && !strikes) f.Rest = Tuning.BiteGap * Tuning.SizeTime(m.R); _struck = strikes; ushort now = g.Input.Buttons; m.In = Unpack(g.Input); m.In.Bite = m.In.Sweep = m.In.Dash = m.In.Stomp = m.In.Atomic = false; ushort fresh = (ushort)(now & ~_held & (Bite | Sweep | Dash | Stomp | Atomic)); _held = now;
        if (fresh != 0 && _askAt < 0 && m.Alive)
        {
            m.In.Bite = (fresh & Bite) != 0; m.In.Sweep = (fresh & Sweep) != 0; m.In.Dash = (fresh & Dash) != 0; m.In.Stomp = (fresh & Stomp) != 0; m.In.Atomic = (fresh & Atomic) != 0; bool was = f.Attack != Attack.None; float sw = f.SweepT, kx = m.KnockX, kz = m.KnockZ, vy = m.Vy; bool air = m.Air; Brawl.Ask(World, m.Id); m.KnockX = kx; m.KnockZ = kz; m.Vy = vy; m.Air = air;
            if (!was && f.Attack != Attack.None || sw < 0 && f.SweepT >= 0) { _askAt = t + 1; _guessed = default; _guessed.Act = (int)f.Attack; _guessed.Times = Long(f.Wind) | Long(f.Contact) << 12; _guessed.Times2 = Long(f.Hold) | Long(f.Recoil) << 12; _guessed.Tied = f.Victim & 63; _guessed.SweepAt = f.SweepT >= 0 ? t : 0; _guessed.SweepTimes = Ticks(f.SweepWind) | Ticks(f.SweepTurn) << 10 | Ticks(f.SweepEnd) << 20; }
        }
        Brawl.Shine(World, m.Id, seconds); m.Powers.SetActive(Power.Ray, f.Beam.Lit);
    }
    /// <summary>The host's last word about my swing is a round trip old: by now a hold that ran its time has let go, and a recoil is over.</summary>
    private static void Ahead(ref ActorState a, int t)
    {
        if ((a.Act & 7) == 0) return; int phase = a.Act >> 3 & 3, hold = a.Times2 & 4095, recoil = a.Times2 >> 12; if (phase == 1 && t >= a.ActAt + hold) { a.Act = a.Act & ~(3 << 3) | 2 << 3; a.ActAt += hold; phase = 2; } if (phase == 2 && t >= a.ActAt + recoil) { a.Act &= ~31; a.ActAt += recoil; }
    }
    private void Put(Fighter f, in ActorState q, int t)
    {
        const float dt = World.Dt; if ((q.Act & 7) != 0) { f.Attack = (Attack)(q.Act & 7); f.Phase = Phase.Reach; f.Wind = (q.Times & 4095) * dt; f.Contact = (q.Times >> 12) * dt; f.Victim = Known(q.Tied); f.T = MathF.Min(MathF.Max(0, t - _askAt + 1) * dt, f.Contact); if (f.Victim < 0) f.Attack = Attack.None; }
        if (q.SweepAt > 0) { f.SweepWind = (q.SweepTimes & 1023) * dt; f.SweepTurn = (q.SweepTimes >> 10 & 1023) * dt; f.SweepEnd = (q.SweepTimes >> 20 & 1023) * dt; f.SweepT = (t - q.SweepAt) * dt; f.M.Powers.SetActive(Power.Sweep, true); }
    }

    /// <summary>What the fight does to the own body's walk in a guessed step, as Brawl does it on the host after the step.</summary>
    private void GuessFight(ref ActorState s, Monster g, in PlayerInput input, int tick)
    {
        ushort b = input.Buttons; bool bound = Bound(s, tick), busy = (s.Act & 7) != 0 || s.ChargeAt > 0 || s.SweepAt > 0 && tick < s.SweepAt + (s.SweepTimes & 1023) + (s.SweepTimes >> 10 & 1023) + (s.SweepTimes >> 20 & 1023); if (!busy) s.GuardYaw = (b & Guard) != 0 ? input.AimYaw : Brawl.Shies(g.Id, g.X, g.Z, input.MoveX / 127f, input.MoveZ / 127f) is var shy && float.IsNaN(shy) ? 65536 : Turn16(shy);
        if (tick >= s.DownAt && tick < s.DownEnd || tick < s.StunEnd || tick < s.ProneEnd || Six(s.Tied, 2) >= 0 || busy && (s.Act & 7) == 0) g.RootedFor = MathF.Max(g.RootedFor, 0.05f); if (tick > s.DashAt && tick <= s.DashEnd && s.DashEnd > 0) { float kl = MathF.Sqrt(g.KnockX * g.KnockX + g.KnockZ * g.KnockZ) + 1e-3f, hold = tick == s.DashEnd ? 0.45f : g.Air ? 1 : Tuning.DashSpeed(g.R) * g.R / kl; if (bound) s.DashEnd = tick; else { g.KnockX *= hold; g.KnockZ *= hold; } }   /* a leap keeps its speed to its end */ if (bound || busy) return;
        if ((b & Breath) != 0 && (s.Levels >> 2 * (int)Power.Ray & 3) > 0 && s.Heat > 40 && tick >= s.LockEnd) { g.RootedFor = MathF.Max(g.RootedFor, 0.05f); return; }
        if ((b & Dash) != 0 && (s.Levels >> 2 * (int)Power.Dash & 3) > 0 && tick >= s.Wait1 && !g.Air && s.MoveK > 550) { float x = input.MoveX / 127f, z = input.MoveZ / 127f, l = MathF.Sqrt(x * x + z * z); if (l < 0.1f) { x = MathF.Sin(g.Yaw); z = MathF.Cos(g.Yaw); l = 1; } float k = Tuning.DashSpeed(g.R) * g.R; g.KnockX = x / l * k; g.KnockZ = z / l * k; s.Wait1 = tick + 300; s.DashAt = tick; s.DashEnd = tick + Ticks(Tuning.DashLast(g.R)); }
        else if ((b & Stomp) != 0 && (s.Levels >> 2 * (int)Power.Stomp & 3) > 0 && tick >= s.Wait2 && !g.Air && g.Wade < 0.8f && s.MoveK > 550) { g.Air = true; g.Vy = MathF.Sqrt(2 * Growth.Gravity(g.R) * Tuning.StompJump * g.R); s.Wait2 = tick + 400; }
        if ((b & Sweep) != 0 && (s.Levels >> 2 * (int)Power.Sweep & 3) > 0 && tick >= s.Wait3) g.RootedFor = MathF.Max(g.RootedFor, 0.05f);
    }
}
