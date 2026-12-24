using System;
using System.Collections.Generic;

namespace Deepmaw.Core;

/// <summary>A door that walkers use: the middle of its foot on the wall, the way out, its house and its number in Town.Doors (core/City/Doors.cs).</summary>
public readonly record struct Gate(float X, float Y, float Z, float Yaw, int House, int Id);

/// <summary>People go into the houses and come out again, through the doors of the town (core/City/Doors.cs). Whoever is inside is not found by anybody (Food.Hide).
/// Who goes where and when follows from its number and the second, never from a clock of its own: online every PC finds the same.</summary>
public sealed partial class Crowd
{
    public readonly List<Gate> Doors = new();
    /// <summary>0 on the street, 1 on its way to a door, 2 inside, 3 on its way out. GoesTo: which door.</summary>
    public byte[] Inside = Array.Empty<byte>(); public short[] GoesTo = Array.Empty<short>(); int[] doorsOf = Array.Empty<int>();
    /// <summary>How deep in the wall one stops to be seen, how far out one belongs to the pavement again.</summary>
    const float In = 0.7f, Out = 0.9f; public const int MostDoors = 4095;

    /// <summary>The doors of the blocks, block by block; not where a table or a tub bars the way.</summary>
    bool night; World now;   // late in the evening most people are at home
    void FindDoors()
    {
        FindSteps(); night = Late(now);
        Inside = new byte[People]; GoesTo = new short[People]; Doors.Clear(); doorsOf = new int[town.Block.Length + 1]; var of = new List<Gate>[town.Block.Length];
        for (int k = 0; k < town.Doors.Count; k++)
        {
            var d = town.Doors[k]; if (d.House >= town.InBlocks) continue; float s = MathF.Sin(d.Yaw), c = MathF.Cos(d.Yaw); if (Blocks(d.X + 0.35f * s, d.Z + 0.35f * c, 0.2f) >= 0) continue; int bc = Town.ColAt(d.X), br = Town.RowAt(d.Z); if (town.At(bc, br) != 1) continue; (of[br * Town.Cols + bc] ??= new()).Add(new(d.X - 0.35f * s, d.Y, d.Z - 0.35f * c, d.Yaw, d.House, k));
        }
        for (int i = 0; i < of.Length; i++) { doorsOf[i] = Doors.Count; if (of[i] != null && Doors.Count + of[i].Count < MostDoors) Doors.AddRange(of[i]); }
        doorsOf[^1] = Doors.Count; if (Doors.Count == 0) return;
        for (int i = 0; i < FirstGuest; i++) if (!Stands[i] && !Sits[i] && Dice(i, 81) < (night ? 0.8f : 0.12f) && town.Block[block[i]] == 1) { int n = doorsOf[block[i] + 1] - doorsOf[block[i]]; if (n > 0) Enter(i, doorsOf[block[i]] + (int)(Dice(i, 82) * n)); }
    }
    void Enter(int i, int door) { var d = Doors[door]; float s = MathF.Sin(d.Yaw), c = MathF.Cos(d.Yaw); GoesTo[i] = (short)door; Inside[i] = 2; X[i] = d.X - s * In; Z[i] = d.Z - c * In; Y[i] = Ground(X[i], Z[i]); /* else it keeps the height of the street it came from */ Vx[i] = Vz[i] = 0; Yaw[i] = d.Yaw; int e = PersonFood[i]; food.Move(e, X[i], Y[i], Z[i], Yaw[i]); food.Hide(e); }
    /// <summary>Nobody has torn at the house.</summary>
    bool Quiet(in Gate d) => town.Buildings[d.House].Down <= 0 && !town.Opened.ContainsKey(d.House); bool Usable(in Gate d) => Quiet(d) && town.Open(d.Id);

    /// <summary>Takes a walker to a door near by; in fear it looks further and runs.</summary>
    void Seek(int i, int beat, float gd, bool hears = false)
    {
        bool afraid = Fear[i] > 0.3f; if (Inside[i] != 0 || over[i] != 0 || down[i] > 0 || Doors.Count == 0 || !hears && Dice(i, beat * 7 + 83) > (afraid ? 0.35f : 0.013f) || afraid && gd < 9) return;
        int a = doorsOf[block[i]], b = doorsOf[block[i] + 1], at = -1; float best = afraid || hears ? 10 : 5; for (int k = a; k < b; k++) { var d = Doors[k]; float x = d.X - X[i], z = d.Z - Z[i], q = MathF.Sqrt(x * x + z * z); if (q < best && Usable(d)) { best = q; at = k; } } if (at >= 0) { GoesTo[i] = (short)at; Inside[i] = 1; }
    }
    /// <summary>True: it is on its way through a door, dx and dz tell where to.</summary>
    bool Through(int i, float dt, float gd, ref float v)
    {
        if (Inside[i] is not (1 or 3)) return false; var d = Doors[GoesTo[i]]; float s = MathF.Sin(d.Yaw), c = MathF.Cos(d.Yaw), x = X[i] - d.X, z = Z[i] - d.Z, outward = x * s + z * c, side = MathF.Abs(x * c - z * s); bool leaves = Inside[i] == 3;
        if (down[i] > 0 || !leaves && (!Quiet(d) || outward > 12 || gd < 5)) { Inside[i] = 0; return false; }
        if (leaves ? outward > Out : outward < 0.15f - In && side < 0.4f) { if (leaves) { Inside[i] = 0; return false; } Enter(i, GoesTo[i]); return true; }
        float to = leaves ? Out + 0.5f : side > 0.25f ? 0.8f : -In - 0.4f, tx = d.X + s * to - X[i], tz = d.Z + c * to - Z[i]; if (Fear[i] > 0.3f) v += Fear[i] * 3; else if (outward < 1) v = MathF.Min(v, 1.1f);
        Yaw[i] += Num.AngDiff(Yaw[i], MathF.Atan2(tx, tz)) * MathF.Min(1, dt * 9); Vx[i] = MathF.Sin(Yaw[i]) * v; Vz[i] = MathF.Cos(Yaw[i]) * v; if (side > 0.35f && outward < 0.35f) { Vx[i] = s * v; Vz[i] = c * v; } Do(i, Fear[i] > 0.3f ? Deed.Run : Deed.Walk, dt); return true;
    }
    /// <summary>Inside: comes out after a while, not while something large is near; at once and in panic when its house is torn open or falls.</summary>
    void Indoors(World w, int i)
    {
        var d = Doors[GoesTo[i]]; bool hit = !Quiet(d); if (!hit) { int beat = (int)(w.Tick / 60) + i; if (w.Tick / Think % 20 != i % 20 || Dice(i, beat * 5 + 84) > (night ? 0.0035f : 0.03f)) return; foreach (var m in w.Monsters) if (m.Alive && m.R > 0.55f) { float x = m.X - d.X, z = m.Z - d.Z, q = 14 * m.R + 10; if (x * x + z * z < q * q) return; } }
        float s = MathF.Sin(d.Yaw), c = MathF.Cos(d.Yaw); if (hit) { X[i] = d.X + s * 0.5f; Z[i] = d.Z + c * 0.5f; Fear[i] = 1; } else Fear[i] = 0; Inside[i] = (byte)(hit ? 0 : 3); Yaw[i] = d.Yaw; Y[i] = Ground(X[i], Z[i]); dir[i] = (sbyte)(Dice(i, (int)(w.Tick / 60) + 85) < 0.5f ? 1 : -1); int e = PersonFood[i]; food.Move(e, X[i], Y[i], Z[i], Yaw[i]); food.Show(e); Do(i, hit ? Deed.Panic : Deed.Walk, 0);
    }
    /// <summary>Online guest: the host says where this one is on its way through a door.</summary>
    internal void Told(int i, int inside, int door) { if (inside != 0 && door >= Doors.Count) return; int e = PersonFood[i]; if (inside == 2) { if (Inside[i] != 2) Enter(i, door); return; } if (Inside[i] == 2) food.Show(e); Inside[i] = (byte)inside; GoesTo[i] = (short)door; }
}
