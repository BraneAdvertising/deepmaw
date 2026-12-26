// writes the heads of typed people (core/Make/Life/Figure.cs) for tools/port/people.py: 'DMH1', heads; each: parts; each part: name, stuff, points, triangles, places, colours, indices
using System; using System.IO; using System.Text; using Making;
Words.Fill(); using var o = new BinaryWriter(File.Create(args[0])); o.Write(Encoding.ASCII.GetBytes("DMH1")); int n = 12; o.Write(n); for (uint s = 1; s <= n; s++)
{
    var t = Recipes.Make("person", s); var l = new System.Collections.Generic.List<int>(); for (int i = 0; i < t.Parts.Count; i++) if (t.Parts[i].Name is "head" or "eye" or "iris" or "pupil" or "glint" or "brow" or "mouth" or "hair") l.Add(i); o.Write(l.Count); float low = 9; foreach (int i in l)
    {
        var p = t.Parts[i]; var m = t.Draw(0, i); void S(string q) { var b = Encoding.ASCII.GetBytes(q); o.Write(b.Length); o.Write(b); } S(p.Name); o.Write(p.Colour); o.Write(m.At.Count); o.Write(m.Triangles); foreach (var v in m.At) { o.Write(v.X); o.Write(v.Y); o.Write(v.Z); if (p.Name == "hair") low = MathF.Min(low, v.Y); } foreach (var c in m.Colour) o.Write(c); foreach (int k in m.Index) o.Write(k);
    }
    Console.WriteLine($"head {s}: {l.Count} parts, hair down to {low:F2}");
}
