using System;
using System.Collections.Generic;

namespace Deepmaw.Core;

/// <summary>A door in a shop front at street level: the middle of its foot on the wall, the way it looks (to the street), and its house.</summary>
public readonly record struct Door(float X, float Y, float Z, float Yaw, int House);

/// <summary>People go into the houses and come out again. The doors are those that shaders/city/front.gdshaderinc paints: one in the middle of every shop. Whoever is inside is not found by anybody (Food.Hide).
/// Who goes where and when follows from its number and the second, never from a clock of its own: online every PC finds the same.</summary>
public sealed partial class Crowd
{
    public readonly List<Door> Doors = new();
    /// <summary>0 on the street, 1 on its way to a door, 2 inside, 3 on its way out. GoesTo: which door.</summary>
    public byte[] Inside = Array.Empty<byte>(); public short[] GoesTo = Array.Empty<short>(); int[] doorsOf = Array.Empty<int>();
    /// <summary>How deep in the wall one stops to be seen, how far out one belongs to the pavement again.</summary>
    const float In = 0.7f, Out = 0.9f; public const int MostDoors = 4095;

    /// <summary>Every shop front that stands at its pavement, block by block; not where a table or a tub bars the way.</summary>
    void FindDoors()
    {
        Inside = new byte[People]; GoesTo = new short[People]; Doors.Clear(); doorsOf = new int[town.Block.Length + 1]; for (int i = 0; i < town.Block.Length; i++)
        {
            doorsOf[i] = Doors.Count; if (town.Block[i] != 1) continue; float x0 = Town.ColX(i % Town.Cols), z0 = Town.RowZ(i / Town.Cols), x1 = x0 + Town.BlockW, z1 = z0 + Town.BlockD;
            foreach (int id in town.HousesOf(i))
            {
                var b = town.Buildings[id]; if (Kind.Of(b.Shape) is { } k && (!k.Shops || k.Alone)) continue; for (int side = 0; side < 4; side++)
                {
                    int nx = side == 1 ? 1 : side == 3 ? -1 : 0, nz = side == 0 ? 1 : side == 2 ? -1 : 0; float wx = b.X + nx * b.W / 2, wz = b.Z + nz * b.D / 2, kerb = nx > 0 ? x1 - wx : nx < 0 ? wx - x0 : nz > 0 ? z1 - wz : wz - z0; if (MathF.Abs(kerb - Town.Walk) > 1.3f) continue;
                    float wide = nx != 0 ? b.D : b.W; int n = Math.Max(1, (int)MathF.Floor(wide / 4.6f)); for (int s = 0; s < n && Doors.Count < MostDoors; s++)
                    {
                        float u = ((s + 0.5f) / n - 0.5f) * wide; if (b.Shape == 2 && (nx > 0 || nz > 0) && u > (nz > 0 ? 0.05f : 0.02f) * wide - 0.7f) continue; /* there this shape has a porch of plain stone (game/City/TownShapes.cs) */ float x = wx + (nx != 0 ? 0 : u), z = wz + (nx != 0 ? u : 0), y = town.Island.HeightAt(x + nx, z + nz); if (MathF.Abs(y - b.Y) > 0.35f || !town.Solid(x - nx * 0.4f, b.Y + 1, z - nz * 0.4f) || town.Solid(x + nx * 0.4f, b.Y + 1, z + nz * 0.4f) || Blocks(x + nx * 0.7f, z + nz * 0.7f, 0.2f) >= 0) continue;
                        Doors.Add(new(x, y, z, MathF.Atan2(nx, nz), id));
                    }
                }
            }
        }
        doorsOf[^1] = Doors.Count; if (Doors.Count == 0) return;
        for (int i = 0; i < People; i++) if (!Stands[i] && !Sits[i] && Dice(i, 81) < 0.12f && town.Block[block[i]] == 1) { int n = doorsOf[block[i] + 1] - doorsOf[block[i]]; if (n > 0) Enter(i, doorsOf[block[i]] + (int)(Dice(i, 82) * n)); }
    }
    void Enter(int i, int door) { var d = Doors[door]; float s = MathF.Sin(d.Yaw), c = MathF.Cos(d.Yaw); GoesTo[i] = (short)door; Inside[i] = 2; X[i] = d.X - s * In; Z[i] = d.Z - c * In; Vx[i] = Vz[i] = 0; Yaw[i] = d.Yaw; int e = PersonFood[i]; food.Move(e, X[i], Y[i], Z[i], Yaw[i]); food.Hide(e); }
    /// <summary>The room behind the door is still there and nobody tears at the house.</summary>
    bool Usable(in Door d) => town.Buildings[d.House].Down <= 0 && !town.Opened.ContainsKey(d.House);

    /// <summary>Takes a walker to a door near by; in fear it looks further and runs.</summary>
    void Seek(int i, int beat, float gd)
    {
        bool afraid = Fear[i] > 0.3f; if (Inside[i] != 0 || over[i] != 0 || down[i] > 0 || Doors.Count == 0 || Dice(i, beat * 7 + 83) > (afraid ? 0.35f : 0.013f) || afraid && gd < 9) return;
        int a = doorsOf[block[i]], b = doorsOf[block[i] + 1], at = -1; float best = afraid ? 10 : 5; for (int k = a; k < b; k++) { var d = Doors[k]; float x = d.X - X[i], z = d.Z - Z[i], q = MathF.Sqrt(x * x + z * z); if (q < best && Usable(d)) { best = q; at = k; } } if (at >= 0) { GoesTo[i] = (short)at; Inside[i] = 1; }
    }
    /// <summary>True: it is on its way through a door, dx and dz tell where to.</summary>
    bool Through(int i, float dt, float gd, ref float v)
    {
        if (Inside[i] is not (1 or 3)) return false; var d = Doors[GoesTo[i]]; float s = MathF.Sin(d.Yaw), c = MathF.Cos(d.Yaw), x = X[i] - d.X, z = Z[i] - d.Z, outward = x * s + z * c, side = MathF.Abs(x * c - z * s); bool leaves = Inside[i] == 3;
        if (down[i] > 0 || !leaves && (!Usable(d) || outward > 12 || gd < 5)) { Inside[i] = 0; return false; }
        if (leaves ? outward > Out : outward < 0.15f - In && side < 0.4f) { if (leaves) { Inside[i] = 0; return false; } Enter(i, GoesTo[i]); return true; }
        float to = leaves ? Out + 0.5f : side > 0.25f ? 0.8f : -In - 0.4f, tx = d.X + s * to - X[i], tz = d.Z + c * to - Z[i]; if (Fear[i] > 0.3f) v += Fear[i] * 3; else if (outward < 1) v = MathF.Min(v, 1.1f);
        Yaw[i] += Num.AngDiff(Yaw[i], MathF.Atan2(tx, tz)) * MathF.Min(1, dt * 9); Vx[i] = MathF.Sin(Yaw[i]) * v; Vz[i] = MathF.Cos(Yaw[i]) * v; if (side > 0.35f && outward < 0.35f) { Vx[i] = s * v; Vz[i] = c * v; } Do(i, Fear[i] > 0.3f ? Deed.Run : Deed.Walk, dt); return true;
    }
    /// <summary>Inside: comes out after a while, not while something large is near; at once and in panic when its house is torn open or falls.</summary>
    void Indoors(World w, int i)
    {
        var d = Doors[GoesTo[i]]; bool hit = !Usable(d); if (!hit) { int beat = (int)(w.Tick / 60) + i; if (w.Tick / Think % 20 != i % 20 || Dice(i, beat * 5 + 84) > 0.03f) return; foreach (var m in w.Monsters) if (m.Alive && m.R > 0.55f) { float x = m.X - d.X, z = m.Z - d.Z, q = 14 * m.R + 10; if (x * x + z * z < q * q) return; } }
        float s = MathF.Sin(d.Yaw), c = MathF.Cos(d.Yaw); if (hit) { X[i] = d.X + s * 0.5f; Z[i] = d.Z + c * 0.5f; Fear[i] = 1; } else Fear[i] = 0; Inside[i] = (byte)(hit ? 0 : 3); Yaw[i] = d.Yaw; Y[i] = Ground(X[i], Z[i]); dir[i] = (sbyte)(Dice(i, (int)(w.Tick / 60) + 85) < 0.5f ? 1 : -1); int e = PersonFood[i]; food.Move(e, X[i], Y[i], Z[i], Yaw[i]); food.Show(e); Do(i, hit ? Deed.Panic : Deed.Walk, 0);
    }
    /// <summary>Online guest: the host says where this one is on its way through a door.</summary>
    internal void Told(int i, int inside, int door) { if (inside != 0 && door >= Doors.Count) return; int e = PersonFood[i]; if (inside == 2) { if (Inside[i] != 2) Enter(i, door); return; } if (Inside[i] == 2) food.Show(e); Inside[i] = (byte)inside; GoesTo[i] = (short)door; }
}
