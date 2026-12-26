#nullable enable
using System;
using Deepmaw.Core;
using Deepmaw.Core.Modes;

namespace Deepmaw.Net;

/// <summary>HUNTED over the net: one player is the monster (chosen in the lobby as in the maker's mode, else by turns), the others are people among the people. What the monster perceives of players goes to its seat alone, and to each person only that it is seen itself.</summary>
public sealed partial class WorldSim
{
    public bool Hunted => Party is { Kind: PartyKind.Survive, Hunted: true };
    /// <summary>players choose in the lobby between somebody on foot and a monster</summary>
    public bool Roles => Craft != null || Hunted;
    /// <summary>players who are on foot</summary>
    public int Afoot { get { int n = 0; if (Foot != null) foreach (Person p in Foot.People) if (_walk[p.No] >= 0 && !p.Gone) n++; return n; } }
    /// <summary>this PC's player is the monster: how strongly each person glows, 0 to 1, by number, and whom the aim holds (-1 nobody). On every other PC all stays 0</summary>
    public readonly float[] Glows = new float[4]; public int Locks { get; private set; } = -1;
    /// <summary>this PC's player is a person, and the monster's player perceives it: 0 to 1</summary>
    public float Spotted { get; private set; }
    /// <summary>nobody has offered to be the monster: whose turn it is, or whoever comes next</summary>
    private bool Offers()
    {
        foreach (Survival.Hunter h in Foot!.Hunters) if (h.Played) return true; for (int k = 0; k < Roster.Length; k++) { int s = (Party!.Turn + k) % Roster.Length; if (!Roster[s].In) continue; Turns(s, 8 + (int)Foot.Hunters[0].M.Species); return Playing(s) != null; } return false;
    }
    /// <summary>the seat that plays the monster, or -1</summary>
    public int Monsters { get { if (Roles) for (int s = 0; s < Roster.Length; s++) if (Roster[s] is { Actor: >= 0 and < OnFoot }) return s; return -1; } }
    private bool _nextLock;
    private void HuntedAfter() { if (Stage != PartyPhase.Play || Foot!.Prey is not { } p) return; p.Step(World.Dt, _nextLock); PreyOwn(); }
    private void PreyTold(int seat, ref BitWriter w)
    {
        if (!Hunted || Foot!.Prey is not { } p) return; if (Playing(seat) == p.Hunter) { w.Bool(true); for (int i = 0; i < 4; i++) w.U((uint)(Prey.Glow(p.Seen[i]) * 15), 4); w.U((uint)(p.Locked + 1), 3); } else { w.Bool(false); w.U((uint)(seat < 4 && _walk[seat] == seat ? Prey.Glow(p.Seen[seat]) * 15 : 0), 4); }
    }
    private void PreyHeard(ref BitReader r)
    {
        if (!Hunted) return; bool mine = r.Bool(); Array.Clear(Glows); Locks = -1; Spotted = 0; if (mine) { for (int i = 0; i < 4; i++) Glows[i] = r.U(4) / 15f; Locks = (int)r.U(3) - 1; if (Locks > 3) Locks = -1; } else Spotted = r.U(4) / 15f;
    }
    /// <summary>the host's own player reads the same</summary>
    private void PreyOwn() { if (!Hunted || Foot!.Prey is not { } p) return; bool mine = Playing(0) == p.Hunter; for (int i = 0; i < 4; i++) Glows[i] = mine ? Prey.Glow(p.Seen[i]) : 0; Locks = mine ? p.Locked : -1; Spotted = !mine && _walk[0] == 0 ? Prey.Glow(p.Seen[0]) : 0; }
}
