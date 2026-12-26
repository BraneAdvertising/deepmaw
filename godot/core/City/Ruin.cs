using System;

namespace Deepmaw.Core;

/// <summary>What a face of a torn house is made of; the shader draws each its own way.</summary>
public enum Face : byte { Front, Roof, Plaster, Floor, Ceiling, Broken, Steel, Tiles, Trim, Metal, Slope, Rubble, Kit }

/// <summary>Points and triangles of one ruin, in arrays that are used again. Positions are metres from the middle of the house's foot, as in the shader of whole houses, so a front looks the same before and after the first bite.</summary>
public sealed class RuinMesh
{
    public float[] Pos, Nor, Data; public int[] Index;
    public int Points, Corners;
    /// <param name="points">room to begin with; it doubles when it is full</param>
    public RuinMesh(int points = 4096) { Pos = new float[3 * points]; Nor = new float[3 * points]; Data = new float[4 * points]; Index = new int[6 * points]; }
    public void Clear() { Points = Corners = 0; }
    public int Add(float x, float y, float z, float nx, float ny, float nz, Face f, float soot, float burnt, float paint)
    {
        if (Points * 3 == Pos.Length) { Array.Resize(ref Pos, Pos.Length * 2); Array.Resize(ref Nor, Nor.Length * 2); Array.Resize(ref Data, Data.Length * 2); }
        int p = Points++, q = p * 3; Pos[q] = x; Pos[q + 1] = y; Pos[q + 2] = z; Nor[q] = nx; Nor[q + 1] = ny; Nor[q + 2] = nz; q = p * 4; Data[q] = (float)f; Data[q + 1] = soot; Data[q + 2] = burnt; Data[q + 3] = paint; return p;
    }
    public void Tri(int a, int b, int c) { if (Corners + 3 > Index.Length) Array.Resize(ref Index, Index.Length * 2); Index[Corners++] = a; Index[Corners++] = b; Index[Corners++] = c; }
}

/// <summary>Draws a damaged house, or a piece that falls out of one: its front with ragged edges, broken slabs with bent steel, and the rooms that lie open (web: js/rim.js, js/building.js meshRange).
/// Every ragged point is worked out from its place in the house alone; two walls that meet there get the same answer, so nothing gapes and nothing moves when the house is drawn again.</summary>
public sealed class Ruin
{
    const float Slab = 0.28f, Wall = 0.24f; const int Fine = 4;
    readonly Joiner joiner = new(); House h; Kind own; byte[] c; RuinMesh m; bool piece, rough; float ox, oy, oz, tall;

    /// <summary>cells: the rooms to draw (the house's own, or the mask of a falling piece).
    /// rough: as seen from some way off, and as it throws its shadow: no furniture, no bent steel, only the parts that make the outline.</summary>
    public void Build(House house, byte[] cells, RuinMesh into, bool isPiece = false, bool rough = false)
    {
        this.rough = rough;
        h = house; own = Kind.Of(house.Shape); c = cells; m = into; piece = isPiece; m.Clear(); ox = -h.Xs[h.Nx] / 2; oy = 0; oz = -h.Zs[h.Nz] / 2; tall = house.Shape == 3 ? h.Ys[h.Ny] + 2.6f : h.Ys[h.Ny];
        for (int y = 0, k = 0; y < h.Ny; y++) for (int z = 0; z < h.Nz; z++) for (int x = 0; x < h.Nx; x++, k++)
                {
                    if (c[k] == 0) { if (y == 0 && !piece && h.Was[k] != 0) Footing(x, z, k); continue; }
                    bool open = Open(x, y, z);   // can anybody see into it?
                    Side(0, x, y, z, 1, open); Side(0, x, y, z, 0, open); Side(1, x, y, z, 1, open); Side(1, x, y, z, 0, open);
                    if (open || y > 0 && !On(x, y - 1, z)) Slabs(x, y, z, open); if (!On(x, y + 1, z)) Top(x, y, z);
                }
        if (h.Shape >= 0) Gear();
        joiner.Run(m);
    }
    /// <summary>What throws the shadow of a torn house: its outer walls and its floors as plain faces, seen from both sides, open where rooms are gone. A tenth of the triangles of the drawn ruin.</summary>
    public void Dark(House house, byte[] cells, RuinMesh into)
    {
        rough = true; h = house; own = Kind.Of(house.Shape); c = cells; m = into; piece = false; m.Clear(); ox = -h.Xs[h.Nx] / 2; oy = 0; oz = -h.Zs[h.Nz] / 2; tall = house.Shape == 3 ? h.Ys[h.Ny] + 2.6f : h.Ys[h.Ny];
        for (int y = 0, k = 0; y < h.Ny; y++) for (int z = 0; z < h.Nz; z++) for (int x = 0; x < h.Nx; x++, k++)
                {
                    if (c[k] == 0) continue; float x0 = X(x), x1 = X(x + 1), y0 = Yy(y), y1 = Yy(y + 1) - (On(x, y + 1, z) ? 0 : 0.9f) /* below what is drawn: from far off a roof lay in its own shadow and turned black at the first bite */, z0 = Z(z), z1 = Z(z + 1);
                    if (!In(x + 1, y, z)) Both(0, x1, z0, y0, z1, y1); if (!In(x - 1, y, z)) Both(0, x0, z0, y0, z1, y1); if (!In(x, y, z + 1)) Both(2, z1, x0, y0, x1, y1); if (!In(x, y, z - 1)) Both(2, z0, x0, y0, x1, y1);
                    if (h.Shape == 3 && !In(x, y + 1, z)) Top(x, y, z); else Both(1, y1, x0, z0, x1, z1);
                }
        if (h.Shape >= 0) Gear(); joiner.Run(m);
        void Both(int axis, float at, float u0, float v0, float u1, float v1)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                int P(float u, float v) => axis switch { 0 => m.Add(at, v, u, s, 0, 0, Face.Plaster, 0, 0, 0), 1 => m.Add(u, at, v, 0, s, 0, Face.Plaster, 0, 0, 0), _ => m.Add(u, v, at, 0, 0, s, Face.Plaster, 0, 0, 0) };
                int a = P(u0, v0), b = P(u1, v0), e = P(u1, v1), d = P(u0, v1); if (axis == 2 == s > 0) { m.Tri(a, e, b); m.Tri(a, d, e); } else { m.Tri(a, b, e); m.Tri(a, e, d); }
            }
        }
    }
    bool On(int x, int y, int z) => (uint)x < (uint)h.Nx && (uint)y < (uint)h.Ny && (uint)z < (uint)h.Nz && c[h.At(x, y, z)] != 0;
    bool In(int x, int y, int z) => (uint)x < (uint)h.Nx && (uint)y < (uint)h.Ny && (uint)z < (uint)h.Nz && h.Was[h.At(x, y, z)] != 0;
    float X(int i) => ox + h.Xs[i]; float Z(int i) => oz + h.Zs[i]; float Yy(int i) => h.Ys[i];
    /// <summary>Which field a place lies in, with how far through it.</summary>
    static float Where(float[] l, float v) { int n = l.Length - 1, i = Math.Clamp((int)(v / l[n] * n), 0, n - 1); while (i > 0 && v < l[i]) i--; while (i < n - 1 && v >= l[i + 1]) i++; return i + (v - l[i]) / (l[i + 1] - l[i]); }
    bool Lost(int x, int y, int z) => In(x, y, z) && c[h.At(x, y, z)] == 0;
    /// <summary>A hole within two rooms on the same floor, or right above or below: its inside is drawn.</summary>
    bool Open(int x, int y, int z) { for (int dz = -2; dz <= 2; dz++) for (int dx = -2; dx <= 2; dx++) if (Math.Abs(dx) + Math.Abs(dz) <= (piece ? 1 : 3) && Lost(x + dx, y, z + dz)) return true; return Lost(x, y + 1, z) || Lost(x, y - 1, z); }
    float Soot(int x, int y, int z) => In(x, y, z) ? h.Soot[h.At(x, y, z)] / 255f : 0;
    /// <summary>Soot at any point, blended from the eight rooms round it, so that it thins out in tongues instead of darkening whole rooms.</summary>
    float SootAt(float px, float py, float pz)
    {
        float x = Where(h.Xs, px - ox) - 0.5f, y = Where(h.Ys, py) - 0.5f, z = Where(h.Zs, pz - oz) - 0.5f; int i = (int)MathF.Floor(x), j = (int)MathF.Floor(y), k = (int)MathF.Floor(z); float fx = x - i, fy = y - j, fz = z - k, s = 0;
        for (int q = 0; q < 8; q++) { int a = q & 1, b = q >> 1 & 1, e = q >> 2; float w = (a == 1 ? fx : 1 - fx) * (b == 1 ? fy : 1 - fy) * (e == 1 ? fz : 1 - fz); if (w > 0) s += w * Soot(Math.Clamp(i + a, 0, h.Nx - 1), Math.Clamp(j + b, 0, h.Ny - 1), Math.Clamp(k + e, 0, h.Nz - 1)); }
        return s;
    }
    /// <summary>When the nearest burnt room went, or 0.</summary>
    float BurntAt(float px, float py, float pz)
    {
        float x = Where(h.Xs, px - ox), y = Where(h.Ys, py), z = Where(h.Zs, pz - oz), best = 0; int i = (int)MathF.Floor(x), j = (int)MathF.Floor(y), k = (int)MathF.Floor(z);
        for (int a = -1; a <= 1; a++) for (int b = -1; b <= 1; b++) for (int e = -1; e <= 1; e++) if (Lost(i + a, j + b, k + e)) { float dx = MathF.Max(0, MathF.Max(i + a - x, x - i - a - 1)), dy = MathF.Max(0, MathF.Max(j + b - y, y - j - b - 1)), dz = MathF.Max(0, MathF.Max(k + e - z, z - k - e - 1)); if (dx + dy + dz < 0.22f) best = MathF.Max(best, h.Burnt[h.At(i + a, j + b, k + e)]); }
        return best;
    }
    /// <summary>Which room a cell belongs to on its floor, 0..: walls stand where the number changes. Long houses are cut across every two or three cells, with a corridor in the middle of deep ones.</summary>
    int RoomOf(int x, int y, int z) { int a = 0; for (int i = 1; i <= x; i++) if (h.Hash(i, y / 3, 11) < 0.45f || i % 3 == 0) a++; int b = h.Nz < 4 ? 0 : z < h.Nz / 2 ? 0 : z == h.Nz / 2 ? 2 : 1; return b == 2 ? 90 : a * 2 + b; }
    /// <summary>The colour of a room's walls, 0..1; 2 more: its lamp is on at night.</summary>
    float Paint(int x, int y, int z) => h.Hash(RoomOf(x, y, z), y, 23) * 0.99f + Light(x, y, z);
    float Light(int x, int y, int z) => h.Hash(RoomOf(x, y, z), y, 29) < 0.55f ? 2 : 0;
    /// <summary>What stands in a room one can look into: against a wall that is there, looking into the room. Offices, homes and shops have things of their own.</summary>
    void Furnish(int x, int y, int z, float floor, float ceiling)
    {
        if (piece || rough || !(Lost(x - 1, y, z) || Lost(x + 1, y, z) || Lost(x, y, z - 1) || Lost(x, y, z + 1) || Lost(x, y + 1, z))) return; float light = Light(x, y, z), mx = (X(x) + X(x + 1)) / 2, mz = (Z(z) + Z(z + 1)) / 2;
        if (light > 0) Piece(lamp, mx, ceiling, mz, h.Hash(x, y, z) < 0.5f ? 0 : 1); if (h.Hash(x, y, z + 300) > 0.82f) return;
        int first = (int)(h.Hash(x, y, z + 400) * 4); for (int i = 0; i < 4; i++)
        {
            int turn = first + i & 3, dx = turn == 1 ? -1 : turn == 3 ? 1 : 0, dz = turn == 0 ? -1 : turn == 2 ? 1 : 0; if (Lost(x + dx, y, z + dz) || In(x + dx, y, z + dz) && RoomOf(x + dx, y, z + dz) == RoomOf(x, y, z)) continue;   // the wall behind it, turned to the room
            var set = y == 0 ? shop : h.Span == 4 ? office : home; float w = dx < 0 ? X(x) + Wall : dx > 0 ? X(x + 1) - Wall : mx, d = dz < 0 ? Z(z) + Wall : dz > 0 ? Z(z + 1) - Wall : mz; Piece(set[(int)(h.Hash(RoomOf(x, y, z) * 3 + x + z, y, 37) * 0.999f * set.Length)], w, floor, d, turn); return;
        }
        void Piece(int part, float px, float py, float pz, int turn) { float soot = Soot(x, y, z); Emit(new Stand(part, px, py, pz, turn, 1, 1, 1, 0, 0, 0, false), 1, 1, (a, b, c, nx, ny, nz, colour) => m.Add(a, b, c, nx, ny, nz, Face.Kit, soot, 0, (colour + 0.5f) / 32 + light), m.Tri); }
    }
    static readonly int lamp = Core.Kit.Find("lamp"); static readonly int[] shop = Find("shelf", "shelf", "table", "desk"), office = Find("desk", "desk", "desk", "shelf", "table", "sofa"), home = Find("bed", "sofa", "kitchen", "table", "shelf", "bed"); static int[] Find(params string[] n) => Array.ConvertAll(n, Core.Kit.Find);
    static float Jag(float r) => r < 0.4f ? -0.62f + r * 1.3f : r < 0.75f ? r - 0.4f : 0.35f + (r - 0.75f) * 1.6f;

    int V(float x, float y, float z, float nx, float ny, float nz, Face f, float paint) => m.Add(x, y, z, nx, ny, nz, f, SootAt(x, y, z), f == Face.Broken || f == Face.Steel || f == Face.Front ? BurntAt(x, y, z) : 0, paint);
    /// <summary>A flat four-cornered face, turned so that it looks along the hint.</summary>
    void Quad(Span<float> p, float hx, float hy, float hz, Face f, float paint)
    {
        float ux = p[6] - p[0], uy = p[7] - p[1], uz = p[8] - p[2], vx = p[9] - p[3], vy = p[10] - p[4], vz = p[11] - p[5], nx = uy * vz - uz * vy, ny = uz * vx - ux * vz, nz = ux * vy - uy * vx, l = MathF.Sqrt(nx * nx + ny * ny + nz * nz); if (l < 1e-6f) return; nx /= l; ny /= l; nz /= l;
        bool turn = nx * hx + ny * hy + nz * hz < 0; if (turn) { nx = -nx; ny = -ny; nz = -nz; }
        int a = 0; for (int q = 0; q < 4; q++) { int i = V(p[q * 3], p[q * 3 + 1], p[q * 3 + 2], nx, ny, nz, f, paint); if (q == 0) a = i; }
        if (turn) { m.Tri(a, a + 1, a + 2); m.Tri(a, a + 2, a + 3); } else { m.Tri(a, a + 2, a + 1); m.Tri(a, a + 3, a + 2); }   // the engine wants the front clockwise
    }

    /// <summary>The wall on one side of a room. axis 0: across x, 1: across z; far 1: on the + side.</summary>
    void Side(int axis, int x, int y, int z, int far, bool open)
    {
        int nx = axis == 0 ? x + (far == 1 ? 1 : -1) : x, nz = axis == 1 ? z + (far == 1 ? 1 : -1) : z; bool outer = !In(nx, y, nz);
        if (!outer)
        {
            if (!open || RoomOf(x, y, z) == RoomOf(nx, y, nz)) return; bool other = On(nx, y, nz); if (far == 0 && other) return;   // a wall between two rooms is drawn once
            if (h.Hash(axis == 0 ? nx + 40 : x, y, axis == 0 ? z : nz + 40) < 0.3f && other) { Doorway(axis, x, y, z, far, Paint(x, y, z), Paint(nx, y, nz)); return; }
            Panel(axis, x, y, z, far, false, true, other ? Paint(nx, y, nz) : Paint(x, y, z)); return;
        }
        Panel(axis, x, y, z, far, true, open, 0);
    }
    /// <summary>One wall field, 4 x 4 when it touches a hole. Its border moves in and out where a neighbour is gone.</summary>
    void Panel(int axis, int x, int y, int z, int far, bool outer, bool inside, float paintBack)
    {
        int ax = axis == 0 ? 0 : 1, az = axis == 0 ? 1 : 0; bool torn = false; for (int a = -1; a <= 1; a++) for (int b = -1; b <= 1; b++) torn |= Lost(x + a * ax, y + b, z + a * az);
        int n = torn ? Fine : 1; float len = axis == 0 ? Z(z + 1) - Z(z) : X(x + 1) - X(x), s = far == 1 ? 1 : -1, plane = axis == 0 ? X(x + far) : Z(z + far), back = plane - s * Wall, u0 = axis == 0 ? Z(z) : X(x), v0 = Yy(y), hy = Yy(y + 1) - v0 - (outer ? 0 : Under(x, y, z)); Face front = h.Shape == 2 && y == 0 && x >= WestWing && z >= NorthWing ? Face.Trim : Face.Front; if (!outer) { plane += Wall / 2; back = plane - s * Wall; }
        Span<float> gu = stackalloc float[(Fine + 1) * (Fine + 1)], gv = stackalloc float[(Fine + 1) * (Fine + 1)];
        for (int j = 0; j <= n; j++) for (int i = 0; i <= n; i++)
            {
                float u = i / (float)n, v = j / (float)n, du = 0, dv = 0; int su = i == 0 ? -1 : i == n ? 1 : 0, sv = j == 0 ? -1 : j == n ? 1 : 0;
                if (torn && (su != 0 || sv != 0))
                {
                    bool gu1 = su != 0 && Lost(x + su * ax, y, z + su * az), gv1 = sv != 0 && Lost(x, y + sv, z), diag = su != 0 && sv != 0 && Lost(x + su * ax, y + sv, z + su * az);
                    // the lattice point's own place: the same for every wall that ends there
                    int pu = (axis == 0 ? z : x) * n + i, pv = y * n + j; float r1 = h.Hash(pu + axis * 977, pv, 5 + (axis == 0 ? x + far : z + far) * 7), r2 = h.Hash(pu + axis * 977, pv, 6 + (axis == 0 ? x + far : z + far) * 7);
                    if (su == 0) { if (gv1) dv = Jag(r2) * 0.8f; }
                    else if (sv == 0) { if (gu1) du = Jag(r1) * 0.8f; }
                    else if (gu1 && gv1) { du = -0.8f * r1 * su; dv = -0.8f * r2 * sv; }
                    else if (gu1 && diag) du = Jag(r1); else if (gv1 && diag) dv = Jag(r2);
                }
                gu[j * (n + 1) + i] = u0 + u * len + du; gv[j * (n + 1) + i] = MathF.Max(0, v0 + v * hy + dv);
            }
        float paint = Paint(x, y, z); Span<float> p = stackalloc float[12];
        for (int j = 0; j < n; j++) for (int i = 0; i < n; i++)
            {
                int a = j * (n + 1) + i; Four(p, gu, gv, a, a + 1, a + n + 2, a + n + 1, axis, plane); Quad(p, axis == 0 ? s : 0, 0, axis == 0 ? 0 : s, outer ? front : Face.Plaster, outer ? 0 : paintBack);
                if (inside) { Four(p, gu, gv, a, a + 1, a + n + 2, a + n + 1, axis, back); Quad(p, axis == 0 ? -s : 0, 0, axis == 0 ? 0 : -s, Face.Plaster, paint); }
            }
        if (outer) Dress(axis, x, y, z, s, plane, u0, u0 + len, v0, v0 + hy);
        if (!torn) return;
        for (int e = 0; e < 4; e++)
        {   // the thickness of the wall where it is broken
            int du = e == 0 ? -1 : e == 1 ? 1 : 0, dv = e == 2 ? -1 : e == 3 ? 1 : 0; if (!Lost(x + du * ax, y + dv, z + du * az)) continue;
            for (int q = 0; q < n; q++) { int a = e == 0 ? q * (n + 1) : e == 1 ? q * (n + 1) + n : e == 2 ? q : n * (n + 1) + q, b = a + (e < 2 ? n + 1 : 1); Put(p, 0, gu[a], gv[a], axis, plane); Put(p, 1, gu[b], gv[b], axis, plane); Put(p, 2, gu[b], gv[b], axis, back); Put(p, 3, gu[a], gv[a], axis, back); Quad(p, axis == 0 ? 0 : du, dv, axis == 0 ? du : 0, Face.Broken, h.Hash(q, e, 3)); }
        }
    }
    static void Put(Span<float> p, int i, float u, float v, int axis, float plane) { p[i * 3] = axis == 0 ? plane : u; p[i * 3 + 1] = v; p[i * 3 + 2] = axis == 0 ? u : plane; }
    static void Four(Span<float> p, Span<float> gu, Span<float> gv, int a, int b, int c, int d, int axis, float plane) { Put(p, 0, gu[a], gv[a], axis, plane); Put(p, 1, gu[b], gv[b], axis, plane); Put(p, 2, gu[c], gv[c], axis, plane); Put(p, 3, gu[d], gv[d], axis, plane); }
    /// <summary>A flat roof lies 0.3 m below the top of its storey: walls between rooms end under it, or their heads draw a white grid on the roof.</summary>
    float Under(int x, int y, int z) => h.Shape != 3 && !In(x, y + 1, z) ? 0.3f + Slab * 0.5f : 0;
    void Doorway(int axis, int x, int y, int z, int far, float paint, float paintBack)
    {
        float len = axis == 0 ? Z(z + 1) - Z(z) : X(x + 1) - X(x), s = far == 1 ? 1 : -1, mid = axis == 0 ? X(x + far) : Z(z + far), u0 = axis == 0 ? Z(z) : X(x), v0 = Yy(y), v1 = Yy(y + 1) - Under(x, y, z), a = u0 + len * 0.32f, b = u0 + len * 0.64f, top = v0 + MathF.Min(2.25f, (v1 - v0) * 0.78f);
        for (int q = 0; q < 2; q++) { float pl = mid + (q == 0 ? s : -s) * Wall / 2, d = q == 0 ? s : -s, pt = q == 0 ? paintBack : paint; Rect(axis, pl, u0, a, v0, v1, d, Face.Plaster, pt); Rect(axis, pl, b, u0 + len, v0, v1, d, Face.Plaster, pt); Rect(axis, pl, a, b, top, v1, d, Face.Plaster, pt); }
        Span<float> p = stackalloc float[12]; for (int q = 0; q < 2; q++) { float u = q == 0 ? a : b; Put(p, 0, u, v0, axis, mid - Wall / 2); Put(p, 1, u, v0, axis, mid + Wall / 2); Put(p, 2, u, top, axis, mid + Wall / 2); Put(p, 3, u, top, axis, mid - Wall / 2); float d = q == 0 ? 1 : -1; Quad(p, axis == 0 ? 0 : d, 0, axis == 0 ? d : 0, Face.Plaster, 0.5f); }
        Put(p, 0, a, top, axis, mid - Wall / 2); Put(p, 1, b, top, axis, mid - Wall / 2); Put(p, 2, b, top, axis, mid + Wall / 2); Put(p, 3, a, top, axis, mid + Wall / 2); Quad(p, 0, -1, 0, Face.Plaster, 0.5f);
    }
    void Rect(int axis, float plane, float ua, float ub, float va, float vb, float dir, Face f, float paint) { Span<float> p = stackalloc float[12]; Put(p, 0, ua, va, axis, plane); Put(p, 1, ub, va, axis, plane); Put(p, 2, ub, vb, axis, plane); Put(p, 3, ua, vb, axis, plane); Quad(p, axis == 0 ? dir : 0, 0, axis == 0 ? 0 : dir, f, paint); }

    /// <summary>Floor of a room and the ceiling of the one below it; a lip of broken concrete with steel on every torn side.</summary>
    void Slabs(int x, int y, int z, bool open)
    {
        float x0 = X(x), x1 = X(x + 1), z0 = Z(z), z1 = Z(z + 1), t = Yy(y) + Slab * 0.5f, b = t - Slab, paint = Paint(x, y, z); Span<float> p = stackalloc float[12]; float kind = h.Hash(RoomOf(x, y, z), y, 31);
        if (open) Flat(p, x0, x1, z0, z1, t, 1, kind < 0.28f ? Face.Tiles : Face.Floor, kind * 0.99f + Light(x, y, z)); if (open) Furnish(x, y, z, t, Yy(y + 1) - Slab * 0.5f); if (y > 0) Flat(p, x0, x1, z0, z1, b, -1, Face.Ceiling, paint);
        for (int e = 0; e < 4; e++) { int dx = e == 0 ? -1 : e == 1 ? 1 : 0, dz = e == 2 ? -1 : e == 3 ? 1 : 0; if (Lost(x + dx, y, z + dz)) Lip(x, y, z, dx, dz, t, b, y == 0); }
        if (rough || piece || !open || h.Hash(x, y, z + 500) > 0.4f) return;   // pipes: one up the corner of the room, one under the ceiling that ends in the hole
        for (int e = 0; e < 4; e++)
        {
            int dx = e == 0 ? -1 : e == 1 ? 1 : 0, dz = e == 2 ? -1 : e == 3 ? 1 : 0; if (!Lost(x + dx, y, z + dz)) continue; const float r = 0.055f; float top = Yy(y + 1) - Slab * 0.5f, out_ = 0.25f + 0.7f * h.Hash(x + 7, y, z + 500), high = top - 0.3f, px = dx > 0 ? x0 + 0.3f : dx < 0 ? x1 - 0.3f : x0 + 0.3f, pz = dz > 0 ? z0 + 0.3f : dz < 0 ? z1 - 0.3f : z0 + 0.3f;
            Box(px - r, t, pz - r, px + r, top, pz + r, Face.Metal, Face.Metal); if (dx != 0) Box(dx > 0 ? px : x0 - out_, high - r, pz - r, dx > 0 ? x1 + out_ : px, high + r, pz + r, Face.Metal, Face.Metal); else Box(px - r, high - r, dz > 0 ? pz : z0 - out_, px + r, high + r, dz > 0 ? z1 + out_ : pz, Face.Metal, Face.Metal); return;
        }
    }
    void Top(int x, int y, int z)
    {
        float x0 = X(x), x1 = X(x + 1), z0 = Z(z), z1 = Z(z + 1), t = Yy(y + 1); Span<float> p = stackalloc float[12]; bool roof = !In(x, y + 1, z), open = Open(x, y, z);
        if (!roof) { if (open) Flat(p, x0, x1, z0, z1, t + Slab * 0.5f, 1, Face.Broken, 0.5f); } else if (h.Shape == 3) Slope(x, z, open); else Flat(p, x0, x1, z0, z1, t - 0.3f, 1, Face.Roof, 0);
        if (open) { float low = roof ? t - 0.3f - Slab : t - Slab * 0.5f; Flat(p, x0, x1, z0, z1, low, -1, Face.Ceiling, Paint(x, y, z)); for (int e = 0; e < 4; e++) { int dx = e == 0 ? -1 : e == 1 ? 1 : 0, dz = e == 2 ? -1 : e == 3 ? 1 : 0; if (Lost(x + dx, y, z + dz)) Lip(x, y + 1, z, dx, dz, low + Slab, low, false); } }
        if (!roof || h.Shape is 3 or < 0) return;
        for (int e = 0; e < 4; e++)
        {   // the rim of the roof, where the building ends
            int dx = e == 0 ? -1 : e == 1 ? 1 : 0, dz = e == 2 ? -1 : e == 3 ? 1 : 0; if (In(x + dx, y, z + dz) || h.Shape == 2 && y == 0 || own != null && !own.Rim((x0 + x1) / 2 / h.Xs[h.Nx] * own.W, t / tall * own.H, (z0 + z1) / 2 / h.Zs[h.Nz] * own.D)) continue; const float r = 0.35f, o = 0.15f;
            float ax = dx == 0 ? x0 - (In(x - 1, y, z) ? 0 : o) : dx < 0 ? x0 - o : x1 - r, bx = dx == 0 ? x1 + (In(x + 1, y, z) ? 0 : o) : dx < 0 ? x0 + r : x1 + o, az = dz == 0 ? z0 : dz < 0 ? z0 - o : z1 - r, bz = dz == 0 ? z1 : dz < 0 ? z0 + r : z1 + o; Box(ax, t - 0.25f, az, bx, t + 0.95f, bz, Face.Trim, Face.Trim);
        }
    }
    int WestWing => FirstFrom(h.Xs, 0.55f * h.Xs[h.Nx]); int NorthWing => FirstFrom(h.Zs, 0.52f * h.Zs[h.Nz]);
    static int FirstFrom(float[] l, float v) { int i = 0; while (i < l.Length - 1 && l[i] < v - 0.01f) i++; return i; }
    void Box(float ax, float ay, float az, float bx, float by, float bz, Face side, Face top)
    {
        Rect(0, ax, az, bz, ay, by, -1, side, 0.8f); Rect(0, bx, az, bz, ay, by, 1, side, 0.8f); Rect(1, az, ax, bx, ay, by, -1, side, 0.8f); Rect(1, bz, ax, bx, ay, by, 1, side, 0.8f); Span<float> p = stackalloc float[12]; Flat(p, ax, bx, az, bz, by, 1, top, 0.8f); Flat(p, ax, bx, az, bz, ay, -1, side, 0.8f);
    }
    /// <summary>A pitched roof over one room (TownShapes, shape 3): the ridge runs along x.</summary>
    void Slope(int x, int z, bool open)
    {
        float half = h.Zs[h.Nz] / 2, a = X(x) - (x == 0 ? 0.35f : 0), b = X(x + 1) + (x == h.Nx - 1 ? 0.35f : 0), za = Z(z) - (z == 0 ? 0.6f : 0), zb = Z(z + 1) + (z == h.Nz - 1 ? 0.6f : 0); Span<float> p = stackalloc float[12]; float H(float q) => tall + 0.9f - MathF.Abs(q) / (half + 0.6f) * 3.8f;
        for (int part = 0; part < 2; part++)
        {
            float u = part == 0 ? za : MathF.Max(za, 0), v = part == 0 ? MathF.Min(zb, 0) : zb; if (v - u < 0.01f) continue; Set(p, 0); Quad(p, 0, 1, 0, Face.Slope, 0); if (open || piece) { Set(p, 0.12f); Quad(p, 0, -1, 0, Face.Floor, 0.3f); }
            for (int e = 0; e < 2; e++) if (!On(x + (e == 0 ? -1 : 1), h.Ny - 1, z)) { float gx = e == 0 ? X(x) : X(x + 1), low = Yy(h.Ny), gu = MathF.Max(u, -half), gv = MathF.Min(v, half); p[0] = gx; p[1] = low; p[2] = gu; p[3] = gx; p[4] = low; p[5] = gv; p[6] = gx; p[7] = MathF.Max(low, H(gv) - 0.1f); p[8] = gv; p[9] = gx; p[10] = MathF.Max(low, H(gu) - 0.1f); p[11] = gu; Face f = In(x + (e == 0 ? -1 : 1), h.Ny - 1, z) ? Face.Broken : Face.Trim; if (MathF.Abs(H(gu) - low) + MathF.Abs(H(gv) - low) > 0.05f) Quad(p, e == 0 ? -1 : 1, 0, 0, f, 0.5f); }
            void Set(Span<float> q, float d) { q[0] = a; q[1] = H(u) - d; q[2] = u; q[3] = b; q[4] = H(u) - d; q[5] = u; q[6] = b; q[7] = H(v) - d; q[8] = v; q[9] = a; q[10] = H(v) - d; q[11] = v; }
        }
    }
    /// <summary>What stands out of the outer walls: the ledge over the shops, the ribs of the tall towers.</summary>
    void Dress(int axis, int x, int y, int z, float s, float plane, float ua, float ub, float va, float vb)
    {
        if (h.Shape is 0 or 1 && va <= 4.1f && vb > 4.1f && Yy(h.Ny) > 4.3f)
        {
            const float o = 0.35f; float a = ua, b = ub; if (axis == 1) { if (x == 0) a -= o; if (x == h.Nx - 1) b += o; } float p0 = s > 0 ? plane : plane - o, p1 = s > 0 ? plane + o : plane; if (axis == 0) Box(p0, 3.9f, a, p1, 4.22f, b, Face.Trim, Face.Trim); else Box(a, 3.9f, p0, b, 4.22f, p1, Face.Trim, Face.Trim);
        }
        if (h.Shape == 4 && axis == 1 && (z == 0 || z == h.Nz - 1) && vb > 4.4f && y < h.Ny) for (int i = -2; i <= 2; i++) { float c = i * 0.15f * h.Xs[h.Nx]; if (c < ua || c >= ub) continue; float top = In(x, y + 1, z) ? vb : vb + 1.2f; if (s > 0) Box(c - 0.22f, MathF.Max(4.4f, va), plane, c + 0.22f, top, plane + 0.5f, Face.Trim, Face.Trim); else Box(c - 0.22f, MathF.Max(4.4f, va), plane - 0.5f, c + 0.22f, top, plane, Face.Trim, Face.Trim); }
    }
    /// <summary>The machines on the roof, in the places TownShapes puts them, for as long as the room under them stands.</summary>
    void Gear()
    {
        float W = h.Xs[h.Nx], D = h.Zs[h.Nz]; if (own != null) { Parts(W / own.W, D / own.D); return; } var g = new Rng((uint)(h.Shape * 7 + 3));
        switch (h.Shape)
        {
            case 0: Row(-0.5f, -0.5f, 0.5f, 0.5f, 1, 5); break;
            case 1: Row(-0.5f, -0.5f, 0.5f, 0.5f, 0.42f, 1); Row(-0.25f, -0.25f, 0.25f, 0.25f, 1, 3); break;
            case 2: Row(-0.5f, -0.5f, 0.05f, 0.5f, 1, 3); Row(0.05f, -0.5f, 0.5f, 0.02f, 0.72f, 3); break;
            case 4: Row(-0.3f, -0.3f, 0.3f, 0.3f, 1, 4); break;
            case 3: if (Under(0.2f * W, 0.12f * D, tall)) Box(0.2f * W - 0.4f, tall - 1.4f, 0.12f * D - 0.4f, 0.2f * W + 0.4f, tall + 1.9f, 0.12f * D + 0.4f, Face.Trim, Face.Trim); if (Under(-0.12f * W, D / 2 - 0.1f, 1)) Box(-0.12f * W - 0.9f, 0, D / 2, -0.12f * W + 0.9f, 0.35f, D / 2 + 1.1f, Face.Trim, Face.Trim); break;
        }
        bool Under(float x, float z, float y) { int i = Math.Clamp((int)Where(h.Xs, x - ox), 0, h.Nx - 1), k = Math.Clamp((int)Where(h.Zs, z - oz), 0, h.Nz - 1), j = Math.Clamp((int)Where(h.Ys, y - 0.5f), 0, h.Ny - 1); return On(i, j, k); }
        void Row(float x0, float z0, float x1, float z1, float top, int n)
        {
            for (int i = 0; i < n; i++)
            {
                float x = Num.Lerp(x0, x1, g.Range(0.25f, 0.75f)) * W, z = Num.Lerp(z0, z1, g.Range(0.28f, 0.72f)) * D, w = g.Range(0.7f, 2.2f), d = g.Range(0.7f, 1.8f), k = g.Range(0.9f, 2.4f), y = top * tall; if (!Under(x, z, y) || !Under(x - 0.7f * w, z, y) || !Under(x + 0.7f * w, z, y) || !Under(x, z - 0.7f * d, y) || !Under(x, z + 0.7f * d, y)) continue;   /* half of it over the hole: it has gone down with the room */
                Box(x - w, y - 0.3f, z - d, x + w, y + k, z + d, i == 0 ? Face.Trim : Face.Metal, Face.Metal); if (i == 0) Box(x - w * 0.4f, y + k, z - d * 0.4f, x - w * 0.4f + 0.12f, y + k + 4.5f, z - d * 0.4f + 0.12f, Face.Metal, Face.Metal);
            }
        }
    }
    /// <summary>The kit's parts whose room is there. far: only those one sees from afar.</summary>
    void Parts(float kx, float kz)
    {
        foreach (var s in own.Stands)
        {
            if (rough && !s.Far) continue;
            int i = Math.Clamp((int)Where(h.Xs, s.AX * kx - ox), 0, h.Nx - 1), k = Math.Clamp((int)Where(h.Zs, s.AZ * kz - oz), 0, h.Nz - 1), j = Math.Clamp((int)Where(h.Ys, s.AY), 0, h.Ny - 1); if (!On(i, j, k)) continue; float soot = Soot(i, j, k);
            Emit(s, kx, kz, (x, y, z, nx, ny, nz, colour) => m.Add(x, y, z, nx, ny, nz, Face.Kit, soot, 0, (colour + 0.5f) / 32), m.Tri);
        }
    }
    /// <summary>Hands out the points of one part, flat shaded; the engine wants the front clockwise.</summary>
    public static void Emit(in Stand s, float kx, float kz, Func<float, float, float, float, float, float, int, int> point, Action<int, int, int> tri)
    {
        var k = Kit.All[s.Part]; float px = s.X, py = s.Y, pz = s.Z, sx = s.SX, sy = s.SY, sz = s.SZ; int turn = s.Turn; Span<float> p = stackalloc float[9];
        for (int t = 0; t < k.Colour.Length; t++)
        {
            for (int c = 0; c < 3; c++) { int q = k.Corners[t * 3 + c] * 3; float x = k.Points[q] * sx, z = k.Points[q + 2] * sz; (x, z) = turn switch { 1 => (z, -x), 2 => (-x, -z), 3 => (-z, x), _ => (x, z) }; p[c * 3] = (px + x) * kx; p[c * 3 + 1] = py + k.Points[q + 1] * sy; p[c * 3 + 2] = (pz + z) * kz; }
            float ux = p[3] - p[0], uy = p[4] - p[1], uz = p[5] - p[2], vx = p[6] - p[0], vy = p[7] - p[1], vz = p[8] - p[2], nx = uy * vz - uz * vy, ny = uz * vx - ux * vz, nz = ux * vy - uy * vx, l = MathF.Sqrt(nx * nx + ny * ny + nz * nz); if (l < 1e-9f) continue; nx /= l; ny /= l; nz /= l;
            int a = point(p[0], p[1], p[2], nx, ny, nz, k.Colour[t]), b = point(p[3], p[4], p[5], nx, ny, nz, k.Colour[t]), e = point(p[6], p[7], p[8], nx, ny, nz, k.Colour[t]); tri(a, e, b);
        }
    }
    void Flat(Span<float> p, float x0, float x1, float z0, float z1, float y, int up, Face f, float paint) { p[0] = x0; p[1] = y; p[2] = z0; p[3] = x1; p[4] = y; p[5] = z0; p[6] = x1; p[7] = y; p[8] = z1; p[9] = x0; p[10] = y; p[11] = z1; Quad(p, 0, up, 0, f, paint); }

    void Lip(int x, int y, int z, int dx, int dz, float t, float b, bool ground)
    {
        int axis = dx != 0 ? 1 : 0; float len = axis == 1 ? Z(z + 1) - Z(z) : X(x + 1) - X(x), edge = axis == 1 ? X(x + (dx > 0 ? 1 : 0)) : Z(z + (dz > 0 ? 1 : 0)), u0 = axis == 1 ? Z(z) : X(x), s = dx + dz; int pe = axis == 1 ? x + (dx > 0 ? 1 : 0) : z + (dz > 0 ? 1 : 0), pu = (axis == 1 ? z : x) * Fine;
        Span<float> o = stackalloc float[Fine + 1], g = stackalloc float[Fine + 1], p = stackalloc float[12]; for (int i = 0; i <= Fine; i++) { float r = h.Hash(pu + i, y * 5 + 1, pe * 3 + axis); o[i] = 0.06f + 1.05f * r * r; g[i] = ground ? 0 : o[i] * o[i] * 0.42f; }
        void At(Span<float> q, int i, int k, float d, float yy) { float u = u0 + len * k / Fine; q[i * 3] = axis == 1 ? edge + s * d : u; q[i * 3 + 1] = yy; q[i * 3 + 2] = axis == 1 ? u : edge + s * d; }
        for (int i = 0; i < Fine; i++)
        {
            float w = h.Hash(pu + i, y, 9 + pe); At(p, 0, i, 0, t); At(p, 1, i + 1, 0, t); At(p, 2, i + 1, o[i + 1], t - g[i + 1]); At(p, 3, i, o[i], t - g[i]); Quad(p, 0, 1, 0, Face.Broken, w); if (ground) continue;
            At(p, 0, i, o[i], t - g[i]); At(p, 1, i + 1, o[i + 1], t - g[i + 1]); At(p, 2, i + 1, o[i + 1] * 0.86f, b - g[i + 1]); At(p, 3, i, o[i] * 0.86f, b - g[i]); Quad(p, dx, 0.05f, dz, Face.Broken, w); At(p, 0, i, 0, b); At(p, 1, i + 1, 0, b); At(p, 2, i + 1, o[i + 1] * 0.86f, b - g[i + 1]); At(p, 3, i, o[i] * 0.86f, b - g[i]); Quad(p, 0, -1, 0, Face.Broken, w * 0.6f);
            if (!rough && h.Hash(pu + i, y, 40 + pe) < 0.42f)
            {   // a bar, bent once
                float u = u0 + len * (i + 0.5f) / Fine, d = (o[i] + o[i + 1]) / 2 - 0.05f, yy = (t + b) / 2 - (g[i] + g[i + 1]) / 2, l = 0.35f + 0.9f * h.Hash(pu + i, y, 41 + pe), up = h.Hash(pu + i, y, 42 + pe) < 0.3f ? 0.5f : -0.8f, side = (h.Hash(pu + i, y, 43 + pe) - 0.5f) * 0.8f;
                Bar(u, d, yy, u + side * 0.2f, d + l * 0.45f, yy - 0.02f); Bar(u + side * 0.2f, d + l * 0.45f, yy - 0.02f, u + side * l, d + l * 0.75f, yy + up * l * 0.6f);
            }
        }
        void Bar(float ua, float da, float ya, float ub, float db, float yb)
        {
            Span<float> q = stackalloc float[12]; const float r = 0.022f; for (int k = 0; k < 3; k++) { float a0 = k * 2.0944f, a1 = a0 + 2.0944f, cu0 = MathF.Cos(a0) * r, cy0 = MathF.Sin(a0) * r, cu1 = MathF.Cos(a1) * r, cy1 = MathF.Sin(a1) * r; Pt(q, 0, ua + cu0, da, ya + cy0); Pt(q, 1, ub + cu0, db, yb + cy0); Pt(q, 2, ub + cu1, db, yb + cy1); Pt(q, 3, ua + cu1, da, ya + cy1); float hu = cu0 + cu1; Quad(q, axis == 1 ? 0 : hu, cy0 + cy1, axis == 1 ? hu : 0, Face.Steel, 0); }
            void Pt(Span<float> w, int i, float u, float d, float yy) { w[i * 3] = axis == 1 ? edge + s * d : u; w[i * 3 + 1] = yy; w[i * 3 + 2] = axis == 1 ? u : edge + s * d; }
        }
    }
    /// <summary>A ground floor that is gone leaves its slab, scraps of its floor and stubs of the outer wall.</summary>
    void Footing(int x, int z, int k)
    {
        float x0 = X(x), x1 = X(x + 1), z0 = Z(z), z1 = Z(z + 1); Span<float> p = stackalloc float[12]; float r = h.Hash(x, z, 51); Flat(p, x0, x1, z0, z1, 0.08f, 1, r < 0.35f ? (h.Hash(RoomOf(x, 0, z), 0, 31) < 0.28f ? Face.Tiles : Face.Floor) : Face.Broken, r);
        for (int e = 0; e < 4; e++)
        {
            int dx = e == 0 ? -1 : e == 1 ? 1 : 0, dz = e == 2 ? -1 : e == 3 ? 1 : 0; if (In(x + dx, 0, z + dz)) continue; float q = h.Hash(x + e, z, 52); if (q > 0.65f) continue; int axis = dx != 0 ? 0 : 1; float s = dx + dz, pl = axis == 0 ? (dx < 0 ? x0 : x1) : dz < 0 ? z0 : z1, a = (axis == 0 ? z0 : x0) + 0.9f * h.Hash(x, z, 53 + e), b = (axis == 0 ? z1 : x1) - 0.9f * h.Hash(x, z, 57 + e), ha = 0.15f + 1.5f * q * q, hb = 0.15f + 1.2f * h.Hash(x, z, 61 + e) * q;
            for (int o = 0; o < 2; o++) { float pp = pl - (o == 0 ? 0 : s * Wall); Put(p, 0, a, 0, axis, pp); Put(p, 1, b, 0, axis, pp); Put(p, 2, b, hb, axis, pp); Put(p, 3, a, ha, axis, pp); float d = o == 0 ? s : -s; Quad(p, axis == 0 ? d : 0, 0, axis == 0 ? 0 : d, o == 0 ? Face.Front : Face.Broken, 0.4f); }
            Put(p, 0, a, ha, axis, pl); Put(p, 1, b, hb, axis, pl); Put(p, 2, b, hb, axis, pl - s * Wall); Put(p, 3, a, ha, axis, pl - s * Wall); Quad(p, 0, 1, 0, Face.Broken, 0.8f);
        }
    }
}
