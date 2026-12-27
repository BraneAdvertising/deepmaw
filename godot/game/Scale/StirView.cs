using System; using System.Collections.Generic;
using Deepmaw.Core; using Deepmaw.SeaModels; using Godot;

namespace Deepmaw;

/// <summary>What stirs in the seas of a giant (core/Sea/Herds.cs): shoals that make the water boil, with whales of the size of nature in them (models of SeaCast), and the islands with a fire in them, which smoke all day and break out when a giant comes near. Only pictures; nothing here changes the rules.</summary>
public partial class StirView : Node3D
{
    const int Most = 6, Burning = 6, Bodies = 14; static readonly string[] Kinds = { "sperm_whale", "humpback", "blue_whale", "orca" };
    readonly World w; readonly Herds h; Fx fx; Splashes splash;
    sealed class Body { public SeaAnimal It; public string Kind; public int Seen; } readonly Dictionary<int, Body> on = new(); readonly Dictionary<string, Stack<Body>> spare = new(); readonly List<int> gone = new(); int frame;
    readonly int[] best = new int[Most], body = new int[Bodies]; readonly float[] key = new float[Most], away = new float[Bodies]; readonly float[] blow, boil; readonly HashSet<int> air = new();
    readonly int[] fire = new int[Burning]; readonly float[] near = new float[Burning]; readonly float[] heat, puff, bomb;
    /* Low and Medium: rougher discs, fewer of everything */ readonly bool lean = Quality.Now.Trees < 0.9f; const int Seen = 5; readonly MeshInstance3D[] storm = new MeshInstance3D[Seen]; readonly int[] which = new int[Seen]; readonly float[] off = new float[Seen]; ShaderMaterial cloud; float turned; int eaten = -1; float gone_ = 1; Monster by;
    public override void _Ready()
    {
        int A = lean ? 64 : 112, R = lean ? 22 : 36; var st = new SurfaceTool(); st.Begin(Mesh.PrimitiveType.Triangles); st.SetNormal(Vector3.Up); st.AddVertex(Vector3.Zero); for (int r = 1; r <= R; r++) for (int a = 0; a < A; a++) { float d = MathF.Pow((float)r / R, 1.35f), th = a * MathF.Tau / A; st.SetNormal(Vector3.Up); st.AddVertex(new Vector3(MathF.Cos(th) * d, 0, MathF.Sin(th) * d)); }
        for (int a = 0; a < A; a++) { int b = (a + 1) % A; st.AddIndex(0); st.AddIndex(1 + a); st.AddIndex(1 + b); for (int r = 0; r + 1 < R; r++) { int o = 1 + r * A, p = o + A; st.AddIndex(o + a); st.AddIndex(p + a); st.AddIndex(p + b); st.AddIndex(o + a); st.AddIndex(p + b); st.AddIndex(o + b); } }
        cloud = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/scale/cyclone.gdshader"), RenderPriority = 21 /* over the clouds */ }; var m = st.Commit(); m.SurfaceSetMaterial(0, cloud);
        for (int i = 0; i < Seen; i++) { AddChild(storm[i] = new MeshInstance3D { Mesh = m, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Scale = Vector3.One * 1e-3f, Position = Vector3.Down * 5 }); RenderingServer.InstanceSetIgnoreCulling(storm[i].GetInstance(), true); which[i] = -1; }   // drawn once while the game loads, for its program
        /* and one whale: where there is no other sea life (chapters 10 and 11) nobody else has drawn a skin like theirs, and the first one that came made the picture wait for six programs */
        var clock = System.Diagnostics.Stopwatch.StartNew(); sample = new SeaAnimal(Kinds[^1]); AddChild(sample); sample.Position = Vector3.Down * 390; foreach (var l in SeaAnimal.Levels(sample)) if (l != null) { l.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off; l.VisibilityRangeBegin = l.VisibilityRangeEnd = 0; l.ExtraCullMargin = 16000; }
        GD.Print($"READY a whale to be drawn once: {clock.ElapsedMilliseconds} ms");
    }
    SeaAnimal sample;
    /// <summary>The five cyclones in the picture that are nearest in their own widths (those behind the eye took the places once, and the one before the hero was not drawn); the one that is swallowed winds up and goes down the throat.</summary>
    void Storms(Vector3 eye, Vector3 to, float hero, float dt)
    {
        if (EmptyGuard.Loading) return; int few = lean ? 3 : Seen; turned += dt; cloud.SetShaderParameter(Names.Of("turn"), 0.10f * turned); int n = 0; if (hero > 900) for (int i = 0; i < h.Storms.Count; i++)
        {
            var c = h.Storms[i]; bool going = i == eaten && gone_ < 1; if (!going && !w.Isles.There(c.Food)) continue; var (x, z) = c.At(w.Time); float d = going ? 0 : new Vector2(x - eye.X, z - eye.Z).Length() / c.Size; if (!going) { float ex = x - eye.X, ez = z - eye.Z, wide_ = Cyclone.Wide * c.Size; if (ex * to.X - eye.Y * to.Y + ez * to.Z < 0.30f * MathF.Sqrt(ex * ex + ez * ez + eye.Y * eye.Y) - 1.1f * wide_) continue; } if (d > 60 || n == few && d >= off[n - 1]) continue; int k = n < few ? n++ : few - 1; while (k > 0 && off[k - 1] > d) { off[k] = off[k - 1]; which[k] = which[k - 1]; k--; } off[k] = d; which[k] = i;
        }
        for (int k = 0; k < Seen; k++)
        {
            var s = storm[k]; s.Visible = k < n; if (k >= n) continue; int i = which[k]; var c = h.Storms[i]; var (x, z) = c.At(w.Time); float wide = Cyclone.Wide * c.Size, spin = 0; var at = new Vector3(x, 0, z);
            if (i == eaten && gone_ < 1) { float u = gone_ * gone_ * (3 - 2 * gone_); at = at.Lerp(new Vector3(by.X + MathF.Sin(by.Yaw) * 0.7f * by.R, by.Y + 1.6f * by.R, by.Z + MathF.Cos(by.Yaw) * 0.7f * by.R), u); wide *= 1 - 0.97f * u; spin = 9 * u; }
            s.Transform = new Transform3D(new Basis(Vector3.Up, spin).Scaled(Vector3.One * wide), at); s.SetInstanceShaderParameter(Names.Of("seed"), i * 0.137f % 1); s.SetInstanceShaderParameter(Names.Of("show"), Num.Smooth(900, 1800, hero)); float near = Num.Clamp01(1.8f - off[k] / 14); s.SetInstanceShaderParameter(Names.Of("storm"), near > 0 && dice.Randf() < 0.22f ? near : 0);
        }
        if (gone_ < 1) gone_ += dt / 1.5f;
    }
    readonly RandomNumberGenerator dice = new() { Seed = 5 };
    /// <summary>A whale falls back into the water (false), or a mountain breaks out (true): where, how large.</summary>
    public event Action<Vector3, float, bool> Struck;
    public int Shown => on.Count; public int Awake { get; private set; }
    public StirView() { }
    public StirView(World world) { w = world; h = w.Isles.Herds; boil = new float[h.All.Count]; blow = new float[h.All.Count * Herds.Each]; heat = new float[h.Fires.Count]; puff = new float[h.Fires.Count]; bomb = new float[h.Fires.Count]; }
    public void With(Fx effects, Splashes water) { fx = effects; splash = water; }

    public void Apply(SimEvent e, Monster to) { if (w.Food.Kind[e.Target] == (byte)Cyclone.Kind) { eaten = h.Storms.FindIndex(c => c.Food == e.Target); gone_ = 0; by = to; if (eaten >= 0) Struck?.Invoke(new Vector3(e.X, 0, e.Z), e.Size, true); return; } /* a shoal goes down in one gulp of sea */ splash?.Burst(e.X, e.Z, MathF.Min(0.3f * e.Size, 0.4f * to.R), 0.7f); splash?.Sea?.Foam(e.X, e.Z, MathF.Min(0.8f * e.Size, 1.5f * to.R), 0.8f); }
    public void Follow(Camera3D cam, float hero, float dt)
    {
        if (sample != null && w.Time > 0.5f) { sample.QueueFree(); sample = null; } /* the match has begun */
        splash?.Sea?.Least(hero > 1000 ? 1e9f : hero > 260 ? 460 : 0); frame++; var eye = cam.GlobalPosition; var to = -cam.GlobalBasis.Z; if (hero > 20) Whales(eye, to, hero, dt); if (hero > 60) Fires(eye, dt); Storms(eye, to, hero, dt);
        gone.Clear(); foreach (var (id, b) in on) if (b.Seen != frame) gone.Add(id); foreach (int id in gone) { var b = on[id]; on.Remove(id); Rest(b, true); if (!spare.TryGetValue(b.Kind, out var s)) spare[b.Kind] = s = new(); s.Push(b); }
    }
    /// <summary>The water boils over the nearest shoals, and the nearest of their whales are drawn, as long as there is something to make out: beyond 110 lengths a whale of 25 m is less than a speck, and so for a giant of a few kilometres there are none.</summary>
    void Whales(Vector3 eye, Vector3 to, float hero, float dt)
    {
        int n = 0, m = 0, most = lean ? 4 : Most, bodies = lean ? 7 : Bodies; for (int i = 0; i < h.All.Count; i++)
        {
            var a = h.All[i]; if (a.Food >= 0 && !w.Food.Alive[a.Food]) continue; float x = a.Food >= 0 ? w.Food.X[a.Food] : a.X, z = a.Food >= 0 ? w.Food.Z[a.Food] : a.Z, dx = x - eye.X, dz = z - eye.Z, d = MathF.Sqrt(dx * dx + dz * dz + eye.Y * eye.Y); if ((dx * to.X - eye.Y * to.Y + dz * to.Z) < 0.35f * d - 2 * a.Size) continue;
            if (d < SeaAnimal.Ends[2] * Herds.Most + a.Size) for (int k = 0; k < Herds.Each; k++) { var p = h.One(i, k, w.Time); if (!p.Wet) continue; float q = eye.DistanceTo(new Vector3(p.X, p.Y, p.Z)) / Herds.LengthOf(i, k); if (q < SeaAnimal.Ends[2]) m = Among(body, away, m, bodies, i * Herds.Each + k, q); }
            if (a.Size > 0.12f * hero && d < 75 * a.Size) n = Among(best, key, n, most, i, d / a.Size);
        }
        for (int k = 0; k < n; k++)
        {
            int i = best[k]; if ((boil[i] -= dt) > 0) continue; boil[i] = (1.2f + MathF.Sqrt(hero)) / 14 * dice.RandfRange(0.6f, 1.4f); var a = h.All[i]; var p = h.Place(i, w.Time); float an = MathF.Tau * dice.Randf(), r = 0.8f * a.Size * MathF.Sqrt(dice.Randf());
            splash?.Sea?.Foam(p.X + r * MathF.Cos(an), p.Z + r * MathF.Sin(an), dice.RandfRange(0.06f, 0.15f) * a.Size, 0.35f + 0.4f * p.Haste);
        }
        for (int j = 0; j < m; j++)
        {
            int id = body[j], i = id / Herds.Each, k = id % Herds.Each; var p = h.One(i, k, w.Time); float L = Herds.LengthOf(i, k), s = MathF.Sin(p.Yaw), c = MathF.Cos(p.Yaw); var at = new Vector3(p.X, p.Y + w.Sea.Height(p.X, p.Z, w.Time), p.Z); Put(id, L, at, p.Yaw, p.Pitch, p.Jump ? 1 : 0); if (away[j] > 60 || splash == null) continue;
            if (p.Jump != air.Contains(id)) { if (p.Jump) air.Add(id); else air.Remove(id); splash.Burst(p.X + s * 0.15f * L, p.Z + c * 0.15f * L, (p.Jump ? 0.10f : 0.16f) * L, 1.3f); if (!p.Jump) Struck?.Invoke(at, 0.17f * L, false); }
            if (!p.Jump && p.Y > -0.12f * L && (blow[id] -= dt) <= 0) { blow[id] = dice.RandfRange(7, 13); fx?.Spout(at + new Vector3(s, 0.1f, c) * 0.35f * L, 0.28f * L); }
        }
    }
    /// <summary>Keeps the nearest few, nearest first; says how many there are now.</summary>
    static int Among(int[] who, float[] far, int n, int most, int id, float d) { if (n == most && d >= far[n - 1]) return n; int k = n < most ? n++ : most - 1; while (k > 0 && far[k - 1] > d) { far[k] = far[k - 1]; who[k] = who[k - 1]; k--; } far[k] = d; who[k] = id; return n; }
    void Put(int id, float length, Vector3 p, float yaw, float pitch, float haste)
    {
        string kind = Kinds[(id * 7 + 3) % Kinds.Length]; if (!on.TryGetValue(id, out var b)) { if (!SeaAnimal.Ready(kind)) return; if (spare.TryGetValue(kind, out var s) && s.Count > 0) b = s.Pop(); else { b = new Body { Kind = kind, It = new SeaAnimal(kind) }; AddChild(b.It); foreach (var m in SeaAnimal.Levels(b.It)) if (m != null) m.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off; } on[id] = b; Rest(b, false); }
        { float x = p.X - Ball.At.X, z = p.Z - Ball.At.Y; p.Y -= 0.5f * (float)Ball.K * (x * x + z * z); }   /* the Earth is round: the sea out there lies lower (shaders/look/ball.gdshaderinc) */
        b.Seen = frame; float k = length / b.It.Length, cp = MathF.Cos(pitch); var to = new Vector3(MathF.Sin(yaw) * cp, MathF.Sin(pitch), MathF.Cos(yaw) * cp); var side = new Vector3(-MathF.Cos(yaw), 0, MathF.Sin(yaw)); b.It.Transform = new Transform3D(new Basis(side, side.Cross(to), -to).Scaled(Vector3.One * k), p); b.It.Grown(k); b.It.Effort = 0.35f + 0.5f * haste;
    }
    static void Rest(Body b, bool rest) { b.It.Visible = !rest; if (b.It.Player is { } p) p.ProcessMode = rest ? ProcessModeEnum.Disabled : ProcessModeEnum.Inherit; }
    void Fires(Vector3 eye, float dt)
    {
        float near_ = 0; foreach (var m in w.Monsters) if (m.IsPlayer) near_ = m.R; int burn = lean ? 5 : Burning, n = 0; for (int i = 0; i < h.Fires.Count; i++)
        {
            var f = h.Fires[i]; bool there = w.Isles.There(f.Food), wakes = false; if (there) foreach (var m in w.Monsters) wakes |= m.Alive && f.Wakes(m.X, m.Z, m.R); if (wakes && heat[i] <= 0) Struck?.Invoke(new Vector3(f.X, f.Y, f.Z), f.Size, true); heat[i] = there ? Num.Clamp01(heat[i] + dt * (wakes ? 0.6f : -0.09f)) : 0;
            if (!there) continue; float d = eye.DistanceTo(new Vector3(f.X, f.Y, f.Z)) / f.Size; if (d > 40) continue; if (f.Cone) { if (near_ > 5 * f.Size) continue; d *= 0.15f; } d *= 1 - 0.7f * heat[i]; /* one that has broken out keeps its smoke */ if (n == burn && d >= near[n - 1]) continue; int k = n < burn ? n++ : burn - 1; while (k > 0 && near[k - 1] > d) { near[k] = near[k - 1]; fire[k] = fire[k - 1]; k--; } near[k] = d; fire[k] = i;
        }
        Awake = 0; if (fx == null) return; for (int k = 0; k < n; k++)
        {
            int i = fire[k]; var f = h.Fires[i]; float hot = f.Cone ? MathF.Max(heat[i], 0.5f) /* the chain burns all the time: it is what one steers for */ : heat[i], s = MathF.Min(f.Size, 9000); var at = new Vector3(f.X, f.Y, f.Z); if (hot > 0.05f) Awake++;
            if ((puff[i] -= dt) <= 0) { puff[i] = Num.Lerp(1.0f, 0.21f, hot) * (lean ? 1.6f : 1) * (f.Size * (lean ? 7 : 16) < eye.DistanceTo(at) ? 2.6f : 1) /* far off a column is a few large puffs */; fx.Crater(at, s, hot); }
            if (hot > 0.3f && near[k] < 14 && (bomb[i] -= dt) <= 0) { bomb[i] = dice.RandfRange(0.15f, 0.5f); fx.Bomb(at, s); }
        }
    }
}
