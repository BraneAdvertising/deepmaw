using System;
using System.Collections.Generic;

namespace Deepmaw.Core;

/// <summary>A house door people can use. X, Y, Z: the pavement right before it; Yaw: the way out of the house (0 looks to +z, a quarter to +x), as a person who steps out looks.</summary>
public readonly record struct Door(float X, float Y, float Z, float Yaw, int House);

/// <summary>The doors of the town: one or two in every shop front that looks to a street, and the front doors of homes and landmarks. Nothing here is random: the list follows from the houses alone, so it is the same on every computer.
/// In a shop front the door is the middle of a bay; how the bays lie is written a second time in shaders/city/front.gdshaderinc (Bay).</summary>
static class Doors
{
    const float Bay = 4.6f, Sunk = 0.6f, Before = 0.35f;

    public static List<Door> Make(Town t)
    {
        var l = new List<Door>(); int inner = t.InBlocks; for (int i = 0; i < t.Buildings.Count; i++)
        {
            var b = t.Buildings[i]; var k = Kind.Of(b.Shape);
            if (k is { Alone: true }) { foreach (var s in k.Stands) if (s.Part == Part) Add(b.X + s.X, b.Z + s.Z, s.Turn, i); }
            else if (i < inner && (k == null || k.Shops && !k.Blank)) Front(b, k, i);
        }
        return l;

        void Front(in Building b, Kind k, int i)
        {
            float mid = Town.RowZ(Town.RowAt(b.Z)) + Town.BlockD / 2, s = b.Z < mid ? -1 : 1, z = b.Z + s * b.D / 2, w = b.W; int n = Math.Max(1, (int)MathF.Floor(w / Bay)), want = w < 18 ? 1 : 2;
            for (int half = 0; half < want; half++)   // one door in each half of a wide front: the one that stands least deep in a sloping pavement
            {
                int from = half * n / want, to = (half + 1) * n / want, best = -1; float least = Sunk; for (int q = from; q < to; q++)
                {
                    float x = b.X + ((q + 0.5f) / n - 0.5f) * w; if (!Wall(b, k, x - b.X, s * (b.D / 2 - 0.5f))) continue; float d = MathF.Abs(t.Island.HeightAt(x, z + s * Before) - b.Y) + 0.05f * MathF.Abs(q - (from + to - 1) / 2f); if (d < least) { least = d; best = q; }
                }
                if (best >= 0) Add(b.X + ((best + 0.5f) / n - 0.5f) * w, z, s > 0 ? 0 : 2, i);
            }
        }
        void Add(float x, float z, int turn, int house) { float dx = turn == 1 ? 1 : turn == 3 ? -1 : 0, dz = turn == 0 ? 1 : turn == 2 ? -1 : 0; x += dx * Before; z += dz * Before; float y = t.Island.HeightAt(x, z); if (!t.Solid(x, y + 1, z)) l.Add(new(x, y, z, turn == 3 ? -MathF.PI / 2 : turn * MathF.PI / 2, house)); }
    }
    static readonly int Part = Kit.Find("door");
    /// <summary>Is there a room behind this place of the wall, at the height of a person?</summary>
    static bool Wall(in Building b, Kind k, float x, float z) => k != null ? k.Inside(x / b.W * k.W, 1, z / b.D * k.D) : House.Inside(b.Shape, x / b.W, 1, z / b.D, b.H);
}

public sealed partial class Town
{
    /// <summary>Where people go in and out (Doors.cs).</summary>
    public readonly List<Door> Doors;
    /// <summary>Can this door be used now? Not when its house is gone, when the room behind it is, or when rubble lies before it.</summary>
    public bool Open(int door)
    {
        var d = Doors[door]; if (Buildings[d.House].Down > 0) return false;
        if (Opened.TryGetValue(d.House, out var h)) { float x = d.X - 1.2f * MathF.Sin(d.Yaw), z = d.Z - 1.2f * MathF.Cos(d.Yaw); if (!h.Solid(x, h.Y0 + 1, z)) return false; }
        return World?.Breaking is not { } b || b.Mounds.HeightAt(d.X, d.Z) < 0.6f;
    }
    /// <summary>Houses with a smaller number stand in the blocks of the town, the others at its edge.</summary>
    public int InBlocks => first[Block.Length];
}
