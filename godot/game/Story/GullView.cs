using System; using Deepmaw.Core; using Godot;
namespace Deepmaw.Story;

/// <summary>Five gulls over the beach of the first two chapters. In the gull's own shot one of them hangs between the lens and the hero, looking down.</summary>
public partial class GullView : Node3D
{
    readonly Node3D hero; readonly Island isle; readonly Node3D[] birds = new Node3D[5]; float t; static readonly Color White = new(0.93f, 0.94f, 0.95f), Grey = new(0.52f, 0.56f, 0.61f), Black = new(0.06f, 0.06f, 0.07f), Bill = new(0.95f, 0.66f, 0.12f);
    public GullView() { } public GullView(Island i, Node3D h) { isle = i; hero = h; }
    static ArrayMesh Make(Action<SurfaceTool> draw, bool wing = true) { var st = new SurfaceTool(); st.Begin(Mesh.PrimitiveType.Triangles); st.SetUV(new(wing ? 1 : 0, 0)); draw(st); st.GenerateNormals(); return st.Commit(); }
    static void Tri(SurfaceTool s, Vector3 a, Vector3 b, Vector3 c, Color k) { foreach (var p in new[] { a, b, c }) { s.SetColor(k); s.AddVertex(p); } }
    /// <summary>A tube of six sides through rings: where, how wide, how high, colour.</summary>
    static void Body(SurfaceTool s) { (float z, float w, float h, float y, Color c)[] r = { (0.34f, 0.006f, 0.006f, 0.025f, Bill), (0.27f, 0.018f, 0.02f, 0.035f, Bill), (0.262f, 0.036f, 0.04f, 0.04f, White), (0.2f, 0.045f, 0.047f, 0.035f, White), (0.1f, 0.072f, 0.07f, 0.01f, White), (-0.06f, 0.07f, 0.065f, 0, White), (-0.2f, 0.036f, 0.032f, 0.01f, White), (-0.34f, 0.075f, 0.008f, 0.015f, White) }; const int N = 8; for (int i = 0; i + 1 < r.Length; i++) for (int k = 0; k < N; k++) { Vector3 P(int q, int a) { float th = a * Num.Tau / N; return new(MathF.Cos(th) * r[q].w, r[q].y + MathF.Sin(th) * r[q].h, r[q].z); } var a0 = P(i, k); var a1 = P(i, k + 1); var b0 = P(i + 1, k); var b1 = P(i + 1, k + 1); Tri(s, a0, b0, a1, r[i + 1].c); Tri(s, a1, b0, b1, r[i + 1].c); } }
    static void Wing(SurfaceTool s, float side, bool outer) { Vector3 V(float x, float y, float z) => new(x * side, y, z); void Q(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color k) { Tri(s, a, b, c, k); Tri(s, a, c, d, k); } if (!outer) { Q(V(0, 0, 0.09f), V(0.26f, 0.02f, 0.13f), V(0.26f, 0.02f, -0.03f), V(0, 0, -0.08f), Grey); Q(V(0, 0, -0.08f), V(0.26f, 0.02f, -0.03f), V(0.26f, 0.018f, -0.07f), V(0, -0.002f, -0.12f), White); } else { Q(V(0, 0, 0.13f), V(0.2f, 0, 0.06f), V(0.2f, 0, -0.04f), V(0, 0, -0.07f), Grey); Tri(s, V(0.2f, 0, 0.06f), V(0.38f, 0, -0.08f), V(0.2f, 0, -0.04f), Black); } }
    public override void _Ready()
    {
        var mat = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/story/gull.gdshader") }; var body = Make(Body, false); var inner = new[] { Make(s => Wing(s, 1, false)), Make(s => Wing(s, -1, false)) }; var outer = new[] { Make(s => Wing(s, 1, true)), Make(s => Wing(s, -1, true)) };
        for (int i = 0; i < birds.Length; i++) { var b = birds[i] = new Node3D(); b.AddChild(new MeshInstance3D { Mesh = body, MaterialOverride = mat }); for (int k = 0; k < 2; k++) { var a = new Node3D { Position = new((k == 0 ? 1 : -1) * 0.05f, 0.04f, 0.02f) }; a.AddChild(new MeshInstance3D { Mesh = inner[k], MaterialOverride = mat }); var o = new Node3D { Position = new((k == 0 ? 1 : -1) * 0.26f, 0.02f, 0) }; o.AddChild(new MeshInstance3D { Mesh = outer[k], MaterialOverride = mat }); a.AddChild(o); b.AddChild(a); } AddChild(b); }
    }
    public void Draw(float dt, Vector3 eye, bool own)
    {
        t += dt; var c = hero.Position; for (int i = 0; i < birds.Length; i++)
        {
            var b = birds[i]; float w = 0.35f + 0.06f * i, a = t * w * ((i & 1) == 0 ? 1 : -1) + i * 1.9f, r = 7 + 3.5f * i, dir = (i & 1) == 0 ? 1 : -1; Vector3 at = new(c.X + MathF.Cos(a) * r, c.Y + 5.5f + 1.6f * i + 0.5f * MathF.Sin(t * 0.7f + i), c.Z + MathF.Sin(a) * r); float yaw = MathF.Atan2(-MathF.Sin(a) * dir, MathF.Cos(a) * dir), bank = 0.35f * dir, scale = 1;
            if (own && i == 0) { var to = c - eye; float l = to.Length(); to /= l; var side = to.Cross(Vector3.Up).Normalized(); at = eye + to * 0.6f * l + side * (0.12f + 0.04f * MathF.Sin(t * 0.8f + 1)) * l + side.Cross(to) * 0.045f * l; /* a bird over the beach, not a wall before the lens */ yaw = MathF.Atan2(side.X, side.Z) * 1; bank = 0.25f + 0.1f * MathF.Sin(t); scale = 0.03f * l; /* half of what it was: it filled the picture */ }
            b.Position = at; b.Rotation = new(0, yaw, bank); b.Scale = Vector3.One * scale; float gust = MathF.Max(0, MathF.Sin(t * 0.55f + i * 2)), flap = MathF.Sin(t * 9 + i) * 0.5f * gust + 0.12f; for (int k = 0; k < 2; k++) { float s = k == 0 ? 1 : -1; var arm = b.GetChild<Node3D>(1 + k); arm.Rotation = new(0, 0, s * flap); arm.GetChild<Node3D>(1).Rotation = new(0, 0, s * (-0.22f + 0.6f * MathF.Sin(t * 9 + i - 0.9f) * 0.5f * gust)); }
        }
    }
}
