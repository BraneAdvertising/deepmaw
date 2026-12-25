using System;

namespace Deepmaw.Core.Modes;

/// <summary>Finds the next meal: what is worth most for the way there (web: Brain.pickForage). One per eater; makes no garbage.</summary>
public sealed class Forage
{
    readonly int[] near = new int[512]; int target = -1; float until, slow, fromX = 1e9f, fromZ;
    readonly int[] skip = new int[8]; int skipN;
    public int Target => target; /// <summary>Where it goes when it knows nothing to eat.</summary>
    public float HomeX, HomeZ;
    /// <summary>From this size on houses are its food: it goes for them and through them (a smaller one takes minutes for one).</summary>
    public const float Houses = 7; /* only who fights in a match: the story's test player has to stay where its chapter plays */ public bool Eats; int house = -1; float gnaw; readonly int[] doors = new int[96];
    /// <summary>It heads for a house to eat it: nobody should lead it round that.</summary>
    public bool AtHouse => house >= 0;
    /// <summary>The house that is worth most for the way there, better than the thing in sight (worth: that one's).</summary>
    int Door(World w, Monster m, float worth)
    {
        if (!Eats || m.R < Houses || w.Obstacles is not Town t) return -1; int n = t.Near(m.X, m.Z, 14 * m.R + 60, doors), b = -1; for (int k = 0; k < n; k++) { var q = t.Buildings[doors[k]]; float rooms = t.Opened.TryGetValue(doors[k], out var h) ? h.Count : q.W * q.D * q.H / (House.Room * House.Room * House.Room); if (rooms < 8) continue; float dx = q.X - m.X, dz = q.Z - m.Z, v = MathF.Pow(rooms * Breaking.RoomMass * Breaking.Feeds, 0.6f) / (MathF.Sqrt(dx * dx + dz * dz) + 4 * m.R); if (v > worth && Array.IndexOf(tired, doors[k]) < 0) { worth = v; b = doors[k]; } }
        return b;
    } readonly int[] tired = { -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1 }; int tiredN;   // it has been there: what still stands of these is out of its reach
    /// <summary>Points the monster at food. False: nothing in reach of the senses (it walks inland instead).</summary>
    public bool Go(World w, Monster m)
    {
        var f = w.Food; if (house >= 0)
        {
            if (w.Obstacles is not Town t) { house = -1; return true; } var q = t.Buildings[house]; float hx = q.X - m.X, hz = q.Z - m.Z, hd = MathF.Sqrt(hx * hx + hz * hz); if (q.Down > 0 || (gnaw -= World.Dt) <= 0) { if (gnaw <= 0) tired[tiredN++ % tired.Length] = house; house = -1; until = 0; }
            else { Head(m, q.X, q.Z); if (hd < 0.4f * m.R) { tired[tiredN++ % tired.Length] = house; house = -1; } return true; }
        }
        if (target >= 0 && (!f.Alive[target] || f.Snatch(target, m.Gnaws) > m.MaxFood)) target = -1;
        if (target >= 0 && w.Time > until && (m.X - fromX) * (m.X - fromX) + (m.Z - fromZ) * (m.Z - fromZ) < (m.R + 0.5f) * (m.R + 0.5f)) { skip[skipN++ & 7] = target; target = -1; } /* six seconds on one spot: something stands before it */ if (target < 0 || w.Time > until) { fromX = m.X; fromZ = m.Z; int was = target, now = Pick(w, m); target = was >= 0 && now >= 0 && Worth(f, m, now) < 1.3f * Worth(f, m, was) ? was : now; /* on its way it is not turned round by something hardly better */ until = w.Time + 6; slow = 0; house = Door(w, m, target >= 0 ? Worth(f, m, target) : 0); if (house >= 0) { gnaw = 9; target = -1; return true; } }
        if (target < 0) { Head(m, HomeX, HomeZ); return false; }
        float dx = f.X[target] - m.X, dz = f.Z[target] - m.Z, d = MathF.Sqrt(dx * dx + dz * dz);
        /* standing beside it for a second and it is still there: something else */
        if (d < 1.5f * m.R + 1) { slow += World.Dt; if (slow > 1.2f) { skip[skipN++ & 7] = target; target = -1; slow = 0; return true; } }
        Head(m, f.X[target], f.Z[target]); return true;
    }
    float look; int bite = -1;
    /// <summary>Going somewhere, but not past a mouthful: heads for food that lies within a few steps of the way there. False: nothing there, go on.</summary>
    public bool OnTheWay(World w, Monster m, float x, float z)
    {
        var f = w.Food; float dx = x - m.X, dz = z - m.Z, d = MathF.Sqrt(dx * dx + dz * dz) + 1e-3f; dx /= d; dz /= d; if (d < 6 * m.R) { bite = -1; return false; }
        if (bite >= 0 && (!f.Alive[bite] || f.Hidden[bite] || (f.X[bite] - m.X) * dx + (f.Z[bite] - m.Z) * dz < 0)) bite = -1;
        if (bite < 0 && w.Time > look)
        {
            look = w.Time + 0.3f; float r = 3.5f * m.R + 2, best = 0; int n = f.Near(m.X + dx * r, m.Z + dz * r, r, near); for (int k = 0; k < n; k++) { int e = near[k]; float s = f.Size[e]; if (f.Snatch(e, m.Gnaws) > 0.98f * m.MaxFood || s < 0.1f * m.R) continue; float ex = f.X[e] - m.X, ez = f.Z[e] - m.Z, on = ex * dx + ez * dz, off = MathF.Abs(ex * dz - ez * dx); if (on < 0.8f * m.R || off > 0.8f * on) continue; float v = MathF.Pow(f.Mass[e], 0.6f) / (on + 2 * off + m.R); if (v > best) { best = v; bite = e; } }
        }
        if (bite < 0) return false; Head(m, f.X[bite], f.Z[bite]); return true;
    }
    public static void Head(Monster m, float x, float z) { float dx = x - m.X, dz = z - m.Z, d = MathF.Sqrt(dx * dx + dz * dz); if (d < 0.05f * m.R) { m.In.MoveX = m.In.MoveZ = 0; return; } m.In.MoveX = dx / d; m.In.MoveZ = dz / d; }
    /// <summary>Worth more: what still lacks for the next level of a power that the body is big enough for, or nearly. A power it does not have at all counts most.</summary>
    static float Craving(Monster m, FoodKind k)
    {
        Power p; switch (k) { case FoodKind.Car: case FoodKind.Truck: case FoodKind.Boat: p = Power.Dash; break; case FoodKind.Lamp: p = Power.Ray; break; case FoodKind.Police: case FoodKind.Tank: p = Power.Sweep; break; case FoodKind.Bench: case FoodKind.Debris: p = Power.Stomp; break; default: return 1; }   // people and animals (Atomic) are eaten anyway
        var q = m.Powers; int l = q.Level(p); return l >= 3 || q.Have(p) >= q.Need(p) || m.R < 0.7f * q.SizeFor(p) ? 1 : l == 0 ? 5 : 2;
    }
    static float Worth(Food f, Monster m, int e) { float dx = f.X[e] - m.X, dz = f.Z[e] - m.Z; return Craving(m, (FoodKind)f.Kind[e]) * MathF.Pow(f.Mass[e], 0.6f) / (MathF.Sqrt(dx * dx + dz * dz) + 4 * m.R); }
    int Pick(World w, Monster m)
    {
        bool lands = m.R > 3e5f && w.Isles?.Skies is { Out: false }; /* a continent comes in mouthfuls of many pieces (Scale/Bites.cs), each small for a giant */ var f = w.Food; float lo = (lands ? 0.05f : 0.1f) * m.R, best = 0; int b = -1; bool sea = false;   // reef and fish feed badly and lie in a ring: who goes for them grazes there for ever, so only when there is nothing else
        for (float r = 12 * m.R + 15, most = MathF.Max(700, m.R > 100 ? 400 * m.R : 60 * m.R); r < most; r *= 2.6f)   /* a big one looks as far as the next islands */
        {
            int n = f.Near(m.X, m.Z, r, near, lo); /* lo: the crumbs of the lawn filled the list before it came to the islets */ for (int k = 0; k < n; k++) Judge(near[k]);
            if (b >= 0) return b; if (n == near.Length) break;
        }
        /* nothing close, or too many crumbs: look at a sample of everything */
        if (f.Count > 0) for (int k = 0; k < 700; k++) Judge(w.Rng.Int(f.Count));
        if (b < 0) { sea = true; int n = f.Near(m.X, m.Z, 12 * m.R + 60, near); for (int k = 0; k < n; k++) Judge(near[k]); }
        return b;
        void Judge(int e)
        {
            float s = f.Size[e]; if (!f.Alive[e] || f.Hidden[e] || f.Sunken(e, m.R) || Waters.Holds(f.Kind[e]) && !sea || f.Snatch(e, m.Gnaws) > 0.98f * m.MaxFood || s < lo || Array.IndexOf(skip, e) >= 0) return;
            if (lands && s < 0.1f * m.R && !Bites.Is(f.Kind[e])) return; float v = Worth(f, m, e); if (lands && Bites.Is(f.Kind[e])) v *= MathF.Max(1, 0.32f * m.R * m.R / (s * s)); if (v > best) { best = v; b = e; }
        }
    }
}
