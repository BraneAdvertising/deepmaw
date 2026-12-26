#nullable enable
using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using Deepmaw.Core;
using Deepmaw.Core.Modes;
using Making;

namespace Deepmaw.Net;

/// <summary>
/// The maker for two to four (PartyKind.Make). Makers are people on foot as in Survival together (FootNet.cs; number OnFoot + seat); whoever plays a monster takes over one of the hunters. What travels: a wish to the host (the typed phrase and a
/// place), its answer to everybody (phrase, seed, place, whose), and from then on only where the thing is and what became of it. Each PC makes the thing itself. The host's rules alone run (core/Modes/Maker), a guest's Maker is filled, so a
/// picture reads the same object as alone.
/// </summary>
public sealed partial class WorldSim
{
    private const byte PMake = 21; private enum It { Text, Made, Broke, Gone, Felt, No } public const int MakerCard = 4; /* on a card: a maker; 8 and the species: that monster */
    /// <summary>the rules of the maker's mode, null in every other mode</summary>
    public Maker? Craft { get; private set; }
    /// <summary>the game: things are worked out on another thread, a phrase takes up to a tenth of a second; tests wait for it</summary>
    public static bool Beside;
    /// <summary>guest: a phrase on its way to the host: text, place, yaw (GuestSession sends it)</summary>
    public readonly Queue<(string text, float x, float y, float z, float yaw)> Wishes = new();
    /// <summary>guest: why the host said no to the last wish, and when</summary>
    public (Refused why, float at) Denied { get; private set; }
    private void MakeBegins()
    {
        Craft = new Maker(World, Party!.Rules()) { Shared = true }; Foot = Craft.Game; Foot.Follows = !_host; Foot.Waits = true; Foot.Settle(World.Town!, World.Setup.Seed); Array.Fill(_mood, -1); _used = new bool[Foot.Spots.Count];
        while (Foot.People.Count < Roster.Length) Foot.Join(); foreach (Person p in Foot.People) p.Gone = true; foreach (Survival.Hunter h in Foot.Hunters) Take(h.M.Id); if (_host) Craft.Things.Broken = new(); else Craft.Asks = (_, text, at, yaw) => { if (Wishes.Count < 4) Wishes.Enqueue((text, at.X, at.Y, at.Z, yaw)); };
    }
    /// <summary>letters, digits, blanks and a few signs, no more than a line</summary>
    public static string CleanPhrase(string? s) { var b = new StringBuilder(); foreach (char c in s ?? "") if (b.Length < Maker.Longest && (char.IsLetterOrDigit(c) || c is ' ' or '-' or '\'' or ',' or '.' or '!' or '?' or '&' or '%')) b.Append(c); return b.ToString().Trim(); }
    public bool Wants(out (string text, float x, float y, float z, float yaw) wish) => Wishes.TryDequeue(out wish);
    public int ActorAt(int seat) => Craft == null || (uint)seat >= (uint)Roster.Length || !Roster[seat].In ? -1 : Roster[seat].Actor;
    private Survival.Hunter? Playing(int seat) { if (Craft != null) foreach (Survival.Hunter h in Foot!.Hunters) if (_seat[h.M.Id] == seat) return h; return null; }

    /// <summary>what a maker wants, as the keys that travel</summary>
    public static PlayerInput PackMaker(Person p) { PlayerInput q = Pack(p); q.Buttons &= unchecked((ushort)~Jump); if (p.WantJump) q.Buttons |= Jump; if (p.WantThrow || p.WantDive) q.Buttons |= Bite; q.AimYaw = (ushort)Turn16(p.AimYaw); q.AimPitch = (sbyte)Math.Clamp(p.AimPitch / (MathF.PI / 2) * 127, -127, 127); return q; }

    // ---- host
    private int MakeJoin(int seat)
    {
        Survival g = Foot!; foreach (Survival.Hunter h in g.Hunters) if (_seat[h.M.Id] == -2 - seat) { Mounts(h, seat); return h.M.Id; }
        return OnFootAs(seat);
    }
    private int OnFootAs(int seat) { Person p = Foot!.People[seat]; _walk[seat] = seat; p.Gone = false; if (Stage == PartyPhase.Lobby) Foot.Beside(p); TakePerson(p); PutPerson(p, _a[OnFoot + seat]); Sat(seat, OnFoot + seat); return OnFoot + seat; }
    private void Mounts(Survival.Hunter h, int seat) { _seat[h.M.Id] = seat; h.Played = true; h.M.IsPlayer = true; h.State = h.State is Hunt.Held or Hunt.Gone ? h.State : Hunt.Feed; Take(h.M.Id); Sat(seat, h.M.Id); }
    private void MakeLeaves(int seat) { if (_walk[seat] == seat) { FootLeave(seat); return; } if (Playing(seat) is { } h) { _seat[h.M.Id] = -2 - seat; h.Played = false; h.M.IsPlayer = false; h.M.In = default; } }
    /// <summary>The lobby: somebody wants to be a maker, or a monster of that kind. With all monsters taken it stays what it was.</summary>
    private void Turns(int seat, int kind)
    {
        if (Stage != PartyPhase.Lobby || kind is not MakerCard and (< 8 or > 11)) return; /* 0 to 3 is only the wish for the other modes */ Survival.Hunter? now = Playing(seat); if (kind == MakerCard) { if (now == null) return; _seat[now.M.Id] = -1; now.Played = false; now.M.IsPlayer = false; OnFootAs(seat); return; }
        if (now == null) { foreach (Survival.Hunter h in Foot!.Hunters) if (!h.Played && _seat[h.M.Id] == -1) { now = h; break; } if (now == null) return; Foot.People[seat].Gone = true; _walk[seat] = -1; }
        now.M.Species = (Species)(kind & 3); Mounts(now, seat);
    }
    private sealed class Order { public int Seat; public string Text = ""; public V At; public float Yaw; public Phrase? Meant; public Making.Thing? Ready; public Task? Work; public uint Seed; }
    private readonly List<Order> _orders = new(); private readonly int[] _askedAt = { -99, -99, -99, -99 };
    /// <summary>host: a guest has typed something</summary>
    public void Wish(int seat, string text, float x, float y, float z, float yaw)
    {
        if (Craft == null || Stage != PartyPhase.Play || (uint)seat >= 4 || _walk[seat] != seat || !(MathF.Abs(x) + MathF.Abs(y) + MathF.Abs(z) + MathF.Abs(yaw) < 1e6f)) return; if (_tick - _askedAt[seat] < 12 || _orders.Exists(q => q.Seat == seat)) { No(seat, Refused.None); return; } _askedAt[seat] = _tick; text = CleanPhrase(text); if (text.Length == 0) return;
        var o = new Order { Seat = seat, Text = text, At = new V(x, y, z), Yaw = yaw, Seed = Craft.SeedOf(Foot!.People[seat]) }; void Do() { o.Meant = Maker.Meant(o.Text); if (o.Meant.Recipe != null) o.Ready = o.Meant.Make(o.Seed); } if (Beside) o.Work = Task.Run(Do); else Do(); _orders.Add(o);
    }
    private void No(int seat, Refused why) => _new.Add(new WorldEvent { Kind = PMake, A = (int)It.No, B = _tick, C = seat, D = (int)why });
    private void MakeBefore()
    {
        for (int i = 0; i < _orders.Count; i++) { Order o = _orders[i]; if (o.Work is { IsCompleted: false }) continue; _orders.RemoveAt(i--); Person p = Foot!.People[o.Seat]; if (o.Work is { IsFaulted: true } || o.Meant?.Recipe == null || o.Ready == null) { No(o.Seat, Refused.Word); continue; } if (!p.Here || p.Down || p.Under > 0) continue; Refused r = Craft!.Make(p, o.Text, o.At.X, o.At.Y, o.At.Z, o.Yaw, out _, o.Meant, o.Ready); if (r != Refused.None) No(o.Seat, r); }
    }
    private readonly HashSet<int> _things = new(); private int _felt; private readonly List<int> _went = new();
    private void MakeAfter()
    {
        Survival g = Foot!; Maker k = Craft!; for (int s = 0; s < Roster.Length; s++) { SeatState q = Roster[s]; if (q.Actor < 0 || q.Actor >= OnFoot || q is { In: false, Waiting: false }) continue; bool here = _seat[q.Actor] == s, may = !here && (Waiting?.Invoke(s) ?? false); if (here != q.In || may != q.Waiting) { q.In = here; q.Waiting = may; q.Yes &= here; Seat(s, q); if (!here && !may) _seat[q.Actor] = -1; } }
        foreach (Maker.Made m in k.Came)
        {
            Body b = m.Body; string text = CleanPhrase(m.Text ?? m.Word); byte[] t = Encoding.UTF8.GetBytes(text); for (int at = 0; at < t.Length; at += 24) { Span<byte> c = stackalloc byte[24]; c.Clear(); int n = Math.Min(24, t.Length - at); t.AsSpan(at, n).CopyTo(c); _new.Add(new WorldEvent { Kind = PMake, A = (int)It.Text, B = _tick, C = b.Id, D = at << 8 | n, E = BitConverter.ToInt32(c), F = BitConverter.ToInt32(c[4..]), G = BitConverter.ToInt32(c[8..]), H = BitConverter.ToInt32(c[12..]), I = BitConverter.ToInt32(c[16..]), J = BitConverter.ToInt32(c[20..]) }); }
            V foot = b.Stand.At; _things.Add(b.Id); _new.Add(new WorldEvent { Kind = PMake, A = (int)It.Made, B = _tick, C = b.Id, D = m.By + 1, E = unchecked((int)b.Thing.Seed), F = Q(foot.X), G = Q(foot.Y), H = Q(foot.Z), I = Turn16(MathF.Atan2(b.Turn.Ahead.X, b.Turn.Ahead.Z)), J = (int)(m.Age * 1000) });
        }
        k.Came.Clear(); foreach (var (id, first, own, force) in k.Things.Broken!) { _things.Remove(id); _new.Add(new WorldEvent { Kind = PMake, A = (int)It.Broke, B = _tick, C = id, D = first, E = Bits(own.X), F = Bits(own.Y), G = Bits(own.Z), H = Bits(force) }); foreach (Body b in k.Things.All) if (b.Piece && b.Id >= first) _things.Add(b.Id); } k.Things.Broken.Clear();
        _went.Clear(); foreach (int id in _things) if (k.Things.Find(id) is not { Gone: false }) _went.Add(id); _went.Sort(); foreach (int id in _went) { _things.Remove(id); _new.Add(new WorldEvent { Kind = PMake, A = (int)It.Gone, B = _tick, C = id }); }
        for (; _felt < k.Deeds.Count; _felt++) { Felt f = k.Deeds[_felt]; int id = -1; foreach (Maker.Made m in k.All) if (m.Word == f.Word) id = m.Body.Id; _new.Add(new WorldEvent { Kind = PMake, A = (int)It.Felt, B = _tick, C = f.Who, D = (int)f.What, E = (int)(f.Power * 1000), F = f.Word == "caught" ? -2 : id }); }
    }
    private static int Bits(float v) => BitConverter.SingleToInt32Bits(v); private static float Bits(int v) => BitConverter.Int32BitsToSingle(v);

    // ---- where the things are: in the snapshots, those that move first
    private const int ThingBits = 1 + 12 + 18 + 18 + 16 + 29 + 6 + 8; private int[][]? _thingTold;
    private struct Laid { public int Tick; public V At; public float QX, QY, QZ, QW; public byte State; public byte Acts; }
    private void Things(int seat, ref BitWriter w, int bits)
    {
        if (Craft == null) return; Maker k = Craft; int moods = Math.Min(4, k.Moods.Count); for (int i = 0; i < moods; i++) { Maker.Mood q = k.Moods[i]; w.U((uint)(Num.Clamp01(q.Nerve) * 255), 8); w.Bool(q.Off); w.Bool(q.Trapped); w.Bool(q.Stuck > 0); }
        int[] told = (_thingTold ??= new int[NetConst.MaxPlayers][])[seat] ??= new int[4096]; Span<int> best = stackalloc int[28]; Span<float> score = stackalloc float[28]; int n = 0, most = Math.Min(28, (Math.Min(bits, w.Bits + 3600) - w.Bits - 1) / ThingBits); List<Body> all = k.Things.All;
        for (int i = 0; i < all.Count && most > 0; i++) { Body b = all[i]; if (b.Gone || b.Held || b.Id > 4095) continue; float s = (_tick - told[b.Id]) * (b.Rests ? b.Still > 1.4f || b.Age > 3 && told[b.Id] > 0 && _tick - told[b.Id] < 60 ? 0.03f : 1 : b.Piece ? 1 : 3); if (n == most && s <= score[n - 1]) continue; int at = n < most ? n++ : n - 1; for (; at > 0 && score[at - 1] < s; at--) { score[at] = score[at - 1]; best[at] = best[at - 1]; } score[at] = s; best[at] = i; }
        for (int q = 0; q < n; q++)
        {
            Body b = all[best[q]]; if (b.Rests && _tick - told[b.Id] < 9) continue; told[b.Id] = _tick; w.Bool(true); w.U((uint)b.Id, 12); w.U(Far(b.At.X, 64, 18), 18); w.U(Far(b.At.Z, 64, 18), 18); w.U(Far(b.At.Y, 64, 16), 16); Facing(ref w, b.Turn); Maker.Made? m = null; foreach (Maker.Made o in k.All) if (o.Body == b) m = o;
            w.Bool(b.Rests); w.Bool(m is { Burn: > 0 } && m.Sense.Fire > 0); w.Bool(b.Piece); w.U((uint)Math.Clamp((int)(m?.Shocks ?? 0), 0, 7), 3); w.U(b.Piece ? 0 : (uint)(k.Doings.Of(b).Acts & 255), 8);
        }
        w.Bool(false);
    }
    /// <summary>a turn in 29 bits: the largest of the four numbers is left out, it follows from the others</summary>
    private static void Facing(ref BitWriter w, Pose p)
    {
        Span<float> q = stackalloc float[4]; float m00 = p.Right.X, m11 = p.Up.Y, m22 = p.Ahead.Z, t = m00 + m11 + m22; if (t > 0) { float s = MathF.Sqrt(t + 1) * 2; q[3] = s / 4; q[0] = (p.Up.Z - p.Ahead.Y) / s; q[1] = (p.Ahead.X - p.Right.Z) / s; q[2] = (p.Right.Y - p.Up.X) / s; } else if (m00 > m11 && m00 > m22) { float s = MathF.Sqrt(1 + m00 - m11 - m22) * 2; q[3] = (p.Up.Z - p.Ahead.Y) / s; q[0] = s / 4; q[1] = (p.Up.X + p.Right.Y) / s; q[2] = (p.Ahead.X + p.Right.Z) / s; } else if (m11 > m22) { float s = MathF.Sqrt(1 + m11 - m00 - m22) * 2; q[3] = (p.Ahead.X - p.Right.Z) / s; q[0] = (p.Up.X + p.Right.Y) / s; q[1] = s / 4; q[2] = (p.Ahead.Y + p.Up.Z) / s; } else { float s = MathF.Sqrt(1 + m22 - m00 - m11) * 2; q[3] = (p.Right.Y - p.Up.X) / s; q[0] = (p.Ahead.X + p.Right.Z) / s; q[1] = (p.Ahead.Y + p.Up.Z) / s; q[2] = s / 4; }
        int big = 0; for (int i = 1; i < 4; i++) if (MathF.Abs(q[i]) > MathF.Abs(q[big])) big = i; float sign = q[big] < 0 ? -1 : 1; w.U((uint)big, 2); for (int i = 0; i < 4; i++) if (i != big) w.U((uint)Math.Clamp((int)MathF.Round((sign * q[i] * 0.70710677f + 0.5f) * 511), 0, 511), 9);
    }
    private static void Facing(ref BitReader r, ref Laid l) { Span<float> q = stackalloc float[4]; int big = (int)r.U(2); float sum = 0; for (int i = 0; i < 4; i++) if (i != big) { q[i] = (r.U(9) / 511f - 0.5f) * 1.4142135f; sum += q[i] * q[i]; } q[big] = MathF.Sqrt(MathF.Max(0, 1 - sum)); (l.QX, l.QY, l.QZ, l.QW) = (q[0], q[1], q[2], q[3]); }
    private static Pose Turned(float x, float y, float z, float w) { float l = 1 / MathF.Sqrt(x * x + y * y + z * z + w * w + 1e-12f); x *= l; y *= l; z *= l; w *= l; return new Pose(new V(1 - 2 * (y * y + z * z), 2 * (x * y + z * w), 2 * (x * z - y * w)), new V(2 * (x * y - z * w), 1 - 2 * (x * x + z * z), 2 * (y * z + x * w)), new V(2 * (x * z + y * w), 2 * (y * z - x * w), 1 - 2 * (x * x + y * y)), V.Zero); }

    // ---- guest
    private readonly Dictionary<int, Laid[]> _laid = new(); private readonly List<WorldEvent> _waits = new(); private readonly Dictionary<int, byte[]> _texts = new(); private sealed class Coming { public string Text = ""; public Phrase? Meant; public Making.Thing? Thing; public Task? Work; } private readonly Dictionary<int, Coming> _coming = new();
    private readonly (int tick, float nerve, bool off, bool held, bool stuck)[] _moods = new (int, float, bool, bool, bool)[4];
    private void TakeThings(ref BitReader r, int tick)
    {
        if (Craft == null) return; int moods = Math.Min(4, Craft.Moods.Count); for (int i = 0; i < moods; i++) { float n = r.U(8) / 255f; bool a = r.Bool(), b = r.Bool(), c = r.Bool(); if (!r.Bad) _moods[i] = (tick, n, a, b, c); }
        while (r.Bool() && !r.Bad) { int id = (int)r.U(12); var l = new Laid { Tick = tick, At = default }; float x = Far(r.U(18), 64, 18), z = Far(r.U(18), 64, 18), y = Far(r.U(16), 64, 16); l.At = new V(x, y, z); Facing(ref r, ref l); l.State = (byte)r.U(6); l.Acts = (byte)r.U(8); if (r.Bad) return; if (!_laid.TryGetValue(id, out Laid[]? ring)) { if (_laid.Count > 4096) return; _laid[id] = ring = new Laid[8]; for (int i = 0; i < 8; i++) ring[i].Tick = -1; } int old = 0; for (int i = 1; i < 8; i++) if (ring[i].Tick < ring[old].Tick) old = i; ring[old] = l; }
    }
    /// <summary>guest: a change is here; the thing is worked out at once, the picture needs it a moment later</summary>
    private void MakeApply(in WorldEvent e)
    {
        if ((It)e.A == It.Text) { int at = e.D >> 8, n = e.D & 255; if (at is < 0 or > 1024 || n > 24) return; if (!_texts.TryGetValue(e.C, out byte[]? t) || t.Length != at) { if (at != 0) return; t = Array.Empty<byte>(); } Span<byte> c = stackalloc byte[24]; BitConverter.TryWriteBytes(c, e.E); BitConverter.TryWriteBytes(c[4..], e.F); BitConverter.TryWriteBytes(c[8..], e.G); BitConverter.TryWriteBytes(c[12..], e.H); BitConverter.TryWriteBytes(c[16..], e.I); BitConverter.TryWriteBytes(c[20..], e.J); _texts[e.C] = [.. t, .. c[..n]]; return; }
        if ((It)e.A == It.Made && _texts.Remove(e.C, out byte[]? all)) { var q = new Coming { Text = CleanPhrase(Encoding.UTF8.GetString(all)) }; uint seed = unchecked((uint)e.E); void Do() { q.Meant = Maker.Meant(q.Text); if (q.Meant.Recipe != null) q.Thing = q.Meant.Make(seed); } if (Beside) q.Work = Task.Run(Do); else Do(); _coming[e.C] = q; } if (_waits.Count < 8192) _waits.Add(e);
    }
    private void MakeShow(double view, float passed)
    {
        Maker k = Craft!; int done = 0; for (; done < _waits.Count && _waits[done].B <= view; done++)
        {
            WorldEvent e = _waits[done]; switch ((It)e.A)
            {
                case It.Made: if (!_coming.Remove(e.C, out Coming? q)) break; try { q.Work?.Wait(); } catch (AggregateException) { break; } if (q.Thing != null) { var m = k.Arrives(e.C, Math.Clamp(e.D - 1, -1, 3), q.Text, q.Meant!, q.Thing, new V(NetConst.At(e.F), NetConst.At(e.G), NetConst.At(e.H)), e.I * (Num.Tau / 65536)); m.Age = e.J * 0.001f; } break;
                case It.Broke: k.Falls_(e.C, e.D, new V(Bits(e.E), Bits(e.F), Bits(e.G)), Bits(e.H)); break; case It.Gone: if (k.Things.Find(e.C) is { } b) b.Gone = true; _laid.Remove(e.C); break;
                case It.Felt: if (view - e.B < 2 * NetConst.Rate && k.Deeds.Count < 4096 && (uint)e.C < (uint)World.Monsters.Count) { string word = e.F == -2 ? "caught" : ""; foreach (Maker.Made m in k.All) if (m.Body.Id == e.F) word = m.Word; k.Deeds.Add(new Felt(World.Time, e.C, (Effect)Math.Clamp(e.D, 0, (int)Effect.Watch), word, e.E / 1000f)); } break;
                case It.No: if (OnFoot + e.C == Own) Denied = ((Refused)Math.Clamp(e.D, 0, (int)Refused.Far), World.Time); break;
            }
        }
        if (done > 0) _waits.RemoveRange(0, done); for (int i = 0; i < k.Moods.Count && i < 4; i++) { Maker.Mood q = k.Moods[i]; (_, q.Nerve, q.Off, q.Trapped, bool stuck) = _moods[i]; q.Stuck = stuck ? 1 : 0; }
        foreach (Body b in k.Things.All) if (!b.Held && _laid.TryGetValue(b.Id, out Laid[]? ring)) Lay(b, ring, view, passed); k.Follow(passed);
        foreach (Maker.Made m in k.All) if (_laid.TryGetValue(m.Body.Id, out Laid[]? ring)) { int at = -1; for (int i = 0; i < 8; i++) if (ring[i].Tick >= 0 && ring[i].Tick <= view && (at < 0 || ring[i].Tick > ring[at].Tick)) at = i; if (at < 0) continue; int s = ring[at].State; bool lit = (s & 2) != 0; m.Burn = lit ? 1 : 0; if (lit && m.Sense.Fire <= 0) m.Sense.Fire = 0.6f; m.Shocks = s >> 3; if (!m.Body.Piece) k.Doings.Of(m.Body).Acts = ring[at].Acts; }
    }
    /// <summary>Between two words it goes evenly; one that lay still for a long time began to move only just before the newer word.</summary>
    private static void Lay(Body b, Laid[] ring, double view, float passed)
    {
        int lo = -1, hi = -1; for (int i = 0; i < 8; i++) { int t = ring[i].Tick; if (t < 0) continue; if (t <= view) { if (lo < 0 || t > ring[lo].Tick) lo = i; } else if (hi < 0 || t < ring[hi].Tick) hi = i; } b.Was = b.At; b.WasTurn = b.Turn; if (lo < 0) return; ref Laid p = ref ring[lo]; float u = 0; Laid q = p; if (hi >= 0) { q = ring[hi]; double from = Math.Max(p.Tick, (p.State & 1) != 0 ? q.Tick - NetConst.SnapEvery : p.Tick); u = (float)Math.Clamp((view - from) / Math.Max(1, q.Tick - from), 0, 1); }
        V at = p.At + (q.At - p.At) * u; if ((at - b.At).Length < 40 && passed > 1e-4f) b.Speed = (at - b.At) * (1 / MathF.Max(passed, 1 / 240f)); else b.Speed = V.Zero; float sign = p.QX * q.QX + p.QY * q.QY + p.QZ * q.QZ + p.QW * q.QW < 0 ? -1 : 1; b.Turn = Turned(p.QX + (sign * q.QX - p.QX) * u, p.QY + (sign * q.QY - p.QY) * u, p.QZ + (sign * q.QZ - p.QZ) * u, p.QW + (sign * q.QW - p.QW) * u); b.At = at; b.Rests = (p.State & 1) != 0 && u <= 0; if (b.Rests) b.Speed = V.Zero;
        b.Was = b.At; b.WasTurn = b.Turn;
    }
}
