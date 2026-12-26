using System;
using System.Collections.Generic;
using System.IO;

namespace Making.Life;

/// <summary>A sculpted piece (tools/make/pieces/sculpt.py) in three levels, bent by whoever uses it: a head by the numbers of its card. It wears the coat of the animal.</summary>
public sealed class Sculpt : Shape
{
    readonly record struct Level(V[] At, V[] Normal, byte[] What, byte[] Hollow, ushort[] Index);
    static readonly Dictionary<string, Level[]> read = new(); readonly Level[] all; readonly Func<V, V> bend; readonly Coat coat; readonly uint dark, pale, claw; readonly V half, middle;
    /// <param name="bend">from the piece's own numbers to the place on the body</param>
    public Sculpt(string piece, Func<V, V> bend, Coat coat, uint dark, uint pale, uint claw = 0x2a221c)
    {
        lock (read) if (!read.TryGetValue(piece, out all)) read[piece] = all = Read(piece); this.bend = bend; this.coat = coat; this.dark = dark; this.pale = pale; this.claw = claw; V lo = new(1e9f, 1e9f, 1e9f), hi = -lo; foreach (V p in all[2].At) { V q = bend(p); lo = V.Least(lo, q); hi = V.Most(hi, q); } half = (hi - lo) * 0.5f; middle = (hi + lo) * 0.5f;
    }
    static Level[] Read(string piece)
    {
        using var s = typeof(Sculpt).Assembly.GetManifestResourceStream("Making." + piece + ".piece") ?? throw new FileNotFoundException(piece); using var r = new BinaryReader(s); r.ReadUInt32(); V lo = new(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()), hi = new(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()), d = (hi - lo) * (1 / 65535f); var o = new Level[3];
        for (int l = 0; l < 3; l++)
        {
            int n = r.ReadUInt16(), t = r.ReadUInt16(); var q = new Level(new V[n], new V[n], new byte[n], new byte[n], new ushort[3 * t]);
            for (int i = 0; i < n; i++) { q.At[i] = lo + new V(r.ReadUInt16() * d.X, r.ReadUInt16() * d.Y, r.ReadUInt16() * d.Z); float x = r.ReadSByte() / 127f, z = r.ReadSByte() / 127f, y = 1 - MathF.Abs(x) - MathF.Abs(z); if (y < 0) (x, z) = ((1 - MathF.Abs(z)) * (x < 0 ? -1 : 1), (1 - MathF.Abs(x)) * (z < 0 ? -1 : 1)); q.Normal[i] = new V(x, y, z).Unit; q.What[i] = r.ReadByte(); q.Hollow[i] = r.ReadByte(); }
            for (int i = 0; i < 3 * t; i++) q.Index[i] = r.ReadUInt16(); o[l] = q;
        } return o;
    }
    public override (V, V) Bounds => (half, middle);
    public override void Draw(Mesh m, int level)
    {
        var q = all[level]; uint own = m.Tint; int o = m.At.Count; float e = 0.002f * (half.X + half.Y + half.Z); bool turned = V.Dot(V.Cross(bend(new(e, 0, 0)) - bend(V.Zero), bend(new(0, e, 0)) - bend(V.Zero)), bend(new(0, 0, e)) - bend(V.Zero)) < 0;
        for (int i = 0; i < q.At.Length; i++)
        {
            V p = q.At[i], n = q.Normal[i], a = V.Cross(n, MathF.Abs(n.Y) > 0.9f ? V.Right : V.Up).Unit * e, b = V.Cross(n, a), at = bend(p), way = V.Cross(bend(p + a) - at, bend(p + b) - at).Unit; if (turned) way = -way;
            uint c = coat.Look(at, way, 0.3f, 0, 0).Ground; c = q.What[i] switch { 1 => dark, 2 => Coat.Shade(pale, 1), 3 => claw, _ => c }; m.Tint = Coat.Shade(c, 1 - 0.38f * q.Hollow[i] / 255f); m.Point(at, way);
        }
        m.Tint = own; for (int i = 0; i < q.Index.Length; i += 3) if (!turned) m.Three(o + q.Index[i], o + q.Index[i + 1], o + q.Index[i + 2]); else m.Three(o + q.Index[i], o + q.Index[i + 2], o + q.Index[i + 1]);
    }
}
