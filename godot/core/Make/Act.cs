using System;
using System.Collections.Generic;

namespace Making;

/// <summary>What a thing does because of what it is made of: how hard it lands, what then comes off, how it swims, how fire eats it. Everything follows from parts and stuffs, nothing from the name; whoever moves the bodies (an engine, a game) asks here.</summary>
public static class Act
{
    public const float G = 9.81f;
    /// <summary>Newtons when so many kilograms are stopped from so many metres a second. A soft thing gives way for longer: 3 ms for steel, 60 ms for a cushion; and so does a large one, whose far end learns of it later.</summary>
    public static float Blow(float mass, float speed, float hard, float hardOther = 0.9f) { float soft = 1 - MathF.Min(Math.Clamp(hard, 0, 1), Math.Clamp(hardOther, 0, 1)); return mass * speed / ((0.003f + 0.057f * soft * soft) * MathF.Max(1, MathF.Cbrt(mass))); }
    /// <summary>Does this part go to shards under so many newtons? Glass, china, clay, ice and plaster do, sooner the thinner they are; everything else dents, bends or splits at its joints.</summary>
    public static bool Shatters(Part p, float force) { float k = p.Stuff.Name switch { "glass" => 18, "china" => 28, "clay" => 30, "ice" => 12, "plaster" => 8, _ => 0 }; if (k == 0) return false; float mm = 1000 * (p.Shape.Wall > 0 ? p.Shape.Wall : 2 * MathF.Min(p.Half.X, MathF.Min(p.Half.Y, p.Half.Z))); return force > k * mm * mm; }
    /// <summary>The lift of a part whose middle is so far under the surface (metres, above it negative) and which is so high: newtons upward.</summary>
    public static float Lift(Part p, float under, float high) => 1000 * G * p.Bulk * Math.Clamp(under / MathF.Max(1e-3f, high) + 0.5f, 0, 1);
    /// <summary>What is left of a speed after so many seconds in water, along one side of a body: area of that side in square metres. The water that has to go away takes part of the blow: a boat stops within a hand's breadth, a stone goes on.</summary>
    public static float Drag(float speed, float area, float mass, float dt) => 1 / (1 + 600 * area * MathF.Abs(speed) * dt / MathF.Max(1e-4f, mass));
    /// <summary>Which parts still hold together after a blow, only among those that are left: lists of part numbers, the heaviest first. A joint bears two things: the blow itself, which fades fast with the distance, and the pull of what hangs on it, for the whole thing is stopped at once (an eye of glass stays on its bear, a chimney does not stay on its house).</summary>
    public static List<List<int>> Fall(Thing t, ICollection<int> left, V at, float force)
    {
        int n = t.Parts.Count; var mine = new bool[n]; float all = 1e-6f; foreach (int i in left) { mine[i] = true; all += t.Parts[i].Weight; } var hangs = new float[n]; for (int i = n - 1; i >= 0; i--) { if (!mine[i]) continue; hangs[i] += t.Parts[i].Weight; int p = t.Parts[i].Parent; if (p >= 0 && p < i) hangs[p] += hangs[i]; }
        var top = new int[n]; for (int i = 0; i < n; i++) top[i] = i; int Root(int i) { while (top[i] != i) i = top[i]; return i; } float wide = MathF.Max(0.02f, 0.33f * t.Size.Length);
        for (int i = 0; i < n; i++) { var p = t.Parts[i]; if (!mine[i] || p.Parent < 0 || !mine[p.Parent] || p.Joint.Kind == Hold.Loose) continue; float d = (p.Joint.At - at).Length / wide, fade = 1 + d * d, comes = force / (fade * fade) + force * MathF.Min(hangs[i], all - hangs[i]) / all; if (comes < p.Joint.Strength) top[Root(i)] = Root(p.Parent); }
        var by = new SortedDictionary<int, List<int>>(); for (int i = 0; i < n; i++) { if (!mine[i]) continue; int r = Root(i); if (!by.TryGetValue(r, out var l)) by[r] = l = new(); l.Add(i); } var o = new List<List<int>>(by.Values); float W(List<int> l) { float w = 0; foreach (int i in l) w += t.Parts[i].Weight; return w; } o.Sort((a, b) => W(b).CompareTo(W(a))); return o;
    }
}

/// <summary>What a fire does to a thing that can fall apart. When it reaches a part and how long that burns says Spread, which the picture (Fx.Set) reads too and which every PC reckons alike: here is only the clock, and which parts are eaten.</summary>
public sealed class Fire
{
    readonly Thing t; readonly V[] mid; readonly float[] end; public readonly bool[] Gone; int left;
    /// <summary>The way of the flames, null before it is lit; the seconds since; put out by water.</summary>
    public Spread Way { get; private set; } public float Clock { get; private set; } public bool Out { get; private set; }
    public Fire(Thing thing) { t = thing; int n = t.Parts.Count; Gone = new bool[n]; end = new float[n]; mid = new V[n]; for (int i = 0; i < n; i++) mid[i] = t.Parts[i].Pose.Place(t.Parts[i].Middle); }
    /// <summary>A flame is held to it at this place (its own numbers). False: nothing near there burns.</summary>
    public bool Light(V at)
    {
        if (Way != null && !Out) return true; int who = -1; float least = 1e9f; V from = at; for (int i = 0; i < Gone.Length; i++) { var p = t.Parts[i]; if (Gone[i] || Burn.Of(p.Stuff).Lasts <= 0) continue; V o = p.Pose.Own(at) - p.Middle, near = p.Pose.Place(p.Middle + new V(Math.Clamp(o.X, -p.Half.X, p.Half.X), Math.Clamp(o.Y, -p.Half.Y, p.Half.Y), Math.Clamp(o.Z, -p.Half.Z, p.Half.Z))); float d = (near - at).Length; if (d < least) { least = d; who = i; from = near; } }
        if (who < 0 || least > 0.3f * MathF.Max(0.1f, t.Size.Length)) return false; Way = new Spread(t, State.Burning, from); Clock = 0; Out = false; left = 0;
        for (int i = 0; i < Gone.Length; i++) { end[i] = Spread.Never; if (Way.At[i] >= Spread.Never || Way.Lasts[i] <= 0) continue; var p = t.Parts[i]; float last = 0; for (int k = 0; k < 8; k++) last = MathF.Max(last, Way.When(i, p.Pose.Place(p.Middle + new V((k & 1) != 0 ? p.Half.X : -p.Half.X, (k & 2) != 0 ? p.Half.Y : -p.Half.Y, (k & 4) != 0 ? p.Half.Z : -p.Half.Z)))); end[i] = last + Way.Lasts[i]; if (!Gone[i]) left++; } return true;
    }
    /// <summary>Water over it: it does not go on, what is burnt stays burnt. It can be lit again.</summary>
    public void Douse() { if (Way != null) Out = true; }
    /// <summary>0 untouched to 1 burnt out, at the middle of a part.</summary>
    public float Burnt(int part) => Gone[part] ? 1 : Way == null ? 0 : Way.Burnt(part, mid[part], Clock);
    public bool Alight(int part) => Way != null && !Out && !Gone[part] && end[part] < Spread.Never && Clock >= Way.At[part]; public V Middle(int part) => mid[part];
    public bool Over => Way == null || Out || left == 0; public int Flames { get { int n = 0; for (int i = 0; i < Gone.Length; i++) if (Alight(i)) n++; return n; } }
    /// <summary>True when something was eaten up in this step.</summary>
    public bool Step(float dt) { if (Over) return false; Clock += dt; bool fell = false; for (int i = 0; i < Gone.Length; i++) if (!Gone[i] && Clock >= end[i]) { Gone[i] = fell = true; left--; } return fell; }
}
