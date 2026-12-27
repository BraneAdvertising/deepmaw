using System;

namespace Deepmaw.Core;

/// <summary>What people do beside walking: stand and talk, stare at the monster, film it, point, run, stumble, cower; fear passes from one to the next.
/// Everything follows from a person's number, the step and the monsters, never from the world's dice: online every PC works the crowd out for itself (core/Net/CrowdNet.cs).</summary>
public sealed partial class Crowd
{
    /// <summary>What each one does and for how long (seconds).</summary>
    public Deed[] Doing = Array.Empty<Deed>(); public float[] For = Array.Empty<float>();
    /// <summary>Stands with others and talks until something happens.</summary>
    public bool[] Stands = Array.Empty<bool>(); float[] face = Array.Empty<float>(), down = Array.Empty<float>(); sbyte[] over = Array.Empty<sbyte>();   // 0 on its block, 1 waits at the kerb, 2 on the zebra
    /// <summary>Waits for the light.</summary>
    public bool Waits(int i) => over[i] == 1;
    /// <summary>Seconds the town's sirens still sound: somebody is running.</summary>
    public float Alarm { get; private set; }
    float caught, seen, seenR, seenX, seenZ; int fallen;   // fallen: somebody near who lies on the ground, or -1
    /// <summary>How many were helped up so far (tests).</summary>
    public int Helped { get; private set; }
    public const float FallTime = 0.9f, Lies = 1.4f;

    void Mind(int people) { Doing = new Deed[people]; For = new float[people]; Stands = new bool[people]; face = new float[people]; down = new float[people]; over = new sbyte[people]; way = new sbyte[people]; Array.Fill(Doing, Deed.Walk); }
    static float Dice(int i, int k) { uint h = (uint)i * 2654435761u ^ (uint)k * 1597334677u; h ^= h >> 15; h *= 2246822519u; h ^= h >> 13; h *= 3266489917u; h ^= h >> 16; return (h >> 8) * (1f / 16777216); }

    /// <summary>One in seven stands in a group of two to four, face to face.</summary>
    void Stand(int i, ref float x, ref float z)
    {
        int g = i / 4, n = 2 + (int)(Dice(g, 1) * 2.99f), k = i % 4; if (Dice(g, 2) > 0.22f || k >= n) return;
        if (k > 0) { block[i] = block[i - k]; x = gx0 + MathF.Sin(k * Num.Tau / n) * 0.62f; z = gz0 + MathF.Cos(k * Num.Tau / n) * 0.62f; } else { gx0 = x; gz0 = z; z += 0.62f; }
        Stands[i] = true; face[i] = MathF.Atan2(gx0 - x, gz0 - z); Yaw[i] = face[i]; Doing[i] = k == 0 ? Deed.Talk : Deed.Idle;
    }
    float gx0, gz0;
    /// <summary>How near a monster must come before people run. A small one is stared at, nobody runs from it (web: js/social.js, fear is 0 up to R 5); between R 2 and 5 they notice it later than a big one.</summary>
    public static float Alarms(float r) => r <= 0.7f ? 0 : MathF.Min(230, 11 * r) * MathF.Max(Num.Smooth(1.9f, 4, r), 0.55f * Num.Smooth(0.7f, 1.9f, r)); /* a beast as tall as a man and more: nobody lets it come within an arm's length (version 12: they stood frozen before one of 12 feet) */   // the web's distances, measured (docs/WEB_MEASURES.md, "People"): 46 m at R 4, 82 at 8, 228 at 20; before 27, 51, 91
    /// <summary>The fastest somebody runs from a monster of this size: never as fast as a small one walks, and after three seconds they are out of breath. Nobody chased (r 0): no limit.</summary>
    float Pace(int i, float r) => r <= 0 || r > 8 ? 99 : Growth.Speed(r) * (Doing[i] is Deed.Run or Deed.Panic ? Num.Lerp(0.7f, 0.42f, Num.Clamp01((For[i] - 3) / 1.5f)) : 0.7f);
    void Do(int i, Deed a, float dt) { if (Doing[i] == a) For[i] += dt; else { Doing[i] = a; For[i] = 0; } }

    /// <summary>At the corner half of them go straight on over the side street: they wait at the kerb until those they cross have red, then walk over the zebra, faster than they stroll. True: it waits. Nobody walks over the boulevard.</summary>
    bool Cross(World w, int i, float dt, ref float v, ref float dx, ref float dz)
    {
        int c = block[i] % Town.Cols, r = block[i] / Town.Cols; float x0 = Town.ColX(c), z0 = Town.RowZ(r), x1 = x0 + Town.BlockW, z1 = z0 + Town.BlockD, x = X[i], z = Z[i]; int d = dir[i];
        float dn = z - z0, ds = z1 - z, dw = x - x0, de = x1 - x, q = MathF.Min(MathF.Min(dn, ds), MathF.Min(dw, de)); int hx = 0, hz = 0; if (over[i] == 0) { if (q == dn) hx = d; else if (q == ds) hx = -d; else if (q == de) hz = d; else hz = -d; way[i] = (sbyte)(hx + 3 * hz); } else { hz = way[i] is 3 or -3 ? way[i] / 3 : 0; hx = hz == 0 ? way[i] : 0; }
        float left = hx > 0 ? de : hx < 0 ? dw : hz > 0 ? ds : dn; int nc = c + hx, nr = r + hz;   // metres to the kerb ahead
        if (over[i] == 0) { if (left > 2.6f || left < 0.2f || Dice(i, block[i] * 5 + way[i] + 40) < 0.5f || town.At(nc, nr) == 0 || hx > 0 && c == Town.HalfCols - 1 || hx < 0 && c == Town.HalfCols) return false; over[i] = 1; }
        float cx = hx > 0 ? x1 + 8 : hx < 0 ? x0 - 8 : dw < de ? x0 - 8 : x1 + 8, cz = hz > 0 ? z1 + 8 : hz < 0 ? z0 - 8 : dn < ds ? z0 - 8 : z1 + 8; if (hz != 0) { if (c == Town.HalfCols && dw < de || c == Town.HalfCols - 1 && de < dw) cx = 0; }
        if (over[i] == 1)
        {
            float p = Clock(w.Time, cx, cz) - (hx != 0 ? 0 : 11); if (left < 0.75f) { if (p is < 0.4f or > 3.6f) { Yaw[i] += Num.AngDiff(Yaw[i], MathF.Atan2(hx, hz)) * MathF.Min(1, dt * 4); Do(i, Deed.Idle, dt); return true; } over[i] = 2; }
        }
        else { v = 2.3f; if (left < -Town.Street - 0.8f) { block[i] = nr * Town.Cols + nc; over[i] = 0; } }
        // on the zebra keep to its middle line
        float line = hx != 0 ? (dn < ds ? z0 + 2.2f : z1 - 2.2f) - z : (dw < de ? x0 + 2.2f : x1 - 2.2f) - x; line = Math.Clamp(line + off[i] * 0.6f, -1, 1) * 0.4f; dx = hx != 0 ? hx : line; dz = hz != 0 ? hz : line; return false;
    }
    sbyte[] way = Array.Empty<sbyte>();

    /// <summary>True: this one stays where it is. The nearest monster to run from is gd away (its direction away: gx, gz).</summary>
    bool Behave(World w, int i, float dt, float gd, float gx, float gz, ref float v, ref float dx, ref float dz)
    {
        if (down[i] > 0) { down[i] -= dt; Do(i, Deed.Fall, dt); return true; }
        // fear is catching: whoever sees others run, runs, but less far than they
        if (caught > 0.55f && Fear[i] < caught - 0.12f) Fear[i] = MathF.Min(caught - 0.12f, Fear[i] + dt * 1.6f);
        float fear = Fear[i]; int beat = (int)(w.Tick / (Think * 20)) + i;   // a new throw of the dice every second, not for all at once
        if (gd < 1e8f && fear > 0.85f && gd < 2.4f * seenR + 2 && Dice(i, 7) < 0.16f) { Do(i, Deed.Cower, dt); return true; }
        // two in five stop for somebody who has fallen, unless the monster is right behind them: they kneel down, and the other is up sooner
        if (fallen >= 0 && fear > 0.3f && down[i] <= 0 && gd > 3.5f * seenR + 6 && Dice(i, 77) < 0.4f) { int j = fallen; Yaw[i] += Num.AngDiff(Yaw[i], MathF.Atan2(X[j] - X[i], Z[j] - Z[i])) * MathF.Min(1, dt * 8); if (Doing[i] == Deed.Crouch && For[i] > 0.3f && down[j] > 0.6f) { down[j] = 0.6f; Helped++; } Do(i, Deed.Crouch, dt); return true; }
        if (fear > 0.7f && For[i] > 1 && w.Tick / Think % 20 == i % 20 && Dice(i, beat * 3 + 5) < 0.035f) { down[i] = FallTime + Lies; Do(i, Deed.Fall, 0); return true; }
        if (w.Tick / Think % 20 == i % 20 && !Sits[i] && !Stands[i]) Seek(i, beat, gd);
        if (fear > 0.3f) { Alarm = 20; over[i] = 0; Sits[i] = false; Stands[i] = false; Do(i, Dice(i, 9) < 0.35f ? Deed.Panic : Deed.Run, dt); return false; }
        // seen from afar: some stop and stare, film or point; the others go their way, a little faster
        float sight = Math.Clamp(20 * seenR, 14, 220); if (seen < sight && !(Sits[i] && seen > 0.4f * sight) && Dice(i, 11) < 0.62f && Dice(i, 100 + (beat >> 3)) < 0.75f)
        {
            Yaw[i] += Num.AngDiff(Yaw[i], MathF.Atan2(-seenX, -seenZ)) * MathF.Min(1, dt * 5); float q = Dice(i, 13); Sits[i] = false; Do(i, q < 0.38f ? Deed.Film : q < 0.52f ? Deed.Point : Deed.Stare, dt); return true;
        }
        // heard before it is seen: a heavy one shakes the street two or three streets away. Now and then somebody stops and listens, and more go indoors
        if (seenR > 1.6f && seen < 2.1f * sight && !Sits[i])
        {
            if (w.Tick / Think % 20 == i % 20 && !Stands[i] && Dice(i, beat * 11 + 41) < 0.012f) Seek(i, beat, gd, true); if (Inside[i] == 0 && Dice(i, 300 + (beat >> 1)) < 0.22f) { Yaw[i] += Num.AngDiff(Yaw[i], MathF.Atan2(-seenX, -seenZ)) * MathF.Min(1, dt * 4); Do(i, Deed.Stare, dt); return true; }
        }
        if (Sits[i]) { Do(i, Deed.Sit, dt); return true; }
        if (Stands[i]) { Yaw[i] += Num.AngDiff(Yaw[i], face[i]) * MathF.Min(1, dt * 4); Do(i, Dice(i / 4, 50 + (int)(w.Time / 6)) * 4 is var t && (int)t == i % 4 ? Deed.Talk : Deed.Idle, dt); return true; }
        if (seen < sight) v *= 1.3f; if (Cross(w, i, dt, ref v, ref dx, ref dz)) return true; Do(i, Deed.Walk, dt); return false;
    }
}
