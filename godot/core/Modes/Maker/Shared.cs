using System;
using System.Collections.Generic;
using Making;

namespace Deepmaw.Core.Modes;
using Body = Making.Body; using Thing = Making.Thing;

/// <summary>The maker's mode for two to four (core/Net/MakeNet.cs). Everybody sees every thing from the moment it is made; what is only being typed is seen by the one who types. Each person has a charge and a memory of words of its own.
/// A thing belongs to whoever made it: it follows, guards and obeys that one, and a wild one goes for that one; but anybody on foot may take it, ride it, throw it. Whoever plays a monster can only break and eat things. Alone nothing of this counts.
/// Only the host's rules run; another PC is told what is made (words and seed), where it is and what became of it.</summary>
public sealed partial class Maker
{
    /// <summary>More than one PC plays: seeds and charges are counted for each person.</summary>
    public bool Shared; public const int Longest = 90; /* letters of a phrase */
    sealed class Purse { public float Charge = Full; public int Made; public readonly List<(string Word, float At)> Last = new(); } readonly Purse[] purses = { new(), new(), new(), new() };
    Purse Of(Person p) => purses[p == null ? 0 : p.No & 3];
    List<(string Word, float At)> Said(Person p) => !Shared ? last : Of(p).Last;
    public float ChargeOf(Person p) => !Shared ? Charge : Of(p).Charge;
    public void Charges(Person p, float to) { if (!Shared) Charge = to; else Of(p).Charge = to; }
    /// <summary>The seed of the next thing of this person: what one sees before it is made is what one gets.</summary>
    public uint SeedOf(Person p) => !Shared ? Seed : World.Setup.Seed * 31 + 1000003u * (uint)(1 + (p?.No ?? 0)) + (uint)Of(p).Made;
    void Refills(float dt) { if (!Shared) Charge = MathF.Min(Full, Charge + Refill * dt); else foreach (var q in purses) q.Charge = MathF.Min(Full, q.Charge + Refill * dt); }

    /// <summary>On a guest: a thing that may be made is asked for; the host's word brings it.</summary>
    public Action<Person, string, V, float> Asks;
    /// <summary>What has come into the world since somebody last looked (the host's net).</summary>
    public readonly List<Made> Came = new();
    /// <summary>The one who made it, if it is there.</summary>
    Person Owner(Body b) { if (!Shared || Of(b.Id) is not { By: >= 0 } m || m.By >= Game.People.Count) return null; var p = Game.People[m.By]; return p.Here ? p : null; }
    /// <summary>Nobody plays all the monsters, or all the people have gone: how many are still here on foot.</summary>
    public int Makers { get { int n = 0; foreach (var p in Game.People) if (p.Here) n++; return n; } }

    // ---------------------------------------------------------------- on a guest
    /// <summary>The host has made a thing: it stands here too, under the same number.</summary>
    public Made Arrives(int id, int by, string text, Phrase meant, Thing t, V foot, float yaw)
    {
        Things.Most = 4096; /* the host says what goes */ Things.Next = id; var m = Take(Things.Put(t, foot, yaw), meant.Recipe ?? t.Name); m.By = by; m.Text = text; m.Age = meant.Age; m.Body.Speed = V.Zero; Count++; Used[m.Word] = Used.GetValueOrDefault(m.Word) + 1; if (by >= 0) { var q = purses[by & 3]; q.Made++; q.Last.Add((m.Word, World.Time)); if (q.Last.Count > 24) q.Last.RemoveAt(0); } return m;
    }
    /// <summary>It came apart there: the same pieces here, under the same numbers.</summary>
    public void Falls_(int id, int first, V own, float force) { if (Things.Find(id) is not { Gone: false } b) return; Things.Next = first; b.Ready(); Things.Shatter(b, own, force, V.Zero); foreach (var q in Things.All) if (q.Id >= first && q.Piece && Of(q.Id) == null) Take(q, q.Thing.Name); }
    /// <summary>Once a picture: what has gone is taken away.</summary>
    public void Follow(float dt)
    {
        for (int i = Things.All.Count - 1; i >= 0; i--) { var b = Things.All[i]; b.Age += dt; if (b.Gone) { Things.All.RemoveAt(i); Doings.All.Remove(b.Id); } } for (int i = All.Count - 1; i >= 0; i--) if (All[i].Body.Gone) All.RemoveAt(i);
        for (int i = Doings.Riders.Count - 1; i >= 0; i--) if (Doings.Riders[i].On.Gone) Doings.Riders.RemoveAt(i); foreach (var b in Things.All) if (!b.Piece && !b.Rests && Doings.Of(b) is { } d && (d.Nature.Can & Can.Fly) != 0) d.Beat += dt * Math.Clamp(1.1f * MathF.Pow(b.Weight, 1 / 6f) / MathF.Max(0.25f, MathF.Sqrt(d.Nature.Lift / 100)), 0.8f, 6);
    }
    /// <summary>Whoever is on a thing is where the thing is shown, on every screen; what is in the hands is where the hands are.</summary>
    public void Seated() { foreach (var r in Doings.Riders) if (r.Hold.How != Grasp.Take && r.Who < Game.People.Count) { var p = Game.People[r.Who]; V at = r.At, v = r.Speed; p.X = at.X; p.Y = at.Y; p.Z = at.Z; p.Vx = v.X; p.Vz = v.Z; p.Crouch = 0; } Hands(0); }
    /// <summary>Somebody is on, in or under a thing now, or has it in the hands; hold: the number of the place among those of the thing, -1: nothing.</summary>
    public void Holds(Person p, int id, int hold)
    {
        var r = Doings.Find(p.No); var b = hold < 0 ? null : Things.Find(id); if (b == null || b.Gone) { if (r != null) { r.On.Held = false; Doings.Let(p.No); } return; } var l = Doings.Of(b).Nature.Holds; if (hold >= l.Count || r != null && r.On == b && r.Hold == l[hold]) return; if (r != null) r.On.Held = false; r = Doings.Take(p.No, Heavy, b, l[hold]); b.Held = r.Hold.How == Grasp.Take; r.Steers = Doings.Of(b).Nature.Steered && r.Hold.How is not (Grasp.Hang or Grasp.Take);
    }
}
