using System;

namespace Deepmaw.Core.Modes;

/// <summary>Finds the next meal: what is worth most for the way there (web: Brain.pickForage). One per eater; makes no garbage.</summary>
public sealed class Forage
{
    readonly int[] near = new int[512]; int target = -1; float until, slow;
    readonly int[] skip = new int[8]; int skipN;
    public int Target => target;
    /// <summary>Points the monster at food. False: nothing in reach of the senses (it walks inland instead).</summary>
    public bool Go(World w, Monster m)
    {
        var f = w.Food; if (target >= 0 && (!f.Alive[target] || f.Size[target] > m.MaxFood)) target = -1;
        if (target < 0 || w.Time > until) { target = Pick(w, m); until = w.Time + 6; slow = 0; }
        if (target < 0) { Head(m, 0, 0); return false; }
        float dx = f.X[target] - m.X, dz = f.Z[target] - m.Z, d = MathF.Sqrt(dx * dx + dz * dz);
        /* standing beside it for a second and it is still there: something else */
        if (d < 1.5f * m.R + 1) { slow += World.Dt; if (slow > 1.2f) { skip[skipN++ & 7] = target; target = -1; slow = 0; return true; } }
        Head(m, f.X[target], f.Z[target]); return true;
    }
    public static void Head(Monster m, float x, float z) { float dx = x - m.X, dz = z - m.Z, d = MathF.Sqrt(dx * dx + dz * dz); if (d < 0.05f * m.R) { m.In.MoveX = m.In.MoveZ = 0; return; } m.In.MoveX = dx / d; m.In.MoveZ = dz / d; }
    /// <summary>Worth more: what still lacks for the next level of a power that the body is big enough for, or nearly. A power it does not have at all counts most.</summary>
    static float Craving(Monster m, FoodKind k)
    {
        Power p; switch (k) { case FoodKind.Car: case FoodKind.Truck: case FoodKind.Boat: p = Power.Dash; break; case FoodKind.Lamp: p = Power.Ray; break; case FoodKind.Police: case FoodKind.Tank: p = Power.Sweep; break; case FoodKind.Bench: case FoodKind.Debris: p = Power.Stomp; break; default: return 1; }   // people and animals (Atomic) are eaten anyway
        var q = m.Powers; int l = q.Level(p); return l >= 3 || q.Have(p) >= q.Need(p) || m.R < 0.7f * q.SizeFor(p) ? 1 : l == 0 ? 5 : 2;
    }
    int Pick(World w, Monster m)
    {
        var f = w.Food; float lo = 0.1f * m.R, best = 0; int b = -1; bool sea = false;   // reef and fish feed badly and lie in a ring: who goes for them grazes there for ever, so only when there is nothing else
        for (float r = 12 * m.R + 15; r < 700; r *= 2.6f)
        {
            int n = f.Near(m.X, m.Z, r, near); for (int k = 0; k < n; k++) Judge(near[k]);
            if (b >= 0) return b; if (n == near.Length) break;
        }
        /* nothing close, or too many crumbs: look at a sample of everything */
        if (f.Count > 0) for (int k = 0; k < 400; k++) Judge(w.Rng.Int(f.Count));
        if (b < 0) { sea = true; int n = f.Near(m.X, m.Z, 12 * m.R + 60, near); for (int k = 0; k < n; k++) Judge(near[k]); }
        return b;
        void Judge(int e)
        {
            float s = f.Size[e]; if (!f.Alive[e] || Waters.Holds(f.Kind[e]) && !sea || s > 0.98f * m.MaxFood || s < lo || Array.IndexOf(skip, e) >= 0) return;
            float dx = f.X[e] - m.X, dz = f.Z[e] - m.Z, v = Craving(m, (FoodKind)f.Kind[e]) * MathF.Pow(f.Mass[e], 0.6f) / (MathF.Sqrt(dx * dx + dz * dz) + 4 * m.R); if (v > best) { best = v; b = e; }
        }
    }
}
