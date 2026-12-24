using System; using System.Collections.Generic; using System.Threading.Tasks;
using Deepmaw.Core; using Godot;

namespace Deepmaw;

/// <summary>
/// Draws the islands beyond the first one (core/Scale/Isles.cs). Everything is made while the game loads and stands at its real place from the first picture, so growing past the city brings nothing in.
/// What is swallowed flies into the mouth that took it.
/// </summary>
public partial class IslesView : Node3D
{
    readonly World world; readonly Isles isles;
    readonly Dictionary<int, Node3D> land = new(); readonly Dictionary<int, (MultiMeshInstance3D node, int slot)> small = new(); MultiMesh ships;
    sealed class Fly { public Node3D Node; public MultiMeshInstance3D Of; public int Slot; public Transform3D From; public Monster To; public float T, Size; }
    readonly List<Fly> flying = new();
    /// <summary>What belongs to the first island (ground, streets, things): goes when that is swallowed.</summary>
    public readonly List<Node3D> OfHome = new();
    public event Action HomeTaken;
    static void Lift(Node3D n) { if (n is MeshInstance3D m) m.SetInstanceShaderParameter("lifted", 1f); foreach (var c in n.GetChildren()) if (c is MeshInstance3D k) k.SetInstanceShaderParameter("lifted", 1f); }
    public IslesView() { }
    public IslesView(World w) { world = w; isles = w.Isles; }

    public override void _Ready()
    {
        var shader = GD.Load<Shader>("res://shaders/scale/isle.gdshader"); var all = isles.All; var arrays = new Godot.Collections.Array[all.Count]; var top = new float[all.Count]; Parallel.For(0, all.Count, i => arrays[i] = Land(all[i], out top[i]));
        var block = new BoxMesh { Size = Vector3.One }; block.Material = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/scale/block.gdshader") };
        for (int i = 0; i < all.Count; i++)
        {
            var o = all[i]; var m = new ArrayMesh(); m.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays[i], null, Rougher(o)); var mat = new ShaderMaterial { Shader = shader }; mat.SetShaderParameter("rise", MathF.Max(40, top[i])); mat.SetShaderParameter("home_at", new Vector2(o.X, o.Z)); m.SurfaceSetMaterial(0, mat);
            var n = new MeshInstance3D { Mesh = m, Position = new Vector3(o.X, 0, o.Z) }; AddChild(n); if (o.Food >= 0) land[o.Food] = n; if (o.Blocks.Count == 0) continue;
            var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, Mesh = block, InstanceCount = o.Blocks.Count }; var town = new MultiMeshInstance3D { Multimesh = mm }; n.AddChild(town);
            for (int k = 0; k < o.Blocks.Count; k++) { var b = o.Blocks[k]; uint h = (uint)(k * 7 + i * 131) * 2654435761; mm.SetInstanceTransform(k, new Transform3D(Basis.FromScale(new Vector3(b.W, b.Tall, b.D)), new Vector3(b.X - o.X, b.Y + b.Tall / 2, b.Z - o.Z))); mm.SetInstanceColor(k, Color.FromHsv(0.05f + (h >> 8 & 255) / 2600f, 0.05f + (h >> 16 & 255) / 1700f, 0.42f + (h >> 24 & 255) / 700f)); if (b.Food >= 0) small[b.Food] = (town, k); }
        }
        /* islets: only those in the picture, rougher the smaller they are on the screen (World/Herd.cs) */
        var stone = Small(shader); ArrayMesh Stone(int a, int r) { var m = Islet(a, r); m.SurfaceSetMaterial(0, stone); return m; } int count = isles.Islets.Count; var meshes = new Mesh[] { Stone(28, 9), Stone(14, 5), Stone(9, 3) }; if (count > 0) islets = new Herd(this, "Islets", new Aabb(new Vector3(-6e4f, -200, -6e4f), new Vector3(1.2e5f, 2000, 1.2e5f)), count, 2, meshes, new[] { 260f, 70, 2.5f }, new[] { count, count, count }, count) { ShadowFrom = 40 };
        spot = new float[count * 16]; for (int k = 0; k < count; k++) { var q = isles.Islets[k]; Surfaces.Put(spot, k * 16, k * 2.4f, q.Size, q.X, 0, q.Z); if (q.Food >= 0) islet[q.Food] = k; }
        for (int k = 0; k < loose.Length; k++) AddChild(loose[k] = new MeshInstance3D { Mesh = meshes[0], Visible = false });   // the one that is on its way into a mouth
        ships = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = Hull(), InstanceCount = isles.Ships.Length }; fleet = new MultiMeshInstance3D { CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Multimesh = ships, CustomAabb = new Aabb(new Vector3(-5e4f, -100, -5e4f), new Vector3(1e5f, 400, 1e5f)) }; AddChild(fleet); for (int i = 0; i < isles.Ships.Length; i++) if (isles.Ships[i].Food >= 0) small[isles.Ships[i].Food] = (fleet, i); Sail();
    }
    Herd islets; float[] spot; readonly Dictionary<int, int> islet = new(); readonly MeshInstance3D[] loose = new MeshInstance3D[6]; int nextLoose; MultiMeshInstance3D fleet;
    void Stones()
    {
        if (islets == null || GetViewport().GetCamera3D() is not { } cam) return; islets.Begin(cam, 1, Quality.ShadowReach); for (int k = 0; k < isles.Islets.Count; k++) { var q = isles.Islets[k]; if (!isles.There(q.Food)) continue; islets.Put(k, q.Size, spot, k * 16, false); } islets.End();
    }
    /// <summary>The grid of an island with every second, fourth and eighth point: the engine takes them by the size on the screen (the number is how far off the ground may be, metres).</summary>
    static Godot.Collections.Dictionary Rougher(Isle o)
    {
        var d = new Godot.Collections.Dictionary(); int w = o.N; float H(int i, int j) => o.H[j * w + i]; for (int s = 2; s <= 8 && (w - 1) % s == 0 && (w - 1) / s >= 6; s *= 2)
        {
            var ix = new List<int>(); double err = 0; int n = 0; for (int j = 0; j + s < w; j += s) for (int i = 0; i + s < w; i += s) { int a = j * w + i, u = s * w; float top = MathF.Max(MathF.Max(H(i, j), H(i + s, j)), MathF.Max(H(i, j + s), H(i + s, j + s))); if (top < -60) continue; ix.Add(a); ix.Add(a + s); ix.Add(a + u); ix.Add(a + s); ix.Add(a + u + s); ix.Add(a + u); float e = H(i + s / 2, j + s / 2) - 0.5f * (H(i + s, j) + H(i, j + s)); if (top > 0) { err += e * e; n++; } }
            if (n > 0) d[(float)Math.Max(0.05 * s, 2 * Math.Sqrt(err / n))] = ix.ToArray();
        }
        return d;
    }
    static ShaderMaterial Small(Shader s) { var m = new ShaderMaterial { Shader = s }; m.SetShaderParameter("rise", 70f); return m; }

    // ------------------------------------------------------------------ each picture
    void Sail() { for (int i = 0; i < isles.Ships.Length; i++) { var s = isles.Ships[i]; if (!isles.There(s.Food)) continue; var (x, z, yaw) = isles.ShipAt(i, world.Time); ships.SetInstanceTransform(i, new Transform3D(new Basis(Vector3.Up, yaw).Scaled(Vector3.One * s.Length), new Vector3(x, 0, z))); } }
    /// <summary>Call before World.Events is cleared.</summary>
    public void Apply(List<SimEvent> events)
    {
        foreach (var e in events)
        {
            if (e.Kind is not (EventKind.Eat or EventKind.Crush) || e.Target < 0 || world.Food.Kind[e.Target] < 16) continue; var to = world.Monsters[e.Actor];
            if (e.Target == isles.Home) { HomeTaken?.Invoke(); foreach (var n in OfHome) { Lift(n); flying.Add(new Fly { Node = n, From = n.Transform, To = to, Size = e.Size }); } }
            else if (land.Remove(e.Target, out var n)) { Lift(n); flying.Add(new Fly { Node = n, From = n.Transform, To = to, Size = e.Size }); }
            else if (islet.Remove(e.Target, out int stone)) { var rock = loose[nextLoose++ % loose.Length]; flying.RemoveAll(f => f.Node == rock); var q = isles.Islets[stone]; rock.Transform = new Transform3D(new Basis(Vector3.Up, stone * 2.4f).Scaled(Vector3.One * q.Size), new Vector3(q.X, 0, q.Z)); rock.Visible = true; flying.Add(new Fly { Node = rock, From = rock.Transform, To = to, Size = e.Size }); }
            else if (small.Remove(e.Target, out var s)) { flying.Add(new Fly { Of = s.node, Slot = s.slot, From = s.node.GlobalTransform * s.node.Multimesh.GetInstanceTransform(s.slot), To = to, Size = e.Size }); }
        }
    }
    bool shade;
    /// <summary>The islands stand a kilometre away: their shadows are worked out only for a hero whose shadows reach that far.</summary>
    void Shade(bool on) { if (on == shade) return; shade = on; if (fleet != null) fleet.CastShadow = on ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off; }   // islands: Look/ShadowGuard.cs, islets: World/Herd.cs
    public void Follow(float dt)
    {
        float r = 0; foreach (var m in world.Monsters) if (m.IsPlayer) r = m.R; Shade(r > 30);
        if (isles.Ships.Length > 0) Sail(); Stones();
        for (int i = flying.Count - 1; i >= 0; i--)
        {
            var f = flying[i]; f.T += dt / 0.9f; float k = Num.Clamp01(f.T), up = k * k * (3 - 2 * k); var mouth = new Vector3(f.To.X + MathF.Sin(f.To.Yaw) * 0.7f * f.To.R, f.To.Y + 1.7f * f.To.R, f.To.Z + MathF.Cos(f.To.Yaw) * 0.7f * f.To.R);
            var at = f.From.Origin.Lerp(mouth, up) + Vector3.Up * MathF.Sin(k * MathF.PI) * 0.25f * f.Size; float s = MathF.Max(1e-5f, 1 - up * up); var t = new Transform3D(f.From.Basis.Scaled(Vector3.One * s), at);
            if (f.Node != null) f.Node.Transform = t; else { t.Origin -= f.Of.GlobalPosition; f.Of.Multimesh.SetInstanceTransform(f.Slot, t); }
            if (k < 1) continue; if (f.Node != null) f.Node.Visible = false; flying.RemoveAt(i);
        }
    }

    // ------------------------------------------------------------------ shapes
    static Godot.Collections.Array Land(Isle o, out float top)
    {
        int w = o.N; var v = new Vector3[w * w]; var nn = new Vector3[w * w]; var c = new Color[w * w]; var ix = new List<int>(w * w * 6); top = 0; float H(int i, int j) => o.H[Math.Clamp(j, 0, w - 1) * w + Math.Clamp(i, 0, w - 1)];
        for (int j = 0; j < w; j++) for (int i = 0; i < w; i++) { float x = -o.Half + i * o.Cell, z = -o.Half + j * o.Cell, h = H(i, j); int k = j * w + i; top = MathF.Max(top, h); v[k] = new Vector3(x, h, z); nn[k] = new Vector3(H(i - 1, j) - H(i + 1, j), 2 * o.Cell, H(i, j - 1) - H(i, j + 1)).Normalized(); c[k] = new Color(Num.Clamp01(o.Inland(x, z) / 100), o.Town && h is > 2 and < 14 ? 1 : 0, 0); }
        for (int j = 0; j + 1 < w; j++) for (int i = 0; i + 1 < w; i++) { int a = j * w + i; if (MathF.Max(MathF.Max(v[a].Y, v[a + 1].Y), MathF.Max(v[a + w].Y, v[a + w + 1].Y)) < -60) continue; ix.Add(a); ix.Add(a + 1); ix.Add(a + w); ix.Add(a + 1); ix.Add(a + w + 1); ix.Add(a + w); }
        return Pack(v, nn, c, ix.ToArray());
    }
    /// <summary>One islet of size 1, turned and scaled for all: the dome of Isles.IsletAt.</summary>
    static ArrayMesh Islet(int A, int R)
    {
        var v = new Vector3[A * R + 1]; var nn = new Vector3[v.Length]; var c = new Color[v.Length]; var ix = new List<int>(); var n = new Core.Noise(5);
        for (int r = 0; r < R; r++) for (int a = 0; a < A; a++) { float th = a * Num.Tau / A, q = (r + 1) * 1.35f / R, cs = MathF.Cos(th), sn = MathF.Sin(th), wob = 1 + 0.16f * n.Fbm(cs * 1.6f + 9, sn * 1.6f, 3), h = Isles.IsletAt(q) * (q < 1 ? 0.8f + 0.9f * (0.5f + 0.5f * n.Fbm(cs * q * 3 + 4, sn * q * 3, 3)) : 1); v[r * A + a] = new Vector3(cs * q * wob, h, sn * q * wob); c[r * A + a] = new Color(Num.Clamp01((1 - q) * 1.6f), 0, 0); }
        v[A * R] = new Vector3(0, 0.27f, 0); c[A * R] = Colors.Red; for (int a = 0; a < A; a++) { ix.Add(A * R); ix.Add(a); ix.Add((a + 1) % A); } for (int r = 0; r + 1 < R; r++) for (int a = 0; a < A; a++) { int b = (a + 1) % A, o = r * A, p = o + A; ix.Add(o + a); ix.Add(p + a); ix.Add(p + b); ix.Add(o + a); ix.Add(p + b); ix.Add(o + b); }
        for (int t = 0; t < ix.Count; t += 3) { var f = (v[ix[t + 2]] - v[ix[t]]).Cross(v[ix[t + 1]] - v[ix[t]]); for (int k = 0; k < 3; k++) nn[ix[t + k]] += f; } for (int i = 0; i < nn.Length; i++) nn[i] = nn[i].Normalized();
        var m = new ArrayMesh(); m.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, Pack(v, nn, c, ix.ToArray())); return m;
    }
    /// <summary>A freighter of length 1, bow towards +Z.</summary>
    static ArrayMesh Hull()
    {
        var st = new SurfaceTool(); st.Begin(Mesh.PrimitiveType.Triangles); void Box(float x, float y, float z, float w, float h, float d, Color c, float bow = 1) { Vector3 P(int i) { float sx = (i & 1) == 0 ? -1 : 1, sy = (i & 2) == 0 ? 0 : 1, sz = (i & 4) == 0 ? -1 : 1; return new Vector3(x + sx * w / 2 * (sz > 0 ? bow : 1), y + sy * h, z + sz * d / 2); } int[] f = { 0, 2, 3, 1, 4, 5, 7, 6, 0, 4, 6, 2, 1, 3, 7, 5, 2, 6, 7, 3 }; for (int q = 0; q < f.Length; q += 4) { var n = (P(f[q + 2]) - P(f[q])).Cross(P(f[q + 1]) - P(f[q])).Normalized(); foreach (int k in new[] { 0, 1, 2, 0, 2, 3 }) { st.SetColor(c); st.SetNormal(n); st.AddVertex(P(f[q + k])); } } }
        var red = new Color(0.32f, 0.09f, 0.07f); Box(0, -0.02f, -0.06f, 0.15f, 0.07f, 0.8f, red); Box(0, -0.02f, 0.42f, 0.15f, 0.08f, 0.16f, red, 0.12f); Box(0, 0.05f, -0.38f, 0.13f, 0.1f, 0.09f, new Color(0.8f, 0.8f, 0.77f)); Color[] cs = { new(0.16f, 0.27f, 0.42f), new(0.55f, 0.24f, 0.1f), new(0.2f, 0.36f, 0.24f), new(0.5f, 0.45f, 0.36f) }; for (int i = 0; i < 8; i++) Box(0, 0.05f, -0.27f + i * 0.082f, 0.135f, 0.03f + 0.014f * (i * 5 % 3), 0.074f, cs[i * 3 % 4]);
        var m = st.Commit(); m.SurfaceSetMaterial(0, new StandardMaterial3D { VertexColorUseAsAlbedo = true, VertexColorIsSrgb = false, Roughness = 0.7f }); return m;
    }
    static Godot.Collections.Array Pack(Vector3[] v, Vector3[] n, Color[] c, int[] ix) { var arr = new Godot.Collections.Array(); arr.Resize((int)Mesh.ArrayType.Max); arr[(int)Mesh.ArrayType.Vertex] = v; arr[(int)Mesh.ArrayType.Normal] = n; arr[(int)Mesh.ArrayType.Color] = c; arr[(int)Mesh.ArrayType.Index] = ix; return arr; }
}
