#nullable enable
using System;
using System.Collections.Generic;

namespace Deepmaw.Net;

public enum GuestState { Connecting, Playing, Refused, Ended, Lost, /* the host begins another match: make a new session with the same token */ Again }

/// <summary>
/// A guest's side. Its own body answers at once (predicted with the host's own rule, set right when the host's word differs, the difference eased away); everybody else is shown a moment in the past,
/// between two states that have really been. Its clock runs ahead of the host's by just as much as its inputs need to arrive in time.
/// </summary>
public sealed class GuestSession
{
    private const int Ring = 128;
    private readonly ITransport _net; private readonly INetSim _sim; private int _species; private string _name = ""; private bool _card, _awake; private readonly ulong _token; private readonly byte[] _buf = new byte[4096], _out = new byte[NetConst.MaxPacket];
    private readonly PlayerInput[] _in = new PlayerInput[Ring]; private readonly ActorState[] _pred = new ActorState[Ring]; private readonly Frame[] _snap = new Frame[32]; private readonly Frame _scratch = new(); private int _head;
    private double _frac, _view, _hostTick, _jit; private int _sinceHeard, _events, _newest = -1; private float _ex, _ey, _ez, _gx, _gy, _gz /* how fast what is left of a correction is running off */; private bool _hello;
    public GuestState State { get; private set; } = GuestState.Connecting;
    public Refusal Why { get; private set; }
    public int Seat { get; private set; } = -1;
    public int Actor { get; private set; } = -1;
    /// <summary>another body is mine from now on (maker or monster, in the lobby)</summary>
    public void Become(int actor) { if ((uint)actor >= NetConst.MaxActors || actor == Actor) return; Actor = actor; _any = false; if (_newest >= 0 && (_scratch.Present >> actor & 1) != 0) { ActorState t = _scratch.A[actor]; for (int i = 0; i < Ring; i++) _pred[i] = t; } _ex = _ey = _ez = _gx = _gy = _gz = 0; }
    public byte[] Match { get; private set; } = Array.Empty<byte>();
    public int Tick { get; private set; }
    /// <summary>tests: another build of the game</summary>
    public uint Build = NetConst.Build;
    public PlayerInput Input;
    /// <summary>called once when the host has let us in: build the world from Match before the first event arrives</summary>
    public Action? Welcomed;
    public int Corrections { get; private set; }
    public float LargestCorrection { get; private set; }
    /// <summary>the same as a share of the body's radius at that moment</summary>
    public float LargestShare { get; set; }
    /// <summary>pictures so far, and those for which the next state was not there yet: then something may be shown a few steps late</summary>
    public int Pictures { get; private set; }
    public int Starved { get; private set; }
    public string Clock => $"gap {_gap:0.0} jitter {_jit:0.0} behind {_hostTick - _view:0.0} newest {_newest - _view:0.0}";
    public long BytesOut { get; private set; }
    /// <summary>seconds without a word from the host: show "connection lost" after 2</summary>
    public int Patience = NetConst.LostTicks; /* ticks: longer in the lobby */
    public float Silence => _sinceHeard / (float)NetConst.Rate;
    public double ViewTick => _view;
    /// <summary>the host's newest word about everybody</summary>
    public Frame Latest => _snap[_head];
    /// <summary>all corrections together, metres</summary>
    public double CorrectionSum { get; private set; }
    /// <summary>ticks between what this player sees of the others and the host's present</summary>
    public int ViewLag { get; private set; }

    /// <summary>a number this PC keeps from one start of the game to the next (0: none): the host knows by it who had to start the game anew</summary>
    public uint Home { get; init; }
    public GuestSession(ITransport net, INetSim sim, int species, ulong token) { _net = net; _sim = sim; _species = species; _token = token; for (int i = 0; i < _snap.Length; i++) _snap[i] = new Frame(); }

    /// <summary>real time passed; runs zero or more steps</summary>
    public void Update(double seconds)
    {
        Hear(); if (State != GuestState.Playing) return;
        // the clock: a little faster or slower, never a visible jump, unless it is far off
        double want = Lead(), err = _lead - want, speed = 1 - Math.Clamp(err * 0.01, -0.08, 0.08); if (_sure && (err < -4 || err > 20)) { Tick = Math.Max(_newest + 1, Tick - (int)Math.Round(err)); _lead = want; _sure = false; _from = _seq; Rebase(); }   // far off (or just come in): set the clock at once, and wait until the host has seen inputs of the new one
        _hostTick += seconds * NetConst.Rate; _frac += seconds * NetConst.Rate * speed; if (_frac > 30) _frac = 30;
        while (_frac >= 1) { _frac -= 1; Step(); }
        double delay = Math.Min(24, _gap + 1 + 2 * _jit), target = _hostTick - delay, d = target - (_view + seconds * NetConst.Rate); _view = Math.Abs(d) > 60 ? target : _view + seconds * NetConst.Rate * (1 + Math.Clamp(d * 0.05, -0.12, 0.12));   // time runs at most an eighth faster or slower: nobody leaps
        if (_newest >= 0) { Pictures++; if (_view > _newest) Starved++; }
        ViewLag = Math.Clamp((int)Math.Round(Tick - _view), 0, 63);   // the host plays my input at MY tick: that far back lies what I saw
        Glide(ref _ex, ref _gx, (float)seconds); Glide(ref _ey, ref _gy, (float)seconds); Glide(ref _ez, ref _gz, (float)seconds);
    }
    private double _lead = 3, _aim = 3, _gap = NetConst.SnapEvery; private int _missed = -1, _from, _seq; private bool _sure;
    private double Lead() => _aim;                           // ticks an input should lie at the host before its turn: more after every one that was missing there, slowly less when all is well

    private void Step()
    {
        Tick++; _sinceHeard++; if (_sinceHeard > Patience) { State = GuestState.Lost; return; }
        if (_sinceHeard > NetConst.Rate) Input = new PlayerInput { AimYaw = Input.AimYaw }; /* no word for a second: the host has let go of the body long ago, so it does not run on here either, to be pulled back afterwards */ int k = Tick % Ring; _in[k] = Input; ActorState s = _pred[(Tick - 1 + Ring) % Ring]; if (Actor >= 0 && _newest >= 0) _sim.PredictOwn(ref s, Input, Tick); _pred[k] = s;
        if (Tick % NetConst.InputEvery == 0) SendInput(); while (_sim.Wants(out var wish)) { var w = new BitWriter(_out); w.U((uint)Msg.Wish, 8); byte[] t = System.Text.Encoding.UTF8.GetBytes(wish.text); int n = Math.Min(t.Length, 400); w.U((uint)n, 9); for (int i = 0; i < n; i++) w.U(t[i], 8); foreach (float v in new[] { wish.x, wish.y, wish.z, wish.yaw }) w.U(unchecked((uint)BitConverter.SingleToInt32Bits(v)), 32); Send(_out.AsSpan(0, w.Bytes), true); } int doubt = _sim.Doubt(); if (doubt >= 0) { var w = new BitWriter(_out); w.U((uint)Msg.Doubt, 8); w.U((uint)doubt, 16); Send(_out.AsSpan(0, w.Bytes), true); }
    }

    private void SendInput()
    {
        var w = new BitWriter(_out); w.U((uint)Msg.Input, 8); w.U((uint)(_seq & 65535), 16); _seq++; w.U((uint)Tick, 32); w.U((uint)_newest, 32); w.U((uint)ViewLag, 6); w.U(NetConst.Repeat, 4);
        for (int i = 0; i < NetConst.Repeat; i++) { ref PlayerInput p = ref _in[(Tick - i + Ring) % Ring]; if (i > 0) { bool same = p.Equals(_in[(Tick - i + 1 + Ring) % Ring]); w.Bool(!same); if (same) continue; } w.U((byte)p.MoveX, 8); w.U((byte)p.MoveZ, 8); w.U(p.AimYaw, 16); w.U((byte)p.AimPitch, 8); w.U(p.Buttons, 16); }
        Send(_out.AsSpan(0, w.Bytes), false);
    }

    /// <summary>how I want to be called, and as which monster; the host hears it as soon as I am in</summary>
    public void Card(int species, string name) { _species = species; _name = name; _card = true; }
    /// <summary>true while this PC builds the world and makes its pictures ready: it may be silent for a long time then, and the host waits</summary>
    public bool Busy;
    private void Hear()
    {
        if (!Busy && !_awake && State == GuestState.Playing) { _awake = true; var c = new BitWriter(_out); c.U((uint)Msg.Awake, 8); Send(_out.AsSpan(0, c.Bytes), true); }
        if (_card && State == GuestState.Playing) { _card = false; var c = new BitWriter(_out); c.U((uint)Msg.Card, 8); c.U((uint)_species, 8); CardText.Write(ref c, _name); Send(_out.AsSpan(0, c.Bytes), true); }
        if (!_hello) { _hello = true; var w = new BitWriter(_out); w.U((uint)Msg.Hello, 8); w.U(NetConst.Version, 16); w.U((uint)_species & 3, 8); w.U((uint)_token, 32); w.U((uint)(_token >> 32), 32); w.U(Build, 32); w.U(Home, 32); CardText.Write(ref w, _name); _card = false; Send(_out.AsSpan(0, w.Bytes), true); }
        for (int most = 2000; most > 0 && _net.Poll(_buf, out _, out int len, out NetSignal sig); most--)
        {
            if (sig == NetSignal.Connected) continue; if (sig == NetSignal.Gone) { if (State is GuestState.Playing or GuestState.Connecting) State = GuestState.Lost; continue; }
            var r = new BitReader(_buf.AsSpan(0, len)); var m = (Msg)r.U(8);
            if (m == Msg.Refused) { if (State != GuestState.Connecting) continue; Why = (Refusal)r.U(8); State = GuestState.Refused; }
            else if (m == Msg.Bye) State = GuestState.Ended;
            else if (m == Msg.Again) { if (State == GuestState.Playing) { State = GuestState.Again; return; } }
            else if (m == Msg.Welcome && State == GuestState.Connecting) Welcome(ref r);
            else if (State != GuestState.Playing) continue;
            else try { if (m == Msg.Voice) { int from = (int)r.U(3), how = (int)r.U(3); float level = r.U(6) / 63f; bool shut = r.Bool(); int seq = (int)r.U(16), n = (int)r.U(8); if (how <= (int)Hearing.Belly && from < NetConst.MaxPlayers && n is > 0 and <= Talk.Largest && r.BitsLeft >= n * 8 && Heard.Count < 256) { var d = new byte[n]; for (int i = 0; i < n; i++) d[i] = (byte)r.U(8); Heard.Enqueue(new(from, new((Hearing)how, level, shut), (ushort)seq, d)); } } else if (m == Msg.Say) { int from = (int)r.U(3); bool team = r.Bool(); if (from < NetConst.MaxPlayers && HostSession.TakeText(ref r) is { Length: > 0 } text && Read.Count < 64) Read.Enqueue(new(from, team, text)); } else if (m == Msg.Event) TakeEvents(ref r); else if (m == Msg.Snap) TakeSnap(ref r); } catch (Exception x) { Faults++; LastFault = x.ToString(); }   // one bad word of the host does not end the game
        }
    }

    /// <summary>what this player hears, and reads (VoiceNet.cs)</summary>
    public readonly Queue<Spoken> Heard = new(); public readonly Queue<Line> Read = new(); private ushort _spoke; private readonly byte[] _say = new byte[1024];
    /// <summary>a piece of the own voice, every 20 ms while it speaks</summary>
    public void Speak(byte[] d) { if (State != GuestState.Playing || d.Length is 0 or > Talk.Largest) return; var w = new BitWriter(_say); w.U((uint)Msg.Voice, 8); w.U(++_spoke, 16); w.U((uint)d.Length, 8); foreach (byte b in d) w.U(b, 8); _net.Voice(0, _say.AsSpan(0, w.Bytes)); }
    public bool Say(bool team, string text) { text = Talk.Clean(text); if (State != GuestState.Playing || text.Length == 0) return false; var w = new BitWriter(_say); w.U((uint)Msg.Say, 8); w.Bool(team); HostSession.PutText(ref w, text); Send(_say.AsSpan(0, w.Bytes), true); return true; }
    public int Faults { get; private set; } public string LastFault = "";
    private void Welcome(ref BitReader r)
    {
        int seat = (int)r.U(4), actor = (int)r.U(5), tick = (int)r.U(32); var match = new byte[r.U(10)]; for (int i = 0; i < match.Length; i++) match[i] = (byte)r.U(8); if (r.Bad || tick is < 0 or > 1 << 30) return;
        Seat = seat; Actor = actor; Match = match; _hostTick = tick; _view = tick - 6; Tick = tick + 6; State = GuestState.Playing; Welcomed?.Invoke();
    }

    private void TakeEvents(ref BitReader r) { int i = (int)r.U(32); bool gap = i > _events; /* something before these is still on its way: read over them all the same, in a snapshot the people, the army and the police stand behind them */ int near = 0;   /* what is known already is only read over */ while (r.Bool() && !r.Bad) { WorldEvent e = default; e.Kind = (byte)r.U(8); e.A = near = unchecked(near + r.Var()); if (r.Bool()) { e.B = r.Var(); e.C = r.Var(); e.D = r.Var(); e.E = r.Var(); if (r.Bool()) { e.F = r.Var(); e.G = r.Var(); e.H = r.Var(); e.I = r.Var(); e.J = r.Var(); } } if (r.Bad) return; if (gap || i++ < _events) continue; _events++; _sim.Apply(e); } }
    public int EventsTaken => _events; private readonly int[] _logAt = new int[32];
    /// <summary>up to this step every lasting change is here (a snapshot says how many there were)</summary>
    public int CompleteTo { get { int t = -1; for (int i = 0; i < _snap.Length; i++) if (_snap[i].Tick > t && _logAt[i] <= _events) t = _snap[i].Tick; return t; } }

    /// <summary>snapshots whose end was not where the reading ended: writer and reader disagree somewhere (tests: never)</summary>
    public int Misread { get; private set; }
    private void TakeSnap(ref BitReader r)
    {
        int tick = (int)r.U(32), back = (int)r.U(8); bool heard = r.Bool(); int seq = (int)r.U(16), early = (int)r.U(16) - 32768, missed = (int)r.U(8), told = (int)r.VarU(); if (r.Bad || tick <= _newest || tick > 1 << 30 || _newest >= 0 && tick > _hostTick + 1200 * NetConst.Rate) return; Frame? basis = null; if (back > 0) { foreach (Frame f in _snap) if (f.Tick == tick - back) basis = f; if (basis == null) return; }
        if (!Snapshot.Read(ref r, basis, _scratch, tick)) return; if (r.Bool() && !r.Bad) TakeEvents(ref r); _sim.TakeExtra(ref r, tick, Tick); if (r.Bad || r.BitsLeft >= 8) Misread++;
        _head = (_head + 1) % _snap.Length; if (_snap[_head] == basis) _head = (_head + 1) % _snap.Length; _snap[_head].CopyFrom(_scratch); _logAt[_head] = told; bool first = _newest < 0; int old = _newest; _newest = tick; _sinceHeard = 0;
        double off = tick - _hostTick; if (first || Math.Abs(off) > 30) _hostTick = tick; else { _jit += (Math.Min(12, Math.Abs(off)) - _jit) * 0.05; _hostTick += off * 0.1; }
        if (!first) _gap = Math.Max(Math.Min(12, tick - old), _gap - 0.002);
        if (Tick <= tick && !first) { Tick = tick + 10; _lead = Lead(); _from = _seq; _sure = false; Rebase(); }   // this PC stood still (built the island, was asleep): behind the host's present no input can be in time
        if (heard && (short)(seq - _from) >= 0) { /* only what the host says about packets sent since the clock was last set */ if (!_sure) { _sure = true; _lead = early; _missed = missed; } else _lead += (early - _lead) * 0.1; if (((missed - _missed) & 255) > 0) { _aim = Math.Min(20, _aim + 1); _from = _seq + 6; } else _aim = Math.Max(2.5, _aim - 0.003); }   // one miss, one step up; then look again when the step has reached the host
        _missed = missed; SetRight(tick, first);
    }

    /// <summary>the host's word about my own body: where my guess for that tick was wrong, start from the truth and play the inputs since then again</summary>
    private void SetRight(int tick, bool first)
    {
        if (Actor < 0 || (_scratch.Present >> Actor & 1) == 0) return; ActorState truth = _scratch.A[Actor]; if (first) { for (int i = 0; i < Ring; i++) _pred[i] = truth; if (Tick <= tick) return; }
        if (Tick <= tick || Tick - tick >= Ring) { _pred[Tick % Ring] = truth; return; }
        ActorState mine = _pred[tick % Ring], before = _pred[Tick % Ring]; _pred[tick % Ring] = truth; bool off = mine.X != truth.X || mine.Y != truth.Y || mine.Z != truth.Z; for (int f = 3; f < ActorState.Fields && !off; f++) off = mine[f] != truth[f]; off |= _sim.Again; if (!off) return;
        for (int t = tick + 1; t <= Tick; t++) { ActorState s = _pred[(t - 1) % Ring]; _sim.PredictOwn(ref s, _in[t % Ring], t); _pred[t % Ring] = s; }
        ref ActorState now = ref _pred[Tick % Ring]; float dx = NetConst.At(before.X) - NetConst.At(now.X), dy = NetConst.At(before.Y) - NetConst.At(now.Y), dz = NetConst.At(before.Z) - NetConst.At(now.Z), d = MathF.Sqrt(dx * dx + dy * dy + dz * dz); if (first || d <= 0) return; if (((mine.Flags ^ truth.Flags) & (int)ActorFlags.Alive) != 0) { _ex = _ey = _ez = _gx = _gy = _gz = 0; return; }   // swallowed, or back at the beach
        if (d > 0.01f + 0.01f * NetConst.Big(now.Size)) { Corrections++; Corrected?.Invoke(tick, mine, truth, d, d >= 8 * Math.Max(0.1f, NetConst.Big(now.Size)) + 2); } /* a hair's breadth is rounding, not a correction */ CorrectionSum += d; LargestCorrection = Math.Max(LargestCorrection, d); float R = Math.Max(0.1f, NetConst.Big(now.Size)); LargestShare = Math.Max(LargestShare, d / R); if (d < 8 * R + 2) { _ex += dx; _ey += dy; _ez += dz; } else _ex = _ey = _ez = _gx = _gy = _gz = 0;   // far off: simply be there
    }
    /// <summary>What is left of a correction runs off like a damped spring: it sets off gently, is quickest after 0.07 s and has 5 % left after 0.34 s. Thrown by somebody else, a body is told so a round trip later, up to four radii from where it is shown; a glide that began at its full speed was seen as a leap.</summary>
    private static void Glide(ref float e, ref float v, float dt) { const float w = 14; float a = (v + w * e) * dt, k = MathF.Exp(-w * dt); v = (v - w * a) * k; e = (e + a) * k; }
    /// <summary>tests: a correction, for which step, what this PC had guessed and what was true, how far it moves the body now, and whether it is put there at once</summary>
    public Action<int, ActorState, ActorState, float, bool>? Corrected;
    private ActorState _shown; private bool _any;
    private void Rebase() { for (int i = 0; i < Ring; i++) _in[i] = Input; if (Actor < 0 || _newest < 0) return; ActorState t = _scratch.A[Actor]; for (int i = 0; i < Ring; i++) _pred[i] = t; float dx = NetConst.At(_shown.X) - NetConst.At(t.X), dy = NetConst.At(_shown.Y) - NetConst.At(t.Y), dz = NetConst.At(_shown.Z) - NetConst.At(t.Z); dx += _ex; dy += _ey; dz += _ez; if (_any && ((_shown.Flags ^ t.Flags) & (int)ActorFlags.Alive) == 0 && MathF.Sqrt(dx * dx + dy * dy + dz * dz) < 8 * NetConst.Big(t.Size) + 2) { _ex = dx; _ey = dy; _ez = dz; } else _ex = _ey = _ez = _gx = _gy = _gz = 0; _shown = t; /* after ten seconds of standing still hundreds of snapshots come in one picture, each starts anew here: counted from the first each time the sum threw the body a hundred metres away, below the ground */ }   // a glide here too

    /// <summary>my own body now, with what is left of a correction laid over it (metres of the tier)</summary>
    /// <summary>how far the next step has come, 0 to 1</summary>
    public float Part => (float)Math.Min(1, _frac);
    public ActorState Own(out float x, out float y, out float z) { ActorState a = _pred[Tick % Ring]; _shown = a; _any = true; float t = (float)Math.Min(1, _frac) / NetConst.Rate;   // between two steps it goes on: a 144 Hz picture must not see 60 steps
        x = NetConst.At(a.X) + NetConst.At(a.VX) * t + _ex; y = NetConst.At(a.Y) + NetConst.At(a.VY) * t + _ey; z = NetConst.At(a.Z) + NetConst.At(a.VZ) * t + _ez; return a; }

    /// <summary>another body as it is to be drawn now. false: it is not there</summary>
    public bool Seen(int actor, out ActorState a, out float x, out float y, out float z)
    {
        Frame? lo = null, hi = null; uint bit = 1u << actor; foreach (Frame f in _snap) { if (f.Tick < 0 || (f.Present & bit) == 0) continue; if (f.Tick <= _view) { if (lo == null || f.Tick > lo.Tick) lo = f; } else if (hi == null || f.Tick < hi.Tick) hi = f; }
        a = default; x = y = z = 0; if (lo == null && hi == null) return false; if (lo == null) { lo = hi; hi = null; } ref ActorState p = ref lo!.A[actor]; a = p;
        const int alive = (int)ActorFlags.Alive; if (hi != null && (hi.A[actor].Flags & lo!.A[actor].Flags & alive) == 0) { x = NetConst.At(p.X); y = NetConst.At(p.Y); z = NetConst.At(p.Z); _sim.Between(ref a, hi.A[actor], _view); }   // swallowed, or back at the beach: it does not glide there
        else if (hi != null) { ref ActorState q = ref hi.A[actor]; float u = (float)((_view - lo.Tick) / (hi.Tick - lo.Tick)); if (MathF.Abs(NetConst.At(q.X) - NetConst.At(p.X)) + MathF.Abs(NetConst.At(q.Z) - NetConst.At(p.Z)) > 20 * NetConst.Big(p.Size) + 20) u = 0;   /* put somewhere else: it does not glide there */ x = Deepmaw.Core.Num.Lerp(NetConst.At(p.X), NetConst.At(q.X), u); y = Deepmaw.Core.Num.Lerp(NetConst.At(p.Y), NetConst.At(q.Y), u); z = Deepmaw.Core.Num.Lerp(NetConst.At(p.Z), NetConst.At(q.Z), u); a.Yaw = p.Yaw + (int)(Turn(q.Yaw - p.Yaw) * u); a.Size = p.Size + (int)((q.Size - (float)p.Size) * u); _sim.Between(ref a, q, _view); }
        else { float t = (float)Math.Clamp(_view - lo.Tick, 0, NetConst.Rate / 4) / NetConst.Rate; x = NetConst.At(p.X) + NetConst.At(p.VX) * t; y = NetConst.At(p.Y) + NetConst.At(p.VY) * t; z = NetConst.At(p.Z) + NetConst.At(p.VZ) * t; }
        return true;
    }
    private static int Turn(int d) { d &= 65535; return d > 32767 ? d - 65536 : d; }
    private void Send(ReadOnlySpan<byte> d, bool reliable) { BytesOut += d.Length; _net.Send(0, d, reliable); }
    public void Bye() { var w = new BitWriter(_out); w.U((uint)Msg.Bye, 8); Send(_out.AsSpan(0, w.Bytes), true); State = GuestState.Ended; }
}
