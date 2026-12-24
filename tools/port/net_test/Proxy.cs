using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Threading;

namespace Deepmaw.NetTest;

/// <summary>A real bad line between two real programs: takes UDP on one port and passes it on to another, late, unevenly, and not always.   proxy LISTEN TARGET delayMs jitterMs lossPercent [seconds [cutFrom cutTo]]</summary>
public static class Proxy
{
    public static int Run(string[] a)
    {
        int listen = int.Parse(a[1]), target = int.Parse(a[2]), delay = int.Parse(a[3]), jit = int.Parse(a[4]); double loss = double.Parse(a[5]) / 100, life = a.Length > 6 ? double.Parse(a[6]) : 120, from0 = a.Length > 8 ? double.Parse(a[7]) : 0, to0 = a.Length > 8 ? double.Parse(a[8]) : 0; var r = new Random(); long n = 0, lost = 0, bytes = 0;
        using var front = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp) { Blocking = false }; front.Bind(new IPEndPoint(IPAddress.Loopback, listen)); var to = new IPEndPoint(IPAddress.Loopback, target); var guests = new Dictionary<EndPoint, Socket>(); var q = new PriorityQueue<(Socket s, EndPoint to, byte[] d), double>(); var buf = new byte[65536]; var w = System.Diagnostics.Stopwatch.StartNew();
        void Late(Socket s, EndPoint e, int len) { n++; bytes += len; double now = w.Elapsed.TotalSeconds; if (now >= from0 && now < to0 || r.NextDouble() < loss) { lost++; return; } q.Enqueue((s, e, buf.AsSpan(0, len).ToArray()), w.Elapsed.TotalMilliseconds + delay + r.NextDouble() * jit); }
        while (w.Elapsed.TotalSeconds < life)
        {
            try { while (front.Available > 0) { EndPoint from = new IPEndPoint(IPAddress.Any, 0); int len = front.ReceiveFrom(buf, ref from); if (!guests.TryGetValue(from, out Socket? s)) { s = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp) { Blocking = false }; s.Bind(new IPEndPoint(IPAddress.Loopback, 0)); guests[from] = s; } Late(s, to, len); } } catch (SocketException) { }
            foreach (var (e, s) in guests) try { while (s.Available > 0) { EndPoint from = new IPEndPoint(IPAddress.Any, 0); int len = s.ReceiveFrom(buf, ref from); Late(front, e, len); } } catch (SocketException) { }
            while (q.TryPeek(out var p, out double at) && at <= w.Elapsed.TotalMilliseconds) { q.Dequeue(); try { p.s.SendTo(p.d, p.to); } catch (SocketException) { } } Thread.Sleep(1);
        }
        Console.WriteLine($"proxy: {n} datagrams, {lost} lost, {bytes} bytes, {guests.Count} guests"); return 0;
    }
}
