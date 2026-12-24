using System; using System.Collections.Generic; using Deepmaw.Core.Story; using Godot;
namespace Deepmaw.Story;

/// <summary>Boxes and rods in one mesh with painted corners (shaders/story/ward.gdshader). What: tenths in COLOR.a, see there.</summary>
public sealed class Boxes
{
    readonly List<Vector3> v = new(), n = new(); readonly List<Color> c = new(); readonly List<int> ix = new(); public bool Empty => v.Count == 0;
    public Boxes Add(float x0, float y0, float z0, float x1, float y1, float z1, uint rgb, float what = 1)
    {
        var a = new Vector3(MathF.Min(x0, x1), MathF.Min(y0, y1), MathF.Min(z0, z1)); var s = new Vector3(MathF.Abs(x1 - x0), MathF.Abs(y1 - y0), MathF.Abs(z1 - z0)); var paint = Color.Color8((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb); paint.A = what;
        for (int ax = 0; ax < 3; ax++) for (int d = 0; d < 2; d++) { var N = Vector3.Zero; N[ax] = d == 0 ? -1 : 1; int u = (ax + 1) % 3, w = (ax + 2) % 3, k = v.Count; for (int i = 0; i < 4; i++) { var p = a; if (d == 1) p[ax] += s[ax]; if ((i & 1) != 0) p[u] += s[u]; if ((i & 2) != 0) p[w] += s[w]; v.Add(p); n.Add(N); c.Add(paint); } if (d == 1) ix.AddRange(new[] { k, k + 2, k + 1, k + 1, k + 2, k + 3 }); else ix.AddRange(new[] { k, k + 1, k + 2, k + 1, k + 3, k + 2 }); }
        return this;
    }
    public Boxes At(float x, float y, float z, float w, float h, float d, uint rgb, float what = 1) => Add(x - w / 2, y - h / 2, z - d / 2, x + w / 2, y + h / 2, z + d / 2, rgb, what);
    public Boxes Rod(float x, float y0, float y1, float z, float r, uint rgb, float what = 0.8f, int sides = 10)
    {
        var paint = Color.Color8((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb); paint.A = what; int k = v.Count; for (int i = 0; i <= sides; i++) { float a = i * MathF.Tau / sides; var d = new Vector3(MathF.Cos(a), 0, MathF.Sin(a)); for (int e = 0; e < 2; e++) { v.Add(new Vector3(x, e == 0 ? y0 : y1, z) + d * r); n.Add(d); c.Add(paint); } if (i < sides) { int q = k + 2 * i; ix.AddRange(new[] { q, q + 2, q + 1, q + 1, q + 2, q + 3 }); } }
        return Add(x - 0.7f * r, y1 - 0.01f, z - 0.7f * r, x + 0.7f * r, y1, z + 0.7f * r, rgb, what);
    }
    public ArrayMesh Mesh() { var a = new Godot.Collections.Array(); a.Resize((int)Godot.Mesh.ArrayType.Max); a[(int)Godot.Mesh.ArrayType.Vertex] = v.ToArray(); a[(int)Godot.Mesh.ArrayType.Normal] = n.ToArray(); a[(int)Godot.Mesh.ArrayType.Color] = c.ToArray(); a[(int)Godot.Mesh.ArrayType.Index] = ix.ToArray(); var m = new ArrayMesh(); m.Surface(Godot.Mesh.PrimitiveType.Triangles, a); return m; }
}

/// <summary>Shots as short streaks of light with a flash where they came from: pistols, tasers, rifles.</summary>
public partial class TraceView : Node3D
{
    readonly MeshInstance3D[] line = new MeshInstance3D[24]; readonly float[] life = new float[24]; readonly OmniLight3D[] flash = new OmniLight3D[3]; int nt, nf; readonly Color colour; readonly float stay;
    public TraceView() { } public TraceView(Color c, float seconds) { colour = c; stay = seconds; }
    public override void _Ready() { var m = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = colour }; for (int i = 0; i < line.Length; i++) AddChild(line[i] = new MeshInstance3D { Mesh = new BoxMesh { Size = new(0.03f, 0.03f, 1) }, Position = new(0, -500, 0), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, MaterialOverride = m }); for (int i = 0; i < flash.Length; i++) AddChild(flash[i] = new OmniLight3D { LightColor = new Color(colour.R, colour.G, colour.B) / MathF.Max(colour.R, MathF.Max(colour.G, colour.B)), OmniRange = 9, LightEnergy = 0, Position = new(0, -500, 0) }); }
    public void Add(in Bang b) { var a = new Vector3(b.X, b.Y, b.Z); var z = new Vector3(b.Tx, b.Ty, b.Tz); if (a.DistanceTo(z) < 0.1f) return; var m = line[nt]; life[nt] = stay; nt = (nt + 1) % line.Length; m.LookAtFromPosition((a + z) / 2, z); m.Scale = new(1, 1, a.DistanceTo(z)); var f = flash[nf]; nf = (nf + 1) % flash.Length; f.Position = a; f.LightEnergy = 5; }
    public void Draw(float dt) { foreach (var f in flash) if (f.LightEnergy > 0) f.LightEnergy = Mathf.MoveToward(f.LightEnergy, 0, 70 * dt); for (int i = 0; i < line.Length; i++) if (life[i] > 0 && (life[i] -= dt) <= 0) line[i].Position = new(0, -500, 0); }
}

/// <summary>The wing of St. Mercy (core/Story/Hospital.cs) from outside and inside. Whatever wall stands between the lens and the hero goes on throwing its shadow but is not seen, and neither is the roof while the hero is under it.</summary>
public partial class WardView : Node3D
{
    readonly Hospital h; readonly bool night; readonly Dictionary<Wall, MeshInstance3D> walls = new(); MeshInstance3D roof, stairs; readonly List<OmniLight3D> tubes = new(); ShaderMaterial outside, inside; TraceView zaps; readonly OmniLight3D[] red = new OmniLight3D[2]; readonly MeshInstance3D[] bar = new MeshInstance3D[2]; readonly List<(MeshInstance3D Node, Vector3 V, Vector3 Spin)> falling = new(); float t;
    readonly (float X, float Z)[] part = new (float, float)[12];
    /// <summary>Before any part of the body from tail to head: the end of a thin wall is enough. Not a wall it only pushes its head or tail through.</summary>
    bool Before(float ex, float ez, float mx, float mz, Wall q) 
    {
        foreach (var p in part)
        {
            if (Cross(mx, mz, p.X, p.Z, q)) continue; if (Cross(ex, ez, p.X, p.Z, q)) return true; float dx = p.X - ex, dz = p.Z - ez, l = MathF.Sqrt(dx * dx + dz * dz);   /* a wall seen along its length is crossed by no line, but it is as thick as it is */
            for (float d = 0.3f; d < l - 0.8f; d += 0.35f) if (Dist(ex + dx * d / l, ez + dz * d / l, q) < q.Half + 0.08f) return true;
        }
        return false;
    }
    readonly Dictionary<Wall, float> back = new(); public WardView() { } public WardView(Hospital hospital, bool dark) { h = hospital; night = dark; }
    static readonly uint[] Floors = { 0xd8d2c4, 0xc3d8d0, 0xcfd9e2, 0xddd6c4, 0xb4d2ca };
    MeshInstance3D Put(Boxes b, Material m, Node to = null) { var i = new MeshInstance3D { Mesh = b.Mesh(), MaterialOverride = m }; (to ?? this).AddChild(i); return i; }
    public override void _Ready()
    {
        const float X = Hospital.Wx, Z = Hospital.Wz, H = Hospital.High, D = Hospital.Door; Position = new(h.Lot.X, h.Lot.Y, h.Lot.Z); Rotation = new(0, h.Lot.Turn + MathF.PI, 0); float s = h.Lot.Bay;   // x is mirrored by hand, so that no face turns inside out
        outside = Surfaces.Mat("story/ward", ("lit", night ? 0.85f : 0.2f), ("room", 0f)); inside = Surfaces.Mat("story/ward", ("lit", 1.5f), ("room", 0.015f));
        foreach (var q in h.Walls)
        {
            var b = new Boxes(); bool alongX = q.Az == q.Bz; float w = q.Half; uint skin = q.Outer != 0 ? 0xe9ebe7u : 0xd9ebe4u; float x0 = MathF.Min(q.Ax, q.Bx), x1 = MathF.Max(q.Ax, q.Bx), z0 = MathF.Min(q.Az, q.Bz), z1 = MathF.Max(q.Az, q.Bz), len = alongX ? x1 - x0 : z1 - z0;
            void Box(float a0, float y0, float a1, float y1, float from, float to, uint c, float what) { if (alongX) b.Add(s * a0, y0, q.Az + from, s * a1, y1, q.Az + to, c, what); else b.Add(s * (q.Ax + from), y0, a0, s * (q.Ax + to), y1, a1, c, what); }   // along the wall, height, across it
            float a = alongX ? x0 : z0, e = alongX ? x1 : z1; Box(a, q.Bottom, e, q.Top, -w, w, skin, q.Outer != 0 ? 0.5f : 1); if (!q.Lintel) { int inward = -q.Outer; if (q.Outer != 0) { Box(a, 0, e, q.Top, inward * w, inward * (w + 0.03f), 0xe2ece6, 1); Box(a, 0.1f, e, 1.2f, inward * (w + 0.03f), inward * (w + 0.05f), 0x9fb7ae, 1); Box(a, 0, e, 0.7f, q.Outer * w, q.Outer * (w + 0.06f), 0x8a8f90, 0.5f); } else { Box(a, 0, e, 1.2f, -w - 0.02f, w + 0.02f, 0x9fb7ae, 1); } Box(a, 1.2f, e, 1.32f, -w - 0.04f, w + 0.04f, 0x6f8a86, 0.8f); }
            if (q.Outer != 0 && !q.Lintel && len > 2.6f)
            {
                int n = (int)((len - 1.2f) / 3.4f); float first = (a + e) / 2 - (n - 1) * 1.7f; for (int i = 0; i < n; i++) foreach (float y in new[] { 2.9f, 6.6f })
                    { float m = first + i * 3.4f; bool on = (i * 7 + (int)y * 3) % 5 != 1; uint c = on ? y > 5 ? 0xcfe3f6u : 0xffe9bcu : 0x2a343cu; float o = q.Outer; Box(m - 1.12f, y - 1.12f, m + 1.12f, y + 1.12f, o * w, o * (w + 0.05f), 0xb9bfbf, 0.8f); Box(m - 1, y - 1, m + 1, y + 1, o * (w + 0.05f), o * (w + 0.07f), c, on ? 0.7f : 0.4f); Box(m - 0.03f, y - 1, m + 0.03f, y + 1, o * (w + 0.07f), o * (w + 0.09f), 0x9aa0a0, 0.8f); Box(m - 1.2f, y - 1.2f, m + 1.2f, y - 1.1f, o * w, o * (w + 0.16f), 0xd8dad4, 0.5f); }
            }
            /* what hangs on the walls of a hospital: a handrail, a band of colour, boards with notices, pictures, clocks, cupboards, wall lamps */
            if (!q.Lintel && len > 1.6f) foreach (int side in q.Outer != 0 ? new[] { -q.Outer } : new[] { 1, -1 })
                {
                    void On(float m, float half, float y0, float y1, float thick, uint c, float what) { float f0 = side * (w + 0.05f), f1 = side * (w + 0.05f + thick); Box(m - half, y0, m + half, y1, MathF.Min(f0, f1), MathF.Max(f0, f1), c, what); }
                    float mid = (a + e) / 2; On(mid, len / 2 - 0.15f, 0.92f, 1.02f, 0.09f, 0x9a7a55, 0.8f); On(mid, len / 2, 3.9f, 4.35f, 0.01f, ((int)(MathF.Abs(q.Ax) + MathF.Abs(q.Az)) & 1) == 0 ? 0x5fa39au : 0x6f93b8u, 1); int n = Math.Max(1, (int)(len / 2.7f));
                    for (int i = 0; i < n; i++)
                    {
                        float m = a + (i + 0.5f) * len / n; int k = (int)(MathF.Abs(q.Ax * 7 + q.Az * 13) + 5 * i + (side > 0 ? 2 : 0)) % 6; if (len / n < 1.5f) k = 2;
                        switch (k)
                        {
                            case 0: On(m, 0.85f, 1.65f, 2.75f, 0.04f, 0x7a5a3a, 0.8f); On(m, 0.79f, 1.71f, 2.69f, 0.05f, 0xc9a56b, 0.9f); for (int j = 0; j < 5; j++) On(m - 0.56f + 0.28f * j, 0.11f, 1.85f + 0.13f * (j % 3), 2.2f + 0.13f * (j % 3), 0.06f, new[] { 0xf4f1e4u, 0xf2d667u, 0xe9887au, 0xf4f1e4u, 0x9fcbe8u }[j], 1); break;
                            case 1: On(m, 0.5f, 1.6f, 3.0f, 0.03f, 0xf0f3f0, 1); On(m, 0.44f, 2.35f, 2.94f, 0.035f, 0x2f7f94, 1); On(m, 0.3f, 1.95f, 2.02f, 0.035f, 0x55666c, 1); On(m, 0.36f, 1.78f, 1.84f, 0.035f, 0x55666c, 1); On(m, 0.06f, 2.45f, 2.84f, 0.04f, 0xf6f8f6, 1); On(m, 0.19f, 2.59f, 2.71f, 0.04f, 0xf6f8f6, 1); break;
                            case 2: On(m, 0.24f, 1.5f, 1.95f, 0.14f, 0xeef1ef, 0.8f); On(m, 0.07f, 1.42f, 1.5f, 0.1f, 0x3d86a8, 0.8f); break;
                            case 3: On(m, 0.8f, 1.7f, 2.7f, 0.32f, 0xdfe5e3, 0.8f); On(m, 0.02f, 1.75f, 2.65f, 0.33f, 0x9aa6a6, 0.8f); On(m + 0.1f, 0.02f, 2.0f, 2.25f, 0.36f, 0x5c6668, 0.8f); On(m - 0.1f, 0.02f, 2.0f, 2.25f, 0.36f, 0x5c6668, 0.8f); break;
                            case 4: On(m, 0.62f, 1.75f, 2.65f, 0.04f, 0x3a3f42, 0.8f); On(m, 0.56f, 1.81f, 2.59f, 0.05f, 0x86b4cf, 1); On(m, 0.56f, 1.81f, 2.1f, 0.055f, 0x5c8a5a, 1); On(m + 0.2f, 0.14f, 2.3f, 2.5f, 0.055f, 0xf0d890, 1); break;
                            default: On(m, 0.3f, 2.6f, 3.2f, 0.06f, 0x2c3134, 0.8f); On(m, 0.26f, 2.64f, 3.16f, 0.07f, 0xf6f6f0, 1); On(m, 0.012f, 2.9f, 3.1f, 0.08f, 0x15181a, 1); On(m + 0.07f, 0.08f, 2.89f, 2.915f, 0.08f, 0x15181a, 1); break;
                        }
                        if (i % 2 == 0) On(m, 0.55f, 5.2f, 5.42f, 0.16f, 0xfff4d8, 0.7f);
                    }
                }
            if (q.Lintel) { Box(a, D - 0.12f, e, D, -w - 0.06f, w + 0.06f, 0x7f8c90, 0.8f); }
            walls[q] = Put(b, q.Outer != 0 ? outside : inside);
        }
        /* floors with the coloured lines that lead to the wards, the walk and the bay in front */
        var f = new Boxes(); for (int i = 0; i < 5; i++) { var q = Hospital.Rooms[i]; f.Add(s * q.X0, 0.0f, q.Z0, s * q.X1, 0.1f, q.Z1, Floors[i], 0.9f); }
        void Line(float x0, float z0, float x1, float z1, uint c) => f.Add(s * x0, 0.1f, z0, s * x1, 0.106f, z1, c, 0.9f); Line(-0.2f, -16, 0.2f, -9, 0x2f6fc0); Line(-0.2f, -9.2f, 26, -8.8f, 0x2f6fc0); Line(-10, -9.2f, -0.2f, -8.8f, 0x3c9a5c); Line(-16.2f, -9.2f, -10, -8.8f, 0x3c9a5c); Line(4, -16, 4.4f, -6, 0xc03030); Line(4, -6.2f, 18, -5.8f, 0xc03030); Line(17.8f, -6, 18.2f, 7, 0xc03030); Put(f, inside).CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        /* what is built in: curtains, drips, monitors, the lamp over the table, the doors to the stairs */
        var g = new Boxes(); for (int i = 0; i < 6; i++) { float z = -12.5f + 5 * i; g.Add(s * -25.7f, 0.35f, z + 2.36f, s * -21.8f, 2.4f, z + 2.42f, 0x86bdb2, 0.6f).Add(s * -25.7f, 2.4f, z + 2.36f, s * -21.6f, 2.44f, z + 2.42f, 0xb9bfc2, 0.8f); Drip(-25.3f, z + 1.1f); Monitor(-25.3f, z - 1.25f, 1, i is 0 or 1 or 3 or 5); }
        foreach (float x in new[] { -6f, 0, 6 }) { Drip(x - 1.1f, 15.2f); Monitor(x + 1.3f, 15.3f, 0, x < 5); g.Add(s * (x + 2.6f), 0.35f, 12.4f, s * (x + 2.66f), 2.4f, 15.7f, 0x86bdb2, 0.6f); } foreach (float x in new[] { 15.2f, 19.7f, 24.2f }) g.Add(s * x, 0.35f, -15.7f, s * (x + 0.06f), 2.4f, -11.6f, 0x86bdb2, 0.6f); Monitor(19, -14.9f, 0, true); Monitor(14.6f, 8, 1, true);
        g.Rod(s * 18, 6, H, 8.5f, 0.07f, 0xb9bfc2).Add(s * 17.94f, 5.94f, 6.7f, s * 18.06f, 6.06f, 8.5f, 0xb9bfc2, 0.8f).Rod(s * 18, 5.5f, 6, 7.2f, 0.85f, 0xdfe3e6, 0.8f, 18).Rod(s * 18, 5.44f, 5.5f, 7.2f, 0.7f, 0xfff6dc, 0.7f, 18); g.Add(s * 21.2f, 0.1f, 9.6f, s * 22.3f, 1, 10.4f, 0xb9bfc2, 0.8f).Add(s * 13.4f, 0.1f, 10, s * 14.4f, 1.7f, 11.2f, 0x8a9ea8, 0.8f).Add(s * 13.44f, 1.1f, 9.97f, s * 14.36f, 1.6f, 10, 0x4ad08a, 0.7f);
        var back = new Boxes(); foreach (float x in new[] { -17f, 21 }) { back.Add(s * (x - 1.9f), 0, 15.62f, s * (x + 1.9f), 5, 15.74f, 0x8a969e, 0.8f).Add(s * (x - 1.6f), 0.1f, 15.56f, s * (x - 0.05f), 4.7f, 15.62f, 0x4d6974, 0.8f).Add(s * (x + 0.05f), 0.1f, 15.56f, s * (x + 1.6f), 4.7f, 15.62f, 0x4d6974, 0.8f).Add(s * (x - 1.1f), 5.2f, 15.6f, s * (x + 1.1f), 5.8f, 15.7f, 0x2fd06a, 0.7f); }
        void Drip(float x, float z) => g.Rod(s * x, 0.1f, 2.1f, z, 0.02f, 0xb9bfc2, 0.8f, 6).Add(s * (x - 0.1f), 1.75f, z - 0.03f, s * (x + 0.1f), 2.1f, z + 0.03f, 0xd8eef6, 0.8f);
        void Monitor(float x, float z, int to, bool on) { g.Add(s * (x - 0.22f), 0.1f, z - 0.18f, s * (x + 0.22f), 0.95f, z + 0.18f, 0x8e959b, 0.8f).Rod(s * x, 0.95f, 1.35f, z, 0.03f, 0x6a7076, 0.8f, 6); if (to == 1) { g.Add(s * (x - 0.07f), 1.32f, z - 0.3f, s * (x + 0.05f), 1.78f, z + 0.3f, 0x2a2e33); if (on) g.Add(s * (x + 0.05f), 1.37f, z - 0.25f, s * (x + 0.06f), 1.73f, z + 0.25f, 0x38e07a, 0.7f); } else { g.Add(s * (x - 0.3f), 1.32f, z - 0.05f, s * (x + 0.3f), 1.78f, z + 0.07f, 0x2a2e33); if (on) g.Add(s * (x - 0.25f), 1.37f, z - 0.06f, s * (x + 0.25f), 1.73f, z - 0.05f, 0x38e07a, 0.7f); } }
        /* the bars of the ceiling stay when its panels are taken away for the camera: there is a ceiling, one only looks through it */
        for (float x = -X + 2.6f; x < X - 1; x += 2.6f) g.Add(s * x - 0.045f, H - 0.1f, -Z, s * x + 0.045f, H, Z, 0xc3cac9, 0.8f); for (float z = -Z + 2.67f; z < Z - 1; z += 2.67f) g.Add(-X, H - 0.1f, z - 0.045f, X, H, z + 0.045f, 0xc3cac9, 0.8f); g.Add(s * 9.2f, H - 0.75f, -Z, s * 9.75f, H - 0.25f, Z, 0xaab3b5, 0.8f).Add(-X, H - 0.62f, 0.4f, X, H - 0.3f, 0.75f, 0xb7a06a, 0.8f);
        Put(g, inside); stairs = Put(back, inside);
        var r = new Boxes().Add(-X - 0.3f, H, -Z - 0.3f, X + 0.3f, H + 0.5f, Z + 0.3f, 0xb8bcba, 0.5f); foreach (var (x0, z0, x1, z1) in new[] { (-X - 0.35f, -Z - 0.35f, X + 0.35f, -Z + 0.1f), (-X - 0.35f, Z - 0.1f, X + 0.35f, Z + 0.35f), (-X - 0.35f, -Z, -X + 0.1f, Z), (X - 0.1f, -Z, X + 0.35f, Z) }) r.Add(x0, H - 0.05f, z0, x1, H + 1.2f, z1, 0xe9ebe7, 0.5f);
        foreach (var (x, z) in new[] { (-18f, -6f), (-14, 8), (16, -8), (20, 9) }) r.At(s * x, H + 1.1f, z, 2.4f, 1.2f, 1.6f, 0xa9aeb2, 0.8f).At(s * x, H + 1.75f, z, 1.4f, 0.1f, 1.4f, 0x50565a, 0.8f); roof = Put(r, outside); var u = new Boxes().Add(-X, H - 0.1f, -Z, X, H - 0.02f, Z, 0xeef1ec); for (int i = 0; i < 5; i++) { var q = Hospital.Rooms[i]; for (float x = q.X0 + 2.5f; x < q.X1 - 1; x += 5) for (float z = q.Z0 + 2.5f; z < q.Z1 - 1; z += 5) u.At(s * x, H - 0.12f, z, 2.4f, 0.06f, 0.6f, 0xeef6ff, 0.7f); } Put(u, inside, roof).CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        /* the porch before the front doors and its sign; the bay's own roof comes with the lot */
        float edge = MathF.Max(-21.5f, -h.Lot.Front + Core.Town.Street / 2 + 0.3f); /* it ends with the pavement */ var p = new Boxes().Add(-6, D, edge, 6, D + 0.5f, -Z - 0.25f, 0xdfe3e1, 0.5f).Add(-6.05f, D + 0.05f, edge - 0.06f, 6.05f, D + 0.75f, edge, 0x1f4f96, 0.8f); foreach (float x in new[] { -5.4f, 5.4f }) p.Rod(x, 0, D, edge + 0.5f, 0.17f, 0xb9bfc2); for (int i = -1; i <= 1; i++) p.At(i * 3.4f, D - 0.03f, (edge - Z) / 2, 1.8f, 0.05f, 0.5f, 0xfff2d8, 0.7f); Put(p, outside);
        Sign("ST. MERCY", new(0, D + 1.65f, edge + 0.05f), 0.021f, new(0.75f, 0.88f, 1)); Sign("GENERAL HOSPITAL", new(0, D + 0.4f, edge - 0.1f), 0.0062f, new(1, 1, 1)); Sign("ST. MERCY", new(s * -14, H - 0.35f + 1.0f, -Z - 0.4f), 0.0085f, new(0.2f, 0.35f, 0.6f));
        if (h.Own) { var c = new Boxes().Add(s * (X + 0.25f), D, -15, s * 33.5f, D + 0.5f, -3, 0xdfe3e1, 0.5f).Add(s * 33.5f, D, -15, s * 33.56f, D + 0.8f, -3, 0xb02a26, 0.8f); foreach (float z in new[] { -14.5f, -3.5f }) c.Rod(s * 33, 0, D, z, 0.17f, 0xb9bfc2); for (int i = 0; i < 2; i++) c.At(s * 29.8f, D - 0.03f, -12 + 6 * i, 1.8f, 0.05f, 0.5f, 0xfff2d8, 0.7f); c.Add(s * 26.3f, 0.02f, -15, s * 34, 0.05f, -2, 0x77796f, 0.5f); Put(c, outside); }
        var em = Sign("EMERGENCY", new(s * 33.62f, D + 1.3f, -9), 0.0125f, new(1, 0.25f, 0.2f)); em.Rotation = new(0, s * MathF.PI / 2, 0);
        foreach (var (x, z, range) in new[] { (0f, -9f, 13f), (-18, -8, 14), (-18, 8, 14), (0, 7, 14), (18, -8, 13), (18, 8, 13) }) { var l = new OmniLight3D { Position = new(s * x, 6.6f, z), LightColor = new(0.93f, 0.97f, 1), OmniRange = range, OmniAttenuation = 0.9f, LightEnergy = night ? 1.05f : 0.5f, LightSpecular = 0.5f }; AddChild(l); tubes.Add(l); }
        foreach (var (x, z) in new[] { (0f, -20f), (s * 30f, -9f) }) AddChild(new OmniLight3D { Position = new(x, 6.8f, z), LightColor = new(1, 0.92f, 0.78f), OmniRange = 13, LightEnergy = night ? 2.4f : 0 });
        for (int i = 0; i < 2; i++) { AddChild(red[i] = new OmniLight3D { TopLevel = true, LightColor = new(1, 0.08f, 0.05f), OmniRange = 22, Position = new(0, -500, 0) }); AddChild(bar[i] = new MeshInstance3D { TopLevel = true, Mesh = new BoxMesh { Size = new(1.2f, 0.14f, 0.28f) }, Position = new(0, -500, 0), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, MaterialOverride = new StandardMaterial3D { AlbedoColor = Colors.Black, EmissionEnabled = true, Emission = new(1, 0.06f, 0.04f) } }); }
        AddChild(zaps = new TraceView(new Color(1.6f, 2.6f, 4), 0.3f)); zaps.TopLevel = true; float th = h.Lot.Turn + MathF.PI; Rain.Roof = new(h.Lot.X, h.Lot.Z, MathF.Cos(th), MathF.Sin(th)); Rain.RoofSize = new(X, Z, h.Lot.Y + H);
    }
    public override void _ExitTree() => Rain.RoofSize = Vector3.Zero;
    Label3D Sign(string text, Vector3 at, float pixel, Color c) { var l = new Label3D { Text = text, Font = Ui.UiStyle.Font(900), FontSize = 128, PixelSize = pixel, OutlineSize = 0, Position = at, Rotation = new(0, MathF.PI, 0), Modulate = c * (night ? 1.5f : 1), Shaded = false, DoubleSided = false }; AddChild(l); return l; }
    /// <summary>After each step of the world.</summary>
    static void Set(MeshInstance3D n, bool seen) { var c = seen ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.ShadowsOnly; if (n.CastShadow != c) n.CastShadow = c; }
    public void Apply() { foreach (var z in h.Zaps) zaps.Add(z); foreach (var q in h.Fell) { var m = walls[q]; m.Reparent(this); Set(m, true); /* one hidden for the lens would fall as a shadow only */ falling.Add((m, new Vector3(0, 0, 0), alongX(q) ? new(1, 0, 0) : new(0, 0, 1))); } static bool alongX(Wall q) => q.Az == q.Bz; }
    public void Draw(Vector3 eye, Vector3 hero, float size, float dt, Core.World w, float yaw = 0)
    {
        t += dt; zaps.Draw(dt); var e = h.In(eye.X, eye.Z); var m = h.In(hero.X, hero.Z); bool under = h.Inside(hero.X, hero.Z, 0.4f), lens = h.Inside(eye.X, eye.Z), low = eye.Y < h.Lot.Y + Hospital.High - 0.3f; int hidden = 0; float fx = MathF.Sin(yaw) * size, fz = MathF.Cos(yaw) * size; for (int i = 0; i < part.Length; i++) { float u = -1.8f + i * 0.3f; part[i] = h.In(hero.X + u * fx, hero.Z + u * fz); } TowerInTheWay = MathF.Abs(m.X) < 34 && m.Z < 15.5f && Through(e.X, e.Z, m.X, m.Z) && eye.DistanceTo(hero) < 60;
        foreach (var (q, node) in walls) { if (q.Down) continue; bool away = eye.Y < h.Lot.Y + Hospital.High + 30 && (Cross(e.X, e.Z, m.X, m.Z, q) || Cross(e.X, e.Z, m.X + 0.7f * size, m.Z, q) || Cross(e.X, e.Z, m.X - 0.7f * size, m.Z, q) || Before(e.X, e.Z, m.X, m.Z, q) || Dist(e.X, e.Z, q) < 1); if (!under && !lens) away &= hero.DistanceTo(eye) < 80; if (away) back[q] = t + 0.4f; else away = back.TryGetValue(q, out float till) && t < till; /* comes back a moment later, or it would flicker at its edge */ if (away) hidden++; Set(node, !away); }
        bool gone = under ? !lens || !low : hidden > 0 && lens; Set(roof, !gone && h.Broken < 3); Set(stairs, e.Z < 15); /* seen from behind they would stand in the way without their wall */ foreach (var c in roof.GetChildren()) ((MeshInstance3D)c).Visible = !gone && h.Broken < 3;
        for (int i = falling.Count - 1; i >= 0; i--) { var (n, v, spin) = falling[i]; v.Y += 9 * dt; v.X += dt; n.Position += Vector3.Down * v.Y * dt; n.Scale = new(1, MathF.Max(0.05f, n.Scale.Y - 1.3f * dt), 1); if (n.Position.Y < -9) { n.Visible = false; falling.RemoveAt(i); } else falling[i] = (n, v, spin); }
        for (int i = 0; i < 2; i++) { var a = h.Fleet[i]; bool on = a.Food >= 0; if (!on) { red[i].Position = bar[i].Position = new(0, -500, 0); continue; } var at = new Vector3(a.X, w.Food.Y[a.Food], a.Z); float beat = a.Lights ? MathF.Max(0, MathF.Sin(t * 11 + i)) : 0; var f = new Vector3(MathF.Sin(a.Yaw), 0, MathF.Cos(a.Yaw)); red[i].Position = at + Vector3.Up * 2.8f + f * 0.55f; red[i].LightEnergy = 6 * beat; bar[i].Position = at + Vector3.Up * 2.42f + f * 0.55f; bar[i].Rotation = new(0, a.Yaw, 0); ((StandardMaterial3D)bar[i].MaterialOverride).EmissionEnergyMultiplier = 0.2f + 7 * beat; }

    }
    /// <summary>The tower stands between the lens and the hero.</summary>
    public bool TowerInTheWay { get; private set; } static bool Through(float ax, float az, float bx, float bz) { for (int i = 0; i <= 24; i++) { float u = i / 24f, x = ax + (bx - ax) * u, z = az + (bz - az) * u; if (MathF.Abs(x) < 22.6f && z is > 15.6f and < 27.6f) return true; } return false; }
    static float Dist(float x, float z, Wall q) { float dx = q.Bx - q.Ax, dz = q.Bz - q.Az, u = Math.Clamp(((x - q.Ax) * dx + (z - q.Az) * dz) / (dx * dx + dz * dz), 0, 1), ex = x - q.Ax - dx * u, ez = z - q.Az - dz * u; return MathF.Sqrt(ex * ex + ez * ez); }
    static bool Cross(float ax, float az, float bx, float bz, Wall q) { float dx = q.Bx - q.Ax, dz = q.Bz - q.Az; if ((dx * (az - q.Az) - dz * (ax - q.Ax)) * (dx * (bz - q.Az) - dz * (bx - q.Ax)) > 0) return false; return ((bx - ax) * (q.Az - az) - (bz - az) * (q.Ax - ax)) * ((bx - ax) * (q.Bz - az) - (bz - az) * (q.Bx - ax)) <= 0; }
}
