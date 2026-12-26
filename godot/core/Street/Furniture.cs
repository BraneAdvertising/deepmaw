using System;
using System.Collections.Generic;

namespace Deepmaw.Core;

/// <summary>What stands on a pavement, in the order of game/Street/FurnitureView.cs.</summary>
public enum Thing : byte { Signal, Sign, Bin, Bench, Hydrant, Letterbox, Planter, Rack, Shelter, Table, Kiosk, Towel, Parasol, Net, Covered, /* from recipes only (Made.cs) */ PowerBox, NewsBox, Meter, Bollard, Cone, Barrier, Dumpster, Bag, Boxes, Scooter, Stall, Cart, Vending, Phone, Column, StreetName, BusStop, Board, HandCart, Trolley, /* two metres of a garden fence, low and white or as high as a man */ Fence, Boards }

/// <summary>The things on the pavements. What a body touches falls, flies or is trodden flat, and stays to be seen. A player eats what fits into the mouth, standing or lying, as in the web version (Meal); a computer player only when there is nothing else, so that nobody hunts bins. What topples hurts who stands under it (Lands).</summary>
public sealed partial class Furniture : ISystem
{
    public readonly record struct Item(Thing What, float X, float Y, float Z, float Yaw, float Size, float CrossX, float CrossZ, bool AlongX);
    public readonly List<Item> All = new();
    /// <summary>Still stands.</summary>
    public bool[] Alive = Array.Empty<bool>();
    /// <summary>What became of a thing: when it was hit (seconds of match time), which way it went, how fast (m/s), whether it lies flat under a foot, and how far it can go before a wall. All its movement follows from these numbers (Lie), so an online guest needs one word for each.</summary>
    public struct Fate { public float At, Yaw, Speed, Room; public bool Flat; /* who ate it: its number + 1, 0 = it is still there */ public byte By; }
    public Fate[] Fates = Array.Empty<Fate>(); readonly Town town; readonly Crowd crowd;
    /// <summary>Online: the host tells what broke; a guest breaks nothing by itself.</summary>
    public Action<int> Told; public bool Follows; public int Broken { get; private set; }

    /// <summary>Twenty times a second: what a limb of a body touches in the pose one sees (Body/Outline.cs) falls over, flies or is trodden flat; and what a blow, a sweep, a landing or a blast near it does.</summary>
    public void Step(World w, float dt)
    {
        Lands(w); if (Follows) return; for (int k = w.Fresh; k < w.Events.Count; k++)
        {
            var e = w.Events[k]; var (reach, power) = e.Kind switch { EventKind.Sweep => (2.3f, 9f), EventKind.Land => (1.7f, 5), EventKind.Quake => (1, 9), EventKind.Boom or EventKind.Impact or EventKind.Blast => (1.6f, 12), EventKind.Blow => (1.1f, 4), _ => (0f, 0f) }; if (reach == 0 || e.Size < 0.4f) continue; float r = reach * e.Size;
            for (int u = 0, n = Find(e.X - r, e.Z - r, e.X + r, e.Z + r); u < n; u++) { int i = near[u]; var q = All[i]; float dx = q.X - e.X, dz = q.Z - e.Z, d2 = dx * dx + dz * dz; if (d2 > r * r || q.Size > 1.6f * e.Size || MathF.Abs(e.Y - q.Y) > r + 2) continue; Break(w, i, MathF.Atan2(dx, dz), power * (1.2f - 0.7f * MathF.Sqrt(d2) / r) * MathF.Pow(MathF.Min(e.Size, 20), 0.3f), false, e.Actor); }
        }
        foreach (var m in w.Monsters)
        {
            if (!m.Alive || m.R < 0.4f || (w.Tick + m.Id) % (m.R < 12 ? 3 : 6) != 0) continue; Feeds(w, m); float far = Body.Bodies.Reach * m.R + 2; if (m.Y > w.Island.HeightAt(m.X, m.Z) + 7 * m.R + 8 || Find(m.X - far, m.Z - far, m.X + far, m.Z + far, true) == 0) continue;
            var limbs = w.Bodies.Of(m, w.Fights?[m.Id]); float ground = w.Island.HeightAt(m.X, m.Z); var lo = new System.Numerics.Vector3(1e9f); var hi = -lo; foreach (ref readonly var l in limbs) { if (MathF.Min(l.A.Y, l.B.Y) - l.R > ground + 9 + 0.3f * m.R) continue; /* far over everything that stands in a street */ var r = new System.Numerics.Vector3(l.R); lo = System.Numerics.Vector3.Min(lo, System.Numerics.Vector3.Min(l.A, l.B) - r); hi = System.Numerics.Vector3.Max(hi, System.Numerics.Vector3.Max(l.A, l.B) + r); }
            float v = MathF.Sqrt((m.Vx + m.KnockX) * (m.Vx + m.KnockX) + (m.Vz + m.KnockZ) * (m.Vz + m.KnockZ)); for (int u = 0, n = Find(lo.X - 1, lo.Z - 1, hi.X + 1, hi.Z + 1); u < n; u++)
            {
                int i = near[u]; var q = All[i]; float wide = Wide(q.What), tall = Tall(q.What); if (q.X < lo.X - wide || q.X > hi.X + wide || q.Z < lo.Z - wide || q.Z > hi.Z + wide || q.Y > hi.Y || q.Y + tall < lo.Y || q.Size > Most * m.R) continue;
                foreach (ref readonly var l in limbs)
                {
                    float more = l.R + wide + 1.1f; if (MathF.Min(l.A.Y, l.B.Y) - l.R > q.Y + tall || MathF.Min(l.A.X, l.B.X) - more > q.X || MathF.Max(l.A.X, l.B.X) + more < q.X || MathF.Min(l.A.Z, l.B.Z) - more > q.Z || MathF.Max(l.A.Z, l.B.Z) + more < q.Z) continue;
                    float px, py, pz; if (q.What >= Thing.Fence) { /* two metres long: three uprights */ float ax = q.AlongX ? 0.7f : 0, az = 0.7f - ax; if (!Near(l.A, l.B, q.X, q.Y, q.Z, tall, l.R + 0.36f, out px, out py, out pz) && !Near(l.A, l.B, q.X + ax, q.Y, q.Z + az, tall, l.R + 0.36f, out px, out py, out pz) && !Near(l.A, l.B, q.X - ax, q.Y, q.Z - az, tall, l.R + 0.36f, out px, out py, out pz)) continue; }
                    else if (!Near(l.A, l.B, q.X, q.Y + 0.05f, q.Z, tall, l.R + wide, out px, out py, out pz)) continue; float dx = q.X - px, dz = q.Z - pz, d = MathF.Sqrt(dx * dx + dz * dz) + 1e-3f;
                    if (d < 0.75f * l.R && py - l.R < q.Y + 0.5f * tall && l.R > 0.6f * q.Size) { Break(w, i, m.Yaw, 0, true, m.Id); break; }   // under the foot
                    float ux = dx / d, uz = dz / d; if (v > 0.3f) { ux += 1.6f * (m.Vx + m.KnockX) / v; uz += 1.6f * (m.Vz + m.KnockZ) / v; } Break(w, i, MathF.Atan2(ux, uz), 1.2f + MathF.Min(13, 0.75f * v) + 0.5f * MathF.Min(6, MathF.Sqrt(m.R)), false, m.Id); break;
                }
            }
        }
    }
    /// <summary>What a thing is as a meal, by the web's numbers (js/kinds.js, js/kindsStreet.js): how large it is for a mouth (1.25 R goes in whole), what it weighs against a full one of that size, and which power it feeds. Of the web's street half weighs next to nothing: it can be eaten, but nobody grows by it.
    /// Not in the web: fences (nobody's food), a towel and a net (as its litter and rubbish bags), a car under its cover (as its car).</summary>
    public static (float Size, float Weight, FoodKind Kind) Meal(Thing t) => t switch
    {
        Thing.Signal => (3, 0.5f, FoodKind.Lamp), Thing.Bin => (0.9f, 1, FoodKind.Bench), Thing.Bench => (1.7f, 1, FoodKind.Bench), Thing.Hydrant => (0.8f, 1, FoodKind.Bench), Thing.Letterbox => (1.2f, 1, FoodKind.Bench), Thing.Shelter => (3.4f, 0.5f, FoodKind.Bench), Thing.Kiosk => (3, 1, FoodKind.Bench), Thing.Parasol => (2.6f, 1, FoodKind.Bench), Thing.Covered => (3.5f, 1, FoodKind.Car),
        Thing.Sign => (1.9f, Light, FoodKind.Bench), Thing.Planter => (1.6f, Light, FoodKind.Bench), Thing.Rack => (2, Light, FoodKind.Bench), Thing.Table => (2.4f, Light, FoodKind.Bench), Thing.Towel => (0.45f, Light, FoodKind.Bench), Thing.Net => (1, Light, FoodKind.Bench), Thing.Fence or Thing.Boards => (0, 0, FoodKind.Bench), Thing.PowerBox or Thing.Vending => (Made.Mouth(t), 1, FoodKind.Lamp), Thing.Scooter => (Made.Mouth(t), 1, FoodKind.Car), _ => (Made.Mouth(t), 1, FoodKind.Bench)
    };
    const float Light = 1e-4f;
    /// <summary>What thing i adds to a body: the web's number for its kind, more or less as this one is heavier or lighter than others of its kind; for a kind the web does not know its real weight.</summary>
    public float Feed(int i) { var q = All[i]; var (size, weight, _) = Meal(q.What); return Made.Feed(q.What, Made.Of(q.X, q.Z, q.What), 0.5f * size * size * size * weight); }
    /// <summary>A thing of the street in an event or a meal, where others have their number in World.Food; and back (-1: it is none).</summary>
    public static int Number(int i) => -100000 - i; public int Of(int food) => food <= -100000 && -100000 - food < All.Count ? -100000 - food : -1;
    /// <summary>What it is made of, for the crumbs and the sound.</summary>
    public static FoodKind Stuff(Thing t) => t switch { Thing.Covered => FoodKind.Car, Thing.Signal or Thing.Sign or Thing.Bin or Thing.Hydrant or Thing.Letterbox or Thing.Rack or Thing.Shelter => FoodKind.Lamp, Thing.Scooter => FoodKind.Car, Thing.PowerBox or Thing.NewsBox or Thing.Meter or Thing.Bollard or Thing.Dumpster or Thing.Vending or Thing.Phone or Thing.StreetName or Thing.BusStop or Thing.Trolley => FoodKind.Lamp, _ => FoodKind.Bench };
    /// <summary>How many lie about that nobody has eaten: then it is worth looking for them as well.</summary>
    int Lying; public bool Eaten(int i) => Fates[i].By > 0;
    /// <summary>Takes what fits the mouth and lies in its reach, before the body knocks it over.</summary>
    void Feeds(World w, Monster m)
    {
        if (m.Air || m.Fasts || m.Carried || Growth.EatMin * m.R > 3.5f) return; bool asked = m.IsPlayer; float far = m.Wide + 2; for (int u = 0, n = Find(m.X - far, m.Z - far, m.X + far, m.Z + far, false, true); u < n; u++)
        {
            int i = near[u]; var q = All[i]; var (size, weight, kind) = Meal(q.What); if (size > m.MaxFood || size < Growth.EatMin * m.R || size == 0) continue; float x = q.X, y = q.Y, z = q.Z; if (!Alive[i]) { if (w.Time < Fates[i].At + 0.6f) continue; /* it is seen to fall first */ (x, y, z, _, _, _) = Lie(i, w.Time); }
            float half = size / 2; if (MathF.Abs(y - m.Y) > 2 * m.R + half || !m.Takes(x, z, half)) continue; if (!asked) { if (HasFood(w, m)) return; asked = true; }
            m.Gain(Feed(i) * Growth.EarlyBonus(m.R), Growth.LateBonus(m.R)); m.Eaten++; m.Powers.Ate(kind); Gone(w, i, m.Id, w.Time); Told?.Invoke(i);
        }
    }
    readonly int[] food = new int[256];
    bool HasFood(World w, Monster m) { var f = w.Food; int n = f.Near(m.X, m.Z, 12 * m.R + 15, food, 0.1f * m.R); if (n == food.Length) return true; for (int k = 0; k < n; k++) { int e = food[k]; if (f.Alive[e] && !f.Hidden[e] && f.Snatch(e, m.Gnaws) <= m.MaxFood) return true; } return false; }
    /// <summary>It is eaten: on the host and, when that says so, on a guest.</summary>
    void Gone(World w, int i, int by, float at)
    {
        if (Eaten(i)) return; var q = All[i]; float x = q.X, y = q.Y, z = q.Z, half = Meal(q.What).Size / 2; if (Alive[i]) { Set(i, at, 0, 0, true); for (int k = land.Count - 1; k >= 0; k--) if (land[k].Thing == i) land.RemoveAt(k); } else (x, y, z, _, _, _) = Lie(i, at); Fates[i].By = (byte)(by + 1); Lying--;
        w.Emit(EventKind.Eat, x, y, z, half, by, Number(i)); if ((uint)by < (uint)w.Monsters.Count) w.Monsters[by].Noted(new Monster.Meal { Food = Number(i), Kind = (byte)Stuff(q.What), X = x, Y = y, Z = z, Yaw = q.Yaw, Size = half, Time = w.Time });
    }
    // what topples, until it lands
    readonly List<(int Thing, float At, int By)> land = new(64);
    /// <summary>Signs, lights, shelters, kiosks and parasols that come down (web: js/combat_world.js, toppleLand): people under them are knocked flat, small loose things hop away, and a monster is hurt and dazed if the thing is clearly too large for its mouth. Not the one who knocked it over. Six at the most for each.</summary>
    public void Lands(World w)
    {
        for (int k = land.Count - 1; k >= 0; k--)
        {
            var (i, at, by) = land[k]; if (w.Time < at) continue; land.RemoveAt(k); var q = All[i]; float big = Meal(q.What).Size, tall = Tall(q.What), half = Wide(q.What), s = MathF.Sin(Fates[i].Yaw), c = MathF.Cos(Fates[i].Yaw); int n = crowd?.Under(q.X, q.Y, q.Z, s, c, tall, half + 0.3f, 6) ?? 0; Struck += n; if (Follows) continue;
            foreach (var m in w.Monsters) { if (!m.Alive || m.Id == by || m.Carried || big <= Clearly * m.MaxFood || MathF.Abs(m.Y - q.Y) > tall) continue; var (d, px, pz) = Beside(m.X, m.Z); if (d >= half + 0.5f * m.R) continue; w.Fights?.Crushed(m.Id, Math.Clamp(0.12f + 0.05f * big / m.R, 0.12f, 0.4f), d > 1e-3f ? px / d : -c, d > 1e-3f ? pz / d : s); }
            for (int u = 0, a = Find(q.X - tall - 1, q.Z - tall - 1, q.X + tall + 1, q.Z + tall + 1); u < a && n < 6; u++) { int j = near[u]; var o = All[j]; float size = Meal(o.What).Size; if (j == i || Falls(o.What) || size > 0.6f * big || size < 0.08f * big) continue; var (d, px, pz) = Beside(o.X, o.Z); if (d > half + Wide(o.What)) continue; n++; Break(w, j, MathF.Atan2(px, pz), 1.5f * MathF.Sqrt(big), false, by); }
            (float, float, float) Beside(float x, float z) { float rx = x - q.X, rz = z - q.Z, al = Math.Clamp(rx * s + rz * c, 0, tall), px = rx - s * al, pz = rz - c * al; return (MathF.Sqrt(px * px + pz * pz), px, pz); }
        }
    }
    /// <summary>A thing hurts whom it is this much too large for (web: CMB.hazBig).</summary>
    const float Clearly = 1.35f; /* people knocked flat by falling things */ public int Struck { get; private set; }
    /// <summary>Seconds until a thing that goes over lies.</summary>
    static float Takes(Thing t, float speed) => 0.62f * MathF.Sqrt(Tall(t) / 3) / (0.6f + 0.09f * speed);
    static bool Hits(Thing t) => t is Thing.Signal or Thing.Sign or Thing.Parasol or Thing.Kiosk or Thing.Shelter or Thing.Phone or Thing.Column or Thing.Vending or Thing.StreetName or Thing.BusStop;
    /// <summary>A thing of half this many times its R is too much for a body.</summary>
    const float Most = 1.4f;
    /// <summary>Does the line a-b come nearer than r to the upright of this height at (x, y, z)? Where on it.</summary>
    static bool Near(System.Numerics.Vector3 a, System.Numerics.Vector3 b, float x, float y, float z, float tall, float r, out float px, out float py, out float pz)
    {
        float dx = b.X - a.X, dy = b.Y - a.Y, dz = b.Z - a.Z, lo = 0, hi = 1, t = 0.5f; px = py = pz = 0; for (int n = 0; n < 8; n++) { px = a.X + dx * t; py = a.Y + dy * t; pz = a.Z + dz * t; float ex = px - x, ey = py - Math.Clamp(py, y, y + tall), ez = pz - z; if (ex * ex + ey * ey + ez * ez < r * r) return true; float slope = ex * dx + ey * dy + ez * dz; if (slope > 0) hi = t; else if (slope < 0) lo = t; else return false; t = (lo + hi) / 2; } return false;
    }
    public void Break(World w, int i, float yaw, float speed, bool flat, int by)
    {
        var q = All[i]; if (q.What == Thing.Signal) yaw = q.Yaw + (MathF.Cos(yaw - q.Yaw) >= 0 ? 0 : MathF.PI); /* so that its arm comes to lie on the road */ if (q.What >= Thing.Fence) yaw = q.AlongX ? MathF.Cos(yaw) >= 0 ? 0 : MathF.PI : MathF.Sin(yaw) >= 0 ? MathF.PI / 2 : -MathF.PI / 2; /* a fence falls to one side or the other */ (yaw, speed) = Even(Turn8(yaw), Speed8(speed)); Set(i, w.Time, yaw, speed, flat, by); w.Emit(EventKind.Crush, q.X, q.Y, q.Z, q.Size, by, -1); Told?.Invoke(i);
    }
    // what a guest hears is exactly what the host used
    static int Turn8(float yaw) => (int)MathF.Round(yaw * (256 / Num.Tau)) & 255; static int Speed8(float v) => Math.Clamp((int)MathF.Round(v * 8), 0, 127); static (float, float) Even(int turn, int speed) => (turn * (Num.Tau / 256), speed / 8f);
    /// <summary>The fate of a thing in one number, and back.</summary>
    public int Word(int i) => Turn8(Fates[i].Yaw) | Speed8(Fates[i].Speed) << 8 | (Fates[i].Flat ? 1 << 15 : 0) | Fates[i].By << 16;
    public void Hear(World w, int i, int word, float at) { if ((uint)i >= (uint)All.Count) return; if ((word >> 16 & 255) is > 0 and var by) { Gone(w, i, by - 1, at); return; } if (!Alive[i]) return; var (yaw, speed) = Even(word & 255, word >> 8 & 127); Set(i, at, yaw, speed, (word >> 15 & 1) != 0); var q = All[i]; w.Emit(EventKind.Crush, q.X, q.Y, q.Z, q.Size, -1, -1); }
    /// <summary>Guest: the host says so.</summary>
    public void Set(int i, float at, float yaw, float speed, bool flat, int by = -1)
    {
        if ((uint)i >= (uint)All.Count || !Alive[i]) return; Alive[i] = false; Broken++; if (i < Panels) Lying++; if (i >= Panels) BrokenOf[RunOf[i - Panels]]++; speed = MathF.Min(16, speed); var q = All[i]; float s = MathF.Sin(yaw), c = MathF.Cos(yaw), room = 0; for (; room < 30; room += 0.6f) { float x = q.X + s * (room + 1), z = q.Z + c * (room + 1); if (town.Solid(x, town.Island.HeightAt(x, z) + 0.6f, z)) break; }
        if (q.What is Thing.Bench or Thing.Table) crowd?.Upset(q.X, q.Z);
        Fates[i] = new Fate { At = MathF.Max(0.001f, at), Yaw = yaw, Speed = speed, Flat = flat, Room = room }; if (!flat && Hits(q.What)) land.Add((i, at + Takes(q.What, speed), by));
    }
    /// <summary>How long a thing moves after it was hit.</summary>
    public const float Settles = 4;
    static bool Falls(Thing t) => t is Thing.Signal or Thing.Sign or Thing.Parasol or Thing.Kiosk or Thing.Shelter or Thing.Covered or Thing.Net or Thing.Planter or Thing.Fence or Thing.Boards || Made.Stands(t);
    static float Dice(int i, int k) { uint h = (uint)(i * 374761393 + k * 668265263); h = (h ^ (h >> 13)) * 1274126177; return ((h ^ (h >> 16)) & 0xffffff) / 16777216f; }
    /// <summary>The direction in which it tips over: things from recipes go over one of their four sides, whatever way they are pushed.</summary>
    public float Tips(int i) { var q = All[i]; return Made.Recipe(q.What) != null ? q.Yaw + Made.Side(q.What, Made.Of(q.X, q.Z, q.What), Fates[i].Yaw - q.Yaw) * MathF.PI / 2 : Fates[i].Yaw; }
    /// <summary>Where a thing is that was hit, and how it lies: its foot, the turn over the line across its way (radians), its height as a share of what it was, and how crumpled it is (0..1).</summary>
    public (float X, float Y, float Z, float Over, float High, float Crumple) Lie(int i, float now)
    {
        var q = All[i]; ref var f = ref Fates[i]; float t = MathF.Max(0, now - f.At), s = MathF.Sin(f.Yaw), c = MathF.Cos(f.Yaw), tall = Tall(q.What), half = Wide(q.What), way = 0, up = 0, over = 0, high = 1, crumple; bool made = Made.Recipe(q.What) != null; int look = made ? Made.Of(q.X, q.Z, q.What) : 0, side = made ? Made.Side(q.What, look, f.Yaw - q.Yaw) : 0;
        if (f.Flat || q.What is Thing.Net) { high = 1 - (1 - (q.What == Thing.Covered ? 0.3f : MathF.Max(0.05f, 0.09f / tall))) * MathF.Min(1, t * 9); return (q.X, q.Y, q.Z, 0, high, MathF.Min(1, t * 9)); }
        if (Falls(q.What))
        {   // it stood in the ground: it goes over, and lands with a jolt
            float most = q.What switch { Thing.Signal => 1.52f, Thing.Sign => 1.1f + 0.4f * Dice(i, 3), Thing.Shelter => 0.35f, Thing.Covered or Thing.Planter => 0.12f, Thing.Fence or Thing.Boards => 1.4f + 0.13f * Dice(i, 3), _ => made ? Made.Rest(q.What, look, side) : 1.5f }, takes = Takes(q.What, f.Speed), u = MathF.Min(1, t / takes); over = most * u * u; if (t > takes) over -= 0.06f * most * MathF.Abs(MathF.Sin(9 * (t - takes))) * MathF.Exp(-4.5f * (t - takes));
            way = MathF.Min(f.Room, (q.What is Thing.Covered or Thing.Planter ? 0.22f : q.What >= Thing.Fence ? 0.05f + 0.2f * Dice(i, 4) : 0.07f) * f.Speed) * (1 - MathF.Exp(-4 * t)); if (q.What == Thing.Shelter) high = 1 - 0.55f * u; if (q.What == Thing.Covered) high = 1 - 0.25f * u; crumple = u * Math.Clamp(0.25f + 0.07f * f.Speed, 0.3f, 1);
        }
        else
        {   // loose, or torn off its bolts: it flies, hops once and slides
            float vy = (q.What == Thing.Hydrant ? 4 : 0.6f) + 0.42f * f.Speed, air = 2 * vy / 9.8f, hop = 0.32f * vy, air2 = 2 * hop / 9.8f, slow = 0.45f * f.Speed, stop = slow / 6, all = air + stop; way = f.Speed * MathF.Min(t, air); if (t < air) up = vy * t - 4.9f * t * t; else { float a = t - air, b = MathF.Min(a, stop); way += slow * b - 3 * b * b; if (a < air2) up = hop * a - 4.9f * a * a; } way = MathF.Min(way, f.Room);
            int quarters = 1 + (int)(Dice(i, 1) * 2.99f) + 4 * (int)(f.Speed / 8); if (made) quarters |= 1; /* it comes to lie on a side */ if (q.What == Thing.Towel) quarters = 4; float k = MathF.Min(1, t / MathF.Max(0.3f, all)); over = (!made ? quarters * MathF.PI / 2 : (quarters & 2) == 0 ? (quarters - 1) * MathF.PI / 2 + Made.Rest(q.What, look, side) : (quarters + 1) * MathF.PI / 2 - Made.Rest(q.What, look, side + 2 & 3)) * k * (2 - k); crumple = MathF.Min(1, t * 6) * Math.Clamp(0.05f * f.Speed, 0.1f, 0.8f); if (q.What is Thing.Hydrant or Thing.Letterbox) crumple = 0.02f; /* cast iron */
        }
        // the lowest corner touches the ground
        float sn = MathF.Sin(over), cs = MathF.Cos(over), h = tall * high, low = made ? MathF.Min(0, Made.Low(q.What, look, side, sn, cs, high)) : MathF.Min(0, h * cs) - half * MathF.Abs(sn), X = q.X + s * way, Z = q.Z + c * way; return (X, town.Island.HeightAt(X, Z) + up - low, Z, over, high, crumple);
    }
    /// <summary>Height and half width in metres.</summary>
    public static float Tall(Thing t) => t switch { Thing.Signal => 5.6f, Thing.Sign => 2.75f, Thing.Bin => 1, Thing.Bench => 0.9f, Thing.Hydrant => 0.77f, Thing.Letterbox => 1.54f, Thing.Planter => 0.95f, Thing.Rack => 1, Thing.Shelter => 2.6f, Thing.Table => 2.4f, Thing.Kiosk => 2.5f, Thing.Towel => 0.05f, Thing.Parasol => 2.15f, Thing.Net => 0.4f, Thing.Fence => 1.1f, Thing.Boards => 1.8f, Thing.Covered => 1.5f, _ => Made.Tall(t) };
    public static float Wide(Thing t) => t switch { Thing.Signal => 0.12f, Thing.Sign => 0.1f, Thing.Bin => 0.26f, Thing.Bench => 0.28f, Thing.Hydrant => 0.18f, Thing.Letterbox => 0.26f, Thing.Planter => 0.4f, Thing.Rack => 0.4f, Thing.Shelter => 0.9f, Thing.Table => 0.5f, Thing.Kiosk => 1, Thing.Towel => 0.4f, Thing.Parasol => 0.1f, Thing.Net => 0.7f, Thing.Fence or Thing.Boards => 0.04f, Thing.Covered => 1, _ => Made.Wide(t) };
    /// <summary>A whole fence in one line, as it is drawn until somebody walks through it: its panels are the things First to First + Count - 1.</summary>
    public readonly record struct Run(bool High, float X, float Y, float Z, bool AlongX, float Len, int First, int Count);
    public readonly List<Run> Runs = new(); public int Panels { get; private set; } /* the first of them */ public int[] RunOf = Array.Empty<int>(), BrokenOf = Array.Empty<int>();
    // the things by squares of 32 m, for whoever asks what is near
    const float Cell = 32; const int Side = 96; int[] cell = Array.Empty<int>(), inCell = Array.Empty<int>(); static int At(float v) => Math.Clamp((int)MathF.Floor(v / Cell) + Side / 2, 0, Side - 1);
    void Sort() { cell = new int[Side * Side + 1]; foreach (var q in All) cell[At(q.Z) * Side + At(q.X) + 1]++; for (int i = 0; i < Side * Side; i++) cell[i + 1] += cell[i]; var at = (int[])cell.Clone(); inCell = new int[All.Count]; for (int i = 0; i < All.Count; i++) inCell[at[At(All[i].Z) * Side + At(All[i].X)]++] = i; near = new int[All.Count]; }
    int[] near = Array.Empty<int>();
    /// <summary>What still stands within this box, into near, always in the same order. any: one is enough. left: also what lies there and was not eaten, wherever it stood within 12 m of the box.</summary>
    int Find(float x0, float z0, float x1, float z1, bool any = false, bool left = false)
    {
        float x2 = x0, z2 = z0, x3 = x1, z3 = z1; if (left && Lying > 0) { x0 -= Slid; z0 -= Slid; x1 += Slid; z1 += Slid; }
        int n = 0; for (int k = At(z0), k1 = At(z1), a = At(x0), b = At(x1); k <= k1; k++) for (int j = cell[k * Side + a], e = cell[k * Side + b + 1]; j < e; j++) { int i = inCell[j]; if (!Alive[i] && (!left || i >= Panels || Fates[i].By > 0)) continue; var q = All[i]; if (Alive[i] ? q.X >= x2 && q.X <= x3 && q.Z >= z2 && q.Z <= z3 : q.X >= x0 && q.X <= x1 && q.Z >= z0 && q.Z <= z1) { near[n++] = i; if (any) return n; } }
        return n;
    }
    /// <summary>What stands within these bounds, by number; the next question writes over it.</summary>
    public ReadOnlySpan<int> Within(float x0, float z0, float x1, float z1) => near.AsSpan(0, Find(x0, z0, x1, z1));
    const float Slid = 12;
    static float Size(Thing t) => t switch { Thing.Fence => 0.45f, Thing.Boards => 0.8f, Thing.Signal => 1.6f, Thing.Shelter => 1.5f, Thing.Kiosk => 1.4f, Thing.Covered => 1.3f, Thing.Bench or Thing.Table or Thing.Rack => 0.7f, Thing.Sign => 0.6f, _ => t > Thing.Covered ? Made.Bulk(t) : 0.45f };

    public Furniture(World w, Town t)
    {
        town = t; crowd = w.Crowd; var g = new Rng(0x5eed71u);
        void Put(Thing k, float x, float z, float yaw, float cx = 0, float cz = 0, bool alongX = false) { float y = t.Island.HeightAt(x, z); All.Add(new(k, x, y, z, yaw, Size(k), cx, cz, alongX)); }
        // on the beach: a towel under everybody who lies there, a parasol beside every third
        if (w.Crowd is { } c0) for (int k = 0; k < c0.At.Length; k++) if (c0.At[k] == Leisure.Lies) { float q = c0.Yaw[c0.FirstGuest + k]; Put(Thing.Towel, c0.HomeX[k] + 0.75f * MathF.Sin(q), c0.HomeZ[k] + 0.75f * MathF.Cos(q), q); if (k % 3 == 0) Put(Thing.Parasol, c0.HomeX[k] + 1.1f * MathF.Cos(q), c0.HomeZ[k] - 1.1f * MathF.Sin(q), q); }
        if (w.Crowd is { } c1) foreach (var (x, z, q) in c1.Nets) Put(Thing.Net, x, z, q);
        const float W = Town.BlockW, D = Town.BlockD; for (int r = 0; r < Town.Rows; r++) for (int c = 0; c < Town.Cols; c++)
            {
                int kind = t.At(c, r); if (kind == 0) continue; float x0 = Town.ColX(c), z0 = Town.RowZ(r); bool first = c == Town.HalfCols, last = c == Town.HalfCols - 1;
                // lights: with traffic on the right every corner serves one way of coming to its crossing
                for (int k = 0; k < 4; k++)
                {
                    int a = (k & 1) == 0 ? 1 : -1, b = (k & 2) == 0 ? 1 : -1; float x = a > 0 ? x0 + 0.8f : x0 + W - 0.8f, z = b > 0 ? z0 + 0.8f : z0 + D - 0.8f, cx = a > 0 ? first ? 0 : x0 - Town.Street / 2 : last ? 0 : x0 + W + Town.Street / 2, cz = b > 0 ? z0 - Town.Street / 2 : z0 + D + Town.Street / 2;
                    if (cx == 0) x = a * 14.8f; bool along = a * b < 0; Put(Thing.Signal, x, z, along ? a > 0 ? MathF.PI / 2 : -MathF.PI / 2 : b > 0 ? 0 : MathF.PI, cx, cz, along);
                }
                if (kind == 2) for (float s = 7; s < W - 6; s += 9.5f)   // parks: benches along the winding path, now on this side, now on that (the path: Town.Meadow)
                {
                    float x = x0 + s, gx = MathF.Abs(x) - Town.HalfBoulevard; gx -= MathF.Floor(gx / Town.PitchX) * Town.PitchX; int b = ((int)(s / 9.5f) & 1) == 0 ? 1 : -1; Put(Thing.Bench, x, z0 + 28 + MathF.Sin(gx * 0.09f) * 9 + b * 2.5f, b > 0 ? MathF.PI : 0); if (s > 12 && b > 0) Put(Thing.Bin, x + 1.9f, z0 + 28 + MathF.Sin((gx + (x > 0 ? 1.9f : -1.9f)) * 0.09f) * 9 + 2.5f, MathF.PI);
                }
                for (int side = 0; side < 4; side++)
                {
                    bool ax = side < 2; float len = ax ? W : D; bool boulevard = side == 2 && first || side == 3 && last;   // yaw: the way to the road
                    for (float s = 9; s < len - 8; s += g.Range(5, 11))
                    {
                        float f = s / len; if (ax ? MathF.Min(MathF.Abs(f - 0.2f), MathF.Min(MathF.Abs(f - 0.72f), MathF.Min(MathF.Abs(f - 0.8f), MathF.Abs(f - 0.28f)))) * len < 1.6f : MathF.Min(MathF.Abs(f - 0.22f), MathF.Abs(f - 0.78f)) * len < 1.6f) continue;
                        float u = g.Next(), At = 0.75f; Thing k; if (boulevard && MathF.Abs(s - len / 2) < 5) { if (All.Count > 0 && All[^1].What == Thing.Shelter) continue; k = Thing.Shelter; At = 1.6f; }
                        else if (u < 0.17f) k = Thing.Bin; else if (u < 0.31f) { k = Thing.Bench; At = 0.9f; } else if (u < 0.38f) k = Thing.Hydrant; else if (u < 0.42f) k = Thing.Letterbox; else if (u < 0.6f) k = Thing.Planter; else if (u < 0.69f) k = Thing.Rack; else if (u < 0.8f) k = Thing.Sign; else if (u < 0.9f && kind == 1) { k = Thing.Table; At = 2.65f; } else if (u < 0.93f && boulevard) { k = Thing.Kiosk; At = 5; } else continue;
                        float o = boulevard ? At - 8 : At; if (boulevard && k == Thing.Table) o = 2.65f;   // the boulevard's pavement is 8 m wider
                        float x = side switch { 0 or 1 => x0 + s, 2 => x0 + o, _ => x0 + W - o }, z = side switch { 0 => z0 + o, 1 => z0 + D - o, _ => z0 + s };
                        if (boulevard && k != Thing.Table && MathF.Abs(s - 3 - 12.5f * MathF.Round((s - 3) / 12.5f)) < 1.4f && At > 1) continue; Put(k, x, z, side switch { 0 => MathF.PI, 1 => 0, 2 => -MathF.PI / 2, _ => MathF.PI / 2 });
                    }
                }
            }
        // a car under its cover in the garden of every third house outside, where it stands clear of walls, trees and road. Last of all: the dice for who sits on which bench go by the number of the thing (Wrecks.cs, Seat)
        var gc = new Rng(0xc0a7u); foreach (var b in t.Buildings) if (Kind.Of(b.Shape) is { Name: "cottage" or "bungalow" or "villa" or "double" or "steep" }) { bool wants = gc.Chance(0.34f); int from = gc.Int(4); for (int k = 0; wants && k < 4; k++) { int side = (from + k) % 4; float ox = side == 0 ? 1 : side == 1 ? -1 : 0, oz = side == 2 ? 1 : side == 3 ? -1 : 0; if (side == Kind.Turn(b.Shape) switch { 0 => 2, 1 => 0, 2 => 3, _ => 1 }) continue; /* the front door */ float x = b.X + ox * (b.W / 2 + 1.7f), z = b.Z + oz * (b.D / 2 + 1.7f); if (!Free(x, z, oz, ox)) continue; Put(Thing.Covered, x, z, ox != 0 ? 0 : MathF.PI / 2); break; } }
        bool Free(float x, float z, float dx, float dz) { for (float s = -2.4f; s <= 2.4f; s += 1.2f) foreach (float o in new[] { -0.95f, 0.95f }) { float px = x + dx * s + dz * o, pz = z + dz * s + dx * o, y = t.Island.HeightAt(px, pz); if (!t.Garden(px, pz) || t.OutRoad(px, pz) || t.Solid(px, y + 0.5f, pz) || MathF.Abs(y - t.Island.HeightAt(x, z)) > 0.35f) return false; } foreach (var q in t.Trees) if ((q.X - x) * (q.X - x) + (q.Z - z) * (q.Z - z) < 9) return false; return true; }
        More(t);
        // the fences of the gardens, last of all as well
        Panels = All.Count; var of = new List<int>(); foreach (var b in t.Buildings) if (Kind.Of(b.Shape) is { Fences.Count: > 0 } k) foreach (var p in k.Fences) { bool ax = (p.Turn & 1) == 0; int n = Math.Max(1, (int)MathF.Round(p.Len / 2)); float x = b.X + p.X, z = b.Z + p.Z, step = p.Len / n; Runs.Add(new(p.High, x, b.Y, z, ax, p.Len, All.Count, n)); for (int i = 0; i < n; i++) { float d = (i + 0.5f) * step - p.Len / 2; Thing w1 = p.High ? Thing.Boards : Thing.Fence; All.Add(new(w1, x + (ax ? d : 0), b.Y, z + (ax ? 0 : d), ax ? 0 : MathF.PI / 2, Size(w1), 0, 0, ax)); of.Add(Runs.Count - 1); } }
        RunOf = of.ToArray(); BrokenOf = new int[Runs.Count]; Sort();
        Alive = new bool[All.Count]; Array.Fill(Alive, true); Fates = new Fate[All.Count];
    }
}
