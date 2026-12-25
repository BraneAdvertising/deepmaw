using System;
using System.Numerics;
using Deepmaw.Core.Combat;

namespace Deepmaw.Core.Body;

/// <summary>
/// Swallowed whole by DEEPMAW, in the picture: the prey hangs from the jaws where they took it, is tossed up, turns over and goes down head first, a length with every gulp; what has passed the teeth narrows into the throat and is gone, bone after bone, so that nothing sticks through the jaws.
/// The eater's side is a clip (Gulp in tools/motion/deepmaw_fight.py) on the clock of the rules (Attack.Seize); where the rules have the prey meanwhile does not matter to the picture.
/// </summary>
public sealed partial class Mover
{
    /// <summary>0..1: it is drawn at CarryAt, turned by CarryTurn, instead of where the rules have it.</summary>
    public float Carried { get; private set; }
    public Vector3 CarryAt { get; private set; }
    public Quaternion CarryTurn { get; private set; } = Quaternion.Identity;
    /// <summary>The size of every bone against its parent, while parts of it are down the throat; null: all of it is there.</summary>
    public float[] Shrunk { get; private set; }
    Mover eater; float eatenAt, tookAt; bool took; float[] whole, sizes; const float Closes = 0.115f, Tossed = 0.40f, Caught = 0.52f;
    static readonly float[] gulps = { 0.55f, 0.65f, 0.75f, 0.85f };

    static bool Gulps(Fighter f) => f is { Attack: Attack.Seize, Phase: Phase.Hold } && f.Finish is Finish.None or Finish.Gulp;
    /// <summary>The line of a body from its hips to its head, in the model, and how far the head goes on it.</summary>
    Vector3 Axis(out float top) { var P = Pose; var a = P.P[Rig.Head] - P.P[Rig.Hips]; float l = a.Length(); a = l < 1e-3f ? Vector3.UnitZ : a / l; top = MathF.Max(l + 0.25f, Vector3.Dot(MouthModel - P.P[Rig.Hips], a)); return a; }
    /// <summary>The place at which jaws there would take it: the nearest of its line, on its upper side.</summary>
    Vector3 TakenAt(Vector3 jaws, out float at) { var a = Axis(out float top); at = Math.Clamp(Vector3.Dot(ToModel(jaws) - Pose.P[Rig.Hips], a), -0.2f, top - 0.2f); return ToWorld(Pose.P[Rig.Hips] + a * at) + new Vector3(0, 0.22f * Scale, 0); }
    /// <summary>The eater: its mouth goes down to it, then the clip has the head to itself.</summary>
    void GulpAct(Fighter f) { float u = f.PhaseU; act.Grip = hasAim ? Num.Smooth(0.03f, 0.1f, u) * (1 - Num.Smooth(0.13f, 0.21f, u)) : 0; }

    /// <summary>Before Update, the one that is eaten: by whom, and what the rules say of the eater.</summary>
    void Swallowed(Mover by, Fighter a) { eater = by is { Plays: true } && Gulps(a) ? by : null; if (eater != null) { eatenAt = a.PhaseU; eaterLong = a.Hold; } }
    void Sink(float r, float dt)
    {
        bool on = eater != null && eatenAt > Closes; if (!on && Carried <= 0.002f) { Carried = 0; Shrunk = null; took = false; CarryTurn = Quaternion.CreateFromAxisAngle(Vector3.UnitY, Yaw); return; }
        Carried = Num.Damp(Carried, on ? 1 : 0, on ? 20 : 7, dt); var upright = Quaternion.CreateFromAxisAngle(Vector3.UnitY, Yaw); var hips = Pose.P[Rig.Hips]; var axis = Axis(out float top); if (!on) { Shrunk = null; took = false; CarryTurn = Quaternion.Slerp(CarryTurn, upright, 1 - MathF.Exp(-9 * dt)); CarryAt = Vector3.Lerp(Root, CarryAt, MathF.Exp(-9 * dt)); return; }
        eater.Teeth(out var up, out var low); var mouth = eater.ToWorld(0.5f * (up + low)); var ahead = eater.Turned(Vector3.Transform(Vector3.UnitZ, eater.Pose.Q[eater.Rig.Head])); if (!took) { took = true; TakenAt(mouth, out tookAt); CarryTurn = upright; CarryAt = Root; }
        float u = eatenAt, toss = Num.Smooth(Tossed, Caught, u), down = 0; { /* the jaws gape: from the toss on it goes in between them, not past the tips of the teeth */ var hinge = eater.Hinge; ahead = Vector3.Normalize(Vector3.Lerp(ahead, Vector3.Normalize(mouth - hinge), toss)); mouth = Vector3.Lerp(mouth, eater.Gullet, toss); } foreach (float g in gulps) down += 0.25f * Num.Smooth(g, g + 0.05f, u); float at = Num.Lerp(tookAt, top - 0.12f, toss); at = Num.Lerp(at, -0.65f, down);
        /* its line from the head to the hips: hanging down from the jaws, the more upright the nearer to the head they have it; after the toss out of the mouth, straight on */
        var line = Vector3.Transform(-axis, CarryTurn); var level = new Vector3(line.X, 0, line.Z); level = level.LengthSquared() < 1e-4f ? ahead : Vector3.Normalize(level); float steep = Num.Smooth(0.05f, 0.65f, tookAt / top); var want = Vector3.Normalize(Vector3.Lerp(Vector3.Normalize(Vector3.Lerp(level, new Vector3(0.15f * ahead.X, -1, 0.15f * ahead.Z), 0.25f + 0.7f * steep)), ahead, Num.Smooth(Tossed, Tossed + 0.04f, u)) + new Vector3(0, 1e-3f, 0));
        { var over = Vector3.Cross(line, want); float s = over.Length(), c = Vector3.Dot(line, want), ang = MathF.Atan2(s, c); if (s < 1e-3f) { over = c < 0 ? eater.Turned(Vector3.UnitX) : Vector3.UnitY; s = 1; } CarryTurn = Quaternion.Normalize(Quaternion.CreateFromAxisAngle(over / s, ang * (1 - MathF.Exp(-(u > Tossed ? 3.4f / MathF.Max(0.05f, (Caught - Tossed) * eaterLong) : 6) * dt))) * CarryTurn); }
        var place = mouth + ahead * (Before /* its shoulders are as broad as the skull that holds it */ * Scale * (1 - toss)) - Vector3.Transform((hips + axis * at) * Scale, CarryTurn) + new Vector3(0, (-Hangs * Scale) * (1 - toss) + 0.5f * eater.Scale * MathF.Sin(MathF.PI * Num.Clamp01((u - Tossed) / (Caught + 0.03f - Tossed))), 0); CarryAt = Vector3.Lerp(Root, place, Carried);
        /* what has gone in */
        int n = Pose.P.Length; whole ??= new float[n]; sizes ??= new float[n]; float thin = Num.Smooth(Caught - 0.02f, Caught + 0.04f, u); for (int i = 0; i < n; i++) { float s = at - Vector3.Dot(Pose.P[i] - hips, axis) /* above 0: still outside */, g = Num.Lerp(1, MathF.Max(0.002f, Num.Smooth(-0.25f, 0.7f, s)), thin); int p = Rig.Parent[i]; if (p >= 0) { g = MathF.Min(g, whole[p]); sizes[i] = g / whole[p]; } else sizes[i] = g; whole[i] = g; } Shrunk = sizes;
    }
    float Hangs => Species == Species.Gormaul ? 0.6f : Species == Species.Skritch ? 0.28f : Species == Species.Ferrox ? 0.35f : 0.5f; float Before => Species == Species.Gormaul ? 0.6f : 0;
    Vector3 Hinge => ToWorld(Pose.P[Rig.Jaw]);
    /// <summary>Between the open jaws, half way from the front teeth to the hinge: here what is swallowed goes in.</summary>
    public Vector3 Gullet { get { Teeth(out var up, out var low); return Vector3.Lerp(ToWorld(0.5f * (up + low)), Hinge, 0.5f); } }
    float eaterLong = 3;
}
