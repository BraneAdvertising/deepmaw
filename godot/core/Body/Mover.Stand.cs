using System;
using System.Numerics;

namespace Deepmaw.Core.Body;

/// <summary>Whoever stands lives, to be seen from the play camera: chest and shoulders heave with the breath, the weight goes from one side to the other, and now and then each does a small thing of its own, which any wish of the player ends at once. Never on top of a blow or a hold: there every contact is laid on the pose. Picture only.</summary>
public sealed partial class Mover
{
    /// <summary>Without all this, and with the plain steps: for checks that measure one thing alone. Never for the shape the rules measure by (Outline.cs): that has to be the body one sees (godot/test/city).</summary>
    public bool Bare;
    float still, sway, inhaled, standX, standY, standRoll, lungs, earL, earR, gills, vents, wag; bool struckAt; /* somebody strikes at it in this picture (Bites): it holds its ground */
    float fidOn, fid = -1, fidLong, fidNext = 1.2f; int fidCount, fidKind;
    /// <summary>For pictures and checks: which of its three small acts it does; -1: as they come, -2: none.</summary>
    public int Small = -1;
    /// <summary>This foot or hand stands on the ground and is not busy with anything.</summary>
    public bool Planted(int i) => Feet[i].Down && !(i == 2 && act.FreeLeft > 0 || i == 3 && act.FreeRight > 0) && act.Drum <= 0;
    /// <summary>How long one breath takes now, in seconds.</summary>
    public float BreathLong { get; private set; } = 4;

    /// <summary>In and out: quicker after a run and when it is hurt, slower with size.</summary>
    void Breath(Combat.Fighter f, float dt)
    {
        float hurt = f == null ? 0 : 1 - Num.Clamp01(f.Health), rate = (1.15f + 0.45f * still + 3.1f * effort + 1.3f * hurt * still) * (0.42f + 0.58f * soft); BreathLong = Num.Tau / rate; breath += dt * rate; if (breath > Num.Tau) breath -= Num.Tau;
        float u = breath / Num.Tau; inhaled = u < 0.4f ? Num.Smooth(0, 0.4f, u) : 1 - Num.Smooth(0.4f, 0.85f, u);
    }

    void Stand(Monster m, Combat.Fighter f, float dt)
    {
        standX = standY = standRoll = lungs = earL = earR = gills = vents = wag = 0; Breath(f, dt); bool goes = m.In.MoveX * m.In.MoveX + m.In.MoveZ * m.In.MoveZ > 0.01f || m.In.Bite || m.In.Guard || m.In.Breath || m.In.Stomp;
        bool calm = !Bare && !m.Air && !hung && lying <= 0 && fallState == 0 && Swim < 0.3f && (f == null || !f.Busy && f.Holder < 0 && f.RayTime <= 0 && biter == null && jaws < 0) && act.AimHead <= 0 && act.Grip <= 0 && !struckAt, on = calm && !goes; struckAt = false;
        still = Num.Damp(still, on ? (1 - walk) * (1 - folded) * (1 - 0.3f * Bored) : 0, on ? 2.2f : calm ? 9 : 30, dt); float pace = 0.7f + 0.3f * soft; sway += dt * pace; if (still < 0.002f) { still = 0; fid = -1; fidNext = 1.2f; return; }
        // ---- the weight: 3 to 6 s on each side, and a while on each leg
        float t = sway + 1.7f * (m.Id % 16), k = still, swing = 1.05f * t + 0.5f * MathF.Sin(0.41f * t), side = MathF.Sin(swing), over = 1.35f * side / (1 + 0.35f * side * side);
        standX = (C.Machine ? 0.07f : 0.1f) * k * over; act.Forward += 0.03f * k * MathF.Cos(swing); standRoll = (C.Machine ? 0.03f : 0.06f) * k * over; standY = -0.02f * k * side * side + (C.Machine ? 0.002f * k * MathF.Sin(time * 23) : 0); act.Side -= 0.7f * standRoll; act.Twist += 0.045f * k * MathF.Sin(0.77f * t + 1);
        // ---- the breath: hips and chest rise, the shoulders go up and back; a machine is lifted by its pumps instead
        lungs = (2 * inhaled - 1) * k * (1 + 0.5f * effort); standY += (C.Machine ? 0.017f : 0.012f) * lungs; act.Bow -= (Species switch { Species.Ferrox => 0.07f, Species.Gormaul => 0.014f, _ => 0.005f }) * lungs; /* the longer the back lies, the less it takes */ act.ArmsOut += 0.05f * lungs; act.Elbow += 0.05f * k * MathF.Sin(1.2f * t); act.ArmsUp += 0.04f * k * MathF.Sin(0.9f * t + 0.8f);
        float ring = 1.45f * t + 0.6f * MathF.Sin(0.53f * t), wide = k * (1 + 0.25f * MathF.Sin(0.37f * t)); act.NeckY += 0.085f * wide * MathF.Sin(ring); act.NeckX += 0.05f * wide * MathF.Cos(ring); /* round and never back the same way: there is no moment in which all of it stands */
        Fidget(m, f, k, pace, dt);
    }

    /// <summary>The small acts, one every few seconds, also under the eyes of a rival; the long ones (Idle) are for when nobody is near.</summary>
    void Fidget(Monster m, Combat.Fighter f, float k, float pace, float dt)
    {
        bool may = Small != -2 && Bored <= 0 && Morsels == 0 && roarT < 0; fidOn = Num.Damp(fidOn, may ? 1 : 0, may ? 40 : 14, dt); if (!may && (fid < 0 || fidOn < 0.02f)) { fid = -1; fidNext = 1.5f; return; } k *= fidOn;
        if (fid < 0) { fidNext -= dt * pace; if (fidNext > 0 || k < 0.6f) return; fid = 0; int n = fidCount++; fidKind = Small >= 0 ? Small : (n + (int)(3 * Dice(m.Id, n, 5))) % 3; fidLong = Species == Species.Ferrox ? 2.4f : 2; fidNext = 1.2f + 2.4f * Dice(m.Id, n, 6); }
        fid += dt * pace; if (fid >= fidLong) { fid = -1; return; }
        float u = fid, e = k * Num.Smooth(0, 0.3f, u) * Num.Smooth(0, 0.4f, fidLong - u), side = (fidCount & 1) == 0 ? 1 : -1; bool left = side > 0; if (f != null && !f.Parts.ArmLeft(left)) { side = -side; left = !left; } bool arm = f == null || f.Parts.ArmLeft(left);
        switch (Species)
        {
            case Species.Gormaul:
                if (fidKind == 0 || !arm) { float draw = Bell(0, 0.9f, u), out1 = Bell(0.7f, 1.3f, u) + 0.6f * Bell(1.3f, 1.8f, u); act.NeckX += k * (-0.24f * draw + 0.26f * out1); act.Bow += k * (-0.1f * draw + 0.1f * out1); act.Jaw += 0.3f * k * out1; act.NeckY += 0.1f * out1 * k * MathF.Sin(u * 24); standY += k * (0.02f * draw - 0.02f * out1); }   // a snort: drawn in, blown out twice
                else if (fidKind == 1) { if (left) act.FreeLeft = act.HandLeft = MathF.Max(act.HandLeft, e); else act.FreeRight = act.HandRight = MathF.Max(act.HandRight, e); handLift = 1; handTurn = 1.1f; washes = new(-side * 0.1f, -0.42f + 0.07f * MathF.Sin(u * 15), 0.05f); act.Rear += 0.1f * e; act.NeckX += 0.16f * e; act.NeckY -= 0.12f * side * e; act.Side += 0.05f * side * e; }   // it scratches its breast
                else { float up = e * Num.Smooth(0, 0.5f, u) * (1 - Num.Smooth(1.45f, 1.7f, u)); if (left) { act.FreeLeft = MathF.Max(act.FreeLeft, e); act.UpLeft += 0.9f * up; } else { act.FreeRight = MathF.Max(act.FreeRight, e); act.UpRight += 0.9f * up; } act.Elbow += 0.3f * up; act.Twist -= 0.12f * side * up; act.NeckY += 0.25f * side * up; act.NeckX += 0.1f * up; act.Rear += 0.06f * up; if (u < 1.7f && u + dt * pace >= 1.7f && k > 0.5f) squash.V -= 0.5f; }   // a fist is lifted, looked at and set down
                break;
            case Species.Ferrox:
                if (fidKind == 0) { float a = Num.Smooth(0.05f, 0.4f, u) - 2 * Num.Smooth(1.0f, 1.45f, u) + Num.Smooth(2.0f, 2.35f, u); act.NeckY += 0.5f * side * a * k; act.Twist += 0.24f * side * a * k; }   // the turret looks round: turn, stop, turn, stop
                else if (fidKind == 1) { vents = e; feast = MathF.Max(feast, 0.5f * e); standY -= 0.05f * k * Num.Smooth(0.3f, 0.5f, u) * (1 - Num.Smooth(1.5f, 2.3f, u)); act.Bow += 0.06f * e; act.ArmsOut += 0.12f * e; if (u < 0.45f && u + dt * pace >= 0.45f) { rattle.V += 3 * soft; neckX.V += 0.5f * soft; } }   // steam off, the hull settles onto its dampers and is pumped up again
                else { float work = Num.Smooth(0.1f, 0.35f, u) * (1 - Num.Smooth(1.6f, 1.85f, u)); act.ArmLeftOnly = side; act.ArmsUp += 0.45f * work * k; act.Elbow += (0.4f + 0.14f * MathF.Sin(MathF.Min(u, 1.6f) * 14)) * work * k; act.Twist += 0.08f * side * work * k; act.NeckY += 0.2f * side * work * k; }   // a motor is tried
                break;
            case Species.Skritch:
                if (fidKind == 0 || !arm && fidKind == 2) { act.NeckX += e * (-0.22f + 0.07f * MathF.Sin(u * 17)); act.NeckY += 0.3f * e * MathF.Sin(u * 2.6f); act.Jaw += 0.06f * e * MathF.Max(0, MathF.Sin(u * 17)); earL = earR = -0.25f * e; act.Rear += 0.08f * e; }   // it sniffs, nose up
                else if (fidKind == 1) { float a = Bell(0.1f, 0.35f, u) + Bell(0.45f, 0.7f, u), b = Bell(0.9f, 1.15f, u) + Bell(1.25f, 1.5f, u); earL = 0.7f * k * (left ? a : b); earR = 0.7f * k * (left ? b : a); wag = 0.1f * e * MathF.Sin(u * 7); act.NeckY += 0.22f * side * k * Bell(0.1f, 1.8f, u); }   // ears and tail twitch
                else { if (left) act.FreeLeft = act.HandLeft = MathF.Max(act.HandLeft, e); else act.FreeRight = act.HandRight = MathF.Max(act.HandRight, e); handLift = 1; handTurn = 0.9f; washes = new(side * 0.12f, 0.08f + 0.08f * MathF.Sin(u * 19), -0.12f); act.Rear += 0.22f * e; act.Bow += 0.16f * e; act.NeckX += 0.3f * e; act.NeckY += 0.2f * side * e; act.Side += 0.05f * side * e; if (left) earL = 0.4f * e; else earR = 0.4f * e; }   // it scratches behind an ear
                break;
            default:
                if (fidKind == 0) { danglerZ.V += 5 * e * dt * MathF.Cos(u * 6.5f); danglerX.V += 3 * e * dt * MathF.Sin(u * 6.5f); act.NeckY += 0.16f * e * MathF.Sin(u * 3.2f); act.NeckX -= 0.16f * e; }   // the lure swings, its eyes go with it
                else if (fidKind == 1) { gills = e * (0.7f + 0.3f * MathF.Sin(u * 9)); act.NeckX += -0.12f * e; act.Jaw += 0.28f * e; act.Bow -= 0.05f * e; act.ArmsOut += 0.12f * e; }   // the gills open
                else { wag = 0.075f * e * MathF.Sin(u * 3.2f) * side; act.Twist -= 0.09f * side * e * MathF.Sin(u * 3.2f); act.NeckY += 0.18f * side * e * MathF.Sin(u * 3.2f); }   // the tail sweeps over the ground
                break;
        }
    }
}
