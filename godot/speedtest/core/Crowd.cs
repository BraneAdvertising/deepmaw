// 3000 people and 600 cars. Plain C#, no engine types: data in arrays, one fixed step of 1/60 s, the work of a step split over the processor's cores.
// People walk round their blocks, keep out of each other's way and run from the giant; cars keep their lane and distance, obey the lights and stop before the giant. What it steps on is flat.
using System;
using System.Threading.Tasks;

namespace SpeedTest.Core;

public sealed class Crowd
{
    public const float Dt = 1f / 60;
    public readonly int People, Cars;
    public readonly float[] X, Z, Yaw, Px, Pz, Speed, Phase;                     // people: now, one step ago, walking pace, place in the step
    public readonly float[] Cx, Cz, Cpx, Cpz, Cyaw, Cv; public readonly byte[] Flat; public readonly byte[] Kind;
    public float GiantX, GiantZ, GiantR = 12; public float[] FootX = new float[2], FootZ = new float[2]; public bool[] FootDown = new bool[2]; public float FootR = 4.5f;
    public double Time; public int Crushed;
    readonly float[] _nx, _nz, _fear; readonly sbyte[] _dir; readonly int[] _block; readonly float[] _off;
    readonly float[] _lane, _s; readonly sbyte[] _cd; readonly bool[] _alongX;
    readonly int[] _head, _next, _chead, _cnext; const float Cell = 4, CCell = 12; const int Gw = 512, Cw = 192; readonly ParallelOptions _po;
    readonly int _c0, _c1, _r1;

    public Crowd(int people, int cars, ulong seed = 11, int rows = 13, int cols = 6)
    {
        People = people; Cars = cars; X = new float[people]; Z = new float[people]; Yaw = new float[people]; Px = new float[people]; Pz = new float[people]; Speed = new float[people]; Phase = new float[people];
        _nx = new float[people]; _nz = new float[people]; _fear = new float[people]; _dir = new sbyte[people]; _block = new int[people]; _off = new float[people];
        Cx = new float[cars]; Cz = new float[cars]; Cpx = new float[cars]; Cpz = new float[cars]; Cyaw = new float[cars]; Cv = new float[cars]; Flat = new byte[cars]; Kind = new byte[cars]; _lane = new float[cars]; _s = new float[cars]; _cd = new sbyte[cars]; _alongX = new bool[cars];
        _head = new int[Gw * Gw]; _next = new int[people]; _chead = new int[Cw * Cw]; _cnext = new int[cars]; _po = new ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount - 2) };
        _c0 = CityPlan.HalfCols - cols; _c1 = CityPlan.HalfCols + cols; _r1 = rows; var g = new Rng(seed);
        for (int i = 0; i < people; i++)
        {
            int c = g.F() < 0.5f ? CityPlan.HalfCols - 1 + g.I(2) : _c0 + g.I(_c1 - _c0), r = g.I(_r1); _block[i] = r * CityPlan.Cols + c; _dir[i] = (sbyte)(g.F() < 0.5f ? 1 : -1); _off[i] = g.R(-1.1f, 1.3f); Speed[i] = g.R(1.05f, 1.75f); Phase[i] = g.R(0, 6.28f);
            float x0 = CityPlan.ColX(c), z0 = CityPlan.RowZ(r), t = g.F() * 2 * (CityPlan.BlockW + CityPlan.BlockD); Around(x0, z0, 1.6f + _off[i], t, out X[i], out Z[i]); Px[i] = X[i]; Pz[i] = Z[i];
        }
        for (int i = 0; i < cars; i++) Place(ref g, i);
    }
    void Place(ref Rng g, int i)
    {
        float u = g.F(); Kind[i] = (byte)(u < 0.72f ? 0 : u < 0.93f ? 1 : 2); _cd[i] = (sbyte)(g.F() < 0.5f ? 1 : -1); Flat[i] = 0;
        if (g.F() < 0.3f) { _alongX[i] = false; _lane[i] = -_cd[i] * (g.F() < 0.5f ? 3f : 7.2f); }                                                        // the boulevard, two lanes each way
        else if (g.F() < 0.55f) { _alongX[i] = false; int c = _c0 + g.I(_c1 - _c0); float x = CityPlan.ColX(c); _lane[i] = (c < CityPlan.HalfCols ? x - CityPlan.Street / 2 : x + CityPlan.BlockW + CityPlan.Street / 2) - _cd[i] * 2.6f; }
        else { _alongX[i] = true; _lane[i] = CityPlan.RowZ(g.I(_r1)) - CityPlan.Street / 2 + _cd[i] * 2.6f; }
        _s[i] = _alongX[i] ? g.R(Lo(true), Hi(true)) : g.R(Lo(false), Hi(false)); Cv[i] = g.R(7, 12); Put(i); Cpx[i] = Cx[i]; Cpz[i] = Cz[i]; Cyaw[i] = _alongX[i] ? _cd[i] * MathF.PI / 2 : _cd[i] > 0 ? 0 : MathF.PI;
    }
    float Lo(bool x) => x ? CityPlan.ColX(_c0) - 40 : CityPlan.RowZ(_r1 - 1) - 30; float Hi(bool x) => x ? CityPlan.ColX(_c1 - 1) + CityPlan.BlockW + 40 : CityPlan.FirstZ + 6;
    void Put(int i) { if (_alongX[i]) { Cx[i] = _s[i]; Cz[i] = _lane[i]; } else { Cx[i] = _lane[i]; Cz[i] = _s[i]; } }
    static void Around(float x0, float z0, float off, float t, out float x, out float z)
    {
        float w = CityPlan.BlockW, d = CityPlan.BlockD; if (t < w) { x = x0 + t; z = z0 + off; } else if (t < w + d) { x = x0 + w - off; z = z0 + t - w; } else if (t < 2 * w + d) { x = x0 + w - (t - w - d); z = z0 + d - off; } else { x = x0 + off; z = z0 + d - (t - 2 * w - d); }
    }
    static int Key(float x, float z, float cell, int n) => (((int)MathF.Floor(x / cell)) & (n - 1)) + ((((int)MathF.Floor(z / cell)) & (n - 1)) * n);
    static int CKey(float x, float z) { int a = (int)MathF.Floor(x / CCell) % Cw, b = (int)MathF.Floor(z / CCell) % Cw; if (a < 0) a += Cw; if (b < 0) b += Cw; return a + b * Cw; }

    public void Step()
    {
        Time += Dt; Array.Fill(_head, -1); Array.Fill(_chead, -1);
        for (int i = 0; i < People; i++) { int k = Key(X[i], Z[i], Cell, Gw); _next[i] = _head[k]; _head[k] = i; }
        for (int i = 0; i < Cars; i++) { int k = CKey(Cx[i], Cz[i]); _cnext[i] = _chead[k]; _chead[k] = i; }
        const int Chunk = 128; int n = (People + Chunk - 1) / Chunk; Parallel.For(0, n, _po, b => { int e = Math.Min(People, (b + 1) * Chunk); for (int i = b * Chunk; i < e; i++) Person(i); });
        n = (Cars + Chunk - 1) / Chunk; Parallel.For(0, n, _po, b => { int e = Math.Min(Cars, (b + 1) * Chunk); for (int i = b * Chunk; i < e; i++) Drive(i); });
        Buffer.BlockCopy(X, 0, Px, 0, People * 4); Buffer.BlockCopy(Z, 0, Pz, 0, People * 4); Buffer.BlockCopy(_nx, 0, X, 0, People * 4); Buffer.BlockCopy(_nz, 0, Z, 0, People * 4);
        for (int i = 0; i < Cars; i++) { Cpx[i] = Cx[i]; Cpz[i] = Cz[i]; float a = Cx[i], b = Cz[i]; Put(i); if (MathF.Abs(a - Cx[i]) + MathF.Abs(b - Cz[i]) > 20) { Cpx[i] = Cx[i]; Cpz[i] = Cz[i]; } }
        for (int f = 0; f < 2; f++) if (FootDown[f]) Stamp(FootX[f], FootZ[f]);
    }
    void Stamp(float x, float z)
    {
        for (int i = 0; i < Cars; i++) if (Flat[i] == 0) { float dx = Cx[i] - x, dz = Cz[i] - z; if (dx * dx + dz * dz < FootR * FootR) { Flat[i] = 1; Cv[i] = 0; Crushed++; } }
    }
    void Person(int i)
    {
        float x = X[i], z = Z[i]; int c = _block[i] % CityPlan.Cols, r = _block[i] / CityPlan.Cols; float x0 = CityPlan.ColX(c), z0 = CityPlan.RowZ(r), x1 = x0 + CityPlan.BlockW, z1 = z0 + CityPlan.BlockD, m = 1.6f + _off[i], v = Speed[i], dx, dz;
        float gx = x - GiantX, gz = z - GiantZ, gd = MathF.Sqrt(gx * gx + gz * gz), see = GiantR * 6.5f; _fear[i] = gd < see ? MathF.Min(1, _fear[i] + Dt * 2) : MathF.Max(0, _fear[i] - Dt * 0.2f); float fear = _fear[i];
        // the way round the block: along the nearest side, in the person's own direction
        float dn = z - z0, ds = z1 - z, dw = x - x0, de = x1 - x, q = MathF.Min(MathF.Min(dn, ds), MathF.Min(dw, de)); int d = _dir[i];
        if (q == dn) { dx = d; dz = (m - dn) * 0.7f; } else if (q == ds) { dx = -d; dz = (ds - m) * 0.7f; } else if (q == de) { dz = d; dx = (de - m) * 0.7f; } else { dz = -d; dx = (m - dw) * 0.7f; }
        if (fear > 0.05f && gd > 0.01f) { float k = fear * 1.6f; dx = dx * (1 - fear * 0.8f) + gx / gd * k; dz = dz * (1 - fear * 0.8f) + gz / gd * k; v += fear * 4.2f; }
        // room for the others
        int bx = (int)MathF.Floor(x / Cell), bz = (int)MathF.Floor(z / Cell); float sx = 0, sz = 0;
        for (int a = -1; a <= 1; a++) for (int b = -1; b <= 1; b++) for (int j = _head[((bx + a) & (Gw - 1)) + ((bz + b) & (Gw - 1)) * Gw]; j >= 0; j = _next[j]) { if (j == i) continue; float ox = x - X[j], oz = z - Z[j], o = ox * ox + oz * oz; if (o > 1.4f || o < 1e-6f) continue; o = MathF.Sqrt(o); float p = (1.18f - o) / o; sx += ox * p; sz += oz * p; }
        dx += sx * 0.9f; dz += sz * 0.9f; float l = MathF.Sqrt(dx * dx + dz * dz); if (l > 1e-4f) { dx /= l; dz /= l; }
        float want = MathF.Atan2(dx, dz), dy = want - Yaw[i]; dy -= MathF.Round(dy / 6.2831853f) * 6.2831853f; Yaw[i] += dy * MathF.Min(1, Dt * 7); float nx = x + MathF.Sin(Yaw[i]) * v * Dt, nz = z + MathF.Cos(Yaw[i]) * v * Dt;
        // houses are solid
        float ix0 = x0 + CityPlan.Walk, ix1 = x1 - CityPlan.Walk, iz0 = z0 + CityPlan.Walk, iz1 = z1 - CityPlan.Walk; if (nx > ix0 && nx < ix1 && nz > iz0 && nz < iz1) { float e0 = nx - ix0, e1 = ix1 - nx, e2 = nz - iz0, e3 = iz1 - nz, e = MathF.Min(MathF.Min(e0, e1), MathF.Min(e2, e3)); if (e == e0) nx = ix0; else if (e == e1) nx = ix1; else if (e == e2) nz = iz0; else nz = iz1; }
        // whoever ran to another block walks round that one from now on
        if (nx < x0 - 8 || nx > x1 + 8 || nz < z0 - 8 || nz > z1 + 8) { int nc = c, nr = r; if (nx < x0 - 8 && c > _c0) nc--; else if (nx > x1 + 8 && c < _c1 - 1) nc++; if (nz > z1 + 8 && r > 0) nr--; else if (nz < z0 - 8 && r < _r1 - 1) nr++; _block[i] = nr * CityPlan.Cols + nc; }
        nx = Math.Clamp(nx, Lo(true), Hi(true)); nz = Math.Clamp(nz, Lo(false), -66); _nx[i] = nx; _nz[i] = nz; Phase[i] += v * Dt * (v > 3 ? 2.7f : 4.2f);
    }
    /// <summary>Is the light at this crossing green for traffic along x?</summary>
    bool GreenX(float x, float z) { int h = (int)MathF.Round(x / CityPlan.PitchX) * 7 + (int)MathF.Round(z / CityPlan.PitchZ) * 5; double t = (Time + (h & 7) * 1.9) % 22; return t < 9.5; }
    void Drive(int i)
    {
        if (Flat[i] != 0) return; bool ax = _alongX[i]; float s = _s[i], d = _cd[i], v = Cv[i], top = 7.5f + (i % 7) * 0.75f, free = 40, half = Kind[i] == 2 ? 6.2f : 2.6f;
        for (float a = 0; a <= 24; a += CCell) { float px = ax ? s + d * a : _lane[i], pz = ax ? _lane[i] : s + d * a; for (int j = _chead[CKey(px, pz)]; j >= 0; j = _cnext[j]) { if (j == i) continue; float along = (ax ? Cx[j] - s : Cz[j] - s) * d, side = MathF.Abs(ax ? Cz[j] - _lane[i] : Cx[j] - _lane[i]); if (along > 0 && side < 1.9f) free = MathF.Min(free, along - half - (Kind[j] == 2 ? 6.2f : 2.6f) - 1.6f); } }
        // the next crossing
        float line = NextStop(ax, s, _lane[i], d, half, out float cx, out float cz); if (line >= 0 && line < 26) { bool gx = GreenX(cx, cz); double t = (Time) % 22; if (gx != ax) free = MathF.Min(free, line); }
        float gdx = Cx[i] - GiantX, gdz = Cz[i] - GiantZ; if (gdx * gdx + gdz * gdz < GiantR * GiantR * 22 && (ax ? GiantX - s : GiantZ - s) * d > -4) free = MathF.Min(free, 0);
        float go = Math.Clamp(MathF.Sqrt(MathF.Max(0, 2 * 4.5f * free)), 0, top); v = go < v ? MathF.Max(go, v - 9 * Dt) : MathF.Min(go, v + 2.6f * Dt); Cv[i] = v; s += d * v * Dt; if (s > Hi(ax)) s = Lo(ax); else if (s < Lo(ax)) s = Hi(ax); _s[i] = s;
    }
    /// <summary>Metres to the stop line of the next crossing in front, or -1.</summary>
    float NextStop(bool ax, float s, float lane, float d, float half, out float cx, out float cz)
    {
        float best = 1e9f, at = 0; if (ax) { for (int c = _c0; c < _c1; c++) { float x = CityPlan.ColX(c); Try(c < CityPlan.HalfCols ? x - 8 : x + CityPlan.BlockW + 8, 8); } Try(0, CityPlan.HalfBoulevard); } else for (int r = 0; r < _r1; r++) Try(CityPlan.RowZ(r) - 8, 8);
        void Try(float mid, float w) { float g = (mid - s) * d - w - half - 1.5f; if (g > -1.2f && g < best) { best = g; at = mid; } }
        cx = ax ? at : lane; cz = ax ? lane : at; return best > 1e8f ? -1 : MathF.Max(0, best);
    }
}
