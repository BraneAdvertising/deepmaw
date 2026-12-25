using System;
using Deepmaw.Core;
using Godot;

namespace Deepmaw;

/// <summary>Blood that stays, only drawn: drops on road and walls where a bite or a hard blow lands, and a pool under who is badly hurt and stands still. Colours: core/Body/Blood.cs.
/// Never more than Stains marks: a new one takes the place of the oldest, so a long fight costs no more than a short one. Nothing stays on water, and rain washes the rest away in seconds.</summary>
public partial class Fx
{
    public const int Stains = 36; /* on Low 14 */ int Kept => Amount < 0.7f ? 14 : Stains; struct Stain { public Vector3 At, X, Y; public Color C; public float Age, Life, Wait, From, To, Grow, Look; public bool On, Pool, Wall; } readonly Stain[] stains = new Stain[Stains]; int nextStain, stainWarm; MultiMeshInstance3D blots; readonly float[] blotBuf = new float[Stains * 20];
    /// <summary>For pictures and tests: how many lie there now, and how many have been made.</summary>
    public int StainsNow { get; private set; } public int StainsMade { get; private set; } public bool Staining = true;
    readonly (int Pool, float Next, Vector3 At)[] bleeds = new (int, float, Vector3)[64];
    /// <summary>Two shapes out of the noise the other marks use: a pool with a ragged rim, and a spatter of drops.</summary>
    void MakeStains()
    {
        const int Px = 128; var a = Image.CreateEmpty(2 * Px, Px, false, Image.Format.Rgba8); var f = new FastNoiseLite { Seed = 5, Frequency = 0.035f, FractalOctaves = 4 };
        for (int k = 0; k < 2; k++)
        {
            for (int y = 0; y < Px; y++) for (int x = 0; x < Px; x++)
            {
                float u = (x - 63.5f) / 64, v = (y - 63.5f) / 64, r = MathF.Sqrt(u * u + v * v), n = f.GetNoise2D(x, y), rim = Num.Clamp01((1 - r) * 6), body = Num.Clamp01(((k == 0 ? 0.72f : 0.30f) - r + 0.45f * n) * 9), drops = Num.Clamp01((f.GetNoise2D(3.1f * x + 300 * k + 90, 3.1f * y) - 0.16f - 0.25f * r) * 14);
                a.SetPixel(x + k * Px, y, new Color(1, 1, 1, 0.92f * rim * MathF.Max(body, drops * (k == 0 ? 0.8f : 1))));
            }
        }
        a.GenerateMipmaps(); var m = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/fx/stain.gdshader"), RenderPriority = -5 }; m.SetShaderParameter(Names.Of("shapes"), ImageTexture.CreateFromImage(a));
        AddChild(blots = new MultiMeshInstance3D { Multimesh = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, UseCustomData = true, Mesh = new PlaneMesh { Size = new Vector2(2, 2) }, InstanceCount = Stains, VisibleInstanceCount = 1 }, MaterialOverride = m, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = new Aabb(-50000, -400, -50000, 100000, 800, 100000) }); blots.Multimesh.SetInstanceTransform(0, new Transform3D(Basis.Identity, new Vector3(0, -390, 0)));   // drawn once while the game loads
    }
    /// <summary>n: the way out of the surface. size: half its width in metres when it has spread. Returns its number.</summary>
    int Leave(Vector3 at, Vector3 n, float size, in Core.Body.Blood b, bool pool, float wait, float grow)
    {
        int i = nextStain++ % Kept; ref var q = ref stains[i]; StainsMade++; var y = n.Normalized(); var x = (MathF.Abs(y.Y) > 0.9f ? new Vector3(MathF.Cos(U() * 6.3f), 0, MathF.Sin(U() * 6.3f)) : Vector3.Up).Cross(y).Normalized();
        q.On = true; q.Age = 0; q.Wait = wait; q.Grow = grow; q.Life = 150; q.From = (pool ? 0.3f : 0.75f) * size; q.To = size; q.Pool = pool; q.Wall = y.Y < 0.7f; q.At = at + y * 0.06f; q.X = x; q.Y = y; q.C = Film(b); return i;
    }
    /// <summary>What a thin film of it leaves of the ground's light: red lets red through, green green, oil next to nothing.</summary>
    static Color Film(in Core.Body.Blood b) { var c = b.Drop; float m = MathF.Max(c.R, MathF.Max(c.G, c.B)), k = (0.42f * MathF.Min(1, m / 0.05f) + m) / m; return new Color(c.R * k, c.G * k, c.B * k); }
    /// <summary>For measuring only.</summary>
    public void ShowStains(bool on) { blots.Visible = on; }
    bool Dry(float x, float z) => Ground(x, z) > 0.15f;
    /// <summary>A wound is torn open at a place, way: where it flies to. r: size of who bleeds, k: how hard, 0 to 1.</summary>
    void Splatter(Vector3 at, Vector3 way, float r, float k, in Core.Body.Blood b)
    {
        if (!Staining || r is < 0.5f or > 150) return; var d = new Vector3(way.X, 0, way.Z).Normalized(); float s = (0.25f + 0.35f * k) * r;
        for (int i = 0; i < 2; i++) { var p = at + d * R(0.3f, 1.3f) * r + new Vector3(N(), 0, N()) * 0.4f * r; if (Dry(p.X, p.Z)) { p.Y = Ground(p.X, p.Z); Leave(p, Vector3.Up, s * R(0.7f, 1.2f), b, false, 0.35f + 0.1f * MathF.Sqrt(r), 0.2f); } }
        if (w0?.Town is not { } streets) return; for (int side = -1; side <= 1; side += 2) for (float far = 0.4f * r; far < 2.4f * r; far += MathF.Max(0.4f, 0.15f * r))   // the first wall before or behind it
        {
            var p = at + d * side * far; if (!streets.Solid(p.X, p.Y, p.Z)) continue; var was = p - d * side * MathF.Max(0.4f, 0.15f * r); for (int n = 0; n < 6; n++) { var mid = (p + was) / 2; if (streets.Solid(mid.X, mid.Y, mid.Z)) p = mid; else was = mid; } bool alongX = streets.Solid(p.X, p.Y, was.Z); Leave(p, alongX ? new Vector3(-MathF.Sign(d.X * side), 0, 0) : new Vector3(0, 0, -MathF.Sign(d.Z * side)), s * R(0.8f, 1.3f), b, false, 0.15f, 0.15f); break;
        }
    }
    /// <summary>A torn piece comes down there after so many seconds.</summary>
    public void Lies(Vector3 at, float size, float after, in Core.Body.Blood b) { if (Staining && size is > 0.1f and < 60 && Dry(at.X, at.Z)) { at.Y = Ground(at.X, at.Z); Leave(at, Vector3.Up, 1.3f * size, b, true, after, 1.5f); } }
    /// <summary>Who has lost more than half of its health drips; if it stays where it is, one pool grows instead of many.</summary>
    void Drip(Monster m, float health, float dt)
    {
        if (!Staining || health > 0.5f || m.R is < 0.5f or > 150 || m.Id >= bleeds.Length) return; ref var q = ref bleeds[m.Id]; if ((q.Next -= dt) > 0) return; q.Next = 0.9f + health; if (m.Air || m.Depth > 0.1f * m.R || !Dry(m.X, m.Z)) return;
        var at = new Vector3(m.X, Ground(m.X, m.Z), m.Z); ref var pool = ref stains[q.Pool]; if (pool.On && q.At != Vector3.Zero && q.At.DistanceTo(at) < 0.6f * m.R && pool.Pool && pool.At.DistanceTo(q.At) < 0.3f) { pool.To = MathF.Min(pool.To + 0.09f * m.R, 0.95f * m.R); pool.Age = MathF.Min(pool.Age, 20); return; }
        q.At = at; q.Pool = Leave(at, Vector3.Up, 0.28f * m.R, Core.Body.Blood.Of(m.Species), true, 0.3f, 2);
    }
    void Stay(float dt)
    {
        if (stainWarm < 3) { if (++stainWarm == 3) blots.Multimesh.VisibleInstanceCount = 0; return; } int n = 0, o = 0; for (int i = 0; i < Stains; i++)
        {
            ref var q = ref stains[i]; if (!q.On) continue; q.Age += dt * (1 + 9 * MathF.Min(1, Wetness)); if (q.Age > q.Life) { q.On = false; continue; } n++; float t = q.Age - q.Wait; if (t < 0) continue;
            if (q.Wall && (q.Look -= dt) <= 0) { q.Look = 0.5f; var p = q.At - q.Y * 0.4f; if (w0?.Town == null || !w0.Town.Solid(p.X, p.Y, p.Z)) { q.On = false; continue; } }   // the wall it was on is gone
            q.From = Num.Damp(q.From, q.To, 1 / q.Grow, dt); var x = q.X * q.From; var z = q.X.Cross(q.Y) * q.From; int k = o++ * 20;
            blotBuf[k] = x.X; blotBuf[k + 1] = q.Y.X; blotBuf[k + 2] = z.X; blotBuf[k + 3] = q.At.X; blotBuf[k + 4] = x.Y; blotBuf[k + 5] = q.Y.Y; blotBuf[k + 6] = z.Y; blotBuf[k + 7] = q.At.Y; blotBuf[k + 8] = x.Z; blotBuf[k + 9] = q.Y.Z; blotBuf[k + 10] = z.Z; blotBuf[k + 11] = q.At.Z;
            blotBuf[k + 12] = q.C.R; blotBuf[k + 13] = q.C.G; blotBuf[k + 14] = q.C.B; blotBuf[k + 15] = 1; blotBuf[k + 16] = 0.95f * Num.Clamp01(8 * t) * (1 - Num.Smooth(0.6f, 1, q.Age / q.Life)); blotBuf[k + 17] = q.Pool ? 0 : 1;
        }
        StainsNow = n; blots.Multimesh.VisibleInstanceCount = o; if (o > 0) RenderingServer.MultimeshSetBuffer(blots.Multimesh.GetRid(), blotBuf);
    }
}
