using System;
using System.Collections.Generic;

namespace Deepmaw.Core;

/// <summary>Puts into the sea what lives there. Both fillers of a world (Populate, Scatter) call it last, so the list of food is the same on every PC.</summary>
public static class Waters
{
    /// <summary>Is this kind of food from the sea (reef or animal)?</summary>
    public static bool Holds(byte kind) => kind >= (byte)Reef.Coral && kind <= (byte)Wrecks.Iron;
    public static void Fill(World w) { w.Systems.Add(w.Crabs = new Scurry(w)); w.Reef = new Reef(w.Island, w.Setup.Seed); w.Reef.Enter(w.Food); w.Life = new SeaLife(w, w.Setup.Seed); w.Systems.Add(w.Life); w.Wrecks = new Wrecks(w, w.Setup.Seed); }
}

/// <summary>Shoals, turtles, mantas, sharks, whales and giant squid round the first island: food, and danger for the small (web: js/sealife.js).
/// Where an animal is follows from the clock and from where the monsters are, from nothing else (Place). It has no memory, so host and guests see the same without a word over the net, as with the ships of core/Scale.
/// What has been eaten is known from World.Food. Only the harm sharks and squid do is worked out in Step, on the host.</summary>
public sealed class SeaLife : ISystem
{
    public enum Kind : byte { Shoal, Turtle, Manta, Shark, Whale, Squid }
    public const int Kinds = 6;
    /// <summary>Numbers of these kinds in World.Food: 25 to 30.</summary>
    public const int First = 25;
    /// <param name="Size">radius that decides who can eat it</param><param name="Long">length of the body in sizes</param><param name="Way">metres a second</param><param name="Loop">radius of its round</param>
    public readonly record struct Sort(int Count, float Size, float Long, float Worth, float Way, float Loop, float Off0, float Off1, float Need);
    public static readonly Sort[] Of =
    {
        new(240, 0.85f, 3.2f, 0.35f, 1.3f, 26, 25, 330, 3.2f), new(60, 0.55f, 2.2f, 0.9f, 0.7f, 30, 25, 260, 3.2f), new(36, 1.25f, 1.9f, 0.4f, 1.6f, 55, 110, 420, 7),
        new(40, 1.8f, 3.3f, 0.3f, 2.6f, 60, 70, 430, 6), new(14, 6, 2.9f, 0.05f, 2.4f, 150, 330, 700, 40), new(10, 3.2f, 4.2f, 0.12f, 1.1f, 45, 360, 620, 45),
    };
    /// <summary>One animal: the middle of its round, how the round lies, how deep it swims (0 at the bed, 1 at the surface).</summary>
    public readonly record struct Animal(Kind Kind, float X, float Z, float A, float B, float Turn, float Phase, float Pace, float High, float Size, int Food);
    public readonly List<Animal> All = new(); readonly World w; readonly Island isle;

    public SeaLife(World world, uint seed)
    {
        w = world; isle = w.Island; var r = new Rng(seed * 6007 + 31);
        for (int k = 0; k < Kinds; k++)
        {
            var o = Of[k]; for (int n = 0; n < o.Count; n++) for (int t = 0; t < 30; t++)
                {   // a round that lies in deep enough water all the way
                    float th = r.Range(0, Num.Tau), off = r.Range(o.Off0, o.Off1), d = isle.CoastAt(th) + off, a = o.Loop * r.Range(0.6f, 1.4f), b = a * r.Range(0.35f, 0.9f), turn = r.Range(0, Num.Tau), x = MathF.Cos(th) * d, z = MathF.Sin(th) * d; if ((Kind)k == Kind.Squid && n < 6) { float q = r.Range(0, Num.Tau), e = 0.45f * MathF.Sqrt(r.Next()); x = isle.TrenchX + MathF.Cos(q) * e * Island.TrenchLong; z = isle.TrenchZ + MathF.Sin(q) * e * Island.TrenchLong; } /* most of them live in the trench */ float size = o.Size * r.Range(0.8f, 1.2f), high = (Kind)k switch { Kind.Whale => 0.9f, Kind.Squid => r.Range(0.1f, 0.35f), Kind.Turtle => r.Range(0.3f, 0.9f), _ => r.Range(0.25f, 0.8f) };
                    bool wet = MathF.Abs(x) < isle.Half - a && MathF.Abs(z) < isle.Half - a; for (int i = 0; i < 12 && wet; i++) { var (px, pz) = Round(x, z, a, b, turn, i * Num.Tau / 12); wet = isle.HeightAt(px, pz) < -MathF.Max(o.Need, 2.4f * size); } if (!wet) continue;
                    float phase = r.Range(0, Num.Tau), pace = (r.Chance(0.5f) ? 1 : -1) * o.Way * r.Range(0.8f, 1.2f) / a; int food = w.Food.Add((FoodKind)(First + k), x, -5, z, 0, size, o.Worth); All.Add(new Animal((Kind)k, x, z, a, b, turn, phase, pace, high, size, food)); break;
                }
        }
        if (w.Setup?.Rules is { Kind: Modes.ModeKind.Free or Modes.ModeKind.Feast }) Near(new Rng(seed * 7177 + 5));
        for (int i = 0; i < All.Count; i++) Put(i, w.Time);
    }
    /// <summary>Shoals close under the surface off the shore where a match from the menu begins. The others swim in the middle of the water, out of reach of a small swimmer: who went the wrong way at the start found nothing for minutes.</summary>
    public const int Shallow = 60;
    void Near(Rng r)
    {
        var o = Of[0]; for (int n = 0; n < Shallow; n++) for (int t = 0; t < 30; t++)
            {
                float th = MathF.PI / 2 + r.Range(-0.7f, 0.7f), d = isle.CoastAt(th) + 25 + 475 * (n + r.Next()) / Shallow, a = 14 * r.Range(0.6f, 1.4f), b = a * r.Range(0.4f, 0.9f), turn = r.Range(0, Num.Tau), x = MathF.Cos(th) * d, z = MathF.Sin(th) * d, size = o.Size * r.Range(0.8f, 1.2f); bool wet = MathF.Abs(x) < isle.Half - a && MathF.Abs(z) < isle.Half - a; for (int i = 0; i < 12 && wet; i++) { var (px, pz) = Round(x, z, a, b, turn, i * Num.Tau / 12); wet = isle.HeightAt(px, pz) < -2.6f; } if (!wet) continue;
                int food = w.Food.Add((FoodKind)First, x, -1, z, 0, size, o.Worth); All.Add(new Animal(Kind.Shoal, x, z, a, b, turn, r.Range(0, Num.Tau), (r.Chance(0.5f) ? 1 : -1) * o.Way * r.Range(0.8f, 1.2f) / a, 1, size, food)); break;
            }
    }
    static (float, float) Round(float x, float z, float a, float b, float turn, float t)
    {   // an egg-shaped round with a wobble, so that it never looks like a circle
        float u = a * MathF.Cos(t) + 0.18f * a * MathF.Sin(2 * t + turn), v = b * MathF.Sin(t) + 0.15f * b * MathF.Cos(3 * t), c = MathF.Cos(turn), s = MathF.Sin(turn); return (x + u * c + v * s, z + v * c - u * s);
    }
    static float Lot(int i, int salt) => ((uint)(i * 73856093 ^ salt * 19349663) * 2654435761u >> 8) / 16777216f;

    /// <summary>Do sharks and squid of this list go for small swimmers? Off in a match: there core/Combat/Hunters does the hunting. It must be the same on host and guests.</summary>
    public bool Hunting;
    /// <summary>Seconds between two attacks of one hunter, and the part of that time it rushes in and out again.</summary>
    public const float Hunt = 11, Rush = 4.2f;
    /// <summary>How far a hunter's rush has come at this time: 0 on its round, 1 at the throat of its prey; only the first of three hunts is meant.</summary>
    static float RushAt(int i, float time) { float t = (time + Lot(i, 5) * Hunt) % Hunt; return t >= Rush ? 0 : MathF.Pow(MathF.Sin(MathF.PI * t / Rush), 1.6f); }
    /// <summary>Who hunts whom: a hunter only goes for a monster in the water that is clearly too small to eat it.</summary>
    bool Hunts(in Animal a, Monster m) => Hunting && a.Kind is Kind.Shark or Kind.Squid && a.Size > 1.12f * m.MaxFood && m.R > 0.1f * a.Size && m.Alive && m.Depth > (a.Kind == Kind.Squid ? 9 : 0.9f) * m.R && m.Depth > 2;

    /// <summary>Where animal i is at this time: place, the way it looks, and how much it hurries (0 calm .. 1).</summary>
    public (float X, float Y, float Z, float Yaw, float Pitch, float Haste) Place(int i, float time)
    {
        var (x, y, z, h) = At(i, time); var (x1, y1, z1, _) = At(i, time + 0.12f); float dx = x1 - x, dy = y1 - y, dz = z1 - z, d = MathF.Sqrt(dx * dx + dz * dz); return (x, y, z, d < 1e-5f ? 0 : MathF.Atan2(dx, dz), Math.Clamp(MathF.Atan2(dy, d + 0.02f), -0.7f, 0.7f), h);
    }
    (float x, float y, float z, float haste) At(int i, float time)
    {
        var a = All[i]; float t = a.Phase + a.Pace * time; var (x, z) = Round(a.X, a.Z, a.A, a.B, a.Turn, t); float haste = 0, y = Deep(a, x, z, time);
        for (int k = 0; k < w.Monsters.Count; k++)
        {
            var m = w.Monsters[k]; if (!m.Alive || m.Depth <= 0.2f * m.R) continue; float dx = x - m.X, dz = z - m.Z, d = MathF.Sqrt(dx * dx + dz * dz);
            if (a.Size < m.MaxFood)
            {   // it flees, but it tires: now and then it hardly gets away
                float fear = 2.4f * m.R + 3 + 1.5f * a.Size; if (d >= fear) continue; float wind = 0.18f + 0.45f * MathF.Abs(MathF.Sin(0.31f * time + i)), push = MathF.Min(wind * (fear - d), 2 + 1.5f * a.Size) /* no way out of a mouth many times its size */, s = 1 / MathF.Sqrt(d * d + 0.25f); x += dx * s * push; z += dz * s * push; haste = MathF.Max(haste, 1 - d / fear); y = Num.Lerp(y, MathF.Max(y, -2.4f * m.R), MathF.Min(1, 2.5f * (1 - d / fear)));   // driven up against the surface, as hunters do: a swimmer reaches no deeper
            }
            else if (Hunts(a, m))
            {
                // it leaves its round for the prey, circles it, and rushes in from there; not where the water is too shallow for it
                float cx = a.X - m.X, cz = a.Z - m.Z, near = 1 - Num.Smooth(70, 130, MathF.Sqrt(cx * cx + cz * cz)); if (near <= 0) continue; float ring = 9 + 4 * a.Size, w0 = a.Phase + MathF.Sign(a.Pace) * 2.2f * a.Size / ring * time, rx = m.X + MathF.Cos(w0) * ring, rz = m.Z + MathF.Sin(w0) * ring;
                near *= Num.Smooth(1.6f * a.Size, 3 * a.Size, -isle.HeightAt(rx, rz)); if (near <= 0) continue; x = Num.Lerp(x, rx, near); z = Num.Lerp(z, rz, near); y = Num.Lerp(y, a.Kind == Kind.Shark ? 0 /* so high that its fin cuts the surface */ : MathF.Max(y, m.Y - 1.5f * a.Size), near); float rush = RushAt(i, time) * near;
                float side = Lot(i, 9) * Num.Tau, tx = m.X + MathF.Sin(side) * 0.5f * m.R, tz = m.Z + MathF.Cos(side) * 0.5f * m.R, ty = m.Y + 0.6f * m.R; x = Num.Lerp(x, tx, rush); z = Num.Lerp(z, tz, rush); y = Num.Lerp(y, ty, rush); haste = MathF.Max(haste, near * MathF.Min(1, 2 * RushAt(i, time)));
            }
        }
        float bed = isle.HeightAt(x, z), low = bed + 0.7f * a.Size, top = -(a.Kind is Kind.Whale ? 0.15f : a.Kind is Kind.Turtle ? 0.35f : a.Kind is Kind.Shark ? 0.42f : 0.75f) * a.Size; return (x, low > top ? 0.5f * (bed + 0.2f) : Math.Clamp(y, low, top), z, haste);
    }
    /// <summary>The depth it swims in. A whale comes up to breathe every minute and a half, a turtle too.</summary>
    static float Rise(in Animal a, float time) => a.Kind switch { Kind.Whale => 0.5f + 0.5f * MathF.Cos(time * Num.Tau / 90 + a.Phase * 7), Kind.Turtle => MathF.Pow(0.5f + 0.5f * MathF.Cos(time * Num.Tau / 70 + a.Phase * 5), 3), _ => 0 };
    float Deep(in Animal a, float x, float z, float time)
    {
        float bed = MathF.Max(isle.Shelf(x, z), -90) /* over the trench they stay at the height of the shelf: along its wall they would plunge */, high = a.High >= 1 ? 0.97f + 0.02f * MathF.Sin(0.13f * time + a.Phase * 3) : a.High + 0.08f * MathF.Sin(0.13f * time + a.Phase * 3); if (a.Kind == Kind.Whale) return Num.Lerp(-22, -0.1f * a.Size, Rise(a, time)); return Num.Lerp(Num.Lerp(bed, 0, Num.Clamp01(high)), 0, Rise(a, time));
    }
    /// <summary>How close a whale's back is to the air, 0..1: it blows near 1.</summary>
    public float Breath(int i, float time) => All[i].Kind == Kind.Whale ? Rise(All[i], time) : 0;

    void Put(int i, float time) { int f = All[i].Food; if (!w.Food.Alive[f]) return; var p = Place(i, time); w.Food.Move(f, p.X, p.Y, p.Z, p.Yaw); }
    /// <summary>Bites so far, for tests and for whoever counts.</summary>
    public int Bites { get; private set; }
    public void Step(World _, float dt)
    {
        if (w.Isles is { HomeThere: false }) return;
        float time = w.Time; for (int i = 0; i < All.Count; i++)
        {
            var a = All[i]; if (!w.Food.Alive[a.Food]) continue; Monster close = null; float best = 90 * 90; for (int k = 0; k < w.Monsters.Count; k++) { var m = w.Monsters[k]; float dx = w.Food.X[a.Food] - m.X, dz = w.Food.Z[a.Food] - m.Z, q = dx * dx + dz * dz - 60 * m.R * m.R; if (m.Alive && q < best) { best = q; close = m; } }
            if (close == null) { if ((w.Tick + i) % 24 == 0) Put(i, time); continue; }
            Put(i, time); if (!Hunts(a, close)) continue;
            // the bite falls in the middle of the rush
            float t = (time + Lot(i, 5) * Hunt) % Hunt; if (!(t >= 0.5f * Rush && t - dt < 0.5f * Rush)) continue; float ex = w.Food.X[a.Food] - close.X, ez = w.Food.Z[a.Food] - close.Z, ey = w.Food.Y[a.Food] - close.Y; if (ex * ex + ez * ez > MathF.Pow(1.2f * close.R + 0.8f * a.Size, 2) || MathF.Abs(ey) > 2.5f * close.R + a.Size) continue;
            Bites++; float l = MathF.Sqrt(ex * ex + ez * ez) + 1e-3f, push = 1.5f * MathF.Sqrt(close.R); close.Lose((a.Kind == Kind.Squid ? 0.10f : 0.07f) * close.Mass); close.KnockX -= ex / l * push; close.KnockZ -= ez / l * push; if (a.Kind == Kind.Squid) close.RootedFor = MathF.Max(close.RootedFor, 1.1f);   // it holds on for a moment
            w.Emit(EventKind.Hurt, close.X, close.Y + 0.6f * close.R, close.Z, close.R, close.Id);
        }
    }
}
