using System;
using System.Collections.Generic;

namespace Making;

/// <summary>Points and triangles as a picture wants them. Every point also knows its material (Look), a mark (what is written there, 0: nothing) and its part, so that parts can move or break off without a new mesh.</summary>
public sealed class Mesh
{
    public readonly List<V> At = new(), Normal = new(); public readonly List<uint> Colour = new(); public readonly List<byte> Look = new(), Mark = new(), Part = new(); public readonly List<int> Index = new(), Of = new(); /* Of: the whole number of the part; Part the same in 8 bits, 255 for all above */
    /// <summary>Print: where on a printed face a point lies, 0 to 1 from the left and from the top, -1: nowhere. On a part without a mark: the pattern of its coat (Life/Coat.Packed). Grain: metres along and across the fibre of the material, other for every part.</summary>
    public readonly List<(float U, float V)> Print = new(), Grain = new();
    /// <summary>Some of it is one skin over many bones (Life/Pelt.cs): its points ask that skin which bones move them.</summary>
    public bool Pelted;
    public int Triangles => Index.Count / 3;
    Pose pose = Pose.Origin; uint colour; byte look, mark, part; int whole;
    /// <summary>What the following points belong to.</summary>
    public void Begin(Pose p, uint tint, int material, int text, int number) { pose = p; colour = tint; look = (byte)material; mark = (byte)text; part = (byte)Math.Min(255, number); /* a wrapped number would move with a part it has nothing to do with */ whole = number; }
    /// <summary>The colour of the following points, for shapes that are painted in several.</summary>
    public uint Tint { get => colour; set => colour = value; }
    public int Point(V at, V normal, float u = -1, float v = -1) { Print.Add(mark == 0 ? (-1, -1) : (u, v)); /* without a mark nothing is printed; a coat enters its pattern there itself */ At.Add(pose.Place(at)); Normal.Add(pose.Way(normal)); Colour.Add(colour); Look.Add(look); Mark.Add(mark); Part.Add(part); Of.Add(whole); return At.Count - 1; }
    /// <summary>Corners in the order in which a clock runs, seen from outside.</summary>
    public void Three(int a, int b, int c) { if (a == b || b == c || a == c) return; Index.Add(a); Index.Add(b); Index.Add(c); }
    public void Four(int a, int b, int c, int d) { Three(a, b, c); Three(a, c, d); }
    /// <summary>For a picture that does not draw the patterns of coats itself: they are put into the colours of the points, as fine as those lie.</summary>
    public Mesh Baked() { for (int i = 0; i < At.Count; i++) if (Mark[i] == 0 && Print[i].U >= 0 && Stuffs.All[Look[i]].Name != "rope") { Colour[i] = Life.Coat.Baked(Colour[i], Print[i]); Print[i] = (-1, -1); } return this; }
    /// <summary>Without the points nobody uses.</summary>
    public Mesh Swept()
    {
        var to = new int[At.Count]; Array.Fill(to, -1); var m = new Mesh { Pelted = Pelted }; foreach (int i in Index) { if (to[i] < 0) { to[i] = m.At.Count; m.At.Add(At[i]); m.Normal.Add(Normal[i]); m.Colour.Add(Colour[i]); m.Look.Add(Look[i]); m.Mark.Add(Mark[i]); m.Part.Add(Part[i]); m.Of.Add(Of[i]); m.Print.Add(Print[i]); if (Grain.Count == At.Count) m.Grain.Add(Grain[i]); } m.Index.Add(to[i]); } return m;
    }
    /// <summary>Volume inside, if it is closed (cubic metres), and the surface (square metres). from: first index.</summary>
    public (float Volume, float Surface) Measure(int from = 0)
    {
        double v = 0, s = 0; for (int i = from; i < Index.Count; i += 3) { V a = At[Index[i]], b = At[Index[i + 1]], c = At[Index[i + 2]]; v -= V.Dot(a, V.Cross(b, c)); s += V.Cross(b - a, c - a).Length; } return ((float)(v / 6), (float)(s / 2));
    }
}
