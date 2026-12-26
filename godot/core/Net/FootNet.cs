#nullable enable
using System;
using System.Collections.Generic;
using Deepmaw.Core;
using Deepmaw.Core.Combat;
using Deepmaw.Core.Modes;

namespace Deepmaw.Net;

/// <summary>
/// Survival together (PartyKind.Survive): two to four people on foot, the monsters all belong to the host's rules (core/Modes/Survival.cs). The people are actors behind the monsters (OnFoot + seat); a guest guesses its own person ahead by the
/// same Walk the host runs, and everything that is not walking (a flare, a car that rings, a manhole, who is hunted, who is down) comes from the host with its step. The guest's Survival is never stepped: it is filled, so a picture reads the same
/// object as alone.
/// </summary>
public sealed partial class WorldSim
{
    public const int OnFoot = 24, Walker = 8; private const byte PFoot = 14; private enum Said { News, Used, Flare, Alarm, Hunter, Land, Sum }
    /// <summary>the rules of Survival, null in every other mode; on a guest it shows the host's word</summary>
    public Survival? Foot { get; private set; }
    /// <summary>the person of this seat, null: nobody</summary>
    public Person? At(int seat) { if (Foot != null) foreach (Person p in Foot.People) if (_walk[p.No] == seat) return p; return null; }
    private readonly int[] _walk = { -1, -1, -1, -1 }, _keys = new int[4], _outAt = new int[4]; private readonly int[,] _pressed = new int[4, 3]; private readonly int[] _mood = new int[NetConst.MaxActors]; private int _spots, _flares, _alarms, _told; private bool _landed;
    public bool Is(int actor) => Foot != null && actor >= OnFoot && actor < OnFoot + 4;

    private void FootBegins(PartySetup party)
    {
        Setup s = party.Rules(); Foot = new Survival(World, s, World.Town!) { Follows = !_host, Waits = true }; Foot.Settle(World.Town!, s.Seed); Array.Fill(_mood, -1); _used = new bool[Foot.Spots.Count]; if (Hunted) { Foot.Hunted = true; while (Foot.People.Count < Roster.Length) Foot.Join(); foreach (Person p in Foot.People) p.Gone = true; if (_host) Foot.Prey = new Prey(Foot, Foot.Hunters[0]); } foreach (Survival.Hunter h in Foot.Hunters) Take(h.M.Id);
    }
    private bool[] _used = Array.Empty<bool>();

    /// <summary>what this person wants, as the keys that travel (test players)</summary>
    public static PlayerInput Pack(Person p) { float l = MathF.Max(1, MathF.Sqrt(p.MoveX * p.MoveX + p.MoveZ * p.MoveZ)); return Pack(new Command { MoveX = p.MoveX / l, MoveZ = p.MoveZ / l, Run = p.WantSprint, Down = p.WantCrouch, Jump = p.WantDive, Sweep = p.WantUse || p.Holds, Atomic = p.WantFlare, AimYaw = p.FlareYaw }); }

    // ---- host
    private int FootJoin(int seat)
    {
        Survival g = Foot!; Person? p = null; foreach (Person q in g.People) if (_walk[q.No] == -2 - seat) p = q; if (p == null) { p = g.People.Count == 1 && _walk[0] == -1 ? g.Person : g.Join(); } _walk[p.No] = seat; p.Gone = false; TakePerson(p); PutPerson(p, _a[OnFoot + p.No]); Sat(seat, OnFoot + p.No); return OnFoot + p.No;
    }
    private void FootLeave(int seat) { foreach (Person p in Foot!.People) if (_walk[p.No] == seat) { _walk[p.No] = -2 - seat; if (_host) Craft?.Lost(p); p.MoveX = p.MoveZ = 0; p.WantSprint = p.WantCrouch = p.Holds = false; } }
    private void FootInputs(ReadOnlySpan<PlayerInput> inputs)
    {
        foreach (Person p in Foot!.People)
        {
            int s = _walk[p.No]; if (s < 0 || s >= inputs.Length) continue; PlayerInput q = inputs[s]; Voted(s, (q.Buttons & Yes) != 0); if (Frozen) { q.MoveX = q.MoveZ = 0; q.Buttons = 0; } Wish(p, q, _keys[p.No]); Crafts(p, q, _keys[p.No]);
            bool Press(int key, int k) { bool now = (q.Buttons & key) != 0 && (_keys[p.No] & key) == 0 && _tick - _pressed[p.No, k] > 18; if (now) _pressed[p.No, k] = _tick; return now; }   // a lost packet must not make two flares of one key
            p.WantUse = Press(Sweep, 0); p.WantFlare = Press(Atomic, 1); if (p.WantFlare && Craft != null && Craft.HandsOver(p)) p.WantFlare = false; /* at the helm with somebody along it gives the helm away */ p.Holds = (q.Buttons & Sweep) != 0; _keys[p.No] = q.Buttons;
        }
    }
    /// <summary>What a key means on foot: run, crouch (the key that dives), jump or bite to throw oneself aside. The rest is not guessed.</summary>
    private static void Wish(Person p, in PlayerInput q, int held) { p.MoveX = q.MoveX / 127f; p.MoveZ = q.MoveZ / 127f; p.WantSprint = (q.Buttons & Run) != 0; p.WantCrouch = (q.Buttons & Down) != 0; p.WantDive = (q.Buttons & ~held & (Jump | Bite)) != 0; p.FlareYaw = q.AimYaw * (Num.Tau / 65536); }
    /// <summary>With a maker one can jump, and throw what is in the hands; the bite key throws oneself aside only with empty hands.</summary>
    private void Crafts(Person p, in PlayerInput q, int held) { if (Craft == null) return; int now = q.Buttons & ~held; p.AimYaw = p.FlareYaw; p.AimPitch = q.AimPitch / 127f * (MathF.PI / 2); p.WantJump = (now & Jump) != 0; bool full = Craft.InHand(p) != null; p.WantDive = !full && (now & Bite) != 0; p.WantThrow = full && (now & Bite) != 0; }

    private void FootTakes()
    {
        Survival g = Foot!; foreach (Person p in g.People) { TakePerson(p); PutPerson(p, _a[OnFoot + p.No]); }
        for (int i = 0; i < g.Spots.Count; i++) if (g.Spots[i].Used && !_used[i]) { _used[i] = true; Tell(Said.Used, i); }
        if (g.FlaresThrown > _flares) { _flares = g.FlaresThrown; Tell(Said.Flare, _flares, Q(g.FlareX), Q(g.FlareZ)); } if (g.Alarms > _alarms) { _alarms = g.Alarms; Tell(Said.Alarm, _alarms, Q(g.AlarmX), Q(g.AlarmZ)); } if (g.Rescue >= 0 && !_landed) { _landed = true; Tell(Said.Land, 0, Q(g.LandX), Q(g.LandZ)); }
        foreach (Survival.Hunter h in g.Hunters) { int m = (int)h.State | h.Prey << 4; if (m != _mood[h.M.Id]) { _mood[h.M.Id] = m; Tell(Said.Hunter, h.M.Id, m); } }
        for (; _told < g.Notices.Count; _told++) { Notice q = g.Notices[_told]; Tell(Said.News, (int)q.What, q.Who + 1, q.Whom + 1); }
        foreach (Person p in g.People) if (!p.Alive && _outAt[p.No] == 0) _outAt[p.No] = _tick;
    }
    private void Tell(Said what, int b = 0, int c = 0, int d = 0) => _new.Add(new WorldEvent { Kind = PFoot, A = (int)what, B = _tick, C = b, D = c, E = d });

    private void TakePerson(Person p)
    {
        ref ActorState a = ref _a[OnFoot + p.No]; int tick = _tick; bool was = (a.Act & 1) != 0; a.X = Q(p.X); a.Y = Q(p.Y); a.Z = Q(p.Z); a.VX = Q(p.Vx); a.VY = 0; a.VZ = Q(p.Vz); a.Yaw = Turn16(p.Yaw); a.AimYaw = Turn16(p.FlareYaw); a.Size = (int)(Person.BodyR * NetConst.SizeUnit); a.Species = Walker; a.Seat = _walk[p.No] >= 0 ? _walk[p.No] : -1;
        a.Flags = p.Alive ? (int)ActorFlags.Alive : 0; a.Turning = (int)MathF.Round(p.Crouch * 1000); a.Food = (int)MathF.Round(p.Stamina * 20000); a.Heat = Clock(p.Winded); a.Rooted = Clock(p.DiveLeft); a.Depth = Clock(p.DiveWait); a.MoveK = Clock(p.Under); a.Sunk = Clock(p.Safe); a.GuardYaw = Clock(p.LidWait); a.Speedy = p.Flares; a.FallEnd = Clock(p.Bleed); a.StunEnd = (int)MathF.Round(p.Help * 1000); a.Eaten = p.Helped; a.Falls = p.Falls;
        a.Act = (p.Down ? 1 : 0) | (p.Aboard ? 2 : 0) | (p.Gone ? 4 : 0) | (p.Holds ? 8 : 0) | _keys[p.No] << 8; if (p.Alive) a.Health = 1000; else if (a.Health >= 0) a.Health = -tick; if (p.Down != was) { if (p.Down) a.DownAt = tick; else a.DownEnd = tick; }
        if (Craft != null) { a.VY = Q(p.Vy); if (p.Air) a.Flags |= (int)ActorFlags.Air; a.KnockX = Q(p.From); a.KnockZ = (int)(Craft.ChargeOf(p) * 100); a.AimPitch = (int)(p.AimPitch * 1000); a.Stride = Placed(Craft.Doings.Riding(p.No)); a.Heavy = Placed(Craft.Doings.Holding(p.No)); }
    }
    private static int Clock(float s) => Math.Max(0, (int)MathF.Round(s * NetConst.Rate));
    private static void PutPerson(Person p, in ActorState a)
    {
        const float s = 1f / NetConst.Rate; p.X = NetConst.At(a.X); p.Y = NetConst.At(a.Y); p.Z = NetConst.At(a.Z); p.Vx = NetConst.At(a.VX); p.Vz = NetConst.At(a.VZ); p.Yaw = a.Yaw * (Num.Tau / 65536); p.Crouch = a.Turning * 0.001f; p.Stamina = a.Food / 20000f; p.Winded = a.Heat * s; p.DiveLeft = a.Rooted * s; p.DiveWait = a.Depth * s; p.Under = a.MoveK * s; p.Safe = a.Sunk * s; p.LidWait = a.GuardYaw * s; p.Flares = a.Speedy; p.Bleed = a.FallEnd * s;
        p.Help = a.StunEnd * 0.001f; p.Helped = a.Eaten; p.Falls = a.Falls; p.Alive = (a.Flags & (int)ActorFlags.Alive) != 0; p.Down = (a.Act & 1) != 0; p.Aboard = (a.Act & 2) != 0; p.Gone = (a.Act & 4) != 0; p.Holds = (a.Act & 8) != 0; p.Vy = NetConst.At(a.VY); p.Air = (a.Flags & (int)ActorFlags.Air) != 0; p.From = NetConst.At(a.KnockX);
    }

    private void FootBefore() { _nowTick = _tick; Survival g = Foot!; if (Stage == PartyPhase.Countdown && _tick >= _startTick) { Stage = PartyPhase.Play; g.Waits = false; } }
    private void FootAfter()
    {
        Survival g = Foot!; foreach (Person p in g.People) { int s = _walk[p.No], seat = s >= 0 ? s : -2 - s; if ((uint)seat >= (uint)Roster.Length) continue; SeatState q = Roster[seat]; bool here = s >= 0, may = !here && (Waiting?.Invoke(seat) ?? false); if (here != q.In || may != q.Waiting) { q.In = here; q.Waiting = may; q.Yes &= here; Seat(seat, q); if (!here && !may && !p.Gone) g.Quit(p); } }
        FootTakes(); if (Stage == PartyPhase.Play && g.Ending != Ending.None) Finish(Craft != null && !g.Escaped && g.Ending == Ending.Won && g.Elapsed < g.Setup.Length ? PartyEnd.Driven : g.Escaped ? PartyEnd.Rescued : g.Ending == Ending.Won ? PartyEnd.Time : PartyEnd.Swallowed);
    }
    private void FootStart() { Survival g = Foot!;  for (int i = 1; i < g.People.Count; i++) g.Beside(g.People[i]); foreach (Person p in g.People) { p.Stamina = 1; p.Flares = 2; p.Safe = 2.5f; } }
    /// <summary>host: who got away first, then who lived, then who lasted longest. Kills: whom it helped up; Devoured: seconds it lasted</summary>
    private void FootRank()
    {
        Standings.Clear(); Survival g = Foot!; foreach (Person p in g.People) if (!Roles || _walk[p.No] != -1) Standings.Add(new Standing { Actor = OnFoot + p.No, Alive = p.Alive && !p.Gone, Player = true, R = Person.BodyR, PeakR = p.Aboard ? 1 : 0, Kills = p.Helped, Falls = p.Falls, Devoured = p.Alive ? g.Elapsed : MathF.Max(0, (_outAt[p.No] - _startTick) / (float)NetConst.Rate) });
        if (Roles) foreach (Survival.Hunter h in g.Hunters) if (_seat[h.M.Id] is >= 0 or <= -2) { Maker.Mood? q = Craft?.Moods.Find(q => q.Hunter == h); Standings.Add(new Standing { Actor = h.M.Id, Alive = Craft == null || q is { Off: false, Trapped: false }, Player = true, Species = h.M.Species, R = h.M.R, PeakR = g.Ending == Ending.Lost ? 2 : 0, Kills = h.Ate, Devoured = g.Ending == Ending.Lost ? 9999 : 0 }); } /* the monsters have won if nobody on foot is left */
        Standings.Sort((a, b) => { int c; if ((c = b.PeakR.CompareTo(a.PeakR)) != 0 || (c = b.Alive.CompareTo(a.Alive)) != 0 || (c = b.Devoured.CompareTo(a.Devoured)) != 0) return c; return a.Actor.CompareTo(b.Actor); }); for (int i = 0; i < Standings.Count; i++) { Standing s = Standings[i]; s.Place = i + 1; Standings[i] = s; }
        if (_host) Tell(Said.Sum, (int)(MathF.Min(g.Nearest, 9999) * 64), g.Chases | g.Shaken << 12, g.Searches | g.Lids << 12);
    }

    // ---- guest
    private readonly List<WorldEvent> _foot = new(); private Person? _self;
    private void PredictPerson(ref ActorState s, in PlayerInput input, int tick)
    {
        Person p = _self ??= new Person(); if (Craft != null && Own >= OnFoot) p.No = Own - OnFoot; int events = World.Events.Count; PutPerson(p, s); int held = s.Act >> 8; Wish(p, input, held); if (Craft != null) { Crafts(p, input, held); p.WantThrow = false; } /* throwing is the host's word */ long shown = World.Tick; World.At(tick); bool helm = Craft != null && Helm(p, tick); if (Craft != null) Craft.Off = s.Stride == 0; if (Craft != null && s.Stride != 0 && !helm) { /* along on something: it goes on as it went */ p.X += p.Vx * World.Dt; p.Y += p.Vy * World.Dt; p.Z += p.Vz * World.Dt; } else if (p.Alive && !p.Aboard) Foot!.Walk(p, World.Dt); if (Craft != null) Craft.Off = false; if (helm) Helmed(tick); World.At(shown); if (Craft != null) { World.Events.RemoveRange(events, World.Events.Count - events); s.VY = Q(p.Vy); s.Flags = p.Air ? s.Flags | (int)ActorFlags.Air : s.Flags & ~(int)ActorFlags.Air; s.KnockX = Q(p.From); }
        s.X = Q(p.X); s.Y = Q(p.Y); s.Z = Q(p.Z); s.VX = Q(p.Vx); s.VZ = Q(p.Vz); s.Yaw = Turn16(p.Yaw); s.AimYaw = Turn16(p.FlareYaw); s.Turning = (int)MathF.Round(p.Crouch * 1000); s.Food = (int)MathF.Round(p.Stamina * 20000); s.Heat = Clock(p.Winded); s.Rooted = Clock(p.DiveLeft); s.Depth = Clock(p.DiveWait); s.MoveK = Clock(p.Under); s.Sunk = Clock(p.Safe); s.GuardYaw = Clock(p.LidWait); s.Act = s.Act & 247 | ((input.Buttons & Sweep) != 0 ? 8 : 0) | input.Buttons << 8;
    }
    private static void PersonBetween(ref ActorState a, in ActorState q, double view) { if (q.DownAt <= view && q.DownEnd <= view || q.DownAt == a.DownAt && q.DownEnd == a.DownEnd) { a.Act = q.Act; a.DownAt = q.DownAt; a.DownEnd = q.DownEnd; } if ((q.Flags & (int)ActorFlags.Alive) == 0 && -q.Health <= view) { a.Flags = q.Flags; a.Health = q.Health; } }
    private void FootShow(GuestSession s, float passed)
    {
        Survival g = Foot!; for (int i = 0; i < 4; i++)
        {
            if (Roles && i < Roster.Length && Roster[i].Actor is >= 0 and < OnFoot && i < g.People.Count) { g.People[i].Gone = true; continue; } /* plays the monster now: the person it was before must not stand about */
            ActorState a; float x, y, z; bool own = OnFoot + i == s.Actor, there = own; if (own) a = s.Own(out x, out y, out z); else there = s.Seen(OnFoot + i, out a, out x, out y, out z); if (!there || a.Species != Walker) continue; while (g.People.Count <= i) g.People.Add(new Person { No = g.People.Count }); Person p = g.People[i]; float ox = p.X, oz = p.Z; int help = p.No; PutPerson(p, a); p.X = x; p.Y = y; p.Z = z; _walk[i] = a.Seat;
            if (own && s.Seen(OnFoot + i, out ActorState t, out _, out _, out _)) { p.Down = (t.Act & 1) != 0; p.Aboard = (t.Act & 2) != 0; p.Alive = (t.Flags & (int)ActorFlags.Alive) != 0; p.Bleed = t.FallEnd / (float)NetConst.Rate; p.Help = t.StunEnd * 0.001f; p.Flares = t.Speedy; if (Craft != null) { a.Stride = t.Stride; a.Heavy = t.Heavy; Craft.Charges(p, t.KnockZ / 100f); } }   // what happens to me is shown when it is shown on the others
            float way = MathF.Abs(p.X - ox) + MathF.Abs(p.Z - oz); if (way < 5) p.Moved += way; if (own) { p.WantCrouch = (s.Input.Buttons & Down) != 0; p.WantSprint = (s.Input.Buttons & Run) != 0; }
            if (Craft != null) { Rides(p, a.Stride, a.Heavy, s.ViewTick); p.AimPitch = a.AimPitch * 0.001f; p.AimYaw = p.FlareYaw; }
        }
        double view = s.ViewTick; for (int i = 0; i < _foot.Count; i++) { WorldEvent e = _foot[i]; if (e.B > view) continue; _foot.RemoveAt(i--); Shown1(e, view); }
        if (Stage == PartyPhase.Play) { float t = (float)Math.Max(0, (view - _startTick) / NetConst.Rate); if (g.Rescue >= 0) g.Rescue = MathF.Max(0, Survival.RescueTime - (float)(view - _landTick) / NetConst.Rate); g.Elapsed = t; g.Waits = false; foreach (Person p in g.People) if (p.Here) foreach (Survival.Hunter h in g.Hunters) g.Nearest = MathF.Min(g.Nearest, MathF.Sqrt((h.M.X - p.X) * (h.M.X - p.X) + (h.M.Z - p.Z) * (h.M.Z - p.Z))); }
    }
    private int _landTick;
    private void Shown1(in WorldEvent e, double view)
    {
        Survival g = Foot!; float at = (e.B - _startTick) / (float)NetConst.Rate, x = NetConst.At(e.D), z = NetConst.At(e.E); switch ((Said)e.A)
        {
            case Said.News: if ((uint)e.C <= (uint)News.Died && g.Notices.Count < 512) g.Notices.Add(new Notice(at, (News)e.C, e.D - 1, e.E - 1, 0)); if ((News)e.C == News.Spotted) g.Chases++; break;
            case Said.Used: if ((uint)e.C < (uint)g.Spots.Count) { Spot q = g.Spots[e.C]; q.Used = true; g.Spots[e.C] = q; } break;
            case Said.Flare: g.FlaresThrown = e.C; g.FlareX = x; g.FlareZ = z; g.FlareAt = at; break; case Said.Alarm: g.Alarms = e.C; g.AlarmX = x; g.AlarmZ = z; g.AlarmAt = at; break;
            case Said.Hunter: foreach (Survival.Hunter h in g.Hunters) if (h.M.Id == e.C) { h.State = (Hunt)Math.Clamp(e.D & 15, 0, (int)Hunt.Gone); h.Prey = Math.Clamp(e.D >> 4, 0, 3); } break;
            case Said.Land: _landTick = e.B; g.LandX = x; g.LandZ = z; g.Rescue = Survival.RescueTime; break;
            case Said.Sum: g.Nearest = e.C / 64f; g.Chases = e.D & 4095; g.Shaken = e.D >> 12; g.Searches = e.E & 4095; g.Lids = e.E >> 12; break;
        }
    }
}
