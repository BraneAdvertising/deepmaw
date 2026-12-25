using System;
using Deepmaw.Core;
using Godot;

namespace Deepmaw;

/// <summary>The coasts of all islands beyond the first one as three small textures (core/Sea/Coasts.cs), read by shore.gdshaderinc: made once for a world, shared by the sea and by the sand of the islands.</summary>
public sealed class CoastTables
{
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Coasts, CoastTables> made = new();
    public static CoastTables Of(Coasts c) => made.GetValue(c, k => new CoastTables(k));
    readonly Coasts coasts; readonly float[] info; readonly ImageTexture near, line, data; int turn;
    CoastTables(Coasts c)
    {
        coasts = c; near = Make(c.Near, 2, c.Side, c.Side, Image.Format.Rg8); line = Make(c.Line, 4, Coasts.Rim, c.Line.Length / Coasts.Rim, Image.Format.Rf);
        info = new float[c.Count * 8]; for (int k = 0; k < c.Count; k++) { var (x, z, r, yaw) = c.Of(k); int o = k * 8; info[o] = x; info[o + 1] = z; info[o + 2] = r; info[o + 3] = c.There(k) ? c.RowOf(k) : -1; info[o + 4] = yaw; }
        data = ImageTexture.CreateFromImage(Info());
    }
    static ImageTexture Make(Array from, int size, int w, int h, Image.Format f) { var b = new byte[from.Length * size]; Buffer.BlockCopy(from, 0, b, 0, b.Length); return ImageTexture.CreateFromImage(Image.CreateFromData(w, h, false, f, b)); }
    Image Info() { var b = new byte[info.Length * 4]; Buffer.BlockCopy(info, 0, b, 0, b.Length); return Image.CreateFromData(2, coasts.Count, false, Image.Format.Rgbaf, b); }
    public void Give(ShaderMaterial m) { m.SetShaderParameter(Names.Of("isle_near"), near); m.SetShaderParameter(Names.Of("isle_line"), line); m.SetShaderParameter(Names.Of("isle_info"), data); m.SetShaderParameter(Names.Of("isle_reach"), coasts.Reach); }
    /// <summary>An island that was swallowed has no surf any more: a few are looked at in each picture.</summary>
    public void Look() { bool any = false; for (int i = 0; i < 1024; i++) { turn = (turn + 1) % coasts.Count; int o = turn * 8 + 3; if (info[o] >= 0 && !coasts.There(turn)) { info[o] = -1; any = true; } } if (any) data.Update(Info()); }
}
