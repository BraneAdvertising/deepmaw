using System;
using System.Collections.Generic;
using Deepmaw.Core;

namespace Making;

/// <summary>THE INSIDE OF WHAT ONE GETS INTO (docs/USES.md): one rule for a car, a bus, a lorry, a coach, a plane and whatever else has panes. Where the panes are, there is a room; its seats stand where core/Street/Cabin.cs says, with a floor, a board and a wheel, and where a pane was one can look in. Found from the parts, never from the name of the thing.</summary>
public sealed class Room
{
    /// <summary>One opening: whatever of the shell lies in this box is cut away. In the pose At, half sizes Half.</summary>
    public readonly record struct Hole(Pose At, V Half);
    /// <summary>The room in the plan (half width, from back to front), the edge under the panes, the edge above them, the floor, the height of a head.</summary>
    public float Wide, Middle, Back, Front, Belt, Top, Floor, Head; /// <summary>First the one at the wheel; the middle of each head.</summary>
    public readonly List<V> Heads = new(); public readonly List<Hole> Holes = new(); public bool Helm;
    public static bool Pane(Part p) => (p.Name.Contains("window") || p.Name.Contains("windscreen") || p.Name.Contains("canopy")) && p.Stuff.Name is "glass" or "crystal" or "ice";
    /// <summary>How far it reaches along each axis of the thing.</summary>
    static V Reach(Part p) => new(MathF.Abs(p.Pose.Right.X) * p.Half.X + MathF.Abs(p.Pose.Up.X) * p.Half.Y + MathF.Abs(p.Pose.Ahead.X) * p.Half.Z, MathF.Abs(p.Pose.Right.Y) * p.Half.X + MathF.Abs(p.Pose.Up.Y) * p.Half.Y + MathF.Abs(p.Pose.Ahead.Y) * p.Half.Z, MathF.Abs(p.Pose.Right.Z) * p.Half.X + MathF.Abs(p.Pose.Up.Z) * p.Half.Y + MathF.Abs(p.Pose.Ahead.Z) * p.Half.Z);

    /// <summary>All rooms of a thing that one rides in, the foremost first. Empty: no panes, or too small for anybody.</summary>
    public static List<Room> Of(Thing t)
    {
        var o = new List<Room>(); if (t.Alive != null || (t.Use & Use.Ride) == 0 || t.Size.X < 0.9f) return o; var panes = t.Parts.FindAll(Pane); if (panes.Count == 0) return o; panes.Sort(static (a, b) => (b.Pose.Place(b.Middle).Z + Reach(b).Z).CompareTo(a.Pose.Place(a.Middle).Z + Reach(a).Z)); Room r = null;
        foreach (var p in panes)
        {
            V c = p.Pose.Place(p.Middle), h = Reach(p); float z1 = c.Z + h.Z, z0 = c.Z - h.Z; if (r == null || r.Back - z1 > 1.2f) o.Add(r = new Room { Front = z1, Back = z0, Belt = c.Y - h.Y, Top = c.Y + h.Y, Wide = 0 }); r.Back = MathF.Min(r.Back, z0); r.Belt = MathF.Min(r.Belt, c.Y - h.Y); r.Top = MathF.Max(r.Top, c.Y + h.Y); r.Wide = MathF.Max(r.Wide, MathF.Abs(c.X) + h.X);
            if (h.X > 0.4f && h.Z > 0.4f) r.Holes.Add(new(Pose.To(new V(c.X, c.Y - h.Y, c.Z)), new V(h.X - 0.09f, 0.14f, h.Z - 0.09f))); /* a house of glass: the lid of the body under it goes */
            else { V q = p.Half; if (q.X <= q.Y && q.X <= q.Z) q = new(q.X + 0.16f, 0.94f * q.Y, 0.94f * q.Z); else if (q.Z <= q.Y) q = new(0.94f * q.X, 0.94f * q.Y, q.Z + 0.16f); else q = new(0.94f * q.X, q.Y + 0.16f, 0.94f * q.Z); r.Holes.Add(new(p.Pose with { At = c }, q)); }
        }
        o.RemoveAll(static q => q.Front - q.Back < 0.5f || q.Wide < 0.42f || q.Top - q.Belt < 0.15f); for (int i = 0; i < o.Count; i++) o[i].Fit(t, i == 0); o.RemoveAll(static q => q.Heads.Count == 0);
        /* an engine with a cab of its own, open at the sides: there one stands to drive, and the coach has no wheel */ if (Cab(t) != null) foreach (var q in o) q.Helm = false; return o;
    }
    /// <summary>The open cab of an engine: under its roof one stands. Null: none.</summary>
    public static Part Cab(Thing t) => t.Parts.Exists(static p => p.Name == "cab side") ? t.Parts.Find(static p => p.Name == "cab roof") : null;
    void Fit(Thing t, bool first)
    {
        Helm = first; Middle = 0; Head = Belt + Math.Clamp(0.55f * (Top - Belt), 0.26f, 0.7f); Floor = MathF.Max(Head + Cabin.Floor, t.Low.Y + 0.1f); float lid = Front; foreach (var p in t.Parts) if (p.Name == "roof" && Reach(p) is { X: > 0.4f, Z: > 0.4f } h) lid = p.Pose.Place(p.Middle).Z + h.Z;
        float z = MathF.Min(lid - 0.25f, Front - 0.75f); if (z < Back + 0.3f) z = 0.5f * (Front + Back); float room = Wide - 0.07f; bool four = room > 1.05f && Front - Back > 3; var x = four ? new[] { room - 0.27f, room - 0.77f } : room > 0.55f ? new[] { MathF.Min(Cabin.Side, 2 * Wide * Cabin.SideOfWidth) } : room > 0.44f ? new[] { 0.26f } : new[] { 0f }; float step = four ? Cabin.BusRow : Cabin.Row;
        for (int row = 0; row == 0 || z - 0.42f > Back && Heads.Count < Nature.Most; row++, z -= step) { if (first && row == 0 && four) { Heads.Add(new V(x[0], Head, z)); continue; } foreach (float q in x) if (q == 0) Heads.Add(new V(0, Head, z)); else { Heads.Add(new V(q, Head, z)); Heads.Add(new V(-q, Head, z)); } }
        if (Heads.Count > Nature.Most) Heads.RemoveRange(Nature.Most, Heads.Count - Nature.Most);
    }
    /// <summary>Where one sits under this head: the top of the cushion.</summary>
    public static V Cushion(V head) => new(head.X, head.Y + Cabin.Cushion, head.Z - 0.1f);

    /// <summary>What is to be seen in there: floor, walls up to the panes, seats, board and wheel. A thing of its own, in the place of the other.</summary>
    public static Thing Fitted(Thing t, List<Room> rooms)
    {
        const uint cloth = 0x3a3d42, black = 0x17181a, floor = 0x26282b; var b = new Bench("cabin", t.Seed, 0.1f, 0.5f); foreach (var r in rooms)
        {
            float w = r.Wide - 0.1f, mid = (r.Front + r.Back) / 2, len = r.Front - r.Back - 0.12f, tall = r.Belt - r.Floor; b.Box("floor", "rubber", new V(2 * w, 0.03f, len), new V(0, r.Floor, mid), 0.004f, floor); if (tall > 0.1f) { foreach (int s in new[] { -1, 1 }) { b.Box("wall", "rubber", new V(0.02f, tall, len), new V(s * w, r.Floor + tall / 2, mid), 0.003f, floor); b.Box("wall", "rubber", new V(2 * w, tall, 0.02f), new V(0, r.Floor + tall / 2, mid + s * len / 2), 0.003f, floor); } }
            float half = MathF.Min(Cabin.HalfWide, r.Heads.Count > 1 && r.Wide < 0.7f ? 0.2f : Cabin.HalfWide), tip = -Cabin.Lean * MathF.PI / 180;
            foreach (var h in r.Heads)
            {
                b.Box("cushion", "cloth", new V(2 * half, Cabin.Thick, Cabin.Long), h + new V(0, Cabin.Cushion - Cabin.Thick / 2, Cabin.Behind + Cabin.Long / 2), 0.045f, cloth); float up = Cabin.BackTop - Cabin.Cushion; b.Box("back", "cloth", new V(2 * half, up, Cabin.BackThick), h + new V(0, Cabin.Cushion + up / 2, Cabin.Behind - 0.02f - 0.5f * up * MathF.Tan(-tip)), 0.04f, cloth, tip: tip); b.Box("head rest", "cloth", new V(2 * Cabin.RestHalfWide, 2 * Cabin.RestHalfHigh, 0.07f), h + new V(0, Cabin.RestY, Cabin.RestZ - 0.04f), 0.03f, cloth, tip: tip); float foot = Cabin.Cushion - Cabin.Thick - (r.Floor - r.Head); if (foot > 0.03f) b.Box("frame", "steel", new V(1.5f * half, foot, 0.36f), h + new V(0, Cabin.Cushion - Cabin.Thick - foot / 2, 0.03f), 0.01f, black);
            }
            if (!r.Helm) continue; V d = r.Heads[0]; float deep = MathF.Max(0.12f, r.Front - 0.08f - (d.Z + Cabin.BoardZ)), top = MathF.Min(Cabin.BoardTop, r.Belt + 0.05f - r.Head); b.Box("dashboard", "rubber", new V(2 * w, 0.3f, deep), new V(0, r.Head + top - 0.15f, d.Z + Cabin.BoardZ + deep / 2), 0.04f, black); b.Box("dials", "light", new V(0.26f, 0.07f, 0.01f), d + new V(0, top - 0.07f, Cabin.BoardZ - 0.004f), 0.003f, 0x9fc4b8).Glow = 0.25f;
            var ring = new V[20]; float a = Cabin.WheelLean * MathF.PI / 180; V hub = d + new V(0, Cabin.WheelY, Cabin.WheelZ), rise = new(0, MathF.Cos(a), MathF.Sin(a)); for (int i = 0; i < ring.Length; i++) { float q = i * MathF.Tau / ring.Length; ring[i] = hub + new V(MathF.Cos(q) * Cabin.WheelR, 0, 0) + rise * (MathF.Sin(q) * Cabin.WheelR); } b.Pipe("steering wheel", "plastic", ring, 0.014f, black, 8, ring: true); b.Bar("spoke", "plastic", hub - new V(Cabin.WheelR, 0, 0), hub + new V(Cabin.WheelR, 0, 0), 0.016f, black, 6); b.Bar("spoke", "plastic", hub, hub - rise * Cabin.WheelR, 0.016f, black, 6); b.Bar("column", "plastic", hub, d + new V(0, Cabin.WheelY - 0.12f, Cabin.BoardZ + 0.1f), 0.03f, black, 8);
        }
        b.Thing.Finish(); return b.Thing;
    }
}
