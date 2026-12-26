using System;
using System.Numerics;
using Deepmaw.Core.Combat;

namespace Deepmaw.Core.Body;

/// <summary>What gives each species a manner of its own: how it strikes, stomps and throws, whom its eyes follow, and what it does when it has nothing to do.</summary>
public sealed partial class Mover
{
    // ---------------------------------------------------------------- blows
    /// <summary>One blow: b the wind-up (0..1, gone at contact), g the blow itself (0 to 1 at contact, held, then let go). DEEPMAW rams with its skull from the side, FERROX punches straight like a piston, GORMAUL brings both fists down from above, SKRITCH rises and rakes down, one paw after the other. Fists go where the victim is.</summary>
    void Strike(Fighter f)
    {
        if (!striking) { striking = true; Strokes++; strikeSide = f.Parts.ArmLeft(true) && (strikeSide < 0 || !f.Parts.ArmLeft(false)) ? 1 : -1; } float s = strikeSide, b = 0, g;
        if (f.Phase == Phase.Reach) { g = Num.Smooth(f.Wind, f.Contact, f.T); b = Num.Smooth(0, (Species == Species.Skritch && Looms ? 0.72f : 0.85f) * f.Wind, f.T) * (1 - g); } else g = f.Phase == Phase.Hold ? 1 : 1 - Num.Smooth(0, 1, f.PhaseU);
        switch (Species)
        {
            case Species.Ferrox:
                act.ArmLeftOnly = s; act.Twist += s * (0.62f * b - 0.6f * g); act.Bow += -0.06f * b + 0.24f * g; act.Forward += -0.08f * b + 0.24f * g; act.Crouch += 0.1f * b; act.ArmsUp += 0.75f * b + 1.42f * g; act.Elbow += 1.35f * b - 0.15f * g; act.ArmsOut += 0.12f * b; act.NeckY -= s * (0.45f * b - 0.45f * g); Lower(g); if (s > 0) act.FistLeft = g; else act.FistRight = g; break;
            case Species.Gormaul:
            {
                bool left = f.Parts.ArmLeft(true), right = f.Parts.ArmLeft(false); float up = MathF.Max(b, g); fists = up; if (left) act.FreeLeft = up; if (right) act.FreeRight = up;
                act.Rear += 0.62f * b + 0.2f * g; act.ArmsUp += 2.35f * b + 0.75f * g; act.Elbow += 0.55f * b; act.ArmsOut += -0.12f * up; act.Bow += -0.22f * b + 0.36f * g; act.Forward += 0.2f * g; act.NeckX += -0.25f * b + 0.2f * g; act.Jaw += 0.5f * b + 0.75f * g; act.Crouch += 0.1f * g; Lower(g); act.FistLeft = act.FistRight = 0.9f * g; break;
            }
            case Species.Skritch:
            {
                float first = f.Phase == Phase.Reach ? g : 1 - Num.Smooth(0, 0.5f, f.Phase == Phase.Hold ? 0.4f * f.PhaseU : 0.4f + 0.6f * f.PhaseU), then = f.Phase == Phase.Reach ? 0 : f.Phase == Phase.Hold ? Num.Smooth(0.1f, 0.9f, f.PhaseU) : g, up = MathF.Max(b, g);
                act.FreeLeft = act.FreeRight = up; act.Rear += 0.62f * b + 0.24f * g; act.Forward += -0.1f * b + 0.75f * g; act.Bow += 0.22f * g; Lower(g); if (s > 0) { act.FistLeft = 0.9f * first; act.FistRight = 0.9f * then; } else { act.FistRight = 0.9f * first; act.FistLeft = 0.9f * then; } act.ArmsUp += 1.5f * b + 0.9f * g; act.ArmsOut += 0.75f * b; act.Twist += s * (0.4f * b - 0.5f * first + 0.55f * then); act.Side -= s * 0.12f * (first - then); act.NeckX -= 0.15f * up; act.Jaw += 0.55f * up; if (s > 0) { act.UpLeft = 0.5f * first; act.UpRight = 0.5f * then; } else { act.UpRight = 0.5f * first; act.UpLeft = 0.5f * then; } break;
            }
            default:
                act.Twist += s * (0.78f * b - 0.55f * g); act.Side += s * (0.32f * b - 0.2f * g); act.Bow += -0.3f * b + 0.24f * g; act.Forward += -0.2f * b + 0.3f * g; act.Crouch += 0.2f * b; act.NeckY += s * (1.0f * b - 0.7f * g); act.NeckX += -0.4f * b + 0.12f * g; act.ArmsUp += 0.55f * b; act.ArmsOut += 0.4f * b; act.Tail -= s * 0.2f * (b - g); act.Grip = hasAim ? 0.6f * g : 0; act.Jaw *= 1 - MathF.Max(b, g); break;   // its arms are too short: the skull comes round from the side, jaws shut
        }
    }
    /// <summary>The back bends and the knees give for a victim whose trunk is low.</summary>
    void Lower(float k) { if (!hasAim) return; float deep = Num.Clamp01((1.15f - (aim.Y - Root.Y) / Scale) / 0.9f); act.Bow += 0.5f * deep * k; act.Crouch += 0.2f * deep * k; act.Rear -= four ? 0.2f * deep * k : 0; }
    /// <summary>0..1: beaten, but alive: it sinks down and hangs its head.</summary>
    public float Droop; float droops, guard;
    /// <summary>Guard, to be told from standing at a glance and from behind: DEEPMAW low with its skull tucked behind raised claws, FERROX with its arm plates closed before it, GORMAUL up with both fists before its face, SKRITCH flat on the ground, a hedge of quills.</summary>
    void Shield(float k)
    {
        switch (Species)
        {
            case Species.Ferrox: act.Crouch += 0.24f * k; act.Bow += 0.16f * k; act.ArmsUp += 1.55f * k; act.Elbow += 1.25f * k; act.ArmsOut -= 0.34f * k; act.NeckX += 0.2f * k; break;
            case Species.Gormaul: act.Rear += 0.62f * k; act.FreeLeft = act.FreeRight = MathF.Max(act.FreeLeft, k); act.ArmsUp += 1.75f * k; act.Elbow += 1.0f * k; act.ArmsOut -= 0.18f * k; act.Bow += 0.3f * k; act.NeckX += 0.3f * k; act.Crouch += 0.08f * k; break;
            case Species.Skritch: act.Crouch += 0.2f * k; act.Bow += 0.3f * k; act.NeckX += 0.35f * k; act.Tail += 0.05f * k; act.Jaw += 0.35f * k; break;
            default: act.Crouch += 0.3f * k; act.Bow += 0.34f * k; act.NeckX += 0.42f * k; act.ArmsUp += 1.5f * k; act.Elbow += 0.9f * k; act.ArmsOut += 0.22f * k; act.Tail += 0.03f * k; break;
        }
    }
    /// <summary>A fist laid on the victim, as far as the arm reaches.</summary>
    Vector3 Fist(Rig.Limb l, Vector3 fist, float k)
    {
        if (Clasp(l, ref fist)) return fist; if (k <= 0 || !hasAim && !stuffs) return fist; var a = Pose.P[l.Upper]; var d = ToModel(stuffs ? l.Left ? mealL : mealR : aim) - a; float far = d.Length(); if (far < 1e-3f) return fist; return Vector3.Lerp(fist, a + d * MathF.Min(1, 0.97f * l.Length / far), k);
    }
    float cheerT = -1, cheerLong; int stamped;
    /// <summary>A machine does not roar: it throws its cannons up one after the other, stamps, its core flares with every stamp and steam hammers in its plates. The others roar.</summary>
    public void Cheer(float seconds) { if (Species != Species.Ferrox) { Roar(seconds); return; } cheerT = 0; cheerLong = seconds; stamped = 0; }
    void Cheers(float slow, float dt)
    {
        if (cheerT < 0) return; cheerT += dt; float k = Num.Smooth(0, 0.25f / slow, cheerT) * (1 - Num.Smooth(cheerLong - 0.4f, cheerLong, cheerT)), beat = cheerT * 1.5f * slow, u = beat - MathF.Floor(beat); int n = (int)beat; if (cheerT >= cheerLong) { cheerT = -1; return; }
        if (n > stamped) { stamped = n; squash.V -= 1.9f * MathF.Max(0.4f, soft); rattle.V += 4 * soft; neckX.V += 1.2f * soft; }   /* down comes the foot */
        float up = Num.Smooth(0.1f, 0.6f, u) * (1 - Num.Smooth(0.85f, 1, u)), side = n % 2 == 0 ? 1 : -1; act.ArmsUp += k * (1.1f + 0.5f * up); act.ArmsOut += 0.55f * k; act.Elbow += 0.35f * k * (1 - up); act.Bow -= 0.16f * k; act.NeckX -= 0.22f * k; act.NeckY += 0.3f * side * up * k; act.Twist += 0.24f * side * up * k; act.Side += 0.06f * side * up * k; act.Crouch += 0.1f * k * (1 - up); act.Jaw += 0.7f * k * up; act.Shake += 0.4f * k; if (side > 0) act.UpLeft += 0.5f * up * k; else act.UpRight += 0.5f * up * k; feast = MathF.Max(feast, k * (0.45f + 0.55f * (1 - u)));
    }
    float warn, warnT;
    /// <summary>The big attack is announced (rules: Fighter.Warns), to be read from the front: GORMAUL up on two legs beats its breast; FERROX opens its arms and glows; DEEPMAW rears its head with its jaws wide open, then sinks; SKRITCH arches its back with every quill up and hisses.</summary>
    void Warn(Fighter f, float slow, float dt)
    {
        warn = Num.Damp(warn, f.Warns > 0 ? 1 : 0, f.Warns > 0 ? 8 * slow : 12, dt); if (warn < 0.01f) { warn = warnT = 0; return; } warnT += dt; float k = warn, u = f.Warns, low = (f.Coming == Coming.Ray ? 0 : f.Coming == Coming.Leap ? Num.Smooth(0.05f, 0.4f, u) : Num.Smooth(0.72f, 1, u)) * k /* the last moment: it gathers itself to go */, high = k - low;
        /* a leap is to be seen by its crouch, long before it comes; a ray by the breath: head far back, breast out, the glow growing until it fires */
        if (f.Coming == Coming.Leap) { act.Crouch += 0.16f * low; act.Bow += 0.14f * low; act.NeckX -= 0.2f * low; act.Forward -= 0.14f * low; act.Shake += 0.25f * low; act.ArmsOut += 0.3f * low; }
        else if (f.Coming == Coming.Ray) { float draw = Num.Smooth(0, 0.8f, u) * k; act.NeckX -= 0.3f * draw; act.Bow -= 0.14f * draw; act.Forward -= 0.1f * draw; act.Shake += 0.35f * draw; feast = MathF.Max(feast, draw); }
        switch (Species)
        {
            case Species.Gormaul: act.Rear += 0.62f * high; act.Drum = MathF.Max(act.Drum, f.Coming == Coming.Ray ? 0 : high); act.Bow += -0.12f * high + 0.3f * low; act.NeckX += -0.24f * high + 0.1f * low; act.Jaw += 0.8f * high + 0.3f * low; act.Crouch += 0.16f * low; act.NeckY += 0.14f * high * MathF.Sin(warnT * 5 * slow); break;
            case Species.Ferrox: act.ArmsOut += 0.95f * high; act.ArmsUp += 0.7f * high; act.Elbow += 0.7f * high; act.Bow += -0.14f * high + 0.34f * low; act.Crouch += 0.08f * high + 0.24f * low; act.Shake += 0.5f * k; act.NeckX -= 0.1f * high; feast = MathF.Max(feast, 0.75f * u * k); break;
            case Species.Skritch: act.Crouch += 0.18f * low; act.Bow += 0.3f * high; act.NeckX += -0.35f * high + 0.15f * low; act.Jaw += 0.85f * k + 0.05f * k * MathF.Sin(warnT * 40); act.Tail += 0.09f * high * MathF.Sin(warnT * 11 * slow); act.NeckY += 0.16f * high * MathF.Sin(warnT * 7 * slow); feast = MathF.Max(feast, 0.45f * k); break;
            default: act.Bow += -0.3f * high + 0.3f * low; act.NeckX += -0.42f * high + 0.2f * low; act.Jaw += 1.1f * high + 0.4f * low; act.ArmsOut += 0.8f * high; act.ArmsUp += 0.5f * high; act.Crouch += 0.26f * low; act.Forward -= 0.12f * low; act.Tail += 0.05f * high * MathF.Sin(warnT * 6 * slow); act.NeckY += 0.2f * high * MathF.Sin(warnT * 4 * slow); feast = MathF.Max(feast, 0.5f * k); break;
        }
    }
    /// <summary>GORMAUL beats its breast: one fist lies on it, knuckles first, while the other swings out. Set by places, not by angles, so that it fits the arms of every form.</summary>
    void Beat(Rig.Limb l)
    {
        float s = l.Left ? 1 : -1, p = (roarT >= 0 ? roarT : warnT) * 2.6f * (0.45f + 0.55f * soft), u = p + (l.Left ? 0 : 0.5f); u -= MathF.Floor(u); float on = u < 0.3f ? Num.Smooth(0, 0.3f, u) : 1 - Num.Smooth(0.42f, 1, u), k = act.Drum;
        var c = Pose.Q[Rig.Chest]; var mid = Pose.P[Rig.Chest]; var a = Pose.P[l.Upper]; var to = Vector3.Lerp(mid + Vector3.Transform(new(s * 0.95f, -0.2f, 0.95f), c), mid + Vector3.Transform(new(s * 0.22f, -0.26f, 0.6f), c), on); var q = c * Pose.Euler(Num.Lerp(0.5f, 1.35f, on), s * -0.35f * on, 0);
        var d = to - Vector3.Transform(Palm(l), q) - a; float far = d.Length(); if (far < 1e-3f) return; Pose.Reach(l, Vector3.Lerp(Pose.P[l.End], a + d * MathF.Min(1, 0.97f * l.Length / far), k), Quaternion.Slerp(Pose.Q[l.End], q, k), Vector3.Transform(new Vector3(s * 0.8f, -0.6f, 0), c), k); if (l.Toe >= 0) Pose.Bone(l.Toe);
    }
    /// <summary>Bitten by one that lies: the head goes up high first, then down on it.</summary>
    void Down(Fighter f)
    {
        if (!aimLow || f.Attack is not (Attack.Chomp or Attack.Quick) || f.Phase != Phase.Reach) return; float b = Num.Smooth(0, 0.8f * MathF.Max(0.05f, f.Wind), f.T) * (1 - Num.Smooth(f.Wind, f.Contact, f.T)); act.NeckX -= 0.4f * b; act.Bow -= 0.22f * b; act.Rear += (four ? 0.35f : 0.12f) * b; act.Jaw += 0.4f * b;
    }
    /// <summary>GORMAUL throws: it gets both arms under its catch and stands up with it before it lets go.</summary>
    void Heave(Fighter f)
    {
        if (f.Attack == Attack.Throw && f.Phase == Phase.Recoil && !f.Missed)   /* it follows its own swing, and only then comes down on its hands again */
        {
            float q = f.PhaseU, k = 1 - Num.Smooth(0.35f, 0.95f, q), over = Num.Smooth(0, 0.3f, q) * k; act.FreeLeft = act.FreeRight = MathF.Max(act.FreeLeft, k); act.ArmsUp += 1.9f * k - 0.5f * over; act.Rear += (four ? 0.45f : 0.1f) * k; act.Bow += -0.2f * (k - over) + 0.3f * over; act.Forward += 0.16f * over; act.Twist -= 0.25f * over; act.NeckX -= 0.15f * k; act.Jaw += 0.5f * k; return;
        }
        if (f.Attack != Attack.Throw || f.Phase != Phase.Hold) return; float u = f.PhaseU, up = Num.Smooth(0.25f, 0.8f, u) * (1 - Num.Smooth(0.9f, 1, u)), on = Num.Smooth(0, 0.25f, u); act.FreeLeft = act.FreeRight = MathF.Max(act.FreeLeft, on); act.ArmsUp += 0.6f * on + 1.1f * up; act.Rear += 0.12f * on + 0.5f * up; act.Bow -= 0.2f * up; act.Twist += 0.35f * up * MathF.Sin(u * 5);
    }
    /// <summary>The leap that ends in a stomp: drawn together on the way up, spread and stiff on the way down.</summary>
    bool stomped;
    void Leap(Monster m, Fighter f, float r)
    {
        if (stomped && !m.Air) { stomped = false; squash.V -= 3.4f * MathF.Max(0.4f, soft); lean.V += 1.6f * soft; neckX.V += 2.6f * soft; } /* the whole weight goes into the knees */ if (!f.Stomping || !m.Air) return; stomped = true; float down = Num.Smooth(4 * r, -10 * r, m.Vy); if (four) act.Rear += 0.5f * (1 - down) - 0.16f * down; /* up like a horse, down on its fists */ act.Bow += (four ? -0.06f : 0.34f) * (1 - down) - (four ? -0.22f : 0.36f) * down; act.NeckX += four ? 0 : 0.2f * down - 0.2f * (1 - down); act.NeckX += -0.15f * (1 - down) + 0.25f * down; act.ArmsUp += 0.9f * (1 - down) + 1.5f * down; act.ArmsOut += 0.2f + 0.8f * down; act.Elbow += 0.6f * (1 - down); act.Jaw += 0.7f * down; act.FreeLeft = act.FreeRight = 1; act.Tail += 0.04f * MathF.Sin(time * 5);
    }

    /// <summary>Thrown: it turns once about its length on the way, slowly, for a giant is in the air for seconds, and lands as it was.</summary>
    void Tumble(Monster m, Fighter f, float r)
    {
        if (f is not { Flying: true } || !m.Air) { flew = 0; tumble = 0; return; } flew = MathF.Max(flew, MathF.Max(0.3f * r, m.Vy)); float u = Num.Clamp01((flew - m.Vy) / (2 * flew)); tumble = Num.Tau * Num.Smooth(0, 0.96f, u); if (tumble < 0.01f || tumble > Num.Tau - 0.01f) return;
        var hub = Pose.P[Rig.Spine2]; var q = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, (m.Id & 1) == 0 ? tumble : -tumble); Pose.Turn[Rig.Hips] = q * Pose.Turn[Rig.Hips]; var hip = Pose.P[Rig.Hips]; Pose.Hips += Vector3.Transform(hip - hub, q) + hub - hip; Pose.Solve();
    }
    float burstT, rolls, thrown = 1;
    /// <summary>It bursts out of the deep (rules: Monster.Burst): stretched out with its arms laid back and its jaws open on the way up, flung wide and rolling over at the top, then drawn together and nose first back into the sea.</summary>
    void OutOfTheDeep(Monster m, float r, float slow, float dt)
    {
        if (m.Burst <= 0 || !m.Air) { burstT = 0; rolls = Num.Damp(rolls, 0, 3 * slow, dt); return; } if (burstT == 0) thrown = rng.Chance(0.5f) ? 1 : -1; burstT += dt; float k = m.Burst, g = Growth.Gravity(r), v = m.Vy / MathF.Sqrt(2 * g * 2.7f * r) /* 1 leaving the water, 0 at the top, -1 back */, up = Num.Smooth(0.25f, 0.8f, v) * k, top = (1 - Num.Smooth(0.25f, 0.75f, MathF.Abs(v))) * k, down = Num.Smooth(0.2f, 0.7f, -v) * k;
        rolls = Num.Damp(rolls, thrown * (Species == Species.Ferrox ? 0.22f : 0.7f) * MathF.Max(top, 0.6f * down), 4 * slow, dt);
        act.Jaw += 1.0f * up + 0.7f * top; act.NeckX += -0.3f * up - 0.12f * top + 0.35f * down; act.Bow += -0.22f * up - 0.16f * top + 0.3f * down; act.ArmsOut += 0.15f * up + 1.1f * top + 0.2f * down; act.ArmsUp += -0.5f * up + 0.9f * top + 1.3f * down; act.NeckY += 0.35f * thrown * top * MathF.Sin(burstT * 9 * slow); act.Twist += 0.25f * thrown * top; act.Tail += (0.07f * up + 0.05f * top) * MathF.Sin(burstT * 10 * slow); act.Shake += 0.4f * up;
    }

    // ---------------------------------------------------------------- eyes
    Vector3 watched; bool watches; float eyeY, eyeX; int eyeL = -2, eyeR;
    /// <summary>Before Update: the one its eyes follow in this picture (a rival's head).</summary>
    public void Watch(Vector3 world) { watched = world; watches = true; }
    /// <summary>Where the head should look, in degrees; false if there is nobody or it stands behind.</summary>
    bool Heed(out float yaw, out float pitch)
    {
        yaw = pitch = 0; if (!watches) return false; var d = ToModel(watched) - Pose.P[Rig.Head]; float flat = MathF.Sqrt(d.X * d.X + d.Z * d.Z); if (flat < 0.05f) return false; yaw = MathF.Atan2(d.X, d.Z) / Rad; pitch = -MathF.Atan2(d.Y, flat) / Rad; return MathF.Abs(yaw) < 125;
    }
    /// <summary>The eyes go ahead of the head and do the rest it has not turned yet.</summary>
    void Eyes(bool heeds, float yaw, float pitch, float dt)
    {
        if (eyeL == -2) { eyeL = Rig.Find("eye_L"); eyeR = Rig.Find("eye_R"); } if (eyeL < 0 || eyeR < 0) return; float y = heeds ? yaw - lookY.X : 1.4f * (lookToY - lookY.X), x = heeds ? pitch - lookX.X : 0; eyeY = Num.Damp(eyeY, Math.Clamp(y, -22, 22), 22, dt); eyeX = Num.Damp(eyeX, Math.Clamp(x, -12, 12), 22, dt); var q = Pose.Euler(Rad * eyeX, Rad * eyeY, 0); Pose.Turn[eyeL] = q; Pose.Turn[eyeR] = q; watches = false;
    }

    // ---------------------------------------------------------------- nothing to do
    float bored = -1, boredFor, nextBored = 6; int habit; bool struckGround;
    /// <summary>0..1: how far it is taken up with one of its habits.</summary>
    /// <summary>For pictures: which of its two habits it shows; -1: as it likes.</summary>
    public int Habit = -1;
    public float Bored { get; private set; }
    /// <summary>After six seconds without a wish each does something of its own, then now and again: DEEPMAW stretches and yawns, or snaps at its own lure; FERROX tests its joints; GORMAUL beats the ground with its fists; SKRITCH washes its face.</summary>
    void Idle(Monster m, Fighter f, float dt)
    {
        bool free = idle > 0 && Morsels == 0 && !watches /* somebody is near */ && Swim <= 0 && lying <= 0 && !m.Air && MathF.Abs(omega) < 0.2f && roarT < 0 && !m.In.Guard && wince < 0.05f && (f == null || !f.Busy && f.RayTime <= 0 && f.Holder < 0 && f.Stun <= 0 && f.Health > 0.4f); float slow = 0.45f + 0.55f * soft;
        if (!free) { nextBored = idle + 6; if (idle <= 0) nextBored = 6; if (bored >= 0) boredFor = MathF.Min(boredFor, bored + 0.25f); } else if (bored < 0 && idle > nextBored && fid < 0) { bored = 0; habit = Habit >= 0 ? Habit : rng.Int(2); boredFor = (Species == Species.Ferrox ? 4.2f : 5) / slow; }
        if (bored < 0) { Bored = 0; return; } bored += dt; if (bored >= boredFor) { bored = -1; Bored = 0; nextBored = idle + rng.Range(7, 14); return; }
        float left = boredFor - bored, e = Num.Smooth(0, 0.5f / slow, bored) * Num.Smooth(0, 0.6f / slow, left), t = bored * slow; if (!free) e = Num.Smooth(0, 0.25f, left) * Bored; Bored = e;
        switch (Species)
        {
            case Species.Ferrox when habit == 1:
            {   // it sweeps the land with its sights: turn, stop, turn, stop, both cannons following, and lets off steam at the end
                float part = t % 1.1f, n = (int)(t / 1.1f), At = MathF.Sin(n * 2.2f), was = MathF.Sin((n - 1) * 2.2f), a = Num.Lerp(n < 1 ? 0 : was, At, Num.Smooth(0, 0.35f, part)); act.Twist += 0.42f * e * a; act.NeckY += 0.4f * e * a; act.NeckX -= 0.1f * e; act.ArmsUp += 1.1f * e; act.Elbow += 0.25f * e; act.Crouch += 0.08f * e; feast = MathF.Max(feast, 0.5f * e * (1 - Num.Smooth(0.2f, 1.1f, left))); break;
            }
            case Species.Gormaul when habit == 1:
            {   // it sits back, lifts a fist to its nose, sniffs at it and looks about
                float up = Bell(0.3f, 4.6f, t), sniff = MathF.Max(0, MathF.Sin(t * 7)) * up; act.FreeLeft = act.HandLeft = MathF.Max(act.HandLeft, e * Num.Smooth(0, 0.5f, up)); handLift = 1; handTurn = 1.2f; washes = new(0.06f, -0.24f, 0.16f); act.Rear += 0.12f * e; act.Crouch += 0.1f * e; act.NeckX += e * (0.22f * up - 0.07f * sniff); act.NeckY += 0.4f * e * MathF.Sin(t * 0.9f) * (1 - up); act.Side -= 0.05f * e; break;
            }
            case Species.Skritch when habit == 1:
            {   // up on its hind legs, paws before the chest, the nose goes round
                float up = Bell(0, 4.8f, t); act.Rear += 0.95f * e * Num.Smooth(0, 0.4f, up); act.Bow += 0.12f * e; act.FreeLeft = act.FreeRight = MathF.Max(act.FreeLeft, e); act.ArmsUp += 0.5f * e; act.Elbow += 1.5f * e; act.NeckY += 0.55f * e * MathF.Sin(t * 1.7f); act.NeckX += e * (0.62f + 0.07f * MathF.Sin(t * 15)); act.Jaw += 0.06f * e * MathF.Max(0, MathF.Sin(t * 15)); break;
            }
            case Species.Ferrox:
            {
                float beat = t % 0.9f, side = (int)(t / 0.9f) % 2 == 0 ? 1 : -1, k = e * Num.Smooth(0.05f, 0.2f, beat) * (1 - Num.Smooth(0.6f, 0.75f, beat)); act.NeckY += side * 0.62f * k; act.Twist += side * 0.16f * k; act.ArmLeftOnly = side; act.ArmsUp += 0.9f * k; act.Elbow += 0.8f * k * (0.5f + 0.5f * MathF.Sin(beat * 30)); act.Crouch += 0.05f * k; break;   // joint after joint, stop and go
            }
            case Species.Gormaul:
            {
                float p = t * 1.15f * Num.Tau, l = MathF.Max(0, MathF.Sin(p)), q = MathF.Max(0, -MathF.Sin(p)); act.FreeLeft = MathF.Max(act.FreeLeft, e * Num.Smooth(0, 0.35f, l)); act.FreeRight = MathF.Max(act.FreeRight, e * Num.Smooth(0, 0.35f, q)); act.UpLeft = 1.25f * l * e; act.UpRight = 1.25f * q * e; act.Rear += 0.1f * e; act.Twist += 0.14f * e * MathF.Sin(p); act.Side += 0.07f * e * MathF.Sin(p); act.NeckX -= 0.12f * e; act.Jaw += 0.35f * e; act.ArmsOut += 0.12f * e;
                bool on = MathF.Abs(MathF.Sin(p)) < 0.25f; if (on && !struckGround && e > 0.5f) { squash.V -= 0.9f; neckX.V += 0.8f; } struckGround = on; break;
            }
            case Species.Skritch:
            {
                float stroke = MathF.Sin(t * 13), over = MathF.Sin(t * 2.1f); act.Rear += 0.7f * e; act.Bow += 0.46f * e; act.NeckX += 0.5f * e; act.FreeLeft = act.FreeRight = MathF.Max(act.FreeLeft, e); act.HandLeft = act.HandRight = e; handLift = 1; handTurn = 0.9f; sat = e; washes = new(0, 0.1f + 0.13f * stroke, -0.06f + 0.05f * stroke); act.NeckY += 0.22f * over * e; act.Side += 0.06f * over * e; act.Jaw += 0.12f * e; break;
            }
            default:
                if (habit == 0)
                {
                    float reach = Bell(0, 2.2f, t), yawn = Num.Smooth(1.7f, 2.4f, t) * (1 - Num.Smooth(3.3f, 3.8f, t)), shake = Bell(3.7f, 4.8f, t); act.Bow += e * (0.34f * reach - 0.2f * yawn); act.Forward += 0.12f * e * reach; act.Crouch += 0.12f * e * reach; act.NeckX += e * (0.2f * reach - 0.45f * yawn); act.Jaw += 1.15f * e * yawn; act.ArmsOut += 0.5f * e * yawn; act.ArmsUp += e * (0.4f * reach - 0.3f * yawn); act.Tail += 0.05f * e * reach; act.NeckY += 0.4f * e * shake * MathF.Sin(t * 19); act.Side += 0.08f * e * shake * MathF.Sin(t * 19);
                }
                else
                {
                    float swing = MathF.Sin(t * 1.9f), snap = Bell(2.5f, 2.9f, t) + Bell(3.7f, 4.1f, t); act.NeckY += 0.42f * e * swing; act.NeckX += e * (-0.32f - 0.2f * snap); act.Jaw += 0.85f * e * snap; danglerZ.V += 2.2f * e * dt * 60 * 0.05f * MathF.Cos(t * 1.9f); act.Bow -= 0.1f * e * snap; act.Side += 0.05f * e * swing;   // its own light dances before its nose, and it falls for it
                } break;
        }
    }
}
