using System;

namespace Deepmaw.Core;

public enum Species { Deepmaw, Ferrox, Gormaul, Skritch }

/// <summary>What a player, a computer rival or a guest wants in this step. Rules never read keys.</summary>
public struct Command
{
    /// <summary>Wanted direction in the world, length 0..1.</summary>
    public float MoveX, MoveZ;
    /// <summary>Where the eyes look (yaw 0 = +Z).</summary>
    public float AimYaw, AimPitch;
    public bool Run, Jump, Bite, Sweep, Breath, Guard, Up, Down, Dash, Stomp, Atomic;
}

/// <summary>One kaiju: walking with weight, jumping, wading, eating, growing. Fights (core/Combat), lost parts (core/Body) and minds (core/Ai) build on it.</summary>
public sealed partial class Monster
{
    public int Id; public Species Species; public bool Alive = true, IsPlayer;
    public Command In;
    public float X, Y, Z, Yaw, Vx, Vy, Vz, KnockX, KnockZ;
    public float PrevX, PrevY, PrevZ, PrevYaw, PrevR;
    public float R, Mass, Stomach; public readonly float StartMass; public float PeakR;
    bool slides; public bool Air; public float Depth;              // metres of water above the ground it stands on
    public float Stride, SpeedNow, Heavy, TurnNow;    // for the animation: stride in turns, speed in m/s, 0..1 weight, turning -1..1
    public int Form; public int Eaten; public float GrowthMul = 1, SpeedMul = 1; /* chosen before the match, multiplies the other one, which the modes set anew in every step */ public float Pace = 1;
    public float RootedFor;                           // seconds the feet stay planted (heat ray, tail sweep, being held)
    /// <summary>The way the body faces while the feet go elsewhere: circling, stepping back, aiming (web: guardYaw). NaN: it faces where it walks.</summary>
    public float GuardYaw = float.NaN;
    /// <summary>A person steers it: with the guard up, or away from a blow, it brakes a run twice as hard as a computer's does.</summary>
    public bool Nimble;
    /// <summary>What wounds, a hold or a limp leave of walking and turning (core/Combat sets them every step).</summary>
    public float MoveK = 1, TurnK = 1;
    /// <summary>Written by the fight (core/Combat), also behind Modes.IBrawl: 1 = unhurt, 0 = beaten; seconds left on the ground.</summary>
    /// <summary>In the jaws or fists of another one: bodies do not push it away.</summary>
    public bool Carried;
    public float Health = 1, Downed; /// <summary>Nothing harms, fells or swallows it (core/Play/Cheats.cs).</summary>
    public bool God;
    /// <summary>What it ate unlocks its five powers (core/Sim/Powers.cs).</summary>
    public readonly Powers Powers = new();
    /// <summary>The score of a player's monster (core/Sim/Frenzy.cs); null for the others.</summary>
    public Frenzy Frenzy;
    /// <summary>Where the last foot came down, and how many have: what the ground suffers from it is worked out in core/City/Breaking.cs, Tread.</summary>
    public float TrodX, TrodZ; public int Steps;
    int lastFoot; float turning; /* online: part of the state a guest guesses from */ public float Turning { get => turning; set => turning = value; } readonly int[] near = new int[256];

    public Monster(Species s, float x, float z, float r, float yaw = 0)
    { Species = s; X = PrevX = x; Z = PrevZ = z; Yaw = PrevYaw = yaw; R = PrevR = PeakR = r; Mass = StartMass = Growth.MassOf(r); Form = Growth.Form(r); }

    /// <summary>A computer's monster bites cars apart until they have earned it the dash; for good, it would outgrow every player (duels in godot/test/modes).</summary>
    public bool Gnaws => !IsPlayer && Powers.Level(Power.Dash) == 0;
    public float MaxFood => Growth.EatMax * R;
    /// <summary>The largest thing it ate in the last moment, for the picture: what, where it stood. Meals counts them.</summary>
    public struct Meal { public int Food; public byte Kind; public float X, Y, Z, Yaw, Size, Time; } public Meal Ate; public int Meals;
    public void Noted(in Meal a) { if (Meals > 0 && a.Time - Ate.Time < 0.1f && a.Time >= Ate.Time && a.Size < Ate.Size) return; Ate = a; Meals++; }
    public void Noted(World w, int e) { var f = w.Food; Noted(new Meal { Food = e, Kind = f.Kind[e], X = f.X[e], Y = f.Y[e], Z = f.Z[e], Yaw = f.Yaw[e], Size = f.Size[e], Time = w.Time }); }
    public float Speed { get { float pace = Growth.Speed(R) * Wet; if (R > 120 && R < Ladder.Stages[4].From) pace = Num.Lerp(MathF.Min(pace, GiantPace * R), pace, Afloat); return pace * SpeedMul * MoveK * (In.Run ? 1.35f : 1) * (1 + Num.Lerp(0.18f, -0.12f, Num.Smooth(0.4f, 1.6f, R)) * Num.Clamp01(Sunk / R)) /* a hatchling is quicker under water than on it, as in the web version */; } }
    /// <summary>What water makes of the pace: wading slows a small body more than a big one; whoever swims is no wader (web: swimK in js/swim.js, measured there: 1.4 times its walk at R 8, 1.05 at R 300). A hatchling swims as fast as it walks, from R 0.6 on twice that (docs/PORT_MEASURES.md).</summary>
    public float Wet { get { float wade = 1 - Num.Lerp(0.2f + 0.18f * Growth.Small(R), 0.14f, Num.Smooth(6, 40, R)) * Wade; return Num.Lerp(wade, Num.Lerp(1, 1.08f, Num.Smooth(2, 8, R)), Afloat * Num.Smooth(0.1f, 0.35f, R)); } }
    /// <summary>0 its feet reach the ground .. 1 it swims in deep water; shoaling water slows it down before it finds its feet.</summary>
    float Afloat => Swims ? Num.Smooth(1.1f, 2.4f, Depth / R) : 0;
    bool Swims => Depth > 1.1f * R && Depth < 1e8f /* in space there is no water */;
    /// <summary>A long straight swim gathers way in five seconds, the more the smaller the body (web: cruise in js/farsea.js). Goes by the speed it has now, so a guest's PC guesses the same; a turn, a stop or a bite takes it away.</summary>
    /// <summary>How much of the extra way for the long hauls between towns a swimmer gathers: none where the hunt is for boats close by (chapter 7).</summary>
    public float Haul = 1;
    float Cruise(float sp, float lam, float dt) { if (!Swims || Downed > 0) return sp; float small = Num.Smooth(0.25f, 0.95f, R), top = sp * (1 + (0.25f + 2.6f / (1 + 0.55f * R)) * small + Haul * 2.1f * Num.Smooth(4, 20, R) * (1 - Num.Smooth(30, 150, R)) /* too big for the first island, and the next town is 2 km off */); return SpeedNow < 0.9f * sp ? sp : Math.Clamp(SpeedNow + (top - sp) / (5 * lam), sp, top); }
    /// <summary>Radii a second a giant (above 276 m, up to the end of the continents) walks on dry land at most. The stages' laws give it 2.6 there: with a heavy body's one step a second no leg reaches so far, its feet slid. A swimmer has no feet on the ground and is free of it.</summary>
    public const float GiantPace = 1.75f;
    /// <summary>0 dry, 1 chest deep.</summary>
    public float Wade => Num.Clamp01((Depth - 0.12f * R) / R);
    public float ChestY => Y + 1.35f * R;

    public void Step(World w, float dt)
    {
        PrevX = X; PrevY = Y; PrevZ = Z; PrevYaw = Yaw; PrevR = R; snap = In.Bite && !Air ? 0.3f : MathF.Max(0, snap - dt); Life += dt;
        Move(w, dt); Shove(w); Fell(w); if (!Air) Eat(w); Digest(w, dt); Powers.Step(w, this, dt); Frenzy?.Step(dt);
    }
    /// <summary>Only the body's way through the world: what a guest's PC may guess ahead (core/Net/WorldSim.cs).</summary>
    public void Move(World w, float dt) { Walk(w, dt); Fall(w, dt); }

    /// <summary>From house size up a body cannot turn on the spot: it walks where it faces, and every footfall checks its advance (web: js/monster.js, "weight").</summary>
    void Walk(World w, float dt)
    {
        float ix = In.MoveX, iz = In.MoveZ, il = MathF.Sqrt(ix * ix + iz * iz); if (il > 1) { ix /= il; iz /= il; il = 1; }
        RootedFor = MathF.Max(0, RootedFor - dt); bool rooted = RootedFor > 0; if (rooted) { ix = iz = il = 0; }
        bool want = il > 0.05f; float sp = Speed, hr = MathF.Min(R, 60);
        Heavy = Num.Damp(Heavy, Air || rooted ? 0 : Num.Smooth(2.5f, 9, hr), 6, dt);
        if (il > 0.9f && !Air && float.IsNaN(GuardYaw)) sp = Cruise(sp, 8.5f / (1 + 0.03f * hr), dt);
        float tx = ix * sp, tz = iz * sp, turnMax = Num.Lerp(7, 1.25f, Heavy) / (1 + 0.012f * MathF.Max(0, hr - 9)), hd = 0; bool guard = !float.IsNaN(GuardYaw); turnMax *= TurnK;
        if (guard) hd = Num.AngDiff(Yaw, GuardYaw); else if (want) hd = Num.AngDiff(Yaw, MathF.Atan2(ix, iz));
        if (guard && want) { float back = 0.5f - 0.5f * MathF.Cos(Num.AngDiff(Yaw, MathF.Atan2(ix, iz))); tx *= 1 - 0.3f * back; tz *= 1 - 0.3f * back; }   // backwards it is slower than forwards
        else if (want && Heavy > 0)
        {
            float al = MathF.Max(0, MathF.Cos(hd)), k = il * (0.2f + 0.8f * al * MathF.Sqrt(al));
            tx = Num.Lerp(tx, MathF.Sin(Yaw) * sp * k, Heavy); tz = Num.Lerp(tz, MathF.Cos(Yaw) * sp * k, Heavy);
        }
        float lam = (Air ? 1.2f : want ? 8.5f : 13) / (1 + 0.03f * hr) * (rooted ? 1.6f : guard && want ? Nimble && Vx * tx + Vz * tz < 0 ? 4 : 2 : 1);   // in guard it stands on its toes
        Vx = Num.Damp(Vx, tx, lam, dt); Vz = Num.Damp(Vz, tz, lam, dt); { float drag = Air ? 0.5f : 3.5f / Growth.Inertia(R); /* in the air nothing brakes it */ KnockX = Num.Damp(KnockX, 0, drag, dt); KnockZ = Num.Damp(KnockZ, 0, drag, dt); }
        SpeedNow = MathF.Sqrt(Vx * Vx + Vz * Vz);
        if (want || guard) { float quick = guard ? 0 : 1 - Num.Smooth(0, 0.2f, Heavy), most = MathF.Max(turnMax, 24 * TurnK * quick), t = Math.Clamp(hd * 5, -turnMax, turnMax); /* a small one is round in 0.42 s (web: 0.38, docs/WEB_MEASURES.md; 0.62 before); it gathers way for a moment, or head and tail would jerk */ turning = Num.Damp(turning, Math.Clamp(hd * Num.Lerp(3.4f, 4.8f, quick), -most, most), Num.Lerp(8, 15, quick), dt); t = Num.Lerp(t, turning, guard ? 0 : MathF.Max(Heavy, quick));   // a heavy body gathers way into a turn (web: turnW)
            Yaw = (Yaw + t * dt) % Num.Tau; TurnNow = Num.Damp(TurnNow, Math.Clamp(hd * 0.8f, -1, 1), 6, dt); }
        else { TurnNow = Num.Damp(TurnNow, 0, 6, dt); turning = 0; }

        float gait = 1 - 0.55f * Heavy * MathF.Cos(2 * Stride * Num.Tau) * Num.Clamp01(SpeedNow / MathF.Max(0.01f, 0.45f * sp));
        float nx = X + (Vx * gait + KnockX) * dt, nz = Z + (Vz * gait + KnockZ) * dt;
        Walls(w, ref nx, ref nz);
        foreach (var o in w.Monsters)
        {
            if (o == this || !o.Alive || o.Carried || Carried || w.Mates && IsPlayer && o.IsPlayer) continue; float dx = nx - o.X, dz = nz - o.Z, d = MathF.Sqrt(dx * dx + dz * dz) + 1e-4f, rr = 0.62f * (R * Low(o.R) + o.R * o.Low(R));
            if (d < rr) { float push = (rr - d) * (o.Mass / (o.Mass + Mass)) /* the share first: at 5 million km the product is no number any more */; nx += dx / d * push; nz += dz / d * push; }
        }
        Trunks(w, ref nx, ref nz, dt);
        Bump(w, ref nx, ref nz, dt); w.Isles?.Edge(ref nx, ref nz); X = nx; Z = nz;

        if (Air || SpeedNow < 0.02f * sp) return;
        Stride += SpeedNow * dt / StrideLength; /* js/monster.js: the clock of the steps runs evenly, only the way pulses. With the pulse in both a giant went 17 % too slowly and stepped too seldom */ int foot = (int)MathF.Floor(Stride * 2);
        if (foot != lastFoot)
        {
            lastFoot = foot; if (Depth > 1.25f * R) return; /* a swimmer treads on nothing */ float side = (foot & 1) == 0 ? 0.35f : -0.35f, c = MathF.Cos(Yaw), s = MathF.Sin(Yaw);
            TrodX = X + c * side * R + s * 0.4f * R; TrodZ = Z - s * side * R + c * 0.4f * R; Steps++; w.Emit(EventKind.Step, TrodX, Y, TrodZ, R, Id);
        }
    }
    /// <summary>Seconds it has lived in this match (0 on the PC of a guest).</summary>
    public float Life;
    /// <summary>Does its body go through houses?</summary>
    public bool Breaks(World w) => R >= Breaking.BiteR && Downed <= 0 && w.Breaking != null;
    /// <summary>What stops this body, round its point: walls, or for one that breaks them only what does not break.</summary>
    public void Walls(World w, ref float x, ref float z) { float y0 = Y + 0.35f * Growth.Small(R), y1 = Y + Growth.ModelHeight * R; if (Breaks(w)) w.Obstacles?.Walls(ref x, ref z, 0.5f * R, y0, y1); else w.Obstacles?.Collide(ref x, ref z, 0.5f * R, y0, y1); }
    /// <summary>From this share of its Fit on a body runs a tree or a lamp over: 1 / 3 as in the web version (2.4 mouths of 1.25 R); with a dash or a blow from a little less.</summary>
    public const float Topple = 1 / 3f, Rammed = 0.8f / 3;
    static bool Falls(Food f, int e) => !f.Felled[e] && (FoodKind)f.Kind[e] is FoodKind.Tree or FoodKind.Lamp && !f.Felled[e];
    bool Fells(Food f, int e) => Falls(f, e) && R >= (Dashing ? Rammed : Topple) * f.Fit(e);
    /// <summary>Faster than it can run: a dash, or thrown.</summary>
    bool Dashing => (Vx + KnockX) * (Vx + KnockX) + (Vz + KnockZ) * (Vz + KnockZ) > 2.1f * Speed * Speed;
    /// <summary>Trunks and rocks that are too much for this body push it out. Changes nothing but the body, so a guest's PC may guess it ahead.</summary>
    void Bump(World w, ref float nx, ref float nz, float dt)
    {
        var f = w.Food; float r = 0.5f * R; int n = f.Blocking(nx, nz, r, MaxFood, near); if (n == 0) return; float mx = nx - X, mz = nz - Z, way = MathF.Sqrt(mx * mx + mz * mz), most = 1.5f * way + 4 * R * dt;   // no jerk for a body that comes down on a rock
        for (int k = 0; k < n; k++)
        {
            int e = near[k]; if (Fells(f, e) || Y > f.Top(e) || Y + Growth.ModelHeight * R < f.Y[e]) continue;
            float dx = nx - f.X[e], dz = nz - f.Z[e], d = MathF.Sqrt(dx * dx + dz * dz), deep = r + f.Solid(e) - d; if (deep <= 0) continue; if (d < 1e-3f) { dx = MathF.Sin(Yaw + 0.5f); dz = MathF.Cos(Yaw + 0.5f); d = 1; }
            dx /= d; dz /= d; float side = mz * dx - mx * dz, on = -(mx * dx + mz * dz); deep = MathF.Min(deep, most); nx += dx * deep; nz += dz * deep;
            if (on > 0.97f * way) { float s = (side < 0 ? 0.3f : -0.3f) * on; nx += dz * s; nz -= dx * s; }   // met head on it slips past to one side instead of standing there
        }
    }
    /// <summary>A tree or lamp too big to eat goes over when the body is large enough for it, away from the body and the way the body goes; under a smaller one it shakes. Only where the match is worked out: guests hear of it (core/Net/WorldSim.cs).</summary>
    void Fell(World w)
    {
        var f = w.Food; int n = f.Blocking(X, Z, 0.56f * R, MaxFood, near); float vx = Vx + KnockX, vz = Vz + KnockZ, v = MathF.Sqrt(vx * vx + vz * vz) + 1e-4f;
        for (int k = 0; k < n; k++)
        {
            int e = near[k]; if (Y > f.Top(e) || Y + Growth.ModelHeight * R < f.Y[e]) continue; float dx = f.X[e] - X, dz = f.Z[e] - Z, d = MathF.Sqrt(dx * dx + dz * dz) + 1e-4f;
            if (Fells(f, e)) Over(w, e, vx / v + 0.6f * dx / d, vz / v + 0.6f * dz / d, Id);
            else if (Falls(f, e) && w.Time > shookAt + 0.7f && (dx * In.MoveX + dz * In.MoveZ) / d > 0.3f && R > 0.1f * f.Fit(e)) { shookAt = w.Time; w.Emit(EventKind.Shake, f.X[e], f.Y[e], f.Z[e], f.Size[e], Id, e); }
        }
        if (R < 1.4f /* the largest bush is a mouthful */ && !Air && v > 0.1f * R) Brush(w, vx / v, vz / v);
    }
    /// <summary>Bushes stop nobody. One too large for the mouth tips over from the size at which a tree does, and what lies is eaten in bites; a larger one sways as the body pushes through (web: knocked over up to 1.05 of the hero's height, swallowed up to 0.42).</summary>
    void Brush(World w, float vx, float vz)
    {
        var f = w.Food; int n = f.Near(X, Z, 0.5f * R, near, 0.2f);
        for (int k = 0; k < n; k++)
        {
            int e = near[k]; if (!Falls(f, e) || f.Solid(e) > 0 || f.Fit(e) <= MaxFood || MathF.Abs(f.Y[e] - Y) > 2 * R) continue; float dx = f.X[e] - X, dz = f.Z[e] - Z, d = MathF.Sqrt(dx * dx + dz * dz) + 1e-4f; if (d > 0.5f * R + 0.6f * f.Size[e] || (dx * vx + dz * vz) / d < 0.2f) continue;
            if (Fells(f, e)) Over(w, e, vx + 0.4f * dx / d, vz + 0.4f * dz / d, Id); else if (w.Time > shookAt + 0.7f) { shookAt = w.Time; w.Emit(EventKind.Shake, f.X[e], f.Y[e], f.Z[e], f.Size[e], Id, e); }
        }
    }
    float shookAt = -9;
    static void Over(World w, int e, float x, float z, int by) { var f = w.Food; f.Fell(e, MathF.Atan2(x, z)); w.Emit(EventKind.Fell, f.X[e], f.Y[e], f.Z[e], f.Size[e], by, e); }
    /// <summary>A blow from (x, z): trees and lamps within reach go over, away from it, if one of size r can do that; others shake. low: height of the blow, a treetop below it is passed over.</summary>
    public static void Blow(World w, float x, float y, float z, float reach, float r, int by)
    {
        var f = w.Food; Span<int> found = stackalloc int[96]; int n = f.Blocking(x, z, reach, Growth.EatMax * r, found);
        for (int k = 0; k < n; k++) { int e = found[k]; if (!Falls(f, e) || y > f.Top(e) + 0.5f * r) continue; float dx = f.X[e] - x, dz = f.Z[e] - z, d = MathF.Sqrt(dx * dx + dz * dz) + 1e-3f; if (r >= Rammed * f.Fit(e)) Over(w, e, dx / d + 1e-3f, dz / d, by); else w.Emit(EventKind.Shake, f.X[e], f.Y[e], f.Z[e], f.Size[e], by, e); }
    }
    /// <summary>How far behind X, Z (where the jaws bite) the trunk stands, in R, measured on the drawn models.</summary>
    public float Behind => (Species switch { Species.Deepmaw => 1.26f, Species.Ferrox => 0.26f, Species.Gormaul => 1.19f, _ => 2.04f }) * R;
    const float TrunkR = 0.6f;
    /// <summary>What is left of the circle round the jaws for somebody much smaller: it runs in under the head. FERROX stands on that place with its legs, the ape has its fists there.</summary>
    float Low(float other) => Num.Lerp(1, Species switch { Species.Deepmaw => 0.25f, Species.Ferrox => 0.9f, Species.Gormaul => 0.55f, _ => 0.7f }, Num.Smooth(1.3f, 2, R / other));
    /// <summary>The trunks push as well, so that nobody stands inside another one's back; softly, because a turn can swing one into the other.</summary>
    void Trunks(World w, ref float nx, ref float nz, float dt)
    {
        if (Downed > 0) return; float s = MathF.Sin(Yaw), c = MathF.Cos(Yaw), k = 1 - MathF.Exp(-30 * dt);
        foreach (var o in w.Monsters)
        {
            if (o == this || !o.Alive || o.Carried || Carried || w.Mates && IsPlayer && o.IsPlayer) continue; float far = Behind + o.Behind + 2 * (R + o.R); if ((nx - o.X) * (nx - o.X) + (nz - o.Z) * (nz - o.Z) > far * far || MathF.Abs(o.Y - Y) > 1.5f * MathF.Max(R, o.R)) continue;
            float os = MathF.Sin(o.Yaw), oc = MathF.Cos(o.Yaw), share = k * (o.Mass / (o.Mass + Mass));
            for (int q = 1; q < 4; q++)   /* its trunk against my jaws, my trunk against its jaws, trunk against trunk */
            {
                float mine = (q & 2) != 0 ? Behind : 0, its = (q & 1) != 0 ? o.Behind : 0, dx = nx - s * mine - (o.X - os * its), dz = nz - c * mine - (o.Z - oc * its), rr = (mine > 0 ? TrunkR : 0.62f * Low(o.R)) * R + (its > 0 ? TrunkR : 0.62f * o.Low(R)) * o.R, d = MathF.Sqrt(dx * dx + dz * dz) + 1e-4f;
                if (d < rr) { float push = (rr - d) * share; nx += dx / d * push; nz += dz / d * push; }
            }
        }
    }
    /// <summary>From a point to the nearest place of the body, anywhere between jaws and trunk: what a bite or a tail reaches first. from: share of the way back from the jaws below which it does not look (a small one goes in under the head).</summary>
    public void Toward(float x, float z, out float dx, out float dz, float from = 0)
    {
        float s = MathF.Sin(Yaw), c = MathF.Cos(Yaw), t = Math.Clamp((X - x) * s + (Z - z) * c, from * Behind, Behind); dx = X - s * t - x; dz = Z - c * t - z;
    }
    /// <summary>The most steps a second at a full walk, the web version's (js/monster.js, a.stride: 7.5 radians a second).</summary>
    public const float StepsMost = 2.39f, StepsHeavy = 1.05f;   // small, and heavy: 7.5 and 3.3 radians a second
    /// <summary>Metres covered by one full stride (two steps).
    /// The web version's (js/monster.js a.stride, js/kaijuAnim.js "cadence"), which the owner calls perfect: 2.4 steps a second at R 1, 2.0 at R 1.5, 1.2 at R 4, 1.1 at R 12, 0.8 at R 50. At half its pace the steps are shorter. The two on two legs step quicker at a walk while they are smaller than R 8: 3.1 a second at R 1, 1.4 at R 4 (DEEPMAW), 3.4 and 1.5 (FERROX); with the longer step they hung in the air for a sixth to a third of it.</summary>
    public float StrideLength => MathF.Min((In.Run ? Species == Species.Deepmaw ? 4.75f : Species == Species.Ferrox ? 4.8f : 6.6f : Species == Species.Ferrox ? 3.8f : Species == Species.Deepmaw ? Num.Lerp(3.9f, 4.2f, Num.Clamp01((R - 0.4f) / 0.6f)) /* a walk on two legs has always a foot on the ground: no step longer than the legs reach, only a run flies. From R 8 up the steps are shorter than this anyway (BodyChecks) */ : 5.3f) * R /* a quick little one steps more often, not farther (web: lock in js/kaijuAnim.js): at R 0.3 3.6 steps a second instead of 2.4 */, MathF.Max(Num.Tau * (Num.Lerp(1.5f, 0.44f, Heavy) + 0.2f / MathF.Max(1.1f, R)) / (2 - Heavy) * R, 2 * Speed / (Num.Lerp(StepsMost, StepsHeavy, Heavy) * (In.Run ? 1.25f : 1)))) * (0.5f + 0.5f * Num.Clamp01(SpeedNow / MathF.Max(0.01f, Speed)));

    /// <summary>How hard it comes down, 0..2. A giant's speeds are all large, so for him the height he fell counts, in his own size: a leap is 2, a step down the shelf or off a swallowed island next to nothing.</summary>
    float Hard { get { float fell = Vy * Vy / (2 * Growth.Gravity(R) * R); return MathF.Min(2, Num.Lerp(-Vy / 10, 2.3f * fell * fell, Num.Smooth(6, 40, R))); } }
    /// <summary>Beyond the Earth: no ground, no water, no weight.</summary>
    public bool Space { get; private set; }
    /// <summary>In space nobody falls, dives or leaps: dive held sinks it a little under the plane where the planets go, jump held lifts it above, and let go it drifts back.</summary>
    void Drift(World w, float dt)
    {
        float ball = w.Isles?.Skies?.Surface(X, Z) ?? -1e30f, to = RootedFor > 0 || Downed > 0 ? 0 : In.Down ? -FloatMost * R : In.Jump ? FloatMost * R : 0, pace = 0.8f * Growth.Speed(R), v = Math.Clamp(1.6f * (MathF.Max(to, ball) - Y), -pace, pace); Vy = Num.Damp(Vy, v, 4, dt); Y += Vy * dt; Air = false; Burst = Sunk = 0; Depth = 1.3f * R; /* the pose of a swimmer */
    }
    public const float FloatMost = 3;
    void Fall(World w, float dt)
    {
        float g = w.Island.HeightAt(X, Z); if (Space = g < -1e9f) { Drift(w, dt); return; } float roof = (Breaks(w) ? w.Obstacles?.FloorOver(X, Z, Y + 0.3f * R, Y + 0.05f * R) : w.Obstacles?.FloorAt(X, Z, Y + 0.3f * R, 0.4f * R)) ?? float.NaN; if (!float.IsNaN(roof)) g = MathF.Max(g, roof);
        float sea = g < 3 ? w.Sea.Under(X, Z, R, w.Time) : Island.Sea; Depth = MathF.Max(0, sea - g); float top = sea - 1.25f * R, floor = MathF.Max(g, top); bool deep = Depth > 1.27f * R; Sunk = 0;   // a swimmer floats with its head out of the water
        if (!Air && deep && (In.Down && RootedFor <= 0 && Downed <= 0 || Y < top - 0.25f * R || MathF.Abs(Vy) > 0.3f * R)) { Dive(w, top, g, dt); if (!Air) Sunk = MathF.Max(0, top - Y); return; }
        if (In.Jump && !Air && RootedFor <= 0) { Vy = Leap; Air = true; slides = false; w.Emit(EventKind.Jump, X, Y, Z, R, Id); }
        if (Air || Y > floor + 0.15f * Growth.Small(R) + 0.1f * R)
        {
            if (!Air) slides = R > 100 && Depth > 0.1f * R; Air = true; Vy -= Growth.Gravity(R) * dt; if (slides && deep) Vy = MathF.Max(Vy, -MathF.Sqrt(0.6f * Growth.Gravity(R) * R)); /* a giant who walks down a drop of the sea bed is let down by the water: he does not fall into it */ Y += Vy * dt;
            if (Y <= floor) { Y = floor; Air = false; Burst = 0; w.Emit(Depth > 0.3f * R ? EventKind.Splash : EventKind.Land, X, Y, Z, R * Hard, Id); if (deep) { if (Vy < -1.2f * Leap) crash = -Vy / Leap; Vy *= 0.3f; } else Vy = 0; }   // into deep water it plunges a little
        }
        else { Y = Num.Damp(Y, floor, Y < floor ? 22 : 30, dt); Vy = 0; }
    }

    /// <summary>Seconds a snap still reaches farther (the bite key).</summary>
    float snap;
    /// <summary>How far from the middle of the body Takes can say yes, without the size of the thing.</summary>
    public float Wide => MathF.Max((1.35f * R + 0.5f * Growth.Small(R)) * (snap > 0 ? 1.4f : 1) + 0.375f * R, 1.05f * R + 0.08f * Growth.Small(R));
    /// <summary>Whether head and hands reach a thing of this size there. A small one takes what is near it, as in the web version (js/monster.js, eatEntities: a full circle of 1.35 R and half a metre): all round, so nobody has to aim; the bite key reaches farther in front.
    /// From R 8 to 24 this gives way to where the head gets by turning: 1.25 R ahead, 1.15 R beside, nothing behind (the web's giants take 1.65 R all round). torn: flesh and rubble have to be fetched with the jaws (that SKRITCH steals flesh is its trait). share: a guest online guesses its meals a little closer (core/Net/WorldSim.cs).</summary>
    public bool Takes(float x, float z, float size, float share = 1, bool torn = false)
    {
        float s = MathF.Sin(Yaw), c = MathF.Cos(Yaw), dx = x - X, dz = z - Z, jx = dx - s * 0.45f * R, jz = dz - c * 0.45f * R, jaw = 0.6f * share * (0.95f * R + 0.12f * Growth.Small(R)) + size; if (jx * jx + jz * jz < jaw * jaw) return true; if (torn) return false;
        float small = 1 - Num.Smooth(8, 24, R), d = MathF.Sqrt(dx * dx + dz * dz), front = d < 1e-4f ? 1 : (dx * s + dz * c) / d, round = Num.Smooth(-0.7f, 0.35f, front);   // the whole reach up to 70 degrees to either side
        float far = (1.35f * R + 0.5f * Growth.Small(R)) * Num.Lerp(1, snap > 0 ? 1.4f : 1, round) + MathF.Min(0.5f * size, 0.375f * R), big = (1.15f + 0.1f * MathF.Max(0, front)) * R * Num.Smooth(-0.6f, -0.15f, front) + MathF.Min(0.5f * size, 0.375f * R);
        return d < Num.Lerp(big, far, small) * share;
    }
    /// <summary>It takes nothing (a film runs): with the wide reach of a small one, whoever walked past in a closing scene was swallowed, after the chapter's sums were made.</summary>
    public bool Fasts;
    /// <summary>Below this nobody swallows a person whole, only in bites (web, walked through the town: none eaten at R 1, 23 a minute at R 2).</summary>
    public const float Swallows = 2;
    /// <summary>Whether it goes down in one piece.</summary>
    public bool Whole(Food f, int e, float fit) => Mouth.Of((FoodKind)f.Kind[e], fit, false, false, R) == Goes.Whole;
    /// <summary>What fits the mouth and lies in front or under it is eaten; what is far too small is crushed.</summary>
    void Eat(World w)
    {
        if (Fasts) return;
        float s = MathF.Sin(Yaw), c = MathF.Cos(Yaw), mx = X + s * 0.45f * R, mz = Z + c * 0.45f * R;
        Biting = MathF.Max(0, Biting - World.Dt); int chew = -1; float most = 1e9f, rest = chewAt - w.Time;
        int n = w.Food.Near(X, Z, Wide, near, 0.01f * R);
        for (int k = 0; k < n; k++)
        {
            int e = near[k]; float size = w.Food.Size[e], fit = w.Food.Fit(e); var goes = Mouth.Of((FoodKind)w.Food.Kind[e], fit, w.Food.Soft(e), Gnaws && w.Food.Vehicle(e), R); bool whole = goes == Goes.Whole;
            if (goes == Goes.No || goes == Goes.Key && Biting <= 0 || MathF.Abs(w.Food.Y[e] - Y) > (w.Food.Kind[e] == (byte)Skies.OrbFood ? Skies.Pull : 2) * R + size) continue;
            if (!Takes(w.Food.X[e], w.Food.Z[e], size, 1, whole ? w.Food.Kind[e] == (byte)FoodKind.Debris : Biting <= 0)) continue;   // what goes down in bites has to be before the jaws, unless the player bites
            if (!whole) { if (rest >= 0) continue; float ex = w.Food.X[e] - mx, ez = w.Food.Z[e] - mz, d = ex * ex + ez * ez; if (d < most) { most = d; chew = e; } continue; }
            bool crumb = fit < Growth.EatMin * R /* by the web's measure, like all that is eaten: by Size, half of it, people were trodden flat from R 11 on instead of R 28 */; float left = w.Food.Left[e];
            w.Emit(crumb ? EventKind.Crush : EventKind.Eat, w.Food.X[e], w.Food.Y[e], w.Food.Z[e], size, Id, e);
            if (!crumb) { Gain(left * w.Food.Mass[e] * Growth.EarlyBonus(R), Growth.LateBonus(R)); Eaten++; Noted(w, e); Powers.Ate((FoodKind)w.Food.Kind[e]); }
            w.Food.Remove(e);
        }
        if (chew >= 0) Chew(w, chew);
    }
    /// <summary>Seconds left of a bite that hit no monster: the jaws are open for what stands before them (Brawl).</summary>
    public float Biting; float chewAt = -9;
    /// <summary>One bite out of a thing too large for the mouth: at most two thirds, at least a sixth of it. A person is held meanwhile; a tree with most of its crown gone goes over.</summary>
    void Chew(World w, int e)
    {
        var f = w.Food; float k = MaxFood / f.Fit(e), part = MathF.Min(f.Left[e], Math.Clamp(k * k, 0.17f, 0.67f)); if (f.Left[e] - part < 0.08f) part = f.Left[e]; chewAt = w.Time + 0.3f * Growth.Inertia(R); Biting = 0;
        Gain(part * f.Mass[e] * Growth.EarlyBonus(R), Growth.LateBonus(R)); f.Left[e] -= part; f.Held[e] = chewAt + 0.25f; if (f.Left[e] > 0) { w.Emit(EventKind.Nibble, f.X[e], f.Y[e], f.Z[e], f.Size[e], Id, e); if (f.Left[e] < 0.45f && Falls(f, e)) Over(w, e, f.X[e] - X, f.Z[e] - Z, Id); return; }
        w.Emit(EventKind.Eat, f.X[e], f.Y[e], f.Z[e], f.Size[e], Id, e); Eaten++; Noted(w, e); Powers.Ate((FoodKind)f.Kind[e]); f.Remove(e);
    }
    /// <summary>Flesh torn off: it gets smaller, but never smaller than it began.</summary>
    public void Lose(float mass) { Mass = MathF.Max(MathF.Min(Mass, StartMass), Mass - mass); R = Growth.RadiusOf(Mass); }
    /// <summary>All it has eaten so far, houses and monsters as well.</summary>
    public double Devoured;
    /// <param name="filling">how much more of it goes into growth; the score does not count that</param>
    public void Gain(float mass, float filling = 1) { Devoured += mass; Frenzy?.Ate(mass * GrowthMul / Mass, mass); Stomach = MathF.Min(Stomach + mass * GrowthMul * Pace * filling, Mass * (Growth.StomachMax - 1)); }

    void Digest(World w, float dt)
    {
        float dm = MathF.Min(Stomach * (1 - MathF.Exp(-3.2f * dt)), Mass * Growth.RateCap(R) * GrowthMul * Pace * dt); if (dm <= 0) return;
        Stomach -= dm; Mass += dm; R = Growth.RadiusOf(Mass); PeakR = MathF.Max(PeakR, R);
        int f = Growth.Form(PeakR); if (f != Form) { Form = f; w.Emit(EventKind.Grow, X, Y, Z, R, Id); }
    }
}
