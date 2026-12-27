using System;
using System.Threading.Tasks;
using Deepmaw.Core;
using Godot;

namespace Deepmaw;

/// <summary>Draws the sea: rings round the camera, fine near it and wide at the horizon, moved by shaders/sea/sea.gdshader.</summary>
public partial class SeaView : MeshInstance3D
{
    readonly Island island; readonly Core.Sea sea; ShaderMaterial mat; SeaWake wake;
    public SeaView() { }
    public SeaView(Island i, Core.Sea s) { island = i; sea = s; }
    public override void _Ready()
    {
        mat = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/sea/sea.gdshader") }; Knit(); for (int k = 0; k < Wedges; k++) AddChild(wedge[k] = new MeshInstance3D { Mesh = nets[net][k], CastShadow = ShadowCastingSetting.Off, ExtraCullMargin = 100, MaterialOverride = mat }); foreach (var q in wedge) RenderingServer.InstanceSetIgnoreCulling(q.GetInstance(), true); /* Cull() decides */
        const int S = 1024; var b = new float[S * S]; float h = island.Half; Parallel.For(0, S, j => { for (int i = 0; i < S; i++) b[j * S + i] = island.Inland(-h + (i + 0.5f) * 2 * h / S, -h + (j + 0.5f) * 2 * h / S); });
        var bytes = new byte[b.Length * 4]; Buffer.BlockCopy(b, 0, bytes, 0, bytes.Length); mat.SetShaderParameter(Names.Of("coast"), ImageTexture.CreateFromImage(Image.CreateFromData(S, S, false, Image.Format.Rf, bytes))); mat.SetShaderParameter(Names.Of("half_size"), h);
        wake = new SeaWake(); mat.SetShaderParameter(Names.Of("wake"), wake.Texture); mat.SetShaderParameter(Names.Of("ripples"), SeaTiles.Ripples()); mat.SetShaderParameter(Names.Of("film_a"), SeaSpectrum.A()); mat.SetShaderParameter(Names.Of("film_b"), SeaSpectrum.B()); if (Main.Arg("oldripples") != null) mat.SetShaderParameter(Names.Of("spectrum"), false); if (Main.Arg("shot") != null) GD.Print("READY " + SeaSpectrum.Told); mat.SetShaderParameter(Names.Of("foam_tile"), SeaTiles.Foam());
        if (island.Beyond is { } far) { others = CoastTables.Of(far.Coasts); others.Give(mat); } AddChild(bed = Bed()); Waves(); Quality.Changed += Mirror; Mirror();
    }
    /// <summary>Whether the sea mirrors the shore too is a matter of the graphics level; a value, no other shader.</summary>
    /// <summary>Low has a net of its own with 60 % of the triangles: every one of them is moved by the waves, and it was a quarter of all triangles there.</summary>
    static bool Coarse => Main.Arg("seanet") is string n ? n == "low" : Quality.Now.Road == 0; bool coarse;
    void Mirror() { if (coarse != Coarse) { Knit(); for (int k = 0; k < Wedges; k++) wedge[k].Mesh = nets[net][k]; } mat.SetShaderParameter(Names.Of("film_rich"), Quality.Now.Road > 0 /* not on Low */); Mirrors(); }
    void Mirrors() => mat.SetShaderParameter(Names.Of("mirror_steps"), Main.Arg("mirror") is string n ? int.Parse(n) : Quality.Now.SeaMirror);
    public override void _ExitTree() => Quality.Changed -= Mirror;
    CoastTables others;
    const int Wedges = 8; readonly MeshInstance3D[] wedge = new MeshInstance3D[Wedges];
    /// <summary>Hides the wedges of the circle that lie wholly outside the picture. The engine cannot do that: every wedge begins under the lens, so its box always touches the view.</summary>
    void Cull(Vector3 eye)
    {
        var cam = GetViewport()?.GetCamera3D(); if (cam == null) return; var to = -cam.GlobalBasis.Z; var size = GetViewport().GetVisibleRect().Size; float wide = size.Y > 0 ? size.X / size.Y : 1.78f, open = MathF.Atan(MathF.Tan(cam.Fov * MathF.PI / 360) * MathF.Sqrt(1 + wide * wide)) + 0.2f, limit = MathF.Cos(MathF.Min(open, 3)), h = eye.Y, step = MathF.Max(0.3f, MathF.Abs(h));
        for (int k = 0; k < Wedges; k++)
        {
            bool seen = false; for (int i = 0; i <= 4 && !seen; i++) { float th = (k + i * 0.25f) * Num.Tau / Wedges, c = MathF.Cos(th), s = MathF.Sin(th); for (float d = 0.1f * step; d < 130000 && !seen; d *= 1.7f) seen = (c * d * to.X - h * to.Y + s * d * to.Z) > limit * MathF.Sqrt(d * d + h * h); }
            if (wedge[k].Visible != seen) wedge[k].Visible = seen;
        }
    }
    float least; /// <summary>Islands below this radius have no breakers any more.</summary>
    public void Least(float r) { if (r == least) return; least = r; mat.SetShaderParameter(Names.Of("isle_least"), r); }
    /// <summary>The island is gone (core/Scale): no coast, no breakers.</summary>
    public void NoCoast() { bed?.Hide(); var i = Image.CreateEmpty(1, 1, false, Image.Format.Rf); i.SetPixel(0, 0, new Color(-1e5f, 0, 0)); mat.SetShaderParameter(Names.Of("coast"), ImageTexture.CreateFromImage(i)); }
    MeshInstance3D bed;
    /// <summary>The sea bed from the straight edge of the first island's ground outwards and down, so that no swimmer sees that edge: square rings, each wider than the one before.</summary>
    MeshInstance3D Bed()
    {
        const int E = 48, Rings = 12, A = 4 * E; var v = new Vector3[A * Rings]; var n = new Vector3[v.Length]; var ix = new int[A * (Rings - 1) * 6]; float H(float x, float z) { float d = MathF.Sqrt(x * x + z * z), o = d - island.CoastAt(MathF.Atan2(z, x)), far = d - island.R0; return -MathF.Min(Core.Island.SeaDepth(Num.Lerp(MathF.Max(0, o), MathF.Max(0, far), Num.Smooth(0, 700, MathF.Max(MathF.Abs(x), MathF.Abs(z)) - island.Half))), 600) - (island.Beyond?.Deeps.Extra(x, z, d) ?? 0); }
        for (int r = 0; r < Rings; r++) for (int a = 0; a < A; a++)
            {
                int side = a / E; float t = (a % E) / (float)E * 2 - 1, h = island.Half - island.Cell + (r == 0 ? 0 : 14 * (MathF.Pow(1.62f, r) - 1)); var (x, z) = side switch { 0 => (t, -1f), 1 => (1f, t), 2 => (-t, 1f), _ => (-1f, -t) }; x *= h; z *= h; v[r * A + a] = new Vector3(x, H(x, z) - (r == 0 ? 0.25f : 0.1f), z); n[r * A + a] = new Vector3(H(x - 4, z) - H(x + 4, z), 8, H(x, z - 4) - H(x, z + 4)).Normalized();
            }
        for (int r = 0, k = 0; r + 1 < Rings; r++) for (int a = 0; a < A; a++) { int b = (a + 1) % A, o = r * A, p = o + A; ix[k++] = o + a; ix[k++] = p + b; ix[k++] = p + a; ix[k++] = o + a; ix[k++] = o + b; ix[k++] = p + b; }
        var arr = new Godot.Collections.Array(); arr.Resize((int)Mesh.ArrayType.Max); arr[(int)Mesh.ArrayType.Vertex] = v; arr[(int)Mesh.ArrayType.Normal] = n; arr[(int)Mesh.ArrayType.Index] = ix; var m = new ArrayMesh(); m.Surface(Mesh.PrimitiveType.Triangles, arr);
        return new MeshInstance3D { Mesh = m, TopLevel = true, CastShadow = ShadowCastingSetting.Off, MaterialOverride = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/sea/bed.gdshader") } };
    }
    float gale = -1; readonly Vector4[] w = new Vector4[Core.Sea.Count]; readonly Vector2[] pt = new Vector2[Core.Sea.Count];
    void Waves() { gale = sea.Gale; for (int i = 0; i < w.Length; i++) { w[i] = new Vector4(sea.Dx[i], sea.Dz[i], sea.K[i], sea.A[i]); pt[i] = new Vector2(sea.W[i], sea.P[i]); } mat.SetShaderParameter(Names.Of("waves"), w); mat.SetShaderParameter(Names.Of("wave_t"), pt); mat.SetShaderParameter(Names.Of("gale"), gale); }
    public void Follow(Vector3 eye, float time) { now = time; if (lastHole > -100 && (time > lastHole + 25 || time < lastHole - 1)) { lastHole = -100; mat.SetShaderParameter(Names.Of("plunged"), false); } if (sea.Gale != gale) Waves(); others?.Look(); if (Ball.Space > 0.02f) foreach (var q in wedge) q.Visible = true; else Cull(eye); { float k = Num.Smooth(0.9f, 1, Ball.Space); /* seen whole, the ball is drawn from its top */ Position = new Vector3(Mathf.Snapped(Num.Lerp(eye.X, Ball.At.X, k), 0.5f), 0, Mathf.Snapped(Num.Lerp(eye.Z, Ball.At.Y, k), 0.5f)); } mat.SetShaderParameter(Names.Of("time"), time); mat.SetShaderParameter(Names.Of("eye_wet"), eye.Y < sea.Height(eye.X, eye.Z, time) + 0.05f); RenderingServer.GlobalShaderParameterSet(Names.Of("sea_time"), time); RenderingServer.GlobalShaderParameterSet(Names.Of("sea_gale"), sea.Gale); /* the wet sand follows the same waves */ }
    /// <summary>The body that stirs the water: foam where it breaks the surface and two arms of a wake; behind it and behind all others churned water. dt 0: time stands still.</summary>
    public void Body(Monster m, System.Collections.Generic.List<Monster> all, float dt) { wake.Begin(m.X, m.Z, m.R, dt); if (all == null) wake.Body(m); else foreach (var o in all) if (o.Alive) wake.Body(o); wake.Arms(dt); wake.End(mat); bool afloat = m.Depth > 0.15f * m.R && !m.Air; float k = afloat ? Num.Clamp01(m.Depth / m.R) : 0; mat.SetShaderParameter(Names.Of("body"), new Vector4(m.X, m.Z, m.R, k)); { var (size, over) = Core.Grain.At(m.R); mat.SetShaderParameter(Names.Of("grain"), new Vector2(size, over)); } mat.SetShaderParameter(Names.Of("body_go"), new Vector3(MathF.Sin(m.Yaw), MathF.Cos(m.Yaw), m.SpeedNow)); Hulls(m, all, dt); Rise(m, all, dt); Reach(m.R); Settle(dt); }
    readonly ArrayMesh[][] nets = new ArrayMesh[3][]; static readonly float[] Fine = { 1, 8, 40 }; int net;
    /// <summary>All nets for the level of quality of now: a wider one on Low, each in three sizes of its fine part.</summary>
    void Knit() { coarse = Coarse; for (int f = 0; f < 3; f++) { nets[f] = new ArrayMesh[Wedges]; for (int k = 0; k < Wedges; k++) nets[f][k] = Rings(k, coarse, Fine[f]); } }
    /// <summary>The fine rings of the sea lie where the hero is: under a giant hundreds of metres from the lens, or his bow wave falls through the net.</summary>
    void Reach(float r) { int want = net switch { 0 => r > 40 ? 1 : 0, 1 => r > 130 ? 2 : r < 34 ? 0 : 1, _ => r < 110 ? 1 : 2 }; if (want == net || nets[want] == null) return; net = want; for (int k = 0; k < Wedges; k++) wedge[k].Mesh = nets[net][k]; }
    /// <summary>What the finer or wider net may show of the waves comes in over three seconds: at R 40 and 130 (300 and 1,000 ft) waves stood up all round him in one picture.</summary>
    float fine = 1; void Settle(float dt) { float to = MathF.Log(Fine[net]), at = MathF.Log(fine); if (to == at) return; fine = MathF.Exp(Mathf.MoveToward(at, to, 0.7f * dt)); if (MathF.Abs(MathF.Log(fine) - to) < 1e-3f) fine = Fine[net]; mat.SetShaderParameter(Names.Of("mesh_fine"), fine); }
    const int Most = 3; readonly Vector4[] hulls = new Vector4[Most], hullsGo = new Vector4[Most]; readonly System.Collections.Generic.Dictionary<int, float> push = new(); bool pushed0;
    /// <summary>The water every swimmer pushes before it and draws after it (hulls in shaders/sea/sea.gdshader): the hero and two more near him. As high as its size and its pace ask, and it takes a while to rise and to run off.</summary>
    void Hulls(Monster hero, System.Collections.Generic.List<Monster> all, float dt)
    {
        int n = 0; Array.Clear(hulls); void Put(Monster o) { bool in_ = o.Alive && !o.Air && o.Depth > 0.6f * o.R && o.R < 20000; float dive = Num.Clamp01(1 - o.Sunk / (1.1f * o.R)), want = in_ ? Num.Smooth(Num.Lerp(0.08f, 0.02f, Num.Smooth(40, 200, o.R)), Num.Lerp(0.75f, 0.38f, Num.Smooth(40, 200, o.R)) /* a giant is slow for his size: by the rule for small ones the sea lay flat beside him */, o.SpeedNow / MathF.Sqrt(9.81f * o.R)) * Num.Clamp01(o.Depth / o.R - 0.4f) * dive : 0, was = push.TryGetValue(o.Id, out float had) ? had : 0, now = was + (want - was) * (1 - MathF.Exp(-dt * 2.2f / MathF.Pow(MathF.Max(1, o.R / 3), 0.35f))); if (now < 0.004f) now = 0; push[o.Id] = now; if (now > 0 && n < Most) { hulls[n] = new Vector4(o.X, o.Z, o.R, now); hullsGo[n++] = new Vector4(MathF.Sin(o.Yaw), MathF.Cos(o.Yaw), 0, 0); } }
        Put(hero); if (all != null) foreach (var o in all) if (o != hero && n < Most) { float dx = o.X - hero.X, dz = o.Z - hero.Z, far = 60 * MathF.Max(hero.R, o.R) + 100; if (dx * dx + dz * dz < far * far) Put(o); }
        if (n == 0 && !pushed0) return; pushed0 = n > 0; mat.SetShaderParameter(Names.Of("hulls"), hulls); mat.SetShaderParameter(Names.Of("hulls_go"), hullsGo); mat.SetShaderParameter(Names.Of("hulls_n"), n);
    }
    Vector3 go; Vector4 rise = new(0, 0, 1, 0), bow; float most;
    /// <summary>A hunter pushes a hill of water before it: the warning one sees from above. Once a picture while it comes.</summary>
    public void Bow(float x, float z, float r, float k, float gx, float gz) { if (k * r > bow.W * bow.Z) { bow = new Vector4(x, z, r, k); bowGo = new Vector3(gx, gz, 0); } } Vector3 bowGo; float run;
    /// <summary>The dome of water over whoever comes up fast from the deep: it grows until the head breaks through (Sunk 1.2 R), and runs off after that.</summary>
    void Rise(Monster m, System.Collections.Generic.List<Monster> all, float dt)
    {
        if (Main.Arg("hole") != null && lastHole < 0) { float t = this.now; this.now -= Main.ArgF("hole", 5); Plunge(m.X + m.R * (5 * MathF.Sin(m.Yaw) - 4 * MathF.Cos(m.Yaw)), m.Z + m.R * (5 * MathF.Cos(m.Yaw) + 4 * MathF.Sin(m.Yaw)), 1.36f * m.R); this.now = t; }   // --hole=5: for pictures, where a body of his size fell in five seconds ago
        if (Main.Arg("rise") != null) { rise = new Vector4(m.X + 5 * m.R * MathF.Sin(m.Yaw), m.Z + 5 * m.R * MathF.Cos(m.Yaw), m.R, Main.ArgF("rise", 1)); mat.SetShaderParameter(Names.Of("rise"), rise); return; }   // --rise=0.9: for pictures, a dome ahead of the hero
        float best = 0; Monster who = null; void Look(Monster o) { if (!o.Alive || o.Air || o.Sunk <= 0 || o.Vy <= 0) return; float s = o.Sunk / o.R, k = (1 - Num.Smooth(1.2f, 3.2f, s)) * Num.Smooth(0.05f, 0.7f, s) * Num.Smooth(0.25f, 1.4f, o.Vy / MathF.Sqrt(9.81f * o.R)); if (k > best) { best = k; who = o; } }
        if (all == null) Look(m); else foreach (var o in all) Look(o); if (best == 0 && bow.W > 0) { best = bow.W; } bool pushed = who == null && bow.W > 0; float was = rise.W, now = was + (best - was) * (1 - MathF.Exp(-dt * (best > was ? 9 : 5) / MathF.Pow(MathF.Max(1, (who?.R ?? rise.Z) / 3), 0.35f))); if (now < 0.004f) now = 0; if (was == 0 && now == 0) return;
        if (Main.Shooting && now > most + 0.1f) { most = now; GD.Print($"RISE {now:F2} over R {(who?.R ?? rise.Z):F1}, {(who == null ? 0 : who.Sunk / who.R):F2} R under"); }
        var at = rise; rise = who != null ? new Vector4(who.X, who.Z, who.R, now) : pushed ? new Vector4(bow.X, bow.Y, bow.Z, now) : new Vector4(rise.X, rise.Y, rise.Z, now); if (pushed) { run = was == 0 ? 0 : (run + MathF.Sqrt((bow.X - at.X) * (bow.X - at.X) + (bow.Y - at.Y) * (bow.Y - at.Y)) / bow.Z) % 100; go = new Vector3(bowGo.X, bowGo.Y, run); } else if (who != null) go = Vector3.Zero; mat.SetShaderParameter(Names.Of("rise"), rise); mat.SetShaderParameter(Names.Of("rise_go"), go); bow = default;
    }
    readonly Vector4[] holes = new Vector4[4]; Vector4 high = Vector4.One; int nextHole; float now, lastHole = -100;
    /// <summary>A body of this radius breaks the surface here: a hole, a column where it closes, rings that run out. Only a picture; the rules' water stays flat.</summary>
    public void Plunge(float x, float z, float size) { holes[nextHole] = new Vector4(x, z, size, now); high[nextHole] = MathF.Min(size, 0.5f * MathF.Max(1, -island.HeightAt(x, z)) + 0.02f * size) /* no deeper than the water: a hole of a kilometre stood in a sea of 600 m */; mat.SetShaderParameter(Names.Of("plunge_high"), high); nextHole = (nextHole + 1) % holes.Length; lastHole = now; mat.SetShaderParameter(Names.Of("plunge"), holes); mat.SetShaderParameter(Names.Of("plunged"), true); }
    /// <summary>Lays foam on the water: a round patch of radius r, ragged, that dies away like a wake.</summary>
    public void Foam(float x, float z, float r, float strength) => wake.Patch(x, z, r, strength);
    public void Band(float x0, float z0, float x1, float z1, float r0, float r1, float k) => wake.Band(x0, z0, x1, z1, r0, r1, k, now);
    /// <summary>For pictures that play ahead without drawing: the wakes go on, every sixth step, so that they are as old as the swim.</summary>
    public void Ahead(World world, Monster m) { now = world.Time; if (world.Tick % 6 != 0) return; wake.Begin(m.X, m.Z, m.R, 6 * World.Dt); foreach (var o in world.Monsters) if (o.Alive) wake.Body(o); wake.Arms(6 * World.Dt); }
    /// <summary>A small picture of heights drawn by the card with the same uniforms, for the check against core.</summary>
    public ShaderMaterial Probe(Vector4 area) { var p = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/sea/probe.gdshader") }; foreach (var n in new[] { "coast", "half_size", "time", "waves", "wave_t", "gale", "isle_near", "isle_info", "isle_line", "isle_reach" }) p.SetShaderParameter(n, mat.GetShaderParameter(n)); p.SetShaderParameter(Names.Of("area"), area); return p; }
    static ArrayMesh Rings(int part, bool coarse, float fine = 1)
    {
        int A = coarse ? 336 : 448, W = A / Wedges; var ring = new System.Collections.Generic.List<float>(); for (float d = 0.5f; d < 2.1e7f /* to the other side of the Earth */; d *= d > 5 * fine && d < 90 * fine ? (coarse ? 1.019f : 1.013f) : d < 15000 ? (coarse ? 1.065f : 1.05f) : d < 400000 ? 1.12f : 1.06f) ring.Add(d); int R = ring.Count, S = W + 1; /* finest where the breakers stand */ var v = new Vector3[S * R + 1]; var ix = new int[W * 3 + (R - 1) * W * 6]; int q = 0; v[S * R] = Vector3.Zero;
        for (int r = 0; r < R; r++) { float d = ring[r]; for (int a = 0; a < S; a++) { float th = (part * W + a + 0.5f * (r & 1)) * Num.Tau / A; v[r * S + a] = new Vector3(MathF.Cos(th) * d, 0, MathF.Sin(th) * d); } }   // the same points at both sides of a cut, so no seam
        for (int a = 0; a < W; a++) { ix[q++] = S * R; ix[q++] = a; ix[q++] = a + 1; }
        for (int r = 0; r + 1 < R; r++) for (int a = 0; a < W; a++) { int b = a + 1, o = r * S, n = o + S; ix[q++] = o + a; ix[q++] = n + a; ix[q++] = n + b; ix[q++] = o + a; ix[q++] = n + b; ix[q++] = o + b; }
        var arr = new Godot.Collections.Array(); arr.Resize((int)Mesh.ArrayType.Max); arr[(int)Mesh.ArrayType.Vertex] = v; arr[(int)Mesh.ArrayType.Index] = ix; var m = new ArrayMesh(); m.Surface(Mesh.PrimitiveType.Triangles, arr); return m;
    }
}
