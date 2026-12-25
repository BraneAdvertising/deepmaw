using System;
using System.Numerics;

namespace Deepmaw.Core.Body;

/// <summary>
/// The first layer of docs/MOTION.md: clips with key poses set by hand (tools/motion/*.py, Blender), so far for DEEPMAW: walk of a giant, run of a small one, start, stop, turn. They move hips, back, neck, head, arms and tail;
/// the feet stay where the ground holds them (Step, Legs) and the springs lie on top. The walk runs by the rules' clock of the steps, the others by their own time, slower with size. Picture only: no rule knows of it.
/// </summary>
public sealed partial class Mover
{
    /// <summary>Off: the formulas alone, to compare.</summary>
    public static bool Clips = true;
    const int Rows = 33; static readonly int Wide = 3 + 3 * ClipsDeepmaw.Bones.Length;
    int[] clipBone; readonly float[] clip = new float[3 + 3 * 24]; float clipOn, startAt = 9, stopAt = 9, turnAt, turnOn, turnSide = 1; bool clipWent;

    static void Add(float[] to, short[] c, float t, float k, bool loop, float side = 1)
    {
        if (k == 0) return; t = loop ? t - MathF.Floor(t) : Math.Clamp(t, 0, 1); float at = t * (Rows - 1); int a = Math.Min((int)at, Rows - 2); float f = at - a; a *= Wide; int b = a + Wide;
        for (int i = 0; i < Wide; i++) { float v = c[a + i] + (c[b + i] - c[a + i]) * f; /* the other side: left and right, and turns about Y and Z, change places */ bool flip = i < 3 ? i == 0 : (i % 3) != 0; to[i] += v * k * (flip ? side : 1); }
    }

    /// <summary>Once a picture, before the trunk: what the clips say now. Sets clipOn, the share the formulas give up.</summary>
    void Play(Monster m, bool walking, float dt)
    {
        Array.Clear(clip); if (!Clips || Species != Species.Deepmaw) { clipOn = 0; return; }
        if (clipBone == null) { clipBone = new int[ClipsDeepmaw.Bones.Length]; for (int i = 0; i < clipBone.Length; i++) clipBone[i] = Rig.Find(ClipsDeepmaw.Bones[i]); }
        float calm = (1 - Swim) * (1 - lying) * (1 - MathF.Max(act.Grip, act.AimHead)) * (m.Air ? 0 : 1), slow = 1 / MathF.Max(0.3f, MathF.Sqrt(soft)), hv = Num.Clamp01(m.Heavy); clipOn = calm * walk;
        bool go = m.In.MoveX * m.In.MoveX + m.In.MoveZ * m.In.MoveZ > 0.01f && walking; if (fresh) clipWent = go; if (go && !clipWent) { startAt = 0; stopAt = 9; } if (!go && clipWent && walk > 0.4f) { stopAt = 0; startAt = 9; } clipWent = go;
        startAt += dt / (0.75f * slow); stopAt += dt / (0.95f * slow);
        bool turns = MathF.Abs(m.TurnNow) > 0.25f; if (turns) { float s = MathF.Sign(m.TurnNow); if (turnOn < 0.02f) { turnSide = s; turnAt = 0; } if (s != turnSide) turns = false; } turnAt += dt / (0.7f * slow); turnOn = Num.Damp(turnOn, turns ? Num.Smooth(0.2f, 0.7f, MathF.Abs(m.TurnNow)) : 0, (turns ? 7 : 9) / slow, dt);
        float turn = phase; /* the left foot lands at 0 */ Add(clip, ClipsDeepmaw.Heavy, turn, clipOn * hv, true); Add(clip, ClipsDeepmaw.Light, turn, clipOn * (1 - hv), true);
        if (startAt < 1) Add(clip, ClipsDeepmaw.Start, startAt, calm, false); if (stopAt < 1) Add(clip, ClipsDeepmaw.Stop, stopAt, calm, false); if (turnOn > 0.01f) Add(clip, ClipsDeepmaw.Turn, turnAt, calm * turnOn, false, turnSide);
        const float deg = MathF.PI / 18000; for (int i = 0; i < 3; i++) clip[i] *= 0.001f; for (int i = 3; i < Wide; i++) clip[i] *= deg;
    }

    /// <summary>The clip's turn of one bone (by its number in the clip).</summary>
    Quaternion ClipOf(int i) => Pose.Euler(clip[3 + 3 * i], clip[4 + 3 * i], clip[5 + 3 * i]);
    /// <summary>On top of what the formulas left: hips, back, neck, head, jaw. Arms and tail are asked for by their own methods.</summary>
    void Wear() { if (clipBone == null) return; var P = Pose; P.Hips += new Vector3(clip[0], clip[1], clip[2]); for (int i = 0; i < 8; i++) if (clipBone[i] >= 0) P.Turn[clipBone[i]] = P.Turn[clipBone[i]] * ClipOf(i); }
}
