#nullable enable
using System;
using System.Collections.Generic;
using Deepmaw.Core;
using Deepmaw.Core.Combat;
using Deepmaw.Core.Modes;

namespace Deepmaw.Net;

public enum PartyKind : byte { /* two; who is swallowed has lost */ Duel, /* who eats most; what becomes of friends who are swallowed: PartySetup.Out. Swallowed computer rivals never come back */ Feast, /* the same with computer rivals, and out to sea */ Free, /* three or four; nobody comes back */ Last, /* people on foot against the monsters, until the helicopter comes (FootNet.cs) */ Survive, /* a chapter of the story for two (StoryNet.cs) */ Story, /* makers on foot, the others monsters or makers too (MakeNet.cs) */ Make }
public enum PartyPhase : byte { Lobby, Countdown, Play, Over }
public enum PartyEnd : byte { None, Swallowed, Time, Eaten, LastStanding, PlayersLeft, HostLeft, /* seen by a guest only */ LineLost, /* on foot: somebody got away in the helicopter */ Rescued, ChapterWon, ChapterLost, /* the makers have caught or driven off every monster */ Driven }

/// <summary>What the host chose. It goes to every guest with the welcome, so that all build the same world.</summary>
public sealed class PartySetup
{
    public PartyKind Kind = PartyKind.Free; public uint Seed = 7; public float Hour = 16; public Weather Weather; public int Players = 4, Rivals; public Level Level = Level.Normal;
    /// <summary>seconds; 0: as the mode has it</summary>
    public float Length, Truce = -1, StartR;
    /// <summary>Feast and Free Play: a friend who is swallowed is out for good (Duel, Last and Survive always have it so). false: it hatches again, small</summary>
    public bool Out;
    /// <summary>PartyKind.Story: which chapter, and where it begins</summary>
    public StoryStart? Tale;
    /// <summary>PartyKind.Survive: one of the players is the monster, the others hide among the people of the town (core/Modes/Prey.cs). Turn: the seat whose turn it is, if nobody offers</summary>
    public bool Hunted; public int Turn; /* how large the monster begins: big (its steps are felt a street away), small (only heard), giant (tears the hiding places down) */ public int Bulk; public static readonly float[] Bulks = { 4, 1.2f, 14 }; /* whoever plays a monster does not hear the people, nor they it (VoiceNet.cs) */ public bool Deaf;
    /// <summary>what the host chose beyond that, on the page Customize (core/Modes/Choices.cs), or null</summary>
    public Choices? More;
    public ModeKind Mode => Kind switch { PartyKind.Duel => ModeKind.Duel, PartyKind.Feast => ModeKind.Feast, PartyKind.Survive or PartyKind.Make => ModeKind.Survival, _ => ModeKind.Free };
    public const int Bytes = 24;
    /// <summary>seats and rivals as the mode allows them</summary>
    public PartySetup Fit() { Players = Kind is PartyKind.Duel or PartyKind.Story ? 2 : Math.Clamp(Players, Kind == PartyKind.Last ? 3 : 2, NetConst.MaxPlayers); Rivals = Kind is PartyKind.Duel or PartyKind.Feast or PartyKind.Story ? 0 : Math.Clamp(Rivals, Kind is PartyKind.Survive or PartyKind.Make ? 1 : 0, 3); if (Kind != PartyKind.Survive) Hunted = false; if (Hunted) Rivals = 1; if ((uint)Bulk >= (uint)Bulks.Length) Bulk = 0; if (!(Hour >= 0 && Hour < 24)) Hour = 16; if ((uint)Weather > (uint)Weather.Changing) Weather = Weather.Clear; if ((uint)Level > (uint)Level.Brutal) Level = Level.Normal; return this; }
    public byte[] Write() { var b = new byte[Bytes]; BitConverter.TryWriteBytes(b.AsSpan(0), Seed); b[4] = (byte)Kind; b[5] = (byte)Weather; b[6] = (byte)Players; b[7] = (byte)Rivals; b[8] = (byte)Level; BitConverter.TryWriteBytes(b.AsSpan(9), (ushort)(Hour * 100)); BitConverter.TryWriteBytes(b.AsSpan(11), (ushort)Math.Clamp(Length, 0, 65535)); BitConverter.TryWriteBytes(b.AsSpan(13), (short)Math.Clamp(Truce, -1, 32000)); BitConverter.TryWriteBytes(b.AsSpan(15), StartR); b[19] = (byte)(Out ? 1 : 0); b[20] = (byte)(Hunted ? 1 : 0); b[21] = (byte)Turn; b[22] = (byte)(Deaf ? 1 : 0); b[23] = (byte)Bulk; return Kind == PartyKind.Story && Tale != null ? [.. b, .. Tale.Write()] : More is { } m && m.Mode == Mode ? [.. b, .. m.Bytes()] : b; }
    public static PartySetup? Read(ReadOnlySpan<byte> b)
    {
        if (b.Length < Bytes || b[4] > (byte)PartyKind.Make) return null; float r = BitConverter.ToSingle(b[15..]); StoryStart? tale = b[4] == (byte)PartyKind.Story ? StoryStart.Read(b[Bytes..]) : null; if (b[4] == (byte)PartyKind.Story && tale == null) return null; var p = new PartySetup { Tale = tale, Out = b[19] != 0, Hunted = b[20] != 0, Turn = b[21] & 3, Deaf = b[22] != 0, Bulk = b[23], Seed = BitConverter.ToUInt32(b), Kind = (PartyKind)b[4], Weather = (Weather)b[5], Players = b[6], Rivals = b[7], Level = (Level)b[8], Hour = BitConverter.ToUInt16(b[9..]) / 100f, Length = BitConverter.ToUInt16(b[11..]), Truce = BitConverter.ToInt16(b[13..]), StartR = r is >= 0 and < 1000 ? r : 0 }.Fit(); if (tale == null && b.Length > Bytes) { p.More = new Choices(p.Mode); p.More.Read(b[Bytes..]); } return p;
    }
    public Setup Rules()
    {
        Setup r = Plain(); if (More is { } m && m.Mode == Mode) { r.Hero = (Species)(-1); /* nobody is taken by the host */ m.Over(new MatchSetup { Rules = r }); r.Hero = Species.Deepmaw; if (Kind == PartyKind.Last) r.Far = false; r.StartStage = 0; } return r;
    }
    /// <summary>without the page Customize</summary>
    public Setup Plain()
    {
        if (Kind == PartyKind.Make) { Setup k = Setup.Making(Seed, Rivals).Young(); if (Length > 0) k.Length = Length; if (Truce >= 0) k.Truce = Truce; if (StartR > 0) k.StartR = StartR; return k; }
        if (Kind == PartyKind.Survive) { Setup f = Setup.Survival(Seed, Rivals); if (Hunted) { f.Length = 360; f.Truce = 30; f.StartR = Bulks[Bulk]; } f.Appetite = Level switch { Level.Easy => 0.3f, Level.Normal => 0.55f, Level.Hard => 0.8f, _ => 1 }; if (Length > 0) f.Length = Length; if (Truce >= 0) f.Truce = Truce; if (StartR > 0) f.StartR = StartR; return f; }
        Setup s = Kind switch { PartyKind.Duel => Setup.Duel(Seed), PartyKind.Feast => Setup.Feast(Seed), _ => Setup.Free(Seed, Rivals, Level) }; if (Kind == PartyKind.Duel) s.Rivals.Clear(); else { s.Length = 720; if (Kind != PartyKind.Feast) s.Truce = 60; } if (Kind == PartyKind.Last) { s.Far = false; s.Powers = 1; foreach (RivalSetup v in s.Rivals) v.Powers = 1; }
        s.Events = false; if (Length > 0) s.Length = Length; if (Truce >= 0) s.Truce = Truce; if (StartR > 0) s.StartR = StartR; return s;
    }
    public World Build() { if (Kind == PartyKind.Story) return (Tale ??= new StoryStart()).Build(Seed); Setup s = Rules(); var w = new World(new MatchSetup { Rules = s, Hour = Hour, Weather = Weather }); Populate.Town(w); if (Kind is PartyKind.Survive or PartyKind.Make) return w; w.Isles = new Isles(w, s.Far); return w; }
}
/// <summary>One line of the result, for players and computer rivals alike, best first.</summary>
public struct Standing { public int Place, Actor; public bool Alive, Player; public Species Species; public float Devoured, PeakR, R; public int Eaten, Kills, Falls; }

/// <summary>
/// A match of two to four players: lobby, countdown, play, result, another one. The host decides everything; guests get it as changes and show it when their picture has come to that step. What the interface needs is in
/// Stage, Roster, StartsIn, Match (clock, news, share eaten), End and Standings, on every PC alike.
/// </summary>
public sealed partial class WorldSim
{
    private const byte PStart = 7, PRoster = 8, PProgress = 9, PStanding = 10, POver = 11, PNews = 250; public const int CountTicks = 3 * NetConst.Rate; public const float Devour = 0.6f /* the houses count as well now, six sevenths of the island */, /* a swallowed friend hatches again: after so many seconds, at that share of its eater's size, and nobody can grab it for so long */ HatchAfter = 10, HatchShare = 0.5f, HatchSafe = 5;
    public PartySetup? Party { get; } public Match? Match { get; private set; }
    public PartyPhase Stage { get; private set; } public PartyEnd End { get; private set; }
    /// <summary>best first; filled when the match is over</summary>
    public readonly List<Standing> Standings = new();
    public struct SeatState { public bool In, /* the line is cut, it may come back */ Waiting, Yes; public Species Species; public int Actor; }
    /// <summary>who sits where; Yes: ready in the lobby, or wants another match at the end</summary>
    public readonly SeatState[] Roster = new SeatState[NetConst.MaxPlayers];
    /// <summary>everybody stands still: before the start and after the end</summary>
    public bool Frozen => Party != null && Stage != PartyPhase.Play;
    public float StartsIn => Stage == PartyPhase.Countdown ? MathF.Max(0, _startTick - (float)_nowTick) / NetConst.Rate : 0;
    /// <summary>0: that one is in the match; more: seconds until it hatches again; -1: it is out and watches. Rivals, and people in Duel, Last and Survive, are out for good, as in the web version (js/game.js, checkEnd)</summary>
    public float BackIn(int actor) { if (Story != null) return 0; if (Is(actor)) return Stage == PartyPhase.Play && actor - OnFoot < Foot!.People.Count && !Foot.People[actor - OnFoot].Alive ? -1 : 0; if ((uint)actor >= (uint)World.Monsters.Count || World.Monsters[actor].Alive || Stage != PartyPhase.Play) return 0; if (!Hatches || !Sits(actor)) return -1; if (_host) return _back[actor] > 0 ? _back[actor] : -1; int died = -_a[actor].Health; return died <= 0 ? 0.01f /* the host's newest word has it alive again, the picture is not there yet */ : MathF.Max(0.01f, HatchAfter - (float)(_nowTick - died) / NetConst.Rate); }
    /// <summary>friends who are swallowed come back in this match</summary>
    public bool Hatches => Open && !Party!.Out;
    /// <summary>somebody sits there, or the place is still kept</summary>
    private bool Sits(int actor) { foreach (SeatState p in Roster) if (p.Actor == actor && (p.In || p.Waiting)) return true; return false; }
    /// <summary>who swallowed that one last, or -1</summary>
    public int EatenBy(int actor) { if (Match != null) for (int i = Match.Notices.Count - 1; i >= 0; i--) if (Match.Notices[i] is { What: News.Swallowed } q && q.Whom == actor) return q.Who; return -1; }
    /// <summary>who comes late still gets a place, and what was eaten decides</summary>
    private bool Open => Party != null && Party.Kind is PartyKind.Feast or PartyKind.Free;
    /// <summary>all who are here want another match</summary>
    public bool AllYes { get { int n = 0; foreach (SeatState p in Roster) { if (!p.In) continue; n++; if (!p.Yes) return false; } return n > 1; } }
    public int Seated { get { int n = 0; foreach (SeatState p in Roster) if (p.In) n++; return n; } }
    /// <summary>host: the line of a seat that is not in may still come back (HostSession.Waiting)</summary>
    public Func<int, bool>? Waiting;
    /// <summary>host: that guest still loads (HostSession.Loading); the match begins when nobody does any more</summary>
    public Func<int, bool>? Loading;
    public bool AnyLoading { get { if (Loading != null) for (int s = 0; s < Roster.Length; s++) if (Roster[s].In && Loading(s)) return true; return false; } }
    /// <summary>host: nobody new may come in any more</summary>
    public bool Shut => Party != null && (Stage == PartyPhase.Over || Stage != PartyPhase.Lobby && !Open && Story == null);

    // ---- host
    private int _startTick, _toldShare = -1, _outs; private double _nowTick; private readonly float[] _size = new float[NetConst.MaxActors]; private readonly int[] _out = new int[NetConst.MaxActors]; private readonly bool[] _lived = new bool[NetConst.MaxActors], _goneFor = new bool[NetConst.MaxActors]; private int _news;
    private void Seat(int seat, SeatState p) { SeatState was = Roster[seat]; if (was.In == p.In && was.Waiting == p.Waiting && was.Yes == p.Yes && was.Actor == p.Actor && was.Species == p.Species) return; Known(); Roster[seat] = p; Vacant(seat); _new.Add(new WorldEvent { Kind = PRoster, A = seat, B = (p.In ? 1 : 0) | (p.Waiting ? 2 : 0) | (p.Yes ? 4 : 0) | (int)p.Species << 3, C = p.Actor + 1 }); }
    private void Sat(int seat, int actor) { if (Party == null || seat >= Roster.Length) return; Seat(seat, new SeatState { In = true, Species = Is(actor) ? 0 : World.Monsters[actor].Species, Actor = actor }); if (Is(actor) || Story != null || Match == null) return; /* no Match: Hunted and the Maker, where the computer has kept the monster going and it is only taken over again */ if (_goneFor[actor]) { /* it had left, or its place had run out, and comes in again: a new body, unless it had been swallowed and is out */ _goneFor[actor] = false; if (Stage == PartyPhase.Play && Open && !World.Monsters[actor].Alive && (Swallowed[actor] == 0 || Hatches)) { _out[actor] = 0; Dress(World.Monsters[actor], Spot(actor), Match!.Setup.StartR); return; } } if (Stage == PartyPhase.Play && World.Monsters[actor] is { Alive: true } m && !_lived[actor]) Dress(m, Spot(actor), Match!.Setup.StartR); }
    private readonly int[] _votedAt = [-99, -99, -99, -99];
    private void Voted(int seat, bool yes) { if (seat >= Roster.Length || Stage is not (PartyPhase.Lobby or PartyPhase.Over)) return; SeatState p = Roster[seat]; if (p.In && p.Yes != yes && _tick - _votedAt[seat] >= 12) { _votedAt[seat] = _tick; p.Yes = yes; Seat(seat, p); } }
    /// <summary>The host presses start (or all seats are taken and ready). false: not enough people.</summary>
    public bool Start()
    {
        if (Party == null || !_host || Stage != PartyPhase.Lobby || AnyLoading || Seated < (Story != null ? 1 : 2)) return false; if (Story != null) { Counting(); return true; } if (Hunted && !Offers()) return false; if (Roles && Afoot == 0) return false; /* somebody has to be on foot */ if (Foot != null) { FootStart(); Counting(); return true; } if (Match == null) return false; float r = Match.Setup.StartR; List<Monster> L = World.Monsters; int n = 0;
        for (int i = 0; i < L.Count && i < NetConst.MaxActors; i++) if (_seat[i] >= 0) { n++; } _slots = n + Match.Setup.Rivals.Count; int slot = 0; for (int i = 0; i < L.Count && i < NetConst.MaxActors; i++) if (_seat[i] >= 0) { Dress(L[i], Slot(slot++), r); _lived[i] = true; }
        foreach (RivalSetup v in Match.Setup.Rivals) { var (x, z, yaw) = Slot(slot++); Monster m = Match.Rival(v, x, z, yaw); _f[m.Id] = Brawl[m.Id]; _c[m.Id] = new Count(); _seat[m.Id] = -1; _lived[m.Id] = true; Take(m.Id); }
        Counting(); return true;
    }
    private void Counting()
    {
        _startTick = _tick + CountTicks; Stage = PartyPhase.Countdown; for (int s = 0; s < Roster.Length; s++) if (Roster[s].Yes) { SeatState p = Roster[s]; p.Yes = false; Seat(s, p); } _new.Add(new WorldEvent { Kind = PStart, A = _startTick });
    }
    private int _slots = 1; private float _first0 = -1;
    /// <summary>places along the shore, as far apart as the mode wants or as the island allows</summary>
    private (float x, float z, float yaw) Slot(int k) { if (_first0 < 0) _first0 = 1; float round = Num.Tau * World.Island.R0, apart = MathF.Min(Match!.Setup.Apart, round / Math.Max(1, _slots)); return Beach(_first0 + k * apart / World.Island.R0); }
    private (float x, float z, float yaw) Beach(float a) { float d = World.Island.CoastAt(a) - 10 - Match!.Setup.StartR; return (MathF.Cos(a) * d, MathF.Sin(a) * d, a + MathF.PI); }
    /// <summary>the place at the shore that is farthest from whoever could eat it</summary>
    private (float x, float z, float yaw) Spot(int who) { (float, float, float) best = default; float far = -1; for (int k = 0; k < 24; k++) { var p = Beach(k * Num.Tau / 24 + 0.05f * who); float near = 1e9f; foreach (Monster m in World.Monsters) if (m.Alive && m.Id != who) near = MathF.Min(near, MathF.Sqrt((m.X - p.x) * (m.X - p.x) + (m.Z - p.z) * (m.Z - p.z)) - 3 * m.R); if (near > far) { far = near; best = p; } } return best; }
    /// <summary>a place to hatch: on the shore if that is far enough from the eater; a giant is near everywhere on the first island, so then twenty of its radii away from it, clear of all others, on the side where the world is</summary>
    private (float x, float z, float yaw) Away(int who, Monster? e)
    {
        const float Far = 20; if (e == null) { foreach (Monster m in World.Monsters) if (m.Alive && m.Id != who && (e == null || m.R > e.R)) e = m; if (e == null) return Spot(who); }
        if (World.Isles is not { HomeThere: false }) { var p = Spot(who); if (MathF.Sqrt((p.x - e.X) * (p.x - e.X) + (p.z - e.Z) * (p.z - e.Z)) >= Far * e.R) return p; }
        (float, float, float) best = default; float least = float.MaxValue; for (int k = 0; k < 24; k++) { float a = k * Num.Tau / 24, x = e.X + MathF.Sin(a) * Far * e.R, z = e.Z + MathF.Cos(a) * Far * e.R, bad = MathF.Sqrt(x * x + z * z); foreach (Monster m in World.Monsters) if (m.Alive && m.Id != who && m != e) bad += 50 * MathF.Max(0, 0.7f * Far * m.R - MathF.Sqrt((m.X - x) * (m.X - x) + (m.Z - z) * (m.Z - z))); if (bad < least) { least = bad; best = (x, z, a); } } return best;
    }
    private readonly int[] _eater = new int[NetConst.MaxActors]; private readonly float[] _eaterR = new float[NetConst.MaxActors];
    /// <summary>puts a body somewhere, as new, that big</summary>
    private void Dress(Monster m, (float x, float z, float yaw) at, float r)
    {
        m.R = m.PrevR = r; m.PeakR = MathF.Max(r, m.Alive ? r : m.PeakR); m.Mass = Growth.MassOf(r); m.Stomach = 0; m.Form = Growth.Form(m.PeakR); m.X = m.PrevX = at.x; m.Z = m.PrevZ = at.z; m.Y = m.PrevY = World.Isles?.Skies is { Out: true } ? 0 : MathF.Max(World.Island.HeightAt(at.x, at.z), -0.72f * r); m.Yaw = m.PrevYaw = at.yaw; m.Vx = m.Vy = m.Vz = m.KnockX = m.KnockZ = m.RootedFor = 0; m.GuardYaw = float.NaN; m.MoveK = m.TurnK = m.Health = 1; m.Air = false; m.Alive = true; _lived[m.Id] = true;
        bool pc = _f[m.Id]?.Computer ?? false; Skill sk = _f[m.Id]?.Skill ?? Human; if (!pc) { Match.Arm(m, Match!.Setup.Powers); m.Pace = Match.Setup.Growth; } Brawl.Enter(m, sk, pc); _f[m.Id] = Brawl[m.Id]; _c[m.Id] ??= new Count(); _f[m.Id]!.Safe = 3;
    }
    private void PartyBefore() { if (Party == null || Match == null) return; _nowTick = _tick; if (Stage == PartyPhase.Countdown && _tick >= _startTick) { Stage = PartyPhase.Play; Match.Running = true; } int big = -1; for (int i = 0; i < _seat.Length && i < World.Monsters.Count; i++) if (_seat[i] >= 0 && World.Monsters[i].Alive && (big < 0 || World.Monsters[i].R > World.Monsters[big].R)) big = i; if (big < 0) for (int i = 0; i < _seat.Length && big < 0; i++) if (_seat[i] >= 0) big = i; if (big >= 0) Match.Hero = World.Monsters[big]; }
    private void PartyAfter()
    {
        if (Party == null || Match == null) return; List<Monster> L = World.Monsters; int n = Math.Min(L.Count, NetConst.MaxActors);
        for (int s = 0; s < Roster.Length; s++) { SeatState p = Roster[s]; if (p.Actor < 0 || p is { In: false, Waiting: false }) continue; bool here = p.Actor < n && _seat[p.Actor] == s, may = !here && (Waiting?.Invoke(s) ?? false); if (here != p.In || may != p.Waiting) { p.In = here; p.Waiting = may; p.Yes &= here; Seat(s, p); if (!here && !may && p.Actor < n) { _goneFor[p.Actor] = true; if (L[p.Actor].Alive && Stage != PartyPhase.Over) { L[p.Actor].Alive = false; _size[p.Actor] = L[p.Actor].R; _out[p.Actor] = ++_outs; } _back[p.Actor] = 0; } } }
        if (Stage != PartyPhase.Play) { _news = Match.Notices.Count; return; }
        for (; _news < Match.Notices.Count; _news++) { Notice q = Match.Notices[_news]; _new.Add(new WorldEvent { Kind = PNews, A = (int)q.What, B = _tick, C = q.Who + 1, D = q.Whom + 1, E = (int)MathF.Round(q.Value * 256) }); }
        for (int i = 0; i < n; i++)
        {
            Monster m = L[i]; if (m.Alive) { _size[i] = m.R; _back[i] = 0; _out[i] = 0; continue; } if (!_lived[i]) continue; if (_out[i] == 0) { _out[i] = ++_outs; Swallowed[i]++; int by = Match.By[i & 15] - 1; _eater[i] = by; _eaterR[i] = (uint)by < (uint)n ? L[by].R : m.R; if (Hatches && Sits(i)) _back[i] = HatchAfter; }
            if (_back[i] > 0 && (_back[i] -= World.Dt) <= 0) { _back[i] = 0; int by = _eater[i]; Monster? e = (uint)by < (uint)n && L[by].Alive ? L[by] : null; float r = MathF.Min(_size[i], HatchShare * (e?.R ?? _eaterR[i])), peak = m.PeakR; Dress(m, Away(i, e), r); m.PeakR = MathF.Max(peak, r); _f[i]!.Safe = _f[i]!.Hatched = HatchSafe; Match.Tell(News.Up, i, -1, r); }
        }
        int share = (int)(Match.Devoured * 1000); if (share != _toldShare) { _toldShare = share; _new.Add(new WorldEvent { Kind = PProgress, A = share }); } Judge(n);
    }
    private void Judge(int n)
    {
        int alive = 0, people = 0, here = 0; for (int i = 0; i < n; i++) if ((World.Monsters[i].Alive || _back[i] > 0) && _lived[i]) { alive++; if (_seat[i] != -1) people++; } foreach (SeatState p in Roster) if (p.In || p.Waiting) here++;
        PartyEnd e = here < 2 ? PartyEnd.PlayersLeft : Party!.Kind == PartyKind.Duel && alive < 2 ? PartyEnd.Swallowed : alive < 2 || people == 0 ? PartyEnd.LastStanding : Open && Match!.Devoured >= Devour ? PartyEnd.Eaten : Match!.Left <= 0 ? PartyEnd.Time : PartyEnd.None; if (e != PartyEnd.None) Finish(e);
    }
    /// <summary>host: the match ends now (also when the host goes home); everybody gets the result</summary>
    public void Finish(PartyEnd why)
    {
        if (Party == null || Match == null && Foot == null && Story == null || Stage is not (PartyPhase.Play or PartyPhase.Countdown)) return; Stage = PartyPhase.Over; End = why; if (Match != null) Match.Running = false; if (Foot != null) Foot.Waits = true; Brawl.Open = false; Rank(); foreach (Standing s in Standings) _new.Add(new WorldEvent { Kind = PStanding, A = s.Actor, B = s.Place | (s.Alive ? 16 : 0) | (s.Player ? 32 : 0) | (int)s.Species << 6, C = BitConverter.SingleToInt32Bits(s.Devoured), D = BitConverter.SingleToInt32Bits(s.PeakR), E = BitConverter.SingleToInt32Bits(s.R), F = s.Eaten, G = s.Kills, H = s.Falls }); _new.Add(new WorldEvent { Kind = POver, A = _tick, B = (int)why });
    }
    private void Rank()
    {
        if (Story != null) { StoryRank(); return; } if (Foot != null) { FootRank(); return; } Standings.Clear(); int n = Math.Min(World.Monsters.Count, NetConst.MaxActors); for (int i = 0; i < n; i++) { Monster m = World.Monsters[i]; if (_host && !_lived[i]) continue; Standings.Add(new Standing { Actor = i, Alive = m.Alive || _host && _back[i] > 0, Player = _seat[i] != -1 || !_host && m.IsPlayer, Species = m.Species, Devoured = (float)m.Devoured, PeakR = m.PeakR, R = m.Alive || !_host ? m.R : _size[i], Eaten = m.Eaten, Kills = Match!.Kills[i], Falls = Match.Falls[i] }); }
        bool size = !Open || !_host; Standings.Sort((a, b) => { int c; if (!Hatches && (c = b.Alive.CompareTo(a.Alive)) != 0) return c; if (!Hatches && !a.Alive && _host && (c = _out[b.Actor].CompareTo(_out[a.Actor])) != 0) return c; if ((c = size ? b.R.CompareTo(a.R) : b.Devoured.CompareTo(a.Devoured)) != 0) return c; return a.Actor.CompareTo(b.Actor); }); for (int i = 0; i < Standings.Count; i++) { Standing s = Standings[i]; s.Place = i + 1; Standings[i] = s; }
    }

    // ---- guest
    private int _overTick = int.MaxValue; private PartyEnd _overWhy; private readonly List<Standing> _result = new();
    private void PartyApply(in WorldEvent e)
    {
        if (e.Kind == PStart) { _startTick = e.A; if (Stage == PartyPhase.Lobby) Stage = PartyPhase.Countdown; }
        else if (e.Kind == PRoster) { Known(); if ((uint)e.A < (uint)Roster.Length) { Roster[e.A] = new SeatState { In = (e.B & 1) != 0, Waiting = (e.B & 2) != 0, Yes = (e.B & 4) != 0, Species = (Species)Math.Clamp(e.B >> 3, 0, 3), Actor = e.C - 1 }; Vacant(e.A); } }
        else if (e.Kind == PProgress) { if (Match != null) Match.Devoured = Math.Clamp(e.A, 0, 1000) / 1000f; }
        else if (e.Kind == PStanding) { if (_result.Count < NetConst.MaxActors) _result.Add(new Standing { Actor = e.A, Place = e.B & 15, Alive = (e.B & 16) != 0, Player = (e.B & 32) != 0, Species = (Species)Math.Clamp(e.B >> 6, 0, 3), Devoured = BitConverter.Int32BitsToSingle(e.C), PeakR = BitConverter.Int32BitsToSingle(e.D), R = BitConverter.Int32BitsToSingle(e.E), Eaten = e.F, Kills = e.G, Falls = e.H }); }
        else if (e.Kind == POver) { _overTick = e.A; _overWhy = (PartyEnd)Math.Clamp(e.B, 0, (int)PartyEnd.Driven); }
    }
    private void Told(in WorldEvent e, double view) { Match? m = Match ?? Story?.Match; if (m == null || view - e.B > 5 * NetConst.Rate || e.A > (int)News.Arrives) return; m.Tell((News)e.A, e.C - 1, e.D - 1, e.E / 256f); }
    private void PartyFollows(double view)
    {
        if (Party != null && (Foot != null || Story != null)) { _nowTick = view; if (Stage == PartyPhase.Countdown && view >= _startTick) Stage = PartyPhase.Play; if (view >= _overTick) Close(_overWhy); return; } if (Party == null || Match == null) return; _nowTick = view; if ((uint)Own < (uint)World.Monsters.Count) Match.Hero = World.Monsters[Own]; if (Stage == PartyPhase.Countdown && view >= _startTick) Stage = PartyPhase.Play; if (Stage == PartyPhase.Play) Match.Elapsed = (float)Math.Max(0, (view - _startTick) / NetConst.Rate); if (view >= _overTick) Close(_overWhy);
        for (int i = 0; i < World.Monsters.Count && i < NetConst.MaxActors; i++) { Match.Falls[i & 15] = _f[i]?.Falls ?? 0; if (_from != null) _a[i].Health = _from.Latest.A[i].Health; }
    }
    private void Close(PartyEnd why) { if (Stage == PartyPhase.Over) return; Stage = PartyPhase.Over; End = why; if (_result.Count > 0) { Standings.Clear(); Standings.AddRange(_result); } else Rank(); }
    /// <summary>Guest: the host has said goodbye or is gone. With its result if that came, otherwise with what this PC knows. false: there was no match to end.</summary>
    public bool HostGone(bool goodbye) { if (_host || Party == null) return false; if (Stage == PartyPhase.Over) return true; if (_overTick != int.MaxValue) { Close(_overWhy); return true; } if (Stage != PartyPhase.Play) return false; Close(goodbye ? PartyEnd.HostLeft : PartyEnd.LineLost); return true; }
}
