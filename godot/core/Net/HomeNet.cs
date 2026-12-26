#nullable enable
using System;
using System.Collections.Generic;

namespace Deepmaw.Net;

/// <summary>Which of this computer's addresses a friend can use. Many PCs have several network cards: a real one, those of virtual machines, a company's VPN, Tailscale. Only the names and addresses go in, so that it can be checked without a network.</summary>
public static class HomeNet
{
    /// <summary>Home: the address in the house, "" when there is none. Tail: the one for friends in the same Tailscale network, or "". Open: Home is no address of a house but one of the internet itself (no router between).</summary>
    public readonly record struct Ways(string Home, string Tail, bool Open);
    static readonly string[] Virtual = { "virtual", "vbox", "vmware", "vmnet", "vethernet", "hyper-v", "wsl", "docker", "veth", "br-", "bridge", "tun", "tap", "wg", "wireguard", "vpn", "ppp", "zerotier", "zt", "virbr", "loopback", "hamachi", "bluetooth" };
    /// <summary>cards: name and address, as the system lists them; route: the address from which the system would go into the internet, or "".</summary>
    public static Ways Pick(IEnumerable<(string Card, string Address)> cards, string route)
    {
        string home = "", tail = ""; int best = int.MinValue; foreach (var (card, a) in cards)
        {
            if (!Four(a, out int x, out int y) || x is 0 or 127 || x == 169 && y == 254) continue; string name = (card ?? "").ToLowerInvariant(); bool shared = x == 100 && y is >= 64 and < 128;
            if (shared && (a != route || name.Contains("tailscale") || name.StartsWith("utun"))) { tail = a; continue; } /* a few providers give such an address to the only card there is */
            int worth = (Inner(a) ? 4 : 2) + (a == route ? 3 : 0) + (x == 192 && y == 168 ? 1 : 0) - (Made(name) ? 20 : 0); if (worth > best) { best = worth; home = a; }
        }
        return new(home, tail, home.Length > 0 && !Inner(home));
    }
    static bool Made(string name) { foreach (string v in Virtual) if (v.Length < 4 ? name.StartsWith(v) || name.Contains(' ' + v) : name.Contains(v)) return true; return false; }
    static bool Four(string? a, out int x, out int y) { x = y = 0; string[] p = (a ?? "").Split('.'); if (p.Length != 4) return false; foreach (string q in p) if (!byte.TryParse(q, out _)) return false; x = int.Parse(p[0]); y = int.Parse(p[1]); return true; }
    /// <summary>addresses that nobody can reach from outside: a house, or a provider that shares one address among many</summary>
    public static bool Inner(string a) => Four(a, out int x, out int y) && (x is 10 or 127 or 0 || x == 192 && y == 168 || x == 172 && y is >= 16 and < 32 || x == 169 && y == 254 || x == 100 && y is >= 64 and < 128 || x == 198 && (y is 18 or 19) || a.StartsWith("192.0.2.") || a.StartsWith("198.51.100.") || a.StartsWith("203.0.113.") /* kept for tests and books */);
}
