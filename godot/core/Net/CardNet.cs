#nullable enable
using System;
using System.Text;
using Deepmaw.Core;

namespace Deepmaw.Net;

/// <summary>A name on its way: at most 12 characters and 20 bytes, letters, digits, blanks and - _ . only. What a guest sends is cleaned by the host, whatever it was.</summary>
public static class CardText
{
    public const int Most = 12, Bytes = 20;
    public static string Clean(string? s)
    {
        var b = new StringBuilder(); foreach (char c in s ?? "") if (b.Length < Most && (char.IsLetterOrDigit(c) || c is '-' or '_' or '.' || c == ' ' && b.Length > 0 && b[^1] != ' ')) { b.Append(c); if (Encoding.UTF8.GetByteCount(b.ToString()) > Bytes) { b.Length--; break; } } return b.ToString().Trim();
    }
    internal static void Write(ref BitWriter w, string s) { byte[] b = Encoding.UTF8.GetBytes(Clean(s)); w.U((uint)b.Length, 5); foreach (byte q in b) w.U(q, 8); }
    internal static string Read(ref BitReader r) { int n = (int)r.U(5); if (n > Bytes) return ""; Span<byte> b = stackalloc byte[n]; for (int i = 0; i < n; i++) b[i] = (byte)r.U(8); return r.Bad ? "" : Clean(Encoding.UTF8.GetString(b)); }
    /// <summary>in a change: B the length, C to G the bytes</summary>
    internal static WorldEvent In(byte kind, int seat, string s) { Span<byte> b = stackalloc byte[Bytes]; b.Clear(); int n = Encoding.UTF8.GetBytes(s, b); return new WorldEvent { Kind = kind, A = seat, B = n, C = BitConverter.ToInt32(b), D = BitConverter.ToInt32(b[4..]), E = BitConverter.ToInt32(b[8..]), F = BitConverter.ToInt32(b[12..]), G = BitConverter.ToInt32(b[16..]) }; }
    internal static string Of(in WorldEvent e) { Span<byte> b = stackalloc byte[Bytes]; BitConverter.TryWriteBytes(b, e.C); BitConverter.TryWriteBytes(b[4..], e.D); BitConverter.TryWriteBytes(b[8..], e.E); BitConverter.TryWriteBytes(b[12..], e.F); BitConverter.TryWriteBytes(b[16..], e.G); return Clean(Encoding.UTF8.GetString(b[..Math.Clamp(e.B, 0, Bytes)])); }
}

/// <summary>Names of the players, and another monster while the lobby is open. At the end of a match the choice counts for the next one (HostSession keeps it).</summary>
public sealed partial class WorldSim
{
    private const byte PName = 15;
    /// <summary>by seat; empty: none given</summary>
    public readonly string[] Names = { "", "", "", "" };
    public string NameOf(int actor) { Known(); return (uint)actor < (uint)_called.Length ? _called[actor] ?? "" : ""; }
    /// <summary>was that ever a player's? Who has left keeps the name in the result</summary>
    public bool WasPlayer(int actor) { Known(); return (uint)actor < (uint)_called.Length && _called[actor] != null; }
    public bool HasLeft(int actor) { if (!WasPlayer(actor)) return false; foreach (SeatState p in Roster) if (p.Actor == actor && (p.In || p.Waiting)) return false; return true; }
    private readonly string?[] _called = new string?[NetConst.MaxActors];
    private void Vacant(int seat) { if (Roster[seat] is { In: false, Waiting: false }) Names[seat] = ""; }
    /// <summary>a seat can be taken by somebody else later: the name goes with the body</summary>
    private void Known() { for (int s = 0; s < Roster.Length; s++) if (Roster[s] is { In: true, Actor: var a } && (uint)a < (uint)_called.Length) _called[a] = Names[s]; }
    public void Card(int seat, int species, string name)
    {
        if (!_host || Party == null || (uint)seat >= (uint)Roster.Length || !Roster[seat].In) return; name = CardText.Clean(name); if (name != Names[seat]) { Known(); Names[seat] = name; _new.Add(CardText.In(PName, seat, name)); }
        if (Craft != null) { Turns(seat, species); return; } SeatState p = Roster[seat]; if (Stage != PartyPhase.Lobby || Foot != null || Story != null || species is < 0 or > 3 || (uint)p.Actor >= (uint)World.Monsters.Count) return; Monster m = World.Monsters[p.Actor]; if (m.Species == (Species)species) return; m.Species = (Species)species; Enter(m, false); Take(m.Id); Put(m, _a[m.Id]); p.Species = m.Species; Seat(seat, p);
    }
}
