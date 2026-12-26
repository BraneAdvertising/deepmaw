using System;
using Godot;

namespace Deepmaw;

/// <summary>What the houses that still stand have been through: a map of the first town, 4 m to the point, of how badly the walls at a place have suffered (red), up to which height (green, 128 m full) and how much of it is burnt (blue). Whatever comes down beside them and every step of a giant is written
/// into it and stays for the match; shaders/city/front.gdshaderinc breaks panes, draws cracks and tears off plaster by it, on whole and on torn houses alike. Only a picture: the rules know nothing of it, each computer paints its own from the falls and blows it works out.</summary>
public sealed class HurtMap
{
    const int N = 456; const float Cell = 4, Half = N * Cell / 2; public const float High = 128;
    readonly byte[] at = new byte[N * N * 4]; Image image; ImageTexture map; bool fresh, on; float next; public int Marks { get; private set; }
    /// <summary>A blow at a place: full strength within half the radius, nothing beyond it.</summary>
    public void Add(float x, float z, float r, float strength, float high, float soot = 0)
    {
        if (strength <= 0.01f || r < 1) return; int i0 = Math.Max(0, (int)((x - r + Half) / Cell)), i1 = Math.Min(N - 1, (int)((x + r + Half) / Cell) + 1), k0 = Math.Max(0, (int)((z - r + Half) / Cell)), k1 = Math.Min(N - 1, (int)((z + r + Half) / Cell) + 1); byte top = (byte)Math.Clamp(high / High * 255, 4, 255);
        for (int k = k0; k <= k1; k++) for (int i = i0; i <= i1; i++)
            {
                float dx = (i + 0.5f) * Cell - Half - x, dz = (k + 0.5f) * Cell - Half - z, d = MathF.Sqrt(dx * dx + dz * dz) / r; if (d >= 1) continue; float s = strength * Math.Clamp(2 - 2 * d, 0, 1); int q = (k * N + i) * 4; float was = at[q] / 255f; at[q] = (byte)(255 * (was + (1 - was) * s)); if (s > 0.08f && at[q + 1] < top) at[q + 1] = top; if (soot > 0) { float b = at[q + 2] / 255f; at[q + 2] = (byte)(255 * (b + (1 - b) * soot * Math.Clamp(1.6f - 1.6f * d, 0, 1))); } fresh = true;
            }
        Marks++;
    }
    /// <summary>Hands it to the card, five times a second at the most.</summary>
    public void Draw(float time, bool wait)
    {
        if (!fresh || Main.Arg("marks") == "0" /* films: the same town without them */ || time < next && time > next - 1 && !wait) return; fresh = false; next = time + 0.2f;
        if (image == null) { image = Image.CreateFromData(N, N, false, Image.Format.Rgba8, at); map = ImageTexture.CreateFromImage(image); } else { image.SetData(N, N, false, Image.Format.Rgba8, at); map.Update(image); }
        if (!on) { on = true; RenderingServer.GlobalShaderParameterSet(Names.Of("town_hurt"), map.GetRid()); RenderingServer.GlobalShaderParameterSet(Names.Of("town_hurt_on"), 1f); }
    }
    public void Free() { if (on) { RenderingServer.GlobalShaderParameterSet(Names.Of("town_hurt_on"), 0f); RenderingServer.GlobalShaderParameterSet(Names.Of("town_hurt"), new Rid()); /* or the card goes on asking for one that is gone */ } on = false; map?.Dispose(); image?.Dispose(); map = null; image = null; }
}
