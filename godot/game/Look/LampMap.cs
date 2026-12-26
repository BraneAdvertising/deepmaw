using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;

namespace Deepmaw;

/// <summary>A small picture of the town from above: how much lamp light there is at each place, for trees and walls beside the street lamps (shaders/look/lamp_light.gdshaderinc). Made anew by another thread when lamps have fallen.</summary>
public sealed class LampMap
{
    const int N = 1024; const float Reach = 11; readonly List<(Vector3 at, float yaw)> all; readonly float x0, z0, side; ImageTexture pic; Task<Image> work; bool stale; float wait; public static readonly bool On = Main.ArgF("lampmap", 1) > 0;
    public LampMap(List<(Vector3 at, float yaw)> places, bool[] gone)
    {
        all = places; if (all.Count == 0 || !On) return; float a = 1e9f, b = -1e9f, c = 1e9f, d = -1e9f; foreach (var (p, _) in all) { a = MathF.Min(a, p.X); b = MathF.Max(b, p.X); c = MathF.Min(c, p.Z); d = MathF.Max(d, p.Z); }
        side = MathF.Max(b - a, d - c) + 2 * Reach + 8; x0 = (a + b) / 2 - side / 2; z0 = (c + d) / 2 - side / 2; using var im = Make(all, gone, x0, z0, side); pic = ImageTexture.CreateFromImage(im);
        RenderingServer.GlobalShaderParameterSet(Names.Of("look_lamps"), pic); RenderingServer.GlobalShaderParameterSet(Names.Of("look_lamps_at"), new Vector4(x0 + side / 2, z0 + side / 2, 1 / side, 1));
    }
    static Image Make(List<(Vector3 at, float yaw)> all, bool[] gone, float x0, float z0, float side)
    {
        var o = new byte[N * N]; float m = side / N; int r = (int)MathF.Ceiling(Reach / m); for (int i = 0; i < all.Count; i++)
        {
            if (i < gone.Length && gone[i]) continue; var (at, yaw) = all[i]; float x = (at.X + MathF.Sin(yaw) * Lamps.Reach - x0) / m - .5f, z = (at.Z + MathF.Cos(yaw) * Lamps.Reach - z0) / m - .5f; int cx = (int)x, cz = (int)z;
            for (int v = Math.Max(0, cz - r); v <= Math.Min(N - 1, cz + r); v++) for (int u = Math.Max(0, cx - r); u <= Math.Min(N - 1, cx + r); u++) { float d = MathF.Sqrt((u - x) * (u - x) + (v - z) * (v - z)) * m; if (d >= Reach) continue; float k = 1 - d / Reach; k = k * k / (1 + d * d / 30); int j = v * N + u; o[j] = (byte)Math.Min(255, o[j] + 230 * k); }
        }
        return Image.CreateFromData(N, N, false, Image.Format.R8, o);
    }
    /// <summary>A lamp has fallen or stands again.</summary>
    public void Changed() => stale = true;
    public void Step(bool[] gone, float dt)
    {
        if (pic == null) return; if (work is { IsCompleted: true }) { if (work.IsCompletedSuccessfully) { pic.Update(work.Result); work.Result.Dispose(); } work = null; } if ((wait -= dt) > 0 || !stale || work != null) return;
        wait = .4f; stale = false; var now = (bool[])gone.Clone(); work = Crew.Run(() => Make(all, now, x0, z0, side));
    }
    public void End() { if (pic != null) RenderingServer.GlobalShaderParameterSet(Names.Of("look_lamps_at"), Vector4.Zero); }
}
