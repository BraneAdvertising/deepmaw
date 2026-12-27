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
    Mover eater; float eatenAt, tookAt; bool took; float[] sizes; const float Closes = 0.115f, Tossed = 0.40f, Caught = 0.52f;
    static readonly float[] gulps = { 0.55f, 0.65f, 0.75f, 0.85f };

    static bool Gulps(Fighter f) => f is { Attack: Attack.Seize, Phase: Phase.Hold } && f.Finish is Finish.None or Finish.Gulp;
    /// <summary>The line of a body from its hips to its head, in the model, and how far the head goes on it.</summary>
    Vector3 Axis(out float top) { var P = Pose; var a = P.P[Rig.Head] - P.P[Rig.Hips]; float l = a.Length(); a = l < 1e-3f ? Vector3.UnitZ : a / l; top = MathF.Max(l + 0.25f, Vector3.Dot(MouthModel - P.P[Rig.Hips], a)); return a; }
    /// <summary>The place at which jaws there would take it: the nearest of its line, on its upper side.</summary>
    Vector3 TakenAt(Vector3 jaws, out float at) { var a = Axis(out float top); at = Math.Clamp(Vector3.Dot(ToModel(jaws) - Pose.P[Rig.Hips], a), -0.2f, top - 0.2f); return ToWorld(Pose.P[Rig.Hips] + a * at) + new Vector3(0, 0.22f * Scale, 0); }
    /// <summary>The eater: its mouth goes down to it, then the clip has the head to itself.</summary>
    void GulpAct(Fighter f) { float u = f.PhaseU; act.Grip = hasAim ? Num.Smooth(0.03f, 0.1f, u) * (1 - Num.Smooth(0.13f, 0.21f, u)) : 0; }

    /// <summary>Before Update, the one that is eaten: by whom, and what the rules say of the eater.</summary>
    void Swallowed(Mover by, Fighter a) { dined = by != null && by.Dines(this); if (dined) { eater = by; eatenAt = by.dineU; gnawn = burnt = served = false; return; } bool eats = by != null && FightClips && Eats(a); gnawn = eats && by.Gnaws && by.EndOf(a) == Finish.Gnaw; burnt = eats && by.EndOf(a) == Finish.Harvest; eater = eats && (by.Plays && Gulps(a) || gnawn || burnt || by.Fists && by.EndOf(a) is Finish.Smash or Finish.None) ? by : null; if (!gnawn) served = false; if (eater != null) { eatenAt = a.PhaseU; eaterLong = a.Hold; } }
    bool gnawn, burnt;
    /// <summary>Where the lips of the eater are, in the model of the one that goes down (w: 0 not yet, 1), and the way in. For the shader; Past does the same sums.</summary>
    public Vector4 Lips { get; private set; } public Vector3 Into { get; private set; } = Vector3.UnitZ;
    /// <summary>A point of the skin as it is drawn: past the lips it is drawn together in the mouth.</summary>
    public Vector3 Past(Vector3 p) { if (Lips.W <= 0) return p; var l = new Vector3(Lips.X, Lips.Y, Lips.Z); var q = p - l; float d = Vector3.Dot(q, Into); return d <= -0.14f ? p : Vector3.Lerp(p, l + (q - Into * d) * (1 - 0.98f * Num.Smooth(-0.14f, 0.03f, d)) + Into * MathF.Min(d, 0.12f), Lips.W); }
    /// <summary>The swelling in the throat of the eater: its place in the model, w: how thick.</summary>
    public Vector4 Lump { get; private set; } float swell = 1, bolus, fedAt;
    /// <summary>With every gulp one runs from the throat to the breast; the last goes on when the mouth is shut.</summary>
    void Bulges(Fighter f, float dt)
    {
        bool eats = f != null && dine == null && Eats(f) && FightClips && (Plays && Gulps(f) || Fists && EndOf(f) is Finish.Smash or Finish.None); if (eats) { float u = f.PhaseU; foreach (float g in Plays ? gulps : EndOf(f) == Finish.Smash ? stuffSmash : stuffSmall) if (fedAt < g + 0.03f && u >= g + 0.03f) swell = 0; fedAt = u; } else fedAt = 0;
        if (swell >= 1) { if (Lump.W != 0) Lump = default; return; } swell = MathF.Min(1, swell + dt / 0.55f); var P = Pose.P; var from = Vector3.Lerp(P[Rig.Neck2], P[Rig.Jaw], 0.35f); var way = swell < 0.5f ? Vector3.Lerp(from, P[Rig.Neck1], 2 * swell) : Vector3.Lerp(P[Rig.Neck1], P[Rig.Chest], 2 * swell - 1); Lump = new(way + Vector3.Transform(new Vector3(0, -0.12f, 0.32f), Pose.Q[Rig.Neck1]), 0.46f * Math.Clamp(bolus, 0.3f, 1) * Num.Smooth(0, 0.12f, swell) * (1 - Num.Smooth(0.7f, 1, swell)));
    }
    /// <summary>Where the prey ends behind its hips: tail and feet.</summary>
    float Behind(Vector3 hips, Vector3 axis) { float low = -0.7f; foreach (var p in Pose.P) low = MathF.Min(low, Vector3.Dot(p - hips, axis)); return low - 0.35f; }
    /// <summary>Cuts it off at the lips of the eater.</summary>
    void Cut(Vector3 axis, float on) { eater.bolus = Scale / eater.Scale; if (on <= 0) { Lips = default; return; } eater.Teeth(out var up, out var low); var l = Vector3.Lerp(eater.ToWorld(0.5f * (up + low)), eater.Hinge, 0.25f); l = Vector3.Transform(l - CarryAt, Quaternion.Conjugate(CarryTurn)) / Scale; Lips = new(l, on); Into = axis; }
    void Sink(float r, float dt)
    {
        if (dined) { GoesDown(dt); return; } if (eater == null || gnawn || burnt) Lips = default; if (eater != null && burnt) { Burnt(); return; }
        if (eater != null && gnawn) { Gnawed(); return; } if (eater is { Fists: true }) { Stuffed(dt); return; }
        bool on = eater != null && eatenAt > Closes; if (!on && Carried <= 0.002f) { Carried = 0; Shrunk = null; took = false; CarryTurn = Quaternion.CreateFromAxisAngle(Vector3.UnitY, Yaw); return; }
        Carried = Num.Damp(Carried, on ? 1 : 0, on ? 20 : 7, dt); var upright = Quaternion.CreateFromAxisAngle(Vector3.UnitY, Yaw); var hips = Pose.P[Rig.Hips]; var axis = Axis(out float top); if (!on) { Shrunk = null; took = false; CarryTurn = Quaternion.Slerp(CarryTurn, upright, 1 - MathF.Exp(-9 * dt)); CarryAt = Vector3.Lerp(Root, CarryAt, MathF.Exp(-9 * dt)); return; }
        eater.Teeth(out var up, out var low); var mouth = eater.ToWorld(0.5f * (up + low)); var ahead = eater.Turned(Vector3.Transform(Vector3.UnitZ, eater.Pose.Q[eater.Rig.Head])); if (!took) { took = true; TakenAt(mouth, out tookAt); CarryTurn = upright; CarryAt = Root; }
        float u = eatenAt, toss = Num.Smooth(Tossed, Caught, u), down = 0; { /* the jaws gape: from the toss on it goes in between them, not past the tips of the teeth */ var hinge = eater.Hinge; ahead = Vector3.Normalize(Vector3.Lerp(ahead, Vector3.Normalize(mouth - hinge), toss)); mouth = Vector3.Lerp(mouth, eater.Gullet, toss); } foreach (float g in gulps) down += 0.25f * Num.Smooth(g, g + 0.05f, u); float at = Num.Lerp(tookAt, top - 0.12f, toss); at = Num.Lerp(at, -0.65f, down); at = Num.Lerp(at, Behind(hips, axis), Num.Smooth(0.89f, 0.955f, u)); /* and the tail after it */
        /* its line from the head to the hips: hanging down from the jaws, the more upright the nearer to the head they have it; after the toss out of the mouth, straight on */
        var line = Vector3.Transform(-axis, CarryTurn); var level = new Vector3(line.X, 0, line.Z); level = level.LengthSquared() < 1e-4f ? ahead : Vector3.Normalize(level); float steep = Num.Smooth(0.05f, 0.65f, tookAt / top); var want = Vector3.Normalize(Vector3.Lerp(Vector3.Normalize(Vector3.Lerp(level, new Vector3(0.15f * ahead.X, -1, 0.15f * ahead.Z), 0.25f + 0.7f * steep)), ahead, Num.Smooth(Tossed, Tossed + 0.04f, u)) + new Vector3(0, 1e-3f, 0));
        { var over = Vector3.Cross(line, want); float s = over.Length(), c = Vector3.Dot(line, want), ang = MathF.Atan2(s, c); if (s < 1e-3f) { over = c < 0 ? eater.Turned(Vector3.UnitX) : Vector3.UnitY; s = 1; } CarryTurn = Quaternion.Normalize(Quaternion.CreateFromAxisAngle(over / s, ang * (1 - MathF.Exp(-(u > Tossed ? 3.4f / MathF.Max(0.05f, (Caught - Tossed) * eaterLong) : 6) * dt))) * CarryTurn); }
        var place = mouth + ahead * (Before /* its shoulders are as broad as the skull that holds it */ * Scale * (1 - toss)) - Vector3.Transform((hips + axis * at) * Scale, CarryTurn) + new Vector3(0, (-Hangs * Scale) * (1 - toss) + 0.5f * eater.Scale * MathF.Sin(MathF.PI * Num.Clamp01((u - Tossed) / (Caught + 0.03f - Tossed))), 0); CarryAt = Vector3.Lerp(Root, place, Carried);
        if (Scale > 0.7f * eater.Scale && Topples && Species != Species.Skritch) { /* too broad for one mouth: the jerk that tosses it up tears the arms off */ sizes ??= new float[Pose.P.Length]; Array.Fill(sizes, 1f); float arms = MathF.Max(0.002f, 1 - Num.Smooth(Tossed, Tossed + 0.025f, u)); foreach (var l in Rig.Limbs) if (l.Fore) sizes[l.Upper] = arms; Shrunk = sizes; } else Shrunk = null;
        Cut(axis, Num.Smooth(Caught - 0.02f, Caught + 0.03f, u));
    }
    float Hangs => Species == Species.Gormaul ? 0.6f : Species == Species.Skritch ? 0.28f : Species == Species.Ferrox ? 0.35f : 0.5f; float Before => Species == Species.Gormaul ? 0.6f : 0;
    Vector3 Hinge => ToWorld(Pose.P[Rig.Jaw]);
    /// <summary>Between the open jaws, half way from the front teeth to the hinge: here what is swallowed goes in.</summary>
    public Vector3 Gullet { get { Teeth(out var up, out var low); return Vector3.Lerp(ToWorld(0.5f * (up + low)), Hinge, 0.5f); } }
    float eaterLong = 3;
}
