using System;
using Deepmaw.Core.Combat;

namespace Deepmaw.Core.Modes;

/// <summary>Does a monster see a person on foot? One rule for the monster a player is, for the computer's monsters and for the light at the foot of what hides (Shelter). What really stands between its eye and the body counts: houses and made things (ICover), cars, buses and lorries wherever they are now,
/// closed fences, hedges, kiosks, skips, big trunks, other monsters. Three points of the body are tried, head, chest and hips: from two on it is seen, so that a foot behind a wheel decides nothing. From high up a car hardly hides; that comes out by itself. What is eaten, trodden flat or driven off hides no more.</summary>
public sealed class Sight
{
    /// <summary>What a crouching body needs to hide behind: less than this is not looked at.</summary>
    public const float Least = 0.6f; const float Highest = 3.2f, Step = 12;
    readonly Survival game; struct Box { public float X, Z, Sin, Cos, Wide, Long, Low, High; } Box[] box = new Box[64]; int n; readonly int[] near = new int[256];
    public Sight(Survival g) => game = g;
    /// <summary>The heights of head, chest and hips over the ground.</summary>
    public static float At(int k, float crouch) => k switch { 0 => 1.6f - 0.65f * crouch, 1 => 1.2f - 0.55f * crouch, _ => 0.85f - 0.45f * crouch };
    /// <summary>Is the line free from the eye of m to this person? It asks neither where the monster looks nor how far it sees.</summary>
    public bool Open(Monster m, Person p)
    {
        float ey = m.Y + 1.9f * m.R; int free = 0; Span<bool> open = stackalloc bool[3]; for (int k = 0; k < 3; k++) if (open[k] = !game.Cover.Blocks(m.X, ey, m.Z, p.X, p.Y + At(k, p.Crouch), p.Z)) free++; else if (k - free > 0) return false; /* two of them are hidden */
        n = 0; float dx = m.X - p.X, dz = m.Z - p.Z, d = MathF.Sqrt(dx * dx + dz * dz), rise = ey - p.Y, part = rise > Highest + 1.5f ? MathF.Min(1, (Highest + 1.5f) / rise) : 1; /* farther on the line is above everything that stands in a street */ Between(p.X, p.Z, p.X + dx * part, p.Z + dz * part, d * part);
        foreach (var o in game.World.Monsters) if (o != m && o.Alive && !o.Hidden) Put(o.X, o.Z, 0, 0.55f * o.R, 0.55f * o.R, o.Y + 0.15f * o.R, o.Y + 2.1f * o.R);
        for (int i = 0; i < n; i++) { ref var b = ref box[i]; if (Over(b, p.X, p.Z) || Over(b, m.X, m.Z)) b.High = -1e9f; } /* one stands in it: there is nothing between */
        for (int k = 0; k < 3; k++) if (open[k]) for (int i = 0; i < n; i++) if (Cuts(box[i], p.X, p.Y + At(k, p.Crouch), p.Z, m.X, ey, m.Z)) { if (--free < 2) return false; break; }
        return true;
    }
    /// <summary>Gathers what can hide in the street round a place; then Inside tells of a point whether it lies in one of these things. Houses, made things and monsters are not among them.</summary>
    public void Round(float x, float z, float r) { n = 0; Gather(x - r, z - r, x + r, z + r); }
    public bool Inside(float x, float y, float z) { for (int i = 0; i < n; i++) if (y >= box[i].Low && y <= box[i].High && Over(box[i], x, z)) return true; return false; }

    void Between(float ax, float az, float bx, float bz, float l) { int parts = Math.Max(1, (int)MathF.Ceiling(l / Step)); for (int i = 0; i < parts; i++) { float u = i / (float)parts, v = (i + 1) / (float)parts, x0 = ax + (bx - ax) * u, x1 = ax + (bx - ax) * v, z0 = az + (bz - az) * u, z1 = az + (bz - az) * v; Still(MathF.Min(x0, x1), MathF.Min(z0, z1), MathF.Max(x0, x1), MathF.Max(z0, z1)); } Moves(MathF.Min(ax, bx), MathF.Min(az, bz), MathF.Max(ax, bx), MathF.Max(az, bz)); }
    void Gather(float x0, float z0, float x1, float z1) { Still(x0, z0, x1, z1); Moves(x0, z0, x1, z1); }
    void Moves(float x0, float z0, float x1, float z1)
    {
        var w = game.World; var f = w.Food; if (w.Crowd is { } c)
        {
            const float r = 6.4f; for (int i = 0; i < c.Cars; i++) if (c.Cx[i] > x0 - r && c.Cx[i] < x1 + r && c.Cz[i] > z0 - r && c.Cz[i] < z1 + r && f.Alive[c.CarFood[i]] && c.Wreck[i] != 3 && c.Lift[i] < 0.8f) Car(c.Cx[i], c.Cy[i], c.Cz[i], c.Cyaw[i], Crowd.Wide(c.CarKind[i]), Crowd.Half(c.CarKind[i]), Crowd.Tall(c.CarKind[i]) * (1 - 0.6f * c.Press[i]), c.CarKind[i] is 1 or 2 or 8 or 9);
            for (int i = 0; i < c.Lx.Length; i++) if (c.Lx[i] > x0 - r && c.Lx[i] < x1 + r && c.Lz[i] > z0 - r && c.Lz[i] < z1 + r && f.Alive[c.LorryFood[i]]) Car(c.Lx[i], f.Y[c.LorryFood[i]], c.Lz[i], c.Lyaw[i], 1.25f, 4.3f, 2.95f, true);
        }
        if (w.Troops is { } army) foreach (var v in army.Units) if (v.Live && v.Falling < 0 && v.Kind is Unit.Patrol or Unit.Tank or Unit.Launcher && v.Food >= 0 && v.X > x0 - 5 && v.X < x1 + 5 && v.Z > z0 - 5 && v.Z < z1 + 5) Car(v.X, v.Y, v.Z, v.Yaw, v.Kind == Unit.Patrol ? 1 : 1.7f, v.Kind == Unit.Patrol ? 2.45f : 3.4f, v.Kind == Unit.Patrol ? 1.5f : 2.3f, v.Kind != Unit.Patrol);
    }
    /// <summary>Through the windows of a car one sees: it hides up to their lower edge.</summary>
    void Car(float x, float y, float z, float yaw, float wide, float half, float tall, bool shut) => Put(x, z, yaw, wide, half, y, y + (shut ? tall : 0.64f * tall));
    void Still(float x0, float z0, float x1, float z1)
    {
        var w = game.World; if (w.Furniture is { } s) foreach (int i in s.Within(x0 - 2, z0 - 2, x1 + 2, z1 + 2))
        {
            var q = s.All[i]; float tall = Furniture.Tall(q.What), wide = Furniture.Wide(q.What); switch (q.What)
            {
                case Thing.Boards: var run = s.Runs[s.RunOf[i - s.Panels]]; float half = 0.5f * run.Len / run.Count; Put(q.X, q.Z, 0, q.AlongX ? half : 0.1f, q.AlongX ? 0.1f : half, q.Y, q.Y + tall); break;
                case Thing.Covered: Put(q.X, q.Z, q.Yaw, wide, 2.2f, q.Y, q.Y + tall); break;
                case Thing.Kiosk or Thing.Dumpster or Thing.Vending or Thing.Column or Thing.PowerBox or Thing.Cart or Thing.Planter: if (tall >= Least && wide >= 0.35f) Put(q.X, q.Z, q.Yaw, wide, wide, q.Y, q.Y + tall); break;
            }
        }
        var f = w.Food; float mx = (x0 + x1) / 2, mz = (z0 + z1) / 2, r = 0.5f * MathF.Sqrt((x1 - x0) * (x1 - x0) + (z1 - z0) * (z1 - z0)) + 1; for (int j = 0, m = f.Near(mx, mz, r, near, 0.5f); j < m; j++)
        {
            int i = near[j]; float size = f.Size[i]; if ((FoodKind)f.Kind[i] == FoodKind.Tree && f.Alive[i] && !f.Felled[i]) { if (size < 1 || f.Form[i] == 4) Put(f.X[i], f.Z[i], 0, 0.85f * size, 0.85f * size, f.Y[i], f.Y[i] + 1.4f * size); else if (f.Solid(i) >= 0.28f) Put(f.X[i], f.Z[i], 0, f.Solid(i), f.Solid(i), f.Y[i], f.Top(i)); } else if ((FoodKind)f.Kind[i] == FoodKind.Rock && size > Least) Put(f.X[i], f.Z[i], 0, 0.8f * size, 0.8f * size, f.Y[i], f.Y[i] + 0.9f * size);
        }
    }
    void Put(float x, float z, float yaw, float wide, float half, float low, float high) { if (n == box.Length) Array.Resize(ref box, 2 * n); box[n++] = new Box { X = x, Z = z, Sin = MathF.Sin(yaw), Cos = MathF.Cos(yaw), Wide = wide, Long = half, Low = low, High = high }; }
    static bool Over(in Box b, float x, float z) { float dx = x - b.X, dz = z - b.Z; return MathF.Abs(dx * b.Cos - dz * b.Sin) <= b.Wide && MathF.Abs(dx * b.Sin + dz * b.Cos) <= b.Long; }
    static bool Cuts(in Box b, float ax, float ay, float az, float bx, float by, float bz)
    {
        float lo = 0, hi = 1, x = ax - b.X, z = az - b.Z, dx = bx - ax, dz = bz - az; return Slab(x * b.Cos - z * b.Sin, dx * b.Cos - dz * b.Sin, -b.Wide, b.Wide) && Slab(x * b.Sin + z * b.Cos, dx * b.Sin + dz * b.Cos, -b.Long, b.Long) && Slab(ay, by - ay, b.Low, b.High);
        bool Slab(float from, float go, float least, float most) { if (MathF.Abs(go) < 1e-6f) return from >= least && from <= most; float u = (least - from) / go, v = (most - from) / go; if (u > v) (u, v) = (v, u); lo = MathF.Max(lo, u); hi = MathF.Min(hi, v); return lo <= hi; }
    }
}
