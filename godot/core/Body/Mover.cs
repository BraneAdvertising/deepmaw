using System;
using System.Numerics;

namespace Deepmaw.Core.Body;

/// <summary>Turns what the rules say of a monster (place, speed, weight, stride) into a pose of its bones. Pure numbers, no garbage; one per monster on screen.
/// Order: feet decide where they stand, the hips go where the legs allow it, the trunk leans on the hips, the legs reach for the feet, tail and neck follow late.</summary>
public sealed partial class Mover
{
    const float Rad = MathF.PI / 180;
    public readonly Rig Rig; public readonly Pose Pose; public readonly Carriage C; public readonly Species Species; public readonly Foot[] Feet = new Foot[4];
    /// <summary>Where the model stands: its point on the ground under the hips, in the world.</summary>
    public Vector3 Root; public float Yaw, Scale;
    /// <summary>A foot has come down in this picture (bit per limb), for dust and prints.</summary>
    public int Landed; /// <summary>How often each foot has come down.</summary>
    public readonly int[] Falls = new int[4];

    float early, ticks; bool went; float brakes, paceWas, time, soft = 1, px, py, pz, vx, vz, omega, phase, walk, duty = 0.6f, run, effort, breath, idle, offX, offZ, heading, middle, centre; bool fresh = true, wasAir;
    Spring dip, hipY, baseY, pitch, squash, lean, tilt, neckX, neckY, danglerX, danglerZ, lookX, lookY; float lookToX, lookToY, struggle; int lookAt = -1; static readonly float[] slots = { 2.7f, 3, 4, 4.9f }; readonly float[] tailY, tailYv, tailX, tailXv; readonly Rng rng;
    readonly bool four; readonly float legReach, lowReach, stampReach; float low1, stamp; float lockUp; bool hung; IGround world;

    /// <summary>Nobody has asked for a while: the next picture stands where the monster is, without a leap there.</summary>
    public void Afresh() => fresh = true;

    public Mover(Rig rig, Species s, uint seed = 1)
    {
        Rig = rig; Species = s; C = Carriage.Of[(int)s]; Pose = new Pose(rig); rng = new Rng(seed * 7919 + 13); int n = rig.Tail.Length; tailY = new float[n]; tailYv = new float[n]; tailX = new float[n]; tailXv = new float[n];
        four = rig.Limbs[2].Walks; { float at = 0; int k = 0; foreach (var l in rig.Limbs) if (l.Walks) { at += l.Home.Z; k++; } centre = at / k; middle = 0.9f * MathF.Max(0, rig.Behind - centre); }
        legReach = 9; float more = 9, most = 9; foreach (var l in rig.Limbs) if (l.Walks) { float drop = rig.At[l.Upper].Y - l.Home.Y - 0.1f, off = l.Home.Z - rig.At[l.Upper].Z; l.Span = 2 * (MathF.Sqrt(MathF.Max(0.04f, l.Length * l.Length * 0.97f - drop * drop)) - (l.Fore ? 0.5f * MathF.Abs(off) : 0)) + (l.Fore ? 0.05f : 0.18f); legReach = MathF.Min(legReach, l.Span); float Lowered(float by) => l.Fore ? l.Span : 2 * MathF.Sqrt(MathF.Max(0.04f, l.Length * l.Length * 0.97f - (drop - by * rig.Rest[rig.Hips].Y) * (drop - by * rig.Rest[rig.Hips].Y))) + 0.18f; more = MathF.Min(more, Lowered(C.Low)); most = MathF.Min(most, Lowered(C.Stamp)); } lowReach = more; stampReach = most; hipY.X = rig.Rest[rig.Hips].Y;
    }

    /// <summary>One picture. The place is that of the monster between two steps of the rules.</summary>
    public void Update(Monster m, IGround ground, float x, float y, float z, float yaw, float r, float dt, Combat.Fighter fight = null)
    {
        dt = Math.Clamp(dt, 1e-4f, 0.1f); time += dt; Landed = 0; float size = Math.Clamp(r, 0.7f, 60); soft = MathF.Sqrt(1.4f / MathF.Max(1.4f, size));
        float hs = MathF.Sin(yaw), hc = MathF.Cos(yaw); Acts(m, fight, r, dt); yaw += spin; float s = MathF.Sin(yaw), c = MathF.Cos(yaw); bool jump = fresh || MathF.Abs(r / Scale - 1) > 0.2f || MathF.Abs(x - px) + MathF.Abs(z - pz) + MathF.Abs(y - py) > (3 + 20 * dt) * r;
        float ax = 0, az = 0, ay = 0, turned = 0;
        if (jump) { vx = m.Vx / r; vz = m.Vz / r; omega = 0; }
        else
        {
            float nx = (x - px) / (dt * r), nz = (z - pz) / (dt * r); turned = Num.AngDiff(Yaw, yaw); ax = Math.Clamp(nx - vx, -4, 4); az = Math.Clamp(nz - vz, -4, 4);
            vx = nx; vz = nz; omega = Num.Damp(omega, Math.Clamp(turned / dt, -9, 9), 10, dt);
        }
        px = x; py = y; pz = z; Yaw = yaw; Scale = r; { float now = MathF.Sqrt(m.Vx * m.Vx + m.Vz * m.Vz) / r; bool stops = !jump && m.In.MoveX * m.In.MoveX + m.In.MoveZ * m.In.MoveZ < 0.01f; brakes = Num.Damp(brakes, stops && now > 0.01f ? Motion.Footing.Braking(paceWas, now, dt) : 0, stops ? 40 : 60, dt); if (stops && now <= 0.01f) brakes = MathF.Max(brakes, 1); paceWas = now; }
        float pace = MathF.Max(0.3f, m.Speed / r), vm = MathF.Sqrt(m.Vx * m.Vx + m.Vz * m.Vz) / r, amp = Num.Clamp01(vm / pace); bool walking = !m.Air && amp > 0.08f;
        Float(m, fight, vm, r, dt); walking &= Swim < 0.7f; walk = Num.Damp(walk, m.Air ? 0 : amp * (1 - Swim), 8, dt); idle = walking || m.Air ? 0 : idle + dt;
        effort = Num.Damp(effort, m.In.Run && walking ? 1 : 0.35f * walk, walk > 0.5f ? 0.5f : 0.12f, dt);

        // ---- the clock of the steps is that of the rules (Monster.Stride), so that sound and dust fall together with the feet
        float stride = m.StrideLength / r, rate = vm / stride; if (jump) phase = m.Stride;
        /* a start: one foot stands under the body, the other goes at once with half a step (the clock of the rules may stand anywhere: a foot that had to wait for it was left far behind, and the body sat down to it) */
        if (walking && !went && !jump && walk < 0.15f && MathF.Abs(omega) < 1.2f) { float lift = duty + 0.25f * (1 - duty) - 0.5f, to = MathF.Floor(2 * (m.Stride - lift) + 0.5f) / 2 + lift; early = to - m.Stride; phase = to; } went = walking; airFor = m.Air ? airFor + dt : 0; airOn = Num.Damp(airOn, m.Air ? 1 : 0, 12 * MathF.Max(0.4f, soft), dt); walkFor2 = m.Air ? walkFor2 : walking ? 1 : 0; walkFor = walking ? walkFor + dt : 0; if (walking) { early = Num.Damp(early, 0, 0.5f * rate, dt); float pays = Math.Clamp(owes, -0.3f * rate * dt, 0.3f * rate * dt); early += pays; owes -= pays; } else early = owes = 0;
        float before = phase; phase += rate * dt; phase += (m.Stride + early - phase) * (1 - MathF.Exp(-12 * dt)); ticks = MathF.Max(0, phase - before) / dt; float w = phase * Num.Tau;
        low1 = Num.Damp(low1, steps && walking && !m.In.Run ? 1 - (C.AheadLow > 0 ? Num.Smooth(0.6f, 0.95f, m.Heavy) : Num.Smooth(0.2f, 0.7f, m.Heavy)) : 0, 4, dt); /* a walk, and small */ stamp = Num.Damp(stamp, C.Stamp > 0 && steps && walking && m.In.Run ? Num.Smooth(1.75f, 1.92f, 0.5f * stride) * (C.Machine ? 1 : 1 - Num.Smooth(5, 8, r)) /* flesh runs like that only while it is small */ : 0, 4, dt); /* the machine runs low where its steps are longer than its legs reach upright */ float most = Num.Lerp(0.27f, four ? 0.36f : 0.5f, Num.Clamp01(m.Heavy * 3)); float reach1 = Num.Lerp(Num.Lerp(Num.Lerp(C.Stand, C.StandLow - (C.Machine ? 0.04f * (1 - Num.Smooth(0.4f, 1, r)) : 0) /* a hatchling goes 8.6 R a second: its body lags, and the leg behind would be pulled along */, low1), C.StandHeavy, Num.Smooth(0.5f, 1, m.Heavy)), 0.97f - (C.Machine ? 0 : 0.03f * (1 - Num.Smooth(0.4f, 1, r))), stamp) * (1 - 0.2f * gallop) * Num.Lerp(Num.Lerp(legReach, lowReach, low1), stampReach, stamp) / stride; most = MathF.Min(most, Num.Lerp(MathF.Max(0.15f, 0.97f * reach1), 1, four ? 0 : Num.Smooth(0.6f, 0.9f, m.Heavy)));   /* a stride longer than the legs: it leaves the ground, or the feet would slide */ duty = Num.Damp(duty, Math.Clamp(reach1 * (1 - 0.1f * MathF.Abs(MathF.Tan(pitch.X))), most, 0.6f - 0.06f * m.Heavy), 9, dt); run = Num.Damp(run, walking ? (1 - Num.Smooth(0.4f, 0.5f, duty)) * (four ? 1 - Num.Clamp01(m.Heavy * 3) : 1) : 0, walking ? 12 : 9, dt); if (run < 0.01f) run = 0;

        if (!walking) quickly = true; else if (walkFor > 0.5f && !m.In.Run) quickly = false; /* it set off at a run */
        gallop = four ? Num.Damp(gallop, !walking ? 0 : Species == Species.Gormaul ? m.In.Run || vm * r > 1.2f * Growth.Speed(m.R) * m.SpeedMul ? 1 : 0 : m.In.Run ? (1 - Num.Smooth(2.5f, 6, m.R)) * Num.Smooth(0.55f, 0.85f, vm * r / MathF.Max(0.01f, m.Speed)) : 0 /* a small rat that runs bounds; it walks with a foot on the ground, and so does a giant one */, Bare || Species != Species.Gormaul ? 2.5f : quickly ? 5 : 0.8f /* out of a walk the order of the feet changes slowly, over some strides; from standing it begins with it */, dt) : 0; if (gallop < 0.01f) gallop = 0;

        // ---- the rules turn a monster about its jaws; to the eye it turns about its feet and is back over its point a moment later (the rules stay as they are: a real shift changed who wins fights)
        if (jump) { offX = offZ = 0; heading = yaw - spin; } float was = heading; heading = yaw - spin; offX += middle * (MathF.Sin(heading) - MathF.Sin(was)); offZ += middle * (MathF.Cos(heading) - MathF.Cos(was));
        float home = MathF.Exp(-(fight != null && fight.Attack != Combat.Attack.None ? 9 : 1.6f) * dt), far = MathF.Sqrt(offX * offX + offZ * offZ); offX *= home; offZ *= home; if (far > 1.1f) { offX *= 1.1f / far; offZ *= 1.1f / far; }

        // ---- the ground under the body: height and slope along it
        float hx = x - hs * Rig.Behind * r + offX * r, hz = z - hc * Rig.Behind * r + offZ * r, g0 = ground.HeightAt(hx, hz, y), reach = 0.7f * r, ga = ground.HeightAt(hx + s * reach, hz + c * reach, y), gb = ground.HeightAt(hx - s * reach, hz - c * reach, y);
        float slope = Math.Clamp((ga - gb) / (2 * reach), -0.8f, 0.8f), under = (g0 + ga + gb) / 3; bool swims = m.Depth > 1.24f * r; if (m.Air || swims || hung) { under = y; slope = 0; } else under = MathF.Max(under, m.Depth > 0 ? y - 0.6f * r : under); if (Swim > 0) under = Num.Lerp(under, Afloat(m, y, r), Swim);
        /* followed by a spring, and ahead of time: a hill is climbed without falling behind, a kerb without a snap */
        float climb = slope * (vx * s + vz * c) * r, br = 17 * MathF.Max(0.55f, soft); if (jump || m.Air) baseY = new Spring { X = under }; else baseY.Step(under + 2 * climb / br, br, 1, dt); if (jump) pitch = default; pitch.Step(m.Air ? 0 : MathF.Atan(slope) * (four ? 0.95f : 0.55f) * (1 - Swim) /* a swimmer does not lie along the bed */, 11 * MathF.Max(0.45f, soft), 1, dt);
        Aims = m.In.Bite || m.In.Sweep || m.In.Breath || fight is { Busy: true } or { RayTime: > 0 } || act.AimHead > 0;
        {   /* a giant turns about the foot that carries it: when that leg would not reach any more, the body goes over to it a little, instead of dragging it along */
            float heft1 = Bare || jump || fresh || m.Air || Swim > 0.05f || lying > 0 || jaws >= 0 || act.Grip > 0 || Aims ? 0 : r > 90 ? 0 : Num.Smooth(3, 5, r); turned1 = heft1 > 0 && MathF.Abs(omega) > 0.15f ? 1.2f : turned1 - dt; float toX = 0, toZ = 0, much = 0;
            if (heft1 > 0 && turned1 > 0) for (int i = 0; i < 4; i++) { var l = Rig.Limbs[i]; if (!l.Walks || !Feet[i].Down || short1[i] <= 0.002f) continue; var up = ToWorld(Pose.P[l.Upper]); float ex = Feet[i].At.X - up.X, ez = Feet[i].At.Z - up.Z, e = MathF.Sqrt(ex * ex + ez * ez); if (e < 1e-4f) continue; float g = MathF.Min(short1[i], 0.3f) * 4f / e; toX += ex * g; toZ += ez * g; much += short1[i]; }
            if (much > 0) { pivX += toX * dt * 60 * 0.12f; pivZ += toZ * dt * 60 * 0.12f; float e = MathF.Sqrt(pivX * pivX + pivZ * pivZ); float mostly = 0.75f * (1 - Num.Smooth(60, 90, r)); /* the rules pose this body only every few steps and their lean is not quite the one on the screen: at R 100 houses broke 0.06 R beside the skin */ if (e > mostly) { pivX *= mostly / e; pivZ *= mostly / e; } } else { float gone = Aims ? 24 : heft1 <= 0 ? 6 : 1f; pivX = Num.Damp(pivX, 0, gone, dt); pivZ = Num.Damp(pivZ, 0, gone, dt); } if (fresh) pivX = pivZ = 0;
        }
        if (fresh) leanX = leanZ = default; { float quick = Aims ? 20 : 12; leanX.Step(pivX, quick, 1, dt); leanZ.Step(pivZ, quick, 1, dt); } if (MathF.Abs(leanX.X) + MathF.Abs(leanZ.X) > 0.01f) { float ax1 = x + leanX.X * r, az1 = z + leanZ.X * r, bx1 = ax1, bz1 = az1; ground.Keep(ref bx1, ref bz1); /* not into a house front; between two houses it could be pushed anywhere: then it stays at its place */ if (bx1 != ax1 || bz1 != az1) { float nx = (bx1 - x) / r, nz = (bz1 - z) / r, tx1 = bx1, tz1 = bz1; ground.Keep(ref tx1, ref tz1); bool good = nx * nx + nz * nz < leanX.X * leanX.X + leanZ.X * leanZ.X && MathF.Abs(tx1 - bx1) + MathF.Abs(tz1 - bz1) < 0.02f * r; leanX = new Spring { X = good ? nx : 0 }; leanZ = new Spring { X = good ? nz : 0 }; pivX = leanX.X; pivZ = leanZ.X; } } hx += (grabX + leanX.X) * r; hz += (grabZ + leanZ.X) * r; Root = new Vector3(hx, baseY.X, hz); if (wasAir && !m.Air) { ay = 2.5f; if (C.Machine) squash.V -= 2 * (1 - mass); } wasAir = m.Air;

        // ---- blows to the masses: speeding up, stopping, landing, footfalls
        float af = ax * s + az * c, al = ax * c - az * s; mass = Bare || m.Depth > 0 ? 0 : Num.Smooth(2.5f, 9, r) * (1 - Num.Clamp01(MathF.Max(2 * wading, Swim))); /* a giant stops, lands and treads with more weight behind it: deeper, and by its slow springs longer */ if (mass > 0 && brakes > 0.5f && af < 0 && !four) squash.V += 0.04f * C.Stiff * mass * af; else if (mass > 0 && brakes > 0.5f && af < 0) squash.V += 0.24f * mass * af; ay *= 1 + 0.5f * mass; lean.V -= (af > 0 ? 0.2f : 0.34f + 0.16f * mass) * af; tilt.V += 0.2f * al; neckX.V -= (af > 0 ? 0.16f : 0.34f + 0.16f * mass) * af - 0.6f * ay; neckY.V -= 0.02f * omega * dt * 60; danglerX.V -= 0.8f * af; danglerZ.V += 0.8f * al - 0.3f * turned * 6; squash.V -= 1.4f * ay;
        { float o = SagRate(r); if (fresh || jump) sag = sagHips = sagChest = default; sag.Step(0, o, 0.38f, dt); sagHips.Step(0, o, 0.38f, dt); sagChest.Step(0, 0.9f * o, 0.38f, dt); }
        thud = ay; hung = dined && eatenAt > 0.1f || fight is { Holder: >= 0 } && y > g0 + 0.25f * r && m.Depth <= 0; /* lifted off the ground by the jaws of another */ Step(m, ground, jump, walking, w, stride, rate, s, c, r, dt);
        float k = C.Stiff * soft; squash.Step(0, 1.4f * k, C.Damping, dt); lean.Step(0, k, C.Damping, dt); tilt.Step(Bare ? -Math.Clamp(0.05f * vm * omega, -0.1f, 0.1f) : -Math.Clamp(0.07f * vm * omega, -0.24f, 0.24f), k, 0.5f, dt); neckX.Step(0, 1.3f * k, C.Damping, dt); neckY.Step(0, 1.1f * k, 0.5f, dt); danglerX.Step(0, 8 * soft, 0.16f, dt); danglerZ.Step(0, 8 * soft, 0.16f, dt);
        Mimic(m, fight, r, dt); Play(m, fight, walking, dt); Stand(m, fight, dt); struggle = Num.Damp(struggle, fight != null && (fight.Busy || fight.Holder >= 0) ? 1 : 0, 12, dt); Trunk(m, w, dt); Tumble(m, fight, r); OpenUp(); Breathe(m, ground, y, r, dt); Give(dt); if (jaws >= 0) Bite(r, dt); else if (act.Grip > 0) MouthTo(ToModel(aim), act.Grip * (1 - lying)); MouthToPaws(); if (act.AimHead > 0) HeadAlong(aimYaw, aimPitch, act.AimHead * (1 - lying)); world = ground; Legs(m, s, c, r, dt); world = null; hasAim = false; Serve(r, dt); Follow(m, w, turned, af, al, ground, s, c, r, dt); Settle(r, dt); Bed(dt); Bulges(fight, dt); Sink(r, dt); fresh = false;
    }

    /// <summary>Where in the stride a limb is: the left hind foot lands at 0, the right at 0.5. On four legs each fore foot lands a quarter of a stride after the hind foot of its side, as elephants go: at every moment a foot is on the ground, though each stands for less than half of the stride. (Crosswise, as it was, the short legs had to stand far longer than they reach, and the chest sank to the ground.)</summary>
    static readonly float[] apes = { 0, 0.12f, 0.5f, 0.62f }, rats = { 0, 0.06f, 0.46f, 0.53f }; float[] rushes => Species == Species.Skritch ? rats : apes; float gallop;
    /// <summary>GORMAUL in a run gallops as gorillas do: both hind feet, one shortly after the other, then both fists. The clock is the one of the walk: no step more than before.</summary>
    float Offset(int i) { float at = i switch { 0 => 0, 1 => 0.5f, 2 => 0.75f, _ => 0.25f }, to = rushes[i] - at; return at + gallop * (to - MathF.Round(to)); }

    void Step(Monster m, IGround ground, bool jump, bool walking, float w, float stride, float rate, float s, float c, float r, float dt)
    {
        float heft = Num.Smooth(2.5f, 9, r); /* by size alone: m.Heavy is 0 in the air and just after */ float shoved = Num.Smooth(0.4f, 1.6f, MathF.Sqrt(m.KnockX * m.KnockX + m.KnockZ * m.KnockZ) / r); /* 0..1: thrown off its balance it catches itself with quick steps */ float cycle = 1 / MathF.Max(0.02f, rate), brisk = MathF.Min(cycle, m.StrideLength / MathF.Max(0.01f, m.Speed)), ahead = wasSweeping ? omega : Math.Clamp(omega, -2.5f, 2.5f); bool whirls = four && m.Heavy < 0.05f && MathF.Abs(omega) > 3; /* a small one on four legs spins round in half a second: quick little steps */ int inAir = 0; float worst = 0; int late = -1;
        /* one act has just passed into another: a turn, a start, another gait, a landing; for about one stride after it the feet may leave the clock. A steady walk never needs it */
        float most4 = Species == Species.Skritch && !Bare ? 0.8f : 0.3f; /* from here on one on four legs is a giant and steps only by the clock; the rat turns like a small one up to R 7 */ float late4 = four && !Bare ? 0.8f : 0.3f; /* and up to there a leg that is out of reach may step before its time, in a turn */
        if (!walking || MathF.Abs(omega) > 0.3f) straight = !walking; /* it sets off without a turn */
        if (MathF.Abs(omega) > 0.3f && !(four && heft > late4 && !m.In.Run) /* the giants on four legs turn well by their own steps */ || m.In.Run != ranWas || wasUp && !m.Air ) upset = Math.Clamp(1.1f * brisk, 0.5f, 2.5f); else if (four && gallop is > 0.03f and < 0.97f) upset = MathF.Max(upset, 0.2f); else if (walking && walkFor < 0.2f && r < (straight ? 5 : 4)) upset = MathF.Max(upset, (straight ? four ? 0.9f : 3 : 0.5f) * brisk); /* straight ahead: until the feet have found the clock again, two or three steps */ else upset -= dt; if (Bare) upset = 0; /* the shape the rules measure by keeps to the clock */ ranWas = m.In.Run; wasUp = m.Air && airFor > 0.12f;
        if (m.Air && !airWas && !jump && !hung && Swim < 0.1f && m.Depth <= 0.05f * r && m.Vy > 0.8f * springs0(r)) { sprungFor = dt; springY = baseY.X - m.Vy * dt; springTime = Num.Lerp(0.17f, 0.36f, Num.Smooth(2.5f, 20, r)); for (int i = 0; i < 4; i++) springs[i] = Rig.Limbs[i].Walks && Feet[i].Down; } else if (sprungFor < 9) sprungFor += dt; airWas = m.Air;
        for (int i = 0; i < 4; i++) if (Rig.Limbs[i].Walks && Feet[i].Air > 0) inAir++;
        for (int i = 0; i < 4; i++)
        {
            var l = Rig.Limbs[i]; if (!l.Walks) continue; ref var f = ref Feet[i]; var home = Home(l, s, c, r); rollWas[i] = f.Roll;
            if (springs[i]) { if (jump || !m.Air || hung || Swim > 0.3f || sprungFor > 1.2f * springTime) springs[i] = false; else { f.Roll = MathF.Max(f.Roll, l.Fore ? 0 : 0.9f * Num.Smooth(0.35f, 0.9f, sprungFor / springTime)); f.Since += dt; continue; } }   /* it pushes off: this foot stays where it stands until the leg is stretched */
            if (jump || m.Air || hung || Swim > 0.7f)
            {
                f = new Foot { At = home, From = home, To = home, Yaw = Yaw, ToYaw = Yaw, FromYaw = Yaw };
                if (m.Air && !hung && !jump && Swim < 0.3f && walkFor2 > 0)   /* a leap out of a run: the legs keep the clock, so that they come down as if they had never left the ground, one ahead of the other */
                {
                    float d1 = MathF.Max(0.2f, this.duty), at1 = phase + Offset(i); at1 -= MathF.Floor(at1); float ways = stride * (at1 < d1 ? C.Ahead * d1 - at1 : (at1 - d1) / (1 - d1) * d1 - (1 - C.Ahead) * d1), most1 = 0.45f * l.Span; ways = Math.Clamp(ways, -0.3f * most1, most1) * r; float vm1 = MathF.Max(1e-4f, MathF.Sqrt(m.Vx * m.Vx + m.Vz * m.Vz)); f.At.X += m.Vx / vm1 * ways; f.At.Z += m.Vz / vm1 * ways; f.From = f.To = f.At;
                }
                Slope(ref f, ground, r); continue;
            }
            float duty = l.Fore ? this.duty * Num.Lerp(C.ForeStand, C.ForeLow, low1 * low1) : this.duty, u = phase + Offset(i); u -= MathF.Floor(u); bool free = run > 0 || gallop > 0.3f || Feet[i ^ 1].Down || four && walking && (Feet[i ^ 2].Down || Feet[i ^ 3].Down);   // of a pair only one is in the air, unless it runs or the other pair carries it
            if (f.Down)
            {
                if (Rolls) f.At.Y = Height(ground, f.At.X, f.At.Z, r); f.Since += dt;
                if (brakes > 0.5f && !four && heft < 0.3f && short1[i] > 0.004f && f.Roll > 1 && Feet[i ^ 1].Air > 0.4f) { inAir++; Lift(ref f, 0.35f * brisk); short1[i] = 0; continue; }   /* a small one stops out of a long step: this leg is stretched on the tip of its toes and the other foot is nearly down: it lets go instead of being dragged */
                if (short1[i] > Num.Lerp(0.05f, 0.03f, heft) && f.Since > (four && heft > late4 ? (!Bare && gallop is > 0.03f and < 0.97f ? 0.15f : 0.4f) * brisk : whirls && !Bare ? 0.01f : 0.06f) && upset > 0 && walking && brakes < 0.5f && !(Feet[i ^ 1].Down && Feet[i ^ 1].Since > f.Since) /* of two that stand the one that has stood longer */ && (heft < (four ? most4 : 0.3f) || (four ? inAir < (gallop > 0.3f ? 3 : 2) : Feet[i ^ 1].Down && Feet[i ^ 1].Since > 0.03f * brisk))) { inAir++; Lift(ref f, 0.3f * brisk); short1[i] = 0; if (m.In.Run && !four && !Bare) upset = MathF.Max(upset, 0.8f * brisk); /* and the feet are off the clock for one more stride */ continue; }   /* its leg cannot reach it any more (a sharp turn, a change of gait): it steps, whatever the clock says, instead of being dragged */ float dx = home.X - f.At.X, dz = home.Z - f.At.Z, off = MathF.Sqrt(dx * dx + dz * dz) / r + 0.5f * MathF.Abs(Num.AngDiff(f.Yaw, Yaw));
                if (!walking && !Bare && heft < 0.3f && upset > 0 && short1[i] > 0.05f && f.Since > 0.06f && inAir < (four ? 2 : 1)) { inAir++; Lift(ref f, 0.3f * brisk); short1[i] = 0; continue; }   /* it has stopped, and this leg cannot reach its foot: it steps up to the body at once */
                if (walking)
                {
                    if (u >= duty && u < duty + 0.6f * (1 - duty)) { if (free && !(straight && walkFor < 2 * brisk && !Bare && r < 5 && f.Since < 0.3f * brisk && (home.X - f.At.X) * m.Vx + (home.Z - f.At.Z) * m.Vz < 0) /* at a start: it has only just come down in front, the other one goes */ && (run > 0 || MathF.Abs(omega) < 0.3f || f.Since > 0.42f * brisk)) { inAir++; Lift(ref f, (1 - u) * cycle); f.Share = 1 - u; Vary(ref f, m, i); } }
                    else if (off > (whirls ? 0.2f : four && MathF.Abs(omega) > 0.3f ? 0.3f : 0.5f * l.Span + (four ? 0.12f : 0.3f)) && (Feet[i ^ 1].Down || whirls) && inAir < (whirls || four && i < 2 && off > 0.5f ? 3 : four ? 2 : 1) && f.Since > (whirls ? 0 :four ? Num.Lerp(0.3f, 0.6f, Num.Clamp01(3 * m.Heavy)) : 0.1f) * brisk * (1 - 0.8f * shoved) * (four && off > 0.45f && MathF.Abs(omega) > 0.2f ? r < 20 ? 0.5f : r < 100 ? 1 : 0.8f : 1) /* on four legs in a tight circle a foot far behind goes sooner; tried by size against StepChecks and the slow steps of giants in BodyChecks */) { inAir++; if (!whirls && u > 0.4f * duty && u < duty && MathF.Abs(omega) < 0.3f && shoved < 0.1f) { Lift(ref f, (1 - u) * cycle); f.Share = 1 - u; Vary(ref f, m, i); } /* its turn is next anyway: this is that step, begun sooner; it would be lifted twice in a row */ else Lift(ref f, (whirls ? 0.2f : 0.32f) * brisk); }   // out of its reach (a sharp turn, a push): it steps before its time instead of being dragged
                }
                else if (off * (four && i < 2 ? 1.6f : 1) > worst && Feet[i ^ 1].Down) { worst = off * (four && i < 2 ? 1.6f : 1); /* the hind legs carry it and reach less far: they go first */ late = i; } if (wasSweeping) f.Yaw += Num.AngDiff(f.Yaw, Yaw) * (1 - MathF.Exp(-10 * dt));   // in a sweep it turns on the ball of its foot
                else if (!l.Fore)   /* the body has turned far over a standing foot: the foot turns after it on its ball, instead of being dragged by the leg */
                {
                    float twist = Num.AngDiff(f.Yaw, Yaw), much = MathF.Abs(twist) - 0.2f; if (much > 0) { float to = f.Yaw + MathF.Sign(twist) * much * (1 - MathF.Exp(-14 * dt)), s0 = MathF.Sin(f.Yaw), c0 = MathF.Cos(f.Yaw), s1 = MathF.Sin(to), c1 = MathF.Cos(to), bx = l.Ball.X * r, bz = l.Ball.Z * r; f.At.X += bx * c0 + bz * s0 - bx * c1 - bz * s1; f.At.Z += -bx * s0 + bz * c0 + bx * s1 - bz * c1; f.Yaw = to; }
                }
                float held = f.Roll; float taut = brakes > 0.5f && f.Down && dx * s + dz * c > 0 ? Vector3.Distance(Pose.P[l.Upper], ToModel(f.At) + new Vector3(0, l.Home.Y, 0)) / l.Length : 0; /* how far the leg would have to stretch for a flat foot */ float v = walking ? u / duty : 0, own = walking ? f.Since / MathF.Max(0.05f, duty * cycle) : 0; /* a foot that came down out of time (a sharp turn) rolls by its own time, not by the clock of the steps: it would snap up at once */ f.Roll = walking && f.Down ? Rad * walk * (C.HeelOff * Num.Smooth(0.5f, 1, v) * Num.Smooth(0.2f, 0.55f, own) - C.ToesUp * (1 - Num.Smooth(0, 0.16f, MathF.Max(v, own)))) : Num.Damp(f.Roll, 0, 12, dt); f.Lift = 0; if (l.Fore) f.Roll = 0;
                if (steps && f.Down) { var k = StepAt(0.5f * MathF.Max(0, MathF.Min(1, v)), m.Heavy, l.Fore); if (walking) { f.Roll = walk * (k.heel > 0 ? k.heel * Num.Smooth(0.2f, 0.55f, own) : k.heel * (1 - Num.Smooth(0, 0.16f, own))); f.Curl = walk * k.toes; } else f.Curl = Num.Damp(f.Curl, 0, 12, dt); f.Side = 0; }
                if (taut > 0.93f && f.Down) f.Roll = MathF.Max(f.Roll, taut > 0.975f ? MathF.Min(held + 5 * dt, 1.05f) : held); /* it stops, and this foot is still far behind: its heel stays up until it steps, or the leg would drag it along */
            }
            if (!f.Down)
            {
                /* in the walk a foot flies by the clock of the steps, which goes unevenly under a heavy body; at a start, when that clock hardly moves, no slower than at full pace */
                float hadRoll = f.Roll, hadLift = f.Lift, pace = walking && f.Share > 0 && MathF.Abs(omega) < 0.3f ? MathF.Max(ticks, walkFor < 0.8f * brisk || walk < 0.7f && m.In.MoveX == 0 && m.In.MoveZ == 0 ? 0.8f / brisk : 0) / f.Share : 1 / MathF.Max(0.05f, (walking || !Bare) && f.Share > 0 && heft < (Bare ? 0.3f : 0.85f) ? MathF.Min(f.SwingTime, (four && !Bare ? 1.1f : 1.5f) * brisk * f.Share) : f.SwingTime); /* a start in a turn: its time was reckoned when the clock hardly moved, and the foot hung in the air for a second */ if (upset > 0 && heft > 0.3f && (four ? inAir > 1 : true) && short1[i ^ 1] + (four ? short1[i ^ 2] + short1[i ^ 3] : 0) > 0.02f) pace *= 2.4f; /* another one waits for it to carry the body */
                if (!four && heft < 0.3f && upset > 0 && walking && !m.In.Run && Feet[i ^ 1].Down) { ref var o = ref Feet[i ^ 1]; var ol = Rig.Limbs[i ^ 1]; var under = Home(ol, s, c, r); float hx = m.Vx + omega * (under.Z - Root.Z), hz = m.Vz - omega * (under.X - Root.X), vm1 = MathF.Max(0.1f * r, MathF.Sqrt(hx * hx + hz * hz)), behind = ((under.X - o.At.X) * hx + (under.Z - o.At.Z) * hz) / vm1, last = MathF.Max(0.02f, 0.5f * ol.Span - 0.3f - behind / r) * r / vm1; pace = MathF.Max(pace, MathF.Min((1 - f.Air) / last, 6f / brisk)); }   /* it is down before the other leg has run out of reach: after a sharp turn the two do not stand as the clock of the steps thinks */
                 f.Air += dt * pace; float left = MathF.Max(0, 1 - f.Air) / MathF.Max(0.2f, pace), stand = walking ? Num.Lerp(C.AheadLow > 0 ? Num.Lerp(C.Ahead, C.AheadLow, low1) : C.Ahead, 0.46f, stamp) * duty * cycle * (1 + 0.07f * f.Vary) : 0, t = left + MathF.Min(stand, 1.2f);
                /* it comes down where the body will be when half its standing time is over */
                float wide = Bare || heft < 0.3f ? 0.5f : 0.8f; /* a giant that turns takes larger steps round, not quicker ones */ float turn = Math.Clamp(ahead * t, whirls ? -0.75f : -wide, whirls ? 0.75f : wide), cs = MathF.Cos(turn), sn = MathF.Sin(turn), cx = Root.X + s * centre * r, cz = Root.Z + c * centre * r, ox = home.X - cx, oz = home.Z - cz, tx = cx + ox * cs + oz * sn, tz = cz - ox * sn + oz * cs; float goes = Motion.Footing.Coasts(brakes, t); var to = new Vector3(tx + m.Vx * goes, 0, tz + m.Vz * goes); /* where the body will be then; one that brakes comes no farther than its stop: the hands of a stopping ape landed as far ahead as at full speed, out of its reach */
                float fx = to.X - home.X, fz = to.Z - home.Z, far = MathF.Sqrt(fx * fx + fz * fz), lim = 0.56f * l.Span * r + (Motion.Footing.Coasts(brakes, left) * MathF.Sqrt(m.Vx * m.Vx + m.Vz * m.Vz)); if (far > lim) { to.X = home.X + fx * lim / far; to.Z = home.Z + fz * lim / far; }
                to.Y = Height(ground, to.X, to.Z, r);
                {   /* not into the corner under a step nor against its wall: a little further from it */
                    float d = 0.16f * r, toe = l.Fore ? d : MathF.Max(d, l.Ball.Z * r + 0.04f * r) /* as far as the ball of the foot */, before = Height(ground, to.X - s * d, to.Z - c * d, r) - to.Y, near = Height(ground, to.X + s * d, to.Z + c * d, r) - to.Y, after = Height(ground, to.X + s * toe, to.Z + c * toe, r) - to.Y, shift = before > 0.11f * r && before > after ? 0.9f * d : near > 0.11f * r ? -0.9f * d : after - near > 0.08f * r ? -(toe - d) : 0;
                    if (shift != 0) { to.X += s * shift; to.Z += c * shift; to.Y = Height(ground, to.X, to.Z, r); }
                }
                f.To = f.Air < 0.35f || walking || brakes > 0.5f && f.Air < 0.8f ? Vector3.Lerp(f.To, to, 1 - MathF.Exp(-18 * dt)) : f.To; f.To.Y = to.Y; f.ToYaw = Yaw + turn;
                if (f.Air >= 1) { f.Air = 0; Falls[i]++; if (walking && upset > 0 && !Bare && !four && !l.Fore && m.In.Run) { float off1 = u > 0.5f ? 1 - u : -u; owes = 0.7f * off1; } /* it came down out of time: the clock goes by the foot, not the foot by the clock */ f.Since = 0; f.Lift = 0; f.At = f.To; f.At.Y = Height(ground, f.At.X, f.At.Z, r); f.Yaw = f.ToYaw; Slope(ref f, ground, r); Landed |= 1 << i; if (walking && !Bare && heft > 0) { float o = SagRate(r) * heft * walk, side = l.Left ? 1 : -1; if (l.Fore) { sagChest.V += (Species == Species.Skritch ? 0.04f : 0.10f) * o * side; sag.V -= (Species == Species.Skritch ? 0.005f : 0.02f) * o; } else { sag.V -= (Species switch { Species.Gormaul => 0.06f, Species.Skritch => 0.02f, Species.Ferrox => 0.006f, _ => 0.11f }) * o; tailKick += new Vector2(0.4f * heft * walk, 0.45f * heft * walk * side); sagHips.V += (C.Machine ? 0.025f : Species == Species.Skritch ? 0.04f : 0.085f) * o * side; } } /* a giant settles onto the leg that has just come down: it goes on sinking a moment, and the hip that nothing holds drops */ if (walking) { squash.V -= (0.06f + 0.22f * m.Heavy) * walk * C.Thud; if (!l.Fore) neckX.V += 0.14f * mass * walk * soft * 6; /* and the head nods after the tread */ } else squash.V -= 0.12f * m.Heavy; }
                else
                {
                    float q = f.Air, e = Num.Smooth(0.02f, 0.97f, q), way = new Vector2(f.To.X - f.From.X, f.To.Z - f.From.Z).Length() / r, size = MathF.Min(1, 0.35f + way); f.At = Vector3.Lerp(f.From, f.To, e); f.Yaw = f.FromYaw + Num.AngDiff(f.FromYaw, f.ToYaw) * e;
                    float gh = Height(ground, f.At.X, f.At.Z, r), line = f.From.Y + (f.To.Y - f.From.Y) * e, over = MathF.Max(0, MathF.Max(f.To.Y, gh) - line); f.At.Y = line; f.Lift = size * (C.Lift + 0.08f * run + 0.14f * wading) * MathF.Sin(MathF.PI * MathF.Pow(q, 0.8f)) + over / r * MathF.Sin(MathF.PI * MathF.Pow(q, 0.6f));
                    if (f.At.Y + f.Lift * r < gh) f.Lift = (gh - f.At.Y) / r; f.Roll = l.Fore ? 0 : Rad * size * (C.HeelOff * (1 - Num.Smooth(0, 0.45f, q)) - C.ToesUp * Num.Smooth(0.55f, 0.95f, q));
                    if (steps && walking && f.Share > 0)
                    {
                        var k = StepAt(0.5f + 0.5f * q, m.Heavy, l.Fore); e = k.way; f.At = Vector3.Lerp(f.From, f.To, e); f.Yaw = f.FromYaw + Num.AngDiff(f.FromYaw, f.ToYaw) * e; gh = Height(ground, f.At.X, f.At.Z, r); line = f.From.Y + (f.To.Y - f.From.Y) * e; f.At.Y = line;
                        f.Lift = size * (C.Lift * (1 - C.Skim * low1) + 0.08f * run * (1 - C.Skim * low1) + 0.14f * wading) * (1 + 0.14f * f.Vary2) * k.height; { var next = Vector3.Lerp(f.From, f.To, MathF.Min(1, e + 0.25f / MathF.Max(0.5f, way))); float rise = MathF.Max(gh, Height(ground, next.X, next.Z, r)) - line; if (rise > 0) f.Lift += rise / r * Num.Smooth(0, 0.2f, q) * (1 - Num.Smooth(0.85f, 1, q)); } /* over what lies just ahead of it, not over the whole climb while it still hangs behind */ if (f.At.Y + f.Lift * r < gh) f.Lift = (gh - f.At.Y) / r; f.Roll = size * k.heel; f.Curl = size * k.toes; f.Side = size * k.side * (1 + 0.3f * f.Vary);
                    } else if (steps) { float gone = MathF.Exp(-dt * 5 / MathF.Max(0.04f, (1 - q) / MathF.Max(0.2f, pace))); f.Side *= gone; f.Curl *= gone; f.Roll = Num.Damp(hadRoll, f.Roll, 14, dt); f.Lift = MathF.Max(f.Lift, Num.Damp(hadLift, f.Lift, 14, dt)); } /* the walk ended in the middle of this step: what its clip had added is gone by the time it lands */
                }
            }
        }
        { float most1 = 16 * MathF.Max(0.45f, soft) * dt; if (!jump) for (int i = 0; i < 4; i++) if (Rig.Limbs[i].Walks && (!Feet[i].Down || i < 2 && upset > 0 && MathF.Abs(Feet[i].Roll - rollWas[i]) > 0.35f)) Feet[i].Roll = Math.Clamp(Feet[i].Roll, rollWas[i] - most1, rollWas[i] + most1); } /* no heel snaps up or down: a foot that left out of time had none of the roll its step begins with */
        /* its jaws have hold and the body went after them: the hind feet hop after it, both at once if need be, or it would lie stretched out on its belly */
        if (gripped && jaws >= 0 && !m.Air && Swim < 0.3f) for (int i = 0; i < 2; i++) { ref var f = ref Feet[i]; if (!f.Down) continue; var home = Home(Rig.Limbs[i], s, c, r); float dx = home.X - f.At.X, dz = home.Z - f.At.Z; if (dx * dx + dz * dz > 0.14f * r * r) { Lift(ref f, Num.Lerp(0.13f, 0.4f, Num.Clamp01(m.Heavy + 0.4f * (1 - soft)))); inAir++; if (late == i) late = -1; } }
        /* standing or turning on the spot: the foot that is furthest from its place steps, one after the other (those on four legs may move two) */
        float limit = MathF.Abs(omega) > 0.25f ? 0.2f : idle > 1.2f ? 0.08f : 0.16f;
        if (!walking && !m.Air && late >= 0 && worst > limit && inAir < (four ? 2 : 1) && (wasSweeping || shoved > 0.3f || Feet[late].Since > (MathF.Abs(omega) > 0.25f ? 0.6f * brisk : 0.1f)))   /* never quicker steps than in the walk */ Lift(ref Feet[late], wasSweeping ? Math.Clamp(1.1f / MathF.Max(1, MathF.Abs(omega)), 0.1f, 0.5f) : (1 - 0.45f * shoved) * Num.Lerp(0.26f, 0.62f, Num.Clamp01(m.Heavy + 0.4f * (1 - soft))));
    }
    void Vary(ref Foot f, Monster m, int i) { if (!steps) return; int n = (int)MathF.Floor(phase + Offset(i)) * 4 + i; f.Vary = Chance(n, m.Id + 11); f.Vary2 = Chance(n, m.Id + 17); }
    static void Lift(ref Foot f, float seconds) { f.Air = 1e-4f; f.SwingTime = Math.Clamp(seconds, 0.08f, 2.5f); f.Share = 0; f.From = f.At; f.To = f.At; f.FromYaw = f.Yaw; f.ToYaw = f.Yaw; }
    Vector3 Home(Rig.Limb l, float s, float c, float r) { float lx = l.Home.X * r, lz = l.Home.Z * r; if (brace > 0.01f && !l.Fore) { /* braced against the pull: one foot ahead, the other far back, both wider */ float b = brace * r; lx += (l.Left ? 0.09f : -0.09f) * b; lz += (l.Left ? 0.14f : -0.2f) * braceWay * b; } float X = Root.X + lx * c + lz * s, Z = Root.Z - lx * s + lz * c; return new Vector3(X, Root.Y, Z); }
    /// <summary>The ground turns under the body like a ball (a giant on the Earth): a standing foot goes up and down with it.</summary>
    public bool Rolls;
    /// <summary>What a foot may stand on: the ground, but never far above or below the body (a wall, a cliff, deep water).</summary>
    float Height(IGround g, float x, float z, float r) => Math.Clamp(g.HeightAt(x, z, baseY.X), baseY.X - 1.1f * r, baseY.X + 0.8f * r);
    void Slope(ref Foot f, IGround g, float r)
    {
        float d = 0.18f * r, y = baseY.X; f.SlopeX = (g.HeightAt(f.At.X + d, f.At.Z, y) - g.HeightAt(f.At.X - d, f.At.Z, y)) / (2 * d); f.SlopeZ = (g.HeightAt(f.At.X, f.At.Z + d, y) - g.HeightAt(f.At.X, f.At.Z - d, y)) / (2 * d);
        float steep = MathF.Sqrt(f.SlopeX * f.SlopeX + f.SlopeZ * f.SlopeZ); if (steep > 0.9f || MathF.Abs(g.HeightAt(f.At.X, f.At.Z, y) - 0.5f * (g.HeightAt(f.At.X, f.At.Z + d, y) + g.HeightAt(f.At.X, f.At.Z - d, y))) > 0.05f * r) f.SlopeX = f.SlopeZ = 0;   // the edge of a step is no slope
    }

    void Trunk(Monster m, float w, float dt)
    {
        var P = Pose; P.Clear(); float sin = MathF.Sin(w) * (walk - clipOn), cos = MathF.Cos(w) * (walk - clipOn), heavy = m.Heavy; bool air = m.Air;
        // breath: slow at rest, quick after effort, slower the bigger the body
float lung = C.Machine ? 0 : (2 * inhaled - 1) * (0.6f + effort + 0.7f * still) * Rad;
        // hips: as high as the standing legs allow
        float rest = Rig.Rest[Rig.Hips].Y, want = steps ? rest * (1 - 0.025f * m.Heavy * walk - C.Low * low1 - (C.Stamp + (C.Machine ? 0.1f * (1 - Num.Smooth(5, 8, Scale)) : 0)) * stamp) : rest; /* the hip joints as the pelvis stands: it turns with the leading leg and brings both joints nearer to their feet */ var pelvis = Pose.Euler(clip[3], clip[4] - Rad * C.Pelvis * cos, clip[5]); float go = vx * MathF.Sin(Yaw) + vz * MathF.Cos(Yaw); /* a foot in the air is reached for from where the body will be when it lands */ for (int i = 0; i < 2; i++) { ref var f = ref Feet[i]; var l = Rig.Limbs[i]; var a = ToModel(f.Down ? f.At : f.To); var j = Vector3.Transform(Rig.At[l.Upper] - Rig.At[Rig.Hips], pelvis); float hx = a.X - Rig.At[Rig.Hips].X - j.X - clip[0], hz = a.Z - Rig.At[Rig.Hips].Z - j.Z - clip[2] - (f.Down ? 0 : go * (1 - f.Air) * f.SwingTime) + (f.Roll > 0 ? 0.2f * MathF.Sin(f.Roll) : 0), up1 = MathF.Max(0, f.Roll), hz1 = hz + (up1 > 0 ? MathF.Max(0.02f, l.Ball.Z) * (1 - MathF.Cos(up1)) : 0), d2 = l.Length * l.Length * (steps ? 0.988f : 0.97f) - hx * hx - hz1 * hz1, top = a.Y + l.Home.Y + l.Ball.Z * MathF.Sin(up1) /* on its toes the foot behind carries the hips: without it they fell by a third of the leg in every step */ + MathF.Sqrt(MathF.Max(0.05f, d2)) - j.Y - clip[1]; if (!f.Down) top = Num.Lerp(rest, top, Num.Smooth(0.25f, 0.95f, f.Air)); if (!air && lost[3 + i] < 0.3f) want = MathF.Min(want, top); }
        want = MathF.Max(want, Num.Lerp(four ? 0.68f - 0.12f * m.Heavy : 0.72f - 0.05f * m.Heavy, 0.95f, MathF.Max(0.85f * wading, Swim)) * rest); want = MathF.Max(want, 0.82f * rest * MathF.Max(brace, latched ? jawsOn : 0)); /* braced it does not slide down onto its belly: the feet have to step */ want = Num.Lerp(want, 0.46f * rest, folded); want -= 0.06f * rest * run; /* a runner goes low */ hipY.Step(want, 24 * MathF.Max(0.6f, soft), 1, dt); float fly = 0;
        if (run > 0) { float p = phase * 2; p -= MathF.Floor(p); fly = Num.Lerp(0.045f, C.Machine ? 0.045f * (1 - Num.Smooth(5, 8, Scale)) : 0.03f, stamp) * run * (1 - gallop) * (1 - low1) * (1 + MathF.Cos(Num.Tau * (p - (duty + 0.5f)))); }   // highest in the middle of the flight, lowest over the standing leg
        float low = 0; if (four && !air) for (int i = 2; i < 4; i++)   // the shoulders come down to an arm that would not reach
        {
            ref var f = ref Feet[i]; if (lost[i - 1] > 0.3f) continue; var l = Rig.Limbs[i]; var a = ToModel(f.Down ? f.At : f.To); var q = P.P[l.Upper]; float hx = a.X - q.X, hz = a.Z - q.Z - (f.Down ? 0 : go * (1 - f.Air) * f.SwingTime) + (steps ? l.Home.Y * MathF.Sin(f.Roll) : 0), top = a.Y + l.Home.Y * (steps ? MathF.Cos(f.Roll) : 1) + MathF.Sqrt(MathF.Max(0.05f, l.Length * l.Length * 0.94f - hx * hx - hz * hz)), need = q.Y + dip.X - top; low = MathF.Max(low, need * (1 - (l.Left ? act.FreeLeft : act.FreeRight)) * (f.Down ? 1 : Num.Smooth(0.25f, 0.95f, f.Air)));
        }
        float buoyed = MathF.Max(0.85f * wading, Swim);   /* the water carries: the chest does not go down for a far step */ dip.Step(MathF.Min(low, C.Dip * Rig.At[Rig.Limbs[2].Upper].Y) * (1 - buoyed), 20 * MathF.Max(0.6f, soft), 1, dt);
        float down = MathF.Max(squash.X, -(0.3f + 0.12f * mass) * rest) - 0.05f * heavy * walk * MathF.Pow(MathF.Max(0, MathF.Cos(2 * w)), 3), crouch = MathF.Max(0, -down) + 0.6f * act.Crouch; down -= act.Crouch; down += Math.Clamp(sag.X, -0.12f, 0.03f); if (air && sprungFor < 1.9f * springTime) { float u = sprungFor / springTime, holds = 1 - Num.Smooth(0.55f, 1.9f, u); down -= holds * MathF.Max(0, (Root.Y - springY) / Scale + Num.Lerp(0.1f, 0.24f, Num.Smooth(2.5f, 20, Scale)) * rest * MathF.Sin(MathF.PI * MathF.Min(1, u))); } /* the rules throw it up at once; the body gathers itself first, its weight held over the feet, and then catches up */ float lieY = C.Machine && fallWay < 0 ? 0.27f : lie[(int)Species].H, over = lying * 1.42f * fallSide;
        P.Hips = new Vector3(standX + 0.05f * sin * (0.35f + 0.65f * heavy), Num.Lerp(hipY.X + standY + down + fly + 0.01f * lung / Rad, lieY, lying), -0.3f * crouch + act.Forward + (C.Machine ? 0.55f * rest * lying * fallWay : 0));
        float stiffLean = Math.Clamp(lean.X, -0.22f, 0.22f) * (lean.X > 0 ? 1 - 0.8f * Swim * (1 - Dived) : 1) /* a swimmer that brakes does not bow into the water */, roll = Math.Clamp(tilt.X, -0.28f, 0.28f);
        P.Turn[Rig.Hips] = (C.Machine ? Quaternion.CreateFromAxisAngle(Vector3.UnitX, lying * (fallWay < 0 ? 1.36f : 1.4f) * fallWay) * Quaternion.CreateFromAxisAngle(Vector3.UnitZ, 0.3f * lying * fallSide) : Quaternion.CreateFromAxisAngle(Vector3.UnitZ, over)) * Pose.Euler(-act.Rear - 0.13f * gallop * (walk - clipOn) * MathF.Sin(w + 0.5f) + dip.X / 1.4f + 0.35f * stiffLean - pitch.X + 0.4f * crouch + Rad * (2.5f * walk + 3 * run), -Rad * C.Pelvis * cos, 0.45f * roll + 0.05f * sin * (1 + heavy) + standRoll + Math.Clamp(sagHips.X, -0.12f, 0.12f));
        if (Topples && lying > 0) { var stand = Pose.Euler(-act.Rear + dip.X / 1.4f - pitch.X + 0.4f * crouch, 0, 0.45f * roll + standRoll); (P.Hips, P.Turn[Rig.Hips]) = Toppled(new Vector3(standX, hipY.X + standY + down, -0.3f * crouch + act.Forward) + new Vector3(0, 0, Rig.Rest[Rig.Hips].Z * 0), stand); if (Rises) (P.Hips, P.Turn[Rig.Hips]) = Risen(new Vector3(0, hipY.X + down, -0.3f * crouch + act.Forward), stand); }
        float shoulders = four ? -sin : cos, over4 = four ? cos : sin; /* the shoulders go with the arms, a quarter of a stride after the legs */ float yaw = Rad * (C.Pelvis * cos + C.Shoulders * shoulders) + 0.22f * m.TurnNow + act.Twist, bend = Rad * C.Bend * sin + act.Side + Rad * lie[(int)Species].Bend * lying * fallSide, bow = Rad * (4 * walk + 6 * run) + 0.6f * stiffLean + 0.3f * crouch + act.Bow + (Topples ? 0.035f * MathF.Sin(2.4f * time * (0.4f + 0.6f * soft)) /* it still breathes, hard */ : 0.17f) * lying + 0.02f * act.Shake * MathF.Sin(time * 43);
        P.Turn[Rig.Spine1] = Pose.Euler(0.4f * bow, 0.41f * yaw + crane, 0.35f * bend + 0.3f * roll); P.Turn[Rig.Spine2] = Pose.Euler(0.35f * bow - 0.8f * lung, 0.37f * yaw, 0.35f * bend + 0.25f * roll); P.Turn[Rig.Chest] = Pose.Euler(0.25f * bow - 1.1f * lung, 0.22f * yaw, 0.3f * bend + Rad * C.Sink * over4 + Math.Clamp(sagChest.X, -0.12f, 0.12f) - (four ? 0.5f : 0.8f) * Math.Clamp(sagHips.X, -0.12f, 0.12f) /* the shoulders answer the hips */);
        Look(m, w, dt, lung, shoulders, over4, bend, roll, bow, crouch);
        Wear(); SwimTrunk(); P.Solve(); Steady(m, dt); if (brakes > 0.5f && !air && lying <= 0 && Swim < 0.1f && act.Grip <= 0 && jaws < 0 && biter == null && !(mine is { Busy: true }) && struggle < 0.05f) Kneel(dt); else knelt = 0;
    }

    /// <summary>What a footfall leaves in a giant: the whole weight, hips and shoulders. How quick: a quarter of a second to the lowest point at R 14, nearly half a second at R 100.</summary>
    /* whoever strikes, bites or breathes stands where the rules have it, or the blow would land beside what the eye sees */ bool Aims; /* that way, in radii */ public Vector2 Shift => new(leanX.X, leanZ.X); public float Aside => MathF.Sqrt(leanX.X * leanX.X + leanZ.X * leanZ.X); float pivX, pivZ, turned1; Spring leanX, leanZ; Vector2 tailKick; Spring sag, sagHips, sagChest; static float SagRate(float r) => Num.Lerp(6.5f, 3.8f, Num.Smooth(14, 100, r));
    /// <summary>The head of a giant is too heavy to go along with every step: it keeps the bearing it has had for a while, the neck takes up what the body does under it. Not while it bites, aims, swims or lies.</summary>
    void Steady(Monster m, float dt)
    {
        var P = Pose; var f = Vector3.Transform(Vector3.UnitZ, P.Q[Rig.Head]); var x = Vector3.Transform(Vector3.UnitX, P.Q[Rig.Head]); float nod = MathF.Asin(Math.Clamp(f.Y, -1, 1)), roll = MathF.Asin(Math.Clamp(x.Y, -1, 1));
        bool off = Bare || m.Air || lying > 0 || Swim > 0.05f || act.Grip > 0 || act.AimHead > 0 || jaws >= 0 || biter != null || mine is { Busy: true } || struggle > 0.05f; if (fresh || off && steadies < 0.01f) { nodMean = nod; rollMean = roll; }
        steadies = fresh ? 0 : Num.Damp(steadies, off ? 0 : walk * Num.Smooth(2.5f, 9, m.R), off ? 12 : 2, dt); float slow = 1.6f * MathF.Max(0.4f, soft); nodMean = Num.Damp(nodMean, nod, slow, dt); rollMean = Num.Damp(rollMean, roll, slow, dt); if (steadies < 0.01f) return;
        float k = 0.65f * steadies, dn = Math.Clamp(nodMean - nod, -0.3f, 0.3f) * k, dr = Math.Clamp(rollMean - roll, -0.3f, 0.3f) * k; var flat = Vector3.Normalize(new Vector3(f.X, 0, f.Z)); var across = new Vector3(flat.Z, 0, -flat.X); var q = Quaternion.CreateFromAxisAngle(across, -0.5f * dn) * Quaternion.CreateFromAxisAngle(flat, 0.5f * dr);
        Turn(Rig.Neck2, q); Neck(Rig.Neck2); Turn(Rig.Head, q); P.Solve(Rig.Neck2);
    }
    float steadies, nodMean, rollMean;
    /// <summary>After a stop the body rocks back over limbs that stand: it comes down as far as the one needs that would not reach, instead of lifting it off the ground.</summary>
    readonly bool[] springs = new bool[4]; float sprungFor = 9, springTime = 0.2f, springY; bool airWas; static float springs0(float r) => MathF.Sqrt(2 * Growth.Gravity(r) * (0.9f * r + 0.5f * Growth.Small(r))); /* how fast a leap leaves the ground (Monster.Leap) */
    float mass, upset, owes; bool ranWas, straight, quickly, wasUp; float airOn, knelt, airFor, walkFor2;
    void Kneel(float dt)
    {
        float need = 0; for (int i = 0; i < 4; i++)
        {
            var l = Rig.Limbs[i]; if (!l.Walks || !Feet[i].Down || lost[l.Fore ? i - 1 : 3 + i] > 0.3f || l.Fore && (l.Left ? act.FreeLeft : act.FreeRight) > 0) continue; ref var f = ref Feet[i]; float up = MathF.Max(0, f.Roll);
            var a = ToModel(f.At); if (l.Fore) a += new Vector3(0, l.Home.Y * MathF.Cos(f.Roll), l.Home.Y * MathF.Sin(f.Roll)); else a += new Vector3(0, l.Home.Y * MathF.Cos(up) + l.Ball.Z * MathF.Sin(up), l.Ball.Z * (1 - MathF.Cos(up)) + l.Home.Y * MathF.Sin(up));
            need = MathF.Max(need, Motion.Footing.Drop(Pose.P[l.Upper] - a, 0.985f * l.Length));
        }
        need = MathF.Min(need, four ? 0.25f : Rig.Tail.Length == 0 ? 0.12f : 0.04f); /* on two legs the hips have done nearly all of it already (Trunk), and a long tail would whip */ knelt = Num.Damp(knelt, need, need > knelt ? 70 : 12, dt); if (knelt > 1e-4f) { Pose.Hips.Y -= knelt; Pose.Solve(); }
    }

    /// <summary>A number 0..1 that belongs to this moment of this monster.</summary>
    static float Dice(int who, int n, int k) { uint h = (uint)(who * 7919 + 13) * 374761393 + (uint)n * 668265263 + (uint)k * 2246822519; h = (h ^ (h >> 13)) * 1274126177; h = (h ^ (h >> 15)) * 2246822519; return ((h ^ (h >> 16)) & 0xffffff) / 16777216f; }

    /// <summary>Neck, head and jaw: they look into a turn, wander about at rest, keep level while the body works under them and answer late to a stop or a blow.</summary>
    void Look(Monster m, float w, float dt, float lung, float cos, float sin, float bend, float roll, float bow, float crouch)
    {
        {   /* where it looks next follows from its own clock, not from how often it was drawn: the pose the rules ask for (Outline.cs) looks the same way as the one on the screen */
            float long_ = slots[Math.Clamp(m.Form, 0, 3)], at = (m.Life > 0 ? m.Life : time) / long_; int n = (int)at; if (n != lookAt && at - n > 0.6f * Dice(m.Id, n, 0)) { lookAt = n; float to = Dice(m.Id, n, 1), way = Dice(m.Id, n, 2); lookToY = to < 0.3f ? 40 * to - 6 : (way < 0.5f ? -1 : 1) * (12 + 34 * (way < 0.5f ? 2 * way : 2 * way - 1)) * (walk > 0.3f || Swim > 0.3f ? 0.4f : 1); lookToX = Species == Species.Skritch ? -5 - 4 * Dice(m.Id, n, 3) /* its head is near the ground as it is: it carries its nose up */ : 16 * Dice(m.Id, n, 3) - 9; if (lookToX > 0) lookToX *= 1 - Swim; /* a swimmer keeps its mouth over the water */ }
        }
        bool heeds = Heed(out float toY, out float toX); if (heeds) { lookToY = Math.Clamp(toY, -C.Look, C.Look); lookToX = Math.Clamp(toX, -24, 44); lookAt = -1; }   /* a rival holds its eye */
        float free = (1 - struggle /* who strikes or is held does not look about: the contact is laid on the pose of the blow */) * (1 - MathF.Max(lying, MathF.Max(act.Grip, act.AimHead))) * (1 - 0.85f * Bored); float turn = m.TurnNow * (heeds ? 8 : 26), y = Math.Clamp(lookToY * (1 - MathF.Min(1, MathF.Abs(m.TurnNow) * 2)) + turn, -C.Look, C.Look), rate = C.LookRate * MathF.Max(0.32f, soft); lookY.Step(y, rate, 1, dt); lookX.Step(lookToX, rate, 1, dt);
        float ly = Rad * lookY.X * free + act.NeckY, lx = Rad * lookX.X * free + act.NeckX, back = -Rad * C.Steady * C.Shoulders * cos, nod = Rad * C.Nod * MathF.Cos(2 * w - 0.7f) * (walk - clipOn), give = Math.Clamp(neckX.X, -0.2f, 0.2f) * (neckX.X > 0 ? 1 - 0.8f * Swim * (1 - Dived) : 1), side = Math.Clamp(neckY.X, -0.25f, 0.25f), level = bow + 0.5f * crouch - 0.6f * pitch.X + dip.X / 1.4f; var P = Pose;
        P.Turn[Rig.Neck1] = Pose.Euler(0.6f * nod + 0.7f * give - 0.45f * level + 0.3f * lx + 1.3f * lung, 0.35f * ly + 0.5f * back + 0.45f * side, -0.8f * (bend + Rad * C.Sink * sin));
        P.Turn[Rig.Neck2] = Pose.Euler(0.5f * give - 0.3f * level + 0.3f * lx, 0.33f * ly + 0.35f * side, 0); P.Turn[Rig.Head] = Pose.Euler(-0.25f * nod - 0.45f * give - 0.25f * level + 0.4f * lx, 0.32f * ly + 0.5f * back + 0.2f * side, -0.5f * roll);
        P.Turn[Rig.Jaw] = Pose.Euler(C.Machine ? 0 : Rad * (2 + 9 * MathF.Max(0, effort - 0.4f)) + 0.6f * MathF.Max(0, -lung) + MathF.Max(act.Jaw, 0.25f * lying), 0, 0); if (P.Turn[Rig.Jaw].X > 0.58f) P.Turn[Rig.Jaw] = Pose.Euler(1.24f, 0, 0); Eyes(heeds, toY, toX, dt);
    }

    readonly Quaternion[] strokeWas = new Quaternion[12]; readonly bool[] strokeLate = new bool[4];
    /// <summary>Between wading and swimming, both ways: a limb passes from its step into its stroke no faster than it could turn.</summary>
    void Between(int i, Rig.Limb l, float dt)
    {
        bool passes = !fresh && (Swim > 0.001f && Swim < 0.999f || strokeLate[i]); float most = 9 * MathF.Max(0.4f, soft) * dt; strokeLate[i] = false; for (int k = 0; k < 3; k++) { int b = k == 0 ? l.Upper : k == 1 ? l.Lower : l.End; if (passes) { var want = Pose.Turn[b]; Pose.Turn[b] = Motion.Fade.Towards(strokeWas[3 * i + k], want, most); strokeLate[i] |= MathF.Abs(Quaternion.Dot(want, Pose.Turn[b])) < 0.99999f; } strokeWas[3 * i + k] = Pose.Turn[b]; if (passes) Pose.Bone(b); }
        if (passes && l.Toe >= 0) Pose.Bone(l.Toe);
    }
    readonly float[] short1 = new float[4], rollWas = new float[4];
    readonly Motion.Fade[] fadeAt = new Motion.Fade[4], fadeTurn = new Motion.Fade[4]; readonly Vector3[] endAt = new Vector3[4], endPace = new Vector3[4], endSpin = new Vector3[4]; readonly Quaternion[] endTurn = new Quaternion[4]; readonly bool[] endAir = new bool[4];
    /// <summary>From the ground into the air and back no foot jumps: it keeps its place and its speed for a moment and passes into the new motion.</summary>
    void Joined(int i, bool air, ref Vector3 at, ref Quaternion turn, float dt)
    {
        turn = Quaternion.Normalize(turn); if (fresh) { fadeAt[i] = fadeTurn[i] = default; endAt[i] = at; endTurn[i] = turn; endPace[i] = endSpin[i] = default; endAir[i] = air; return; }
        if (hung || eater != null) { endAir[i] = air; fadeAt[i] = fadeTurn[i] = default; } /* in the jaws of another it hangs as they take it */ else if (air != endAir[i]) { endAir[i] = air; fadeAt[i].Start(endAt[i], endPace[i], at); fadeTurn[i].Start(Motion.Fade.Turn(endTurn[i] * Quaternion.Conjugate(turn)), endSpin[i], default); }
        float half = (air ? 0.075f : 0.03f) / MathF.Max(0.35f, soft); if (!fadeAt[i].Over) at += fadeAt[i].Step(half, dt); if (!fadeTurn[i].Over) turn = Motion.Fade.Turn(fadeTurn[i].Step(half, dt)) * turn;
        endPace[i] = (at - endAt[i]) / dt; endSpin[i] = Motion.Fade.Turn(turn * Quaternion.Conjugate(endTurn[i])) / dt; { float fast = endPace[i].Length(); if (fast > 8) endPace[i] *= 8 / fast; fast = endSpin[i].Length(); if (fast > 14) endSpin[i] *= 14 / fast; } endAt[i] = at; endTurn[i] = turn;
    }

    Vector3 ToModel(Vector3 p) { float dx = (p.X - Root.X) / Scale, dz = (p.Z - Root.Z) / Scale, s = MathF.Sin(Yaw), c = MathF.Cos(Yaw); return new Vector3(dx * c - dz * s, (p.Y - Root.Y) / Scale, dx * s + dz * c); }
    public Vector3 ToWorld(Vector3 p) { float s = MathF.Sin(Yaw), c = MathF.Cos(Yaw); return Root + new Vector3(p.X * c + p.Z * s, p.Y, -p.X * s + p.Z * c) * Scale; }

    void Legs(Monster m, float s, float c, float r, float dt)
    {
        for (int i = 0; i < 4; i++)
        {
            var l = Rig.Limbs[i]; if (!l.Walks) { Arm(l, m, dt); continue; } ref var f = ref Feet[i];
            if ((m.Air || hung) && Swim < 0.5f && !springs[i]) {   /* in the air: still stretched from the push, drawn up at the top, reaching for the ground */
                float rise = hung ? 0 : Math.Clamp(m.Vy / (6.2f * MathF.Sqrt(r * MathF.Max(1, r / 20)) + 1e-3f), -1, 1), off = Num.Smooth(0.05f, 0.9f, rise), land = Num.Smooth(0.05f, 0.85f, -rise), top = 1 - MathF.Max(off, land), side = (i & 1) == 0 ? 1 : -1, lift = 0.02f * off + (l.Fore ? hung ? 0.36f : 0.4f : hung ? 0.32f : 0.46f) * top + 0.08f * land, ahead = l.Fore ? 0.12f * off + 0.06f * top + 0.22f * land : -0.34f * off + 0.1f * top + 0.2f * land;
                float strides = hung ? 0 : Math.Clamp(MathF.Sqrt(vx * vx + vz * vz), 0, 1), w = airFor * 5.5f * MathF.Max(0.4f, soft); ahead += strides * (four ? 0.14f : 0.3f) * side * MathF.Cos(w) * (1 - land); lift += 0.09f * MathF.Max(0, side * MathF.Sin(w)) * (1 - land); /* the legs run on in the air, one ahead of the other */
                var tuck = Rig.At[l.End] + new Vector3(0, lift, ahead) + Pose.Hips - Rig.Rest[Rig.Hips]; { var spot = ToModel(f.At); tuck.X = Num.Lerp(tuck.X, spot.X, land); tuck.Z = Num.Lerp(tuck.Z, spot.Z, land); } /* it reaches for where it will come down */ var hold = Quaternion.CreateFromAxisAngle(Vector3.UnitX, l.Fore ? 0.5f * top : 0.9f * off + 0.45f * top - 0.15f * land); Joined(i, true, ref tuck, ref hold, dt); Pose.Reach(l, tuck, hold); short1[i] = 0; continue;
            }
            var a = ToModel(f.At); a.Y += f.Lift; a.X += l.Left ? f.Side : -f.Side; float gx = f.SlopeX * c - f.SlopeZ * s, gz = f.SlopeX * s + f.SlopeZ * c; var up = Vector3.Normalize(new Vector3(-gx, 1, -gz)); if (!f.Down) up = Vector3.Normalize(Vector3.Lerp(up, Vector3.UnitY, MathF.Sin(MathF.PI * f.Air)));
            var axis = new Vector3(up.Z, 0, -up.X); float tip = axis.Length(); var lie = tip < 1e-5f ? Quaternion.Identity : Quaternion.CreateFromAxisAngle(axis / tip, MathF.Asin(MathF.Min(1, tip)));
            var q = lie * Quaternion.CreateFromAxisAngle(Vector3.UnitY, Num.AngDiff(Yaw, f.Yaw)); var ball = l.Ball; Vector3 ankle;
            if (f.Roll > 0 && !l.Fore) { var rolled = q * Quaternion.CreateFromAxisAngle(Vector3.UnitX, f.Roll); ankle = a + Vector3.Transform(new Vector3(0, l.Home.Y, 0) + ball, q) - Vector3.Transform(ball, rolled); q = rolled; if (l.Toe >= 0) Pose.Turn[l.Toe] = Pose.Euler(-0.9f * f.Roll + f.Curl, 0, 0); }   // the heel comes up over the ball of the foot
            else if (steps && l.Fore) { q *= Quaternion.CreateFromAxisAngle(Vector3.UnitX, f.Roll); ankle = a + Vector3.Transform(new Vector3(0, l.Home.Y, 0), q); if (l.Toe >= 0) Pose.Turn[l.Toe] = Pose.Euler(f.Curl, 0, 0); }   // a hand rolls over its knuckles: they stay, the wrist goes on ahead over them
            else { ankle = a + Vector3.Transform(new Vector3(0, l.Home.Y, 0), q); if (f.Roll < 0) { var flat = Vector3.Transform(ball, q); q *= Quaternion.CreateFromAxisAngle(Vector3.UnitX, f.Roll); if (steps) { flat -= Vector3.Transform(ball, q); ankle.X += flat.X; ankle.Z += flat.Z; } /* the toes slap down where they are, the ball does not slide */ } if (steps && l.Toe >= 0 && !l.Fore) Pose.Turn[l.Toe] = Pose.Euler(f.Curl, 0, 0); }
            float free = l.Fore ? MathF.Max(act.Drum, l.Left ? act.FreeLeft : act.FreeRight) : 0;
            if (l.Fore && Species == Species.Gormaul) { float k = (1 - Num.Clamp01(free)) * (1 - Swim) * (1 - (Rises ? LimpOf(l) : lying)); if (l.Left) knuckL = k; else knuckR = k; ankle -= Vector3.Transform(new Vector3(0, 0.046f * k * (l.Left ? shutL : shutR) * (f.Down ? 1 : 1 - 0.7f * MathF.Sin(MathF.PI * f.Air)), 0), q); }   /* it walks on its knuckles: a closed fist is that much shorter than the hand */
            if (free > 0)   // the arm of one on four legs, off the ground: the fist goes where the act wants it, seen from the shoulder
            {
                float side = l.Left ? 1 : -1, up1 = 0.35f + act.ArmsUp + (l.Left ? act.UpLeft + raiseL : act.UpRight + raiseR), wide = Math.Clamp(act.ArmsOut, -0.2f, 1.45f) + (l.Left ? outL : outR), long1 = l.Length * Math.Clamp(0.92f - 0.45f * MathF.Max(0, act.Elbow + (l.Left ? bendL : bendR)), 0.45f, 0.95f); var root = Pose.Q[l.Root]; Pose.Bone(l.Upper);
                var fist = Pose.P[l.Upper] + long1 * Vector3.Transform(new Vector3(side * MathF.Sin(wide), -MathF.Cos(up1) * MathF.Cos(wide), MathF.Sin(up1) * MathF.Cos(wide)), root);
                var hand = root * Pose.Euler(-0.6f * act.ArmsUp, 0, side * 0.6f * wide); Pose.Q[l.End] = wrist = hand; fist = Fist(l, fist, l.Left ? act.FistLeft : act.FistRight); hand = wrist; fist = Grab(l, fist, ref hand); ankle = Vector3.Lerp(ankle, fist, free); q = Quaternion.Slerp(q, hand, free);
                if (free > 0.9f) { var home = Home(l, s, c, r); f.At = home; f.At.Y = Height(world, home.X, home.Z, r); f.Yaw = Yaw; f.Air = 0; f.Lift = 0; f.Since = 0; Slope(ref f, world, r); }   // it is set down again where the body then stands
            }
            if (l.Fore) Prop(l, ref ankle);
            float busy = Species == Species.Gormaul && l.Fore ? l.Left ? act.HandLeft : act.HandRight : 0; if (busy > 0) Pose.Reach(l, ankle, q, new Vector3(l.Left ? 0.75f : -0.75f, -0.65f, 0.1f), busy * handLift); else
            {
                if (vault > 0)   /* SKRITCH leaps: stretched from the push, drawn up at the top, reaching out to land */
                {
                    float rise = 1 - 2 * vaultU, off = Num.Smooth(0.2f, 0.9f, rise), land = Num.Smooth(0.1f, 0.9f, -rise), top = 1 - MathF.Max(off, land), lift = 0.02f * off + (l.Fore ? 0.26f : 0.24f) * top + 0.04f * land, ahead = l.Fore ? 0.2f * off + 0.02f * top + 0.34f * land : -0.42f * off + 0.12f * top + 0.1f * land;
                    var tuck = Rig.At[l.End] + new Vector3(0, lift, ahead) + Pose.Hips - Rig.Rest[Rig.Hips]; ankle = Vector3.Lerp(ankle, tuck, vault); q = Quaternion.Slerp(q, Quaternion.CreateFromAxisAngle(Vector3.UnitX, l.Fore ? 0.5f * top - 0.3f * land : 1.0f * off + 0.4f * top), vault);
                    if (vault > 0.9f) { var under = Home(l, s, c, r); f.At = under; f.At.Y = Height(world, under.X, under.Z, r); f.Yaw = Yaw; f.Air = 0; f.Lift = 0; f.Since = 0; Slope(ref f, world, r); }   // it comes down where the body is then
                }
                bool grounded = f.Down && free <= 0 && vault <= 0; Joined(i, false, ref ankle, ref q, dt); float lacks = Pose.Reach(l, ankle, q); short1[i] = grounded ? lacks : 0; if (springs[i] && lacks > 0.01f) springs[i] = false; /* stretched: off it goes */
            }
            if (l.Toe >= 0) Pose.Bone(l.Toe); if (l.Fore && act.Drum > 0) Beat(l); if (Swim > 0) SwimLimb(l); Between(i, l, dt); if (lying > 0) Limp(l);
            if (l.Fore && (Fists || Gnaws)) { int at = l.Left ? 0 : 2; if (((winds || Gnaws && !striking) && free > 0.05f || vault > 0 || FightClips && (fallState != 0 || takenT < 1 || biter != null) || (l.Left ? lateL : lateR)) && !(raking && gripped)) Gently(l, dt); else if (l.Left) lateL = false; else lateR = false; armWas[at] = Pose.Turn[l.Upper]; armWas[at + 1] = Pose.Turn[l.Lower]; } Steady(l, dt);
        }
    }
    /// <summary>The small arms of those who walk on two legs swing against the legs and hang loose.</summary>
    void Arm(Rig.Limb l, Monster m, float dt)
    {
        float side = l.Left ? 1 : -1, w = phase * Num.Tau, swing = MathF.Cos(w + (l.Left ? MathF.PI : 0)) * (walk - clipOn), d = Math.Clamp(danglerX.X, -0.3f, 0.3f);
        float mine = act.ArmLeftOnly == 0 || act.ArmLeftOnly == side ? 1 : 0.15f, up = act.ArmsUp * mine + (l.Left ? act.UpLeft : act.UpRight), wide = act.ArmsOut * mine;
        Pose.Turn[l.Upper] = Pose.Euler(-0.3f * swing + 0.5f * d - 0.5f * airOn - up, 0, side * (0.08f + 0.02f * MathF.Sin(breath) + 0.35f * airOn + wide)); Pose.Turn[l.Lower] = Pose.Euler(-0.16f - 0.2f * MathF.Max(0, swing) + 0.3f * d - act.Elbow * mine, 0, 0); Pose.Turn[l.End] = Pose.Euler(0.1f + 0.25f * d, 0, 0); if (clipBone != null) { int k = l.Left ? 8 : 11; Pose.Turn[l.Upper] *= ClipOf(k); Pose.Turn[l.Lower] *= ClipOf(k + 1); Pose.Turn[l.End] *= ClipOf(k + 2); }
        Pose.Bone(l.Upper); Pose.Bone(l.Lower); Pose.Bone(l.End); if (l.Toe >= 0) Pose.Bone(l.Toe); if (l.Fore && Rises) { var hand = Pose.P[l.End]; if (Prop(l, ref hand) > 0) { Pose.Reach(l, hand, Pose.Q[l.End]); if (l.Toe >= 0) Pose.Bone(l.Toe); } } { float k = l.Left ? act.FistLeft : act.FistRight; bool holds = winds && !gripped || (l.Left ? lateL : lateR) || holdOnL > 0.005f || holdOnR > 0.005f || spareL != default || spareR != default; if (k > 0 && hasAim || holds) { wrist = Pose.Q[l.End]; var free = Pose.P[l.End]; var to = Fist(l, free, k); if ((to - free).LengthSquared() > 1e-6f) Pose.Reach(l, to, wrist); /* nothing to hold: the arm of the pose as it is, not another bend of the elbow for the same place */ if (holds && !(raking && gripped)) Gently(l, dt); else if (l.Left) lateL = false; else lateR = false; if (l.Toe >= 0) Pose.Bone(l.Toe); } if ((l.Left ? act.HandLeft : act.HandRight) > 0) { var q = Pose.Q[l.End]; var to = Grab(l, Pose.P[l.End], ref q); Pose.Reach(l, to, q); if (l.Toe >= 0) Pose.Bone(l.Toe); } } { int at = l.Left ? 0 : 2; armWas[at] = Pose.Turn[l.Upper]; armWas[at + 1] = Pose.Turn[l.Lower]; } if (Swim > 0) SwimLimb(l); Between(l.Left ? 2 : 3, l, dt); if (lying > 0) Limp(l); Steady(l, dt);
    }

    /// <summary>The tail is a chain of slow followers that keep their heading in the world: a turn leaves it behind, a stop runs down to its tip, and it lies on the ground it drags over. Lure and ears nod after the head.</summary>
    float thud, walkFor;
    void Follow(Monster m, float w, float turned, float af, float al, IGround ground, float s, float c, float r, float dt)
    {
        int n = Rig.Tail.Length; var P = Pose;
        if (n > 0)
        {
            float huge = Bare || wasSweeping || Swim > 0.1f || lying > 0 || act.Tail != 0 ? 0 : Num.Smooth(3, 18, r), z = 0.56f - 0.16f * huge; /* the tail of a giant weighs as much as a street: it comes late, swings past and takes its time */ float lag = Math.Clamp(C.TailLag / soft * (1 + 2.6f * huge), 0.2f, Num.Lerp(0.85f, 1.7f, huge)), rate = 2 * z * n / lag; int steps = Math.Clamp((int)MathF.Ceiling(dt * 120 - 1e-4f), 1, 12); float h = dt / steps;
            if (fresh) { Array.Clear(tailY); Array.Clear(tailX); Array.Clear(tailYv); Array.Clear(tailXv); }
            for (int i = 0; i < n; i++) { float e = (i + 1f) / n; tailYv[i] += 0.75f * al * e; tailXv[i] += 0.25f * af * e + tailKick.X * huge * e; tailYv[i] += tailKick.Y * huge * e; } tailKick = default;
            for (int k = 0; k < steps; k++)
            {
                float ay = 0, ax = 0, sy = 0, sx = 0;
                for (int i = 0; i < n; i++)
                {
                    float wy = MathF.Sin(time * 1.9f * (0.4f + 0.6f * soft) - i * 0.6f) * 0.035f + MathF.Sin(w - i * 0.55f) * 0.05f * (walk - clipOn) + act.Tail + wag, wx = MathF.Sin(time * 1.3f * (0.4f + 0.6f * soft) - i * 0.5f) * 0.015f; sy += wy; sx += wx; tailY[i] -= turned / steps;
                    tailYv[i] = (tailYv[i] + h * rate * rate * (ay + wy - tailY[i])) / (1 + 2 * z * rate * h + h * h * rate * rate); tailY[i] += h * tailYv[i]; tailXv[i] = (tailXv[i] + h * rate * rate * (ax + wx - tailX[i])) / (1 + 2 * z * rate * h + h * h * rate * rate); tailX[i] += h * tailXv[i];
                    float by = tailY[i] - ay - wy, bx = tailX[i] - ax - wx; float loose = wasSweeping ? 0.07f : 0.34f; if (MathF.Abs(by) > loose) { tailY[i] = ay + wy + Math.Clamp(by, -loose, loose); tailYv[i] *= 0.7f; } if (MathF.Abs(bx) > 0.22f) { tailX[i] = ax + wx + Math.Clamp(bx, -0.22f, 0.22f); tailXv[i] *= 0.7f; }
                    ay = tailY[i]; ax = tailX[i];
                }
            }
            float length = 0; for (int i = 0; i < n; i++) length += MathF.Abs(i + 1 < n ? Rig.Rest[Rig.Tail[i + 1]].Z : Rig.Rest[Rig.Tail[i]].Z);
            var root = P.P[Rig.Tail[0]]; bool lies = !m.Air && m.Depth < 0.8f * r; float g1 = -9, g2 = -9; if (lies) { var a = ToWorld(new Vector3(0, 0, root.Z - 0.55f * length)); var b = ToWorld(new Vector3(0, 0, root.Z - length)); g1 = (Height(ground, a.X, a.Z, r) - Root.Y) / r; g2 = (Height(ground, b.X, b.Z, r) - Root.Y) / r; }
            float yaw0 = 0, x0 = 0, cp = 0, Y = root.Y, ran = 0; { var d = Vector3.Transform(-Vector3.UnitZ, P.Q[Rig.Hips]); cp = MathF.Asin(Math.Clamp(d.Y, -1, 1)); }
            for (int i = 0; i < n; i++)
            {
                float dy = tailY[i] - yaw0, dx = tailX[i] - x0; yaw0 = tailY[i]; x0 = tailX[i]; if (i == 0) dy += 0.85f * Rad * C.Pelvis * MathF.Cos(w) * (walk - clipOn);   // the counterweight does not turn with the pelvis
                float p = dx; if (clipBone != null && i < 10) { int k = 3 * (14 + i); p += clip[3 + k]; dy += clip[4 + k]; } var next = i + 1 < n ? Rig.Rest[Rig.Tail[i + 1]] : new Vector3(0, 0, Rig.Rest[Rig.Tail[i]].Z); float seg = -next.Z; ran += seg;
                if (lies) { float a = ran / length, floor = a < 0.55f ? g1 * a / 0.55f : g1 + (g2 - g1) * (a - 0.55f) / 0.45f, thick = Num.Lerp(0.34f, 0.1f, a), t = cp + p, y1 = Y + next.Y * MathF.Cos(t) + seg * MathF.Sin(t), need = floor + thick; if (y1 < need) p += Math.Clamp((need - y1) / seg, 0, 0.35f); }
                cp += p; Y += next.Y * MathF.Cos(cp) + seg * MathF.Sin(cp); P.Turn[Rig.Tail[i]] = Pose.Euler(p, dy, 0);
            }
        }
        float lx = Math.Clamp(danglerX.X, -0.4f, 0.4f), lz = Math.Clamp(danglerZ.X, -0.4f, 0.4f);
        for (int i = 0; i < Rig.Lure.Length; i++) P.Turn[Rig.Lure[i]] = Pose.Euler((0.3f + 0.2f * i) * lx + 0.06f * MathF.Sin(time * 1.7f + i), 0, (0.3f + 0.12f * i) * lz + 0.05f * MathF.Sin(time * 1.1f + i));
        for (int i = 0; i < Rig.Ears.Length; i++) P.Turn[Rig.Ears[i]] = Pose.Euler(0.4f * lx - 0.2f * walk + (i == 0 ? earL : earR), 0, 0.4f * lz + (i == 0 ? 0.5f * earL : -0.5f * earR));
        if (Swim > 0 && wave[(int)Species].Tip > 0) SwimWave(false); Loose(m, af, al, thud, r, dt); P.Solve();
    }
}
