using System;
using System.Collections.Generic;
using Deepmaw.Net;

namespace Deepmaw.NetTest;

/// <summary>One host and its guests in one process, in simulated time: delay, uneven delay, loss, both ways. Reliable packets arrive in order, later when a copy was lost, as with ENet.</summary>
public sealed class BadLine
{
    public double Now, Delay, Jitter, Loss; private bool _cut; private readonly List<(End to, Box box)> _held = new();
    /// <summary>nothing goes through; what is reliable is sent again and again and arrives when the line is back, in its order, as with ENet</summary>
    public bool Cut { get => _cut; set { if (_cut && !value) { double at = Now + 2 * Delay + 0.05; foreach (var (to, box) in _held) { to.In.Add(box with { At = at }); to.LastSure[box.Peer] = at += 1e-6; } _held.Clear(); } _cut = value; } }
    public static int Seed = 5; private readonly Random _r = new(Seed); public long Sent, Lost;
    internal sealed record Box(double At, int Peer, byte[]? Data, NetSignal Sig);
    public sealed class End : ITransport
    {
        internal readonly List<Box> In = new(); private readonly BadLine _l; internal readonly int Id; internal readonly Dictionary<int, End> To = new(); internal readonly Dictionary<int, double> LastSure = new(); internal End(BadLine l, int id) { _l = l; Id = id; } public long BytesIn;
        public void Send(int peer, ReadOnlySpan<byte> d, bool reliable)
        {
            if (!To.TryGetValue(peer, out End? o)) return; double at = _l.Now + _l.Delay + _l._r.NextDouble() * _l.Jitter; _l.Sent++;
            if (reliable) { while (_l._r.NextDouble() < _l.Loss) at += 2 * _l.Delay + 0.05; at = Math.Max(at, o.LastSure.GetValueOrDefault(Id)); if (_l.Cut) { _l._held.Add((o, new Box(0, Id, d.ToArray(), NetSignal.Data))); return; } o.LastSure[Id] = at; }
            else if (_l.Cut || _l._r.NextDouble() < _l.Loss) { _l.Lost++; return; }
            o.In.Add(new Box(at, Id, d.ToArray(), NetSignal.Data)); o.BytesIn += d.Length + 28 + 8;   // UDP and IP, ENet's own few bytes
        }
        public bool Poll(byte[] b, out int peer, out int len, out NetSignal sig)
        {
            int k = -1; for (int i = 0; i < In.Count; i++) if (In[i].At <= _l.Now && (k < 0 || In[i].At < In[k].At)) k = i;
            peer = len = 0; sig = NetSignal.Data; if (k < 0) return false; Box x = In[k]; In.RemoveAt(k); peer = x.Peer; sig = x.Sig; if (x.Data != null) { x.Data.CopyTo(b, 0); len = x.Data.Length; } return true;
        }
        public void Drop(int peer) { if (To.Remove(peer, out End? o)) { o.To.Remove(Id); o.In.Add(new Box(_l.Now + _l.Delay, Id, null, NetSignal.Gone)); } }
        public void Vanish() { foreach (End o in To.Values) o.To.Remove(Id); To.Clear(); }
    }
    public readonly End Host; private int _id; public BadLine() { Host = new End(this, 0); }
    /* the word that a line stands comes after the first packets, as from the real transport (PeerTransport.Poll) */ public End Guest(bool late = false) { var e = new End(this, ++_id); e.To[0] = Host; Host.To[e.Id] = e; Host.In.Add(new Box(late ? Now + 2 : Now, e.Id, null, NetSignal.Connected)); return e; }
}
