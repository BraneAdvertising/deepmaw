using System;
using System.Collections.Generic;

namespace Making;

/// <summary>What one sees where two parts meet; it follows from their stuffs.</summary>
public enum Seam : byte { /* only the dark of the corner */ Shade, /* a bead of melted metal round the edge */ Weld, /* heads of screws or rivets on the thin one */ Screws, Dowels, /* a groove with thread through it */ Stitches, Mortar, /* a black strip of rubber round glass */ Seal }

/// <summary>Where a part (Child) sits on the one that holds it (Parent): a rectangle or an ellipse in the plane between them.</summary>
/// <param name="Out">from the parent to the child</param> <param name="A">first direction in the plane; the second is Out x A</param> <param name="HalfA">half its extent along A, HalfB across</param> <param name="Deep">how thick the child is along Out</param> <param name="Size">of a bead, a head, a thread: metres</param>
public readonly record struct Meet(int Child, int Parent, Seam Seam, V At, V Out, V A, float HalfA, float HalfB, bool Round, float Deep, float Size);

/// <summary>Detail that follows from how a thing is built: finds the places where its parts meet. The picture draws welds, screws, stitches, dirt and rust from these few numbers (shaders/make/thing_all.gdshaderinc); no picture is painted for any thing.</summary>
public static class Built
{
    /// <summary>A part as a box of its own: for a straight pipe along the pipe, for the rest as the part stands.</summary>
    internal readonly record struct Frame(Pose Pose, V Half, bool Round);
    static Shape Inner(Shape s) { while (true) { if (s is Stretched q) s = q.Inner; else if (s is Tufted t) s = t.Inner; else return s; } }
    internal static Frame Of(Part p)
    {
        if (p.Shape is Pipe { Ring: false } k && k.Path.Length == 2) { V a = p.Pose.Place(k.Path[0]), b = p.Pose.Place(k.Path[1]); float r = MathF.Max(k.Thick[0], k.Thick[1]); if ((b - a).Length > 1e-5f) return new(Pose.Along(a, b), new(r, (b - a).Length / 2, r), true); }
        return new(p.Pose with { At = p.Pose.Place(p.Middle) }, p.Half, Inner(p.Shape) is Turned);
    }
    /// <summary>1 a box, 2 round about its own upright axis, 0 anything else.</summary>
    internal static int Form(Part p) => Inner(p.Shape) switch { Box => 1, Turned => 2, Pipe { Ring: false } k when k.Path.Length == 2 => 2, _ => 0 };
    static V Axis(Pose p, int k) => k == 0 ? p.Right : k == 1 ? p.Up : p.Ahead; static float Get(V v, int k) => k == 0 ? v.X : k == 1 ? v.Y : v.Z;
    static float Reach(in Frame f, V d) => MathF.Abs(V.Dot(f.Pose.Right, d)) * f.Half.X + MathF.Abs(V.Dot(f.Pose.Up, d)) * f.Half.Y + MathF.Abs(V.Dot(f.Pose.Ahead, d)) * f.Half.Z;

    static bool Metal(Stuff s) => s.Conducts && s.Density > 2000; static bool Wood(Stuff s) => s.Name is "wood" or "plank"; static bool Soft(Stuff s) => s.Name is "cloth" or "leather" or "wool"; static bool Laid(Stuff s) => s.Name is "stone" or "brick" or "concrete" or "marble" or "tile" or "plaster" or "clay";
    static bool Bare(Stuff s) => s.Food || s.Name is "leaf" or "fruit" or "soil" or "water" or "light" or "snow" or "straw" or "hair" or "eye" or "horn" or "chitin" or "jewel" or "rope" or "wax" or "cream" or "paper" or "ice";   // nobody put these together
    public static Seam Between(Part child, Part parent, float thin)
    {
        Stuff a = child.Stuff, b = parent.Stuff; if (MathF.Max(child.Half.X, MathF.Max(child.Half.Y, child.Half.Z)) < 0.012f /* a key, a hole in a dial: pressed in */ || child.Joint.Kind != Hold.Fast || Bare(a) || Bare(b)) return Seam.Shade; if (Soft(a) || Soft(b)) return Soft(a) && Soft(b) ? Seam.Stitches : Seam.Shade; if (a.Name == "glass" || b.Name == "glass") return MathF.Max(child.Half.X, MathF.Max(child.Half.Y, child.Half.Z)) < 0.1f ? Seam.Shade /* a dial, a touch pad: set in, no strip of rubber */ : Seam.Seal; if (Laid(a) && Laid(b)) return Seam.Mortar;
        if (Metal(a) && Metal(b)) return thin < 0.012f && child.Mark == 0 ? Seam.Screws : Seam.Weld; if (Wood(a) && Wood(b)) return thin < 0.05f ? Seam.Dowels : Seam.Shade; return thin < 0.05f && child.Mark == 0 ? Seam.Screws : Seam.Shade;
    }

    public static List<Meet> Meets(Thing t)
    {
        var o = new List<Meet>(); var parts = t.Parts; var frames = new Frame[parts.Count]; for (int i = 0; i < frames.Length; i++) frames[i] = Of(parts[i]);
        for (int i = 0; i < parts.Count; i++)
        {
            var p = parts[i]; if (p.Parent < 0 || p.Shape is Leaves) continue; var q = parts[p.Parent]; if (q.Shape is Leaves || p.Shape is Life.Pelt.Locks || q.Shape is Life.Pelt.Locks /* grown or worn, not put together: no seam runs where their boxes meet */) continue; Frame a = frames[i], b = frames[p.Parent];
            if (p.Shape is Pipe { Ring: false } k && k.Path.Length > 2)
            {   // a bent pipe sits with that end which is nearer
                V s = p.Pose.Place(k.Path[0]), e = p.Pose.Place(k.Path[^1]), own = b.Pose.Own(s), other = b.Pose.Own(e); float Off(V v) => MathF.Max(MathF.Abs(v.X) - b.Half.X, MathF.Max(MathF.Abs(v.Y) - b.Half.Y, MathF.Abs(v.Z) - b.Half.Z)); bool first = Off(own) <= Off(other); V at = first ? s : e, d = (first ? p.Pose.Place(k.Path[1]) - s : p.Pose.Place(k.Path[^2]) - e).Unit; float r = first ? k.Thick[0] : k.Thick[^1];
                float inside = -Off(first ? own : other); if (inside > 0) at += d * MathF.Min(inside, 0.5f * r + inside); V sideways = MathF.Abs(d.Y) > 0.9f ? V.Cross(d, V.Ahead).Unit : V.Cross(V.Up, d).Unit; o.Add(new(i, p.Parent, Between(p, q, 2 * r), at, d, sideways, r, r, true, 2 * r, Bead(r))); continue;
            }
            V way = a.Pose.At - b.Pose.At; float most = float.MinValue; V n = V.Up; int from = -1; for (int f = 0; f < 6; f++) { V d = f < 3 ? Axis(b.Pose, f) : Axis(a.Pose, f - 3); if (V.Dot(d, way) < 0) d = -d; float gap = V.Dot(d, way) - Reach(a, d) - Reach(b, d); if (f >= 3) gap -= 1e-4f; if (gap > most) { most = gap; n = d; from = f; } }
            // the child's two own directions that lie in the plane best, cut to where the parent reaches
            int up = 0; float along = 0; for (int f = 0; f < 3; f++) { float c = MathF.Abs(V.Dot(Axis(a.Pose, f), n)); if (c > along) { along = c; up = f; } } int x = (up + 1) % 3, y = (up + 2) % 3; V u = Axis(a.Pose, x); u = (u - n * V.Dot(u, n)).Unit; V w = V.Cross(n, u); float deep = 2 * Reach(a, n);
            float hx = MathF.Min(Reach(a, u), 1e3f), hy = Reach(a, w), cx = V.Dot(way, u), cy = V.Dot(way, w), bx = Reach(b, u), by = Reach(b, w); float x0 = MathF.Max(cx - hx, -bx), x1 = MathF.Min(cx + hx, bx), y0 = MathF.Max(cy - hy, -by), y1 = MathF.Min(cy + hy, by); if (x1 - x0 < 1e-3f) { float c = Math.Clamp(cx, -bx, bx); x0 = c - 0.5f * MathF.Min(hx, bx); x1 = c + 0.5f * MathF.Min(hx, bx); } if (y1 - y0 < 1e-3f) { float c = Math.Clamp(cy, -by, by); y0 = c - 0.5f * MathF.Min(hy, by); y1 = c + 0.5f * MathF.Min(hy, by); }
            V plane = n * (V.Dot(way, n) - Reach(a, n)); if (most < 0) plane = n * MathF.Min(Reach(b, n), V.Dot(way, n) + Reach(a, n)); V mid = b.Pose.At + plane + u * ((x0 + x1) / 2) + w * ((y0 + y1) / 2); bool round = a.Round && (Inner(p.Shape) is Pipe or Turned) && up == 1 && along > 0.9f; float ha = (x1 - x0) / 2, hb = (y1 - y0) / 2;
            var seam = Between(p, q, deep); if (seam == Seam.Weld && MathF.Min(ha, hb) > 0.12f) seam = Seam.Shade; /* large sheets are folded and laid on, not welded all round */ o.Add(new(i, p.Parent, seam, mid, n, u, ha, hb, round, deep, Bead(MathF.Min(ha, hb))));
        }
        return o;
    }
    /// <summary>Beads, heads and threads have sizes of their own: they hardly grow with the thing.</summary>
    static float Bead(float half) => Math.Clamp(0.22f * half, 0.0012f, 0.007f);
}
