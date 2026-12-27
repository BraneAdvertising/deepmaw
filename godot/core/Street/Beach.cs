using System;

namespace Deepmaw.Core;

/// <summary>What a beach guest is about.</summary>
public enum Leisure : byte { None, Lies, Kneels, Talks, Strolls, Swims, Works }

/// <summary>Life where every match begins: guests on the beach before the town, swimmers, boats at anchor. The guests are people of the crowd (food like all others, told online like all others); they lie, talk, stroll along the water and
/// swim, look up when something large comes, and run; swimmers make for the shore. Boats weigh anchor and put to sea. No clocks and no dice of the world: number, second and monsters decide (Crowd, Mind.cs).</summary>
public sealed partial class Crowd
{
    public const int Guests = 220, Fleet = 22, OffBeach = 14; /// <summary>From this number on people are beach guests.</summary>
    public int FirstGuest { get; private set; }
    public Leisure[] At = Array.Empty<Leisure>(); /// <summary>Where a guest has its towel.</summary>
    public float[] HomeX = Array.Empty<float>(), HomeZ = Array.Empty<float>();
    /// <summary>Boats: place, way, speed, 1 a sailing boat, 0 a motor boat; and their numbers in Food.</summary>
    public float[] Bx = Array.Empty<float>(), Bz = Array.Empty<float>(), Byaw = Array.Empty<float>(), Bv = Array.Empty<float>(); public byte[] Sails = Array.Empty<byte>(); public int[] BoatFood = Array.Empty<int>(); bool[] away = Array.Empty<bool>(); float[] anchor = Array.Empty<float>();
    /// <summary>Sun and no storm: otherwise nobody lies on the beach.</summary>
    static bool Fine(World w) => w.Setup is null || w.Setup.Hour is > 8 and < 19.5f && w.Setup.Weather is not (Weather.Storm or Weather.Rain or Weather.Snow);

    void OpenBeach(World w, int from, int guests, int dockers)
    {
        FirstGuest = from; At = new Leisure[guests + dockers]; HomeX = new float[guests + dockers]; HomeZ = new float[guests + dockers]; var I = town.Island; var g = new Rng(0xbeac4u); int street = 0; while (street < town.Block.Length - 1 && town.Block[street] == 0) street++;
        for (int k = 0; k < guests; k++)
        {
            int i = from + k; float u = g.Next(); var a = u < 0.38f ? Leisure.Lies : u < 0.48f ? Leisure.Kneels : u < 0.68f ? Leisure.Talks : u < 0.82f ? Leisure.Strolls : Leisure.Swims; float th, c, inland; int tries = 0;
            do { th = MathF.PI / 2 + g.Range(-0.27f, 0.27f); c = I.CoastAt(th); inland = a switch { Leisure.Strolls => g.Range(1.6f, 3.5f), Leisure.Swims => g.Range(-16, -5), _ => g.Range(5, 17) }; } while (tries++ < 40 && (I.Harbour(th) > 0.1f || MathF.Abs(MathF.Cos(th) * c) < 7 || Crowded(k, MathF.Cos(th) * (c - inland), MathF.Sin(th) * (c - inland), a == Leisure.Talks ? 0.9f : 2.4f)));
            At[k] = a; X[i] = HomeX[k] = MathF.Cos(th) * (c - inland); Z[i] = HomeZ[k] = MathF.Sin(th) * (c - inland); block[i] = street; dir[i] = (sbyte)(g.Chance(0.5f) ? 1 : -1); off[i] = 0; pace[i] = g.Range(0.9f, 1.3f); Yaw[i] = a == Leisure.Lies ? th + g.Range(-0.5f, 0.5f) : g.Range(0, Num.Tau); Phase[i] = g.Next(); Y[i] = Stand(X[i], Z[i]); Doing[i] = a == Leisure.Lies ? Deed.Fall : Deed.Idle; For[i] = 1; PersonFood[i] = food.Add(FoodKind.Person, X[i], Y[i], Z[i], Yaw[i], 0.5f, 0.9f);
        }
        OpenDocks(from + guests, guests, dockers, street); int boats = guests == 0 ? 0 : Fleet; Bx = new float[boats]; Bz = new float[boats]; Byaw = new float[boats]; Bv = new float[boats]; Sails = new byte[boats]; BoatFood = new int[boats]; away = new bool[boats]; anchor = new float[boats];
        for (int b = 0; b < boats; b++) { bool port = b >= OffBeach; /* the others lie off the harbour */ float th = port ? I.HarbourAngle + ((b - OffBeach + 0.5f) / (Fleet - OffBeach) - 0.5f) * 0.42f : MathF.PI / 2 + ((b + 0.5f) / OffBeach - 0.5f) * 0.8f + g.Range(-0.03f, 0.03f), d = I.CoastAt(th) + (port ? g.Range(95, 190) : g.Range(45, 130)); Bx[b] = MathF.Cos(th) * d; Bz[b] = MathF.Sin(th) * d; anchor[b] = Byaw[b] = g.Range(0, Num.Tau); Sails[b] = (byte)(b % 3 == 2 ? 0 : 1); BoatFood[b] = food.Add(FoodKind.Boat, Bx[b], 0, Bz[b], Byaw[b], Sails[b] == 1 ? 3.2f : 2.6f, 0.35f); }
        bool Crowded(int n, float x, float z, float room) { for (int j = 0; j < n; j++) { float dx = x - HomeX[j], dz = z - HomeZ[j]; if (dx * dx + dz * dz < room * room) return true; } return false; }
    }
    /// <summary>The ground, or in the sea so deep that head and shoulders are above the water.</summary>
    float Stand(float x, float z) => MathF.Max(Ground(x, z), -1.38f);

    /// <summary>What a guest does now; it stands in for Decide.</summary>
    void Bathe(World w, int i, float dt)
    {
        int k = i - FirstGuest; float x = X[i], z = Z[i], gx = 0, gz = 0, gd = 1e9f, gr = 0, clear = 1e9f; seen = 1e9f; foreach (var o in w.Monsters) { if (!o.Alive || o.R < 0.3f) continue; float ox = x - o.X, oz = z - o.Z, od = MathF.Sqrt(ox * ox + oz * oz) + 0.01f; clear = MathF.Min(clear, od - Math.Clamp(20 * o.R, 14, 220)); if (od < seen) { seen = od; seenR = o.R; seenX = ox / od; seenZ = oz / od; } if (od < Alarms(o.R) && od < gd) { gd = od; gr = o.R; gx = ox / od; gz = oz / od; } }
        Fear[i] = gd < 1e8f ? MathF.Min(1, Fear[i] + dt * 2.5f) : MathF.Max(0, Fear[i] - dt * 0.12f); float fear = Fear[i], inland = town.Island.Inland(x, z), l = MathF.Sqrt(x * x + z * z) + 1e-3f, ix = -x / l, iz = -z / l, sight = Math.Clamp(20 * seenR, 14, 220), v; Deed does; bool wet = inland < 0.5f; calm[i] = clear > 90 && fear == 0 && down[i] <= 0;
        // fear is catching here as well
        if (scared && fear < 0.5f && Afraid(i, x, z)) fear = Fear[i] = MathF.Max(fear, 0.5f);
        if (down[i] > 0) { down[i] -= dt; Vx[i] = Vz[i] = 0; Do(i, Deed.Fall, dt); return; }
        if (fear > 0.3f)
        {
            Alarm = 20; if (At[k] is not (Leisure.Swims or Leisure.Works)) At[k] = Leisure.Strolls; float dx = gx, dz = gz; if (gd > 1e8f) { dx = ix; dz = iz; } if (wet) { dx = 0.35f * dx + ix; dz = 0.35f * dz + iz; v = 1.5f * pace[i]; does = Deed.Panic; }   // through the water to the shore
            else { float side = (i & 1) == 0 ? 0.5f : -0.5f; (dx, dz) = (dx - dz * side, dz + dx * side); if (inland < 4) { dx += ix * 1.2f; dz += iz * 1.2f; } else if (inland > 60) { dx -= ix * 0.6f; dz -= iz * 0.6f; } v = 3.2f * pace[i]; /* sand is slow */ if (fear > 0.7f && For[i] > 1 && w.Tick / Think % 20 == i % 20 && Dice(i, ((int)(w.Tick / 60) + i) * 3 + 5) < 0.08f) { down[i] = FallTime + Lies; Vx[i] = Vz[i] = 0; Do(i, Deed.Fall, 0); return; } does = Dice(i, 9) < 0.35f ? Deed.Panic : Deed.Run; if (At[k] == Leisure.Swims) At[k] = Leisure.Talks; }
            Go(i, dx, dz, MathF.Min(v, Pace(i, gr)), 8 * dt); Do(i, does, dt); return;
        }
        /* it comes near: they back off towards the town, looking round; before they stood like posts */
        if (seenR > 0.45f && seen < 5 + 4 * seenR && !wet && At[k] is not Leisure.Works) { if (At[k] is Leisure.Lies or Leisure.Kneels) At[k] = Leisure.Talks; Go(i, seenX + 0.5f * ix, seenZ + 0.5f * iz, MathF.Min(1.7f * pace[i], 0.8f * Growth.Speed(seenR)), 5 * dt); Do(i, Deed.Walk, dt); return; }
        /* some watch for a while, then go on with what they did; not all, and not for ever */
        if (seen < sight && Dice(i, 11) < 0.75f && Dice(i, 200 + (int)(w.Time / 7 + Dice(i, 12))) < (seenR < 2 ? 0.45f : 0.8f)) { Vx[i] = Vz[i] = 0; Yaw[i] += Num.AngDiff(Yaw[i], MathF.Atan2(-seenX, -seenZ)) * MathF.Min(1, dt * 4); float q = Dice(i, 13); Do(i, wet ? Deed.Stare : q < 0.35f ? Deed.Film : q < 0.5f ? Deed.Point : Deed.Stare, dt); return; }
        switch (At[k])
        {
            case Leisure.Works: Labour(w, i, k, dt); return;
            case Leisure.Lies: Vx[i] = Vz[i] = 0; if (Doing[i] != Deed.Fall) { Yaw[i] = MathF.Atan2(z, x) + 0.4f; Doing[i] = Deed.Fall; } For[i] = 1; return;   // the last picture of a fall is somebody who lies there
            case Leisure.Kneels: Vx[i] = Vz[i] = 0; Do(i, Deed.Crouch, dt); return;
            case Leisure.Talks: Vx[i] = Vz[i] = 0; Do(i, Dice(i, 50 + (int)(w.Time / 5)) < 0.45f ? Deed.Talk : Deed.Idle, dt); return;
            case Leisure.Swims: { float a = Dice(i, 31) * Num.Tau + w.Time * 0.12f * dir[i], tx = HomeX[k] + 5 * MathF.Sin(a) - x, tz = HomeZ[k] + 5 * MathF.Cos(a) - z; Go(i, tx, tz, MathF.Min(0.7f, MathF.Sqrt(tx * tx + tz * tz)), 2 * dt); Do(i, Deed.Creep, dt); return; }
            default: { float want = 2 + Dice(i, 33) * 2, e = (want - inland) * 0.5f, far = MathF.Atan2(z, x) - MathF.PI / 2; if (far > 0.3f && dir[i] > 0 || far < -0.3f && dir[i] < 0) dir[i] = (sbyte)-dir[i]; Go(i, -z / l * dir[i] + ix * e, x / l * dir[i] + iz * e, pace[i], 3 * dt); Do(i, Deed.Walk, dt); return; }   // along the water, to the end of the beach and back
        }
    }
    void Go(int i, float dx, float dz, float v, float turn) { Yaw[i] += Num.AngDiff(Yaw[i], MathF.Atan2(dx, dz)) * MathF.Min(1, turn); Vx[i] = MathF.Sin(Yaw[i]) * v; Vz[i] = MathF.Cos(Yaw[i]) * v; }
    /// <summary>Does somebody within 5 m run for its life?</summary>
    bool Afraid(int i, float x, float z) { int bx = (int)MathF.Floor(x / Cell), bz = (int)MathF.Floor(z / Cell); for (int a = -1; a <= 1; a++) for (int b = -1; b <= 1; b++) for (int j = head[(bx + a & (Gw - 1)) + (bz + b & (Gw - 1)) * Gw]; j >= 0; j = next[j]) if (j != i && Fear[j] > 0.8f && (X[j] - x) * (X[j] - x) + (Z[j] - z) * (Z[j] - z) < 25) return true; return false; }

    /// <summary>Boats lie at anchor and swing; when a monster comes they put to sea and do not come back.</summary>
    void Sail(World w, float dt)
    {
        int turn = (int)(w.Tick % 6); for (int b = 0; b < Bx.Length; b++)
        {
            int e = BoatFood[b]; if (!food.Alive[e]) continue; if (b % 6 == turn)
            {
                float d2 = 6 * dt; foreach (var m in w.Monsters) { if (!m.Alive || m.R < 0.7f) continue; float dx = Bx[b] - m.X, dz = Bz[b] - m.Z, d = MathF.Sqrt(dx * dx + dz * dz), wake = 80 + 30 * m.R; if (d < wake) away[b] = true; }
                float l = MathF.Sqrt(Bx[b] * Bx[b] + Bz[b] * Bz[b]) + 1e-3f; if (away[b] && l < 2200) { float to = MathF.Atan2(Bx[b], Bz[b]) + (Dice(b, 90) - 0.5f) * 0.9f; Byaw[b] += Num.AngDiff(Byaw[b], to) * MathF.Min(1, 0.8f * d2); Bv[b] = MathF.Min(Sails[b] == 1 ? 4.5f : 7.5f, Bv[b] + 1.1f * d2); } else { Bv[b] = MathF.Max(0, Bv[b] - 0.8f * d2); if (Bv[b] == 0 && !away[b]) Byaw[b] = anchor[b] + 0.35f * MathF.Sin(w.Time * 0.11f + b * 1.7f); }
                food.Move(e, Bx[b], 0, Bz[b], Byaw[b]);
            }
            Bx[b] += MathF.Sin(Byaw[b]) * Bv[b] * dt; Bz[b] += MathF.Cos(Byaw[b]) * Bv[b] * dt;
        }
    }
}
