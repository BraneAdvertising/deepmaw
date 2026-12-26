using System;
using System.Collections.Generic;

namespace Making.Life;

/// <summary>The living things among the cards (Make/Cards/animals.txt): read once, built by Outline, moved by Mover.</summary>
public static class Animals
{
    static readonly object gate = new(); static string[] names;
    /// <summary>Reads the cards and enters them among the recipes of things.</summary>
    public static void Fill() { lock (gate) { if (names != null) return; foreach (var (plan, _) in Outline.Plans) Cards.Builder(plan, (c, b) => Outline.Make(c, b)); Cards.LoadOwn("animals"); var l = new List<string>(); foreach (var c in Cards.All) if (Lives(c)) l.Add(c.Name); names = l.ToArray(); } }
    static bool Lives(Card c) { foreach (var (plan, _) in Outline.Plans) if (c.Builder == plan) return true; return false; }
    /// <summary>The same thing standing as it stands in life, for one who wants to look at it and not to move it: a bird has its wings folded. It has no bones any more.</summary>
    public static Thing Still(Thing t)
    {
        if (t.Alive is not { } b || b.Wheel > 0) return t; var mv = new Mover(b) { Deep = b.Middle }; if (b.Way == Way.Slither) mv.Coil(); else for (int i = 0; i < 90; i++) mv.Step(1 / 60f, 0, 0, static (x, z) => 0); var o = new Thing { Name = t.Name, Seed = t.Seed, Use = t.Use, Main = t.Main, Settle = true, Grown = true, Showy = t.Showy, Rust = t.Rust };
        for (int i = 0; i < t.Parts.Count; i++) { var p = t.Parts[i]; o.Parts.Add(new Part { Name = p.Name, Stuff = p.Stuff, Shape = new Held(p, i, b, mv.Now), Pose = Pose.Origin, Colour = p.Colour, Mark = p.Mark, Parent = p.Parent, Joint = p.Joint with { At = mv.Now[i].Place(b.Joint[i]) }, Glow = p.Glow, Clear = p.Clear, Detail = p.Detail, Jobs = p.Jobs }); } o.Pelt = t.Pelt?.Held(b, mv.Now); o.Finish(); return o;
    }
    /// <summary>A part as its bones hold it.</summary>
    sealed class Held : Shape
    {
        readonly Part p; readonly int me; readonly Beast b; readonly Pose[] now; readonly V half, middle;
        public Held(Part p, int me, Beast b, Pose[] now) { this.p = p; this.me = me; this.b = b; this.now = now; Wall = p.Shape.Wall; var m = new Mesh(); m.Begin(Pose.Origin, 0, 0, 0, 0); Draw(m, 1); V lo = new(1e9f, 1e9f, 1e9f), hi = -lo; foreach (var q in m.At) { lo = V.Least(lo, q); hi = V.Most(hi, q); } half = (hi - lo) * 0.5f; middle = (hi + lo) * 0.5f; }
        public override (V, V) Bounds => (half, middle);
        public override void Draw(Mesh m, int level)
        {
            var t = new Mesh(); t.Begin(p.Pose, m.Tint, 0, 0, me); p.Shape.Draw(t, level); var bind = b.Bind(t); var at = new V[t.At.Count]; var n = new V[at.Length]; Beast.Bend(t, bind, now, at, n); uint own = m.Tint; int o = m.At.Count; for (int i = 0; i < at.Length; i++) { m.Tint = t.Colour[i]; m.Point(at[i], n[i].Unit); m.Print[^1] = t.Print[i]; } m.Tint = own; for (int i = 0; i < t.Index.Count; i += 3) m.Three(o + t.Index[i], o + t.Index[i + 1], o + t.Index[i + 2]);
        }
    }
    public static bool Knows(string name) => Array.IndexOf(Names, name) >= 0;
    public static string[] Names { get { Fill(); return names; } }
    /// <summary>size: how many times as large as in nature; the gait slows down by itself.</summary>
    public static Beast Make(string name, uint seed, float age = 0.2f, float size = 1, Wish wish = null) { Fill(); var b = new Bench(name, seed, age, 0.5f) { Wish = wish }; var o = Outline.Make(Cards.Find(name), b, size); if (wish != null) { wish.Grant(b, true); o.Stretch((wish.Stretch ?? new V(1, 1, 1)) * wish.Size); } b.Thing.Finish(); return o; }
}
