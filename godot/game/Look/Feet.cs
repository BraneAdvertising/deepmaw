using System;
using Godot;

namespace Deepmaw;

/// <summary>The soft shade under everything that stands on the ground: cars, people, trees. The sun's shadow lies elsewhere or is not there at all (in the shade of houses, in rain, at night), and without this a car hovers. One draw call for all of them, on every level of graphics;
/// whoever draws the things tells it each picture what stands where (Put), and it is sent once (End).</summary>
public partial class Feet : Node3D
{
    const int Most = 1500; static Feet now; readonly float[] buf = new float[Most * 16]; MultiMesh mesh; int n; static Vector3 eye, dir; static float focal, dark = 1; static bool sunny; static Vector3 sun; static readonly float Strength = Main.ArgF("feet", 1);
    public static int Count => now?.n ?? 0;
    public override void _Ready()
    {
        now = this; var q = new PlaneMesh { Size = new Vector2(2, 2) }; q.Material = Surfaces.Mat("fx/foot"); mesh = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseCustomData = true, Mesh = q, InstanceCount = Most, VisibleInstanceCount = 1 };
        AddChild(new MultiMeshInstance3D { Name = "Feet", Multimesh = mesh, CustomAabb = Herd.Wide, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
    }
    public override void _ExitTree() { if (now == this) now = null; }
    /// <summary>Before the first Put of a picture. sunless: 0 a clear day .. 1 no sun at all; in the sun the true shadow does most of it.</summary>
    public static void Begin(Camera3D cam, float sunless, Vector3 toSun) { if (now == null) return; sun = toSun; sunny = sunless < .7f; now.n = 0; eye = cam.GlobalPosition; dir = -cam.GlobalBasis.Z; focal = 540 / MathF.Tan(cam.Fov * MathF.PI / 360); dark = Strength * Mathf.Lerp(.55f, 1, sunless); }
    /// <summary>A patch at this place of the ground; wide, deep: half its sides in metres, the soft edge included; soft: metres of that edge, 0: a round one; k: how dark.</summary>
    public static void Put(float x, float y, float z, float yaw, float wide, float deep, float soft, float k, float nx = 0, float nz = 0)
    {
        if (now is not { } f || f.n >= Most || Strength <= 0) return; float dx = x - eye.X, dy = y - eye.Y, dz = z - eye.Z, big = MathF.Max(wide, deep), d = MathF.Sqrt(dx * dx + dy * dy + dz * dz) + .01f, px = big * focal / d; if (px < 7 || dx * dir.X + dy * dir.Y + dz * dir.Z < -big) return;
        k *= (sunny && SkyShare.Dark(x, y + .5f, z, sun) ? Strength : dark) * Mathf.SmoothStep(7, 16, px); float s = MathF.Sin(yaw), c = MathF.Cos(yaw); int o = f.n++ * 16; var a = f.buf; a[o] = c * wide; a[o + 1] = 0; a[o + 2] = s * deep; a[o + 3] = x; a[o + 4] = (nx * c - nz * s) * wide; a[o + 5] = 1; a[o + 6] = (nx * s + nz * c) * deep; a[o + 7] = y + .02f; a[o + 8] = -s * wide; a[o + 9] = 0; a[o + 10] = c * deep; a[o + 11] = z;
        a[o + 12] = k; a[o + 13] = soft > 0 ? 1 : 0; a[o + 14] = MathF.Min(1, soft / wide); a[o + 15] = MathF.Min(1, soft / deep);
    }
    /// <summary>A monster in the shade of a house; in the open its own shadow or FootShade does it.</summary>
    public static void Body(Core.Monster m, float x, float z, float ground) { if (!m.Alive || m.R > 12 || m.Depth > .2f * m.R) return; float off = MathF.Max(0, m.Y - ground) / m.R; if (off > 1 || sunny && !SkyShare.Dark(x, ground + m.R, z, sun)) return; Put(x, ground, z, m.Yaw, 1.05f * m.R, 1.35f * m.R, 0, (sunny ? .85f : .55f /* FootShade gives the rest */) * (1 - off)); }
    /// <summary>Is a patch of this half width here worth anything?</summary>
    public static bool Near(float x, float y, float z, float big) { x -= eye.X; y -= eye.Y; z -= eye.Z; return now != null && big * big * focal * focal > 49 * (x * x + y * y + z * z); }
    /// <summary>After the last one.</summary>
    public static void End()
    {
        if (now is not { } f) return; if (f.n > 0) RenderingServer.MultimeshSetBuffer(f.mesh.GetRid(), f.buf); f.mesh.VisibleInstanceCount = Math.Max(1, f.n); if (f.n == 0) { Array.Clear(f.buf, 0, 16); RenderingServer.MultimeshSetBuffer(f.mesh.GetRid(), f.buf); }
    }
}
