#nullable enable
using System;
using System.Collections.Generic;
using System.Text;
using Deepmaw.Core;
using Deepmaw.Core.Modes;

namespace Deepmaw.Net;

/// <summary>How a voice reaches somebody: not at all, from its place, over the radio, plainly (lobby, last page, among those who are out), out of the belly of a monster.</summary>
public enum Hearing : byte { None, Near, Radio, Plain, Belly }
/// <summary>Level 0 to 1: how much of it is left by the distance. Muffled: under water or a house between.</summary>
public readonly record struct Ear(Hearing How, float Level, bool Muffled);
/// <summary>A piece of speech for whoever sits at this PC. Seq counts pieces of 20 ms of that speaker.</summary>
public readonly record struct Spoken(int From, Ear Ear, ushort Seq, byte[] Data);
/// <summary>A line of text.</summary>
public readonly record struct Line(int From, bool Team, string Text);

/// <summary>VOICE AND TEXT (docs/VOICE.md). The host decides who hears whom and sends a piece to nobody else. Nothing is kept. What a piece holds is the codec's business (game/Net), here it is only bytes.</summary>
public static class Talk
{
    public const int Largest = 160 /* bytes of a piece */, PerSecond = 60, Letters = 120, Lines = 5, Within = 10; public const float RadioFrom = 28, RadioUntil = 22, Clear = 18, Gone = 30, Inside = 2;
    /// <summary>So far a monster is heard by another: by the size of the larger one.</summary>
    public static float Reach(float ra, float rb) => MathF.Max(40, 60 * MathF.Max(ra, rb));
    /// <summary>The same between any two; people: their size does not count.</summary>
    public static float Reach(bool pa, bool pb, float ra, float rb) => pa && pb ? Gone : pa != pb ? Gone + 4 * MathF.Max(pa ? 0 : ra, pb ? 0 : rb) : Reach(ra, rb);
    /// <summary>1 near by, 0 at the end of the reach; clear: up to there nothing is lost.</summary>
    public static float Level(float d, float clear, float reach) { float u = Num.Clamp01((reach - d) / MathF.Max(1e-3f, reach - clear)); return u * u; }
    /// <summary>What can be read, no line breaks, nothing that turns the writing round.</summary>
    public static string Clean(string? s)
    {
        var b = new StringBuilder(); foreach (char c in s ?? "") { if (b.Length >= Letters) break; if (char.IsControl(c) || char.IsSurrogate(c) || char.GetUnicodeCategory(c) is System.Globalization.UnicodeCategory.Format or System.Globalization.UnicodeCategory.LineSeparator or System.Globalization.UnicodeCategory.ParagraphSeparator or System.Globalization.UnicodeCategory.PrivateUse or System.Globalization.UnicodeCategory.OtherNotAssigned) continue; b.Append(c); } return b.ToString().Trim();
    }
}

/// <summary>So many in a second, some more at once; what is above that is thrown away.</summary>
public struct Tap { float left; int at; bool open; public bool Take(int tick, float perSecond, float most) { if (!open) { open = true; left = most; at = tick; } left = MathF.Min(most, left + (tick - at) * perSecond / NetConst.Rate); at = tick; if (left < 1) return false; left--; return true; } }

/// <summary>The pieces of one speaker in their order again. It waits as long as the line is uneven, no longer; a piece that never comes is a gap (the codec bridges it).</summary>
public sealed class Pieces
{
    readonly SortedDictionary<int, Spoken> held = new(); int next = -1, last = -1, quiet; float wait = 3; bool runs; /* pieces of 20 ms it waits before it begins */ public float Wait => wait; public int Lost { get; private set; } public int Late { get; private set; } public int Held => held.Count; public bool Speaks => runs;
    public void Put(in Spoken p)
    {
        int s = last < 0 ? p.Seq + 65536 : last + (short)(p.Seq - (ushort)last); if (last >= 0 && Math.Abs(s - last) > 250) { held.Clear(); runs = false; next = -1; } last = Math.Max(s, Math.Abs(s - last) > 250 ? s : last); if (runs && s < next) { Late++; wait = MathF.Min(8, wait + 1); return; } held[s] = p; if (held.Count > 24) { foreach (int k in held.Keys) { held.Remove(k); break; } }
    }
    /// <summary>Every 20 ms. True: a piece, or with null a gap that has to be bridged. False: nobody speaks.</summary>
    public bool Take(out Spoken? piece)
    {
        piece = null; if (!runs) { if (held.Count == 0) { quiet = 0; return false; } if (held.Count < (int)MathF.Round(wait) && ++quiet < (int)MathF.Round(wait) + 1) return false; runs = true; quiet = 0; foreach (int k in held.Keys) { next = k; break; } }
        if (held.Remove(next, out Spoken p)) { piece = p; next++; quiet = 0; wait = MathF.Max(2, wait - 0.004f); /* too much in store: it lets one go to be nearer again */ if (held.Count > wait + 3) { foreach (int k in held.Keys) { held.Remove(k); next = k + 1; break; } } return true; }
        if (held.Count > 0) { Lost++; next++; return true; } if (++quiet > 5) { runs = false; next = -1; quiet = 0; return false; } next++; return true;   /* nothing more comes: it bridges 100 ms, then it is quiet */
    }
}

public sealed partial class WorldSim
{
    /// <summary>people are heard by a monster somebody plays, and the other way round; the host can switch it off</summary>
    public bool Overheard => Party is not { Deaf: true }; private readonly bool[] _radio = new bool[16];
    private bool Stands(int actor, out V3 at, out float r, out bool under)
    {
        at = default; r = 0; under = false; if (actor >= OnFoot) { if (Foot == null || actor - OnFoot >= Foot.People.Count) return false; Person p = Foot.People[actor - OnFoot]; at = new(p.X, p.Y + 1.5f, p.Z); under = p.Under > 0; return p.Here; }
        if ((uint)actor >= (uint)World.Monsters.Count) return false; Monster m = World.Monsters[actor]; at = new(m.X, m.Y + 1.2f * Growth.ModelHeight * 0.7f * m.R, m.Z); r = m.R; under = m.Sunk > 0.6f * m.R; return m.Alive;
    }
    private readonly record struct V3(float X, float Y, float Z);
    private int OutSince(int actor) { ActorState a = _a[actor]; return a.Health < 0 ? -a.Health : -1; }
    /// <summary>host: what the player of one seat hears of the player of another</summary>
    public Ear Hears(int from, int to)
    {
        if (from == to || (uint)from >= (uint)Roster.Length || (uint)to >= (uint)Roster.Length || Roster[from] is not { In: true, Actor: >= 0 } f || Roster[to] is not { In: true, Actor: >= 0 } t) return default; if (Party == null || Stage != PartyPhase.Play) return new(Hearing.Plain, 1, false);
        bool speaks = Stands(f.Actor, out V3 a, out float ra, out bool ua), listens = Stands(t.Actor, out V3 b, out float rb, out bool ub); float dx = a.X - b.X, dy = a.Y - b.Y, dz = a.Z - b.Z, d = MathF.Sqrt(dx * dx + dy * dy + dz * dz);
        if (!speaks) { if (!listens) return new(Hearing.Plain, 1, false); /* those who are out are among themselves */ if (OutSince(f.Actor) is >= 0 and int since && _tick - since < Talk.Inside * NetConst.Rate) { float l = Talk.Level(d, Talk.Clear, MathF.Max(Talk.Gone, Talk.Reach(ra, rb) / 2)); return l > 0 ? new(Hearing.Belly, l, true) : default; } return default; }
        if (!listens) return new(Hearing.Near, 1, false); /* whoever is out watches and hears the living */ bool pa = f.Actor >= OnFoot, pb = t.Actor >= OnFoot, shut = ua || ub || ra < 6 && rb < 6 && World.Town is { } town && d < 200 && town.Blocks(a.X, a.Y, a.Z, b.X, b.Y, b.Z);
        if (pa && pb) { ref bool radio = ref _radio[from * 4 + to]; radio = d > (radio ? Talk.RadioUntil : Talk.RadioFrom); float near = Talk.Level(d, Talk.Clear, Talk.Gone); return radio ? new(Hearing.Radio, Num.Clamp01(1 - d / 600), false) : new(Hearing.Near, near, shut); }
        if (pa != pb && !Overheard) return default; float reach = Talk.Reach(pa, pb, ra, rb), level = Talk.Level(d, 0.45f * reach, reach); return level > 0 ? new(Hearing.Near, level, shut) : default;
    }
    /// <summary>the same side: all on foot, or all who play the monsters in the maker's mode; elsewhere every monster is for itself and a line for the team goes to all</summary>
    public bool Mates(int from, int to) => !Roles || (Roster[from].Actor >= OnFoot) == (Roster[to].Actor >= OnFoot);
}
