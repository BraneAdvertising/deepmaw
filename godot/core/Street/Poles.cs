using System;
using System.Collections.Generic;

namespace Deepmaw.Core;

/// <summary>The street lamps of the town: food of the kind Lamp (the Heat Ray grows on them), drawn by game/Look/Lamps.cs from this list. Places follow from the town alone, no dice: online every PC has the same.</summary>
public sealed class Poles
{
    public readonly record struct Pole(float X, float Y, float Z, float Yaw, int Food);
    public readonly List<Pole> All = new();
    /// <summary>As big a bite as a monster of R 2.8 can take (the first level of the ray waits for that size), and light.</summary>
    public const float Size = 3.4f; /* the web's weight, 0.8, ended every Feast at R 70 to 76: there are over a thousand of them. Like this they earn the ray, and the body grows on the rest */ public static float Heavy = 0.05f;

    public Poles(World w, Town t)
    {
        void Put(float x, float z, float yaw) { float y = t.Island.HeightAt(x, z); All.Add(new(x, y, z, yaw, w.Food.Add(FoodKind.Lamp, x, y, z, yaw, Size, Heavy))); }
        const float W = Town.BlockW, D = Town.BlockD, In = 0.6f; for (int r = 0; r < Town.Rows; r++) for (int c = 0; c < Town.Cols; c++)
            {
                if (t.At(c, r) == 0) continue; float x = Town.ColX(c), z = Town.RowZ(r); bool first = c == Town.HalfCols, last = c == Town.HalfCols - 1;
                for (int k = 0; k < 2; k++) { float f = k == 0 ? 0.2f : 0.72f; Put(x + f * W, z + In, MathF.PI); Put(x + (1 - f) * W, z + D - In, 0); }
                for (int k = 0; k < 2; k++) { float f = k == 0 ? 0.22f : 0.78f; Put(first ? 14.6f : x + In, z + f * D, -MathF.PI / 2); Put(last ? -14.6f : x + W - In, z + f * D, MathF.PI / 2); }
            }
    }
}
