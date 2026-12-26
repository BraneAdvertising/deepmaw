#nullable enable
using System;
using System.Collections.Generic;

namespace Deepmaw.Net;

/// <summary>
/// The host's side: it alone runs the world. Guests send what they press, for a tick that lies a little ahead; the host plays each input at its own tick and tells everybody what came of it.
/// The host's own player is seat 0 and goes through Input like the others.
/// </summary>
public sealed class HostSession
{
    private const int Ring = 64;                             // ticks of inputs and of history
    private sealed class Guest
    {
        public int Peer = -1, Seat, Actor = -1, Species, LastHeard, Newest = -1, Acked = -1, EventsSent, First, Snap, ViewLag, Heard, Seq; public bool Awake; public Tap Voice, Lines;
        public string Name = "", NewName = ""; public uint Home; public int NewKind, CardAt = -9999, Since; public bool NewCard; public float Doubts; public ulong Token; public bool In; public int GoneAt = -1;
        public PlayerInput Last; public int LastTick = -1, SeenTick = -1; public ushort Owed; public readonly PlayerInput[] In_ = new PlayerInput[Ring]; public readonly int[] InTick = new int[Ring];
        public readonly Frame[] Held = new Frame[32]; public int Late, Missing;
        public Guest() { Array.Fill(InTick, -1); for (int i = 0; i < Held.Length; i++) Held[i] = new Frame(); }
    }
    private readonly ITransport _net; private readonly INetSim _sim; private readonly Guest[] _g; private readonly PlayerInput[] _in; private readonly byte[] _buf = new byte[4096], _out = new byte[NetConst.MaxPacket];
    private readonly List<WorldEvent> _log = new(1024); private readonly WorldEvent[] _ev = new WorldEvent[256]; private readonly Frame[] _past = new Frame[Ring]; private readonly Frame _now = new();
    private readonly int[] _told = new int[Ring]; private readonly int _seats; private readonly byte[] _match;
    public int Tick { get; private set; }
    public PlayerInput Input;                                 // the host's own player
    public long BytesOut { get; private set; }
    public int LargestPacket { get; private set; }
    /// <summary>people come and go: seat, true = came</summary>
    public Action<int, bool>? Changed;
    /// <summary>no new guests (the match has begun and the host wants it closed)</summary>
    public bool Closed;

    /// <summary>match: whatever a guest needs to build the same world (seed, island, time of day), at most 1000 bytes</summary>
    public HostSession(ITransport net, INetSim sim, int players, int species, ReadOnlySpan<byte> match)
    {
        if (match.Length > 1000) throw new ArgumentException("match settings too long");
        _net = net; _sim = sim; _seats = Math.Clamp(players, 1, NetConst.MaxPlayers); _match = match.ToArray(); _g = new Guest[_seats]; _in = new PlayerInput[_seats];
        for (int i = 0; i < _seats; i++) _g[i] = new Guest { Seat = i }; for (int i = 0; i < Ring; i++) _past[i] = new Frame();
        _g[0].In = true; _g[0].Species = species; _g[0].Actor = sim.Join(0, species);
    }
    /// <summary>Another match with the same people: everybody keeps the seat, gets the word, builds the new world and comes in again.</summary>
    public HostSession(HostSession old, INetSim sim, ReadOnlySpan<byte> match) : this(old._net, sim, old._seats, old._g[0].Species, match)
    {
        for (int s = 1; s < _seats; s++) { Guest o = old._g[s]; if (!o.In) continue; _g[s].Token = o.Token; _g[s].Name = o.Name; _g[s].Home = o.Home; _g[s].GoneAt = 0; if (old._again) continue; var w = new BitWriter(_out); w.U((uint)Msg.Again, 8); Send(o.Peer, _out.AsSpan(0, w.Bytes), true); }
    }
    private bool _again;
    /// <summary>ticks a guest may be silent before its seat is given up: longer in the lobby</summary>
    public int Patience = NetConst.LostTicks;
    /// <summary>it is in, but still builds the island and its first pictures</summary>
    public bool Loading(int seat) => seat > 0 && _g[seat].In && !_g[seat].Awake && Tick - _g[seat].Since < NetConst.BuildTicks * 5; /* one that never says that it is ready must not hold up the others for ever */
    /// <summary>seconds without a word from a guest that is in and ready; 0 for everybody else</summary>
    public float Quiet(int seat) => seat > 0 && seat < _seats && _g[seat] is { In: true, Awake: true } g ? (Tick - g.LastHeard) / (float)NetConst.Rate : 0;
    /// <summary>Tells everybody that another match comes, before its world is built: that can take longer than a guest waits for a word. They knock again and are let in when the new session stands.</summary>
    public void Announce() { if (_again) return; _again = true; for (int s = 1; s < _seats; s++) if (_g[s].In) { var w = new BitWriter(_out); w.U((uint)Msg.Again, 8); Send(_g[s].Peer, _out.AsSpan(0, w.Bytes), true); } }
    /// <summary>the line of that seat is cut, but it may still come back</summary>
    public bool Waiting(int seat) => !_g[seat].In && _g[seat].GoneAt >= 0;
    /// <summary>every lasting change so far, in order</summary>
    public IReadOnlyList<WorldEvent> Log => _log;
    /// <summary>the host's own name and monster; the next match with the same people begins with it</summary>
    public void Card(int species, string name) { _g[0].Species = species; _sim.Card(0, species, name); }
    public int ActorOf(int seat) => _g[seat].Actor;
    public bool IsIn(int seat) => seat >= 0 && seat < _seats && _g[seat].In;
    /// <summary>inputs that came too late / were not there at their tick, since the start</summary>
    public (int late, int missing) InputTrouble(int seat) => (_g[seat].Late, _g[seat].Missing);

    // ---- voice and text (VoiceNet.cs)
    /// <summary>what this PC's own player hears, and reads</summary>
    public readonly Queue<Spoken> Heard = new(); public readonly Queue<Line> Read = new(); private ushort _spoke; private Tap _lines; private readonly byte[] _say = new byte[1024]; public long VoiceOut;
    /// <summary>a piece of the own voice; every 20 ms one while it speaks, the number goes on in a pause (skip)</summary>
    public void Speak(byte[] piece) { if (piece.Length is > 0 and <= Talk.Largest) Passes(0, ++_spoke, piece); }
    public bool Say(bool team, string text) { text = Talk.Clean(text); if (text.Length == 0 || !_lines.Take(Tick, Talk.Lines / (float)Talk.Within, Talk.Lines)) return false; Tells(0, team, text); return true; }
    private void Passes(int from, ushort seq, byte[] d)
    {
        for (int s = 0; s < _seats; s++) { if (s == from || !_g[s].In || s > 0 && !_g[s].Awake) continue; Ear e = _sim.Hears(from, s); if (e.How == Hearing.None) continue; if (s == 0) { if (Heard.Count < 256) Heard.Enqueue(new(from, e, seq, d)); continue; } var w = new BitWriter(_say); w.U((uint)Msg.Voice, 8); w.U((uint)from, 3); w.U((uint)e.How, 3); w.U((uint)(Math.Clamp(e.Level, 0, 1) * 63), 6); w.Bool(e.Muffled); w.U(seq, 16); w.U((uint)d.Length, 8); foreach (byte b in d) w.U(b, 8); _net.Voice(_g[s].Peer, _say.AsSpan(0, w.Bytes)); VoiceOut += w.Bytes; }
    }
    private void Tells(int from, bool team, string text)
    {
        for (int s = 0; s < _seats; s++) { if (!_g[s].In || team && s != from && !_sim.Mates(from, s)) continue; if (s == 0) { if (Read.Count < 64) Read.Enqueue(new(from, team, text)); continue; } var w = new BitWriter(_say); w.U((uint)Msg.Say, 8); w.U((uint)from, 3); w.Bool(team); PutText(ref w, text); Send(_g[s].Peer, _say.AsSpan(0, w.Bytes), true); }
    }
    internal static void PutText(ref BitWriter w, string text) { byte[] t = System.Text.Encoding.UTF8.GetBytes(text); w.U((uint)t.Length, 9); foreach (byte b in t) w.U(b, 8); }
    internal static string TakeText(ref BitReader r) { int n = (int)r.U(9); if (n > 4 * Talk.Letters || r.BitsLeft < n * 8) return ""; var t = new byte[n]; for (int i = 0; i < n; i++) t[i] = (byte)r.U(8); return Talk.Clean(System.Text.Encoding.UTF8.GetString(t)); }

    /// <summary>one step of 1/60 s</summary>
    public void Step()
    {
        Hear(); Tick++; foreach (Guest q in _g) { if (q.Doubts > 0) q.Doubts -= 4f / NetConst.Rate; if (q.NewCard && Tick - q.CardAt >= 30) { q.NewCard = false; q.CardAt = Tick; if (q.In) { if (q.NewKind != 4) q.Species = q.NewKind & 3; q.Name = q.NewName; _sim.Card(q.Seat, q.NewKind, q.NewName); } } }
        if (_strange.Count > 0 && Tick % 30 == 0) { _out4.Clear(); foreach (var (p, until) in _strange) if (Tick > until) _out4.Add(p); foreach (int p in _out4) { _strange.Remove(p); if (!Seated(p)) _net.Drop(p); } }   // a line without a seat is kept for a while only: there are few places
        for (int s = 0; s < _seats; s++) _in[s] = s == 0 ? Input : _g[s].In ? InputAt(_g[s]) : default;
        _sim.Step(Tick, _in);
        for (int n; (n = _sim.TakeEvents(_ev)) > 0;) { for (int i = 0; i < n; i++) _log.Add(_ev[i]); if (n < _ev.Length) break; }
        for (int s = 0; s < _seats; s++) if (_g[s].In && _sim.ActorAt(s) is >= 0 and int body) _g[s].Actor = body;
        _now.Tick = Tick; _now.Present = 0; int c = Math.Min(_sim.ActorCount, NetConst.MaxActors); for (int i = 0; i < c; i++) if (_sim.There(i)) { _now.A[i] = _sim.Actor(i); _now.Present |= 1u << i; }
        _past[Tick % Ring].CopyFrom(_now); _told[Tick % Ring] = _log.Count;
        for (int s = 1; s < _seats; s++)
        {
            Guest g = _g[s]; if (!g.In) { if (g.GoneAt >= 0 && Tick - g.GoneAt > 60 * NetConst.Rate) { g.Token = 0; g.GoneAt = -1; } continue; }
            if (g.Awake && Tick - g.LastHeard == 2 * NetConst.Rate) _sim.Silent(g.Seat);
            if (Tick - g.LastHeard > (g.Awake ? Patience : NetConst.BuildTicks)) { int p = g.Peer; Leave(g, true); _net.Drop(p); continue; }
            SendEvents(g); if ((Tick + s) % NetConst.SnapEvery == 0 || _sim.Urgent) SendSnap(g);   // not all guests in the same tick
        }
    }

    /// <summary>What that player saw of an actor when it pressed the button: for judging bites and blows fairly. At most NetConst.LookBack ticks: nobody is bitten where it stood long ago.</summary>
    public ActorState SeenBy(int seat, int actor)
    {
        if (seat == 0) return _sim.Actor(actor); int back = Math.Clamp(_g[seat].ViewLag, 0, NetConst.LookBack); Frame f = _past[(Tick - back + Ring) % Ring]; return f.Tick == Tick - back && (f.Present >> actor & 1) != 0 ? f.A[actor] : _sim.Actor(actor);
    }

    private PlayerInput InputAt(Guest g) { PlayerInput p = Asked(g); p.Buttons |= g.Owed; g.Owed = 0; return p; }
    private PlayerInput Asked(Guest g)
    {
        int k = Tick % Ring; if (g.InTick[k] == Tick) { g.Last = g.In_[k]; g.LastTick = Tick; return g.Last; }
        if (g.Newest >= 0) g.Missing++; PlayerInput p = g.Last; p.Buttons &= (ushort)~_sim.Presses; if (Tick - g.LastTick > NetConst.Rate / 4) { p.MoveX = p.MoveZ = 0; p.Buttons = 0; }   // it goes on as it was for a quarter of a second, then lets go
        return p;
    }

    private readonly Dictionary<int, int> _strange = new(); private readonly List<int> _out4 = new();
    private bool Seated(int peer) { foreach (Guest q in _g) if (q.In && q.Peer == peer) return true; return false; }
    /// <summary>packets that could not be worked off: the one who sent it is out (tests)</summary>
    public int Faults { get; private set; } public string LastFault = "";
    private void Hear()
    {
        for (int most = 2000; most > 0 && _net.Poll(_buf, out int peer, out int len, out NetSignal sig); most--)
        {
            if (sig == NetSignal.Connected) { if (_strange.Count < 64 && !Seated(peer)) _strange[peer] = Tick + 20 * NetConst.Rate; continue; } /* the first packet can be here before the word that the line stands */ if (sig == NetSignal.Gone) _strange.Remove(peer); Guest? g = null; foreach (Guest q in _g) if (q.In && q.Peer == peer) g = q;
            if (sig == NetSignal.Gone) { if (g != null) Leave(g, true); continue; }
            try
            {
            var r = new BitReader(_buf.AsSpan(0, len)); var m = (Msg)r.U(8);
            if (m == Msg.Hello) { if (g == null) Hello(peer, ref r); }
            else if (g == null) continue;
            else if (m == Msg.Input) TakeInput(g, ref r);
            else if (m == Msg.Awake) { g.Awake = true; g.LastHeard = Tick; }
            else if (m == Msg.Card) { int kind = (int)r.U(8); string name = CardText.Read(ref r); if (!r.Bad && kind < 12) { g.NewCard = true; g.NewKind = kind; g.NewName = name; } }
            else if (m == Msg.Doubt) { int id = (int)r.U(16); if (!r.Bad && g.Doubts < 8) { g.Doubts++; _sim.Doubted(id); } }
            else if (m == Msg.Wish) { int n = (int)r.U(9); if (n <= 400) { /* not on the stack: up to 2000 packets are heard in one step */ byte[] t = new byte[n]; for (int i = 0; i < n; i++) t[i] = (byte)r.U(8); float x = BitConverter.Int32BitsToSingle(unchecked((int)r.U(32))), y = BitConverter.Int32BitsToSingle(unchecked((int)r.U(32))), z = BitConverter.Int32BitsToSingle(unchecked((int)r.U(32))), yaw = BitConverter.Int32BitsToSingle(unchecked((int)r.U(32))); if (!r.Bad) _sim.Wish(g.Seat, System.Text.Encoding.UTF8.GetString(t), x, y, z, yaw); } }
            else if (m == Msg.Voice) { int seq = (int)r.U(16), n = (int)r.U(8); if (n is 0 or > Talk.Largest || r.BitsLeft < n * 8 || !g.Voice.Take(Tick, Talk.PerSecond, Talk.PerSecond / 2)) continue; var d = new byte[n]; for (int i = 0; i < n; i++) d[i] = (byte)r.U(8); Passes(g.Seat, (ushort)seq, d); }
            else if (m == Msg.Say) { bool team = r.Bool(); if (TakeText(ref r) is { Length: > 0 } text && g.Lines.Take(Tick, Talk.Lines / (float)Talk.Within, Talk.Lines)) Tells(g.Seat, team, text); }
            else if (m == Msg.Bye) { Leave(g, false); _net.Drop(peer); }
            }
            catch (Exception x) { Faults++; LastFault = x.ToString(); if (g is { In: true }) Leave(g, true); _net.Drop(peer); }   // whatever it was: the others play on
        }
    }

    private void Hello(int peer, ref BitReader r)
    {
        string name = ""; uint home = 0; int ver = (int)r.U(16), species = (int)r.U(8); ulong token = r.U(32) | (ulong)r.U(32) << 32; if (ver == NetConst.Version) { if (r.U(32) != NetConst.Build) ver = -1; else { home = r.U(32); name = CardText.Read(ref r); } if (r.Bad || species > 3) return; } /* any other version gets its answer, whatever else it said */
        if (ver == NetConst.Version) for (int s = 1; s < _seats; s++) if (_g[s].In && _g[s].Token == token) { if (_g[s].Peer == peer) return; int was = _g[s].Peer; Leave(_g[s], true); _net.Drop(was); }   // it noticed the cut line sooner than this side
        if (ver == NetConst.Version && home != 0) for (int s = 1; s < _seats; s++) if (_g[s] is { In: true, Awake: true } q && q.Home == home && q.Peer != peer && Tick - q.LastHeard > NetConst.Rate * 3 / 2) { int was = q.Peer; Leave(q, true); _net.Drop(was); break; }   /* the program ended and was started anew before this side gave the old line up: one that runs speaks 30 times a second */
        Guest? seat = null; if (ver == NetConst.Version) for (int s = 1; s < _seats; s++) if (!_g[s].In && _g[s].GoneAt >= 0 && _g[s].Token == token) seat = _g[s];   // back after a lost line: the old place
        if (seat == null && ver == NetConst.Version && home != 0) for (int s = 1; s < _seats && seat == null; s++) if (!_g[s].In && _g[s].GoneAt >= 0 && _g[s].Home == home) seat = _g[s];   /* the same PC with a program started anew: another token, and most people never type a name */
        if (seat == null && ver == NetConst.Version && name.Length > 0) for (int s = 1; s < _seats && seat == null; s++) if (!_g[s].In && _g[s].GoneAt >= 0 && _g[s].Name == name) seat = _g[s];   /* a place that is kept for somebody goes to nobody else, also in a match that is closed; who had to start the game anew has another token, but the same name */
        if (seat == null && ver == NetConst.Version && !Closed) { /* a seat with no body of somebody else first */ for (int s = 1; s < _seats && seat == null; s++) if (!_g[s].In && _g[s].GoneAt < 0 && _g[s].Actor < 0) seat = _g[s]; for (int s = 1; s < _seats && seat == null; s++) if (!_g[s].In && _g[s].GoneAt < 0) seat = _g[s]; }
        var w = new BitWriter(_out);
        if (seat == null) { w.U((uint)Msg.Refused, 8); w.U((uint)(ver != NetConst.Version ? Refusal.Version : Closed ? Refusal.Closed : Refusal.Full), 8); Send(peer, _out.AsSpan(0, w.Bytes), true); if (_strange.Count < 64) _strange[peer] = Tick + 3 * NetConst.Rate; return; } _strange.Remove(peer);
        seat.In = true; seat.Name = name; seat.Home = home; seat.Since = Tick; seat.NewCard = false; seat.Peer = peer; seat.Token = token; seat.Species = species; seat.GoneAt = -1; seat.LastHeard = Tick; seat.LastTick = seat.SeenTick = Tick; seat.Owed = 0; seat.Newest = seat.Acked = -1; seat.Heard = seat.Seq = 0; seat.Awake = false; seat.EventsSent = 0; seat.Last = default; Array.Fill(seat.InTick, -1); foreach (Frame f in seat.Held) f.Clear();
        seat.Actor = _sim.Join(seat.Seat, species); if (name.Length > 0) _sim.Card(seat.Seat, species, name);
        w.U((uint)Msg.Welcome, 8); w.U((uint)seat.Seat, 4); w.U((uint)seat.Actor, 5); w.U((uint)Tick, 32); w.U((uint)_match.Length, 10); foreach (byte b in _match) w.U(b, 8); Send(peer, _out.AsSpan(0, w.Bytes), true); Changed?.Invoke(seat.Seat, true);
    }

    private void Leave(Guest g, bool mayReturn) { g.In = false; g.Peer = -1; g.GoneAt = mayReturn ? Tick : -1; if (!mayReturn) g.Token = 0; _sim.Leave(g.Seat); Changed?.Invoke(g.Seat, false); }

    private void TakeInput(Guest g, ref BitReader r)
    {
        int seq = (int)r.U(16), newest = (int)r.U(32), acked = (int)r.U(32), lag = (int)r.U(6), n = (int)r.U(4); if (r.Bad || newest < 0) return; bool latest = g.Heard == 0 || (short)(seq - g.Seq) > 0; if (latest) { g.Seq = seq; g.Newest = newest; }
        g.LastHeard = Tick; g.Heard++; if (acked > g.Acked && acked <= Tick) g.Acked = acked; if (latest) g.ViewLag = lag; if (newest > Tick + Ring - 2) return;   // further ahead than the ring holds: heard, but not played; the snapshot tells the guest how far off its clock is
        PlayerInput p = default;
        for (int i = 0; i < n; i++)
        {
            if (i == 0 || r.Bool()) { p.MoveX = (sbyte)r.U(8); p.MoveZ = (sbyte)r.U(8); p.AimYaw = (ushort)r.U(16); p.AimPitch = (sbyte)r.U(8); p.Buttons = (ushort)r.U(16); }
            if (r.Bad) return; int t = newest - i; if (t <= Tick) { if (i == 0) g.Late++; if (t <= g.LastTick || t <= g.SeenTick) break; g.Owed |= (ushort)(p.Buttons & _sim.Presses); continue; } int k = t % Ring; if (latest || g.InTick[k] != t) { g.InTick[k] = t; g.In_[k] = p; }
        }
        g.SeenTick = Math.Max(g.SeenTick, Math.Min(Tick, newest));
    }

    private void SendSnap(Guest g)
    {
        Frame? basis = null; if (g.Acked >= 0 && Tick - g.Acked < 250) foreach (Frame f in g.Held) if (f.Tick == g.Acked) basis = f;
        g.Snap = (g.Snap + 1) % g.Held.Length; Frame held = g.Held[g.Snap]; if (held == basis) { g.Snap = (g.Snap + 1) % g.Held.Length; held = g.Held[g.Snap]; }
        var w = new BitWriter(_out); w.U((uint)Msg.Snap, 8); w.U((uint)Tick, 32); w.U((uint)(basis == null ? 0 : Tick - basis.Tick), 8);
        w.Bool(g.Newest >= 0); w.U((uint)g.Seq, 16); w.U((uint)(Math.Clamp((long)g.Newest - Tick, -32000, 32000) + 32768), 16); w.U((uint)g.Missing & 255, 8); w.VarU((uint)_log.Count);   // which of the guest's packets came last and how many ticks early it was: it sets its clock by this, and by how many were missing
        Snapshot.Write(ref w, _now, basis, held, g.First, NetConst.MaxPacket * 8 - 9, out int cut); g.First = cut >= 0 ? cut : 0;
        int rest = Again(ref w, g); _sim.Extra(g.Seat, ref w, NetConst.MaxPacket * 8 - 1); if (!w.Overflow) Send(g.Peer, _out.AsSpan(0, w.Bytes), false); else held.Clear();
        /* what did not fit goes beside it, just as unasked: the packet that is sure to come is a whole round trip late when it is lost, and everything behind it waits */ for (int packets = 0; packets < 2 && rest < g.EventsSent; packets++) { w = new BitWriter(_out); w.U((uint)Msg.Event, 8); rest += Changes(ref w, rest, (NetConst.MaxPacket - 70) * 8); Send(g.Peer, _out.AsSpan(0, w.Bytes), false); }
    }

    private void SendEvents(Guest g)
    {
        for (int packets = 0; packets < 4 && g.EventsSent < _log.Count; packets++)   // a late guest gets the past in portions
        {
            var w = new BitWriter(_out); w.U((uint)Msg.Event, 8); g.EventsSent += Changes(ref w, g.EventsSent, (NetConst.MaxPacket - 70) * 8); Send(g.Peer, _out.AsSpan(0, w.Bytes), true);
        }
    }
    /// <summary>The changes of the last moments once more with every snapshot: a lost packet is made good 50 ms later, not a round trip later (houses must break in time with the picture).</summary>
    private int Again(ref BitWriter w, Guest g)
    {
        int from = Tick > 10 ? Math.Min(_told[(Tick - 10) % Ring], g.EventsSent) : 0; bool some = from < g.EventsSent && g.EventsSent - from < 400 /* a giant in the town makes a hundred in ten steps; what does not fit comes with the packets of its own */ && w.Bits < (NetConst.MaxPacket - 420) * 8; w.Bool(some); if (some) return from + Changes(ref w, from, w.Bits + 300 * 8); return g.EventsSent - from < 400 ? from : g.EventsSent; /* who comes late gets the past by the sure way alone */
    }
    private int Changes(ref BitWriter w, int from, int bits)
    {
            int n = 0, near = 0; w.U((uint)from, 32);
            while (from + n < _log.Count && w.Bits < bits) { WorldEvent e = _log[from + n++]; if (e.Kind >= WorldEvent.Moment && Tick - e.B > 2 * NetConst.Rate) e = new WorldEvent { A = near };   /* long past: only its number counts */ w.Bool(true); w.U(e.Kind, 8); w.Var(e.A - near); near = e.A; bool more = e.B != 0 || e.C != 0 || e.D != 0 || e.E != 0; w.Bool(more); if (more) { w.Var(e.B); w.Var(e.C); w.Var(e.D); w.Var(e.E); bool most = (e.F | e.G | e.H | e.I | e.J) != 0; w.Bool(most); if (most) { w.Var(e.F); w.Var(e.G); w.Var(e.H); w.Var(e.I); w.Var(e.J); } } }   // a swallowed island is thousands of neighbours: 2 bytes each
            w.Bool(false); return n;
    }
    private void Send(int peer, ReadOnlySpan<byte> d, bool reliable) { BytesOut += d.Length; LargestPacket = Math.Max(LargestPacket, d.Length); _net.Send(peer, d, reliable); }

    public void Close() { var w = new BitWriter(_out); w.U((uint)Msg.Bye, 8); foreach (Guest g in _g) if (g.In && g.Seat > 0) Send(g.Peer, _out.AsSpan(0, w.Bytes), true); Closed = true; }
}
