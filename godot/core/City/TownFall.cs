using System;

namespace Deepmaw.Core;

/// <summary>Stop-gap until the city lane breaks houses floor by floor: a house that is small enough for the monster (Building.Size up to 1.25 R, as with everything it eats) comes down whole when the body leans on it.</summary>
public sealed class TownFall : ISystem
{
    /// <summary>How much of a house's bulk is worth eating: most of it is air.</summary>
    public const float Meal = 0.22f; readonly Town town; readonly int[] near = new int[64];
    public TownFall(Town t) { town = t; }
    public void Step(World w, float dt)
    {
        foreach (var m in w.Monsters)
        {
            if (!m.Alive || m.Air || m.MaxFood < 2.5f) continue; int n = town.Near(m.X, m.Z, 0.72f * m.R, near);
            for (int k = 0; k < n; k++)
            {
                var b = town.Buildings[near[k]]; if (b.Size > m.MaxFood || m.Y > b.Y + b.H - 0.5f) continue;
                b.Down = w.Time; town.Buildings[near[k]] = b; m.Gain(Growth.MassOf(b.Size) * Meal); w.Emit(EventKind.Break, b.X, b.Y, b.Z, b.Size, m.Id, near[k]);
            }
        }
    }
}
