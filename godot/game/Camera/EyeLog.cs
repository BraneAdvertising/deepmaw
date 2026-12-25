using System;
using System.Globalization;
using System.IO;
using Deepmaw.Core;
using Godot;

namespace Deepmaw;

/// <summary>--eyelog=FILE: one line for each picture with everything that decides how large the world looks (eye: how deep in the picture the hero stands, in its R), to find where it seems to rush away (docs/FEEDBACK36.md, 9 and 13). tools/port/eyelog.py reads it. For the whole climb in reasonable time: --headless --fixed-fps 60.</summary>
public static class EyeLog
{
    static StreamWriter to; static bool asked;
    public static void Put(ChaseCamera c, Monster m, World w, float blend)
    {
        if (!asked) { asked = true; if (Main.Arg("eyelog") is string f) { to = new StreamWriter(f); to.WriteLine("t,r,mass,stomach,arm,eye,zoom,far,close,burst,room,swing,lift,form,stage,near,farplane,fov,ball,hidden,air,depth,y,held,out,pr"); } } if (to == null) return;
        float r = Num.Lerp(m.PrevR, m.R, blend); var p = new Vector3(Num.Lerp(m.PrevX, m.X, blend), Num.Lerp(m.PrevY, m.Y, blend) + 1.35f * r, Num.Lerp(m.PrevZ, m.Z, blend)); var k = CultureInfo.InvariantCulture;
        to.WriteLine(string.Create(k, $"{w.Time:F3},{r:R},{m.Mass:R},{m.Stomach / m.Mass:F4},{c.Arm / r:F4},{(p - c.GlobalPosition).Dot(-c.GlobalBasis.Z) / r:F4},{c.Zoom:F3},{c.Fight.Far:F3},{c.Fight.Close:F3},{m.Burst:F3},{c.Room:F3},{c.Turned.X:F3},{c.Turned.Y:F3},{m.Form},{Ladder.StageOf(r)},{c.Near:F2},{c.Far:F0},{c.Fov:F1},{Ball.K:R},{(m.Hidden ? 1 : 0)},{(m.Air ? 1 : 0)},{m.Depth / r:F2},{m.Y / r:F2},{(m.Carried ? 1 : 0)},{(w.Isles?.Skies is { Out: true } ? 1 : 0)},{m.PrevR:R}"));
        if ((w.Tick & 1023) == 0) to.Flush();
    }
}
