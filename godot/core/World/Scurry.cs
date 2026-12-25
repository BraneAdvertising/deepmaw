using System;
using System.Collections.Generic;

namespace Deepmaw.Core;

/// <summary>The small animals of the beach run from feet, slower than whoever comes, tire after two seconds and walk home when nobody is near. The host moves them as food (Step). An online guest runs the same Step by its own
/// clock (WorldSim.CrabsFollow), so what it eats is guessed where it sees it; Alone is for a picture without rules.</summary>
public sealed class Scurry : ISystem
{
    readonly World w; readonly int[] id; readonly float[] hx, hz, x, z, yaw, wind, haste; readonly bool[] off; float last = -1;
    public int Count => id.Length;
    public Scurry(World world)
    {
        w = world; var l = new List<int>(); var f = w.Food; for (int i = 0; i < f.Count; i++) if (f.Kind[i] == (byte)FoodKind.Animal) l.Add(i);
        int n = l.Count; id = l.ToArray(); hx = new float[n]; hz = new float[n]; x = new float[n]; z = new float[n]; yaw = new float[n]; wind = new float[n]; haste = new float[n]; off = new bool[n]; for (int k = 0; k < n; k++) { x[k] = hx[k] = f.X[id[k]]; z[k] = hz[k] = f.Z[id[k]]; yaw[k] = f.Yaw[id[k]]; wind[k] = Breath; }
    }
    const float Breath = 1.4f; /// <summary>What Food.Form says of an animal: 0 a crab of the beach, 1 a hare, 2 a starfish, 3 a shell (these two lie still). A hare stays more than Meadow metres from the sea.</summary>
    public const byte Hare = 1, Star = 2, Clam = 3; public const float Meadow = 24, Far = 125;
    /// <summary>Number k of them: place, the way its shell points (it walks sideways) and how fast it goes, 0..1.</summary>
    public (float X, float Z, float Yaw, float Haste) At(int k) => (x[k], z[k], yaw[k], haste[k]);
    public void Step(World _, float dt) { last = w.Time; Move(dt, true); }
    /// <summary>For the picture where the rules do not run: does nothing if they do.</summary>
    public void Alone(float dt) { if (w.Time - last < 0.5f && last >= 0) return; Move(MathF.Min(dt, 0.05f), false); }
    void Move(float dt, bool rules)
    {
        var f = w.Food; for (int k = 0; k < id.Length; k++)
        {
            int e = id[k]; if (f.Form[e] >= Star) continue; bool hare = f.Form[e] == Hare; if (!off[k] && ((w.Tick + k) & 7) != 0) continue; if (!f.Alive[e]) { off[k] = false; continue; }
            Monster by = null; float best = 1e9f, s = f.Size[e]; for (int i = 0; i < w.Monsters.Count; i++) { var m = w.Monsters[i]; if (!m.Alive || m.Air) continue; float dx = x[k] - m.X, dz = z[k] - m.Z, d = MathF.Sqrt(dx * dx + dz * dz) - (1.9f * m.R + 0.9f * Growth.Small(m.R) + 3 * s); if (d < best) { best = d; by = m; } }
            float gx, gz, go; if (best < 0)
            {
                off[k] = true; wind[k] = MathF.Max(0, wind[k] - dt); gx = x[k] - by.X; gz = z[k] - by.Z; float d = MathF.Sqrt(gx * gx + gz * gz) + 1e-3f, side = (e & 1) == 0 ? 0.45f : -0.45f; gx /= d; gz /= d; (gx, gz) = (gx - gz * side, gz + gx * side);   // away, and a little to one side
                go = MathF.Min(0.4f * Growth.Speed(by.R), 1.2f + 8 * s) * (wind[k] > 0 ? 1 : 0.25f); float land = w.Island.Inland(x[k] + gx * 0.5f, z[k] + gz * 0.5f); if (hare ? land < Meadow || land > Far : land < 0.6f || land > 34) { float r = MathF.Sqrt(x[k] * x[k] + z[k] * z[k]) + 1e-3f, tx = -z[k] / r, tz = x[k] / r, q = gx * tx + gz * tz < 0 ? -1 : 1; gx = tx * q; gz = tz * q; }   // not into the sea and not up the meadow: along the beach
            }
            else
            {
                if (!off[k]) continue; wind[k] = MathF.Min(Breath, wind[k] + 0.4f * dt); gx = hx[k] - x[k]; gz = hz[k] - z[k]; float d = MathF.Sqrt(gx * gx + gz * gz); if (d < 0.02f) { off[k] = false; haste[k] = 0; continue; } go = best < 2 ? 0 : MathF.Min(0.25f + 2 * s, d / dt); gx /= d; gz /= d;   // it waits until the way is clear
            }
            float l = MathF.Sqrt(gx * gx + gz * gz) + 1e-3f; x[k] += gx / l * go * dt; z[k] += gz / l * go * dt; haste[k] = go > 0.9f ? 1 : go > 0.05f ? 0.6f : 0; if (go > 0.05f) yaw[k] += Math.Clamp(Num.AngDiff(yaw[k], MathF.Atan2(gx, gz) + (hare ? 0 : MathF.PI / 2)), -9 * dt, 9 * dt);
            if (hare && w.Town != null && w.Town.Solid(x[k], w.Island.HeightAt(x[k], z[k]) + 0.3f, z[k])) { x[k] -= gx / l * go * dt; z[k] -= gz / l * go * dt; haste[k] = 0; }
            if (rules) f.Move(e, x[k], w.Island.HeightAt(x[k], z[k]), z[k], yaw[k]);
        }
    }
}
