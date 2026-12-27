using System;
using System.Numerics;

namespace Deepmaw.Core.Body;

/// <summary>
/// The first layer of docs/MOTION.md: clips with key poses set by hand (tools/motion/*.py, Blender), start, stop and turn for all four, for DEEPMAW the walk of a giant and the run of a small one as well. They move hips, back, neck, head, arms and tail;
/// the feet stay where the ground holds them (Step, Legs) and the springs lie on top. The walk runs by the rules' clock of the steps, the others by their own time, slower with size. Picture only: no rule knows of it.
/// </summary>
public sealed partial class Mover
{
    /// <summary>Off: the formulas alone, to compare.</summary>
    public static bool Clips = true;
    const int Rows = 33; static readonly int Wide = 3 + 3 * ClipsDeepmaw.Bones.Length;
    /// <summary>One species' clips; no Heavy: it walks by the formulas.</summary>
    sealed record ClipSet(short[] Heavy, short[] Light, short[] Start, short[] Stop, short[] Turn, float StartTime, float StopTime, float TurnTime, short[] StepHeavy = null, short[] StepLight = null, short[] HandHeavy = null, short[] HandLight = null, short[] Gallop = null) { public short[] Swim, Under, Duck, Rise, Veer; };
    static readonly ClipSet[] sets =
    {
        new(ClipsDeepmaw.Heavy, ClipsDeepmaw.Light, ClipsDeepmaw.Start, ClipsDeepmaw.Stop, ClipsDeepmaw.Turn, ClipsDeepmaw.StartTime, ClipsDeepmaw.StopTime, ClipsDeepmaw.TurnTime, ClipsDeepmaw.StepHeavy, ClipsDeepmaw.StepLight) { Swim = ClipsDeepmaw.Swim, Under = ClipsDeepmaw.Under, Duck = ClipsDeepmaw.Duck, Rise = ClipsDeepmaw.Rise, Veer = ClipsDeepmaw.Veer },
        new(ClipsFerrox.Heavy, ClipsFerrox.Light, ClipsFerrox.Start, ClipsFerrox.Stop, ClipsFerrox.Turn, ClipsFerrox.StartTime, ClipsFerrox.StopTime, ClipsFerrox.TurnTime, ClipsFerrox.StepHeavy, ClipsFerrox.StepLight) { Swim = ClipsFerrox.Swim, Under = ClipsFerrox.Under, Duck = ClipsFerrox.Duck, Rise = ClipsFerrox.Rise, Veer = ClipsFerrox.Veer },
        new(ClipsGormaul.Heavy, ClipsGormaul.Light, ClipsGormaul.Start, ClipsGormaul.Stop, ClipsGormaul.Turn, ClipsGormaul.StartTime, ClipsGormaul.StopTime, ClipsGormaul.TurnTime, ClipsGormaul.StepHeavy, ClipsGormaul.StepLight, ClipsGormaul.HandHeavy, ClipsGormaul.HandLight, ClipsGormaul.Gallop) { Swim = ClipsGormaul.Swim, Under = ClipsGormaul.Under, Duck = ClipsGormaul.Duck, Rise = ClipsGormaul.Rise, Veer = ClipsGormaul.Veer },
        new(ClipsSkritch.Heavy, ClipsSkritch.Light, ClipsSkritch.Start, ClipsSkritch.Stop, ClipsSkritch.Turn, ClipsSkritch.StartTime, ClipsSkritch.StopTime, ClipsSkritch.TurnTime, ClipsSkritch.StepHeavy, ClipsSkritch.StepLight, ClipsSkritch.HandHeavy, ClipsSkritch.HandLight, ClipsSkritch.Gallop) { Swim = ClipsSkritch.Swim, Under = ClipsSkritch.Under, Duck = ClipsSkritch.Duck, Rise = ClipsSkritch.Rise, Veer = ClipsSkritch.Veer },
    };
    int[] clipBone; readonly float[] clip = new float[3 + 3 * 24]; float clipOn, startAt = 9, stopAt = 9, turnAt, turnOn, turnSide = 1; bool clipWent;

    /// <summary>The feet step by the clip.</summary>
    bool steps => Clips && sets[(int)Species].StepHeavy != null && Swim < 0.3f;

    static void Add(float[] to, short[] c, float t, float k, bool loop, float side = 1)
    {
        if (k == 0 || c == null) return; t = loop ? t - MathF.Floor(t) : Math.Clamp(t, 0, 1); float at = t * (Rows - 1); int a = Math.Min((int)at, Rows - 2); float f = at - a; a *= Wide; int b = a + Wide;
        for (int i = 0; i < Wide; i++) { float v = c[a + i] + (c[b + i] - c[a + i]) * f; /* the other side: left and right, and turns about Y and Z, change places */ bool flip = i < 3 ? i == 0 : (i % 3) != 0; to[i] += v * k * (flip ? side : 1); }
    }

    /// <summary>Once a picture, before the trunk: what the clips say now. Sets clipOn, the share the formulas give up.</summary>
    void Play(Monster m, Combat.Fighter fight, bool walking, float dt)
    {
        Array.Clear(clip); if (!Clips) { clipOn = 0; return; } var K = sets[(int)Species];
        if (clipBone == null) { clipBone = new int[ClipsDeepmaw.Bones.Length]; for (int i = 0; i < clipBone.Length; i++) { clipBone[i] = Rig.Find(ClipsDeepmaw.Bones[i]); if (clipBone[i] < 0) clipBone[i] = Rig.Find("x_" + ClipsDeepmaw.Bones[i]); } }
        float calm = (1 - Swim) * (1 - lying) * (1 - MathF.Max(act.Grip, act.AimHead)) * (m.Air ? 0 : 1), slow = 1 / MathF.Max(0.3f, MathF.Sqrt(soft)), hv = Num.Clamp01(m.Heavy); clipOn = K.Heavy == null ? 0 : calm * walk;
        bool go = m.In.MoveX * m.In.MoveX + m.In.MoveZ * m.In.MoveZ > 0.01f && walking; if (fresh) clipWent = go; if (go && !clipWent) { startAt = 0; stopAt = 9; } if (!go && clipWent && walk > 0.4f) { stopAt = 0; startAt = 9; } clipWent = go;
        startAt += dt / (K.StartTime * slow); stopAt += dt / (K.StopTime * slow);
        bool turns = MathF.Abs(m.TurnNow) > 0.25f; if (turns) { float s = MathF.Sign(m.TurnNow); if (turnOn < 0.02f) { turnSide = s; turnAt = 0; } if (s != turnSide) turns = false; } turnAt += dt / (K.TurnTime * slow); turnOn = Num.Damp(turnOn, turns ? Num.Smooth(0.2f, 0.7f, MathF.Abs(m.TurnNow)) : 0, (turns ? 7 : 9) / slow, dt);
        if (clipOn > 0) { float turn = phase + 0.012f * Drift(2 * phase, m.Id + 7) /* the left foot lands at 0 */, more = 1 + 0.16f * Drift(2 * phase, m.Id + 3); float rush = K.Gallop == null ? 0 : gallop; Add(clip, K.Heavy, turn, clipOn * hv * more * (1 - rush), true); Add(clip, K.Light, turn, clipOn * (1 - hv) * more * (1 - rush), true); Add(clip, K.Gallop, turn, clipOn * more * rush, true); }
        if (startAt < 1) Add(clip, K.Start, startAt, calm, false); if (stopAt < 1) Add(clip, K.Stop, stopAt, calm, false); if (turnOn > 0.01f) Add(clip, K.Turn, turnAt, calm * turnOn, false, turnSide);
        if (Swim > 0) Paddles(m, K, slow, dt); else { duckAt = riseAt = 9; veerOn = 0; }
        Blows(m, fight, dt); const float deg = MathF.PI / 18000; for (int i = 0; i < 3; i++) clip[i] *= 0.001f; for (int i = 3; i < Wide; i++) clip[i] *= deg;
    }

    float duckAt = 9, riseAt = 9, veerAt, veerOn, veerSide = 1; bool under;
    /// <summary>In the water, over the wave of back and tail (Mover.Swim.cs): the beat, at the surface and under it, going under, coming up, turning.</summary>
    void Paddles(Monster m, ClipSet K, float slow, float dt)
    {
        float on = Swim * (1 - lying) * (1 - MathF.Max(act.Grip, act.AimHead)) * (leaps ? 0.3f : 1), hard = on * Math.Clamp(strength, 0.3f, 1.1f);
        if (Species != Species.Gormaul) /* his was made for a crawl */ Add(clip, K.Swim, Stroke, hard * (1 - Dived), true); Add(clip, K.Under, Stroke, hard * Dived, true);
        bool deep = under ? m.Sunk > 0.1f * m.R : m.Sunk > 0.2f * m.R; if (fresh) under = deep; if (deep && !under) { duckAt = 0; riseAt = 9; } if (!deep && under && !leaps) { riseAt = 0; duckAt = 9; } under = deep;
        duckAt += dt / (1.1f * slow); riseAt += dt / (1.3f * slow); if (duckAt < 1) Add(clip, K.Duck, duckAt, on, false); if (riseAt < 1) Add(clip, K.Rise, riseAt, on, false);
        float bend = curve * slow; /* a giant turns slowly and means it as much */ bool turns = MathF.Abs(bend) > 0.2f; if (turns) { float s = MathF.Sign(curve); if (veerOn < 0.02f) { veerSide = s; veerAt = 0; } if (s != veerSide) turns = false; } veerAt += dt / (0.9f * slow); veerOn = Num.Damp(veerOn, turns ? Num.Smooth(0.15f, 0.7f, MathF.Abs(bend)) : 0, (turns ? 6 : 5) / slow, dt); if (veerOn > 0.01f) Add(clip, K.Veer, veerAt, on * veerOn, false, veerSide);
    }

    /// <summary>One foot's step from the clip: t 0 to 0.5 standing, 0.5 to 1 in the air. Side in R, height and way 0 to 1, heel and toes in radians.</summary>
    (float side, float height, float way, float heel, float toes) StepAt(float t, float heavy, bool fore)
    {
        float at = Math.Clamp(t, 0, 1) * 64; int a = Math.Min((int)at, 63); float f = at - a; a *= 5; var K = sets[(int)Species]; var h = fore ? K.HandHeavy : K.StepHeavy; var l = fore ? K.HandLight : K.StepLight;
        float V(int i) { float x = h[a + i] + (h[a + 5 + i] - h[a + i]) * f, y = l[a + i] + (l[a + 5 + i] - l[a + i]) * f; return y + (x - y) * heavy; } const float deg = MathF.PI / 18000; return (V(0) * 0.001f, V(1) * 0.001f, V(2) * 0.001f, V(3) * deg, V(4) * deg);
    }
    /// <summary>-1 to 1 for the n-th step: from the rules' count of the steps alone, so that everybody in a match sees the same.</summary>
    static float Chance(int n, int which) { uint x = (uint)(n * 374761393 + which * 668265263); x = (x ^ x >> 13) * 1274126177; return ((x ^ x >> 16) & 0xffff) / 32767.5f - 1; }
    /// <summary>The same, passing gently from step to step.</summary>
    static float Drift(float t, int which) { int n = (int)MathF.Floor(t); return Num.Lerp(Chance(n, which), Chance(n + 1, which), Num.Smooth(0, 1, t - n)); }

    /// <summary>The clip's turn of one bone (by its number in the clip).</summary>
    Quaternion ClipOf(int i) => Pose.Euler(clip[3 + 3 * i], clip[4 + 3 * i], clip[5 + 3 * i]);
    /// <summary>On top of what the formulas left: hips, back, neck, head, jaw. Arms and tail are asked for by their own methods.</summary>
    void Wear() { if (clipBone == null) return; var P = Pose; P.Hips += new Vector3(clip[0], clip[1], clip[2]); for (int i = 0; i < 8; i++) if (clipBone[i] >= 0) P.Turn[clipBone[i]] = P.Turn[clipBone[i]] * ClipOf(i); }
}
