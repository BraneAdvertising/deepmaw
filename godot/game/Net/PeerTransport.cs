#nullable enable
using System;
using System.Collections.Generic;
using Deepmaw.Net;
using Godot;

namespace Deepmaw.Game.Net;

/// <summary>Carries the packets of godot/core/Net over any of Godot's MultiplayerPeers: ENet by address today, a Steam peer later, without a change to the sessions. In core's numbers the host is peer 0.</summary>
public sealed class PeerTransport : ITransport, IDisposable
{
    public const int DefaultPort = 47623;
    private readonly MultiplayerPeer _p; private readonly Queue<(int peer, NetSignal s)> _signals = new(); private readonly bool _host; private bool _polled, _was;
    public string Error { get; private set; } = "";
    private PeerTransport(MultiplayerPeer p, bool host)
    {
        _p = p; _host = host;
        p.PeerConnected += id => { if (host && id is <= 1 or > int.MaxValue) { p.DisconnectPeer((int)id); return; } /* a client names its own number: only sound ones */ Tune((int)id); _was = true; _signals.Enqueue((In(id), NetSignal.Connected)); };
        p.PeerDisconnected += id => _signals.Enqueue((In(id), NetSignal.Gone));
    }
    /// <summary>null and why, if the port is taken</summary>
    public static PeerTransport? Host(int port, int guests, out Error e) { var p = new ENetMultiplayerPeer(); e = p.CreateServer(port, guests + 2, 3); return e == Godot.Error.Ok ? new PeerTransport(p, true) : null; }   // two more than seats: who comes too many is told so instead of waiting for nothing
    public static PeerTransport? Join(string address, int port, out Error e) { var p = new ENetMultiplayerPeer(); e = p.CreateClient(address, port, 3); return e == Godot.Error.Ok ? new PeerTransport(p, false) : null; }

    /// <summary>ENet throws unreliable packets away by itself when the line becomes uneven, just when they are needed: off. And it is told to be patient: a PC that builds the island says nothing for a while. Who is gone is judged by the sessions, after ten seconds of silence in play.</summary>
    /// <summary>guest: the line to the host stands (it may still not have let us in)</summary>
    public bool Up => !_host && _p.GetConnectionStatus() == MultiplayerPeer.ConnectionStatus.Connected;
    /// <summary>guest: it has had the host on the line once</summary>
    public bool Known => _was;
    private void Tune(int id) { if (_p is ENetMultiplayerPeer e && e.GetPeer(id) is { } q) { q.ThrottleConfigure(5000, 32, 0); q.SetTimeout(32, 130000, 180000); } }
    /// <summary>what was sent goes out now: the program will not come by for a while</summary>
    public void Flush() { if (_p is ENetMultiplayerPeer e) e.Host?.Flush(); }
    private int In(long id) => _host ? (int)id : 0;
    private int Out(int peer) => _host ? peer : 1;

    public void Send(int peer, ReadOnlySpan<byte> d, bool reliable)
    {
        if (_p.GetConnectionStatus() != MultiplayerPeer.ConnectionStatus.Connected) { if (reliable && !_host) _wait.Add(d.ToArray()); return; }
        _p.SetTargetPeer(Out(peer)); _p.TransferMode = reliable ? MultiplayerPeer.TransferModeEnum.Reliable : MultiplayerPeer.TransferModeEnum.Unreliable; _p.TransferChannel = reliable ? 1 : 0; _p.PutPacket(d);
    }
    /// <summary>speech has a channel of its own: a snapshot never waits for it</summary>
    public void Voice(int peer, ReadOnlySpan<byte> d) { if (_p.GetConnectionStatus() != MultiplayerPeer.ConnectionStatus.Connected) return; _p.SetTargetPeer(Out(peer)); _p.TransferMode = MultiplayerPeer.TransferModeEnum.Unreliable; _p.TransferChannel = 2; _p.PutPacket(d); }
    private readonly List<byte[]> _wait = new();              // a guest says hello before the line stands

    public bool Poll(byte[] b, out int peer, out int len, out NetSignal sig)
    {
        peer = len = 0; sig = NetSignal.Data;
        if (!_polled)
        {
            _polled = true; if (_p.GetConnectionStatus() != MultiplayerPeer.ConnectionStatus.Disconnected) _p.Poll(); var st = _p.GetConnectionStatus(); if (st == MultiplayerPeer.ConnectionStatus.Connected && _wait.Count > 0) { foreach (byte[] w in _wait) Send(0, w, true); _wait.Clear(); }
            if (!_host && st == MultiplayerPeer.ConnectionStatus.Disconnected && !_was && Error == "") { Error = "no answer"; _signals.Enqueue((0, NetSignal.Gone)); }
        }
        if (_p.GetConnectionStatus() != MultiplayerPeer.ConnectionStatus.Disconnected) while (_p.GetAvailablePacketCount() > 0) { int from = _p.GetPacketPeer(); byte[] d = _p.GetPacket(); if (d.Length > b.Length || _host && from <= 1) continue; d.CopyTo(b, 0); peer = In(from); len = d.Length; return true; }
        if (_signals.TryDequeue(out var s)) { peer = s.peer; sig = s.s; return true; }
        _polled = false; return false;                        // the caller has emptied it: look at the socket again next time
    }
    public void Drop(int peer) { if (_host) _p.DisconnectPeer(peer); }
    public void Dispose() { _p.Close(); }
}
