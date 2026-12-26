#nullable enable
using System;
using System.Collections.Generic;
using System.Text;
using Godot;

namespace Deepmaw.Game.Net;

/// <summary>Finds matches in the same house without typing an address: the guest calls into the local network, every host answers with its name, port and free places. Nothing leaves the local network.</summary>
public sealed class LanFinder : IDisposable
{
    public const int Port = 47624; private const string Ask = "DEEPMAW?1", Tell = "DEEPMAW!1"; public readonly record struct Found(string Address, int Port, string Name, int Players, int Seats, bool Running = false); /* added to the players: there is room, but the match runs */ public const int Runs = 100;
    private readonly PacketPeerUdp _u = new(); private readonly bool _host; private double _next; public readonly Dictionary<string, Found> Matches = new(); public readonly bool Works;
    /// <summary>host: what to answer</summary>
    public Func<(int port, string name, int players, int seats)>? Answer;
    public LanFinder(bool host, int port = Port) { _host = host; _port = port; _u.SetBroadcastEnabled(true); Works = _u.Bind(host ? port : 0) == Error.Ok; }
    private readonly int _port;
    public void Update(double seconds)
    {
        if (!Works) return; if (!_host && (_next -= seconds) <= 0) { _next = 1; foreach (string to in new[] { "255.255.255.255", "127.0.0.1" }) { _u.SetDestAddress(to, _port); _u.PutPacket(Encoding.UTF8.GetBytes(Ask)); } }
        for (int most = 32; most > 0 && _u.GetAvailablePacketCount() > 0; most--)
        {
            byte[] d = _u.GetPacket(); string ip = _u.GetPacketIP(); int port = _u.GetPacketPort(); if (d.Length > 200) continue; string t = Encoding.UTF8.GetString(d);
            if (_host) { if (t == Ask && Answer != null) { var a = Answer(); string n = a.name.Length > 24 ? a.name[..24] : a.name; _u.SetDestAddress(ip, port); _u.PutPacket(Encoding.UTF8.GetBytes($"{Tell}|{a.port}|{a.players}|{a.seats}|{n}")); } continue; }
            string[] p = t.Split('|', 5); if (p.Length == 5 && p[0] == Tell && int.TryParse(p[1], out int gp) && gp is > 0 and < 65536 && int.TryParse(p[2], out int n1) && int.TryParse(p[3], out int n2)) { p[4] = Deepmaw.Net.CardText.Clean(p[4]); string key = p[4] + gp; if (Matches.Count >= 32 && !Matches.ContainsKey(key)) continue; if (!Matches.ContainsKey(key) || ip != "127.0.0.1") Matches[key] = new Found(ip, gp, p[4], n1 % Runs, n2, n1 >= Runs); }
        }
    }
    public void Dispose() => _u.Close();
}
