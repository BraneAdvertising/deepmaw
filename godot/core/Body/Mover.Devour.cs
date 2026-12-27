using System;
using System.Numerics;
using Deepmaw.Core.Combat;

namespace Deepmaw.Core.Body;

/// <summary>
/// One much smaller is swallowed, by any of the four: the jaws (DEEPMAW, SKRITCH) or a hand (GORMAUL, FERROX) go down to it, it is lifted, kicking, the head goes back, and it goes down the throat head first; then the gulp.
/// It moves from where it stood, in one way, no faster than a throw of the rules (Brawl.Throw). The clock is that of the rules (Attack.Seize) or, for one so small that the rules swallow it at once, a clock of the picture's own.
/// </summary>
public sealed partial class Mover
{
    /// <summary>Up to this share of the eater's size it is a mouthful; larger ones have the acts of Mover.Swallow.cs and Mover.Meals.cs.</summary>
    const float Mouthful = 0.42f, DineLong = 1.5f; Mover dine; bool dineLate; float dineT, dineU, dineK, palmK, dineSide = 1; bool dined; Vector3 downAt, stoodAt, eaterWas;
    bool Small1(Mover o, Fighter f) => Eats(f) && f.Finish is Finish.None or Finish.Gulp && f is { Attack: Attack.Seize } && o.Scale < Mouthful * Scale;
    /// <summary>The rules are done with it already (they swallow at once what is eight times smaller): the picture still shows how it goes.</summary>
    public void Devours(Mover o) { if (dine == o && dineU > 0.5f || o.Scale > Mouthful * Scale) return; dine = o; dineLate = true; dineT = 0; dineU = 0; dineK = 0; dineSide = Free; }
    public bool Dines(Mover o) => o != null && dine == o; public Vector3 ToWorldOf(Vector3 p) => ToWorld(p);
    bool Handy => Species is Species.Gormaul or Species.Ferrox;
    /// <summary>The eater.</summary>
    void Dine(Fighter f, float r, float dt)
    {
        palmK = 0; if (dine == null) { dineK = 0; return; }
        if (dineLate) { dineT += dt; dineU = dineT / DineLong; if (dineU >= 1) { dine = null; return; } } else if (!Eats(f) || !Small1(dine, f)) { dine = null; return; } else { if (f.PhaseU < 0.05f) dineSide = Free; dineU = f.PhaseU; }
        bool other = dineLate && f != null && (f.Attack != Attack.None || f.Down > 0 || f.Stun > 0 || f.SweepT >= 0 || f.RayTime > 0) || lying > 0; dineK = Num.Damp(dineK, other ? 0 : 1, 14, dt); float u = dineU, k = dineK, reach = Num.Smooth(0, 0.12f, u), up = LiftedTo(u), back = Num.Smooth(0.56f, 0.70f, u) * (1 - Num.Smooth(0.94f, 1, u)), shake = MathF.Sin(u * 5 * Num.Tau) * Bell(0.18f, 0.62f, u), open = MathF.Max(Num.Smooth(0, 0.08f, u) * (1 - Num.Smooth(0.11f, 0.15f, u)) * (Handy ? 0.3f : 1), Num.Smooth(0.52f, 0.64f, u) * (1 - Num.Smooth(0.91f, 0.95f, u)));
        var p = ToModel(dine.dined ? dine.downAt : dine.ToWorld(dine.Pose.P[dine.Rig.Hips])); float low = Num.Clamp01((1.7f - p.Y) / 1.6f), aside = Math.Clamp(MathF.Atan2(p.X, MathF.Max(0.4f, p.Z)), -0.6f, 0.6f);
        if (u < 0.13f) dineFrom = new(p.X, MathF.Max(p.Y, 0.05f), MathF.Max(p.Z, 0.55f)); /* where it has it from, seen from the eater, who may still be sliding on */
        act.Jaw += k * (0.95f * open + (Handy ? 0 : 0.3f * Num.Smooth(0.13f, 0.2f, u) * (1 - Num.Smooth(0.52f, 0.62f, u)))); act.NeckX -= k * (0.12f * up + 0.42f * back); act.NeckX += k * 0.3f * Bell(0.9f, 1, u); act.Bow -= 0.12f * back * k; act.NeckY += 0.1f * shake * k; act.Tail += 0.04f * shake * k; act.ArmsUp += 0.3f * up * k;
        if (Handy)
        {
            float bend = reach * (1 - up); act.Bow += 0.42f * bend * low * k; act.Crouch += 0.22f * bend * low * k; act.NeckX += 0.2f * bend * low * k; act.NeckY += 0.5f * aside * bend * k; palmK = k * Num.Smooth(0, 0.1f, u) * (1 - Num.Smooth(0.78f, 0.9f, u)) * (1 - Swim); bool left = dineSide > 0; if (f != null && !f.Parts.ArmLeft(left)) left = !left;
            if (left) { act.HandLeft = palmK; act.HandRight = 0; act.FreeLeft = MathF.Max(act.FreeLeft, palmK); } else { act.HandRight = palmK; act.HandLeft = 0; act.FreeRight = MathF.Max(act.FreeRight, palmK); }
            handLift = up; handTo = dineFrom; handTurn = Species == Species.Gormaul ? 2.45f : -1.7f; lifted = new Vector3((left ? 1 : -1) * 0.45f, 0.1f, 0.35f) * up * (1 - Num.Smooth(0.5f, 0.66f, u)); washes = default;
        }
        else { act.Grip = MathF.Max(act.Grip, k * reach * (1 - up) * (1 - Swim)); aim = ToWorld(dineFrom); hasAim = true; act.Rear += four ? 0.15f * up * k * (1 - walk) : 0; }
        if (u > 0.9f && fedAt1 <= 0.9f) { swallow = 0; swell = 0; bolus = Math.Clamp(1.6f * dine.Scale / Scale, 0.4f, 1); if (Species == Species.Ferrox) swell = 1; } fedAt1 = u;
    }
    Vector3 dineFrom; float fedAt1;
    /// <summary>0 to 1: how far it has been lifted: evenly, only its ends are soft.</summary>
    static float LiftedTo(float u) { float x = Num.Clamp01((u - 0.13f) / 0.45f); const float e = 0.2f; float a = 1 / (1 - e); return x < e ? 0.5f * a * x * x / e : x > 1 - e ? 1 - 0.5f * a * (1 - x) * (1 - x) / e : a * (x - 0.5f * e); }
    /// <summary>The one that is eaten: held, kicking, turned head first, drawn in.</summary>
    void GoesDown(float dt)
    {
        var e = eater; float u = eatenAt; var hips = Pose.P[Rig.Hips]; var axis = Axis(out float top); if (!took) { took = true; CarryTurn = Quaternion.CreateFromAxisAngle(Vector3.UnitY, Yaw); stoodAt = downAt = ToWorld(hips); eaterWas = e.Root; } Carried = 1; Shrunk = null;
        float has = Num.Smooth(0.07f, 0.2f, u), feed = Num.Smooth(0.54f, 0.68f, u), x = Num.Clamp01((u - 0.66f) / 0.28f), into = x * x * (3 - 2 * x) * 0.4f + 0.6f * x, kick = MathF.Sin(9 * time * (0.6f + 0.4f * soft)) * (1 - 0.8f * feed) * has;
        e.Teeth(out var up, out var low); var lips = Vector3.Lerp(e.ToWorld(0.5f * (up + low)), e.Hinge, 0.25f); var inward = Vector3.Normalize(e.Hinge - e.ToWorld(0.5f * (up + low))); var side = e.Turned(new Vector3(e.dineSide, 0, 0));
        /* in the jaws it lies across them, its head to the side that shows; in the fist it stands upright; then its head goes to the throat */
        var want = Vector3.Normalize(Vector3.Lerp(e.palmK > 0.5f ? new Vector3(0, 1, 0) + 0.35f * kick * side : side + new Vector3(0, 0.25f + 0.3f * kick, 0), inward, feed)); var line = Vector3.Transform(axis, CarryTurn); var over = Vector3.Cross(line, want); float s = over.Length(), c = Vector3.Dot(line, want), ang = MathF.Atan2(s, c); if (s < 1e-3f) { over = c < 0 ? e.Turned(Vector3.UnitX) : Vector3.UnitY; s = 1; }
        CarryTurn = Quaternion.Normalize(Quaternion.CreateFromAxisAngle(over / s, MathF.Min(ang * (1 - MathF.Exp(-14 * dt)), 9 * dt) * has) * CarryTurn); line = Vector3.Transform(axis, CarryTurn);
        Vector3 grip = lips; if (e.palmK > 0) foreach (var l in e.Rig.Limbs) if (l.Fore && (l.Left ? e.act.HandLeft : e.act.HandRight) > 0) grip = Vector3.Lerp(lips, e.ToWorld(e.PalmAt(l)), Num.Clamp01(3 * e.palmK) * (1 - feed)); float at = Num.Lerp(Num.Lerp(0.3f * top, top - 0.1f, feed), Behind(hips, axis), into); var goal = Vector3.Lerp(stoodAt, grip - line * at * Scale, has);
        /* no faster than a throw; what the eater goes itself comes on top */
        { var by = (e.Root - eaterWas) * Num.Smooth(0, 0.08f, u); downAt += by; stoodAt += by; } eaterWas = e.Root; float most = 0.96f * MathF.Sqrt(3.6f * 3.6f + 2.2f * Growth.Gravity(e.Scale) / e.Scale) * e.Scale * dt; var way = goal - downAt; float far = way.Length(); downAt += far > most ? way * (most / far) : way; Behinds = far > most ? (far - most) / e.Scale : 0;
        CarryAt = downAt - Vector3.Transform(hips * Scale, CarryTurn); Cut(axis, Num.Smooth(0.60f, 0.68f, u));
    }
    /// <summary>For measuring: how far behind the mouth it is, in R of the eater.</summary>
    public float Behinds { get; private set; }
}
