using System;
using System.Collections.Generic;

namespace Making;

/// <summary>Who sits there: the one at the helm asks where it goes; the others go along and have their hands free.</summary>
public enum Post : byte { Along, Helm }

/// <summary>PLACES FOR MANY (docs/USES.md): where on a thing how many can sit, stand or hang, from its own parts and the room there is, and from what it can bear; never from its name. The helm comes first in the list. A number in this list is the number of a place, the same on every computer that made the thing from the same words and seed.</summary>
public sealed partial class Nature
{
    public readonly List<Place> Places = new(); public const int Most = 24; const float Wide = 0.55f, Deep = 0.85f;
    /// <summary>It has wheels and nothing else: it can go backwards.</summary>
    public bool Backs; public int Helm => Places.Count > 0 && Places[0].Post == Post.Helm ? 0 : -1;

    void Seats(Thing t)
    {
        if (Worn) { /* on the back: the feet are a metre and a bit below the straps, the body before or behind it */ if ((Can & Can.Fly) != 0) Places.Add(new(Grasp.Wear, Feet, 0, Post.Helm)); foreach (var h in Holds) if (h.How == Grasp.Take) Places.Add(h); return; }
        int wanted = t.Seats; bool lives = t.Alive != null; var l = new List<Place>(); var used = new HashSet<int>(); bool ride = (t.Use & Use.Ride) != 0;
        /* a tub, a box, a boat: whole people go in side by side */ if (!lives) foreach (var h in Holds) if (h.How == Grasp.Enter && h.Part < t.Parts.Count && !ride && used.Add(h.Part)) Grid(l, t.Parts[h.Part], Grasp.Enter, h.At.Y, 0.86f, t);
        /* chairs, benches, saddles: as many as fit on each */ foreach (var h in Holds) if (h.How == Grasp.Sit && t.Parts[h.Part].Name != "step" && used.Add(h.Part)) { var p = t.Parts[h.Part]; if (l.Exists(q => q.How == Grasp.Sit && MathF.Abs(q.At.X - h.At.X) < 0.35f && MathF.Abs(q.At.Z - h.At.Z) < 0.42f && q.At.Y < h.At.Y)) continue; /* the back of it */ Grid(l, p, Grasp.Sit, h.At.Y, 1, t); }
        /* a bench of slats has no one part to sit on */ if (l.Count == 0 && (t.Use & Use.Sit) != 0) { float y = MathF.Min(0.45f, 0.5f * t.Size.Y); V m = (t.Low + t.High) * 0.5f; Fill(l, m, new V(0.45f * t.Size.X, 0, MathF.Min(0.4f, 0.4f * t.Size.Z)), Grasp.Sit, t.Low.Y + y, 0); }
        /* a room behind panes: its own seats (Rooms.cs) */ var rooms = lives ? new() : Room.Of(t); foreach (var r in rooms) foreach (V h in r.Heads) l.Add(new(Grasp.Enter, Room.Cushion(h), 0)); if (ride && !lives && Room.Cab(t) is { } cab) { V c = cab.Pose.Place(cab.Middle); float y = t.Low.Y; foreach (var p in t.Parts) if (p.Name == "cab side") y = MathF.Max(y, p.Pose.Place(p.Middle).Y - p.Half.Y); foreach (int k in new[] { 1, -1 }) l.Insert(0, new(Grasp.Enter, new V(0.4f * k, y, c.Z), 0, Flat: true)); }
        /* no panes: rows of seats in the middle */ if (ride && !lives && rooms.Count == 0 && (l.Count == 0 || (Can & Can.Roll) != 0 && t.Size.X > 1.3f)) { Part cabin = null; float area = 0; foreach (var p in t.Parts) if (p.Name.Contains("window") || p.Name.Contains("cabin") || p.Name.Contains("canopy")) { float a = p.Half.X * p.Half.Z; if (a > area) { area = a; cabin = p; } } V m = (t.Low + t.High) * 0.5f, half = new(0.4f * t.Size.X, 0.4f * t.Size.Y, 0.3f * t.Size.Z); /* in the hull, not over the wings */ if ((Can & Can.Fly) != 0 && Flat(t.Parts[0]) is var hull && hull.X > 0.2f) half = half with { X = MathF.Min(half.X, 0.8f * hull.X) }; if (cabin != null) { var (hx, hz) = Flat(cabin); if (hx * hz > 0.3f) { m = cabin.Pose.Place(cabin.Middle); half = new(0.8f * hx, half.Y, 0.82f * hz); } } /* seats of its own already: only a cab before the bed of a lorry is still wanting */ if (l.Count == 0 || cabin != null && Flat(cabin) is var f && f.X * f.Z > 0.3f && !l.Exists(q => MathF.Abs(q.At.Z - m.Z) < half.Z)) Fill(l, m, half, Grasp.Enter, t.Low.Y + MathF.Min(0.32f * t.Size.Y, 0.9f), 0); }
        /* nobody is inside of what is no higher than a knee */ if (t.Size.Y < 0.6f) for (int i = 0; i < l.Count; i++) if (l[i].How == Grasp.Enter) l[i] = l[i] with { How = Grasp.Stand, At = l[i].At with { Y = t.High.Y } };
        /* a back that bears somebody */ if (lives) { var saddle = l.ToArray(); if (saddle.Length > 0) l.Clear(); Back(l, t); if (saddle.Length > 0) { int most = Math.Max(saddle.Length, l.Count); l.RemoveAll(q => Array.Exists(saddle, s => (s.At - q.At).Length < 0.5f)); while (l.Count > most - saddle.Length) l.RemoveAt(l.Count - 1); l.InsertRange(0, saddle); } }
        /* a deck, a raft, a carpet, a table that goes: the largest level side */ if (l.Count == 0 && !lives && ((Can & (Can.Fly | Can.Roll | Can.Walk | Can.Swim | Can.Hop)) != 0 || (Rein & (Rein.Seat | Rein.Steer | Rein.Tame)) != 0 || wanted > 0)) { Part deck = null; float best = 0.12f; foreach (var p in t.Parts) { if ((p.Jobs & Job.Flies) != 0 || p.Name.Contains("feather") || p.Name.Contains("wing")) continue; var (hx, hz) = Flat(p); if (MathF.Min(hx, hz) < 0.17f) continue; float a = hx * hz; if (a > best) { best = a; deck = p; } } if (deck != null) Grid(l, deck, Grasp.Sit, Over(t, deck.Pose.Place(deck.Middle), 0.2f), 0.95f, t); for (int i = 0; i < l.Count; i++) l[i] = l[i] with { Flat = true }; }
        /* on the roof of something large enough to go inside of */ if (ride && !lives && t.Size.X > 1.3f && t.Size.Y is > 1 and < 5) foreach (var h in Holds) if (h.How == Grasp.Stand && h.At.Y > t.High.Y - 0.12f * t.Size.Y) { var (hx, hz) = Flat(t.Parts[h.Part]); if (hx < 0.5f || hz < 0.5f) continue; V c = t.Parts[h.Part].Pose.Place(t.Parts[h.Part].Middle); Fill(l, c, new V(0.8f * hx, 0, 0.8f * hz), Grasp.Stand, h.At.Y, h.Part, 1.1f, 1.5f, 6); break; }
        /* rungs and handles: one body needs a metre of it */ var hang = Holds.FindAll(static h => h.How == Grasp.Hang); hang.Sort(static (a, b) => a.At.Y != b.At.Y ? b.At.Y.CompareTo(a.At.Y) : a.Part - b.Part); foreach (var h in hang) if (!lives && ((Can & Can.Roll) == 0 || t.Size.X > 1.3f) && !l.Exists(q => q.How == Grasp.Hang && MathF.Abs(q.At.X - h.At.X) < 0.6f && MathF.Abs(q.At.Y - h.At.Y) < 0.95f) && l.Count < Most) l.Add(h);
        if (wanted > 0) { l.RemoveAll(static h => h.How is Grasp.Hang or Grasp.Stand); if (l.Count > wanted) l.RemoveRange(wanted, l.Count - wanted); else if (l.Count > 0) { V a = l[0].At; float len = MathF.Max(0.35f, MathF.Min(0.6f, 0.9f * t.Size.Z / wanted)); for (int i = l.Count; i < wanted && i < Most; i++) l.Add(l[0] with { At = a - new V(0, 0, len * i) }); } }
        /* what is no larger than a car carries at most eight (docs: the owner wants no endless rows) */ int cap = t.Size.Length > 7.5f && ride ? Most : 8; if (l.Count > cap) l.RemoveRange(cap, l.Count - cap); for (int i = 0; i < l.Count; i++) if (l[i].How == Grasp.Sit && l[i].Part < t.Parts.Count && l[i].At.Y - t.Low.Y < 0.28f || l[i].How == Grasp.Enter && !ride) l[i] = l[i] with { Flat = true };
        /* the helm: at the wheel, the reins, the handlebar; else in front, on the left */ if (!t.Driverless && l.Count > 0 && (lives || ride || Steered || (Rein & (Rein.Seat | Rein.Steer | Rein.Tame)) != 0 || (Can & (Can.Fly | Can.Roll)) != 0)) { V? at = null; foreach (var p in t.Parts) if (p.Name.Contains("to steer") || p.Name.Contains("steering") || p.Name.Contains("handlebar") || p.Name is "reins" or "column" or "tiller" or "bar" or "grip" && t.Size.X < 1.2f) { at = p.Pose.Place(p.Middle); break; } int k = -1; float w = 1e9f; for (int i = 0; i < l.Count; i++) { var h = l[i]; float v = h.How switch { Grasp.Sit => 0, Grasp.Enter => 0, Grasp.Stand => 30, _ => 60 } + (at is { } s ? (h.At - s).Length : (t.High.Z - h.At.Z) + 0.3f * (t.High.X - h.At.X)); if (v < w) { w = v; k = i; } } if (k >= 0) { var h = l[k] with { Post = Post.Helm }; l.RemoveAt(k); l.Insert(0, h); } }
        foreach (var h in Holds) if (h.How == Grasp.Take) l.Add(h); Places.AddRange(l);
    }
    /// <summary>Half its breadth and half its length as it lies in the plan.</summary>
    static (float X, float Z) Flat(Part p) => (MathF.Abs(p.Pose.Right.X) * p.Half.X + MathF.Abs(p.Pose.Up.X) * p.Half.Y + MathF.Abs(p.Pose.Ahead.X) * p.Half.Z, MathF.Abs(p.Pose.Right.Z) * p.Half.X + MathF.Abs(p.Pose.Up.Z) * p.Half.Y + MathF.Abs(p.Pose.Ahead.Z) * p.Half.Z);
    static void Grid(List<Place> l, Part p, Grasp how, float y, float share, Thing t) { var (hx, hz) = Flat(p); Fill(l, p.Pose.Place(p.Middle), new V(share * hx, 0, share * hz), how, y, p == null ? 0 : t.Parts.IndexOf(p)); }
    static void Fill(List<Place> l, V mid, V half, Grasp how, float y, int part, float wide = Wide, float deep = Deep, int most = Most)
    {
        /* clamped before they are multiplied: with a side of kilometres the product ran over and the list filled the memory */ int cx = Math.Clamp((int)(2 * half.X / wide + 0.12f), 1, most), cz = Math.Clamp((int)(2 * half.Z / deep + 0.12f), 1, most); /* along the longer side of a bench one sits next to the other */ if (half.Z < 0.42f) cz = 1; else if (half.X < 0.42f && how == Grasp.Sit) { cx = 1; cz = Math.Clamp((int)(2 * half.Z / 0.65f), 1, most); } while (cx * cz > most) { if (cz > cx) cz--; else cx--; }
        for (int k = 0; k < cz; k++) for (int i = 0; i < cx; i++) l.Add(new(how, new V(mid.X + (i + 0.5f - 0.5f * cx) * 2 * half.X / cx, y, mid.Z - (k + 0.5f - 0.5f * cz) * 2 * half.Z / cz), part));
    }
    /// <summary>Upper side of what carries the body there, looked for within so many metres.</summary>
    static float Over(Thing t, V at, float near, Predicate<int> only = null) { float y = t.Low.Y; for (int i = 0; i < t.Parts.Count; i++) { var p = t.Parts[i]; if (only != null && !only(i) || (p.Jobs & Job.Flies) != 0) continue; V c = p.Pose.Place(p.Middle); var (hx, hz) = Flat(p); if (MathF.Abs(c.X - at.X) > hx + near || MathF.Abs(c.Z - at.Z) > hz + near) continue; y = MathF.Max(y, Jobs.Span(p).Item2); } return y; }
    void Back(List<Place> l, Thing t)
    {
        var b = t.Alive; if (b.Way == Life.Way.Swim && t.Weight < 150) return; float bears = 0.3f * t.Weight * (1 + 0.5f * t.Strength); int n = (int)(bears / 70); if (n < 1 && t.Weight > 90 && b.Pairs >= 2) n = 1; if (t.Seats > 0) n = t.Seats; if (n < 1) return; bool two = b.Pairs < 2 && b.Way != Life.Way.Fly && b.Way != Life.Way.Swim && t.Size.Y > 1.3f * t.Size.Z;
        bool Body(int i) => (b.Roles[i] & Life.Role.Carries) != 0; float lo = 1e9f, hi = -1e9f, x = 0, w = 0; for (int i = 0; i < t.Parts.Count && i < b.Roles.Count; i++) if (Body(i)) { V c = t.Parts[i].Pose.Place(t.Parts[i].Middle); var (_, hz) = Flat(t.Parts[i]); lo = MathF.Min(lo, c.Z - 0.7f * hz); hi = MathF.Max(hi, c.Z + 0.6f * hz); x += c.X * t.Parts[i].Weight; w += t.Parts[i].Weight; } if (w <= 0) return; x /= w;
        if (two) { /* on the shoulders */ l.Add(new(Grasp.Sit, new V(x, 0.8f * t.High.Y, 0.5f * (lo + hi) - 0.1f), 0)); if (n > 1 && t.Size.X > 2) { l.Add(new(Grasp.Sit, new V(x - 0.25f * t.Size.X, 0.8f * t.High.Y, 0.5f * (lo + hi)), 0)); l.Add(new(Grasp.Sit, new V(x + 0.25f * t.Size.X, 0.8f * t.High.Y, 0.5f * (lo + hi)), 0)); } return; }
        n = Math.Min(n, Math.Max(1, (int)((hi - lo) / 0.62f))); n = Math.Min(n, Most); for (int i = 0; i < n; i++) { float z = n == 1 ? 0.5f * (lo + hi) + 0.1f * (hi - lo) : hi - (i + 0.5f) * (hi - lo) / n; V at = new(x, 0, z); l.Add(new(Grasp.Sit, at with { Y = Over(t, at, 0.02f, i => i < b.Roles.Count && Body(i)) - 0.03f * t.Size.Y }, 0)); }
    }
}

public sealed partial class Doings
{
    /// <summary>The number of a made thing among those who ride: people have 0 and more, things less than 0.</summary>
    public static int Name(Body b) => -1 - b.Id; public static bool Person(int who) => who >= 0;
    /// <summary>Who is at this place, or null.</summary>
    public Rider At(Body on, int place) { foreach (var r in Riders) if (r.On == on && r.Place == place) return r; return null; }
    public Rider Helm(Body on) => Of(on).Nature.Helm is >= 0 and var h ? At(on, h) : null;
    public int Aboard(Body on) { int n = 0; foreach (var r in Riders) if (r.On == on && r.Hold.How != Grasp.Take) n++; return n; }
    /// <summary>The place somebody gets who comes from there: the helm if it is free and the thing obeys, else the nearest free one; -1: it is full.</summary>
    public int Free(Body on, V from, Predicate<Grasp> may = null)
    {
        var n = Of(on).Nature; if (n.Helm >= 0 && n.Steered && At(on, n.Helm) == null && (may == null || may(n.Places[0].How))) return n.Helm; int best = -1; float d = 1e9f; for (int i = 0; i < n.Places.Count; i++) { var p = n.Places[i]; if (p.How == Grasp.Take || may != null && !may(p.How) || At(on, i) != null) continue; float l = (on.Stand.Place(p.At * on.Size) - from).Length + (p.How is Grasp.Hang ? 2 : p.How == Grasp.Stand ? 1 : 0); if (l < d) { d = l; best = i; } } return best;
    }
    /// <summary>Takes a place. Null: somebody is there. Whoever was on another thing leaves it.</summary>
    public Rider Board(int who, float weight, Body on, int place) { var l = Of(on).Nature.Places; if (place < 0 || place >= l.Count || At(on, place) is { } o && o.Who != who) return null; Drop(who, false); var r = new Rider { Who = who, Weight = weight, On = on, Hold = l[place], Place = place }; Helms(r); Riders.Add(r); on.Wake(); return r; }
    /// <summary>A made thing takes a place: from then on it goes where the other goes.</summary>
    public Rider Board(Body who, Body on, int place) { if (Board(Name(who), who.Weight, on, place) is not { } r) return null; who.On = on; who.Seat = Pose.To(r.Hold.How == Grasp.Hang ? r.Hold.At - new V(0, 0.95f * 2 * who.Half.Y, 0) : r.Hold.At - (r.Hold.How == Grasp.Sit && who.Half.Y > 0.6f && who.Thing.Alive?.Pairs is < 2 ? new V(0, 0.45f * who.Half.Y, 0) : V.Zero), 0); who.Held = true; who.Rests = false; return r; }
    /// <summary>To another place of the same thing, if it is free: a passenger takes the helm that was left.</summary>
    public bool Move(int who, int place) { if (Riding(who) is not { } r || place < 0 || place >= Of(r.On).Nature.Places.Count || Of(r.On).Nature.Places[place].How == Grasp.Take || At(r.On, place) != null) return false; Put(r, place); return true; }
    /// <summary>The one at the helm gives it to somebody on the same thing: they change places.</summary>
    public bool HandOver(int from, int to) { if (Riding(from) is not { } a || Riding(to) is not { } b || a.On != b.On || a.Place != Of(a.On).Nature.Helm) return false; int p = b.Place; Put(b, a.Place); Put(a, p); return true; }
    void Put(Rider r, int place) { r.Place = place; r.Hold = Of(r.On).Nature.Places[place]; r.Ahead = r.Turn = r.Up = 0; Helms(r); if (r.Who < 0 && bodies.Find(-1 - r.Who) is { } b) b.Seat = b.Seat with { At = r.Hold.At }; }
    /// <summary>On what it rides, or null; what it has in its hands, or null. One can do both.</summary>
    public Rider Riding(int who) { foreach (var r in Riders) if (r.Who == who && r.Hold.How != Grasp.Take) return r; return null; }
    public Rider Holding(int who) { foreach (var r in Riders) if (r.Who == who && r.Hold.How == Grasp.Take) return r; return null; }
    V Drop(int who, bool hand) { for (int i = 0; i < Riders.Count; i++) if (Riders[i].Who == who && Riders[i].Hold.How == Grasp.Take == hand) { var r = Riders[i]; V v = r.Speed; Riders.RemoveAt(i); if (who < 0 && bodies.Find(-1 - who) is { } b) { b.On = null; b.Held = false; b.Speed = v; b.Wake(); } return v; } return V.Zero; }
    /// <summary>One that was made sits at the helm: it drives about, away from what hunts it.</summary>
    void Drives(Rider r, float dt) { var b = r.On; r.Ahead = 0.55f; r.Up = 0.4f; r.Turn = 0.35f * MathF.Sin(0.45f * b.Age + b.Id); if (scene.Near(b, Whom.Foe, out V f, out float s) && (f - b.At).Length < 14 + s) { V d = b.At - f; float off = MathF.Atan2(d.X, d.Z) - MathF.Atan2(b.Turn.Ahead.X, b.Turn.Ahead.Z); off -= MathF.Tau * MathF.Round(off / MathF.Tau); r.Turn = Math.Clamp(1.5f * off, -1.6f, 1.6f); r.Ahead = 1; } }
    /// <summary>How much of its pace is left under this load: a horse with four on it goes at a walk.</summary>
    static float Burden(Body b, float load) => load <= 0 ? 1 : b.Thing.Alive != null ? Math.Clamp(1.18f - load / (0.5f * b.Weight), 0.12f, 1) : 1 / (1 + 0.45f * load / b.Weight);
}
