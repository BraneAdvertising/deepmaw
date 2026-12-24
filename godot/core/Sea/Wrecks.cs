using System;
using System.Collections.Generic;

namespace Deepmaw.Core;

/// <summary>What lies on the sea bed for whoever dives: a freighter broken in two, fishing boats, aeroplanes, the bones of whales. Worth finding: they feed well for their size.
/// Only the seed decides where, so every PC has the same ones.</summary>
public sealed class Wrecks
{
    public enum Kind : byte { Bow, Stern, Trawler, Plane, Bones }
    public const int Kinds = 5; public const FoodKind Iron = (FoodKind)31;
    /// <param name="Lean">how far it lies over on its side</param><param name="Pitch">how the bed slopes along it</param>
    public readonly record struct Wreck(Kind Kind, float X, float Y, float Z, float Yaw, float Lean, float Pitch, float Long, int Food);
    public readonly List<Wreck> All = new();
    static readonly (Kind kind, float len, float from, float to, int count)[] plan = { (Kind.Bow, 34, 24, 40, 2), (Kind.Trawler, 15, 9, 20, 4), (Kind.Plane, 11, 12, 26, 3), (Kind.Bones, 17, 30, 52, 3) };

    public Wrecks(World w, uint seed)
    {
        var isle = w.Island; var r = new Rng(seed * 4637 + 77); foreach (var (kind, len, from, to, count) in plan) for (int n = 0; n < count; n++) for (int t = 0; t < 60; t++)
                {
                    float th = r.Range(0, Num.Tau), want = r.Range(from, to), d = isle.CoastAt(th) + 40; while (d < isle.Half - 60 && isle.HeightAt(MathF.Cos(th) * d, MathF.Sin(th) * d) > -want) d += 4; float x = MathF.Cos(th) * d, z = MathF.Sin(th) * d; if (d >= isle.Half - 60 || MathF.Abs(x) > isle.Half - 60 || MathF.Abs(z) > isle.Half - 60 || All.Exists(o => (o.X - x) * (o.X - x) + (o.Z - z) * (o.Z - z) < 130 * 130)) continue;
                    float yaw = r.Range(0, Num.Tau); Lay(kind, x, z, yaw, r.Range(-0.45f, 0.45f), len); if (kind == Kind.Bow) { float far = 0.95f * len, a = yaw + r.Range(-0.35f, 0.35f); Lay(Kind.Stern, x - MathF.Sin(a) * far, z - MathF.Cos(a) * far, yaw + r.Range(-0.9f, 0.9f), r.Range(-0.5f, 0.5f), len); }
                    break;
                }
        void Lay(Kind k, float x, float z, float yaw, float lean, float len)
        {
            float s = MathF.Sin(yaw), c = MathF.Cos(yaw), h = 0.35f * len, y0 = isle.HeightAt(x - s * h, z - c * h), y1 = isle.HeightAt(x + s * h, z + c * h), y = 0.5f * (y0 + y1), size = MathF.Max(0.2f * len, Reef.Reach(-y)); int f = w.Food.Add(Iron, x, y, z, yaw, size, (k == Kind.Bones ? 0.15f : 0.3f) * Growth.MassOf(0.2f * len) / Growth.MassOf(size)); All.Add(new Wreck(k, x, y, z, yaw, k == Kind.Bones ? 0.3f * lean : lean, MathF.Atan2(y0 - y1, 2 * h), len, f));
        }
    }
}
