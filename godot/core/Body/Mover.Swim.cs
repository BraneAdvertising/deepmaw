using System;
using System.Numerics;

namespace Deepmaw.Core.Body;

/// <summary>In the water (web: js/swim.js SPEC and js/kaijuAnim.js WAVE, NECKUP, swimLimb, swimWave, ferroxSwim). DEEPMAW and SKRITCH swim with back and tail, a wave that grows toward the tip, like a crocodile: only the head is held out.
/// GORMAUL swims with a breast stroke, slower the larger it is, its hands under the water. FERROX lies flat like a torpedo, its thrusters drive it. The rules only know a swimmer that floats, so diving is not here yet.</summary>
public sealed partial class Mover
{
    /// <summary>Strokes a second at 10 m, feet under the surface (and that much deeper in the first forms), how much lower the folded belly may lie over the bed, pitch under way and at rest (minus: the tail hangs), lean into turns, lying forward, neck up and head level (degrees); how shallow the water is where it stands up (a low body swims further in); how far the body rolls with each stroke (radians) and rises with each push (radii).</summary>
    readonly record struct Water(float Beat, float Ride, float Young, float Keel, float Way, float Idle, float Bank, float Lie, float NeckUp, float Level, float Stand = 0.95f, float Roll = 0, float Heave = 0);
    static readonly Water[] water =
    {
        /* level under the surface as a crocodile (the web's body hung down behind) */ new(0.5f, 1.17f, 0.08f, 0.4f, 0.3f, 0.16f, 0.42f, 0, 56, 0, Roll: 0.17f, Heave: 0.06f), new(0.42f, 0.34f, -0.06f, 0, -0.10f, -0.02f, 0.34f, 1.4f, 0, 0, Roll: 0.15f, Heave: 0.05f),
        new(0.36f, 1.34f, 0, 0.3f, 0.02f, -0.12f, 0.3f, 0, 24, 0, 0.8f, Roll: 0, Heave: 0.03f), new(1.05f, 0.94f, -0.05f, 0.1f, -0.05f, -0.15f, 0.36f, 0, 27, 4, 0.45f, Roll: 0.08f, Heave: 0.01f),
    };
    /// <summary>The wave: sideways way of hips and tail tip (radii), how it grows, waves along the body, tail raised at its root and per bone (radians).</summary>
    readonly record struct Wave(float Hips, float Tip, float Power, float Waves, float Root, float Each);
    static readonly Wave[] wave = { new(0.13f, 0.98f, 1.7f, 0.92f, 0.36f, -0.02f), default, default, new(0.07f, 0.74f, 1.5f, 1.35f, 0.16f, 0.012f) };

    /// <summary>0 on foot .. 1 swimming; the beat of the strokes in turns.</summary>
    public float Swim { get; private set; }
    public float Stroke { get; private set; }
    /// <summary>0 at the surface .. 1 wholly under it.</summary>
    public float Dived { get; private set; }
    float leapOn, leapAt, leapV; /* in a leap: 1 going up .. 0 at the top .. -1 falling */ float slant, flew, tumble; bool leaps, drops, aired; float strength, curve, brake, lastV, swimPitch, bank, wading, shakeFor, over, gasp, floorAt; bool afloat, soaked;

    /// <summary>1 fresh out of the water .. 0 dry, and how high on the model it is wet.</summary>
    public float Wet { get; private set; } public float WetLine { get; private set; }
    /// <summary>0 lying in the water .. 1 upright on its screws: FERROX while he holds somebody, so that arms and prey are over the surface.</summary>
    public float Treads { get; private set; } const float TreadRide = 0.72f;
    /// <summary>How far it swims, and how hard. Before the trunk is posed.</summary>
    void Float(Monster m, Combat.Fighter f, float vm, float r, float dt)
    {
        var W = water[(int)Species]; float deep = m.Depth / r, slow = MathF.Max(0.5f, soft); if (!m.Air) drops = false; else if (!aired) drops = m.Vy < 0.05f * r && m.Burst <= 0; aired = m.Air; /* it has run off an edge of the sea bed or an island: that is no leap, the water carries it on */
        leaps = m.Air && !drops && Swim > 0.5f && deep > 0.5f; /* out of the water in a leap: still a swimmer */ if (m.Air && !leaps && !(drops && deep > W.Stand) || deep < W.Stand && !leaps) afloat = false; else if (deep > W.Stand + 0.15f) afloat = true;
        bool lies = afloat && lying < 0.2f; over = fresh ? lies ? 1 : 0 : Num.Clamp01(over + (lies ? 1.3f : -1.2f) * (C.Machine ? 0.75f : 1) * slow * dt); Swim = Num.Smooth(0, 1, over);   // eased at both ends: a body does not snap from one bearing to the other
        wading = Num.Damp(wading, m.Air ? 0 : Num.Smooth(0.15f, 0.7f, MathF.Min(deep, 1)) * (1 - Swim), 5, dt); brake = Num.Damp(brake, Swim * Num.Clamp01((lastV - vm) / dt / 1.2f), 5, dt); lastV = vm;
        float size = Species == Species.Gormaul ? MathF.Pow(4 / Math.Clamp(r, 0.6f, 2000), 0.27f) /* so much water is heavy: 28 strokes a minute at R 4, 8 at R 400 */ : Math.Clamp(1.25f - 0.2f * (MathF.Log10(MathF.Max(0.3f, r)) - 1), 0.5f, 1.45f); Stroke += W.Beat * size * (0.4f + 0.6f * Math.Clamp(vm / 1.1f, 0, 1.5f)) * dt; if (Stroke > 4096) Stroke -= 4096;
        strength = Num.Damp(strength, 0.3f + 0.7f * Math.Clamp(vm / 1.1f, 0, 1.2f), 3, dt); curve = Num.Damp(curve, Math.Clamp(omega / 1.2f, -1, 1), 5 * slow, dt);
        swimPitch = Num.Damp(swimPitch, Num.Lerp(W.Idle, W.Way, Num.Clamp01(vm / 0.8f)), 2.5f * slow, dt); bank = Num.Damp(bank, -Math.Clamp(omega * 0.35f, -1, 1) * W.Bank * 0.5f + 0.03f * MathF.Sin(Stroke * 0.25f * Num.Tau) * (1 - Num.Clamp01(vm)), 3 * slow, dt);
        if (fresh) { swimPitch = Num.Lerp(W.Idle, W.Way, Num.Clamp01(vm / 0.8f)); strength = 0.3f + 0.7f * Math.Clamp(vm / 1.1f, 0, 1.2f); }   // the first picture is a settled one
        if (leaps) { if (leapOn < 0.02f) leapV = 0.01f; leapV = MathF.Max(leapV, MathF.Abs(m.Vy)); leapAt = Num.Damp(leapAt, Math.Clamp(m.Vy / leapV, -1, 1), 9 * slow, dt); } leapOn = Num.Damp(leapOn, leaps ? 1 : 0, 6 * slow, dt); if (fresh) { leapOn = leaps ? 1 : 0; leapAt = 0; }
        Dived = Num.Damp(Dived, Num.Smooth(0.1f, 0.9f, m.Sunk / r), 6, dt); float way = -MathF.Atan2((leaps || m.Vy > 0 ? 1 : 1.3f) /* one sees it dive: the head goes first */ * m.Vy / r, MathF.Max(0.7f, vm)) * (leaps ? 1 : 0.8f); slant = Num.Damp(slant, leaps || m.Sunk > 0.05f * r ? Math.Clamp(way, -1.15f, 1.05f) : 0, (leaps ? 5 : 3.2f) * slow, dt); if (fresh) { Dived = Num.Smooth(0.1f, 0.9f, m.Sunk / r); slant = 0; }   // the body lies along its way: nose down when it dives, up when it rises, over in a leap
        { bool up = C.Machine && Swim > 0.3f && lying <= 0 && f is { Victim: >= 0, Phase: Combat.Phase.Hold }; Treads = fresh ? up ? 1 : 0 : Num.Damp(Treads, up ? 1 : 0, (up ? 6 : 2.5f) * slow, dt); if (!up && Treads < 0.002f) Treads = 0; }
        Buoy(m, py, r, vm, dt);
        /* the skin: wet up to where the water stood, and dry again in half a minute */
        if (deep > 0.08f && !m.Space) { float line = Swim > 0.3f || m.Sunk > 0 || leaps ? 3.2f : (py + m.Depth - Root.Y) / r + 0.12f; WetLine = Wet > 0.05f ? MathF.Max(WetLine, line) : line; Wet = MathF.Min(1, Wet + 3 * dt); if (fresh) Wet = 1; } else Wet = MathF.Max(0, Wet - dt / 28);
        // out of the water: an animal shakes it off, the big ones slowly
        if (Swim > 0.7f) soaked = true; else if (soaked && deep < 0.12f && !m.Air) { soaked = false; if (!C.Machine) shakeFor = 1; }
        if (shakeFor > 0) { shakeFor -= dt * MathF.Max(0.3f, soft) / 1.1f; if (Swim > 0.3f || lying > 0) shakeFor = 0; float k = Bell(0, 1, MathF.Max(0, shakeFor)) * (Species == Species.Skritch ? 1 : 0.7f), t = time * 26 * (0.3f + 0.7f * soft); act.Side += 0.2f * k * MathF.Sin(t); act.Twist += 0.1f * k * MathF.Sin(t - 0.8f); act.NeckY += 0.3f * k * MathF.Sin(t + 0.7f); act.Tail += 0.05f * k * MathF.Sin(t - 1.6f); act.Crouch += 0.06f * k; }
        if (wading > 0) { act.Bow += 0.08f * wading * walk; if (!four) { act.ArmsUp += 0.35f * wading; act.ArmsOut += 0.3f * wading; act.Elbow += 0.3f * wading; } }   // the arms are kept out of the water
    }
    /// <summary>The height of the water at a place, waves and all; set by the view. Without it the sea is flat to the eye.</summary>
    public Func<float, float, float> Sea; Spring heave, seaPitch, seaRoll, seaFore, seaAft; /* how much more than the whole body its front and its tail tip with the wave that is under them */ float speedWas;
    /// <summary>From this size on no wave moves it (m); at places a billion metres out the sea has no height any more, and one such number took the whole body out of the picture.</summary>
    const float Calm = 20000;
    /// <summary>Afloat it is a hull: it rides the waves under its bow, stern and sides on slow springs, lifts its bow when it speeds up, dips it when it stops, leans out of a turn and bobs after a fall. In the picture only; the rules float it level.</summary>
    void Buoy(Monster m, float y, float r, float vm, float dt)
    {
        float on = Swim * (1 - Dived); if (fresh || on < 0.01f || leaps) { if (fresh || on < 0.01f) heave = seaPitch = seaRoll = seaFore = seaAft = default; speedWas = vm; if (leaps) { heave.V = -1.1f; heave.X *= 0.9f; } return; }
        float up = 0, tip = 0, roll = 0, fore = 0, aft = 0; if (Sea != null && r < Calm)
        {
            float s = MathF.Sin(Yaw), c = MathF.Cos(Yaw), level = y + MathF.Min(m.Depth, 1.25f * r), x = px, z = pz, a = 1.3f * r, b = 0.7f * r, bow = Sea(x + s * a, z + c * a), stern = Sea(x - s * 2 * a, z - c * 2 * a), left = Sea(x + c * b, z - s * b), right = Sea(x - c * b, z + s * b);
            up = Math.Clamp(((bow + stern + left + right) / 4 - level) / r, -0.3f, 0.3f); float much = C.Machine ? 1 : 1 + 0.8f / (1 + 0.03f * r); /* flesh gives way to a wave, and a picture needs it a little larger than it is */ tip = Math.Clamp(-MathF.Atan((bow - stern) / (3 * a)) * much, -0.36f, 0.36f); roll = Math.Clamp(MathF.Atan((left - right) / (2 * b)) * much, -0.4f, 0.4f); float mid = Sea(x, z), whole = -MathF.Atan((bow - stern) / (3 * a)); fore = Math.Clamp(-MathF.Atan((bow - mid) / a) - whole, -0.35f, 0.35f); aft = Math.Clamp(-MathF.Atan((mid - stern) / (2 * a)) - whole, -0.35f, 0.35f);
        }
        float gain = Math.Clamp(vm - speedWas, -1, 1), slow = MathF.Max(0.28f, soft); speedWas = vm; seaPitch.V -= 0.55f * gain; heave.V += 0.2f * gain; seaRoll.V += 0.15f * Math.Clamp(omega * vm, -2, 2) * dt * (C.Machine ? 1.4f : 1); if (thud > 0) heave.V -= 1.2f;
        if (!C.Machine) { float loose = 2.2f /* more than the water itself: it must be seen */ / (1 + 0.02f * r); seaFore.Step(fore * loose, 6.5f * slow, 0.45f, dt); seaAft.Step(aft * loose, 3.8f * slow, 0.3f, dt); } /* flesh is no board: the front goes over the crest first, the tail follows late; armour of steel stays stiff */
        heave.Step(up, 5.5f * slow, 0.26f, dt); seaPitch.Step(tip, 4.6f * slow, 0.3f, dt); { float low = MathF.Max(tip, 0) + 0.06f, by = seaPitch.X - low; if (by > 0) { seaPitch.V -= 90 * slow * slow * by * dt; if (seaPitch.V > 0) seaPitch.V *= MathF.Exp(-9 * slow * dt); } } /* braking, above all where it runs aground, may press the bow down only a little: the head lies three lengths before the hips, and whoever breathes keeps it out */ seaRoll.Step(roll, 4.2f * slow, 0.24f, dt); heave.X = Math.Clamp(heave.X, -0.4f, 0.4f); seaRoll.X = Math.Clamp(seaRoll.X, -0.4f, 0.4f);
    }
    /// <summary>Where the feet of the model are when it floats: under the surface by its ride, but not in the bed.</summary>
    float Afloat(Monster m, float y, float r)
    {
        var W = water[(int)Species]; float sea = drops && Sea != null && r < Calm ? Sea(px, pz) : y + (leaps ? 1.25f * r : MathF.Min(m.Depth, 1.25f * r)), young = Num.Clamp01(1 - m.Form / 2f); return MathF.Max(sea + heave.X * r * (1 - Dived) - Num.Lerp(W.Ride + W.Young * young, TreadRide, Treads) * r, leaps ? -1e9f : sea + m.Sunk - m.Depth - W.Keel * r);
    }

    float needWas, sinking;
    /// <summary>Whatever the body does, the mouth is kept over the water, and mouth and throat off the ground that rises before them: back and neck lift them as far as they can. Not while it bites or lies.</summary>
    void Breathe(Monster m, IGround ground, float y, float r, float dt)
    {
        if (four && !m.Air && lying < 1)   // the chest has a floor of its own, whatever lean, footfall and far steps add up to
        {
            var chest = Pose.P[Rig.Chest]; var hip = Pose.P[Rig.Hips]; var w = ToWorld(chest); float under = Height(ground, w.X, w.Z, r); floorAt = fresh || MathF.Abs(under - floorAt) > 2 * r ? under : Num.Damp(floorAt, under, 9, dt); /* an edge is no jolt */ float clear = 0.46f * Rig.At[Rig.Chest].Y, gap = chest.Y - (floorAt - Root.Y) / r - clear, soft1 = 0.12f, up = gap > soft1 ? 0 : gap < -soft1 ? -gap : (soft1 - gap) * (soft1 - gap) / (4 * soft1), way = chest.Z - hip.Z;
            if (up > 0 && way > 0.1f) { Pose.Turn[Rig.Hips] = Quaternion.CreateFromAxisAngle(Vector3.UnitX, -MathF.Atan(MathF.Min(up, 0.9f) / way) * (1 - lying)) * Pose.Turn[Rig.Hips]; Pose.Solve(); }
        }
        waterAt = (y + MathF.Min(m.Depth, 1.25f * r) - Root.Y) / r; float need = 0; var mouth = Pose.P[Rig.Head] + Vector3.Transform(Rig.Mouth, Pose.Q[Rig.Head]);
        if (!m.Air)
        {
            if (m.Depth > 0.05f * r) { need = (y + MathF.Min(m.Depth, 1.25f * r) - Root.Y) / r + 0.22f - mouth.Y; float sinks = fresh ? 0 : Math.Clamp((need - needWas) / dt, 0, 3); needWas = need; sinking = fresh ? 0 : Num.Damp(sinking, sinks, 20, dt); need += 0.12f * sinking * Swim; /* it feels itself go down and lifts its head before the water is there */ }
            if (four) { var throat = Pose.P[Rig.Neck1]; var a = ToWorld(mouth); var b = ToWorld(throat); need = MathF.Max(need, MathF.Max((Height(ground, a.X, a.Z, r) - Root.Y) / r + 0.25f - mouth.Y, (Height(ground, b.X, b.Z, r) - Root.Y) / r + 0.3f - throat.Y)); }
            need = MathF.Max(0, need) * (1 - Dived) * (1 - lying) * (1 - act.Grip);
        }
        gasp = fresh ? MathF.Min(need, 1.2f) : Num.Damp(gasp, MathF.Min(need, 1.2f), 9, dt); if (gasp > 0.01f) MouthTo(mouth + new Vector3(0, 1.15f * gasp, -0.25f * gasp), 1);
    }

    /// <summary>Trunk, neck and hips in the water; the pose on foot is already there and gives way by Swim.</summary>
    void SwimTrunk()
    {
        if (Swim <= 0) return; var P = Pose; var W = water[(int)Species]; float k = Swim, rest = Rig.Rest[Rig.Hips].Y, lie1 = W.Lie * k * (1 - Treads), at = (swimPitch * (1 - 0.6f * Dived) + slant + seaPitch.X * (1 - Dived) + (C.Machine ? 0.085f * MathF.Sin(Num.Tau * Stroke) : 0) /* a hull that rides the water */) * k, afloat1 = 1 - MathF.Max(Dived, leaps ? 1 : 0);
        P.Turn[Rig.Hips] = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, (bank + seaRoll.X * (1 - Dived) + Lean) * k + rolls) * Quaternion.CreateFromAxisAngle(Vector3.UnitX, at + lie1) * P.Turn[Rig.Hips];
        P.Hips.Y += W.Heave * strength * MathF.Sin((Species == Species.Gormaul ? 1 : 2) * Num.Tau * Stroke) * k; if (!C.Machine) Pose.Turn[Rig.Neck1] *= Quaternion.CreateFromAxisAngle(Vector3.UnitZ, -0.75f * Lean * k);   // it rises with every push; the eyes stay level while the body rolls
        if (W.Lie > 0)
        {
            P.Hips.Y -= rest * (1 - MathF.Cos(lie1)); P.Hips.Z += (rest - 1.5f) * MathF.Sin(lie1); P.NeckShift = new Vector3(0, 0.38f, -0.54f) * k * (1 - Treads);   // the head runs up its collar: at rest it sits low before the chest, lying down that is under it
            float back = (0.7f * lie1 + Rad * 24 * k * (1 - 0.5f * Dived) * (1 - Treads)) * 1.2f; Bend(Rig.Neck1, -0.35f * back); Bend(Rig.Neck2, -0.36f * back); Bend(Rig.Head, -0.29f * back);
        }
        else { float up = Rad * W.NeckUp * (0.18f + 0.82f * afloat1) + 0.25f * Math.Clamp(-slant, -1, 1) * (1 - afloat1), level = (up - swimPitch) * afloat1 + Rad * W.Level;   /* under water the neck is stretched out and leads the way */ Bend(Rig.Neck1, -up * k); Bend(Rig.Neck2, 0.45f * level * k); Bend(Rig.Head, 0.55f * level * k); }
        if (leapOn > 0.01f && !C.Machine) { float bow = (-0.26f * MathF.Max(0, leapAt) + 0.30f * (1 - MathF.Abs(leapAt)) + 0.05f * MathF.Max(0, -leapAt)) * leapOn; Bend(Rig.Spine1, 0.5f * bow); Bend(Rig.Spine2, 0.5f * bow); Pose.Turn[Rig.Spine1] *= Quaternion.CreateFromAxisAngle(Vector3.UnitY, 0.22f * leapOn * MathF.Sin(time * 1.7f * MathF.Max(0.35f, soft) + Stroke)); }
        if (wave[(int)Species].Tip > 0) SwimWave(true);
        if (!C.Machine) { float f = seaFore.X * k * afloat1 * (four && Rig.Tail.Length == 0 ? 0.7f : 1); Bend(Rig.Spine1, 0.35f * f); Bend(Rig.Spine2, 0.35f * f); Bend(Rig.Chest, 0.3f * f); Bend(Rig.Neck1, -0.6f * f); { float surge = (Species == Species.Skritch ? 0.045f : Species == Species.Gormaul ? 0.05f : 0.11f) * strength * k * afloat1, t2 = (Species == Species.Gormaul ? 1 : 2) * Num.Tau * Stroke; /* with each stroke a small heave goes from the hips through the back */ Bend(Rig.Hips, surge * MathF.Sin(t2)); Bend(Rig.Spine2, surge * MathF.Sin(t2 + 1.1f)); Bend(Rig.Chest, surge * MathF.Sin(t2 + 1.6f)); Bend(Rig.Neck1, -1.2f * surge * MathF.Sin(t2 + 0.9f)); } /* the head stays steadier than the back */ }
    }
    /// <summary>The roll of the body with the stroke, against the tail.</summary>
    float Lean => water[(int)Species].Roll * strength * MathF.Sin(Num.Tau * (Stroke + 0.25f)) * (leaps ? 0.2f : 1);
    void Bend(int bone, float x) => Pose.Turn[bone] *= Quaternion.CreateFromAxisAngle(Vector3.UnitX, x);

    float waveTop, waveLong; Quaternion waveHips; float waveDir;
    /// <summary>Sideways place of the body's middle line at z of the resting pose. Nothing at the neck, so that the head is steady.</summary>
    float Line(float z)
    {
        var V = wave[(int)Species]; float u = (waveTop - z) / waveLong, uh = (waveTop - Rig.At[Rig.Hips].Z) / waveLong, a0 = (V.Hips - V.Tip * MathF.Pow(uh, V.Power)) / uh; u = MathF.Max(0, u);
        return (strength * (1 - 0.3f * Dived) * (a0 * u * (1 - u) + V.Tip * MathF.Pow(u, V.Power)) * MathF.Sin(Num.Tau * (Stroke - V.Waves * u)) + 0.5f * 0.55f * curve * u * u * waveLong) * Swim;
    }
    /// <summary>Each joint turns about the upright of the world by the change in the direction of the line: first from the hips to the neck, later (after the springs of the tail) from the hips to the tip.</summary>
    void SwimWave(bool front)
    {
        var P = Pose; var tail = Rig.Tail; int n = tail.Length; var V = wave[(int)Species];
        if (front)
        {
            float tip = Rig.At[tail[n - 1]].Z + Rig.Rest[tail[n - 1]].Z; waveTop = Rig.At[Rig.Neck1].Z; waveLong = waveTop - tip; Span<int> b = stackalloc int[] { Rig.Hips, Rig.Spine1, Rig.Spine2, Rig.Chest, Rig.Neck1 }; float d = 0; var q = Quaternion.Identity;
            for (int i = 0; i < 4; i++) { float z1 = Rig.At[b[i + 1]].Z, z2 = Rig.At[b[i]].Z, to = MathF.Atan2(Line(z1) - Line(z2), z1 - z2); About(b[i], to - d, ref q); d = to; if (i == 0) { waveDir = to; waveHips = q; } }
            About(Rig.Neck1, -d, ref q); P.Hips.X += Line(Rig.At[Rig.Hips].Z); return;
        }
        float dir = waveDir; var at = waveHips;
        for (int i = 0; i < n; i++)
        {
            float z1 = Rig.At[tail[i]].Z, z2 = i + 1 < n ? Rig.At[tail[i + 1]].Z : z1 + Rig.Rest[tail[i]].Z, to = MathF.Atan2(Line(z1) - Line(z2), z1 - z2); P.Turn[tail[i]] = Quaternion.Slerp(P.Turn[tail[i]], Quaternion.CreateFromAxisAngle(Vector3.UnitX, (i == 0 ? V.Root - swimPitch : V.Each) - 0.045f * Dived /* under water it hangs a little: seen from behind it stood before the whole body */), Swim); About(tail[i], to - dir, ref at); dir = to; if (clipBone != null && i < 10) P.Turn[tail[i]] *= Quaternion.Slerp(Quaternion.Identity, ClipOf(14 + i), Swim); Bend(tail[i], 1.3f * seaAft.X * Swim * (1 - Dived) / n);
        }
    }
    void About(int bone, float angle, ref Quaternion at) { var up = Vector3.Transform(Vector3.UnitY, Quaternion.Conjugate(at)); Pose.Turn[bone] = Quaternion.CreateFromAxisAngle(up, angle) * Pose.Turn[bone]; at *= Pose.Turn[bone]; }

    /// <summary>A limb in the water, blended over the limb that stands (degrees: forward, outward, elbow or knee).</summary>
    void SwimLimb(Rig.Limb l)
    {
        if (C.Machine && !l.Fore)   // no stroke: both legs locked out straight behind, close together, the thrusters at their ends
        {
            var h = Pose.Q[Rig.Hips]; var back = Vector3.Normalize(Vector3.Transform(new Vector3((l.Left ? -1 : 1) * 0.10f, -1, -0.06f), h)); var to = Vector3.Lerp(Pose.P[l.End], Pose.P[l.Upper] + 0.985f * l.Length * back, Swim); var turn = Quaternion.Slerp(Pose.Q[l.End], h * Quaternion.CreateFromAxisAngle(Vector3.UnitX, 1.25f), Swim); Pose.Reach(l, to, turn); if (l.Toe >= 0) Pose.Bone(l.Toe); return;
        }
        float half = l.Left ? 0 : 0.5f, a = Num.Tau * (Stroke + half), s = MathF.Sin(a), c = MathF.Cos(a), k = strength, k2 = 0.55f + 0.45f * MathF.Min(1.2f, k), fin = MathF.Max(brake, MathF.Max(0, (l.Left ? 1 : -1) * curve)), arm, raise, elbow, hip, knee, spread = 4;
        switch (Species)
        {
            case Species.Gormaul:
                {   /* at the surface the legs kick with the arms (Pull places the hands), under water arms and legs go by angles */
                    Paddle(Stroke + half, k, out arm, out raise, out elbow, out hip, out knee); Breast(Stroke, out float a2, out float r2, out float e2, out float h2, out float n2); float go = Num.Smooth(0.45f, 0.85f, k), legs = MathF.Max(go, Dived);
                    arm = Num.Lerp(arm, a2, Dived); raise = Num.Lerp(raise, r2, Dived); elbow = Num.Lerp(elbow, e2, Dived); hip = Num.Lerp(hip, h2, legs); knee = Num.Lerp(knee, n2, legs); fin = 0; break;
                }
            case Species.Skritch: arm = -8 + 30 * s * k2; raise = 6 + 8 * MathF.Max(0, -c); elbow = 40 + 30 * MathF.Max(0, c) * k2; hip = -42 - 24 * s * k2; knee = 8 + 38 * MathF.Max(0, -c) * k2; break;   // a rat paddles with all four, quick and close under the body, the hind foot against the forefoot
            case Species.Ferrox: arm = Num.Lerp(-14, 55, Treads); raise = Num.Lerp(-24, 12, Treads); elbow = Num.Lerp(-68, 45, Treads); hip = 38; knee = -96; spread = -27; fin = 0; break;   // no stroke: legs locked straight behind, arms along the flanks
            default: arm = -40 + 20 * s * k2; raise = 8 + 10 * MathF.Max(0, -c) * k2; elbow = 62 + 22 * MathF.Max(0, c) * k2; hip = -74 + 6 * s * k2; knee = -4 + 9 * MathF.Max(0, c) * k2; break;   // the legs trail beside the root of the tail
        }
        arm += ((Species == Species.Skritch ? 25 : 10) - arm) * fin; raise += (50 - raise) * fin; elbow += (22 - elbow) * fin;   // the small arms work as fins: the inner one in a turn, both to slow down
        if (leapOn > 0.01f && !C.Machine)   // out of the water: flung up on the way up, drawn in at the top, stretched ahead for the dive; the limbs never stand still
        {
            float rise1 = MathF.Max(0, leapAt), fall1 = MathF.Max(0, -leapAt), top = 1 - rise1 - fall1, wag = 14 * MathF.Sin(time * 3.4f * MathF.Max(0.35f, soft) + (l.Left ? 0 : 2.3f)), by = (Species == Species.Gormaul ? 0.97f : 0.88f) * leapOn; bool ape = Species == Species.Gormaul;
            arm += ((ape ? 150 : four ? 70 : 40) * rise1 + (ape ? l.Left ? 128 : 62 : 35) * top + (ape ? 172 : four ? 95 : 62) * fall1 + wag - arm) * by; raise += ((ape ? 34 : 20) * rise1 + (ape ? 24 : 46) * top + (ape ? 5 : 10) * fall1 - raise) * by; elbow += (18 * rise1 + (ape ? 84 : 58) * top + 8 * fall1 + 0.5f * wag - elbow) * by; hip += (-34 * rise1 + (ape ? 66 : 34) * top - 22 * fall1 - wag - hip) * by; knee += (14 * rise1 + (ape ? 104 : 72) * top + 12 * fall1 + 0.6f * wag - knee) * by;
        }
        float side = l.Left ? 1 : -1; if (l.Fore) { To(l.Upper, Pose.Euler(-Rad * arm, 0, side * Rad * raise)); To(l.Lower, Pose.Euler(-Rad * elbow, 0, 0)); To(l.End, Quaternion.Identity); }
        else { To(l.Upper, Pose.Euler(-Rad * hip, 0, side * Rad * spread)); To(l.Lower, Pose.Euler(Rad * knee, 0, 0)); To(l.End, Pose.Euler(C.Machine ? 0.9f : 0.75f, 0, 0)); }
        if (l.Toe >= 0) { To(l.Toe, Quaternion.Identity); }
        if (l.Fore && clipBone != null) { int k0 = l.Left ? 8 : 11; for (int i = 0; i < 3; i++) { int b = i == 0 ? l.Upper : i == 1 ? l.Lower : l.End; Pose.Turn[b] *= Quaternion.Slerp(Quaternion.Identity, ClipOf(k0 + i), Swim); Pose.Bone(b); } if (l.Toe >= 0) Pose.Bone(l.Toe); }
        if (l.Fore && Species == Species.Gormaul) Pull(l);
    }
    void To(int bone, Quaternion q) { Pose.Turn[bone] = Quaternion.Slerp(Pose.Turn[bone], q, Swim); Pose.Bone(bone); }
    /// <summary>Height of the water in the picture's own measure (radii over Root), set by Breathe.</summary>
    float waterAt;
    /// <summary>One breast stroke of the hands: outward, under the water's surface, ahead of the shoulder (radii). Out and down with weight, in under the chest, ahead again, and a long glide.</summary>
    static readonly (float At, Vector3 Hand)[] pull = { (0, new(0.42f, -0.24f, 1.05f)), (0.18f, new(0.95f, -0.30f, 0.85f)), (0.36f, new(1.15f, -0.52f, 0.30f)), (0.52f, new(0.60f, -0.62f, 0.22f)), (0.66f, new(0.32f, -0.42f, 0.60f)), (0.80f, new(0.36f, -0.26f, 1.02f)) };
    static Vector3 PullAt(float turns)
    {
        float u = turns - MathF.Floor(turns); int n = pull.Length, i = n - 1; while (pull[i].At > u) i--; float t0 = pull[i].At, t1 = i + 1 < n ? pull[i + 1].At : 1, q = (u - t0) / (t1 - t0); Vector3 a = pull[(i + n - 1) % n].Hand, b = pull[i].Hand, c = pull[(i + 1) % n].Hand, d = pull[(i + 2) % n].Hand;
        return 0.5f * (2 * b + (c - a) * q + (2 * a - 5 * b + 4 * c - d) * q * q + (3 * b - a - 3 * c + d) * q * q * q);
    }
    /// <summary>GORMAUL at the surface: the hands are put where the stroke wants them, counted from the water and not from the body. (He crawled over-arm: one hand or the other was in the air all the time, 1.2 R high.) At rest they scull before the chest.</summary>
    void Pull(Rig.Limb l)
    {
        float on = Swim * (1 - Dived) * (1 - leapOn); if (on < 0.01f) return; float side = l.Left ? 1 : -1, go = Num.Smooth(0.45f, 0.85f, strength), w = Num.Tau * Stroke + (l.Left ? 0 : 1.2f); var idle = new Vector3(0.78f + 0.12f * MathF.Sin(w), -0.42f + 0.06f * MathF.Cos(w), 0.62f + 0.10f * MathF.Cos(w)); var p = Vector3.Lerp(idle, PullAt(Stroke), go); var s = Pose.P[l.Upper];
        var to = new Vector3(side * p.X, waterAt + p.Y, s.Z + p.Z); Pose.Reach(l, Vector3.Lerp(Pose.P[l.End], to, on), Pose.Q[l.End]); if (l.Toe >= 0) Pose.Bone(l.Toe);
    }
    /// <summary>GORMAUL under water: both arms sweep out and back together, a glide, a frog's kick.</summary>
    static void Breast(float turns, out float arm, out float raise, out float elbow, out float hip, out float knee)
    {
        float u = turns - MathF.Floor(turns);
        if (u < 0.34f) { float v = u / 0.34f, s = MathF.Sin(MathF.PI * v); arm = 75 - 60 * (1 - (1 - v) * (1 - v)); raise = 6 + 44 * s; elbow = 15 + 80 * v * v; } else if (u < 0.52f) { float v = (u - 0.34f) / 0.18f, e = v * v * (3 - 2 * v); arm = 15 + 60 * e; raise = 6; elbow = 95 - 80 * e; } else { arm = 75; raise = 6; elbow = 15; }
        if (u < 0.3f) { hip = -18; knee = 12; } else if (u < 0.5f) { float v = (u - 0.3f) / 0.2f; hip = -18 + 60 * v; knee = 12 + 95 * v; } else if (u < 0.66f) { float v = (u - 0.5f) / 0.16f; hip = 42 - 60 * v; knee = 107 - 95 * v; } else { hip = -18; knee = 12; }
    }
    /// <summary>One arm of a dog's paddle: a long pull down and back under the body, a quick way forward close under the chest; the leg of the same side kicks against it.</summary>
    static void Paddle(float turns, float k, out float arm, out float raise, out float elbow, out float hip, out float knee)
    {
        float u = turns - MathF.Floor(turns), z = Math.Clamp(0.45f + 0.6f * k, 0.45f, 1), q = Num.Tau * turns + MathF.PI;
        if (u < 0.6f) { float v = u / 0.6f, e = v * v * (3 - 2 * v); arm = 42 - 68 * e; elbow = 8 + 34 * MathF.Sin(MathF.PI * v); raise = -2 - 14 * MathF.Sin(MathF.PI * v); }
        else { float v = (u - 0.6f) / 0.4f; arm = -26 + 68 * v * v * v; elbow = 8 + 62 * MathF.Sin(MathF.PI * v); raise = -2 - 10 * MathF.Sin(MathF.PI * v); }
        arm = 14 + (arm - 14) * z; elbow = 22 + (elbow - 22) * z; hip = -34 + 24 * MathF.Sin(q) * z; knee = 34 + 34 * MathF.Max(0, MathF.Cos(q)) * z;
    }
}
