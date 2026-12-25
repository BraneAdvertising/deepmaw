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
    /// <summary>Which parts still hold together after a blow, only among those that are left: lists of part numbers, the heaviest first. A joint bears two things: the blow itself, which fades fast with the distance, and the pull of what hangs on it, for the whole thing is stopped at once (an eye of glass stays on its bear, a chimney does not stay on its house).</summary>
    public static List<List<int>> Fall(Thing t, ICollection<int> left, V at, float force)
    {
        int n = t.Parts.Count; var mine = new bool[n]; float all = 1e-6f; foreach (int i in left) { mine[i] = true; all += t.Parts[i].Weight; } var hangs = new float[n]; for (int i = n - 1; i >= 0; i--) { if (!mine[i]) continue; hangs[i] += t.Parts[i].Weight; int p = t.Parts[i].Parent; if (p >= 0 && p < i) hangs[p] += hangs[i]; }
        var top = new int[n]; for (int i = 0; i < n; i++) top[i] = i; int Root(int i) { while (top[i] != i) i = top[i]; return i; } float wide = MathF.Max(0.02f, 0.33f * t.Size.Length);
        for (int i = 0; i < n; i++) { var p = t.Parts[i]; if (!mine[i] || p.Parent < 0 || !mine[p.Parent] || p.Joint.Kind == Hold.Loose) continue; float d = (p.Joint.At - at).Length / wide, fade = 1 + d * d, comes = force / (fade * fade) + force * MathF.Min(hangs[i], all - hangs[i]) / all; if (comes < p.Joint.Strength) top[Root(i)] = Root(p.Parent); }
        var by = new SortedDictionary<int, List<int>>(); for (int i = 0; i < n; i++) { if (!mine[i]) continue; int r = Root(i); if (!by.TryGetValue(r, out var l)) by[r] = l = new(); l.Add(i); } var o = new List<List<int>>(by.Values); float W(List<int> l) { float w = 0; foreach (int i in l) w += t.Parts[i].Weight; return w; } o.Sort((a, b) => W(b).CompareTo(W(a))); return o;
    }
}

/// <summary>A fire in a thing. It starts at one part, creeps to what lies near, faster upward, and eats thin parts sooner than thick ones; what does not burn only gets black. Step it with the seconds that went by.</summary>
public sealed class Fire
{
    readonly Thing t; readonly float[] heat, burnt; readonly V[] mid; readonly float[] thick; public readonly bool[] Gone;
    public Fire(Thing thing)
    {
        t = thing; int n = t.Parts.Count; heat = new float[n]; burnt = new float[n]; Gone = new bool[n]; mid = new V[n]; thick = new float[n]; for (int i = 0; i < n; i++) { var p = t.Parts[i]; mid[i] = p.Pose.Place(p.Middle); float a = p.Half.X, b = p.Half.Y, c = p.Half.Z; thick[i] = p.Shape.Wall > 0 ? p.Shape.Wall : 2 * MathF.Min(a, MathF.Min(b, c)); }
    }
    /// <summary>0 untouched to 1 burnt out.</summary>
    public float Burnt(int part) => burnt[part]; public bool Alight(int part) => heat[part] >= 1 && !Gone[part] && t.Parts[part].Stuff.Burns; public V Middle(int part) => mid[part];
    public int Flames { get { int n = 0; for (int i = 0; i < heat.Length; i++) if (Alight(i)) n++; return n; } }
    /// <summary>A flame is held to it at this place. False: nothing near there burns.</summary>
    public bool Light(V at) { int who = -1; float least = 1e9f; for (int i = 0; i < heat.Length; i++) { if (!t.Parts[i].Stuff.Burns || Gone[i]) continue; float d = (mid[i] - at).Length - t.Parts[i].Half.Length; if (d < least) { least = d; who = i; } } if (who < 0 || least > 0.3f * MathF.Max(0.1f, t.Size.Length)) return false; heat[who] = 1; return true; }
    /// <summary>Seconds a part of this stuff and thickness burns: a sheet of paper a few, a plank of 2 cm two minutes; in play eight times as fast.</summary>
    static float Lasts(Stuff s, float thick) => Math.Clamp(6000 * thick * s.Density / 650 / 8, 1.5f, 90);
    /// <summary>True when something burnt out in this step.</summary>
    public bool Step(float dt)
    {
        bool fell = false; int n = heat.Length; float size = MathF.Max(0.1f, t.Size.Length); for (int i = 0; i < n; i++)
        {
            if (!Alight(i)) continue; var p = t.Parts[i]; burnt[i] += dt / Lasts(p.Stuff, thick[i]); if (burnt[i] >= 1) { burnt[i] = 1; Gone[i] = true; fell = true; continue; }
            float reach = 0.12f * size + p.Half.Length; for (int j = 0; j < n; j++) { if (j == i || Gone[j] || heat[j] >= 1) continue; V d = mid[j] - mid[i]; float far = MathF.Max(0, d.Length - t.Parts[j].Half.Length) / reach; if (far > 1.6f) continue; float gives = (1.6f - far) * (d.Y > 0 ? 0.5f : 0.22f) * dt; if (t.Parts[j].Stuff.Burns) heat[j] = MathF.Min(1, heat[j] + gives); else burnt[j] = MathF.Min(0.8f, burnt[j] + 0.3f * gives); }
        }
        return fell;
    }
}
