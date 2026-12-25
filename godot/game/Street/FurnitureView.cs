using System;
using Deepmaw.Core;
using Godot;

namespace Deepmaw;

/// <summary>Draws the things on the pavements (core/Street/Furniture.cs), own shapes. Local +Z looks at the road. Parts (CUSTOM0.r): 0 dark steel, 1 green paint, 2 wood, 3 red paint, 4 yellow paint, 5 white, 6 glass, 7 leaves, 8 concrete, 9 blue,
/// 10 / 11 / 12 the red, amber and green lamp, 13 a lit poster, 14 bare metal, 15 cloth (by number), 16 blossoms (by number).</summary>
public partial class FurnitureView : Node3D
{
    readonly World w; readonly Furniture f; Herd[] herds; float[][] put; bool[] sent; public float Fine = 1;
    public FurnitureView() { }
    public FurnitureView(World world) { w = world; f = w.Furniture; }
    static Vector3 V(float x, float y, float z) => new(x, y, z);
    static void Pole(CarShapes.Skin s, Vector3 a, Vector3 b, float ra, float rb, float part, int n = 8, bool cap = true)
    {
        var d = (b - a).Normalized(); var u = MathF.Abs(d.Y) > 0.9f ? Vector3.Right : d.Cross(Vector3.Up).Normalized(); var v = d.Cross(u); Vector3 P(Vector3 c, float r, int i) => c + (u * MathF.Cos(i * MathF.Tau / n) + v * MathF.Sin(i * MathF.Tau / n)) * r;
        for (int i = 0; i < n; i++) { s.Quad(P(a, ra, i + 1), P(b, rb, i + 1), P(b, rb, i), P(a, ra, i), part); if (cap) { s.Quad(P(b, rb, i), P(b, rb, i + 1), b, b, part); s.Quad(P(a, ra, i + 1), P(a, ra, i), a, a, part); } }
    }
    internal static void Dome(CarShapes.Skin s, Vector3 c, float r, float h, float part, int n = 9, int m = 3, float rough = 0) { Vector3 P(int i, int k) { i %= n; float a = i * MathF.Tau / n, e = k * MathF.PI / 2 / m, q = 1 + rough * MathF.Sin(i * 5.3f + k * 2.7f); return c + V(MathF.Cos(a) * MathF.Cos(e) * r * q, MathF.Sin(e) * h * q, MathF.Sin(a) * MathF.Cos(e) * r * q); } for (int k = 0; k < m; k++) for (int i = 0; i < n; i++) s.Quad(P(i, k), P(i, k + 1), P(i + 1, k + 1), P(i + 1, k), part); }
    static ArrayMesh Shape(Thing t, Material mat)
    {
        var s = new CarShapes.Skin(); switch (t)
        {
            case Thing.Signal:
                Pole(s, V(0, 0, 0), V(0, 0.5f, 0), .11f, .1f, 0); Pole(s, V(0, 0.5f, 0), V(0, 5.6f, 0), .075f, .055f, 0); Pole(s, V(0, 5.45f, 0), V(-4.4f, 5.75f, 0), .05f, .035f, 0, 6); foreach (var (x, y) in new[] { (0.0f, 3.1f), (-4.1f, 5.3f) })
                { s.Box(V(x, y, .14f), V(.15f, .44f, .1f), 0); s.Box(V(x, y, .035f), V(.24f, .53f, .008f), 0); for (int k = 0; k < 3; k++) { var c = V(x, y + .28f - k * .28f, .245f); for (int i = 0; i < 10; i++) { float a = i * MathF.Tau / 10, b = (i + 1) * MathF.Tau / 10; s.Quad(c + V(MathF.Sin(a), MathF.Cos(a), 0) * .105f, c + V(MathF.Sin(b), MathF.Cos(b), 0) * .105f, c, c, 10 + k); if (i is < 3 or > 6) { Vector3 q = c + V(MathF.Sin(a), MathF.Cos(a), 0) * .115f, e = c + V(MathF.Sin(b), MathF.Cos(b), 0) * .115f; s.Quad(q, q + V(0, 0, .12f), e + V(0, 0, .12f), e, 0); s.Quad(e, e + V(0, 0, .12f), q + V(0, 0, .12f), q, 0); } } } }
                s.Box(V(.13f, 1.15f, 0), V(.045f, .1f, .06f), 4); break;
            case Thing.Sign: Pole(s, V(0, 0, 0), V(0, 2.75f, 0), .03f, .03f, 14, 6); for (int i = 0; i < 14; i++) { float a = i * MathF.Tau / 14, b = (i + 1) * MathF.Tau / 14; var c = V(0, 2.5f, .035f); Vector3 P(float q, float r) => c + V(MathF.Sin(q), MathF.Cos(q), 0) * r; s.Quad(P(a, .3f), P(b, .3f), P(b, .225f), P(a, .225f), 3); s.Quad(P(a, .225f), P(b, .225f), c, c, 5); s.Quad(P(b, .3f) - V(0, 0, .01f), P(a, .3f) - V(0, 0, .01f), c - V(0, 0, .01f), c - V(0, 0, .01f), 14); } s.Box(V(0, 2.02f, .035f), V(.25f, .1f, .006f), 9); break;
            case Thing.Bin: Pole(s, V(0, .08f, 0), V(0, .82f, 0), .21f, .25f, 1, 12); Pole(s, V(0, 0, 0), V(0, .1f, 0), .17f, .17f, 0, 8); Dome(s, V(0, .84f, 0), .27f, .16f, 0, 12); s.Box(V(0, .7f, .235f), V(.13f, .05f, .02f), 0); break;
            case Thing.Bench: for (int k = 0; k < 4; k++) s.Box(V(0, .45f, -.17f + k * .115f), V(.85f, .018f, .047f), 2); for (int k = 0; k < 3; k++) s.Box(V(0, .6f + k * .125f, -.25f - k * .025f), V(.85f, .047f, .016f), 2); foreach (float x in new[] { -.68f, .68f }) { s.Box(V(x, .22f, .15f), V(.025f, .22f, .03f), 0); s.Box(V(x, .46f, -.23f), V(.025f, .46f, .03f), 0); s.Box(V(x, .425f, -.03f), V(.025f, .02f, .22f), 0); s.Box(V(x, .64f, .0f), V(.03f, .015f, .22f), 0); } break;
            case Thing.Hydrant: Pole(s, V(0, 0, 0), V(0, .07f, 0), .17f, .17f, 3, 10); Pole(s, V(0, .07f, 0), V(0, .55f, 0), .11f, .105f, 3, 10); Pole(s, V(0, .55f, 0), V(0, .59f, 0), .14f, .14f, 3, 10); Dome(s, V(0, .59f, 0), .115f, .13f, 3, 10); Pole(s, V(0, .72f, 0), V(0, .77f, 0), .035f, .035f, 14, 6); Pole(s, V(-.2f, .42f, 0), V(.2f, .42f, 0), .055f, .055f, 14, 8); Pole(s, V(0, .4f, 0), V(0, .4f, .19f), .07f, .07f, 14, 8); break;
            case Thing.Letterbox: Pole(s, V(0, 0, 0), V(0, .12f, 0), .25f, .25f, 0, 12); Pole(s, V(0, .12f, 0), V(0, 1.38f, 0), .225f, .225f, 3, 14); Pole(s, V(0, 1.38f, 0), V(0, 1.44f, 0), .265f, .265f, 3, 14); Dome(s, V(0, 1.44f, 0), .25f, .1f, 3, 14, 2); s.Box(V(0, 1.2f, .215f), V(.13f, .02f, .02f), 0); s.Box(V(0, .95f, .222f), V(.08f, .1f, .006f), 5); break;
            case Thing.Planter: s.Box(V(0, .26f, 0), V(.62f, .26f, .3f), 8); s.Box(V(0, .515f, 0), V(.56f, .012f, .24f), 2); for (int k = 0; k < 4; k++) { Dome(s, V(-.42f + k * .28f, .5f, (k & 1) * .1f - .05f), .22f, .3f + .06f * (k % 3), 7, 7, 2, .16f); for (int i = 0; i < 4; i++) Dome(s, V(-.42f + k * .28f + MathF.Cos(i * 1.7f + k) * .14f, .68f + .05f * (i % 3), MathF.Sin(i * 1.7f + k) * .14f), .045f, .045f, 16, 5, 1); } break;
            case Thing.Rack: foreach (float x in new[] { -.6f, 0, .6f }) { Pole(s, V(x, 0, -.32f), V(x, .8f, -.32f), .022f, .022f, 14, 6); Pole(s, V(x, 0, .32f), V(x, .8f, .32f), .022f, .022f, 14, 6); Pole(s, V(x, .8f, -.34f), V(x, .8f, .34f), .022f, .022f, 14, 6); }
                { float x = .08f; foreach (float z in new[] { -.52f, .52f }) for (int i = 0; i < 14; i++) { float a = i * MathF.Tau / 14, b = (i + 1) * MathF.Tau / 14; Pole(s, V(x, .34f + MathF.Cos(a) * .33f, z + MathF.Sin(a) * .33f), V(x, .34f + MathF.Cos(b) * .33f, z + MathF.Sin(b) * .33f), .016f, .016f, 0, 4, false); if (i % 3 == 0) Pole(s, V(x, .34f, z), V(x, .34f + MathF.Cos(a) * .32f, z + MathF.Sin(a) * .32f), .004f, .004f, 14, 3, false); } Vector3 r = V(x, .34f, -.52f), h = V(x, .34f, .52f), p = V(x, .32f, -.06f), q = V(x, .8f, -.2f), n = V(x, .82f, .36f); foreach (var (a, b) in new[] { (r, p), (r, q), (p, q), (p, n), (q, n), (n, h) }) Pole(s, a, b, .017f, .017f, 15, 5); s.Box(V(x, .92f, -.23f), V(.06f, .025f, .12f), 0); Pole(s, V(x, .82f, .36f), V(x, 1.0f, .33f), .013f, .013f, 14, 5); Pole(s, V(x - .26f, 1.0f, .3f), V(x + .26f, 1.0f, .3f), .013f, .013f, 0, 5); } break;
            case Thing.Shelter: foreach (float x in new[] { -1.9f, 1.9f }) foreach (float z in new[] { -.7f, .55f }) Pole(s, V(x, 0, z), V(x, 2.45f, z), .035f, .035f, 0, 6); s.Box(V(0, 2.5f, -.05f), V(2.1f, .05f, .85f), 0); s.Box(V(0, 1.3f, -.7f), V(1.86f, .95f, .012f), 6); s.Box(V(-1.9f, 1.3f, -.08f), V(.012f, .95f, .58f), 6); s.Box(V(1.9f, 1.25f, -.08f), V(.07f, 1.0f, .6f), 0); s.Box(V(1.98f, 1.3f, -.08f), V(.012f, .85f, .5f), 13); s.Box(V(1.82f, 1.3f, -.08f), V(.012f, .85f, .5f), 13); s.Box(V(-.3f, .46f, -.45f), V(1.2f, .025f, .18f), 2); foreach (float x in new[] { -1.2f, .6f }) s.Box(V(x, .22f, -.45f), V(.03f, .22f, .12f), 0); s.Box(V(-1.4f, 2.62f, .5f), V(.4f, .1f, .03f), 9); break;
            case Thing.Table: Pole(s, V(0, 0, 0), V(0, .03f, 0), .24f, .24f, 0, 10); Pole(s, V(0, 0, 0), V(0, 2.35f, 0), .02f, .02f, 14, 6); Pole(s, V(0, .7f, 0), V(0, .73f, 0), .36f, .36f, 5, 14); for (int i = 0; i < 8; i++) { Vector3 P(int k, float r, float y) => V(MathF.Cos(k * MathF.Tau / 8) * r, y, MathF.Sin(k * MathF.Tau / 8) * r); s.Quad(P(i, 1.25f, 2.0f), P(i, .02f, 2.4f), P(i + 1, .02f, 2.4f), P(i + 1, 1.25f, 2.0f), 15); s.Quad(P(i + 1, 1.25f, 1.99f), P(i + 1, .02f, 2.39f), P(i, .02f, 2.39f), P(i, 1.25f, 1.99f), 15); s.Quad(P(i, 1.25f, 1.86f), P(i, 1.25f, 2.0f), P(i + 1, 1.25f, 2.0f), P(i + 1, 1.25f, 1.86f), 5); }
                foreach (int k in new[] { -1, 1 }) { float x = .72f * k; s.Box(V(x, .45f, 0), V(.19f, .015f, .19f), 2); s.Box(V(x + .19f * k, .72f, 0), V(.012f, .14f, .18f), 2); foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) Pole(s, V(x + .17f * a, 0, .17f * b), V(x + .17f * a, a == k ? .86f : .45f, .17f * b), .012f, .012f, 0, 4); } break;
            case Thing.Fence: s.Box(V(0, .55f, 0), V(.5f, .4f, .02f), 17); foreach (float x in new[] { -.4925f, 0 }) s.Box(V(x, .55f, 0), V(.0075f, .55f, .05f), 17); break;
            case Thing.Boards: s.Box(V(0, .875f, 0), V(.5f, .825f, .03f), 18); foreach (float x in new[] { -.4925f, 0 }) s.Box(V(x, .9f, 0), V(.0075f, .9f, .07f), 18); break;
            case Thing.Net: Dome(s, V(0, -.16f, 0), .66f, .42f, 15, 14, 4, .09f); Dome(s, V(.2f, -.05f, -.2f), .38f, .42f, 15, 11, 4, .1f); Dome(s, V(-.36f, -.15f, .3f), .36f, .33f, 7, 10, 3, .09f); for (int i = 0; i < 9; i++) { float a = i * .7f + .3f, q = .5f + .16f * (i % 3 - 1); Dome(s, V(MathF.Cos(a) * q, .1f + .06f * (2 - i % 3), MathF.Sin(a) * q), .06f, .07f, 5, 7, 3); } s.Box(V(.95f, .2f, .15f), V(.32f, .2f, .22f), 2); s.Box(V(.95f, .41f, .15f), V(.28f, .015f, .18f), 5); break;
            case Thing.Towel: s.Box(V(0, .03f, 0), V(.42f, .012f, .95f), 13); break;
            case Thing.Parasol: Pole(s, V(0, 0, 0), V(0, 2.1f, 0), .02f, .02f, 14, 6); for (int i = 0; i < 8; i++) { Vector3 P(int k, float r, float y) => V(MathF.Cos(k * MathF.Tau / 8) * r, y, MathF.Sin(k * MathF.Tau / 8) * r); int part = i % 2 == 0 ? 15 : 5; s.Quad(P(i, 1.2f, 1.75f), P(i, .02f, 2.15f), P(i + 1, .02f, 2.15f), P(i + 1, 1.2f, 1.75f), part); s.Quad(P(i + 1, 1.2f, 1.74f), P(i + 1, .02f, 2.14f), P(i, .02f, 2.14f), P(i, 1.2f, 1.74f), part); } break;
            case Thing.Kiosk: s.Box(V(0, 1.15f, 0), V(1.15f, 1.15f, .85f), 1); s.Box(V(0, 1.45f, .86f), V(.95f, .55f, .012f), 6); s.Box(V(0, .85f, 1.0f), V(1.0f, .03f, .18f), 2); s.Box(V(0, 2.36f, .1f), V(1.35f, .06f, 1.1f), 0); s.Box(V(0, 2.55f, .85f), V(.9f, .13f, .05f), 13); for (int k = 0; k < 7; k++) s.Box(V(-.84f + k * .28f, .93f, 1.0f), V(.1f, .07f, .1f), k % 3 == 0 ? 5 : k % 3 == 1 ? 15 : 3); foreach (int k in new[] { -1, 1 }) s.Box(V(1.16f * k, 1.3f, 0), V(.012f, .7f, .6f), 13); break;
        }
        return s.Finish(mat, Vector2.Zero);
    }
    /// <summary>The photographed car under its cover (Poly Haven, CC0), three levels of detail.</summary>
    static Mesh[] CoveredCar()
    {
        var g = GD.Load<PackedScene>("res://assets/street/covered_car.glb").Instantiate(); var r = new Mesh[3]; ShaderMaterial mat = null; for (int i = 0; i < 3; i++)
        {
            var m = (ArrayMesh)((MeshInstance3D)g.FindChild("lod" + i, true, false)).Mesh; if (mat == null) { var b = (BaseMaterial3D)m.SurfaceGetMaterial(0); mat = Surfaces.Mat("street/covered", ("albedo_tex", b.AlbedoTexture), ("normal_tex", b.NormalTexture), ("arm_tex", b.RoughnessTexture)); }
            var c = new ArrayMesh(); c.Surface(Mesh.PrimitiveType.Triangles, m.SurfaceGetArrays(0)); c.SurfaceSetMaterial(0, mat); r[i] = c;
        }
        g.Free(); return r;
    }
    static readonly float[] Tall = { 3, 1.4f, .6f, .9f, .5f, .9f, .8f, .9f, 2, 1.5f, 1.6f, 1.2f, 1.6f, .8f, 2.2f, 1, 1 };
    public override void _Ready()
    {
        float h = w.Island.Half; var all = new Aabb(new(-h, -5, -h), new(2 * h, 80, 2 * h)); var mat = Surfaces.Mat("street/thing", ("shop_words", GD.Load<Texture2D>("res://assets/street/words.png"))); int n = Enum.GetValues<Thing>().Length; herds = new Herd[n]; var count = new int[n]; runs = new float[f.Runs.Count][]; foreach (var i in f.All) count[(int)i.What]++;
        for (int k = 0; k < n; k++) { if ((Thing)k == Thing.Covered) { herds[k] = new Herd(this, "Covered", all, Math.Max(1, f.All.Count), Tall[k], CoveredCar(), new[] { 180f, 45, 7 }, new[] { 3, 12, Math.Max(1, count[k]) }, Math.Max(1, count[k])) { ShadowFrom = 20 }; continue; } var m = Shape((Thing)k, mat); if ((Thing)k >= Thing.Fence) { int most = f.Runs.Count + 900; herds[k] = new Herd(this, ((Thing)k).ToString(), all, f.Runs.Count + f.All.Count - f.Panels + 1, .55f, new Mesh[] { m }, new[] { 2.2f }, new[] { most }, most) { ShadowFrom = 26 }; continue; } herds[k] = new Herd(this, ((Thing)k).ToString(), all, Math.Max(1, f.All.Count), Tall[k], new Mesh[] { m }, new[] { 7f }, new[] { Math.Max(1, count[k]) }, Math.Max(1, count[k])) { ShadowFrom = 26 }; }
        water = new Herd(this, "Fountain", all, Math.Max(1, f.All.Count), 5, new Mesh[] { Splashes() }, new[] { 14f }, new[] { 16 }, 0); still = new bool[f.All.Count]; put = new float[f.All.Count][]; for (int i = 0; i < put.Length; i++) { var q = f.All[i]; var a = put[i] = new float[16]; if (i >= f.Panels) Panel(a, q.X, q.Y, q.Z, q.AlongX, f.Runs[f.RunOf[i - f.Panels]].Len / f.Runs[f.RunOf[i - f.Panels]].Count); else Surfaces.Put(a, 0, q.Yaw, 1, q.X, q.Y + .01f, q.Z); a[12] = i * .6180339f % 1; }
        for (int i = 0; i < runs.Length; i++) { var q = f.Runs[i]; Panel(runs[i] = new float[16], q.X, q.Y, q.Z, q.AlongX, q.Len); }
    }
    float[][] runs; static void Panel(float[] a, float x, float y, float z, bool along, float len) { if (along) { a[0] = len; a[10] = 1; } else { a[2] = 1; a[8] = -len; } a[5] = 1; a[3] = x; a[7] = y; a[11] = z; }
    public void Draw(Camera3D cam, float shadow)
    {
        foreach (var h in herds) h.Begin(cam, Fine, shadow); /* a fence is one piece until somebody goes through it; then it is drawn panel by panel */ for (int r = 0; r < runs.Length; r++)
        {
            var q = f.Runs[r]; var h = herds[(int)(q.High ? Thing.Boards : Thing.Fence)]; if (f.BrokenOf[r] == 0) { h.Put(r, .5f * q.Len, runs[r], 0, false); continue; }
            for (int i = q.First; i < q.First + q.Count; i++) { bool moves = !f.Alive[i] && !still[i]; if (moves) Fallen(i, f.All[i]); h.Put(runs.Length + i - f.Panels, 1, put[i], 0, moves); }
        }
        for (int i = 0; i < f.Panels; i++) { var q = f.All[i]; if (f.Eaten(i)) { if (put[i][13] != 3) { put[i][13] = 3; if (q.What == Thing.Hydrant) open.Add(i); } continue; } if (!f.Alive[i]) { bool moves = !still[i]; if (moves) { if (put[i][13] != 3 && q.What == Thing.Hydrant) open.Add(i); Fallen(i, q); } herds[(int)q.What].Put(i, 1, put[i], 0, moves); continue; } bool light = q.What == Thing.Signal; if (light) put[i][13] = Crowd.Light(w.Time, q.CrossX, q.CrossZ, q.AlongX); herds[(int)q.What].Put(i, 1, put[i], 0, light); }
        foreach (var v in KaijuView.Live) if (v.Mover is { Morsels: > 0 } eater) for (int j = 0; j < eater.Morsels; j++) { ref readonly var e = ref eater.Prey(j); int i = f.Of(e.Food); if (i < 0) continue; var h = herds[(int)f.All[i].What]; CrowdView.Held(h.One, e, 1, .5f * Furniture.Tall(f.All[i].What)); h.One[12] = put[i][12]; h.One[13] = 3; h.One[14] = 0; h.One[15] = put[i][15]; h.Put(i, 1); }   // in the jaws or the hands
        foreach (var h in herds) h.End();
        // where hydrants were torn off the water stands for three quarters of a minute
        water.Begin(cam, Fine, 0); for (int k = open.Count - 1; k >= 0; k--) { int i = open[k]; float left = 1 - (w.Time - f.Fates[i].At) / 45; if (left <= 0) { open.RemoveAt(k); continue; } var q = f.All[i]; var a = water.One; Surfaces.Put(a, 0, 0, 1, q.X, q.Y, q.Z); a[12] = i * .618f % 1; a[13] = MathF.Min(1, 2.5f * left); water.Put(i, 1, a, 0, true); } water.End();
    }
    /// <summary>One that was hit: the numbers of its place, worked out anew until it lies still.</summary>
    void Fallen(int i, in Furniture.Item q)
    {
        var (x, y, z, over, high, crumple) = f.Lie(i, w.Time); float way = f.Fates[i].Yaw; var b = new Basis(new Vector3(MathF.Cos(way), 0, -MathF.Sin(way)), over) * new Basis(Vector3.Up, q.Yaw) * Basis.FromScale(new Vector3(q.What >= Thing.Fence ? f.Runs[f.RunOf[i - f.Panels]].Len / f.Runs[f.RunOf[i - f.Panels]].Count : 1, high, 1)); var a = put[i];
        a[0] = b.Column0.X; a[1] = b.Column1.X; a[2] = b.Column2.X; a[3] = x; a[4] = b.Column0.Y; a[5] = b.Column1.Y; a[6] = b.Column2.Y; a[7] = y + .01f; a[8] = b.Column0.Z; a[9] = b.Column1.Z; a[10] = b.Column2.Z; a[11] = z; a[13] = 3; a[14] = crumple; still[i] = w.Time - f.Fates[i].At > Furniture.Settles;
    }
    bool[] still = Array.Empty<bool>(); Herd water; readonly System.Collections.Generic.List<int> open = new();
    static ArrayMesh Splashes()
    {
        const int n = 84; var at = new Vector3[n * 4]; var uv = new Vector2[n * 4]; var id = new Vector2[n * 4]; var nor = new Vector3[n * 4]; var ix = new int[n * 6]; for (int i = 0; i < n; i++) { for (int k = 0; k < 4; k++) { uv[i * 4 + k] = new(k & 1, k >> 1); id[i * 4 + k] = new(i, 0); nor[i * 4 + k] = Vector3.Up; at[i * 4 + k] = new(uv[i * 4 + k].X - .5f, uv[i * 4 + k].Y * 4, 0); } int b = i * 4, o = i * 6; ix[o] = b; ix[o + 1] = b + 1; ix[o + 2] = b + 2; ix[o + 3] = b + 2; ix[o + 4] = b + 1; ix[o + 5] = b + 3; }
        var arr = new Godot.Collections.Array(); arr.Resize((int)Mesh.ArrayType.Max); arr[(int)Mesh.ArrayType.Vertex] = at; arr[(int)Mesh.ArrayType.Normal] = nor; arr[(int)Mesh.ArrayType.TexUV] = uv; arr[(int)Mesh.ArrayType.TexUV2] = id; arr[(int)Mesh.ArrayType.Index] = ix; var m = new ArrayMesh(); m.Surface(Mesh.PrimitiveType.Triangles, arr); m.SurfaceSetMaterial(0, Surfaces.Mat("street/fountain")); return m;
    }
    public override string ToString() => string.Join(", ", (object[])herds);
}
