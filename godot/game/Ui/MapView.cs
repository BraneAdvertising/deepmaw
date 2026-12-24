using System;
using Deepmaw.Core;
using Godot;

namespace Deepmaw.Ui;

/// <summary>What part of the world the small map shows. A hatchling sees its island; from about 100 m of height, or far out at sea, the map goes with the hero and widens with its size, over the islands out to the edge of the world.</summary>
public sealed class MapView
{
    double x, z, half; bool set; double wait;
    /// <summary>Forgets the last match: the next picture starts at the right place without gliding.</summary>
    public void Reset() { set = false; wait = 0; }
    public void Update(HudState s, World w, float hx, float hz, float height, double dt)
    {
        float home = w.Island.R0 * 1.42f, wide = home * MathF.Max(1, 1.4f * height / 100), out_ = MathF.Sqrt(hx * hx + hz * hz); if (out_ > 0.8f * home) wide = MathF.Max(wide, 1.3f * home); double go = Math.Clamp(Math.Max((height - 100) / 120, (out_ / home - 0.8) / 0.4), 0, 1); if (w.Isles == null) { wide = MathF.Max(home, MathF.Min(wide, 6 * home)); }
        double tx = hx * go, tz = hz * go; double k = set ? 1 - Math.Exp(-3 * dt) : 1; set = true; x += (tx - x) * k; z += (tz - z) * k; half = half <= 0 || k >= 1 ? wide : half * Math.Pow(wide / half, k);
        s.MapZoom = (float)(home / half); s.MapX = (float)(x / (2 * home)) + 0.5f; s.MapY = (float)(z / (2 * home)) + 0.5f;   // in the picture of the first island, 0..1
        if ((wait -= dt) > 0) return; wait = 0.25; s.Lands.Clear(); if (w.Isles is not { } I || s.MapZoom > 0.999f) return; float px = (float)(1 / (2 * half)); bool there = I.HomeThere; if (s.HomeGone == there) s.HomeGone = !there;
        foreach (var o in I.All) if (I.There(o.Food)) Put(s, o.X, o.Z, o.R0, o.Town ? 1 : 0, px); foreach (var o in I.Islets) if (I.There(o.Food)) Put(s, o.X, o.Z, o.Size, 0, px);
        s.LandsAt++;
    }
    void Put(HudState s, float ox, float oz, float r, int kind, float px) { float X = (float)(ox - x) * px, Y = (float)(oz - z) * px, R = r * px; if (R < 0.0035f || X * X + Y * Y > (0.5f + R) * (0.5f + R)) return; s.Lands.Add(new() { X = X, Y = Y, R = R, Town = kind == 1 }); }
    /// <summary>A place of the world on the map, 0..1; whoever is outside stands on its rim.</summary>
    public Vector2 At(float ox, float oz) { var v = new Vector2((float)((ox - x) / (2 * half)), (float)((oz - z) / (2 * half))); float l = v.Length(); if (l > 0.46f) v *= 0.46f / l; return v + new Vector2(0.5f, 0.5f); }
}
