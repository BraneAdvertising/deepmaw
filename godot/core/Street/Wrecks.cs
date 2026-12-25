using System;

namespace Deepmaw.Core;

/// <summary>Cars and people that are hit: thrown by blows, tails, landings and blasts, shoved by bodies, trodden flat. A car tumbles, comes to rest on its wheels, a side or its roof and stays there with its dents; what stands behind it waits.
/// Everything follows from the monsters and the events of the step, never from the world's dice.</summary>
public sealed partial class Crowd
{
    /// <summary>0 drives, 1 is in the air or slides, 2 lies there, 3 flat on the road (no longer food).</summary>
    public byte[] Wreck = Array.Empty<byte>();
    /// <summary>Dents 0 to 3 and where they are (turn against the car's own front). Pitch and Roll of a car that was thrown; Lift: metres its wheels are above the road.</summary>
    public byte[] Dent = Array.Empty<byte>(); public float[] DentAt = Array.Empty<float>(), Pitch = Array.Empty<float>(), Roll = Array.Empty<float>(), Lift = Array.Empty<float>();
    /// <summary>Where a car was trodden on or bitten (metres from its middle: to its left, ahead), how far it is pressed down there (0..1) and how large the bite is (metres).</summary>
    public float[] HurtX = Array.Empty<float>(), HurtZ = Array.Empty<float>(), Press = Array.Empty<float>(), Torn = Array.Empty<float>();
    float[] wx = Array.Empty<float>(), wy = Array.Empty<float>(), wz = Array.Empty<float>(), spin = Array.Empty<float>(), rolls = Array.Empty<float>(), lies = Array.Empty<float>();
    /// <summary>Height of a person who was thrown, above the ground.</summary>
    public float[] Air = Array.Empty<float>(); float[] py = Array.Empty<float>(); int thrown;
    /// <summary>Sits on a bench or at a table until something comes.</summary>
    public bool[] Sits = Array.Empty<bool>(); int read;

    void Garage(int cars, int people) { Wreck = new byte[cars]; HurtX = new float[cars]; HurtZ = new float[cars]; Press = new float[cars]; Torn = new float[cars]; Dent = new byte[cars]; DentAt = new float[cars]; Pitch = new float[cars]; Roll = new float[cars]; Lift = new float[cars]; wx = new float[cars]; wy = new float[cars]; wz = new float[cars]; spin = new float[cars]; rolls = new float[cars]; lies = new float[cars]; Air = new float[people]; py = new float[people]; Sits = new bool[people]; }
    static float Weight(byte kind) => kind switch { 2 => 4, 9 => 5, 1 or 8 => 1.7f, 4 or 5 => 1.3f, _ => 1 };

    /// <summary>Some of the walkers of a block sit down on its benches and at its tables.</summary>
    public void Seat(Furniture f)
    {
        things = f; Array.Fill(thead, -1); int used = 0; var th = new System.Collections.Generic.List<(int Next, Near At)>();
        for (int i = 0; i < f.All.Count; i++)
        {
            var q = f.All[i]; float r = Room(q.What); if (r <= 0) continue; int x0 = (int)MathF.Floor((q.X - r - Ahead) / ThingCell), x1 = (int)MathF.Floor((q.X + r + Ahead) / ThingCell), z0 = (int)MathF.Floor((q.Z - r - Ahead) / ThingCell), z1 = (int)MathF.Floor((q.Z + r + Ahead) / ThingCell);
            for (int a = x0; a <= x1; a++) for (int b = z0; b <= z1; b++) { int k = (a & 127) + (b & 127) * 128; th.Add((thead[k], new Near(q.X, q.Z, r, i))); thead[k] = used++; }
        }
        tnext = new int[used]; near = new Near[used]; for (int i = 0; i < used; i++) (tnext[i], near[i]) = th[i];
        // no group stands and talks in the middle of a table: it walks on
        for (int i = 0; i < People; i++) if (Stands[i] && Blocks(X[i], Z[i], 0.35f) >= 0) for (int j = i / 4 * 4; j < Math.Min(People, i / 4 * 4 + 4); j++) if (Stands[j]) { Stands[j] = false; Doing[j] = Deed.Walk; }
        int p = 0; for (int i = 0; i < f.All.Count; i++)
        {
            var q = f.All[i]; if (q.What is not (Thing.Bench or Thing.Table) || Dice(i, 60) < 0.4f) continue; float s = MathF.Sin(q.Yaw), c = MathF.Cos(q.Yaw); for (int k = -1; k <= 1; k += 2)
            {
                if (Dice(i * 2 + k, 61) < 0.35f) continue; while (p < People && (Stands[p] || Sits[p])) p++; if (p >= People) { FindDoors(); return; } bool table = q.What == Thing.Table; float a = (table ? 0.7f : 0.42f) * k, at = table ? 0 : 0.02f;
                X[p] = q.X + c * a + s * at; Z[p] = q.Z - s * a + c * at; Y[p] = q.Y; Yaw[p] = table ? q.Yaw - k * MathF.PI / 2 : q.Yaw; Vx[p] = Vz[p] = 0; int bc = Town.ColAt(X[p]), br = Town.RowAt(Z[p]); if (town.At(bc, br) != 0) block[p] = br * Town.Cols + bc; Sits[p] = true; Doing[p] = Deed.Sit; food.Move(PersonFood[p], X[p], Y[p], Z[p], Yaw[p]); p += 3;
            }
        }
        FindDoors();
    }

    /// <summary>Every thing stands in the list of each cell from which somebody could look at it: one look, one cell.</summary>
    readonly record struct Near(float X, float Z, float Room, int Id);
    Furniture things; Near[] near = Array.Empty<Near>(); int[] tnext = Array.Empty<int>(); readonly int[] thead = new int[128 * 128]; const float ThingCell = 4, Ahead = 1.1f;
    /// <summary>How far from its middle people keep; 0: they may stand in it (a bus shelter).</summary>
    static float Room(Thing t) => t switch { Thing.Table => 1.15f, Thing.Kiosk => 1.3f, Thing.Bench => 0.8f, Thing.Rack => 0.9f, Thing.Planter => 0.75f, Thing.Shelter or Thing.Towel => 0, > Thing.Covered and < Thing.Fence => MathF.Max(0.35f, Furniture.Wide(t) + 0.15f), _ => 0.4f };
    /// <summary>The thing on the pavement that stands within its room plus more (at most Ahead) of a place, or -1.</summary>
    int Blocks(float x, float z, float more)
    {
        if (things == null) return -1; for (int j = thead[((int)MathF.Floor(x / ThingCell) & 127) + ((int)MathF.Floor(z / ThingCell) & 127) * 128]; j >= 0; j = tnext[j]) { ref readonly var q = ref near[j]; float dx = x - q.X, dz = z - q.Z, r = q.Room + more; if (dx * dx + dz * dz < r * r && things.Alive[q.Id]) return q.Id; }
        return -1;
    }
    /// <summary>A walker sees a table or a bin in its way 2.5 m ahead and passes it on the side with more room: how far from the kerb it walks now. (hx, hz) is its way along the block, (ix, iz) points from the kerb to the houses, fromKerb is its distance from the kerb.</summary>
    float Past(float x, float z, float hx, float hz, float ix, float iz, float fromKerb, float m)
    {
        int j = Blocks(x + hx * 1.4f, z + hz * 1.4f, Ahead); if (j < 0) return m; var q = things.All[j]; float r = Room(q.What) + 0.3f, ahead = (q.X - x) * hx + (q.Z - z) * hz, side = (q.X - x) * ix + (q.Z - z) * iz, at = fromKerb + side; if (ahead < -r || MathF.Abs(m - at) > r) return m; return at > 1.6f ? at - r : at + r;
    }
    /// <summary>Whoever is inside a thing is moved out of it, a hand's breadth at a time.</summary>
    void Beside(int i)
    {
        int j = Blocks(X[i], Z[i], 0); if (j < 0) return; var q = things.All[j]; float dx = X[i] - q.X, dz = Z[i] - q.Z, d = MathF.Sqrt(dx * dx + dz * dz) + 0.01f, k = MathF.Min(0.2f, Room(q.What) - d + 0.01f) / d; X[i] += dx * k; Z[i] += dz * k;
    }

    /// <summary>Something of this length and half width came down from (x, z) along (s, c): who stands or sits under it is knocked flat, at most this many. How many it were.</summary>
    internal int Under(float x, float y, float z, float s, float c, float length, float half, int most)
    {
        int n = 0; for (int i = 0; i < People && n < most; i++)
        {
            float rx = X[i] - x, rz = Z[i] - z; if (rx * rx + rz * rz > (length + 1) * (length + 1) || Air[i] > 0 || down[i] > 0 || Inside[i] != 0 || MathF.Abs(Y[i] - y) > 2 || !food.Alive[PersonFood[i]]) continue; float al = Math.Clamp(rx * s + rz * c, 0, length), px = rx - s * al, pz = rz - c * al; if (px * px + pz * pz > half * half) continue;
            n++; Sits[i] = Stands[i] = false; over[i] = 0; Vx[i] = Vz[i] = 0; down[i] = FallTime + Lies; Do(i, Deed.Fall, 0); For[i] = 0; Fear[i] = MathF.Max(Fear[i], 0.6f);
        }
        return n;
    }
    /// <summary>The bench or table here is gone: nobody sits on air.</summary>
    internal void Upset(float x, float z) { for (int i = 0; i < People; i++) if (Sits[i] && (X[i] - x) * (X[i] - x) + (Z[i] - z) * (Z[i] - z) < 1.6f) { Sits[i] = false; Fear[i] = 1; Do(i, Deed.Run, 0); } }

    float[] heat = Array.Empty<float>();
    /// <summary>How large a car's fuel goes up (web: BOOM in js/destroy.js, car 2.2, van 2.8, bus 4).</summary>
    public const float CarBlast = 2.2f;
    /// <summary>A car in the heat ray goes up in flames: once, then it is a burnt wreck (until it is towed away). The blast throws its neighbours, as every other does.</summary>
    void Scorched(World w, float dt)
    {
        if (heat.Length != Cars) heat = new float[Cars]; if (w.Fights is not { } fights) return;
        foreach (var m in w.Monsters)
        {
            if (!m.Alive || fights[m.Id] is not { } f || !f.Beam.Lit) continue; ref var b = ref f.Beam; float dx = b.ToX - b.X, dy = b.ToY - b.Y, dz = b.ToZ - b.Z, l = dx * dx + dy * dy + dz * dz + 1e-6f; int burst = 0;
            for (int i = 0; i < Cars && burst < 1 /* one a step: a chain, not one bang */; i++)
            {
                if (heat[i] < 0 && Wreck[i] == 0) heat[i] = 0; if (heat[i] < 0 || Wreck[i] == 3 || !food.Alive[CarFood[i]]) continue; float y = Cy[i] + Lift[i] + 0.7f, t = Num.Clamp01(((Cx[i] - b.X) * dx + (y - b.Y) * dy + (Cz[i] - b.Z) * dz) / l), ax = Cx[i] - b.X - dx * t, ay = y - b.Y - dy * t, az = Cz[i] - b.Z - dz * t, near = b.Width + 1.4f;
                if (ax * ax + ay * ay + az * az > near * near || (heat[i] += dt) < 0.10f + 0.12f * Dice(i, 90)) continue;
                heat[i] = -1; burst++; HurtX[i] = 0; HurtZ[i] = 0; Torn[i] = 1.5f; w.Emit(EventKind.Boom, Cx[i], y, Cz[i], CarBlast * MathF.Sqrt(Half(CarKind[i]) / 2.2f), m.Id, CarFood[i]); Burst(Cx[i], Cz[i], 1.7f * CarBlast, 9 * MathF.Pow(CarBlast, 0.4f));   /* here, not by its own event: that one is older than the next step looks */
            }
        }
    }
    /// <summary>What the monsters did in this step: the events since World.Fresh, and bodies that walk into cars too large to eat.</summary>
    void Blows(World w, float dt)
    {
        if (!Follows && CarTold != null) foreach (int i in told) if (food.Alive[CarFood[i]] || Wreck[i] == 3) CarTold(i); told.Clear();   /* what the last step did, each car once */
        for (int k = w.Fresh; k < w.Events.Count; k++)
        {
            var e = w.Events[k]; int car = Cars > 0 ? e.Target - CarFood[0] : -1; if (e.Kind == EventKind.Crush && car >= 0 && car < Cars && Wreck[car] != 3) { if (Follows) continue; Wreck[car] = 3; Pitch[car] = Roll[car] = Lift[car] = 0; lies[car] = 0; Hurt(car); continue; }   // trodden flat, but it stays to be seen
            if (e.Kind == EventKind.Nibble && car >= 0 && car < Cars) { if (!Follows) Bite(w, car, e.Actor); continue; }
            var (reach, power) = e.Kind switch { EventKind.Sweep => (2.6f, 7.5f), EventKind.Land => (1.9f, 4.5f), EventKind.Quake => (1, 7), EventKind.Boom or EventKind.Impact or EventKind.Blast => (1.7f, 9), EventKind.Blow => (1.3f, 3), _ => (0f, 0f) }; if (reach == 0 || e.Size < 0.8f) continue; Burst(e.X, e.Z, reach * e.Size, power * MathF.Pow(MathF.Min(e.Size, 30), 0.4f));
        }
        if (!Follows) Scorched(w, dt);
        if (Follows) return; foreach (var m in w.Monsters) if (m.Alive && m.R >= 0.9f && (w.Tick + m.Id) % 3 == 1) Tread(w, m);
        foreach (var m in w.Monsters)
        {
            if (!m.Alive || m.R < 0.7f || m.Y > m.R + 6) continue; float mx = (m.X - m.PrevX) / dt, mz = (m.Z - m.PrevZ) / dt, v = MathF.Sqrt(mx * mx + mz * mz); if (v < 0.8f || v > 200) continue;
            for (int a = -1; a <= 1; a++) for (int b = -1; b <= 1; b++) for (int i = chead[CarKey(m.X + a * CarCell, m.Z + b * CarCell)]; i >= 0; i = cnext[i])
                    {
                        if (Wreck[i] == 1 && lies[i] < 0.25f || Press[i] > 0.5f /* it is flat enough to step over */ || food.Fit(CarFood[i]) <= m.MaxFood) continue; float dx = Cx[i] - m.X, dz = Cz[i] - m.Z, s = MathF.Sin(Cyaw[i]), c = MathF.Cos(Cyaw[i]), along = Math.Clamp(dx * s + dz * c, -Half(CarKind[i]) + 0.6f, Half(CarKind[i]) - 0.6f); dx -= s * along; dz -= c * along; float d = MathF.Sqrt(dx * dx + dz * dz) + 0.01f; if (d > 0.5f * m.R + 0.95f || dx * mx + dz * mz < 0) continue;
                        float push = v * MathF.Min(1.2f, m.R * m.R / (1.4f * Weight(CarKind[i]))); if (push > 0.6f) Hit(i, dx / d * push, push > 5 ? 1.5f : 0, dz / d * push, push > 2.2f);
                    }
        }
    }

    /// <summary>A place in the world as the car sees it: to its left, ahead.</summary>
    (float, float) Seen(int i, float x, float z) { float dx = x - Cx[i], dz = z - Cz[i], s = MathF.Sin(Cyaw[i]), c = MathF.Cos(Cyaw[i]); return (dx * c - dz * s, dx * s + dz * c); }
    /// <summary>A mouthful is torn out of it on the side of the jaws; the more of it is gone, the larger the hole.</summary>
    void Bite(World w, int i, int by)
    {
        float x = 0, z = Half(CarKind[i]); foreach (var m in w.Monsters) if (m.Id == by) (x, z) = Seen(i, m.X + 0.9f * m.R * MathF.Sin(m.Yaw), m.Z + 0.9f * m.R * MathF.Cos(m.Yaw)); x = Math.Clamp(x, -0.8f, 0.8f); z = Math.Clamp(z, -Half(CarKind[i]) + 0.3f, Half(CarKind[i]) - 0.3f);
        if (Torn[i] <= 0) { HurtX[i] = x; HurtZ[i] = z; } float left = food.Left[CarFood[i]]; Torn[i] = MathF.Max(Torn[i] + 0.1f, Math.Clamp(0.55f + 1.2f * (1 - left), 0.6f, 1.75f)); Dent[i] = (byte)Math.Min(3, Dent[i] + 1); DentAt[i] = MathF.Atan2(x, z); Cv[i] = 0; if (Wreck[i] == 0) { Wreck[i] = 2; lies[i] = 0; } Hurt(i);
    }
    /// <summary>Feet and fists that come down on cars press the roof in where they stand (Body/Outline.cs).</summary>
    void Tread(World w, Monster m)
    {
        float far = 5 * m.R + 7; ReadOnlySpan<Body.Limb> limbs = default; bool posed = false; for (int i = 0; i < Cars; i++)
        {
            if (Wreck[i] is 1 or 3 || Press[i] >= 1 || !food.Alive[CarFood[i]] || MathF.Abs(Cx[i] - m.X) > far || MathF.Abs(Cz[i] - m.Z) > far) continue; if (!posed) { posed = true; limbs = w.Bodies.Of(m, w.Fights?[m.Id]); } float half = Half(CarKind[i]), wide = Wide(CarKind[i]), top = Cy[i] + Tall(CarKind[i]) * (1 - 0.6f * Press[i]);
            foreach (ref readonly var l in limbs)
            {
                float low = MathF.Min(l.A.Y, l.B.Y) - l.R; if (low > top - 0.05f || low < Cy[i] - 2 * l.R || l.Part is Combat.Part.Head or Combat.Part.Tail) continue; for (int k = 0; k < 3; k++)
                {
                    var p = System.Numerics.Vector3.Lerp(l.A, l.B, k / 2f); if (p.Y - l.R > top) continue; var (x, z) = Seen(i, p.X, p.Z); float ex = MathF.Max(0, MathF.Abs(x) - wide), ez = MathF.Max(0, MathF.Abs(z) - half); if (ex * ex + ez * ez > 0.5f * l.R * l.R) continue;
                    float press = Num.Clamp01((m.R - 0.6f) / (2.6f * MathF.Sqrt(Weight(CarKind[i])))); if (press < MathF.Max(0.15f, Press[i] + 0.08f)) break; Press[i] = press; if (Torn[i] <= 0) { HurtX[i] = Math.Clamp(x, -0.8f, 0.8f); HurtZ[i] = Math.Clamp(z, -half + 0.4f, half - 0.4f); }
                    Cv[i] = 0; if (Wreck[i] == 0 && press > 0.3f) { Wreck[i] = 2; lies[i] = 0; } w.Emit(EventKind.Crush, Cx[i], Cy[i], Cz[i], 2.2f, m.Id, -1); Hurt(i); break;
                }
            }
        }
    }
    /// <summary>Online: the host tells how a car was hurt and where it came to lie.</summary>
    public Action<int> CarTold; public bool Follows; readonly System.Collections.Generic.List<int> told = new(); void Hurt(int i) { if (CarTold != null && !told.Contains(i)) told.Add(i); }
    static int Byte(float v, float per) => Math.Clamp((int)MathF.Round(v * per), -127, 127) & 255; static float Back(int v, int at, float per) => (sbyte)(v >> at & 255) / per; static int Turn16(float a) => (int)MathF.Round(a * (65536 / Num.Tau)) & 65535;
    /// <summary>All that a guest must know of a car that was hurt, thrown or towed away, in seven numbers; and taken over by it.</summary>
    public (int, int, int, int, int, int, int) Say(int i) => (Wreck[i] | Dent[i] << 2 | (Left[i] ? 16 : 0) | (cd[i] > 0 ? 32 : 0) | Hole(i) << 8, (int)MathF.Round(Cx[i] * 32), (int)MathF.Round(Cz[i] * 32), Turn16(Cyaw[i]) | Turn16(DentAt[i]) << 16, Turn16(Roll[i]) | Byte(Lift[i], 8) << 16, Byte(wx[i], 5) | Byte(wy[i], 5) << 8 | Byte(wz[i], 5) << 16, Byte(spin[i], 20) | Byte(rolls[i], 16) << 8);
    public void Heed(int i, int a, int x, int z, int turns, int roll, int way, int whirl)
    {
        if ((uint)i >= (uint)Cars) return; Wreck[i] = (byte)(a & 3); Dent[i] = (byte)(a >> 2 & 3); Left[i] = (a & 16) != 0; cd[i] = (sbyte)((a & 32) != 0 ? 1 : -1); int q = a >> 8; HurtX[i] = ((q & 7) - 3.5f) / 3.5f * 0.9f; HurtZ[i] = ((q >> 3 & 15) - 7.5f) * 0.75f; Press[i] = (q >> 7 & 3) / 3f; Torn[i] = (q >> 9 & 7) / 4f;
        float X = Math.Clamp(x / 32f, -9000, 9000), Z = Math.Clamp(z / 32f, -9000, 9000); Cx[i] = X; Cz[i] = Z; Cy[i] = town.Island.HeightAt(X, Z); Cyaw[i] = (turns & 65535) * (Num.Tau / 65536); DentAt[i] = Num.AngDiff(0, (turns >> 16 & 65535) * (Num.Tau / 65536)); Roll[i] = (roll & 65535) * (Num.Tau / 65536); Pitch[i] = 0; Lift[i] = MathF.Max(0, Back(roll, 16, 8)); wx[i] = Back(way, 0, 5); wy[i] = Back(way, 8, 5); wz[i] = Back(way, 16, 5); spin[i] = Back(whirl, 0, 20); rolls[i] = Back(whirl, 8, 16); lies[i] = 0; Cv[i] = 0;
        if (Wreck[i] != 3 && food.Alive[CarFood[i]]) food.Move(CarFood[i], X, Cy[i] + Lift[i], Z, Cyaw[i]);
    }
    /// <summary>The hurt place as the picture takes it (shaders/street/car.gdshader): a whole number, 0 for none.</summary>
    public int Hole(int i) => Press[i] <= 0 && Torn[i] <= 0 ? 0 : Math.Clamp((int)MathF.Round(HurtX[i] / 0.9f * 3.5f + 3.5f), 0, 7) + 8 * Math.Clamp((int)MathF.Round(HurtZ[i] / 0.75f + 7.5f), 0, 15) + 128 * (Press[i] <= 0 ? 0 : Math.Clamp((int)MathF.Round(Press[i] * 3), 1, 3)) + 512 * Math.Clamp((int)MathF.Round(Torn[i] * 4), 0, 7);
    void Burst(float x, float z, float reach, float power)
    {
        if (!Follows) for (int i = 0; i < Cars; i++) { if (Wreck[i] == 3 || !food.Alive[CarFood[i]]) continue; float dx = Cx[i] - x, dz = Cz[i] - z, d = MathF.Sqrt(dx * dx + dz * dz) + 0.1f; if (d > reach + 1.5f) continue; float k = power * (1.15f - 0.75f * MathF.Min(1, d / reach)) / Weight(CarKind[i]); Hit(i, dx / d * k, k * (0.45f + 0.4f * Dice(i, 70)), dz / d * k, true); }
        for (int i = 0; i < People; i++) { if (Air[i] > 0 || Inside[i] == 2 || !food.Alive[PersonFood[i]]) continue; float dx = X[i] - x, dz = Z[i] - z, d = MathF.Sqrt(dx * dx + dz * dz) + 0.1f; if (d > reach) continue; float k = power * (1.2f - 0.7f * d / reach); Vx[i] = dx / d * k; Vz[i] = dz / d * k; py[i] = k * (0.5f + 0.35f * Dice(i, 71)); Air[i] = 0.01f; Inside[i] = 0; thrown++; Sits[i] = Stands[i] = false; over[i] = 0; Do(i, Deed.Fly, 0); Fear[i] = 1; }
    }
    void Hit(int i, float x, float up, float z, bool dent)
    {
        wx[i] = x; wz[i] = z; wy[i] = MathF.Max(up, 0); float a = Num.AngDiff(Cyaw[i], MathF.Atan2(-x, -z)), v = MathF.Sqrt(x * x + z * z) + up; if (dent && Dent[i] < 3) { Dent[i]++; DentAt[i] = a; }
        float side = MathF.Sin(a); if (up > 0.5f) { rolls[i] = side * MathF.Min(6, 0.8f * v) / MathF.Sqrt(Weight(CarKind[i])); spin[i] = (Dice(i, Dent[i] + 80) - 0.5f) * 3.2f; } else { rolls[i] = 0; spin[i] = side * 0.6f * (Dice(i, 81) - 0.5f); } Wreck[i] = 1; lies[i] = 0; Cv[i] = 0; Hurt(i);
    }

    /// <summary>A thrown car flies, bounces, slides and settles on the side that is nearest.</summary>
    void Tumble(World w, int i, float dt)
    {
        lies[i] += dt; if (Wreck[i] == 3) { if (lies[i] > 90) lies[i] = 90; return; }
        if (Wreck[i] == 2)
        {   // after a while, when no monster is near, it is towed away and drives again
            if (Follows || lies[i] < 75) return; foreach (var m in w.Monsters) if (m.Alive && (m.X - Cx[i]) * (m.X - Cx[i]) + (m.Z - Cz[i]) * (m.Z - Cz[i]) < 160 * 160) return; Wreck[i] = Dent[i] = 0; Press[i] = Torn[i] = 0; Left[i] = false; Pitch[i] = Roll[i] = Lift[i] = 0; Put(i); Cyaw[i] = alongX[i] ? cd[i] * MathF.PI / 2 : cd[i] > 0 ? 0 : MathF.PI; food.Move(CarFood[i], Cx[i], Cy[i], Cz[i], Cyaw[i]); Hurt(i); return;
        }
        Cx[i] += wx[i] * dt; Cz[i] += wz[i] * dt; wy[i] -= 12 * dt; Lift[i] += wy[i] * dt; Cyaw[i] += spin[i] * dt; Roll[i] += rolls[i] * dt; float g = town.Island.HeightAt(Cx[i], Cz[i]); Cy[i] = g;
        Wall(ref Cx[i], ref Cz[i], 1.1f, ref wx[i], ref wz[i]);
        if (Lift[i] <= 0) { Lift[i] = 0; if (wy[i] < -2.5f) { wy[i] *= -0.28f; rolls[i] *= 0.6f; if (Dent[i] < 3 && wy[i] > 1.2f) Dent[i]++; } else wy[i] = 0; float slow = MathF.Exp(-2.6f * dt); wx[i] *= slow; wz[i] *= slow; spin[i] *= slow; if (wy[i] == 0) { float rest = MathF.Round(Roll[i] / (MathF.PI / 2)) * (MathF.PI / 2), d = rest - Roll[i]; rolls[i] = 0; Roll[i] += d * MathF.Min(1, dt * 7); if (wx[i] * wx[i] + wz[i] * wz[i] < 0.03f && MathF.Abs(d) < 0.03f) { Roll[i] = rest; Wreck[i] = 2; lies[i] = 0; Hurt(i); } } }
        food.Move(CarFood[i], Cx[i], Cy[i] + Lift[i], Cz[i], Cyaw[i]);
    }
    /// <summary>Houses stop what flies.</summary>
    void Wall(ref float x, ref float z, float r, ref float vx, ref float vz)
    {
        int c = Town.ColAt(x), q = Town.RowAt(z); if (town.At(c, q) != 1) return; float x0 = Town.ColX(c) + Town.Walk - r, x1 = x0 + Town.BlockW - 2 * Town.Walk + 2 * r, z0 = Town.RowZ(q) + Town.Walk - r, z1 = z0 + Town.BlockD - 2 * Town.Walk + 2 * r, a = x - x0, b = x1 - x, e = z - z0, f = z1 - z, m = MathF.Min(MathF.Min(a, b), MathF.Min(e, f)); if (m <= 0) return;
        if (m == a) { x = x0; vx = -0.3f * MathF.Abs(vx); } else if (m == b) { x = x1; vx = 0.3f * MathF.Abs(vx); } else if (m == e) { z = z0; vz = -0.3f * MathF.Abs(vz); } else { z = z1; vz = 0.3f * MathF.Abs(vz); }
    }
    /// <summary>Someone in the air; afterwards he lies for a moment and runs.</summary>
    void Sail(int i, float dt)
    {
        X[i] += Vx[i] * dt; Z[i] += Vz[i] * dt; py[i] -= 9.8f * dt; Air[i] += py[i] * dt; For[i] += dt; Wall(ref X[i], ref Z[i], 0.3f, ref Vx[i], ref Vz[i]); Y[i] = town.Island.HeightAt(X[i], Z[i]); if (Air[i] <= 0) { Air[i] = 0; thrown--; Vx[i] = Vz[i] = 0; Do(i, Deed.Fall, 0); For[i] = FallTime * 0.7f; down[i] = Lies + 1.2f; } food.Move(PersonFood[i], X[i], Y[i] + Air[i], Z[i], Yaw[i]);
    }
}
