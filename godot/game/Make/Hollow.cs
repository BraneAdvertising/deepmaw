using System;
using System.Collections.Generic;
using Godot;
using Making;

namespace Deepmaw;

/// <summary>Cuts the openings of a room (core/Things/Rooms.cs) into the shell of a thing: every face is split at the sides of the box, and what lies within is left out. The panes themselves become clear.</summary>
public static class Hollow
{
    sealed class Points
    {
        public readonly List<Vector3> At, Normal; public readonly List<Color> Colour; public readonly List<float> C0, C1; public readonly List<Vector2> Grain, Print; public readonly List<byte> Part;
        public Points(MakeView.Raw r) { At = new(r.At); Normal = new(r.Normal); Colour = new(r.Colour); C0 = new(r.C0); C1 = new(r.C1); Grain = new(r.Grain); Print = new(r.Print); Part = new(r.Part); }
        /// <summary>A point between two others.</summary>
        public int Between(int a, int b, float t)
        {
            At.Add(At[a].Lerp(At[b], t)); Normal.Add(Normal[a].Lerp(Normal[b], t).Normalized()); Colour.Add(Colour[a].Lerp(Colour[b], t)); Grain.Add(Grain[a].Lerp(Grain[b], t)); Print.Add(Print[a].Lerp(Print[b], t)); for (int i = 0; i < 4; i++) { C0.Add(i == 1 ? C0[4 * a + 1] : Mathf.Lerp(C0[4 * a + i], C0[4 * b + i], t)); C1.Add(Mathf.Lerp(C1[4 * a + i], C1[4 * b + i], t)); Part.Add(Part[4 * a + i]); } return At.Count - 1;
        }
    }
    public static MakeView.Raw Open(MakeView.Raw r, Making.Thing t, List<Room> rooms)
    {
        var p = new Points(r); var solid = new List<int>(); var glass = new List<int>(r.Glass); var kind = new byte[t.Parts.Count];   /* 0 stays, 1 is cut, 2 is a pane */
        for (int i = 0; i < kind.Length; i++) { var q = t.Parts[i]; if (Room.Pane(q)) { kind[i] = 2; continue; } if (q.Name.Contains("roof") || q.Name.Contains("post")) continue; int wide = (q.Half.X > 0.25f ? 1 : 0) + (q.Half.Y > 0.25f ? 1 : 0) + (q.Half.Z > 0.25f ? 1 : 0); if (wide >= 2) kind[i] = 1; }
        var tri = new List<int>(); var next = new List<int>(); for (int i = 0; i < r.Solid.Length; i += 3)
        {
            int part = (int)r.C0[4 * r.Solid[i] + 1]; byte k = part < kind.Length ? kind[part] : (byte)0; if (k != 1) { var to = k == 2 ? glass : solid; for (int j = 0; j < 3; j++) to.Add(r.Solid[i + j]); continue; }
            tri.Clear(); for (int j = 0; j < 3; j++) tri.Add(r.Solid[i + j]); foreach (var room in rooms) foreach (var h in room.Holes) { next.Clear(); for (int j = 0; j < tri.Count; j += 3) Cut(p, tri[j], tri[j + 1], tri[j + 2], h, next); (tri, next) = (next, tri); } solid.AddRange(tri);
        }
        return new MakeView.Raw { At = p.At.ToArray(), Normal = p.Normal.ToArray(), Colour = p.Colour.ToArray(), C0 = p.C0.ToArray(), C1 = p.C1.ToArray(), Grain = p.Grain.ToArray(), Print = p.Print.ToArray(), Part = p.Part.ToArray(), Of = r.Of, Row = r.Row, Solid = solid.ToArray(), Glass = glass.ToArray() };
    }
    static readonly List<int> poly = new(), inside = new(), outside = new();
    /// <summary>What of a face lies outside of the box goes to "to".</summary>
    static void Cut(Points p, int a, int b, int c, Room.Hole h, List<int> to)
    {
        float Off(int i, int side) { V o = h.At.Own(new V(p.At[i].X, p.At[i].Y, p.At[i].Z)); return side switch { 0 => o.X - h.Half.X, 1 => -o.X - h.Half.X, 2 => o.Y - h.Half.Y, 3 => -o.Y - h.Half.Y, 4 => o.Z - h.Half.Z, _ => -o.Z - h.Half.Z }; }
        for (int s = 0; s < 6; s++) if (Off(a, s) >= 0 && Off(b, s) >= 0 && Off(c, s) >= 0) { to.Add(a); to.Add(b); to.Add(c); return; }
        poly.Clear(); poly.Add(a); poly.Add(b); poly.Add(c); int from = to.Count; for (int s = 0; s < 6 && poly.Count > 2; s++)
        {
            inside.Clear(); outside.Clear(); for (int i = 0; i < poly.Count; i++) { int u = poly[i], v = poly[(i + 1) % poly.Count]; float du = Off(u, s), dv = Off(v, s); (du > 0 ? outside : inside).Add(u); if (du > 0 != dv > 0) { int m = p.Between(u, v, du / (du - dv)); inside.Add(m); outside.Add(m); } }
            for (int i = 1; i + 1 < outside.Count; i++) { to.Add(outside[0]); to.Add(outside[i]); to.Add(outside[i + 1]); } poly.Clear(); poly.AddRange(inside);
        }
        if (poly.Count < 3) { to.RemoveRange(from, to.Count - from); to.Add(a); to.Add(b); to.Add(c); }   /* it only passed by a corner */
    }
}
