using System;

namespace Deepmaw.Core;

/// <summary>Something that is no monster runs into the cars of the town: a made car, a train, a rolling boulder.</summary>
public sealed partial class Crowd
{
    /// <summary>Is there a car within so many metres?</summary>
    public bool CarAt(float x, float z, float r) { for (int i = 0; i < Cars; i++) { float dx = Cx[i] - x, dz = Cz[i] - z; if (dx * dx + dz * dz < (r + 2.6f) * (r + 2.6f) && food.Alive[CarFood[i]] && Aside(i, dx, dz) < r) return true; } return false; }
    float Aside(int i, float dx, float dz) { float s = MathF.Sin(Cyaw[i]), c = MathF.Cos(Cyaw[i]), a = MathF.Max(0, MathF.Abs(dx * s + dz * c) - Half(CarKind[i])), b = MathF.Max(0, MathF.Abs(dx * c - dz * s) - Wide(CarKind[i])); return MathF.Sqrt(a * a + b * b); }
    /// <summary>A body as long and wide as that goes there with that speed: whatever car it meets is thrown aside, by weight. Gives the share of its speed that it keeps.</summary>
    public float Ram(float x, float z, float yaw, float half, float wide, float vx, float vz, float tons)
    {
        float keeps = 1, s = MathF.Sin(yaw), c = MathF.Cos(yaw), v = MathF.Sqrt(vx * vx + vz * vz); if (v < 1) return 1; for (int i = 0; i < Cars; i++)
        {
            float dx = Cx[i] - x, dz = Cz[i] - z, far = half + 7; if (dx * dx + dz * dz > far * far || !food.Alive[CarFood[i]]) continue; float along = Math.Clamp(dx * s + dz * c, -half, half), px = s * along, pz = c * along; if (Aside(i, dx - px, dz - pz) > wide) continue; float ox = dx - px, oz = dz - pz, o = MathF.Sqrt(ox * ox + oz * oz) + 1e-3f, into = (vx * ox + vz * oz) / o; if (into < 0.8f || rammed.TryGetValue(i, out float at) && time - at < 0.8f) continue; rammed[i] = time;
            float other = 1.2f * Weight(CarKind[i]), k = 2 * tons / (tons + other); Hit(i, ox / o * into * 0.75f * k + 0.2f * vx * k, 0.8f + 0.12f * into * k, oz / o * into * 0.75f * k + 0.2f * vz * k, into > 4); keeps *= 1 - 0.45f * other / (tons + other);
        }
        return keeps;
    }
    /// <summary>People in the way of something that comes along the street: whoever stands less than a second before it leaps to the side; whoever it still touches is pushed off, tumbles and gets up again. How many.</summary>
    public int Part(float x, float z, float yaw, float half, float wide, float vx, float vz)
    {
        float v = MathF.Sqrt(vx * vx + vz * vz); if (v < 2.5f) return 0; float ux = vx / v, uz = vz / v, s = MathF.Abs(MathF.Sin(yaw) * ux + MathF.Cos(yaw) * uz), front = half * s + wide * (1 - s), side = wide * s + half * (1 - s), ahead = front + MathF.Min(13, 0.8f * v); int n = 0;
        for (int i = 0; i < People; i++)
        {
            float dx = X[i] - x, dz = Z[i] - z; if (dx * dx + dz * dz > (ahead + 2) * (ahead + 2) || Air[i] > 0 || Inside[i] == 2 || down[i] > 0 || !food.Alive[PersonFood[i]] || food.Held[PersonFood[i]] > time) continue; float along = dx * ux + dz * uz, off = dz * ux - dx * uz; if (along < -front || along > ahead || MathF.Abs(off) > side + 0.45f) continue;
            bool hit = along < front + 0.4f; float way = off >= 0 ? 1 : -1, k = hit ? MathF.Min(7, 2.5f + 0.35f * v) : 3.6f; Vx[i] = -uz * way * k + (hit ? 0.35f * vx : 0); Vz[i] = ux * way * k + (hit ? 0.35f * vz : 0); py[i] = hit ? 3.2f : 2.4f; Air[i] = 0.01f; Inside[i] = 0; thrown++; Sits[i] = Stands[i] = false; over[i] = 0; Do(i, Deed.Fly, 0); Fear[i] = 1; n++;
        }
        return n;
    }
    /// <summary>A strong magnet: the cars round it slide and leap to it. True: one moved.</summary>
    public bool Drawn(float x, float z, float reach, float strength)
    {
        bool any = false; for (int i = 0; i < Cars; i++) { float dx = x - Cx[i], dz = z - Cz[i], d = MathF.Sqrt(dx * dx + dz * dz); if (d > reach || !food.Alive[CarFood[i]] || d < 1.5f + Half(CarKind[i])) continue; float v = MathF.Min(13, strength * (1.25f - d / reach)) / MathF.Sqrt(Weight(CarKind[i])); if (v < 1.5f) continue; Hit(i, dx / d * v, d > 5 ? 0.45f * v : 0.4f, dz / d * v, false); any = true; } return any;
    }
    readonly System.Collections.Generic.Dictionary<int, float> rammed = new(); float time; internal void Clocked(float now) => time = now;
}
