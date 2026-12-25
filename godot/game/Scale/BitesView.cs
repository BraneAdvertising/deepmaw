using System; using System.Collections.Generic; using Deepmaw.Core; using Godot;
namespace Deepmaw;

/// <summary>
/// The continents as they are eaten (core/Scale/Bites.cs): which piece of a land is forest, mountains, ice or city, and which are gone. Two small pictures for each land; its mesh stays as it is, the shader leaves out
/// what is missing and lets the broken edge glow for a while. Read from World.Food, so a guest and a late joiner see the same. Pieces on their way into a mouth are a few loose rocks of the right kind.
/// </summary>
public sealed class BitesView
{
    sealed class Sheet { public Isle Of; public int N, Shown = -1; public ushort[] Piece; public byte[] Px; public float[] Since; public ImageTexture Gone, Kind, Dry; public byte[] Land; public Image Pic; public Godot.Image Is; public float Hot = -1; public Monster By; }
    readonly Isles isles; readonly World world; readonly Shader shader; readonly System.Collections.Concurrent.ConcurrentDictionary<Isle, Sheet> ready = new(); readonly List<Sheet> sheets = new(); readonly MeshInstance3D[] loose = new MeshInstance3D[14]; readonly ShaderMaterial[] own = new ShaderMaterial[14]; int next, at; /* ms, the longest repainting of a land */ public double Longest; float clock; bool first = true;
    /// <summary>A piece breaks off here (place, size): dust and foam.</summary>
    public Action<Vector3, float, Ground> Broke; readonly float[] broke = new float[3];
    public BitesView(IslesView on, World w)
    {
        world = w; isles = w.Isles; shader = GD.Load<Shader>("res://shaders/scale/isle_bites.gdshader"); var none = Dot(0, 0, 0, 0);
        var lumps = new[] { Lump(1), Lump(2), Lump(3) }; for (int k = 0; k < loose.Length; k++)
        {
            var m = own[k] = new ShaderMaterial { Shader = shader }; m.SetShaderParameter(Names.Of("unit"), Isles.U3 / Isles.U); m.SetShaderParameter(Names.Of("rise"), 12000f); m.SetShaderParameter(Names.Of("loose"), 1f); m.SetShaderParameter(Names.Of("ground_is"), none); m.SetShaderParameter(Names.Of("bitten"), none);
            /* no shadow: they threw hard round black discs on each other and into the hole */ on.AddChild(loose[k] = new MeshInstance3D { Mesh = lumps[k % 3], MaterialOverride = m, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Visible = k == 0, Scale = Vector3.One * 1e-3f, Position = Vector3.Down * 5 }); RenderingServer.InstanceSetIgnoreCulling(loose[k].GetInstance(), true);
        }   /* the first is a speck in the ground while the match loads: that builds the program */
    }
    /// <summary>A lump of land of size 1: a top with a broken edge, under it rock that narrows in steps to a crooked root. COLOR.r 1 on top, COLOR.g the depth.</summary>
    public static ArrayMesh Lump(int seed)
    {
        const int A = 30; var r = new Rng((uint)seed * 97); var n = new Core.Noise((uint)seed * 31); (float q, float y, float top, float deep)[] ring = { (0.40f, 0.05f, 1, 0), (0.78f, 0.03f, 1, 0), (1, 0, 1, 0), (1.01f, -0.05f, 0, 0.06f), (0.93f, -0.17f, 0, 0.24f), (0.76f, -0.32f, 0, 0.45f), (0.55f, -0.50f, 0, 0.68f), (0.26f, -0.66f, 0, 0.9f), (0.02f, -0.74f, 0, 1) };
        var v = new Vector3[A * ring.Length + 1]; var c = new Color[v.Length]; var rim = new float[A]; for (int a = 0; a < A; a++) { float th = a * Num.Tau / A; rim[a] = 0.98f + 0.42f * n.Fbm(MathF.Cos(th) * 1.5f + 3, MathF.Sin(th) * 1.5f, 3) + r.Range(-0.075f, 0.075f); }
        for (int k = 0; k < ring.Length; k++) for (int a = 0; a < A; a++) { var (q, y, top, deep) = ring[k]; float th = a * Num.Tau / A, x = MathF.Cos(th), z = MathF.Sin(th), jag = k < 3 ? 0 : r.Range(-0.09f, 0.09f) + 0.25f * n.Fbm(x * 2.5f + k * 1.7f, z * 2.5f, 2), d = q * rim[a] * (1 + jag); v[k * A + a] = new Vector3(x * d + 0.10f * deep * seed, y + 0.05f * n.Fbm(x * q * 3, z * q * 3 + 9, 3) + (k > 3 ? r.Range(-0.05f, 0.05f) : 0), z * d); c[k * A + a] = new Color(top, deep, 0); }
        v[^1] = new Vector3(0, 0.06f, 0); c[^1] = Colors.Red; var ix = new List<int>(); for (int a = 0; a < A; a++) { ix.Add(v.Length - 1); ix.Add(a); ix.Add((a + 1) % A); } for (int k = 0; k + 1 < ring.Length; k++) for (int a = 0; a < A; a++) { int b = (a + 1) % A, o = k * A, p = o + A; ix.Add(o + a); ix.Add(p + a); ix.Add(p + b); ix.Add(o + a); ix.Add(p + b); ix.Add(o + b); }
        /* every side of its own, so that the rock has edges */ var V = new Vector3[ix.Count]; var N = new Vector3[ix.Count]; var C = new Color[ix.Count]; var I = new int[ix.Count]; for (int t = 0; t < ix.Count; t += 3) { var f = (v[ix[t + 2]] - v[ix[t]]).Cross(v[ix[t + 1]] - v[ix[t]]).Normalized(); for (int k = 0; k < 3; k++) { V[t + k] = v[ix[t + k]]; C[t + k] = c[ix[t + k]]; N[t + k] = f; I[t + k] = t + k; } }
        var m = new ArrayMesh(); m.Surface(Mesh.PrimitiveType.Triangles, IslesView.Pack(V, N, C, I)); return m;
    }
    static ImageTexture Dot(int r, int g, int b, int a) => ImageTexture.CreateFromImage(Image.CreateFromData(1, 1, false, Image.Format.Rgba8, new[] { (byte)r, (byte)g, (byte)b, (byte)a }));
    /// <summary>On any thread: which point of the picture belongs to which piece.</summary>
    public void Lay(Isle o)
    {
        if (o.Bites is not { } b) return; int n = Math.Clamp((int)(2 * o.Half / (b.Wide / 5)), 48, 256); var s = new Sheet { Of = o, N = n, Piece = new ushort[n * n], Px = new byte[2 * n * n], Since = new float[b.X.Count] }; s.Land = new byte[n * n]; var kind = new byte[4 * n * n]; Array.Fill(s.Since, -1f);
        for (int j = 0; j < n; j++) for (int i = 0; i < n; i++) { int k = b.At(((i + 0.5f) / n - 0.5f) * 2 * o.Half, ((j + 0.5f) / n - 0.5f) * 2 * o.Half), q = j * n + i; s.Land[q] = (byte)(255 * Num.Clamp01(0.5f + o.Inland(((i + 0.5f) / n - 0.5f) * 2 * o.Half, ((j + 0.5f) / n - 0.5f) * 2 * o.Half) / (4 * o.Half / n))); s.Piece[q] = k < 0 ? ushort.MaxValue : (ushort)k; if (k >= 0 && b.What[k] != Ground.Fields) kind[4 * q + (int)b.What[k] - 1] = 255; }
        s.Is = Image.CreateFromData(n, n, false, Image.Format.Rgba8, kind); ready[o] = s;
    }
    public ShaderMaterial Dress(Isle o)
    {
        var m = new ShaderMaterial { Shader = shader }; if (!ready.TryRemove(o, out var s)) { Lay(o); ready.TryRemove(o, out s); } s.Pic = Image.CreateFromData(s.N, s.N, false, Image.Format.Rg8, s.Px); s.Gone = ImageTexture.CreateFromImage(s.Pic); sheets.Add(s); Look(s, true); Paint(s);
        m.SetShaderParameter(Names.Of("ground_is"), s.Kind = ImageTexture.CreateFromImage(s.Is)); m.SetShaderParameter(Names.Of("bitten"), s.Gone); m.SetShaderParameter(Names.Of("land_half"), o.Half); s.Is = null; s.Dry = ImageTexture.CreateFromImage(Image.CreateFromData(s.N, s.N, false, Image.Format.R8, s.Land)); s.Land = null; return m;
    }
    void Look(Sheet s, bool old) { var b = s.Of.Bites; for (int k = 0; k < s.Since.Length; k++) if (!b.There(k)) { if (s.Since[k] < 0) { s.Since[k] = old ? -1000 + 1e6f : world.Time; if (!old) s.Hot = world.Time; } } else s.Since[k] = -1; s.Shown = b.Left; }
    void Paint(Sheet s)
    {
        Span<byte> gone = stackalloc byte[s.Since.Length], hot = stackalloc byte[s.Since.Length]; for (int k = 0; k < gone.Length; k++) { float t = s.Since[k]; if (t < 0) continue; if (t > 9e5f) { gone[k] = 255; continue; } float age = world.Time - t; gone[k] = (byte)(255 * Num.Clamp01(0.35f + age / 0.8f)); hot[k] = (byte)(255 * MathF.Exp(-age / 7) * (0.4f + 0.6f * Num.Clamp01(age / 0.7f))); /* dark cracks first, then the glow: the whole piece flashed white */ }
        for (int q = 0; q < s.Piece.Length; q++) { int k = s.Piece[q]; if (k == ushort.MaxValue) continue; s.Px[2 * q] = gone[k]; s.Px[2 * q + 1] = hot[k]; }
        s.Pic.SetData(s.N, s.N, false, Image.Format.Rg8, s.Px); s.Gone.Update(s.Pic);
    }
    /// <summary>Somebody bit a piece off: a rock of its kind for the way into the mouth.</summary>
    public MeshInstance3D Bitten(int food, Monster by, List<MeshInstance3D> busy)
    {
        Sheet land = null; foreach (var s in sheets) { var l = s.Of.Bites.Food; if (l.Count > 0 && food >= l[0] && food <= l[^1]) { s.By = by; land = s; break; } } var f = world.Food; var what = Bites.Of(f.Kind[food]); var at = new Vector3(f.X[food], f.Y[food], f.Z[food]);
        int slot = Array.FindIndex(broke, t => world.Time - t > 0.35f || world.Time < t); if (slot >= 0) { broke[slot] = world.Time; Broke?.Invoke(at, f.Size[food], what); }
        var n = loose[next++ % loose.Length]; if (busy.Contains(n)) return null; if (land != null) { var m = (ShaderMaterial)n.MaterialOverride; m.SetShaderParameter(Names.Of("ground_is"), land.Kind); m.SetShaderParameter(Names.Of("dry"), land.Dry); m.SetShaderParameter(Names.Of("land_half"), land.Of.Half); m.SetShaderParameter(Names.Of("of_land"), new Vector2(land.Of.X, land.Of.Z)); m.SetShaderParameter(Names.Of("from"), new Vector4(at.X, at.Z, 1.05f * f.Size[food], 0)); }
        n.Transform = new Transform3D(Basis.FromScale(Vector3.One * 1.05f * f.Size[food]), at); n.Visible = true; return n;
    }
    /// <param name="fell">a forest or a city that went down with its ground (its food, who ate it)</param>
    /// <param name="stands">is the land of this food still drawn where it lies?</param>
    public void Follow(float dt, Action<int, Monster> fell, Func<int, bool> stands)
    {
        if (first && !EmptyGuard.Loading) { first = false; loose[0].Visible = false; } clock -= dt; int turn = -1; if (clock <= 0 && sheets.Count > 0) { clock = 0.03f; for (int k = 1; k <= sheets.Count && turn < 0; k++) if (sheets[(at + k) % sheets.Count].Hot >= 0) turn = at = (at + k) % sheets.Count; } /* one land in a picture: five at once took 45 ms */ for (int n = 0; n < sheets.Count; n++)
        {
            var s = sheets[n];
            if (!isles.There(s.Of.Food) && !stands(s.Of.Food)) { s.Shown = s.Of.Bites.Left; s.Hot = -1; continue; }   /* swallowed whole: it flies as it was */
            if (s.Of.Bites.Left != s.Shown) { Look(s, false); foreach (int k in s.Of.Patches) if (isles.Patches[k].Food is >= 0 and var p && !isles.There(p)) fell(p, s.By); }
            if (n == turn && s.Hot >= 0) { long t0 = System.Diagnostics.Stopwatch.GetTimestamp(); Paint(s); Longest = Math.Max(Longest, System.Diagnostics.Stopwatch.GetElapsedTime(t0).TotalMilliseconds); if (world.Time - s.Hot > 40) { for (int k = 0; k < s.Since.Length; k++) if (s.Since[k] >= 0) s.Since[k] = 1e6f; Paint(s); s.Hot = -1; } }
        }
    }
    /// <summary>For the check: how much of the picture of all lands is missing.</summary>
    public (int gone, int all) Missing() { int g = 0, n = 0; foreach (var s in sheets) for (int q = 0; q < s.Piece.Length; q++) if (s.Piece[q] != ushort.MaxValue) { n++; if (s.Px[2 * q] > 127) g++; } return (g, n); }
}
