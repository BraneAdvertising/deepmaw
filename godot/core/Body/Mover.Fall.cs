using System;
using System.Numerics;

namespace Deepmaw.Core.Body;

/// <summary>
/// How the three others fall (DEEPMAW has a fall of its own, Clips.DeepmawFight): knocked off balance they go over AWAY from the blow like something tall, about their feet: slowly first, then faster and faster, the limbs torn off the ground on the way, and lie stretched out on their back, or on their face when the blow came from behind.
/// SKRITCH, low and long, rolls over his side onto his back, legs in the air. How far it is says FallAndRise (Mover.Acts.cs); arms that reach for a hold, the order of the impacts and the bounce are a clip (Fall in tools/motion/*_fight.py).
/// </summary>
public sealed partial class Mover
{
    bool Topples => FightClips && Species != Species.Deepmaw;
    Vector2 fallTo = new(0, -1); /* seen from the body, the way it goes over: left, ahead */ float limp;
    bool onFace; float ToSide => Species == Species.Skritch ? 1 : MathF.Abs(fallTo.X);

    /// <summary>Hips: their height; Lean: how far the trunk of the model bows ahead when it stands. Limbs of one that lies stretched out, in degrees, seen from the straight trunk: arm raised ahead, out to its side, elbow; hip ahead, out, knee. Left and right differ, or it would look laid out.</summary>
    readonly record struct Spread(float Hips, float Lean, float[] ArmL, float[] ArmR, float[] LegL, float[] LegR);
    static readonly Spread[] onBack =
    {
        default,
        new(0.44f, 0.05f, new[] { -14f, 128, -70 }, new[] { -8f, 50, -60 }, new[] { 18f, 10, 58 }, new[] { 6f, 30, 34 }),
        new(0.49f, 0.72f, new[] { -34f, 72, -4 }, new[] { -14f, 24, 6 }, new[] { -46f, 16, -44 }, new[] { -20f, 24, -4 }),
        new(0.52f, 0, new[] { 34f, 18, 62 }, new[] { 58f, 26, 44 }, new[] { 34f, 26, 52 }, new[] { 8f, 34, 30 }),
    }, onBelly =
    {
        default,
        new(0.54f, 0.05f, new[] { 14f, 130, -70 }, new[] { 12f, 34, -64 }, new[] { 30f, 10, 74 }, new[] { 22f, 20, 60 }),
        new(0.64f, 0.72f, new[] { 6f, 84, 8 }, new[] { 2f, 36, 14 }, new[] { -30f, 14, -46 }, new[] { -14f, 28, -34 }),
        default,
    };

    /// <summary>At the beginning of a fall: which way. x: to its left, z: ahead (how it was pushed).</summary>
    void Overturn(float x, float z)
    {
        float l = MathF.Sqrt(x * x + z * z); fallTo = l < 0.05f ? new(0.25f * fallSide, -1) : new(x / l, z / l); if (l < 0.05f) fallTo /= fallTo.Length(); onFace = fallTo.Y > 0.5f && Species != Species.Skritch; if (Species == Species.Skritch) fallTo = new(fallSide < 0 ? 1 : -1, 0);
    }
    /// <summary>How far over it is at p of the time it takes: a stagger on its heels first, then the topple, quicker and quicker.</summary>
    static float Tipping(float p) { float u = MathF.Max(0, (p - 0.24f) / 0.76f); return p >= 1 ? 1 : 0.07f * Num.Smooth(0.03f, 0.3f, p) + 0.93f * MathF.Pow(u, 2.3f); }

    /// <summary>The hips of one that goes over or lies: turned about its feet away from the blow. at: where they were, stand: how they were turned.</summary>
    (Vector3 at, Quaternion turn) Toppled(Vector3 at, Quaternion stand)
    {
        float e = lying, bump = fallState == 1 && fallP >= 1 ? MathF.Exp(-5.5f * layFor) * MathF.Abs(MathF.Sin(MathF.Min(MathF.PI * 2, layFor * 10 * (0.4f + 0.6f * soft)))) : 0;
        if (Species == Species.Skritch)
        {
            float turn = 2.55f * (e < 1 ? e : 1) * (fallTo.X > 0 ? -1 : 1), y = MathF.Sin(MathF.PI * MathF.Min(1, e)) * 0.10f; var b = onBack[3]; return (new Vector3(at.X + 0.35f * fallTo.X * e, Num.Lerp(at.Y, b.Hips, Num.Smooth(0.2f, 1, e)) + y + 0.10f * bump + bedded * Num.Smooth(0.55f, 1, e), at.Z), Quaternion.CreateFromAxisAngle(Vector3.UnitZ, turn) * stand);
        }
        var s = (onFace ? onBelly : onBack)[(int)Species]; var over = new Vector3(fallTo.Y, 0, -fallTo.X); /* up x way */ float side = fallTo.X * (onFace ? 0 : 1), roll = onFace ? 0 : -side * 1.35f - 0.16f * fallSide * (1 - MathF.Abs(side)); /* struck from the side it goes over its shoulder and ends more on its back than on its ribs */
        var q = Quaternion.CreateFromAxisAngle(over, 1.5f * e) * Quaternion.CreateFromAxisAngle(Vector3.UnitY, roll * Num.Smooth(0.15f, 0.9f, e)) * Quaternion.CreateFromAxisAngle(Vector3.UnitX, -s.Lean * Num.Smooth(0, 0.45f, e)) * stand;
        float down = MathF.Cos(MathF.Min(1, e) * MathF.PI / 2), away = MathF.Sin(MathF.PI * MathF.Min(1, e)) * 0.28f - 0.22f * Num.Smooth(0.5f, 1, e); /* out over its heels, then the legs shoot from under it: it lies about where it stood */
        return (new Vector3(at.X + fallTo.X * away, s.Hips + (MathF.Max(at.Y, s.Hips) - s.Hips) * down + 0.09f * bump + bedded * Num.Smooth(0.55f, 1, e), at.Z + fallTo.Y * away), q);
    }
    /// <summary>Getting up is no fall backwards: it rolls onto its side, plants the arm on that side, pushes the trunk up over it, gets one leg under itself, then the other, and stands. Same start as Toppled at its end, ends in the stand.</summary>
    (Vector3 at, Quaternion turn) Risen(Vector3 at, Quaternion stand)
    {
        var s = (onFace ? onBelly : onBack)[(int)Species]; float u = rising; float S(float a, float b) => Num.Smooth(a, b, u); var over = new Vector3(fallTo.Y, 0, -fallTo.X); float side = fallTo.X * (onFace ? 0 : 1), roll = onFace ? 0 : -side * 1.35f - 0.16f * fallSide * (1 - MathF.Abs(side));
        float tilt = 1.5f - 0.22f * S(0.06f, 0.26f) - 0.58f * S(0.24f, 0.48f) - 0.70f * S(0.46f, 0.76f), turn = Num.Lerp(roll, onFace ? 0 : PropSide * 1.3f, S(0.03f, 0.27f)) * (1 - S(0.44f, 0.76f)), bow = (onFace ? 0.1f : 0.62f) * S(0.42f, 0.62f) * (1 - S(0.68f, 0.96f));
        var q = Quaternion.CreateFromAxisAngle(Vector3.UnitX, bow) * Quaternion.CreateFromAxisAngle(over, tilt) * Quaternion.CreateFromAxisAngle(Vector3.UnitY, turn) * Quaternion.CreateFromAxisAngle(Vector3.UnitX, -s.Lean * (1 - S(0.05f, 0.45f))) * stand;
        float lift = 0.45f * S(0.30f, 0.54f) + 0.55f * S(0.58f, 0.90f), away = -0.22f * (1 - S(0.3f, 0.7f)); return (new Vector3(at.X + fallTo.X * away, Num.Lerp(s.Hips, MathF.Max(at.Y, s.Hips), lift) + bedded * (1 - S(0.28f, 0.42f)), at.Z + fallTo.Y * away), q);
    }
    /// <summary>1: on its left arm it gets up, -1: on its right.</summary>
    float PropSide { get { float roll = -fallTo.X * 1.35f - 0.16f * fallSide * (1 - MathF.Abs(fallTo.X)); return roll >= 0 ? 1 : -1; } }
    bool wholly; /* it lay all the way down before it gets up */ bool Rises => Topples && Species != Species.Skritch && fallState == 2 && wholly;
    /// <summary>How limp a limb still is: the arm that props it first, then the leg of the other side, the second leg; the arm on top is held before the breast.</summary>
    float LimpOf(Rig.Limb l) { if (!Rises) return limp; bool prop = l.Left == PropSide > 0; float from = l.Fore ? onFace ? 0 : prop ? 0.10f : 0 : prop ? 0.40f : 0.14f; return 1 - Num.Smooth(from, from + 0.2f, rising); }
    /// <summary>The fist that props it stands on the ground beside the shoulder, until the feet carry it.</summary>
    float Prop(Rig.Limb l, ref Vector3 hand)
    {
        if (!Rises) return 0; if (l.Left != PropSide > 0 && !onFace /* from his face he pushes himself up with both */) { float o = 1 - Num.Smooth(0.5f, 0.74f, rising); if (o <= 0) return 0; int b = Rig.Chest; var front = Pose.P[b] + Vector3.Transform(new Vector3(l.Left ? 0.25f : -0.25f, C.Machine ? -0.75f : -0.5f, C.Machine ? 0.6f : 0.8f), Pose.Q[b] /* bones rest unturned */); front.Y = Math.Clamp(front.Y, 0.15f, MathF.Max(0.16f, Pose.P[b].Y + (C.Machine ? -0.25f : 0.1f))); hand = Vector3.Lerp(hand, front, o); return o; } float k = Num.Smooth(onFace ? 0 : 0.1f, onFace ? 0.14f : 0.26f, rising) * (1 - Num.Smooth(0.6f, 0.8f, rising)); if (k <= 0) return 0; float side = PropSide; var shoulder = Pose.P[l.Upper]; var to = new Vector3(shoulder.X + (onFace ? 0 : -fallTo.Y * side * 0.22f), 0, shoulder.Z + (onFace ? 0 : fallTo.X * side * 0.22f)); to.Y = Species == Species.Gormaul ? onFace ? 0.6f - 0.47f * Num.Smooth(0.1f, 0.5f, rising) /* the arm is still flat under him */ : 0.13f : 0.10f; hand = Vector3.Lerp(hand, to, k); return k;
    }
    public float Bedded => bedded;
    float bedded; const byte Limbs4 = ArmL | ArmR | Paw | Extra;
    /// <summary>After the pose: whatever way it lies, trunk and head rest on the ground, by the points of its skin; what is found counts from the next picture on.</summary>
    void Bed(float dt)
    {
        if (!Topples || lying < 0.5f) { bedded = 0; return; } if (Hide == null) return; float low = 9; for (int i = 0; i < hide.Count; i += 2) { int b = hide.Bone[i]; if ((kind[i] & Limbs4) != 0 || Under(b, Rig.Limbs[0].Upper) || Under(b, Rig.Limbs[1].Upper) || Rig.Tail.Length > 0 && Under(b, Rig.Tail[0])) continue; float y = Pose.P[b].Y + Vector3.Transform(hide.At[i] - Rig.At[b], Pose.Q[b]).Y; low = MathF.Min(low, y); }
        float bump = fallState == 1 && fallP >= 1 && layFor < 0.6f ? 0.25f : 1; bedded = Math.Clamp(bedded + (-0.03f - low) * (1 - MathF.Exp(-(fallP >= 1 ? 9 * bump : 14) * dt)), -0.6f, 0.8f);
    }
    readonly Quaternion[] limbWas = new Quaternion[12]; int limbLate; /* one bit for each limb */
    /// <summary>While it gets up no joint turns faster than it can, and hands and feet stay on the ground, not in it; goes on until the limb has caught up.</summary>
    void Steady(Rig.Limb l, float dt)
    {
        if (!Topples || Species == Species.Skritch) return; int i = (l.Fore ? 2 : 0) + (l.Left ? 0 : 1), bit = 1 << i; var P = Pose; if ((Rises || (limbLate & bit) != 0) && fallState != 1)
        {
            float floor = (l.Fore ? 0.16f : MathF.Min(l.Home.Y, 0.3f)) * Num.Smooth(0, 0.2f, rising); if (Rises && !(l.Fore && onFace) /* that one has its place */ && P.P[l.End].Y < floor) { var at = P.P[l.End]; at.Y = floor; P.Reach(l, at, P.Q[l.End]); }
            bool late = false; float most = (C.Machine && l.Fore && !onFace && rising is > 0 and < 0.5f ? 9 : 7) * dt; Quaternion To(Quaternion was, Quaternion now) { float a = 2 * MathF.Acos(Math.Clamp(MathF.Abs(Quaternion.Dot(was, now)), 0, 1)); if (a <= most) return now; late = true; return Quaternion.Slerp(was, now, most / a); }
            P.Turn[l.Upper] = To(limbWas[3 * i], P.Turn[l.Upper]); P.Turn[l.Lower] = To(limbWas[3 * i + 1], P.Turn[l.Lower]); P.Turn[l.End] = To(limbWas[3 * i + 2], P.Turn[l.End]); P.Bone(l.Upper); P.Bone(l.Lower); P.Bone(l.End); limbLate = late ? limbLate | bit : limbLate & ~bit;
            if (l.Toe >= 0) P.Bone(l.Toe);
        }
        else limbLate &= ~bit; limbWas[3 * i] = P.Turn[l.Upper]; limbWas[3 * i + 1] = P.Turn[l.Lower]; limbWas[3 * i + 2] = P.Turn[l.End];
    }
    /// <summary>A limb of one that lies.</summary>
    void Sprawl(Rig.Limb l)
    {
        var s = (onFace ? onBelly : onBack)[(int)Species]; bool first = MathF.Abs(fallTo.X) > 0.6f && !onFace ? l.Left != fallTo.X > 0 /* the arm it falls on lies along the body */ : l.Left == fallSide > 0; var a = l.Fore ? first ? s.ArmL : s.ArmR : first ? s.LegL : s.LegR; float g = l.Left ? 1 : -1, k = LimpOf(l), slack = 1.6f * MathF.Sin(time * 1.3f + (l.Left ? 0 : 2)) * MathF.Sin(time * 0.61f), twitch = Species == Species.Skritch ? 7 * MathF.Pow(MathF.Max(0, MathF.Sin(time * 2.1f + (l.Fore ? 1.3f : 0) + (l.Left ? 0 : 0.8f))), 12) : 0; float trail = Species == Species.Skritch ? 0 : Lips.W; /* drawn in head first the arms fold back along the body */ var P = Pose;
        void To(int b, Quaternion q) { P.Turn[b] = Quaternion.Slerp(P.Turn[b], q, k); P.Bone(b); }
        To(l.Upper, Quaternion.CreateFromAxisAngle(Vector3.UnitX, s.Lean) * Quaternion.CreateFromAxisAngle(Vector3.UnitZ, g * Rad * a[1] * (1 - 0.8f * Carried) * (1 - 0.8f * trail) /* going down a throat they trail together */) * Quaternion.CreateFromAxisAngle(Vector3.UnitX, -Rad * (Num.Lerp(a[0], Species == Species.Skritch ? -70 : l.Fore ? a[0] * (1 - trail) : a[0], Carried) + slack + twitch))); To(l.Lower, Quaternion.CreateFromAxisAngle(Vector3.UnitX, (l.Fore ? -Rad : Rad) * (a[2] * (1 - 0.7f * trail) + twitch))); To(l.End, Quaternion.CreateFromAxisAngle(Vector3.UnitX, l.Fore ? 0.2f : 0.55f));
    }
}
