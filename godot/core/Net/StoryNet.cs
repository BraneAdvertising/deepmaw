#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Deepmaw.Core;
using Deepmaw.Core.Modes;
using Deepmaw.Core.Progress;
using Deepmaw.Core.Story;
using StoryAct = Deepmaw.Core.Story.Act;

namespace Deepmaw.Net;

/// <summary>Where a chapter for two begins: which one, and the host's hero and goals. It travels behind the PartySetup.</summary>
public sealed class StoryStart
{
    public Chapter Chapter = StoryMap.Chapters[0]; public Level Level = Level.Normal; public bool Newsreel; public Life Hero = new(); public Checkpoint? From;
    /// <summary>set by the game on every PC, not sent: the recorded lines and how keys and lengths are written; on the host its own save</summary>
    public static Voice? Voice; public static Func<string, string>? Words; public Profile? Save;
    public static StoryStart Of(Profile p, Chapter c, Checkpoint? from = null) => new() { Chapter = c, Level = p.StoryLevel, Newsreel = c.N == 1 && !p.SeenIntro, Hero = from?.Hero ?? StoryMap.Entry(p, c), From = from, Save = p };
    public byte[] Write()
    {
        var b = new List<byte> { (byte)Chapter.N, (byte)Level, (byte)((Newsreel ? 1 : 0) | (From != null ? 2 : 0) | (Hero.Gone.Contains(Species.Gormaul) ? 4 : 0) | (Hero.Gone.Contains(Species.Skritch) ? 8 : 0) | (Hero.Back.Contains(Species.Gormaul) ? 16 : 0) | (Hero.Back.Contains(Species.Skritch) ? 32 : 0) /* a rival that is dead since chapter 11 */) }; b.AddRange(BitConverter.GetBytes(Hero.HeightM)); for (int i = 0; i < 5; i++) { b.Add((byte)Math.Clamp(Hero.Levels[i], 0, 3)); b.AddRange(BitConverter.GetBytes((float)Hero.Counts[i])); }
        if (From != null) for (int i = 0; i < Chapter.Goals.Length; i++) { b.Add((byte)(From.Got.Contains(Chapter.Goals[i].Id) ? 1 : 0)); b.AddRange(BitConverter.GetBytes((ushort)Math.Clamp(From.Counts.GetValueOrDefault(Chapter.Goals[i].Id), 0, 65535))); } return b.ToArray();
    }
    public static StoryStart? Read(ReadOnlySpan<byte> b)
    {
        if (b.Length < 36 || b[0] < 1 || b[0] > StoryMap.Chapters.Length || b[1] > (byte)Level.Brutal) return null; var s = new StoryStart { Chapter = StoryMap.Chapters[b[0] - 1], Level = (Level)b[1], Newsreel = (b[2] & 1) != 0 }; double h = BitConverter.ToDouble(b[3..]); if (!(h > 0.01 && h < 1e18)) return null; s.Hero.HeightM = h; if ((b[2] & 4) != 0) s.Hero.Gone.Add(Species.Gormaul); if ((b[2] & 8) != 0) s.Hero.Gone.Add(Species.Skritch); if ((b[2] & 16) != 0) s.Hero.Back.Add(Species.Gormaul); if ((b[2] & 32) != 0) s.Hero.Back.Add(Species.Skritch); for (int i = 0; i < 5; i++) { s.Hero.Levels[i] = Math.Min(3, (int)b[11 + 5 * i]); float n = BitConverter.ToSingle(b[(12 + 5 * i)..]); s.Hero.Counts[i] = n is >= 0 and < 1e9f ? n : 0; }
        if ((b[2] & 2) == 0) return s; int at = 36; s.From = new Checkpoint { Chapter = s.Chapter.Id, Hero = s.Hero }; foreach (ChapterGoal g in s.Chapter.Goals) { if (at + 3 > b.Length) return null; if (b[at] != 0) s.From.Got.Add(g.Id); int n = BitConverter.ToUInt16(b[(at + 1)..]); if (n > 0) s.From.Counts[g.Id] = n; at += 3; } return s;
    }
    public World Build(uint seed) { var w = new World(new MatchSetup { Seed = seed, Hour = Chapter.Light switch { "sunset" => 17.6f, "night" => 21, _ => 14 } }); Populate.Town(w, false, Chapter.Id == "mercy"); return w; }
    /// <summary>The chapter in that world. A guest gets one that follows.</summary>
    public StoryRun Begin(World w, bool host)
    {
        Profile p = host && Save != null ? Save : new Profile { StoryLevel = Level, SeenIntro = !Newsreel }; if (!host || Save == null) p.Enter[Chapter.Id] = Hero; var r = new StoryRun(w, Chapter, p, Voice, From, host, Words) { Follows = !host }; r.Shore.Follows = !host; if (r.Police != null) r.Police.Follows = !host; if (r.Hospital != null) r.Hospital.Follows = !host; if (!host) r.Spoken.Clear(); return r;
    }
}

/// <summary>
/// The story for two (PartyKind.Story). The host runs the chapter (core/Story/StoryRun.cs) with its own monster as the hero and the friend's beside it; the scenes run in the steps of the match. The guest's chapter only follows: which scene
/// began when, the goals, the lines and the end come as changes with their step. The small animals of the shore move on every PC by the same rules, and the host sets the ones near a player right (Few of them with every snapshot).
/// </summary>
public sealed partial class WorldSim
{
    private const byte PStory = 13; private enum Tale { Scene, Play, Skip, Goal, Line, End, Stander, Wall, Block, Past, Hall, Post, Words, Core, Star } private const int Beasts = 14, BeastBits = 10 + 18 + 18 + 8 + 8 + 1; private const float Fine = 64; /* boats sail up to 1.2 km out: 2 km fit */
    /// <summary>the chapter, null in every other mode</summary>
    public StoryRun? Story { get; private set; }
    private static readonly string[] AllLines = StoryTexts.Lines().Distinct().ToArray(); private string _scene = ""; private StoryAct _act = StoryAct.Scene; private readonly int[] _count = new int[16]; private readonly bool[] _goal = new bool[16]; private bool _skip; private int[][]? _beastAt;

    private void StoryBegins(PartySetup party)
    {
        Story = party.Tale!.Begin(World, _host); Array.Fill(_count, -1); if (World.Fights is { } own) { Brawl = own; Fights(Story.Hero.Id); } Take(Story.Hero.Id); if (!_host) Story.TellWait(); if (_host) Story.Uttered += s => { int i = Array.IndexOf(AllLines, s); if (i >= 0) Say(Tale.Line, i); else Spell(s); };
    }
    private void Say(Tale what, int b = 0, int c = 0, int d = 0) => _new.Add(new WorldEvent { Kind = PStory, A = (int)what, B = _tick, C = b, D = c, E = d });
    private void Fights(int id) { _f[id] = Brawl[id]; _c[id] = new Count(); }
    /// <summary>a line that stands in no list: as text, 28 bytes in each change, the last one says so</summary>
    private void Spell(string s) { byte[] all = System.Text.Encoding.UTF8.GetBytes(s); if (all.Length > 400) return; Span<byte> b = stackalloc byte[28]; for (int at = 0; at < all.Length; at += 28) { b.Clear(); int n = Math.Min(28, all.Length - at); all.AsSpan(at, n).CopyTo(b); int I(int k, Span<byte> q) => BitConverter.ToInt32(q[(4 * k)..]); _new.Add(new WorldEvent { Kind = PStory, A = (int)Tale.Words, B = _tick, C = n | (at + n == all.Length ? 256 : 0), D = I(0, b), E = I(1, b), F = I(2, b), G = I(3, b), H = I(4, b), I = I(5, b), J = I(6, b) }); } }
    private readonly List<byte> _spelt = new();
    private string? Read(in WorldEvent e) { Span<byte> b = stackalloc byte[28]; int[] q = { e.D, e.E, e.F, e.G, e.H, e.I, e.J }; for (int k = 0; k < 7; k++) BitConverter.TryWriteBytes(b[(4 * k)..], q[k]); foreach (byte x in b[..Math.Clamp(e.C & 255, 0, 28)]) _spelt.Add(x); if (_spelt.Count > 420) _spelt.Clear(); if ((e.C & 256) == 0) return null; string s = System.Text.Encoding.UTF8.GetString(_spelt.ToArray()); _spelt.Clear(); return s; }
    private int StoryJoin(int seat)
    {
        Monster m; if (seat == 0) m = Story!.Hero; else if (Story!.Friend == null) m = Story.Join(); else { m = Story.Friend; Story.Part(false); }
        m.IsPlayer = true; _seat[m.Id] = seat; if (World.Fights != null && _f[m.Id] == null) Fights(m.Id); _c[m.Id] ??= new Count(); Take(m.Id); Put(m, _a[m.Id]); Sat(seat, m.Id); return m.Id;
    }
    /// <summary>host: goes on to the next shot or out of the scene</summary>
    public void SkipScene() { if (_host && Story?.Scene != null) _skip = true; }
    private void StoryBefore()
    {
        _nowTick = _tick; StoryRun g = Story!; if (Stage == PartyPhase.Countdown && _tick >= _startTick) Stage = PartyPhase.Play; if (Stage != PartyPhase.Play) return; if (_skip) { _skip = false; int was = g.Cues.Count; bool now = g.Scene != null; g.Skip(); if (now) Say(Tale.Skip); } g.Frame(World.Dt);
        if (g.Act != StoryAct.Play) foreach (Monster m in World.Monsters) m.In = default;
    }
    private void StoryAfter()
    {
        StoryRun g = Story!; for (int s = 0; s < Roster.Length; s++) { SeatState p = Roster[s]; if (p.Actor < 0 || p is { In: false, Waiting: false }) continue; bool here = p.Actor < World.Monsters.Count && _seat[p.Actor] == s, may = !here && (Waiting?.Invoke(s) ?? false); if (here != p.In || may != p.Waiting) { p.In = here; p.Waiting = may; p.Yes &= here; Seat(s, p); if (!here && s > 0) g.Part(true); } }
        WallsFell(); BlocksFell(); if (Stage != PartyPhase.Play) return; if (g.Match != null) for (int i = 0; i < World.Monsters.Count && i < _f.Length; i++) if (_f[i] != null && Brawl[i] is { } anew && _f[i] != anew) _f[i] = anew; /* swallowed and back, or a rival's successor: another fighter in the same body */ if (g.Match is { } three) for (; _news < three.Notices.Count; _news++) { var q = three.Notices[_news]; _new.Add(new WorldEvent { Kind = PNews, A = (int)q.What, B = _tick, C = q.Who + 1, D = q.Whom + 1, E = (int)MathF.Round(q.Value * 256) }); } string id = g.Scene?.Scene.Id ?? ""; if (id != _scene) { _scene = id; if (id != "") { if (id == "lifeguard") Say(Tale.Stander, Q(g.Places.Witness.X), Q(g.Places.Witness.Z), g.Stander); Say(Tale.Scene, Array.IndexOf(StoryRun.SceneIds, id)); } }
        if (g.Match?.Finale is { } end && !_starTold) { _starTold = true; Say(Tale.Star, end.Who.Id); }
        for (int i = 0; i < g.GoalCount && i < 16; i++) if (g.Count(i) != _count[i] || g.Told(i) != _goal[i]) { _count[i] = g.Count(i); _goal[i] = g.Told(i); Say(Tale.Goal, i, _count[i], _goal[i] ? 1 : 0); }
        if (g.Act != _act) { _act = g.Act; if (_act == StoryAct.Play) Say(Tale.Play, (int)(g.Seconds * 60)); else if (_act is StoryAct.Won or StoryAct.Lost) { Say(Tale.End, (int)_act); Finish(_act == StoryAct.Won ? PartyEnd.ChapterWon : PartyEnd.ChapterLost); } }
    }
    private void StoryRank() { Standings.Clear(); foreach (Monster m in World.Monsters) if (m.IsPlayer || _seat[m.Id] <= -2) Standings.Add(new Standing { Actor = m.Id, Place = Standings.Count + 1, Alive = true, Player = true, Species = m.Species, PeakR = m.PeakR, R = m.R, Eaten = m.Eaten }); }

    // ---- the small ones
    private static uint Spot18(float v) => (uint)Math.Clamp((int)MathF.Round(v * Fine) + 131072, 0, 262143); private static float Spot18(uint v) => ((int)v - 131072) / Fine;
    private void Small(int seat, ref BitWriter w, int bits)
    {
        ShoreLife? s = Story?.Shore; if (s == null || w.Bits + 4 > bits) return; int n = 0, count = Math.Min(s.Count, 1024), most = Math.Min(Beasts, (bits - w.Bits - 4) / BeastBits); Food f = World.Food; Monster? me = null; for (int i = 0; i < World.Monsters.Count; i++) if (_seat[i] == seat) me = World.Monsters[i]; if (me == null) most = 0; _beastAt ??= new int[NetConst.MaxPlayers][]; int[] told = _beastAt[seat] ??= new int[1024]; float near = me == null ? 1 : 3 + 6 * me.R;
        for (int i = 0; i < count && most > 0; i++)
        {
            int e = s.Index(i); if (!f.Alive[e] || !s.Moves(i)) continue; float dx = f.X[e] - me!.X, dz = f.Z[e] - me.Z, u = s.HabitOf(e) == Habit.Sail || e == s.Big ? 0.5f /* a boat is seen from far away: all of them in turn; and the big fish turns so tightly round the hero that it is told of often, wherever this friend is */ : (dx * dx + dz * dz) / (near * near), k = (_tick - told[i]) / (1 + 3 * u) * (s.Raised(i) ? 3 : 1); if (n == most && k <= _score[n - 1]) continue; int at = n < most ? n++ : n - 1; for (; at > 0 && _score[at - 1] < k; at--) { _score[at] = _score[at - 1]; _best[at] = _best[at - 1]; } _score[at] = k; _best[at] = i;
        }
        w.U((uint)n, 4); for (int q = 0; q < n; q++) { int i = _best[q], e = s.Index(i); told[i] = _tick; w.U((uint)i, 10); w.U(Spot18(f.X[e]), 18); w.U(Spot18(f.Z[e]), 18); w.U((uint)Turn16(f.Yaw[e]) >> 8, 8); w.U((uint)Turn16(s.Aim(i)) >> 8, 8); w.Bool(s.Raised(i)); }
    }
    private readonly List<(int tick, float[] x, float[] z)> _past = new(); private int _shoreTick = -1;
    /// <summary>how far the small ones round the own body were from where the host had them at that step: sum, how many, the largest (tests)</summary>
    public double BeastOff, BeastMost; public int BeastTold;
    private void TakeSmall(ref BitReader r, int tick)
    {
        ShoreLife? s = Story?.Shore; if (s == null || r.Bad) return; int n = (int)r.U(4); Food f = World.Food; Monster? own = (uint)Own < (uint)World.Monsters.Count ? World.Monsters[Own] : null; (int tick, float[] x, float[] z) then = default; foreach (var q in _past) if (q.tick == tick) then = q;
        for (int k = 0; k < n; k++)
        {
            int i = (int)r.U(10); float x = Spot18(r.U(18)), z = Spot18(r.U(18)), yaw = r.U(8) * (Num.Tau / 256), dir = r.U(8) * (Num.Tau / 256); bool up = r.Bool(); if (r.Bad || i >= s.Count) return; int e = s.Index(i); if (!f.Alive[e]) continue;
            if (then.x != null && i < then.x.Length) { float dx = x - then.x[i], dz = z - then.z[i], off = MathF.Sqrt(dx * dx + dz * dz); if (_past.Count >= 64 /* who comes late hears in the first second where they went before; that is news, not drift */ && own != null && MathF.Abs(x - own.X) + MathF.Abs(z - own.Z) < 3 + 6 * own.R) { BeastOff += off; BeastTold++; BeastMost = Math.Max(BeastMost, off); } float a = off > 1.5f ? 1 : 0.6f; x = f.X[e] + dx * a; z = f.Z[e] + dz * a; foreach (var q in _past) if (q.tick >= tick && i < q.x.Length) { q.x[i] += dx * a; q.z[i] += dz * a; } /* or the next word, sent before this one was heard, would do it again */ } else if (_shoreTick - tick < 120 && MathF.Abs(x - f.X[e]) + MathF.Abs(z - f.Z[e]) < 4) continue; /* born since that step: the word is of an older place, not of a better one */ s.Placed(i, x, z, yaw, dir, up);   // the difference at that step, laid on where it is by now
        }
    }

    // ---- guest
    private readonly List<WorldEvent> _tale = new(); private double _storyAt = -1; private bool _starTold; private int _starAt = -1, _starWho; private int _openFrom, _playFrom = int.MaxValue; /* the step at which the chapter's clock stood at 0 */
    private void StoryShow(GuestSession s)
    {
        StoryRun g = Story!; ShoreLife life = g.Shore; double view = s.ViewTick; float passed = _storyAt < 0 ? 0 : (float)Math.Clamp((view - _storyAt) / NetConst.Rate, 0, 30); _storyAt = view; if (g.Friend == null) foreach (Monster m in World.Monsters) if (m.Id != g.Hero.Id && m.Species == g.Hero.Species) { g.Take(m); break; } life.Friend = g.Friend is { Alive: true } ? g.Friend : null;
        if (Stage == PartyPhase.Play) for (float left = passed; left > 0; left -= 0.5f) g.Frame(MathF.Min(left, 0.5f)); /* a slow PC keeps the time of the chapter too */ for (int i = 0; i < _tale.Count; i++) { WorldEvent e = _tale[i]; if (e.B > view) continue; _tale.RemoveAt(i--); Told1(e, view); } if (_starAt >= 0 && g.Match != null && (uint)_starWho < (uint)World.Monsters.Count) g.Match.TellFinale(World.Monsters[_starWho], (float)(view - _starAt) / NetConst.Rate); g.Voyage?.TellHeld(g.Count(0) > 0); if (g.Match is { } three) { three.Elapsed = g.Playing ? MathF.Max(0, (float)(view - _openFrom) / NetConst.Rate) : 0; for (int i = 0; i < World.Monsters.Count && i < 16; i++) three.Falls[i] = _f[i]?.Falls ?? 0; } if (_playFrom < int.MaxValue) g.TellClock((float)(view - _playFrom) / NetConst.Rate);
        /* they walk in the step of the own body, as the people of the town do */
        int to = s.Tick; if (_shoreTick < 0 || to - _shoreTick > 60 || to < _shoreTick) _shoreTick = to - 1; long shown = World.Tick; for (; _shoreTick < to; _shoreTick++) { World.At(_shoreTick + 1); life.Step(World, World.Dt); var (x, z) = _past.Count >= 64 && _past[0].x.Length == life.Count /* what is born later needs a past too */ ? (_past[0].x, _past[0].z) : (new float[life.Count], new float[life.Count]); if (_past.Count >= 64) _past.RemoveAt(0); for (int i = 0; i < x.Length; i++) { int e = life.Index(i); x[i] = World.Food.X[e]; z[i] = World.Food.Z[e]; } _past.Add((_shoreTick + 1, x, z)); } World.At(shown);
    }
    private void Told1(in WorldEvent e, double view)
    {
        StoryRun g = Story!; float late = (float)(view - e.B) / NetConst.Rate; switch ((Tale)e.A)
        {
            case Tale.Stander: g.Places.Witness = new(NetConst.At(e.C), World.Island.HeightAt(NetConst.At(e.C), NetConst.At(e.D)), NetConst.At(e.D)); break;
            case Tale.Scene: if ((uint)e.C < (uint)StoryRun.SceneIds.Length) { var at = g.Places.Witness; g.TellScene(StoryRun.SceneIds[e.C]); g.Places.Witness = at; if (late > 0.1f) g.Frame(late); } break;
            case Tale.Block: g.Cordon?.Told(e.C, NetConst.At(e.D), NetConst.At(e.E), 12); break; case Tale.Past: g.Cordon?.TellOut(); break; case Tale.Post: g.Fort?.Post(e.C); break; case Tale.Skip: g.Skip(); break; case Tale.Play: g.TellPlay(e.C / 60f + late); _playFrom = e.B - e.C; _openFrom = e.B; break; case Tale.Goal: g.TellGoal(e.C, e.D, e.E != 0); break;
            case Tale.Core: g.Reactor?.Tell(Math.Max(1, e.C & 3), e.C >> 2 & 15, (e.C & 64) != 0, (e.C & 128) != 0); break;
            case Tale.Star: _starAt = e.B; _starWho = e.C; break; case Tale.Words: if (Read(e) is { } said && late < 3) g.TellLine(said); break;
            case Tale.Line: if (late < 3 && (uint)e.C < (uint)AllLines.Length) g.TellLine(AllLines[e.C]); break; case Tale.End: g.TellEnd(e.C == (int)StoryAct.Won ? StoryAct.Won : StoryAct.Lost); break;
        }
    }
}
