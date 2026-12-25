using System;
using System.Numerics;
using Deepmaw.Core.Combat;

namespace Deepmaw.Core.Body;

/// <summary>
/// Two ends of a beaten one, in the picture (the clock is that of the rules, Combat/Finishers.cs and Attack.Seize; DEEPMAW's is in Mover.Swallow.cs).
/// GORMAUL eats with his hands: he has it across both fists, lifts it over his head and strikes the ground with it, then turns it with its head to his mouth and stuffs it in, a length with every shove; what is past his lips is cut off, and a swelling runs down his throat. What is too big loses its limbs to the ground first.
/// SKRITCH gnaws: every bite but the first takes something one can see: a hand, an arm, a leg, the head, at last the trunk.
/// </summary>
public sealed partial class Mover
{
    /// <summary>A guest online knows the time, not the name of the end.</summary>
    Finish EndOf(Fighter f) => f.Finish != Finish.None || f.Hold < 2 ? f.Finish : Species switch { Species.Gormaul => Finish.Smash, Species.Skritch => Finish.Gnaw, Species.Ferrox => Finish.Harvest, _ => Finish.Gulp };
    static bool Eats(Fighter f) => f is { Attack: Attack.Seize, Phase: Phase.Hold };

    // ---------------------------------------------------------------- GORMAUL, the eater
    bool stuffs; /* his hands are on it: they go to mealL and mealR */ Vector3 mealAt, mealLine, mealL, mealR; float mealDine, mealDown, mealLast;
    static readonly float[] stuffSmash = { 0.775f, 0.825f, 0.875f, 0.925f }, stuffSmall = { 0.50f, 0.60f, 0.70f, 0.80f };
    /// <summary>His body, and where he has the meal: its middle, its line from head to hips, both in the world. Before the pose is worked out: from the last one.</summary>
    void Stuff(Fighter f)
    {
        bool smash = EndOf(f) == Finish.Smash; float u = f.PhaseU, on = Num.Smooth(0.01f, 0.07f, u), off = 1 - Num.Smooth(0.965f, 1, u), up = 0, hit = 0, down = 0, shove = 0; if (smash) foreach (float at in Brawl.Smashes) { up += Num.Smooth(at - 0.26f, at - 0.1f, u) * (1 - Num.Smooth(at - 0.05f, at, u)); hit += Num.Smooth(at - 0.05f, at, u) * (1 - Num.Smooth(at + 0.03f, at + 0.1f, u)); }
        up = MathF.Min(1, up); float dine = smash ? Num.Smooth(0.665f, 0.755f, u) : Num.Smooth(0.26f, 0.44f, u); foreach (float g in smash ? stuffSmash : stuffSmall) { float w = smash ? 0.032f : 0.06f; down += 0.25f * Num.Smooth(g, g + w, u); shove += Bell(g - 0.4f * w, g + 1.3f * w, u); }
        float shut = Num.Smooth(smash ? 0.962f : 0.90f, smash ? 0.982f : 0.95f, u), open = dine * (1 - shut); act.FreeLeft = act.FreeRight = on * off * (1 - Num.Smooth(0.5f, 1, shut)); act.FistLeft = act.FistRight = on; stuffs = true; fists = MathF.Max(fists, 0.55f * on * off);
        act.Rear += 0.42f * on * off + 0.34f * up + 0.1f * dine * off; act.Bow += 0.3f * (1 - up) * (1 - dine) * on - 0.24f * up + 0.42f * hit - 0.12f * open + 0.1f * shove; act.Crouch += 0.2f * hit; act.Jaw += 0.75f * up + 0.4f * hit + 1.05f * open - 0.25f * shove * open; act.ArmsOut += 0.25f * on; act.Elbow += 0.3f * dine;
        act.NeckX += -0.3f * up + 0.2f * hit - 0.42f * open + 0.22f * shove * open + 0.25f * shut * off; /* he bolts it down: the head jerks forward over every shove; at the end he swallows, chin on his breast */
        var ground = new Vector3(0, 0.42f, 1.35f); var high = new Vector3(0, 2.95f, 0.5f); var lap = new Vector3(0, 1.2f, 1.3f); var carry = smash ? Vector3.Lerp(Vector3.Lerp(ground, lap, 0.35f * on * (1 - hit) * (u > Brawl.Smashes[1] ? 1 : 0.4f)), high, up) : Vector3.Lerp(ground, lap, Num.Smooth(0.07f, 0.28f, u)); carry.Z += 0.72f * MathF.Sin(MathF.PI * MathF.Pow(up, 0.8f)); /* out before his face, not through it */
        mealAt = ToWorld(carry); var across = new Vector3((f.Chomps & 1) == 0 ? 1 : -1, 0.08f, 0.12f); mealLine = Turned(Vector3.Normalize(Vector3.Lerp(across, new Vector3(0.05f, 0.5f, 1), dine))); mealDine = dine; mealDown = down; mealLast = Num.Smooth(smash ? 0.935f : 0.84f, smash ? 0.968f : 0.91f, u); /* the tail is drawn in after it */
        var g0 = Gullet; float outside = 1.15f - 0.6f * down - 0.18f * shove; var side = Turned(Vector3.UnitX) * Scale; Vector3 cl = mealAt + (Vector3.Dot(mealLine, side) > 0 ? 1 : -1) * mealLine * 0.52f * Scale, cr = 2 * mealAt - cl, dl = g0 + mealLine * outside * Scale; mealL = Vector3.Lerp(cl, dl + 0.24f * side, dine); mealR = Vector3.Lerp(cr, dl - 0.24f * side, dine);
    }
    /// <summary>The prey in his fists: across them first, then head first into his mouth.</summary>
    void Stuffed(float dt)
    {
        var e = eater; var hips = Pose.P[Rig.Hips]; var axis = Axis(out float top); float on = Num.Smooth(0.02f, 0.09f, eatenAt), dine = e.mealDine; if (!took) { took = true; CarryTurn = Quaternion.CreateFromAxisAngle(Vector3.UnitY, Yaw); CarryAt = Root; } Carried = MathF.Max(Carried, on);
        var line = Vector3.Transform(-axis, CarryTurn); var over = Vector3.Cross(line, e.mealLine); float s = over.Length(), c = Vector3.Dot(line, e.mealLine), ang = MathF.Atan2(s, c); if (s < 1e-3f) { over = Vector3.UnitY; s = 1; } CarryTurn = Quaternion.Normalize(Quaternion.CreateFromAxisAngle(over / s, ang * (1 - MathF.Exp(-(14 + 16 * dine) * dt))) * CarryTurn);
        float mid = 0.42f * top, at = Num.Lerp(Num.Lerp(top - 0.1f, -0.7f, e.mealDown), Behind(hips, axis), e.mealLast); var held = e.mealAt - Vector3.Transform((hips + axis * mid) * Scale, CarryTurn); var fed = e.Gullet - Vector3.Transform((hips + axis * at) * Scale, CarryTurn); var place = Vector3.Lerp(held, fed, dine);
        CarryAt = Vector3.Lerp(Root, place, on); Cut(axis, Num.Smooth(0.8f, 1, dine));
        /* too big for his mouth: the blows on the ground tear its limbs off first */
        if (Scale > 0.7f * e.Scale && eaterLong > 2) { sizes ??= new float[Pose.P.Length]; Array.Fill(sizes, 1f); for (int i = 0; i < 4; i++) sizes[Rig.Limbs[i].Upper] = MathF.Max(0.002f, 1 - Num.Smooth(Brawl.Smashes[i < 2 ? 1 : 0] - 0.002f, Brawl.Smashes[i < 2 ? 1 : 0] + 0.02f, eatenAt)); Shrunk = sizes; } else Shrunk = null;
    }
    /// <summary>FERROX has burnt it out: limbs and head fly off in the burst, the trunk falls to dust at the end.</summary>
    void Burnt()
    {
        sizes ??= new float[Pose.P.Length]; Array.Fill(sizes, 1f); float gone = MathF.Max(0.002f, 1 - Num.Smooth(Brawl.Bursts, Brawl.Bursts + 0.025f, eatenAt)); foreach (var l in Rig.Limbs) sizes[l.Upper] = gone; sizes[Rig.Neck1] = gone; sizes[Rig.Hips] = 1 - 0.998f * Num.Smooth(0.96f, 1, eatenAt); Shrunk = sizes;
        /* it is drawn where his claws have it, sunk into its flank, and turns with them; the rules hold it a hand's breadth farther off */
        float on = Num.Smooth(0.05f, 0.2f, eatenAt); var hips = Pose.P[Rig.Hips]; var trunk = 0.45f * hips + 0.55f * Pose.P[Rig.Chest]; var upright = Quaternion.CreateFromAxisAngle(Vector3.UnitY, Yaw); var sag = Quaternion.CreateFromAxisAngle(Vector3.Normalize(eater.Turned(Vector3.UnitZ)), 0.1f * MathF.Sin(2.1f * time)); CarryTurn = Quaternion.Slerp(upright, sag * upright, on);
        CarryAt = Vector3.Lerp(Root, eater.Claws + eater.Turned(Vector3.UnitZ) * 0.3f * Scale - Vector3.Transform(trunk * Scale, CarryTurn), on); Carried = 1;
    }
    /// <summary>Between the tips of both claws, or of the one that is left.</summary>
    Vector3 Claws { get { Vector3 at = default; int n = 0; foreach (var l in Rig.Limbs) if (l.Fore && lost[l.Left ? 1 : 2] < 0.5f) { at += PalmAt(l); n++; } return n == 0 ? ToWorld(Pose.P[Rig.Chest] + Vector3.UnitZ) : ToWorld(at / n); } }

    // ---------------------------------------------------------------- eaten by SKRITCH
    readonly int[] course = { 0, 1, 2, 3 }; /* its limbs, the nearest to the teeth first */ bool served;
    /// <summary>Which bite takes what: nothing yet (it tears the hide), hand and forearm, the next, a foot, the other one and the first arm, thighs and head, the breast; what is left goes with the last gulp.</summary>
    void Gnawed()
    {
        if (!served) { served = true; var m = eater.MouthAt; for (int i = 0; i < 4; i++) for (int k = 3; k > i; k--) if ((ToWorld(Pose.P[Rig.Limbs[course[k]].Lower]) - m).LengthSquared() < (ToWorld(Pose.P[Rig.Limbs[course[k - 1]].Lower]) - m).LengthSquared()) (course[k], course[k - 1]) = (course[k - 1], course[k]); }
        int n = Pose.P.Length; sizes ??= new float[n]; Array.Fill(sizes, 1f); float Gone(int bite) { float at = Brawl.Gnaws[bite]; return MathF.Max(0.002f, 1 - Num.Smooth(at - 0.004f, at + 0.018f, eatenAt)); }
        void Off(int bone, float k) { if (bone >= 0) sizes[bone] = MathF.Min(sizes[bone], k); } var L = Rig.Limbs;
        Off(L[course[0]].Lower, Gone(1)); Off(L[course[1]].Lower, Gone(2)); Off(L[course[2]].Lower, Gone(3)); Off(L[course[3]].Lower, Gone(4)); Off(L[course[0]].Upper, Gone(4)); Off(L[course[1]].Upper, Gone(5)); if (Species == Species.Deepmaw) Off(Rig.Jaw, Gone(4)); /* most of him is head: the jaw goes first, a bite before the rest */ Off(Rig.Neck1, Gone(5)); Off(L[course[2]].Upper, Gone(6)); Off(L[course[3]].Upper, Gone(6)); Off(Rig.Chest, Gone(6)); Off(Rig.Spine2, 1 - 0.998f * Num.Smooth(0.95f, 0.985f, eatenAt)); Off(Rig.Hips, 1 - 0.998f * Num.Smooth(0.965f, 1, eatenAt)); Shrunk = sizes;
    }
    /// <summary>For the teeth: what the next bite takes.</summary>
    Vector3 Morsel(float u)
    {
        int k = 0; while (k < 6 && u > Brawl.Gnaws[k] + 0.03f) k++; int bone = !served ? Rig.Spine2 : k switch { 0 => Rig.Spine2, 1 => Rig.Limbs[course[0]].Lower, 2 => Rig.Limbs[course[1]].Lower, 3 => Rig.Limbs[course[2]].Lower, 4 => Rig.Limbs[course[3]].Lower, 5 => Rig.Neck2, _ => Rig.Spine2 }; return ToWorld(Pose.P[bone]);
    }
}
