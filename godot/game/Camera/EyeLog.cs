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
    /// <summary>Where the one it fights stands in a picture of 16 to 9: 0 the middle, 1 the edge, more: out of it, 0 as well when nobody is within 5 R.</summary>
    static float Foe(ChaseCamera c, Monster m, World w)
    {
        Monster foe = null; float bd = 5 * m.R; foreach (var o in w.Monsters) if (o != m && o.Alive && o.R > 0.3f * m.R && c.Fight.Far != 1) { float d = MathF.Sqrt((o.X - m.X) * (o.X - m.X) + (o.Z - m.Z) * (o.Z - m.Z)); if (d < bd) { bd = d; foe = o; } } if (foe == null) return 0;
        var q = c.GlobalTransform.AffineInverse() * new Vector3(foe.X, foe.Y + 1.15f * foe.R, foe.Z); if (q.Z >= 0) return 9; float t = MathF.Tan(Mathf.DegToRad(c.Fov) / 2) * -q.Z; return MathF.Min(9, MathF.Max(MathF.Abs(q.X) / (t * 16 / 9), MathF.Abs(q.Y) / t));
    }
    /// <summary>A wall between the eye and the hero's middle.</summary>
    static bool Hid(ChaseCamera c, Monster m, World w) { if (w.Town == null) return false; var a = new Vector3(m.X, m.Y + 1.35f * m.R, m.Z); for (int i = 1; i < 24; i++) { var q = a.Lerp(c.Eye, i / 24f); if (w.Town.Solid(q.X, q.Y, q.Z)) return true; } return false; }
    public static void Put(ChaseCamera c, Monster m, World w, float blend)
    {
        if (!asked) { asked = true; if (Main.Arg("eyelog") is string f) { to = new StreamWriter(f); to.WriteLine("t,r,mass,stomach,arm,eye,zoom,far,close,burst,room,swing,lift,form,stage,near,farplane,fov,ball,hidden,air,depth,y,held,out,pr,foe,within,hid,dist,ray,ex,ey,ez,slid"); } } if (to == null) return;
        float r = Num.Lerp(m.PrevR, m.R, blend); var p = new Vector3(Num.Lerp(m.PrevX, m.X, blend), Num.Lerp(m.PrevY, m.Y, blend) + 1.35f * r, Num.Lerp(m.PrevZ, m.Z, blend)); var k = CultureInfo.InvariantCulture;
        to.WriteLine(string.Create(k, $"{w.Time:F3},{r:R},{m.Mass:R},{m.Stomach / m.Mass:F4},{c.Arm / r:F4},{(p - c.GlobalPosition).Dot(-c.GlobalBasis.Z) / r:F4},{c.Zoom:F3},{c.Fight.Far:F3},{c.Fight.Close:F3},{m.Burst:F3},{c.Room:F3},{c.Turned.X:F3},{c.Turned.Y:F3},{m.Form},{Ladder.StageOf(r)},{c.Near:F2},{c.Far:F0},{c.Fov:F1},{Ball.K:R},{(m.Hidden ? 1 : 0)},{(m.Air ? 1 : 0)},{m.Depth / r:F2},{m.Y / r:F2},{(m.Carried ? 1 : 0)},{(w.Isles?.Skies is { Out: true } ? 1 : 0)},{m.PrevR:R},{Foe(c, m, w):F2},{(w.Town != null && w.Town.Within(c.Eye.X, c.Eye.Y, c.Eye.Z) ? 1 : 0)},{(Hid(c, m, w) ? 1 : 0)},{p.DistanceTo(c.Eye) / r:F4},{(m.Powers.Active(Power.Ray) ? 1 : 0)},{(c.Eye.X - p.X) / r:F4},{(c.Eye.Y - p.Y) / r:F4},{(c.Eye.Z - p.Z) / r:F4},{c.Slid / r:F3}"));
        if ((w.Tick & 1023) == 0) to.Flush();
    }
}
