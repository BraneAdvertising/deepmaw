using System;
using System.Collections.Generic;

namespace Deepmaw.Core;

/// <summary>One house. Shape and Skin choose its look (game/City); Y is the ground it stands on; Down is when it fell (0: stands).</summary>
public struct Building { public float X, Z, Y, W, D, H, Seed, Down; public int Shape, Skin; public readonly float Size => 0.5f * MathF.Cbrt(W * D * H); }
public struct TreeSpot { public byte Form /* which tree: Food.Form */; public float X, Y, Z, Size, Turn; public int Food; }

/// <summary>The town on the island's flat plate: a boulevard along z through the middle, a grid of streets, blocks of houses, parks, trees; high in the middle, low at the rim.
/// Streets along x have their middle at z = 72 k, streets along z at x = +-(118 + 104 k); the boulevard is x -22 .. 22. shaders/city/ground.gdshader paints the same numbers.</summary>
public sealed class Town : IObstacles, Modes.ICover, IHouses
{
    /// <summary>Houses that something has begun to break, as rooms (core/City/Breaking.cs). The others are whole boxes.</summary>
    public readonly Dictionary<int, House> Opened = new(); internal World World;
    House IHouses.Open(int id) { var h = new House(id, Buildings[id]); Opened[id] = h; return h; }
    void IHouses.Shut(int id) => Opened.Remove(id);
    void IHouses.Gone(int id) { var b = Buildings[id]; b.Down = MathF.Max(0.001f, World?.Time ?? 1); Buildings[id] = b; }
    public const float BlockW = 88, BlockD = 56, Street = 16, PitchX = BlockW + Street, PitchZ = BlockD + Street, HalfBoulevard = 22, Walk = 3.2f;
    public const int Cols = 16, Rows = 22, HalfCols = Cols / 2, HalfRows = Rows / 2;
    public readonly Island Island; public readonly List<Building> Buildings = new(); public readonly List<TreeSpot> Trees = new();
    /// <summary>The fields round the town.</summary>
    public readonly Farm Farm;
    /// <summary>0 no block here, 1 houses, 2 park.</summary>
    public readonly byte[] Block = new byte[Cols * Rows]; readonly int[] first = new int[Cols * Rows + 1];

    public static float ColX(int c) => c < HalfCols ? -HalfBoulevard - BlockW - (HalfCols - 1 - c) * PitchX : HalfBoulevard + (c - HalfCols) * PitchX;
    public static float RowZ(int r) => (r - HalfRows) * PitchZ + Street / 2;
    public static int ColAt(float x) { float b = MathF.Abs(x) - HalfBoulevard; int k = Math.Max(0, (int)MathF.Floor(b / PitchX)); return x < 0 ? HalfCols - 1 - k : HalfCols + k; }
    public static int RowAt(float z) => (int)MathF.Floor(z / PitchZ) + HalfRows;
    public byte At(int c, int r) => c < 0 || r < 0 || c >= Cols || r >= Rows ? (byte)0 : Block[r * Cols + c];

    public Town(Island island, uint seed)
    {
        Island = island; var g = new Rng(seed ^ 0x51ab);
        for (int r = 0; r < Rows; r++) for (int c = 0; c < Cols; c++) if (Fits(ColX(c), RowZ(r))) Block[r * Cols + c] = (byte)(g.Chance(0.07f) && c != HalfCols && c != HalfCols - 1 ? 2 : 1);
        for (int i = 0; i < Block.Length; i++) { first[i] = Buildings.Count; if (Block[i] == 1) Houses(g, i); else if (Block[i] == 2) for (int k = 0; k < 30; k++) Plant(ColX(i % Cols) + g.Range(5, BlockW - 5), RowZ(i / Cols) + g.Range(5, BlockD - 5), g.Range(0.8f, 1.5f), g, (byte)(k % 3 == 0 ? 3 : 2)); }
        first[Block.Length] = Buildings.Count;
        for (int r = 0; r < Rows; r++) for (int s = -1; s <= 1; s += 2) if (At(s < 0 ? HalfCols - 1 : HalfCols, r) != 0) for (float z = RowZ(r) + 3; z < RowZ(r) + BlockD; z += 12.5f) Plant(s * (HalfBoulevard - 5.5f), z, g.Range(0.85f, 1.2f), g, 2);
        Farm = new Farm(island, seed, Paved); Farm.Plant(seed, (x, z, size, form) => { if (!Paved(x, z) && island.Inland(x, z) > 36) Plant(x, z, size / 1.9f, g, form); }); Grove(seed); int most = Trees.Count + 1700;
        // woods on the hills and loose trees behind the beach
        var n = new Noise(seed + 5); for (int k = 0; k < 9000 && Trees.Count < most; k++) { float x = g.Range(-1.3f, 1.3f) * island.R0, z = g.Range(-1.3f, 1.3f) * island.R0, u = island.Inland(x, z); if (u < 34 || Paved(x, z) || Farm.At(x, z) != Farm.Kind.None) continue; float wood = n.Fbm(x * 0.012f, z * 0.012f, 2); if (wood < (u > 90 ? -0.05f : 0.25f)) continue; Plant(x, z, g.Range(0.7f, 1.45f), g); }
    }
    void Plant(float x, float z, float size, Rng g, byte form = 0) => Trees.Add(new TreeSpot { X = x, Z = z, Y = Island.HeightAt(x, z), Size = size, Turn = g.Range(0, Num.Tau), Food = -1, Form = form });
    bool Fits(float x, float z)
    {
        float lo = 1e9f, hi = -1e9f; for (int j = 0; j <= 2; j++) for (int i = 0; i <= 2; i++) { float px = x - 8 + i * (BlockW + 16) / 2, pz = z - 8 + j * (BlockD + 16) / 2, h = Island.HeightAt(px, pz); if (Island.Inland(px, pz) < 46) return false; lo = MathF.Min(lo, h); hi = MathF.Max(hi, h); } return hi - lo < 3.2f;
    }
    void Houses(Rng g, int i)
    {
        float x0 = ColX(i % Cols) + Walk, z0 = RowZ(i / Cols) + Walk, w = BlockW - 2 * Walk, d = BlockD - 2 * Walk, cx = x0 + w / 2, cz = z0 + d / 2, k = Island.R0 / 560, a = MathF.Sqrt(cx * cx + cz * cz) / k, town = MathF.Exp(-(a * a) / (150 * 150)), mid = MathF.Exp(-(a * a) / (330 * 330));
        for (int side = 0; side < 2; side++)
        {
            float x = x0; while (x < x0 + w - 4)
            {
                float lot = town > 0.45f ? g.Range(16, 27) : g.Range(11, 19); if (x0 + w - x - lot < 9) lot = x0 + w - x; float dep = d / 2 * (town > 0.45f ? g.Range(0.86f, 1) : g.Range(0.62f, 0.95f)), u = g.Next();
                float h = 6.5f + 9 * g.Next() * (0.5f + mid) + mid * 20 * u * u + town * (18 + 105 * MathF.Pow(g.Next(), 2)); int floors = Math.Max(2, (int)(h / 3.5f)); h = floors * 3.5f + 0.7f;
                int shape = h > 60 ? (g.Chance(0.45f) ? 1 : g.Chance(0.5f) ? 4 : 0) : h > 26 ? (g.Chance(0.6f) ? 0 : g.Chance(0.6f) ? 2 : 1) : h < 12 && mid < 0.62f ? 3 : g.Chance(0.8f) ? 0 : 2, skin = shape == 3 ? 10 + g.Int(6) : h > 34 ? g.Int(10) : g.Chance(0.3f) ? g.Int(3) : 10 + g.Int(6);
                float gap = shape == 3 ? 1.2f : g.Chance(0.8f) ? 0.02f : 0.9f, bz = side == 0 ? z0 + d - dep / 2 : z0 + dep / 2, bx = x + lot / 2, bw = lot - gap, y = 1e9f; for (int c = 0; c < 4; c++) y = MathF.Min(y, Island.HeightAt(bx + ((c & 1) == 0 ? -bw : bw) / 2, bz + ((c & 2) == 0 ? -dep : dep) / 2));
                Buildings.Add(new Building { X = bx, Z = bz, Y = y, W = bw, D = dep, H = h, Shape = shape, Skin = skin, Seed = Math.Clamp(g.Next(), 0.001f, 0.999f) }); x += lot;
            }
        }
    }
    /// <summary>Is this place street, pavement or lot of the town?</summary>
    public bool Paved(float x, float z)
    {
        int c = ColAt(x), r = RowAt(z); if (At(c, r) != 0) return true; float fx = MathF.Abs(x) - HalfBoulevard, fz = z - MathF.Floor(z / PitchZ) * PitchZ; bool roadZ = fx < 0 || fx % PitchX > BlockW, roadX = fz < 8 || fz > 64; if (!roadZ && !roadX) return false;
        /* only along a block, as shaders/city/ground.gdshader paints it: a wider ring left bare strips in the meadow */
        int rz = r + (fz < 36 ? -1 : 1), cx = fx < 0 ? Cols - 1 - c : c + (x < 0 ? -1 : 1); return roadX && At(c, rz) != 0 || roadZ && At(cx, r) != 0 || roadX && roadZ && At(cx, rz) != 0;
    }
    /// <summary>The wood between the landing beach and the town: groves with clearings, bushes at their edges, a winding way through. Its own dice, so that the rest of the island stays as it is.</summary>
    void Grove(uint seed)
    {
        var g = new Rng(seed ^ 0x3f0e); var n = new Noise(seed + 77); var put = new List<(float x, float z)>();
        for (int k = 0; k < 6000 && put.Count < 620; k++)
        {
            float x = g.Range(-240, 240), z = g.Range(368, 520), dice = g.Next(), size = g.Range(0.62f, 1.5f), wood = n.Fbm(x * 0.021f, z * 0.021f, 2); if (wood < -0.12f || Island.Inland(x, z) < 38 || Farm.At(x, z) != Farm.Kind.None || Paved(x, z) || Paved(x + 3, z) || Paved(x - 3, z) || Paved(x, z - 3)) continue;
            bool bush = wood < 0.02f ? dice < 0.75f : dice < 0.28f; float way = MathF.Abs(x - 10 * MathF.Sin(z * 0.045f)); if (way < (bush ? 3.2f : 5)) continue; float room = bush ? 1.7f : 3.4f; bool free = true; foreach (var q in put) if ((q.x - x) * (q.x - x) + (q.z - z) * (q.z - z) < room * room) { free = false; break; } if (!free) continue;
            put.Add((x, z)); Plant(x, z, bush ? g.Range(0.26f, 0.5f) : size, g, (byte)(bush ? 4 : wood > 0.2f ? 1 : dice < 0.5f ? 3 : dice < 0.8f ? 2 : 1));
        }
    }

    /// <summary>In a park: there the grass is mown.</summary>
    public bool Park(float x, float z) => At(ColAt(x), RowAt(z)) == 2;
    /// <summary>May grass stand here: outside the town, and on the lawns of its parks.</summary>
    public bool Meadow(float x, float z)
    {
        int c = ColAt(x), r = RowAt(z); if (At(c, r) != 2) return !Paved(x, z); float fx = x - ColX(c), fz = z - RowZ(r); if (fx < 3.5f || fx > BlockW - 3.5f || fz < 3.5f || fz > BlockD - 3.5f) return !Paved(x, z); float gx = MathF.Abs(x) - HalfBoulevard; gx -= MathF.Floor(gx / PitchX) * PitchX; return MathF.Abs(fz - 28 - MathF.Sin(gx * 0.09f) * 9) > 1.6f;
    }

    // ---------------------------------------------------------------- walls and roofs
    /// <summary>The houses whose block may touch this circle: calls back with their numbers through the span; returns how many.</summary>
    public int Near(float x, float z, float r, Span<int> found)
    {
        int n = 0, c0 = Math.Clamp(ColAt(x - r) - 1, 0, Cols - 1), c1 = Math.Clamp(ColAt(x + r) + 1, 0, Cols - 1), r0 = Math.Clamp(RowAt(z - r), 0, Rows - 1), r1 = Math.Clamp(RowAt(z + r), 0, Rows - 1); var all = System.Runtime.InteropServices.CollectionsMarshal.AsSpan(Buildings);
        for (int j = r0; j <= r1; j++) for (int i = c0; i <= c1; i++) for (int k = first[j * Cols + i], e = first[j * Cols + i + 1]; k < e; k++) { ref var b = ref all[k]; if (b.Down > 0 || MathF.Abs(x - b.X) > b.W / 2 + r || MathF.Abs(z - b.Z) > b.D / 2 + r) continue; found[n++] = k; if (n == found.Length) return n; }
        return n;
    }
    public void Collide(ref float x, ref float z, float radius, float y0, float y1)
    {
        Span<int> f = stackalloc int[64]; var all = System.Runtime.InteropServices.CollectionsMarshal.AsSpan(Buildings);
        for (int pass = 0; pass < 2; pass++)
        {
            int n = Near(x, z, radius, f); bool moved = false; for (int k = 0; k < n; k++)
            {
                ref var b = ref all[f[k]]; if (y0 > b.Y + b.H - 0.3f) continue; if (Opened.TryGetValue(f[k], out var o)) { moved |= o.Collide(ref x, ref z, radius, y0, y1); continue; } float hw = b.W / 2, hd = b.D / 2, dx = x - b.X, dz = z - b.Z, qx = Math.Clamp(dx, -hw, hw), qz = Math.Clamp(dz, -hd, hd), ex = dx - qx, ez = dz - qz, l = ex * ex + ez * ez; if (l >= radius * radius) continue; moved = true;
                if (l > 1e-8f) { l = MathF.Sqrt(l); x += ex / l * (radius - l); z += ez / l * (radius - l); }
                else if (hw - MathF.Abs(dx) < hd - MathF.Abs(dz)) x = b.X + (dx < 0 ? -hw - radius : hw + radius); else z = b.Z + (dz < 0 ? -hd - radius : hd + radius);
            }
            if (pass == 0 && World?.Breaking is { Lying.Count: > 0 } br) moved |= br.Push(ref x, ref z, radius, y0, y1);
            if (!moved) return;
        }
    }
    public float FloorAt(float x, float z, float y, float radius)
    {
        Span<int> f = stackalloc int[32]; int n = Near(x, z, radius * 0.3f, f); float top = float.NaN; for (int k = 0; k < n; k++) { var b = Buildings[f[k]]; float t = Opened.TryGetValue(f[k], out var o) ? o.FloorAt(x, z, y) : b.Y + b.H; if (t <= y + 0.3f && !(top >= t)) top = t; }
        if (World?.Breaking is { Mounds.Changes: > 0 } br && br.Mounds.HeightAt(x, z) is > 0.05f and var up) { float t = MathF.Min(Island.HeightAt(x, z) + up, y + 0.3f); if (!(top >= t)) top = t; }   // rubble never bars the way: who meets a high edge climbs it a step at a time
        return top;
    }

    // ---------------------------------------------------------------- what the modes ask (core/Modes/ICover.cs)
    public bool Solid(float x, float y, float z) { Span<int> f = stackalloc int[8]; int n = Near(x, z, 0, f); for (int k = 0; k < n; k++) { var b = Buildings[f[k]]; if (y < b.Y + b.H && (!Opened.TryGetValue(f[k], out var o) || o.Solid(x, y, z))) return true; } return false; }
    public bool Blocks(float ax, float ay, float az, float bx, float by, float bz)
    {
        float dx = bx - ax, dy = by - ay, dz = bz - az, l = MathF.Sqrt(dx * dx + dz * dz); int n = Math.Max(1, (int)(l / 3));
        for (int i = 1; i < n; i++) { float u = i / (float)n; if (Solid(ax + dx * u, ay + dy * u, az + dz * u)) return true; } return false;
    }
    public bool House(float x, float z, float reach, out float hx, out float hz, out float half)
    {
        hx = hz = half = 0; Span<int> f = stackalloc int[64]; int n = Near(x, z, reach, f); float best = reach; bool ok = false;
        for (int k = 0; k < n; k++) { var b = Buildings[f[k]]; float d = MathF.Sqrt((b.X - x) * (b.X - x) + (b.Z - z) * (b.Z - z)); if (d < best) { best = d; hx = b.X; hz = b.Z; half = MathF.Max(b.W, b.D) / 2; ok = true; } } return ok;
    }
}
