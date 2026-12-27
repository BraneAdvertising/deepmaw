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
    void Refills(float dt) { if (Game.Setup.Peace) { Charge = Full; last.Clear(); foreach (var q in purses) q.Charge = Full; return; } if (Game.Setup.Grows && Game.Elapsed < Game.Setup.Truce) dt *= 2; /* while it is small and nobody is hunted, one builds */ if (!Shared) Charge = MathF.Min(Full, Charge + Refill * dt); else foreach (var q in purses) q.Charge = MathF.Min(Full, q.Charge + Refill * dt); }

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
    public Made Arrives(int id, int by, string text, string word, Thing t, V foot, float yaw, float age, int nth)
    {
        Things.Most = 4096; /* the host says what goes */ Things.Next = id; var m = Take(Things.Put(t, foot, yaw), word ?? t.Name); m.By = by; m.Text = text; m.Age = age; m.Nth = nth; m.Body.Speed = V.Zero; Count++; if (nth == 0) Used[m.Word] = Used.GetValueOrDefault(m.Word) + 1; if (by >= 0) { var q = purses[by & 3]; if (nth == 0) q.Made++; if (nth == 0) { q.Last.Add((m.Word, World.Time)); if (q.Last.Count > 24) q.Last.RemoveAt(0); } } return m;
    }
    /// <summary>It came apart there: the same pieces here, under the same numbers.</summary>
    public void Falls_(int id, int first, V own, float force) { if (Things.Find(id) is not { Gone: false } b) return; Things.Next = first; b.Ready(); Things.Shatter(b, own, force, V.Zero); foreach (var q in Things.All) if (q.Id >= first && q.Piece && Of(q.Id) == null) Take(q, q.Thing.Name); }
    /// <summary>Once a picture: what has gone is taken away.</summary>
    public void Follow(float dt)
    {
        Does_();
        for (int i = Things.All.Count - 1; i >= 0; i--) { var b = Things.All[i]; b.Age += dt; if (b.Gone) { Things.All.RemoveAt(i); Doings.All.Remove(b.Id); } } for (int i = All.Count - 1; i >= 0; i--) if (All[i].Body.Gone) All.RemoveAt(i);
        for (int i = Doings.Riders.Count - 1; i >= 0; i--) if (Doings.Riders[i].On.Gone) Doings.Riders.RemoveAt(i); foreach (var b in Things.All) if (!b.Piece && !b.Rests && Doings.Of(b) is { } d && (d.Nature.Can & Can.Fly) != 0) d.Beat += dt * Math.Clamp(1.1f * MathF.Pow(b.Weight, 1 / 6f) / MathF.Max(0.25f, MathF.Sqrt(d.Nature.Lift / 100)), 0.8f, 6);
    }
    /// <summary>The deeds of the things, for the picture: when it is their hour the host has said (Ongoing.Acts); one that has somebody or something for its aim comes as a word of its own.</summary>
    void Does_() { if (Seen == null) return; foreach (var m in All) if (!m.Body.Piece && !m.Body.Gone && !m.Body.Held && m.Body.Thing.Deeds is { Count: > 0 } l) { ulong on = Doings.Of(m.Body).Acts; for (int i = 0; i < l.Count && i < 8; i++) if ((on >> i & 1) != 0 && Steady(l[i].Verb) && Doings.Again(m.Body, i, l[i].Verb switch { Verb.Blow => 0.25f, Verb.Shine or Verb.Sound => 1, Verb.Move => 0.5f, Verb.Pour => 3, _ => 2.5f })) Shows(new Done(l[i], m.Body, m.Body.Centre, m.Body.Turn.Ahead, null)); } }
    public void Did(int by, int deed, int to, V at, V way) { if (Things.Find(by) is { } b && b.Thing.Deeds is { } l && (uint)deed < (uint)l.Count) Shows(new Done(l[deed], b, at, way, to < 0 ? null : Things.Find(to))); }
    /// <summary>Whoever is on a thing is where the thing is shown, on every screen; what is in the hands is where the hands are.</summary>
    public void Seated() { Things.Carried(); foreach (var r in Doings.Riders) if (r.Hold.How != Grasp.Take && r.Who >= 0 && r.Who < Game.People.Count) { var p = Game.People[r.Who]; V at = r.At, v = r.Speed; p.X = at.X; p.Y = MathF.Max(at.Y, World.Island.HeightAt(at.X, at.Z)); p.Z = at.Z; p.Vx = v.X; p.Vz = v.Z; p.Crouch = 0; p.Air = false; } Hands(0); }
    /// <summary>Somebody is on or in a thing now (or has it in the hands): the number of the place among those of the thing (Nature.Places); id -1: nothing. The thing that was let go, or null.</summary>
    public Body Holds(Person p, int id, int place, bool hand)
    {
        var r = hand ? Doings.Holding(p.No) : Doings.Riding(p.No); var b = id < 0 ? null : Things.Find(id); if (b is { Gone: true }) b = null; if (r != null && r.On == b && r.Place == place) { Steer(r); return null; } var was = r?.On; if (r != null) { if (hand) { was.Held = false; Doings.Release(p.No); } else Doings.Let(p.No); }
        var l = b == null ? null : Doings.Of(b).Nature.Places; if (l == null || (uint)place >= (uint)l.Count || l[place].How == Grasp.Take != hand) return hand ? was : null; if (Doings.At(b, place) is { } old) Doings.Riders.Remove(old); r = Doings.Take(p.No, Heavy, b, l[place]); r.Place = place; if (hand) b.Held = true; Steer(r); return hand ? was : null;
    }
    void Steer(Rider r) => Doings.Helms(r);
    /// <summary>One thing sits, stands or lies on another now, or no longer does.</summary>
    public void Sits(int id, int on, V at, float turn, int place)
    {
        if (Things.Find(id) is not { Gone: false } b) return; Doings.Let(Doings.Name(b)); b.On = null; b.Held = false; b.Rests = false; if (on < 0 || Things.Find(on) is not { Gone: false } o || o == b) return; if (place >= 0) { if (Doings.At(o, place) is { } old) Doings.Riders.Remove(old); Doings.Board(b, o, place); } Seat(b, o, at, turn);
    }
    /// <summary>The one at the helm gives it to the next person on the same thing: they change places.</summary>
    public bool HandsOver(Person p) { if (Doings.Riding(p.No) is not { Steers: true } r) return false; int to = -1; for (int k = 1; k < 4 && to < 0; k++) if (Doings.Riding((p.No + k) & 3) is { } q && q.On == r.On) to = q.Who; return to >= 0 && Doings.HandOver(p.No, to); }
    /// <summary>The line of whoever sits there is gone: along if there is a place, else down from it. The helm is free.</summary>
    public void Lost(Person p) { if (Doings.Riding(p.No) is { } r && r.Place == Doings.Of(r.On).Nature.Helm) { var l = Doings.Of(r.On).Nature.Places; for (int i = 0; i < l.Count; i++) if (l[i].Post == Post.Along && l[i].How is Grasp.Sit or Grasp.Enter && Doings.At(r.On, i) == null && Doings.Move(p.No, i)) return; Leave(p); } }
}
