#nullable enable
using System;
using System.Collections.Generic;
using Deepmaw.Core;

namespace Deepmaw.Net;

/// <summary>
/// Joins the real world (core/Sim, Monster, Food) to the sessions. Host and guest build the same World from the same seed. On the host it steps the world and writes down what is gone for good; on a guest it
/// takes that over, puts the others where the session shows them, and guesses the own body's way with Monster.Move, the very code the host uses.
/// Between two steps the host keeps what a guest guesses in the integers of ActorState as well, so both start each step from the same numbers.
/// </summary>
public sealed partial class WorldSim : INetSim
{
    public const byte Gone = 1, Fallen = 2, New = 3, Bitten = 16, Outgrown = 22 /* somebody leaves the Earth: what stands now is what is seen of it from then on */; public const ushort Run = 1, Jump = 2, Bite = 4, Sweep = 8, Breath = 16, Guard = 32, Up = 64, Down = 128, Dash = 256, Stomp = 512, Atomic = 1024, /* ready in the lobby, another match at the end */ Yes = 2048;
    public readonly World World; private readonly bool _host; private readonly ActorState[] _a = new ActorState[NetConst.MaxActors]; private readonly int[] _seat = new int[NetConst.MaxActors]; private readonly List<WorldEvent> _new = new(256); private int _taken; private bool[] _was = Array.Empty<bool>(), _lay = Array.Empty<bool>(); private Monster? _guess;
    /// <summary>born: makes the body of a player who comes to that seat (species as asked)</summary>
    public WorldSim(World world, bool host, Func<int, int, Monster>? born = null, PartySetup? party = null) { World = world; Party = party; _host = host; Array.Fill(_seat, -1); _make = born ?? ((seat, species) => Shore(world, seat, species)); Watch(); _first = _seen; for (int i = 0; i < world.Monsters.Count; i++) Take(i); if (party is { Kind: PartyKind.Make }) MakeBegins(); else if (party is { Kind: PartyKind.Survive }) FootBegins(party); else if (party is { Kind: PartyKind.Story }) StoryBegins(party); else if (party != null) { world.Match = Match = new Core.Modes.Match(world, party.Rules(), Brawl, world.Town, host); } if (host) { if (party == null) { world.Systems.Add(Brawl); world.Systems.Add(new Rules { S = this }); } Brawl.Eyes = Eyes; } else Brawl.Open = false; ForcesBegin(); TownBegins(); }
    private readonly Func<int, int, Monster> _make;
    /// <summary>side by side on the beach</summary>
    public static Monster Shore(World w, int seat, int species, float r = 0.4f) { float th = 1 + seat * MathF.Max(6, 3.2f * r) / w.Island.CoastAt(1), d = w.Island.CoastAt(th) - (6 + 3 * r); return new Monster((Species)Math.Clamp(species, 0, 3), MathF.Cos(th) * d, MathF.Sin(th) * d, r, MathF.Atan2(-MathF.Cos(th), -MathF.Sin(th))); }

    public static PlayerInput Pack(in Command c)
    {
        int b = (c.Run ? Run : 0) | (c.Jump ? Jump : 0) | (c.Bite ? Bite : 0) | (c.Sweep ? Sweep : 0) | (c.Breath ? Breath : 0) | (c.Guard ? Guard : 0) | (c.Up ? Up : 0) | (c.Down ? Down : 0) | (c.Dash ? Dash : 0) | (c.Stomp ? Stomp : 0) | (c.Atomic ? Atomic : 0);
        return new PlayerInput { MoveX = (sbyte)Math.Clamp(MathF.Round(c.MoveX * 127), -127, 127), MoveZ = (sbyte)Math.Clamp(MathF.Round(c.MoveZ * 127), -127, 127), AimYaw = (ushort)Turn16(c.AimYaw), AimPitch = (sbyte)Math.Clamp(MathF.Round(c.AimPitch / (MathF.PI / 2) * 127), -127, 127), Buttons = (ushort)b };
    }
    public static Command Unpack(in PlayerInput p) => new() { MoveX = p.MoveX / 127f, MoveZ = p.MoveZ / 127f, AimYaw = p.AimYaw * (Num.Tau / 65536), AimPitch = p.AimPitch / 127f * (MathF.PI / 2), Run = (p.Buttons & Run) != 0, Jump = (p.Buttons & Jump) != 0, Bite = (p.Buttons & Bite) != 0, Sweep = (p.Buttons & Sweep) != 0, Breath = (p.Buttons & Breath) != 0, Guard = (p.Buttons & Guard) != 0, Up = (p.Buttons & Up) != 0, Down = (p.Buttons & Down) != 0, Dash = (p.Buttons & Dash) != 0, Stomp = (p.Buttons & Stomp) != 0, Atomic = (p.Buttons & Atomic) != 0 };

    // ---- host
    public void Step(int tick, ReadOnlySpan<PlayerInput> inputs)
    {
        _tick = tick; int before = World.Events.Count; for (int i = 0; i < Math.Min(World.Monsters.Count, NetConst.MaxActors); i++) { int s = _seat[i]; if (s >= 0 && s < inputs.Length) { PlayerInput p = inputs[s]; if (Party != null) { Voted(s, (p.Buttons & Yes) != 0); if (Frozen) { p.MoveX = p.MoveZ = 0; p.Buttons = 0; } if (Story is { World.Fights: null } || Roles) { if (Hunted) _nextLock = (p.Buttons & Sweep) != 0; /* the aim goes to the next one */ p.Buttons &= Plain; } } World.Monsters[i].In = Unpack(p); } }
        if (Foot != null) { FootInputs(inputs); FootBefore(); if (Craft != null) MakeBefore(); } else if (Story != null) StoryBefore(); else PartyBefore(); World.At(tick - 1); /* the clock is counted, as on every guest: added up in small steps it ran 3 s away in half an hour */ World.Step(); if (Foot != null) { FootAfter(); if (Roles) RolesAfter(); if (Craft != null) MakeAfter(); if (Hunted) HuntedAfter(); } else if (Story != null) StoryAfter(); else PartyAfter(); int n = Math.Min(World.Monsters.Count, NetConst.MaxActors); for (int i = 0; i < n; i++) { Take(i); if (_seat[i] >= 0) { Put(World.Monsters[i], _a[i]); PutFight(World.Monsters[i], _a[i]); } } Missing(); TownStep(); Moments(before);
    }
    public int ActorCount => Foot != null ? OnFoot + Foot.People.Count : Math.Min(World.Monsters.Count, NetConst.MaxActors);
    public bool There(int i) => Foot == null || i >= OnFoot ? i < ActorCount && (Foot == null || _walk[i - OnFoot] != -1) : i < World.Monsters.Count;
    public ref ActorState Actor(int i) => ref _a[i];
    public int Join(int seat, int species)
    {
        if (Roles) return MakeJoin(seat); if (Foot != null) return FootJoin(seat); if (Story != null) return StoryJoin(seat);
        for (int i = 0; i < _seat.Length; i++) if (_seat[i] == -2 - seat) { _seat[i] = seat; World.Monsters[i].IsPlayer = true; Sat(seat, i); return i; }
        Monster m = World.Add(_make(seat, species)); m.IsPlayer = true; _seat[m.Id] = seat; Enter(m, false); Take(m.Id); Put(m, _a[m.Id]); Sat(seat, m.Id); return m.Id;
    }
    /// <summary>the body stays where it is, for its player to come back to or for the computer to take (core/Ai: IsPlayer is false now)</summary>
    public void Leave(int seat) { if (Roles) { MakeLeaves(seat); return; } if (Foot != null) { FootLeave(seat); return; } for (int i = 0; i < _seat.Length; i++) if (_seat[i] == seat) { _seat[i] = -2 - seat; World.Monsters[i].IsPlayer = false; World.Monsters[i].In = default; } }
    private void Take(int i)
    {
        Monster m = World.Monsters[i]; ref ActorState a = ref _a[i]; a.X = Q(m.X); a.Y = Q(m.Y); a.Z = Q(m.Z); a.VX = Q(m.Vx); a.VY = Q(m.Vy); a.VZ = Q(m.Vz); a.Yaw = Turn16(m.Yaw); a.AimYaw = Turn16(m.In.AimYaw); a.AimPitch = (int)(m.In.AimPitch * 1000);
        a.Size = NetConst.Pack(m.R, NetConst.SizeUnit); a.Flags = (m.Alive ? (int)ActorFlags.Alive : 0) | (m.Air ? (int)ActorFlags.Air : 0) | (m.Depth > 0.3f * m.R ? (int)ActorFlags.Water : 0) | (m.In.Run ? (int)ActorFlags.Run : 0); a.Food = (int)(1000 * m.Stomach / m.Mass);
        a.KnockX = Q(m.KnockX); a.KnockZ = Q(m.KnockZ); a.Heavy = (int)MathF.Round(m.Heavy * 4096); a.Stride = (int)MathF.Round(m.Stride * 4096); a.Rooted = (int)MathF.Round(m.RootedFor * NetConst.Rate); a.Species = (int)m.Species; a.Depth = Q(m.Depth); a.Sunk = Q(m.Sunk); a.Turning = (int)MathF.Round(m.Turning * 1000); a.Seat = _seat[i] >= 0 ? _seat[i] : -1; TakeFight(i, ref a);
    }
    private static void Put(Monster m, in ActorState a) { m.X = NetConst.At(a.X); m.Y = NetConst.At(a.Y); m.Z = NetConst.At(a.Z); m.Vx = NetConst.At(a.VX); m.Vy = NetConst.At(a.VY); m.Vz = NetConst.At(a.VZ); m.Yaw = a.Yaw * (Num.Tau / 65536); m.KnockX = NetConst.At(a.KnockX); m.KnockZ = NetConst.At(a.KnockZ); m.Heavy = a.Heavy / 4096f; m.Stride = a.Stride / 4096f; m.RootedFor = a.Rooted / (float)NetConst.Rate; m.Depth = NetConst.At(a.Depth); m.Sunk = NetConst.At(a.Sunk); m.Turning = a.Turning * 0.001f; m.Air = (a.Flags & (int)ActorFlags.Air) != 0; }

    // ---- what is gone for good. Compared with the last step in blocks, so it needs no word from whoever removes something and loses nothing
    private void Watch() { Food f = World.Food; if (_was.Length != f.Alive.Length) Array.Resize(ref _was, f.Alive.Length); Array.Copy(f.Alive, _was, f.Count); if (_lay.Length != f.Felled.Length) Array.Resize(ref _lay, f.Felled.Length); Array.Copy(f.Felled, _lay, f.Count); if (_bits.Length != f.Left.Length) Array.Resize(ref _bits, f.Left.Length); Array.Copy(f.Left, _bits, f.Count); _seen = f.Count; }
    private float[] _bits = System.Array.Empty<float>();
    private int _seen, _tick; private readonly int _first;
    private bool _left;
    private void Missing()
    {
        Food f = World.Food; if (_was.Length < f.Alive.Length) Array.Resize(ref _was, f.Alive.Length); for (int i = _seen; i < f.Count; i++) { _was[i] = true; _new.Add(new WorldEvent { Kind = New, A = i, B = f.Kind[i] + 1, C = Q(f.X[i]), D = Q(f.Z[i]), E = NetConst.Pack(f.Size[i], 4096) }); if (Story != null) Sails(i); } _seen = f.Count;   // torn flesh, prizes: in the order in which they came
        if (_lay.Length < f.Felled.Length) Array.Resize(ref _lay, f.Felled.Length);   // trees that went over, before what is gone: a tree can do both in one step
        for (int b = 0; b < f.Count; b += 512) { int n = Math.Min(512, f.Count - b); if (f.Felled.AsSpan(b, n).SequenceEqual(_lay.AsSpan(b, n))) continue; for (int i = b; i < b + n; i++) if (f.Felled[i] && !_lay[i]) { _lay[i] = true; _new.Add(new WorldEvent { Kind = Fallen, A = i, B = Turn16(f.FallYaw[i]) }); } }
        if (_bits.Length < f.Left.Length) { int was = _bits.Length; Array.Resize(ref _bits, f.Left.Length); Array.Fill(_bits, 1, was, _bits.Length - was); }   // what has lost a bite
        for (int b = 0; b < f.Count; b += 512) { int n = Math.Min(512, f.Count - b); if (f.Left.AsSpan(b, n).SequenceEqual(_bits.AsSpan(b, n))) continue; for (int i = b; i < b + n; i++) if (f.Left[i] != _bits[i]) { _bits[i] = f.Left[i]; if (f.Alive[i]) _new.Add(new WorldEvent { Kind = Bitten, A = i, B = (int)MathF.Round(f.Left[i] * 255) }); } }
        if (!_left && World.Isles?.Skies is { Then: { } t }) { _left = true; for (int i = 0; i < t.Length; i++) if (_was[i] && !t[i]) { _was[i] = false; _new.Add(new WorldEvent { Kind = Gone, A = i }); } _new.Add(new WorldEvent { Kind = Outgrown }); }   // first the last meals on it, then the word; what follows is only struck from the rules
        for (int b = 0; b < f.Count; b += 512) { int n = Math.Min(512, f.Count - b); if (f.Alive.AsSpan(b, n).SequenceEqual(_was.AsSpan(b, n))) continue; for (int i = b; i < b + n; i++) if (_was[i] && !f.Alive[i]) { _was[i] = false; _new.Add(new WorldEvent { Kind = Gone, A = i }); } else _was[i] = f.Alive[i]; }
    }
    public int TakeEvents(Span<WorldEvent> into) { int n = Math.Min(into.Length, _new.Count - _taken); for (int i = 0; i < n; i++) into[i] = _new[_taken + i]; _taken += n; if (_taken == _new.Count) { _new.Clear(); _taken = 0; } return n; }

    // ---- guest
    int _shows; // pictures since it came, up to half a second: what it is told of before that happened long ago
    public void Apply(in WorldEvent e)
    {
        if (_soon.Count > 4096 || _foot.Count > 4096 || _tale.Count > 4096 || _hits.Count - _hitAt > 60000 || e.Kind == New && World.Food.Count > 200000) return; /* no honest host is that far ahead */ if (e.Kind >= WorldEvent.Moment) { _soon.Add(e); return; } if (e.Kind == Dented) { World.Crowd?.Heed(e.B, e.C, e.D, e.E, e.F, e.G, e.H, e.I); return; } if (e.Kind == Thrown) { if (_thrown.Count < 20000) _thrown.Add(e); return; } if (e.Kind is Struck or Sum or Rooms or Dug or Took) { _hits.Add(e); return; } if (e.Kind is >= PStart and <= POver) { PartyApply(e); return; } if (e.Kind == PName) { if ((uint)e.A < (uint)Names.Length) { Known(); Names[e.A] = CardText.Of(e); } return; } if (e.Kind == PMake) { MakeApply(e); return; } if (e.Kind == PFoot) { _foot.Add(e); return; } if (e.Kind == PStory && e.A == (int)Tale.Wall) { WallFalls(e.C); return; } if (e.Kind == PStory && e.A == (int)Tale.Hall) { Story?.Fort?.Fell(e.C); return; } if (e.Kind == PStory) { _tale.Add(e); return; } if (e.Kind == New) { if (e.A == World.Food.Count) { float nx = NetConst.At(e.C), nz = NetConst.At(e.D); if (!ToShore(e, nx, nz)) World.Food.Add((FoodKind)(e.B - 1), nx, World.Island.HeightAt(nx, nz), nz, e.A * 2.4f % Num.Tau, NetConst.Unpack(e.E, 4096)); } return; }
        if (e.Kind == Fallen) { Food t = World.Food; if ((uint)e.A < (uint)t.Count && !t.Felled[e.A]) { t.Fell(e.A, e.B * (Num.Tau / 65536)); World.Emit(EventKind.Fell, t.X[e.A], t.Y[e.A], t.Z[e.A], t.Size[e.A], -1, e.A); } return; }
        if (e.Kind == Bitten) { Food t = World.Food; if ((uint)e.A < (uint)t.Count && t.Alive[e.A]) { t.Left[e.A] = e.B / 255f; int who = -1; float near = float.MaxValue; foreach (Monster m in World.Monsters) { float dx = m.X - t.X[e.A], dz = m.Z - t.Z[e.A], d = (dx * dx + dz * dz) / (m.R * m.R); if (m.Alive && d < near) { near = d; who = m.Id; } } World.Emit(EventKind.Nibble, t.X[e.A], t.Y[e.A], t.Z[e.A], t.Size[e.A], who, e.A); } return; }
        if (e.Kind == Outgrown) { World.Isles?.Skies?.Keep(); return; } if (e.Kind == Gone && World.Isles?.Skies is { Then: { } then } && (uint)e.A < (uint)then.Length) { _meal.Remove(e.A); World.Food.Remove(e.A); return; }   // nobody ate it: no picture, no sound
        if (e.Kind == Gone && _meal.Remove(e.A)) { MealsRight++; return; }   // eaten in this picture already
        if (e.Kind != Gone || (uint)e.A >= (uint)World.Food.Count || !World.Food.Alive[e.A]) return; Food f = World.Food; int by = -1; float best = float.MaxValue;
        foreach (Monster m in World.Monsters) { float dx = m.X - f.X[e.A], dz = m.Z - f.Z[e.A], d = (dx * dx + dz * dz) / (m.R * m.R); if (m.Alive && d < best) { best = d; by = m.Id; } }   // the picture and the sound want to know who; not worth sending
        f.Remove(e.A); if (best > 64 && DroveOff(e.A) || Core.Bites.Is(f.Kind[e.A]) && (best > 9 || _shows < 30) /* bitten off long ago, told to somebody who has just come: no lump flies to anybody */) return; if (by >= 0 && f.Fit(e.A) >= Growth.EatMin * World.Monsters[by].R) World.Monsters[by].Noted(World, e.A); World.Emit(by >= 0 && f.Fit(e.A) < Growth.EatMin * World.Monsters[by].R ? EventKind.Crush : EventKind.Eat, f.X[e.A], f.Y[e.A], f.Z[e.A], f.Size[e.A], by, e.A);
    }
    public void PredictOwn(ref ActorState s, in PlayerInput input, int tick)
    {
        if (s.Species == Walker) { if (Foot != null) PredictPerson(ref s, input, tick); return; } if ((uint)s.Species > 3) return; if (Roles) { PlayerInput few = input; few.Buttons &= Plain; if (Frozen) few = new PlayerInput { AimYaw = input.AimYaw }; PredictBody(ref s, few, tick); return; } if (Foot != null) return; if (Story != null) { PlayerInput few = input; if (World.Fights == null) few.Buttons &= Plain; if (!Story.Playing) few = new PlayerInput { AimYaw = input.AimYaw }; PredictBody(ref s, few, tick); return; } PredictBody(ref s, input, tick);
    }
    /// <summary>the keys that mean something in the first chapters: nobody fights there</summary>
    private const ushort Plain = Run | Jump | Bite | Up | Down;
    private void PredictBody(ref ActorState s, in PlayerInput input, int tick)
    {
        int own = Own; Monster g = _guess ??= new Monster((Species)s.Species, 0, 0, 1); g.Species = (Species)s.Species; g.IsPlayer = World.Mates; g.Nimble = true; if (own >= 0 && own < World.Monsters.Count) g.Haul = World.Monsters[own].Haul; float r = NetConst.Big(s.Size); g.Id = own; g.R = r; g.Mass = Growth.MassOf(r); Put(g, s); PutFight(g, s); g.In = Unpack(input); if (Roles) Core.Modes.Survival.Pace(g);
        Monster? me = own >= 0 && own < World.Monsters.Count ? World.Monsters[own] : null; int n = World.Events.Count; bool alive = me != null && me.Alive; if (me != null) me.Alive = false;   // not in its own way
        long shown = World.Tick; World.At(tick); Newest(); IObstacles was = World.Obstacles; if (was != null && World.Breaking != null && g.R >= Breaking.BiteR && !(tick < s.DownEnd)) { _noWalls.Real = was; World.Obstacles = _noWalls; } g.Move(World, World.Dt); World.Obstacles = was; GuessFight(ref s, g, input, tick); Back(); World.At(shown);   /* the waves of that tick, not of the picture */ if (me != null) me.Alive = alive; World.Events.RemoveRange(n, World.Events.Count - n);   // a guess makes no noise: Show does
        s.X = Q(g.X); s.Y = Q(g.Y); s.Z = Q(g.Z); s.VX = Q(g.Vx); s.VY = Q(g.Vy); s.VZ = Q(g.Vz); s.Yaw = Turn16(g.Yaw); s.AimYaw = input.AimYaw; s.KnockX = Q(g.KnockX); s.KnockZ = Q(g.KnockZ); s.Heavy = (int)MathF.Round(g.Heavy * 4096); s.Stride = (int)MathF.Round(g.Stride * 4096); s.Rooted = (int)MathF.Round(g.RootedFor * NetConst.Rate); s.Depth = Q(g.Depth); s.Sunk = Q(g.Sunk); s.Turning = (int)MathF.Round(g.Turning * 1000); s.Flags = g.Air ? s.Flags | (int)ActorFlags.Air : s.Flags & ~(int)ActorFlags.Air;
    }
    /// <summary>The others are drawn in the past, but my body meets them at their newest reported place. Tried and measured (net_test, Scuffle): guessing them further ahead, by speed or by the way covered, makes the corrections
    /// up to three times as large, because bodies that push each other change direction all the time.</summary>
    private void Newest()
    {
        if (_from == null || _from.Latest.Tick < 0) { _n = 0; return; } Frame f = _from.Latest; _n = World.Monsters.Count;
        for (int i = 0; i < _n; i++) { Monster m = World.Monsters[i]; _keep[i] = (m.X, m.Z, m.R, m.Mass, m.Y, m.Yaw); if (i == Own || i >= NetConst.MaxActors || (f.Present >> i & 1) == 0) continue; ref ActorState a = ref f.A[i]; m.X = NetConst.At(a.X); m.Z = NetConst.At(a.Z); m.R = NetConst.Big(a.Size); m.Mass = Growth.MassOf(m.R); m.Y = NetConst.At(a.Y); m.Yaw = a.Yaw * (Num.Tau / 65536); }
    }
    private void Back() { for (int i = 0; i < _n; i++) { Monster m = World.Monsters[i]; (m.X, m.Z, m.R, m.Mass, m.Y, m.Yaw) = _keep[i]; } }
    private readonly (float, float, float, float, float, float)[] _keep = new (float, float, float, float, float, float)[NetConst.MaxActors * 4]; private int _n; private GuestSession? _from;
    public int Own = -1;
    /// <summary>Guest: the crabs of the beach run by the same rules in the step of the own body, and as food, not only in the picture: what I eat is guessed where I see it. Nothing is sent; one that ran a little elsewhere walks home and is right again.</summary>
    private void CrabsFollow(int to) { if (World.Crabs == null) return; if (_crabTick < 0 || to - _crabTick > 60 || to < _crabTick) _crabTick = to - 1; long shown = World.Tick; for (; _crabTick < to; _crabTick++) { World.At(_crabTick + 1); World.Crabs.Step(World, World.Dt); } World.At(shown); }
    private int _crabTick = -1;
    /// <summary>Guest, once per picture before drawing: the world's monsters as the session shows them. Previous and present place are the same, so the views need no change.</summary>
    /// <summary>What lies under the bodies as they are shown: benches and bins go when the host says so, at its step in the picture; lumps of rubble are flat where somebody heavy stands: that needs no word.</summary>
    private void Trodden(int view)
    {
        for (; _thrownAt < _thrown.Count && _thrown[_thrownAt].A <= view; _thrownAt++) World.Furniture?.Hear(World, _thrown[_thrownAt].B, _thrown[_thrownAt].C, _thrown[_thrownAt].A * World.Dt); World.Furniture?.Lands(World);
        if (World.Breaking is { Lying.Count: > 0 } b) foreach (Monster m in World.Monsters) if (m.Alive) { float x = m.X, z = m.Z; b.Push(ref x, ref z, 0.5f * m.R, m.Y + 0.35f * Growth.Small(m.R), m.Y + Growth.ModelHeight * m.R); }
    }
    public void Show(GuestSession g)
    { if (_shows < 30) _shows++;
        if (g.Latest.Tick < 0) return;   // no word about anybody yet: a body made now would be of the wrong species, in the middle of the island
        World.At((long)g.ViewTick); if (World.Isles != null) { World.Isles.Follows = true; World.Isles.Step(World, 0); } World.Life?.Step(World, 0); double now = g.ViewTick; float passed = (float)Math.Clamp((now - _shownAt) / NetConst.Rate, 0, 0.25); _shownAt = now; int view = (int)Math.Floor(now); TownFollows(view, g.CompleteTo);   // ships, and what goes with a swallowed island: from the clock and the list, as on the host
        if (Roles && (uint)g.Seat < (uint)Roster.Length && Roster[g.Seat] is { In: true, Actor: >= 0 } me && me.Actor != g.Actor) g.Become(me.Actor); Own = g.Actor; _from = g; if (Craft != null) MakeShow(now, passed); if (Foot != null) FootShow(g, passed); Craft?.Seated(); for (int i = 0; i < (Foot != null ? OnFoot : NetConst.MaxActors); i++)
        {
            ActorState a; float x, y, z; if (i == g.Actor) a = g.Own(out x, out y, out z); else if (!g.Seen(i, out a, out x, out y, out z)) { if (i < World.Monsters.Count) World.Monsters[i].Alive = false; continue; }
            if ((uint)a.Species > 3) continue; while (World.Monsters.Count <= i) World.Add(new Monster((Species)a.Species, x, z, Math.Max(0.05f, NetConst.Big(a.Size))) { Alive = false }); Monster m = World.Monsters[i]; bool other = m.Species != (Species)a.Species; m.Species = (Species)a.Species; if (other || _f[i] == null || _f[i]!.Computer != ((a.Flags & (int)ActorFlags.Computer) != 0)) Enter(m, (a.Flags & (int)ActorFlags.Computer) != 0);
            float r = Math.Max(0.02f, NetConst.Big(a.Size)), foot = MathF.Floor(m.Stride * 2); Put(m, a); m.X = m.PrevX = x; m.Y = m.PrevY = y; m.Z = m.PrevZ = z; m.PrevYaw = m.Yaw; m.R = m.PrevR = r; m.PeakR = MathF.Max(m.PeakR, r); m.Mass = Growth.MassOf(r); m.Stomach = a.Food * 0.001f * m.Mass; m.Alive = (a.Flags & (int)ActorFlags.Alive) != 0; m.IsPlayer = a.Seat >= 0; m.SpeedNow = MathF.Sqrt(m.Vx * m.Vx + m.Vz * m.Vz); bool flew = _air[i]; _air[i] = m.Air; if (flew != m.Air && m.Alive) World.Emit(m.Air ? EventKind.Jump : m.Depth > 0.3f * r ? EventKind.Splash : EventKind.Land, x, y, z, r, i);
            if (i == g.Actor) OwnFight(g, m, _f[i]!, passed); else { m.In.Run = (a.Flags & (int)ActorFlags.Run) != 0; m.In.AimYaw = a.AimYaw * (Num.Tau / 65536); m.In.AimPitch = a.AimPitch * 0.001f; Fill(_f[i]!, a, view); }
            if (MathF.Floor(m.Stride * 2) != foot && !m.Air) World.Emit(EventKind.Step, x, y, z, r, i); int form = Growth.Form(m.PeakR); if (form != m.Form) { m.Form = form; World.Emit(EventKind.Grow, x, y, z, r, i); }
        }
        CrabsFollow(g.Tick); Trodden(view);
        foreach (Monster m in World.Monsters) m.Carried = Brawl[m.Id] is { Holder: >= 0 } held && Brawl[held.Holder] is { Attack: Core.Combat.Attack.Seize };   // it lies in somebody's jaws: no body pushes it away
        if (Story != null) { StoryShow(g); CopsFollow(now); InmatesFollow(now); TroopsFollow(now); AbyssFollow(); } CrowdFollows(g.Tick); Meals(g); ForcesFollow(now); Play(now);
    }
    // ---- a guest's own meals: gone at once in its picture, a round trip before the host's word; back again if that word does not come
    private readonly Dictionary<int, int> _meal = new(); private readonly int[] _near = new int[256]; private readonly List<int> _given = new(); private readonly HashSet<int> _refused = new();
    /// <summary>own meals shown at once that the host confirmed, and those that had to be given back</summary>
    public int MealsRight, MealsWrong;
    private void Meals(GuestSession g)
    {
        int own = g.Actor; if (own < 0 || own >= World.Monsters.Count) return; Monster m = World.Monsters[own]; Food f = World.Food; if (_meal.Count > 0) { int sure = g.CompleteTo; _given.Clear(); foreach (var (e, at) in _meal) if (sure > at + 20) _given.Add(e); foreach (int e in _given) { _meal.Remove(e); _refused.Add(e); f.Revive(e); MealsWrong++; World.Emit(EventKind.Back, f.X[e], f.Y[e], f.Z[e], f.Size[e], own, e); } }
        if (!m.Alive || m.Air || _bound > 0) return; float R = m.R; int n = f.Near(m.X, m.Z, m.Wide, _near, 0.01f * R);
        for (int k = 0; k < n; k++) { int e = _near[k]; float size = f.Size[e]; if (!m.Whole(f, e, f.Fit(e) / 0.97f) || !m.Takes(f.X[e], f.Z[e], size, 0.9f, f.Kind[e] == (byte)FoodKind.Debris) || size >= Food.Large || (FoodKind)f.Kind[e] is FoodKind.Rock or FoodKind.Police or FoodKind.Tank || _refused.Contains(e) || MathF.Abs(f.Y[e] - m.Y) > 1.8f * R + size) continue; World.Emit(f.Fit(e) < Growth.EatMin * R ? EventKind.Crush : EventKind.Eat, f.X[e], f.Y[e], f.Z[e], size, own, e); if (f.Fit(e) >= Growth.EatMin * R) m.Noted(World, e); f.Remove(e); _meal[e] = g.Tick; }   // a little less than Monster.Eat takes: better a moment late than given back
    }
    private double _shownAt; private readonly bool[] _air = new bool[NetConst.MaxActors];
    private static int Q(float v) => NetConst.Pack(v, NetConst.Unit);
    private static int Turn16(float a) => (int)MathF.Round(a * (65536 / Num.Tau)) & 65535;
    /// <summary>The numbers of things are only worth something if both PCs made the same list from the seed. Two computers may round differently, so places are left out: how many there are, of what kind, in what order.
    /// The host sends it with the match settings, a guest compares after building.</summary>
    public static uint ListOf(World w) { uint h = 2166136261; for (int i = 0; i < w.Food.Count; i++) h = (h ^ w.Food.Kind[i]) * 16777619; if (w.Town != null) for (int i = 0; i < w.Town.Buildings.Count; i++) { var b = w.Town.Buildings[i]; h = (h ^ (uint)(b.Shape | b.Skin << 4 | (int)MathF.Round(b.W / 3) << 10 | (int)MathF.Round(b.D / 3) << 15 | (int)MathF.Round(b.H / 3) << 20)) * 16777619; } return (h ^ (uint)w.Food.Count) * 16777619; }
    /// <summary>equal on two PCs when the same things are left (tests)</summary>
    /// <summary>host: what WorldHash was after the first n changes, for the last few n (tests compare a guest that stopped a moment earlier)</summary>
    public string HashesOf(IReadOnlyList<WorldEvent> log, int last)
    {
        var alive = new List<bool>(World.Food.Count); for (int i = 0; i < _first; i++) alive.Add(true); var sb = new System.Text.StringBuilder(); for (int n = 0; n <= log.Count; n++) { if (n > 0 && log[n - 1].Kind == Gone) alive[log[n - 1].A] = false; if (n > 0 && log[n - 1].Kind == New) alive.Add(true); if (n < log.Count - last) continue; ulong h = 14695981039346656037; foreach (bool b in alive) h = (h ^ (b ? 1u : 0u)) * 1099511628211; sb.Append(sb.Length > 0 ? "," : "").Append('"').Append(n).Append("\":\"").Append(h.ToString("x")).Append('"'); } return sb.ToString();
    }
    public ulong WorldHash() { ulong h = 14695981039346656037; for (int i = 0; i < World.Food.Count; i++) h = (h ^ (World.Food.Alive[i] ? 1u : 0u)) * 1099511628211; return h; }
}
