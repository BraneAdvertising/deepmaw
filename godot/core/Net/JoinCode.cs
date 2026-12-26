using System;
using System.Text;

namespace Deepmaw.Net;

/// <summary>An address and a port as a short word one can read out on the phone: 8 letters for the game's own port, 12 for any other, in groups of four. Nobody is asked for it and nothing is kept anywhere: it is the address itself, written otherwise (no secret).
/// Only signs that nobody mixes up (no 0 O, 1 I L, 2 Z, 5 S, 8 B, U V: only U). The last sign is a check: every single wrong sign is noticed, and nearly every pair in the wrong order.</summary>
public static class JoinCode
{
    public const string Signs = "ACDEFGHJKMNPQRTUWXY34679"; const int Base = 24; const uint Mix = 0x5A3C96E1; const ushort MixPort = 0x6B2D;
    public const int Short = 8, Long = 12;
    /// <summary>"" for what is no address with four numbers.</summary>
    public static string Of(string address, int port, int usual)
    {
        if (!Numbers(address, out uint a) || port is < 1 or > 65535) return ""; bool own = port == usual; ulong v = a ^ Mix; if (!own) v = v << 16 | (uint)((ushort)port ^ MixPort); var c = new char[own ? Short : Long]; for (int i = c.Length - 2; i >= 0; i--) { c[i] = Signs[(int)(v % Base)]; v /= Base; } c[^1] = Signs[Check(c)];
        var b = new StringBuilder(); for (int i = 0; i < c.Length; i++) { if (i > 0 && i % 4 == 0) b.Append('-'); b.Append(c[i]); } return b.ToString();
    }
    static int Check(ReadOnlySpan<char> c) { int s = 0; for (int i = 0; i < c.Length - 1; i++) s += (i % 2 == 0 ? 5 : 7) * Signs.IndexOf(c[i]); return s % Base; }
    static bool Numbers(string s, out uint a) { a = 0; string[] p = (s ?? "").Split('.'); if (p.Length != 4) return false; foreach (string q in p) { if (q.Length is 0 or > 3 || !byte.TryParse(q, System.Globalization.NumberStyles.None, null, out byte n)) return false; a = a << 8 | n; } return true; }
    /// <summary>Is this meant as a code? An address has a point or a colon in it.</summary>
    public static bool Looks(string typed) { string t = (typed ?? "").Trim(); return t.Length > 0 && !t.Contains('.') && !t.Contains(':') && !t.Equals("localhost", StringComparison.OrdinalIgnoreCase); }
    /// <summary>Back to address and port. False: wrong says in plain words what is the matter.</summary>
    public static bool Read(string typed, int usual, out string address, out int port, out string wrong)
    {
        address = wrong = ""; port = 0; var b = new StringBuilder(); foreach (char q in (typed ?? "").ToUpperInvariant()) { if (char.IsWhiteSpace(q) || q is '-' or '\u2013' or '\u2014' or '_') continue; if (Signs.IndexOf(q) < 0) { wrong = $"There is no \u201c{q}\u201d in a code. Look at it again."; return false; } b.Append(q); }
        string c = b.ToString(); if (c.Length is not (Short or Long)) { wrong = $"A code has {Short} or {Long} letters. This one has {c.Length}."; return false; } if (Signs[Check(c)] != c[^1]) { wrong = "One letter of the code is wrong. Compare it with your friend\u2019s."; return false; }
        UInt128 v = 0; for (int i = 0; i < c.Length - 1; i++) v = v * Base + (uint)Signs.IndexOf(c[i]); if (v >> (c.Length == Short ? 32 : 48) != 0) { wrong = "One letter of the code is wrong. Compare it with your friend\u2019s."; return false; }
        ulong w = (ulong)v; port = usual; if (c.Length == Long) { port = (ushort)w ^ MixPort; w >>= 16; } uint a = (uint)w ^ Mix; address = $"{a >> 24}.{a >> 16 & 255}.{a >> 8 & 255}.{a & 255}"; return port > 0;
    }
}
