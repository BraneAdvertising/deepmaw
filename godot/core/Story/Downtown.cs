using System; using System.Collections.Generic; using Deepmaw.Core.Modes;
namespace Deepmaw.Core.Story;

/// <summary>Houses that a body cannot walk through, for any town that answers ICover.</summary>
public sealed class TownWalls : IObstacles
{
    readonly ICover town; public TownWalls(ICover t) { town = t; }
    public void Collide(ref float x, ref float z, float radius, float y0, float y1)
    {
        if (!town.House(x, z, 40, out float hx, out float hz, out float half)) return; float dx = x - hx, dz = z - hz, ex = half + radius - MathF.Abs(dx), ez = half + radius - MathF.Abs(dz); if (ex <= 0 || ez <= 0) return; if (ex < ez) x += dx < 0 ? -ex : ex; else z += dz < 0 ? -ez : ez;
    }
    public float FloorAt(float x, float z, float y, float radius) => float.NaN;
}

/// <summary>Chapter 3's night town: where the hero steps out of an alley, and what lies, stands and walks on the pavements round it. People fit its mouth only from 2.3 m on, so the first blocks hold about three times the bins, cones and strays it takes to get there (web: startInCity, scraps in js/story.js).</summary>
public static class Downtown
{
    const float Block = Scatter.Block, Kerb = Scatter.Street / 2;
    /// <summary>The crossing where it begins, half way from the middle of town to the beach of the last chapter, and the way inland along the street (unit vector on the grid).</summary>
    public static (float X, float Z, float Dx, float Dz) Start(Island isle, float angle, Crossings net)
    {
        float d = isle.CoastAt(angle) * 0.52f, ax = MathF.Cos(angle) * d, az = MathF.Sin(angle) * d, bs = 1e9f; int bi = 0, bj = 0;
        for (int j = 1; j + 1 < net.Rows; j++) for (int i = 1; i + 1 < net.Columns; i++) { if (!net.Open(i, j) || !net.Joined(i, j, i + 1, j) || !net.Joined(i, j, i - 1, j) || !net.Joined(i, j, i, j + 1) || !net.Joined(i, j, i, j - 1)) continue; float x = net.X(i), z = net.Z(j), s = MathF.Abs(x - ax) + MathF.Abs(z - az) + (MathF.Abs(x) < 1 ? 60 : 0); if (s < bs) { bs = s; bi = i; bj = j; } }
        float px = net.X(bi), pz = net.Z(bj); bool alongX = MathF.Abs(px) > MathF.Abs(pz); return (px, pz, alongX ? -MathF.Sign(px) : 0, alongX ? 0 : pz == 0 ? 1 : -MathF.Sign(pz));
    }
    /// <summary>The real town has its own people, cars and trees: only lamps and what a hatchling can eat are laid along its pavements.</summary>
    public static ShoreLife Fill(World w, Crossings net, float cx, float cz, uint seed, Town town)
    {
        var life = new ShoreLife(w, seed) { Cover = town }; var r = new Rng(seed * 16807 + 3); var isle = w.Island; int ci = net.Column(cx), cj = net.Row(cz);
        for (int j = 0; j < net.Rows; j++) for (int i = 0; i < net.Columns; i++) for (int way = 0; way < 2; way++)
                {
                    int i1 = i + (way == 0 ? 1 : 0), j1 = j + (way == 0 ? 0 : 1); if (!net.Open(i, j) || !net.Open(i1, j1) || !net.Joined(i, j, i1, j1)) continue; float x0 = net.X(i), z0 = net.Z(j), dx = way == 0 ? 1 : 0, dz = 1 - dx, len = way == 0 ? net.X(i1) - x0 : net.Z(j1) - z0, half = way == 1 && MathF.Abs(x0) < 1 ? Town.HalfBoulevard : Town.Street / 2, from = way == 0 && MathF.Abs(x0) < 1 ? Town.HalfBoulevard : 9, to = len - (way == 0 && MathF.Abs(net.X(i1)) < 1 ? Town.HalfBoulevard : 9); float gone = MathF.Abs(x0 + dx * len / 2 - cx) + MathF.Abs(z0 + dz * len / 2 - cz);
                    void Put(string n, float d, float side, float off, float yaw, float s, Habit h, float room) { float x = x0 + dx * d - dz * off * side, z = z0 + dz * d + dx * off * side; if (!town.Solid(x, isle.HeightAt(x, z) + 1, z)) life.Put(Shore.IndexOf(n), x, isle.HeightAt(x, z), z, yaw, s, h, room); }
                    float yaw0 = MathF.Atan2(dx, dz); for (int side = -1; side <= 1; side += 2)
                    {
                        for (float d = from + 5 + (side > 0 ? 0 : 12); d < to; d += 27) Put("lamp", d, side, half + 0.5f, yaw0 + (side > 0 ? -1 : 1) * MathF.PI / 2 + MathF.PI, 1, Habit.Still, 0);
                        if (gone < 230) for (float d = from + 2 + 6 * r.Next(); d < to; d += r.Range(11, 23)) { string n = Scrap[r.Int(Scrap.Length)]; Put(n, d, side, half + r.Range(0.9f, 2.7f), r.Range(0, Num.Tau), n == "dog" ? 0.9f : r.Range(0.85f, 1.1f), n == "dog" ? Habit.Roam : Habit.Still, n == "dog" ? 6 : 0); }
                        if (r.Chance(0.3f)) Put("bench", r.Range(from + 3, to - 3), side, half + 2.6f, yaw0 + side * -MathF.PI / 2, 1, Habit.Still, 0); if (r.Chance(0.25f)) Put("dumpster", r.Range(from + 3, to - 3), side, half + 2.3f, yaw0, 1, Habit.Still, 0);
                    }
                }
        return life;
    }
    static readonly string[] Scrap = { "bin", "dog", "cone", "bin", "hydrant", "dog", "bin", "mailbox", "crate" }, Cars = { "car", "carS", "taxi", "car", "van", "carS" };
    public static ShoreLife Fill(World w, float cx, float cz, uint seed, ICover cover)
    {
        var life = new ShoreLife(w, seed) { Cover = cover }; var r = new Rng(seed * 16807 + 3); var isle = w.Island;
        for (int j = -6; j <= 6; j++) for (int i = -6; i <= 6; i++) for (int way = 0; way < 2; way++)
                {
                    float x0 = cx + i * Block, z0 = cz + j * Block, dx = way == 0 ? 1 : 0, dz = 1 - dx; if (isle.Inland(x0, z0) < 40 || isle.Inland(x0 + dx * Block, z0 + dz * Block) < 40) continue; int far = Math.Max(Math.Abs(i), Math.Abs(j));
                    void Put(string n, float d, float side, float off, float yaw, float s, Habit h, float room) { float x = x0 + dx * d - dz * off * side, z = z0 + dz * d + dx * off * side; if (!cover.Solid(x, isle.HeightAt(x, z) + 1, z)) life.Put(Shore.IndexOf(n), x, isle.HeightAt(x, z), z, yaw, s, h, room); }
                    float yaw0 = MathF.Atan2(dx, dz); for (int side = -1; side <= 1; side += 2)
                    {
                        for (int k = 0; k < 2; k++) Put("lamp", 16 + 32 * k + (side > 0 ? 0 : 8), side, Kerb + 0.6f, yaw0 + (side > 0 ? -1 : 1) * MathF.PI / 2 + MathF.PI, 1, Habit.Still, 0);
                        if (far <= 2) for (float d = 12 + 4 * r.Next(); d < Block - 11; d += r.Range(13, 26)) { string n = Scrap[r.Int(Scrap.Length)]; Put(n, d, side, Kerb + r.Range(1.3f, 3), r.Range(0, Num.Tau), n == "dog" ? 0.9f : r.Range(0.85f, 1.1f), n == "dog" ? Habit.Roam : Habit.Still, n == "dog" ? 6 : 0); }
                        for (int k = 0, n = far <= 3 ? r.Int(4) : r.Int(2); k < n; k++) Put(r.Chance(0.5f) ? "person" + r.Int(6) : "personB" + r.Int(6), r.Range(9, Block - 9), side, Kerb + r.Range(1.2f, 3.2f), yaw0, r.Range(0.94f, 1.05f), Habit.Walk, 12);
                        for (float d = 13; d < Block - 13; d += r.Range(6, 15)) if (r.Chance(0.4f)) Put(Cars[r.Int(Cars.Length)], d, side, Kerb - 1.25f, yaw0 + (side > 0 ? 0 : MathF.PI), 1, Habit.Still, 0);
                        if (r.Chance(0.35f)) Put("bench", r.Range(14, 50), side, Kerb + 3.2f, yaw0 + side * -MathF.PI / 2, 1, Habit.Still, 0); if (r.Chance(0.16f)) Put("busstop", r.Range(18, 46), side, Kerb + 1.8f, yaw0 + side * -MathF.PI / 2, 1, Habit.Still, 0); if (r.Chance(0.25f)) Put("dumpster", r.Range(14, 50), side, Kerb + 2.9f, yaw0, 1, Habit.Still, 0);
                    }
                }
        return life;
    }
}
