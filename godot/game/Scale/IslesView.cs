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
    static void Lift(Node3D n) { if (n is MeshInstance3D m) m.SetInstanceShaderParameter(Names.Of("lifted"), 1f); foreach (var c in n.GetChildren()) if (c is MeshInstance3D k) k.SetInstanceShaderParameter(Names.Of("lifted"), 1f); }
    public IslesView() { }
    public IslesView(World w) { world = w; isles = w.Isles; }

    /// <summary>From this radius on the next sea is made: long before the eye reaches it (it begins at 55 km; a hero this big sees about 45 km, and at 55 the haze has swallowed everything).</summary>
    public const float Ahead = 230; const float PerPicture = 1.5f;   // milliseconds a picture for handing it to the card
    readonly System.Collections.Concurrent.ConcurrentQueue<Action> waiting = new(); System.Threading.Tasks.Task making; readonly System.Collections.Concurrent.ConcurrentQueue<(int i, Godot.Collections.Array a, float top)> made = new(); int due; Shader shader; ArrayMesh islet, islet2, islet3; BoxMesh block; SkiesView skies; public SkiesView Skies => skies; bool loose; float swallowed = -1; Monster by;
    /// <summary>What is left to do for the next sea; -1 not begun.</summary>
    public double MostMs { get; private set; }
    public int Left => making == null ? -1 : due + waiting.Count + (making.IsCompleted ? 0 : 1);

    public override void _Ready()
    {
        Deck.Off = false; Ball.Again();         shader = GD.Load<Shader>("res://shaders/scale/isle.gdshader"); block = new BoxMesh { Size = Vector3.One }; block.Material = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/scale/block.gdshader") }; islet = Islet(); islet.SurfaceSetMaterial(0, Small(shader, 1)); islet2 = Islet(); islet2.SurfaceSetMaterial(0, Small(shader, Core.Isles.U2 / Core.Isles.U)); islet3 = Islet(); islet3.SurfaceSetMaterial(0, Small(shader, Core.Isles.U3 / Core.Isles.U)); if (isles.Skies != null) AddChild(skies = new SkiesView(world));
        var all = isles.All; int n = all.FindIndex(o => o.Unit > 1); if (n < 0) n = all.Count; var arrays = new Godot.Collections.Array[n]; var top = new float[n]; Parallel.For(0, n, i => arrays[i] = Land(all[i], out top[i])); for (int i = 0; i < n; i++) Isle(i, arrays[i], top[i]);
        foreach (var q in Squares(1, 12000)) Sector(q);
        ships = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = Hull(), InstanceCount = isles.Ships.Length }; var fleet = new MultiMeshInstance3D { Multimesh = ships, CustomAabb = new Aabb(new Vector3(-5e4f, -100, -5e4f), new Vector3(1e5f, 400, 1e5f)) }; AddChild(fleet); for (int i = 0; i < isles.Ships.Length; i++) if (isles.Ships[i].Food >= 0) small[isles.Ships[i].Food] = (fleet, i); Sail();
    }
    /// <summary>A thing is left out where it would be smaller than about three points of the picture.</summary>
    T Seen<T>(T n, float size) where T : GeometryInstance3D { n.VisibilityRangeEnd = 320 * size; n.ExtraCullMargin = MathF.Min(16000, 20 * size) /* it is drawn lower than its box says (Look/Ball.cs) */; if (loose) RenderingServer.InstanceSetIgnoreCulling(n.GetInstance(), true); return n; }
    /// <summary>From some kilometres up a land stands far from where the engine believes (the shaders put it on the ball), farther than a margin can make good: from then on that is no judge of what is in the picture.</summary>
    void Loose() { if (loose) return; loose = true; foreach (var n in FindChildren("*", "GeometryInstance3D", true, false)) RenderingServer.InstanceSetIgnoreCulling(((GeometryInstance3D)n).GetInstance(), true); }
    void Isle(int i, Godot.Collections.Array a, float top)
    {
        var o = isles.All[i]; var m = new ArrayMesh(); m.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, a, null, rougher.TryRemove(o, out var l) ? l : null); var mat = new ShaderMaterial { Shader = shader }; mat.SetShaderParameter(Names.Of("rise"), MathF.Max(40, top)); mat.SetShaderParameter(Names.Of("unit"), o.Unit); mat.SetShaderParameter(Names.Of("home_at"), new Vector2(o.X, o.Z)); if (o.Unit == 1) CoastTables.Of(isles.Coasts).Give(mat); m.SurfaceSetMaterial(0, mat);
        var n = Seen(new MeshInstance3D { Mesh = m, Position = new Vector3(o.X, 0, o.Z) }, o.R0); if (o.Food >= 0) { if (!isles.There(o.Food)) return; land[o.Food] = n; } if (Main.Arg("noplants") == null) IsleTrees.Grow(o, n); AddChild(n);
        if (o.Blocks.Count > 0)
        {
            var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, Mesh = block, InstanceCount = o.Blocks.Count }; var town = Seen(new MultiMeshInstance3D { Multimesh = mm }, 200); n.AddChild(town);
            for (int k = 0; k < o.Blocks.Count; k++) { var b = o.Blocks[k]; mm.SetInstanceTransform(k, new Transform3D(Basis.FromScale(new Vector3(b.W, b.Tall, b.D)), new Vector3(b.X - o.X, b.Y + b.Tall / 2, b.Z - o.Z))); mm.SetInstanceColor(k, Paint(k * 7 + i * 131)); if (b.Food >= 0) small[b.Food] = (town, k); }
        }
        if (o.Patches.Count == 0) return; waiting.Enqueue(() => Forests(o, n)); foreach (int k in o.Patches) if (isles.Patches[k].City) waiting.Enqueue(() => City(o, n, k));   // one thing at a time: a whole land at once took 7 ms
    }
    void Forests(Isle o, Node3D n)
    {
        /* forests: low domes of trees; cities: a crowd of blocks, all of one patch are one thing */
        var woods = new List<int>(); foreach (int k in o.Patches) if (!isles.Patches[k].City) woods.Add(k); var wm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = Woods(), InstanceCount = woods.Count }; var wn = Seen(new MultiMeshInstance3D { Multimesh = wm }, 117 * o.Unit); n.AddChild(wn);
        for (int k = 0; k < woods.Count; k++) { var q = isles.Patches[woods[k]]; if (!isles.There(q.Food)) { wm.SetInstanceTransform(k, new Transform3D(Basis.FromScale(Vector3.One * 1e-4f), Vector3.Down * 500)); continue; } wm.SetInstanceTransform(k, new Transform3D(new Basis(Vector3.Up, woods[k] * 1.7f).Scaled(Vector3.One * q.Size), new Vector3(q.X - o.X, q.Y, q.Z - o.Z))); if (q.Food >= 0) small[q.Food] = (wn, k); }
    }
    void City(Isle o, Node3D n, int k)
    {
            var q = isles.Patches[k]; if (!isles.There(q.Food)) return; const int N = 120; var cm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, Mesh = block, InstanceCount = N }; var cn = Seen(new MultiMeshInstance3D { Multimesh = cm, Position = new Vector3(q.X - o.X, q.Y, q.Z - o.Z) }, 0.6f * q.Size); n.AddChild(cn); var r = new Rng((uint)k * 91 + 7);
            for (int j = 0; j < N; j++) { float th = j * 2.39996f, d = MathF.Sqrt((j + 0.5f) / N) * 0.92f, mid = 1 - d, w = q.Size * r.Range(0.05f, 0.085f), h = q.Size * (0.02f + 0.2f * mid * mid * r.Range(0.3f, 1)); var at = new Vector3(MathF.Cos(th) * d * q.Size, 0, MathF.Sin(th) * d * q.Size); at.Y = world.Island.HeightAt(q.X + at.X, q.Z + at.Z) - q.Y; cm.SetInstanceTransform(j, new Transform3D(Basis.FromScale(new Vector3(w, h + 0.03f * q.Size, w)), at + Vector3.Up * h * 0.5f)); cm.SetInstanceColor(j, Paint(j * 7 + k * 131)); }
            if (q.Food >= 0) land[q.Food] = cn;
    }
    static Color Paint(int i) { uint h = (uint)i * 2654435761; return Color.FromHsv(0.05f + (h >> 8 & 255) / 2600f, 0.05f + (h >> 16 & 255) / 1700f, 0.42f + (h >> 24 & 255) / 700f); }
    /* islets in squares, so that what is out of sight costs nothing */
    IEnumerable<(Vector3 mid, List<int> of)> Squares(float unit, float side)
    {
        var s = new Dictionary<(int, int), List<int>>(); for (int i = 0; i < isles.Islets.Count; i++) { var q = isles.Islets[i]; if (MathF.Abs(q.Unit / unit - 1) > 0.01f) continue; var key = ((int)MathF.Floor(q.X / side), (int)MathF.Floor(q.Z / side)); if (!s.TryGetValue(key, out var l)) s[key] = l = new(); l.Add(i); }
        foreach (var (k, l) in s) yield return (new Vector3((k.Item1 + 0.5f) * side, 0, (k.Item2 + 0.5f) * side), l);
    }
    void Sector((Vector3 mid, List<int> of) s)
    {
        float big = 0; foreach (int i in s.of) big = MathF.Max(big, isles.Islets[i].Size); var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = isles.Islets[s.of[0]].Unit > 100 ? islet3 : isles.Islets[s.of[0]].Unit > 1 ? islet2 : islet, InstanceCount = s.of.Count }; var part = Seen(new MultiMeshInstance3D { Multimesh = mm, Position = s.mid }, big);
        for (int k = 0; k < s.of.Count; k++) { var q = isles.Islets[s.of[k]]; bool there = isles.There(q.Food); mm.SetInstanceTransform(k, new Transform3D(new Basis(Vector3.Up, Core.Isles.IsletYaw(s.of[k])).Scaled(Vector3.One * (there ? q.Size : 1e-4f)), new Vector3(q.X, there ? 0 : -500, q.Z) - s.mid)); if (q.Food >= 0 && there) small[q.Food] = (part, k); }
        AddChild(part);
    }
    /// <summary>The next sea: shapes on other threads, then a little of it to the card in every picture.</summary>
    void Prepare(float r)
    {
        if (making == null)
        {
            if (r < Ahead) return; var all = isles.All; int n = all.FindIndex(o => o.Unit > 1); if (n < 0) { making = System.Threading.Tasks.Task.CompletedTask; return; } due = all.Count - n;
            making = System.Threading.Tasks.Task.Run(() => { foreach (float u in new[] { Core.Isles.U2 / Core.Isles.U, Core.Isles.U3 / Core.Isles.U }) foreach (var q in Squares(u, 12000 * u)) waiting.Enqueue(() => Sector(q)); for (int i = n; i < all.Count; i++) { var a = Land(all[i], out float top); made.Enqueue((i, a, top)); } });
        }
        if (Left <= 0) return; long t0 = System.Diagnostics.Stopwatch.GetTimestamp();
        while (System.Diagnostics.Stopwatch.GetElapsedTime(t0).TotalMilliseconds < PerPicture) { if (made.TryDequeue(out var m)) { Isle(m.i, m.a, m.top); due--; } else if (waiting.TryDequeue(out var f)) f(); else break; }
        MostMs = Math.Max(MostMs, System.Diagnostics.Stopwatch.GetElapsedTime(t0).TotalMilliseconds);
    }
    static readonly System.Collections.Concurrent.ConcurrentDictionary<Isle, Godot.Collections.Dictionary> rougher = new();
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
    ShaderMaterial Small(Shader s, float unit) { var m = new ShaderMaterial { Shader = s }; if (unit == 1) CoastTables.Of(isles.Coasts).Give(m); m.SetShaderParameter(Names.Of("rise"), 70f * unit); m.SetShaderParameter(Names.Of("unit"), unit); return m; }

    // ------------------------------------------------------------------ each picture
    void Sail() { for (int i = 0; i < isles.Ships.Length; i++) { var s = isles.Ships[i]; if (!isles.There(s.Food)) continue; var (x, z, yaw) = isles.ShipAt(i, world.Time); ships.SetInstanceTransform(i, new Transform3D(new Basis(Vector3.Up, yaw).Scaled(Vector3.One * s.Length), Ball.Of(new Vector3(x, 0, z)))); } }
    /// <summary>Call before World.Events is cleared.</summary>
    public void Apply(List<SimEvent> events)
    {
        skies?.Apply(events); foreach (var e in events)
        {
            if (isles.Skies != null && e.Kind == EventKind.Eat && isles.Skies.Of(e.Target) == 0) { swallowed = 0; by = world.Monsters[e.Actor]; continue; }   // the Earth
            if (e.Kind is not (EventKind.Eat or EventKind.Crush) || e.Target < 0 || world.Food.Kind[e.Target] < 16) continue; var to = world.Monsters[e.Actor];
            if (e.Target == isles.Home) { HomeTaken?.Invoke(); foreach (var n in OfHome) { Lift(n); flying.Add(new Fly { Node = n, From = n.GlobalTransform, To = to, Size = e.Size }); } }
            else if (land.Remove(e.Target, out var n)) { Lift(n); flying.Add(new Fly { Node = n, From = n.GlobalTransform, To = to, Size = e.Size }); }
            else if (small.Remove(e.Target, out var s)) { flying.Add(new Fly { Of = s.node, Slot = s.slot, From = s.node.GlobalTransform * s.node.Multimesh.GetInstanceTransform(s.slot), To = to, Size = e.Size }); }
        }
    }
    /// <summary>The Earth has been swallowed: no sea, no land.</summary>
    public bool Gone { get; private set; }
    bool homeOff; bool shade = true;
    /// <summary>The islands stand a kilometre away: their shadows are worked out only for a hero whose shadows reach that far.</summary>
    void Shade(bool on) { if (on == shade) return; shade = on; foreach (var n in FindChildren("*", "GeometryInstance3D", true, false)) ((GeometryInstance3D)n).CastShadow = on ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off; }
    /// <param name="ahead">false: nothing of the next sea is made in this call (tests that play on without drawing)</param>
    public void Follow(float dt, bool ahead = true)
    {
        float hero = 0; foreach (var m in world.Monsters) if (m.IsPlayer) hero = m.R; Shade(hero > 30);
        if (ahead) { float r = 0; foreach (var m in world.Monsters) if (m.Alive) r = MathF.Max(r, m.R); Prepare(r); }
        if (!isles.HomeThere && !homeOff && isles.Open) { homeOff = true; if (!flying.Exists(f => OfHome.Contains(f.Node))) { HomeTaken?.Invoke(); foreach (var n in OfHome) n.Visible = false; } }
        if (hero > 2000) Loose();
        if (skies != null) { skies.Follow(hero, dt); if (swallowed >= 0) { swallowed += dt / 1.1f; Ball.Swallow(swallowed, new Vector2(by.X, by.Z)); if (swallowed >= 1) { swallowed = -1; Gone = Deck.Off = true; foreach (var c in GetChildren()) if (c != skies && c is Node3D q) q.Visible = false; } } }
        if (isles.Ships.Length > 0 && !Gone) Sail();
        for (int i = flying.Count - 1; i >= 0; i--)
        {
            var f = flying[i]; f.T += dt / 0.9f; float k = Num.Clamp01(f.T), up = k * k * (3 - 2 * k); var mouth = new Vector3(f.To.X + MathF.Sin(f.To.Yaw) * 0.7f * f.To.R, f.To.Y + 1.7f * f.To.R, f.To.Z + MathF.Cos(f.To.Yaw) * 0.7f * f.To.R);
            var at = f.From.Origin.Lerp(mouth, up) + Vector3.Up * MathF.Sin(k * MathF.PI) * 0.25f * f.Size; float s = MathF.Max(1e-5f, 1 - up * up); var t = new Transform3D(f.From.Basis.Scaled(Vector3.One * s), at);
            if (f.Node != null) f.Node.GlobalTransform = t; else { t.Origin -= f.Of.GlobalPosition; f.Of.Multimesh.SetInstanceTransform(f.Slot, t); }
            if (k < 1) continue; if (f.Node != null) f.Node.Visible = false; flying.RemoveAt(i);
        }
    }

    // ------------------------------------------------------------------ shapes
    static Godot.Collections.Array Land(Isle o, out float top)
    {
        rougher[o] = Rougher(o);
        int w = o.N; var v = new Vector3[w * w]; var nn = new Vector3[w * w]; var c = new Color[w * w]; var ix = new List<int>(w * w * 6); top = 0; float H(int i, int j) => o.H[Math.Clamp(j, 0, w - 1) * w + Math.Clamp(i, 0, w - 1)];
        for (int j = 0; j < w; j++) for (int i = 0; i < w; i++) { float x = -o.Half + i * o.Cell, z = -o.Half + j * o.Cell, h = H(i, j); int k = j * w + i; top = MathF.Max(top, h); v[k] = new Vector3(x, h, z); nn[k] = new Vector3(H(i - 1, j) - H(i + 1, j), 2 * o.Cell, H(i, j - 1) - H(i, j + 1)).Normalized(); c[k] = new Color(Num.Clamp01(o.Inland(x, z) / (100 * o.Unit)), o.Town && h is > 2 and < 14 ? 1 : 0, 0); }
        for (int j = 0; j + 1 < w; j++) for (int i = 0; i + 1 < w; i++) { int a = j * w + i; if (MathF.Max(MathF.Max(v[a].Y, v[a + 1].Y), MathF.Max(v[a + w].Y, v[a + w + 1].Y)) < -60 * MathF.Sqrt(o.Unit)) continue; ix.Add(a); ix.Add(a + 1); ix.Add(a + w); ix.Add(a + 1); ix.Add(a + w + 1); ix.Add(a + w); }
        return Pack(v, nn, c, ix.ToArray());
    }
    /// <summary>One islet of size 1, turned and scaled for all: the dome of Isles.IsletAt.</summary>
    static ArrayMesh Islet()
    {
        const int A = 28, R = 9; var v = new Vector3[A * R + 1]; var nn = new Vector3[v.Length]; var c = new Color[v.Length]; var ix = new List<int>(); var n = new Core.Noise(5);
        for (int r = 0; r < R; r++) for (int a = 0; a < A; a++) { float th = a * Num.Tau / A, q = (r + 1) * 1.35f / R, cs = MathF.Cos(th), sn = MathF.Sin(th), wob = Isles.IsletRim(cs, sn), h = Isles.IsletAt(q) * (q < 1 ? 0.8f + 0.9f * (0.5f + 0.5f * n.Fbm(cs * q * 3 + 4, sn * q * 3, 3)) : 1); v[r * A + a] = new Vector3(cs * q * wob, h, sn * q * wob); c[r * A + a] = new Color(Num.Clamp01((1 - q) * 1.6f), 0, 0); }
        v[A * R] = new Vector3(0, 0.27f, 0); c[A * R] = Colors.Red; for (int a = 0; a < A; a++) { ix.Add(A * R); ix.Add(a); ix.Add((a + 1) % A); } for (int r = 0; r + 1 < R; r++) for (int a = 0; a < A; a++) { int b = (a + 1) % A, o = r * A, p = o + A; ix.Add(o + a); ix.Add(p + a); ix.Add(p + b); ix.Add(o + a); ix.Add(p + b); ix.Add(o + b); }
        for (int t = 0; t < ix.Count; t += 3) { var f = (v[ix[t + 2]] - v[ix[t]]).Cross(v[ix[t + 1]] - v[ix[t]]); for (int k = 0; k < 3; k++) nn[ix[t + k]] += f; } for (int i = 0; i < nn.Length; i++) nn[i] = nn[i].Normalized();
        var m = new ArrayMesh(); m.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, Pack(v, nn, c, ix.ToArray())); return m;
    }
    ArrayMesh woods;
    /// <summary>A forest of size 1 seen from kilometres up: a rough dark carpet.</summary>
    ArrayMesh Woods()
    {
        if (woods != null) return woods; const int A = 20, R = 6; var v = new Vector3[A * R + 1]; var nn = new Vector3[v.Length]; var ix = new List<int>(); var n = new Core.Noise(9); v[A * R] = new Vector3(0, 0.055f, 0);
        for (int r = 0; r < R; r++) for (int a = 0; a < A; a++) { float th = a * Num.Tau / A, q = (r + 1f) / R, cs = MathF.Cos(th), sn = MathF.Sin(th), wob = 1 + 0.3f * n.Fbm(cs * 1.6f, sn * 1.6f, 3); v[r * A + a] = new Vector3(cs * q * wob, r == R - 1 ? -0.12f : 0.045f + 0.03f * n.Fbm(cs * q * 5, sn * q * 5, 2), sn * q * wob); }
        for (int a = 0; a < A; a++) { ix.Add(A * R); ix.Add(a); ix.Add((a + 1) % A); } for (int r = 0; r + 1 < R; r++) for (int a = 0; a < A; a++) { int b = (a + 1) % A, o = r * A, p = o + A; ix.Add(o + a); ix.Add(p + a); ix.Add(p + b); ix.Add(o + a); ix.Add(p + b); ix.Add(o + b); }
        for (int t = 0; t < ix.Count; t += 3) { var f = (v[ix[t + 2]] - v[ix[t]]).Cross(v[ix[t + 1]] - v[ix[t]]); for (int k = 0; k < 3; k++) nn[ix[t + k]] += f; } for (int i = 0; i < nn.Length; i++) nn[i] = nn[i].Normalized();
        var white = new Color[v.Length]; Array.Fill(white, Colors.White); woods = new ArrayMesh(); woods.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, Pack(v, nn, white, ix.ToArray())); woods.SurfaceSetMaterial(0, Plain(new Vector3(0.0035f, 0.0078f, 0.0023f), 1)); return woods;
    }
    /// <summary>A freighter of length 1, bow towards +Z.</summary>
    static ArrayMesh Hull()
    {
        var st = new SurfaceTool(); st.Begin(Mesh.PrimitiveType.Triangles); void Box(float x, float y, float z, float w, float h, float d, Color c, float bow = 1) { Vector3 P(int i) { float sx = (i & 1) == 0 ? -1 : 1, sy = (i & 2) == 0 ? 0 : 1, sz = (i & 4) == 0 ? -1 : 1; return new Vector3(x + sx * w / 2 * (sz > 0 ? bow : 1), y + sy * h, z + sz * d / 2); } int[] f = { 0, 2, 3, 1, 4, 5, 7, 6, 0, 4, 6, 2, 1, 3, 7, 5, 2, 6, 7, 3 }; for (int q = 0; q < f.Length; q += 4) { var n = (P(f[q + 2]) - P(f[q])).Cross(P(f[q + 1]) - P(f[q])).Normalized(); foreach (int k in new[] { 0, 1, 2, 0, 2, 3 }) { st.SetColor(c); st.SetNormal(n); st.AddVertex(P(f[q + k])); } } }
        var red = new Color(0.32f, 0.09f, 0.07f); Box(0, -0.02f, -0.06f, 0.15f, 0.07f, 0.8f, red); Box(0, -0.02f, 0.42f, 0.15f, 0.08f, 0.16f, red, 0.12f); Box(0, 0.05f, -0.38f, 0.13f, 0.1f, 0.09f, new Color(0.8f, 0.8f, 0.77f)); Color[] cs = { new(0.16f, 0.27f, 0.42f), new(0.55f, 0.24f, 0.1f), new(0.2f, 0.36f, 0.24f), new(0.5f, 0.45f, 0.36f) }; for (int i = 0; i < 8; i++) Box(0, 0.05f, -0.27f + i * 0.082f, 0.135f, 0.03f + 0.014f * (i * 5 % 3), 0.074f, cs[i * 3 % 4]);
        var m = st.Commit(); m.SurfaceSetMaterial(0, Plain(Vector3.One, 0.7f)); return m;
    }
    static ShaderMaterial Plain(Vector3 tint, float rough) { var m = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/scale/plain.gdshader") }; m.SetShaderParameter(Names.Of("tint"), tint); m.SetShaderParameter(Names.Of("rough"), rough); return m; }
    static Godot.Collections.Array Pack(Vector3[] v, Vector3[] n, Color[] c, int[] ix) { var arr = new Godot.Collections.Array(); arr.Resize((int)Mesh.ArrayType.Max); arr[(int)Mesh.ArrayType.Vertex] = v; arr[(int)Mesh.ArrayType.Normal] = n; arr[(int)Mesh.ArrayType.Color] = c; arr[(int)Mesh.ArrayType.Index] = ix; return arr; }
}
