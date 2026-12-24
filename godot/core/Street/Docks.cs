using System;
using System.Collections.Generic;

namespace Deepmaw.Core;

/// <summary>Work behind the quays (core/City/Suburb.cs, Port): dockers mend nets, carry and talk, lorries drive to and fro along the quay. Dockers are people of the crowd like the beach guests (Beach.cs), but in any weather, fewer at night;
/// a lorry is food of its own and drives off to the far end when a monster comes.</summary>
public sealed partial class Crowd
{
    public const int Dockers = 28, MostLorries = 2; /// <summary>From this number on people are dockers, up to the last.</summary>
    public int FirstDocker { get; private set; }
    /// <summary>Where piles of nets and boxes lie: place and way.</summary>
    public readonly List<(float X, float Z, float Yaw)> Nets = new();
    /// <summary>Lorries: place, way, speed, number in Food.</summary>
    public float[] Lx = Array.Empty<float>(), Lz = Array.Empty<float>(), Lyaw = Array.Empty<float>(), Lv = Array.Empty<float>(); public int[] LorryFood = Array.Empty<int>(); float[] lat = Array.Empty<float>(), lwait = Array.Empty<float>(); (float X, float Z, float Dx, float Dz, float Long)[] run = Array.Empty<(float, float, float, float, float)>(); sbyte[] lway = Array.Empty<sbyte>();
    static bool Late(World w) => w.Setup is { } s && s.Hour is > 21.5f or < 6;
    readonly List<(float X, float Z, float Ox, float Oz)> quays = new();
    /// <summary>The quays of the town and which way is the water; how many dockers there are.</summary>
    int FindQuays(World w)
    {
        foreach (var b in town.Buildings) if (Kind.Of(b.Shape) is { Name: "quay" }) { int t = Kind.Turn(b.Shape); quays.Add((b.X, b.Z, t == 1 ? 1 : t == 3 ? -1 : 0, t == 0 ? 1 : t == 2 ? -1 : 0)); } return quays.Count == 0 ? 0 : Late(w) ? Dockers / 4 : Dockers;
    }
    bool Dry(float x, float z) => town.Island.Inland(x, z) > 5 && !town.Solid(x, town.Island.HeightAt(x, z) + 1, z) && !town.Solid(x + 0.8f, town.Island.HeightAt(x, z) + 1, z) && !town.Solid(x, town.Island.HeightAt(x, z) + 1, z + 0.8f);
    void OpenDocks(int from, int k0, int n, int street)
    {
        FirstDocker = from; var g = new Rng(0xd0c5u); for (int k = 0; k < n; k++)
        {
            int i = from + k, at = k0 + k; float x = 0, z = 0; int tries = 0; do { var q = quays[g.Int(quays.Count)]; float back = g.Range(14, 27), side = g.Range(-14, 14); x = q.X - q.Ox * back + q.Oz * side; z = q.Z - q.Oz * back + q.Ox * side; } while (tries++ < 60 && !Dry(x, z));
            At[at] = Leisure.Works; X[i] = HomeX[at] = x; Z[i] = HomeZ[at] = z; block[i] = street; dir[i] = (sbyte)(k % 2 * 2 - 1); pace[i] = g.Range(1, 1.4f); Yaw[i] = g.Range(0, Num.Tau); Phase[i] = g.Next(); Y[i] = Stand(x, z); Doing[i] = Deed.Idle; For[i] = 1; PersonFood[i] = food.Add(FoodKind.Person, x, Y[i], z, Yaw[i], 0.5f, 0.9f); if (k % 3 == 0) Nets.Add((x + 0.9f * MathF.Sin(Yaw[i]), z + 0.9f * MathF.Cos(Yaw[i]), Yaw[i]));
        }
        if (n == 0) return; var l = new List<(float, float, float, float, float)>(); foreach (float back in new[] { 15f, 19 })
        {   // the longest clear stretch along the quay, 15 and 19 m behind its middle
            var q = quays[quays.Count / 2]; float dx = q.Oz, dz = q.Ox, cx = q.X - q.Ox * back, cz = q.Z - q.Oz * back, lo = 0, hi = 0; if (!Wide(cx, cz)) continue; while (hi < 80 && Wide(cx + dx * (hi + 4), cz + dz * (hi + 4))) hi += 2; while (lo > -80 && Wide(cx + dx * (lo - 4), cz + dz * (lo - 4))) lo -= 2; if (hi - lo > 24) l.Add((cx + dx * lo, cz + dz * lo, dx, dz, hi - lo));
        }
        int m = Math.Min(l.Count, MostLorries); run = l.GetRange(0, m).ToArray(); Lx = new float[m]; Lz = new float[m]; Lyaw = new float[m]; Lv = new float[m]; LorryFood = new int[m]; lat = new float[m]; lwait = new float[m]; lway = new sbyte[m]; for (int k = 0; k < m; k++) { var r = run[k]; lway[k] = (sbyte)(k == 0 ? 1 : -1); lat[k] = r.Long * (k == 0 ? 0.2f : 0.8f); Lx[k] = r.X + r.Dx * lat[k]; Lz[k] = r.Z + r.Dz * lat[k]; Lyaw[k] = MathF.Atan2(r.Dx * lway[k], r.Dz * lway[k]); LorryFood[k] = food.Add(FoodKind.Truck, Lx[k], town.Island.HeightAt(Lx[k], Lz[k]), Lz[k], Lyaw[k], Bulk(1), 0.9f); }
        bool Wide(float x, float z) => Dry(x + 1.2f, z + 1.2f) && Dry(x - 1.2f, z - 1.2f) && Dry(x, z);
    }
    void Haul(World w, float dt)
    {
        for (int k = 0; k < Lx.Length; k++)
        {
            int e = LorryFood[k]; if (!food.Alive[e]) continue; var r = run[k]; float want = 6; if (w.Tick % 6 == k) foreach (var m in w.Monsters) if (m.Alive && m.R > 0.7f) { float dx = Lx[k] - m.X, dz = Lz[k] - m.Z, d = dx * dx + dz * dz, near = 20 + 9 * m.R; if (d < near * near) { lway[k] = (sbyte)(dx * r.Dx + dz * r.Dz > 0 ? 1 : -1); lwait[k] = -4; } }
            if (lwait[k] < 0) { want = 13; lwait[k] = MathF.Min(0, lwait[k] + dt); if (lway[k] > 0 ? lat[k] >= r.Long - 0.5f : lat[k] <= 0.5f) want = 0; } else if (lwait[k] > 0) { lwait[k] = MathF.Max(0, lwait[k] - dt); want = 0; if (lwait[k] == 0) lway[k] = (sbyte)-lway[k]; }   // it is loaded at each end for a while, then goes back
            float left = lway[k] > 0 ? r.Long - lat[k] : lat[k]; want = MathF.Min(want, MathF.Sqrt(6 * MathF.Max(0, left - 0.3f))); Lv[k] = want < Lv[k] ? MathF.Max(want, Lv[k] - 8 * dt) : MathF.Min(want, Lv[k] + 2 * dt); lat[k] = Math.Clamp(lat[k] + lway[k] * Lv[k] * dt, 0, r.Long); if (lwait[k] == 0 && left < 0.6f) lwait[k] = 9 + 6 * Dice(k, (int)(w.Tick / 600));
            Lx[k] = r.X + r.Dx * lat[k]; Lz[k] = r.Z + r.Dz * lat[k]; if (Lv[k] > 0.3f) Lyaw[k] += Num.AngDiff(Lyaw[k], MathF.Atan2(r.Dx * lway[k], r.Dz * lway[k])) * MathF.Min(1, 2.5f * dt); if (w.Tick % 3 == k) food.Move(e, Lx[k], town.Island.HeightAt(Lx[k], Lz[k]), Lz[k], Lyaw[k]);
        }
    }
    /// <summary>What a docker does when all is quiet: every third mends nets, every third carries to and fro, the others stand and talk.</summary>
    void Labour(World w, int i, int k, float dt)
    {
        float hx = HomeX[k] - X[i], hz = HomeZ[k] - Z[i], off = hx * hx + hz * hz; int job = (i - FirstDocker) % 3; if (job != 1 && off > 2) { Go(i, hx, hz, 1.5f, 5 * dt); Do(i, Deed.Walk, dt); return; }
        if (job == 0) { Vx[i] = Vz[i] = 0; Do(i, Deed.Crouch, dt); return; } if (job == 2) { Vx[i] = Vz[i] = 0; Do(i, Dice(i, 50 + (int)(w.Time / 5)) < 0.45f ? Deed.Talk : Deed.Idle, dt); return; }
        float a = Dice(i, 31) * Num.Tau + ((int)(w.Time / 11 + Dice(i, 32)) % 2 == 0 ? 0 : MathF.PI), tx = hx + 5 * MathF.Sin(a), tz = hz + 5 * MathF.Cos(a); if (tx * tx + tz * tz < 0.6f || !Dry(X[i] + MathF.Sin(Yaw[i]), Z[i] + MathF.Cos(Yaw[i])) && off < 25) { Vx[i] = Vz[i] = 0; Yaw[i] += Num.AngDiff(Yaw[i], MathF.Atan2(tx, tz)) * MathF.Min(1, 3 * dt); if (tx * tx + tz * tz < 0.6f) { Do(i, Deed.Idle, dt); return; } } Go(i, tx, tz, pace[i], 4 * dt); Do(i, Deed.Walk, dt);
    }
}
