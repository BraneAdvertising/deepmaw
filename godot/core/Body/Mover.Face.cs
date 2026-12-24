using System;
using System.Numerics;
using Deepmaw.Core.Combat;

namespace Deepmaw.Core.Body;

/// <summary>The shapes of the face and the hide that every model of the pack has (kaiju/runtime.js); a model without one of them leaves it out.</summary>
public enum Shape { BlinkL, BlinkR, Angry, Pain, Squint, SnarlL, SnarlR, Nostril, LipUp, LipDown, Wide, Puff, Gulp1, Gulp2, Gulp3, Tongue, JawFix, WoundOpen, WoundEyeL, Charge1, Charge2, Charge3, Charge4, Charge5, Count }

/// <summary>What the face shows: lids, anger, pain, swallowing, open wounds, and the body that lights up before the ray or the great blast.</summary>
public sealed partial class Mover
{
    /// <summary>Weights 0..1, by Shape.</summary>
    public readonly float[] Face = new float[(int)Shape.Count];
    public static readonly string[] ShapeNames = { "blink_L", "blink_R", "brow_angry", "brow_pain", "squint", "snarl_L", "snarl_R", "nostril_flare", "lip_upper_up", "lip_lower_down", "mouth_wide", "cheek_puff", "gulp_1", "gulp_2", "gulp_3", "tongue_out", "jaw_open_fix", "wound_open", "wound_eye_L", "chg_1", "chg_2", "chg_3", "chg_4", "chg_5" };
    /// <summary>0..1: how bright the body burns, and how much of its armour is broken.</summary>
    public float Charge { get; private set; }
    public float Broken { get; private set; }
    /// <summary>How far the wounded hide has opened, 0..1: scratches first, most of its places when it is nearly beaten; it closes slowly.</summary>
    public float Wounds { get; private set; }
    float lid = 2, lidT = -1, swallow = -1, anger, pain, wince, ache, acheFor; bool chewed; int[] chargeBones; static readonly (string bone, float x, float y, int step)[] opens = Opens();
    static (string, float, float, int)[] Opens()
    {
        var l = new System.Collections.Generic.List<(string, float, float, int)> { ("x_chg_gill_L", 0, -42, 3), ("x_chg_gill_R", 0, 42, 3), ("x_chg_cowl_L", 33, 0, 1), ("x_chg_cowl_R", 33, 0, 1) }; for (int i = 0; i < 6; i++) { l.Add(($"x_chg_quill_{i}_L", 42, 0, 2)); l.Add(($"x_chg_quill_{i}_R", 42, 0, 2)); } return l.ToArray();
    }

    /// <summary>After the acts, before the trunk is posed.</summary>
    void Mimic(Monster m, Fighter f, float r, float dt)
    {
        float slow = 0.45f + 0.55f * soft, health = f?.Health ?? 1, hurt = 1 - health; bool fights = f != null && (f.Busy || f.Braced || f.RayTime > 0 || f.Holder >= 0);
        // lids: now and then, slower the bigger the eye; a blow shuts them, one who lies senseless keeps them shut
        lid -= dt; if (lid <= 0) { lidT = 0; lid = rng.Chance(0.2f) ? 0.45f / slow : rng.Range(2.2f, 6.5f) / MathF.Sqrt(slow); } float shut = 0, blink = 0.2f / slow; if (lidT >= 0) { lidT += dt; shut = Bell(0, blink, lidT); if (lidT > blink) lidT = -1; }
        wince = f != null && f.HurtAt >= hurtSeen && f.HurtAt > -90 && f.HurtAt == hurtSeen && flinched != f.HurtAt ? 1 : Num.Damp(wince, 0, 5 * slow, dt); if (f != null) flinched = f.HurtAt; shut = MathF.Max(shut, MathF.Max(MathF.Min(1, 1.2f * wince), lying > 0.9f ? 0.92f : 0));
        anger = Num.Damp(anger, fights || roarT >= 0 ? 1 : 0.35f, fights ? 7 : 0.8f, dt); /* a blow stays on the face for a moment: mouth torn open, head jerked aside, then it is swallowed */ if (wince > 0.95f) acheFor = 0.45f / slow; acheFor -= dt; ache = Num.Damp(ache, acheFor > 0 && lying < 0.1f ? 1 : 0, acheFor > 0 ? 22 * slow : 5 * slow, dt); if (ache < 0.01f) ache = 0; { float k = ache * (fights && f.Phase != Phase.Recoil ? 0.25f : 1); act.Jaw += 0.62f * k; act.NeckY += 0.22f * k * ((m.Id & 1) == 0 ? 1 : -1); act.NeckX -= 0.12f * k; }
        pain = Num.Damp(pain, MathF.Max(MathF.Max(hurt, MathF.Max(wince, ache)), f is { Stun: > 0 } or { Holder: >= 0 } ? 0.9f : 0), 6, dt);
        float strike = f != null && f.Attack != Attack.None && f.Phase != Phase.Recoil ? 1 : 0, snarl = Math.Clamp(0.12f + 0.45f * (anger - 0.35f) / 0.65f + 0.55f * strike + roarUp, 0, 1) * (1 - 0.8f * lying);
        // a swallow runs down the throat after a bite that tore something off, and after a monster that went down whole
        if (f != null && f.Attack is Attack.Chomp or Attack.Seize && f.Phase == Phase.Hold) chewed = f.Torn || f.Attack == Attack.Seize && f.PhaseU > 0.8f; else if (chewed) { chewed = false; swallow = 0; }
        if (swallow >= 0) { swallow += dt * 1.1f * slow; if (swallow > 1.2f) swallow = -1; }
        Charge = Num.Damp(Charge, f == null ? 0 : f.Beam.Lit ? 1 : f.Charge >= 0 ? Num.Clamp01(0.25f + f.Charge) : f.RayTime > 0 ? Num.Clamp01(f.RayTime / Tuning.RayDraw(r)) : feast, Charge > 0.9f ? 4 : 8, dt); if (Charge < 0.004f) Charge = 0; Broken = Num.Clamp01(1.15f * hurt); float open = hurt < 0.08f ? 0 : 0.10f + 0.62f * MathF.Pow(hurt, 1.2f); Wounds = fresh ? open : Num.Damp(Wounds, open, open > Wounds ? 6 : 0.7f, dt); if (Wounds < 0.004f) Wounds = 0;
        Set(Shape.BlinkL, MathF.Max(shut, 0.55f * Num.Smooth(0.45f, 0.8f, hurt))); Set(Shape.BlinkR, shut); Set(Shape.Angry, anger * (1 - 0.6f * pain)); Set(Shape.Pain, pain); Set(Shape.Squint, 0.35f * strike + 0.4f * pain); Set(Shape.SnarlL, snarl); Set(Shape.SnarlR, snarl * (1 - 0.3f * pain)); Set(Shape.Nostril, 0.2f + 0.5f * effort + roarUp);
        Set(Shape.LipUp, 0.6f * strike + 0.7f * roarUp); Set(Shape.LipDown, 0.5f * strike + 0.6f * roarUp); Set(Shape.Wide, 0.5f * roarUp); Set(Shape.Gulp1, Bell(0, 0.5f, swallow)); Set(Shape.Gulp2, Bell(0.3f, 0.8f, swallow)); Set(Shape.Gulp3, Bell(0.6f, 1.15f, swallow)); Set(Shape.Puff, 0.8f * Bell(0, 0.45f, swallow)); Set(Shape.Tongue, 0.7f * roarUp + 0.35f * MathF.Max(0, effort - 0.6f)); Set(Shape.JawFix, act.Jaw / 1.24f);
        Set(Shape.WoundOpen, Num.Smooth(0.45f, 0.8f, hurt)); Set(Shape.WoundEyeL, Num.Smooth(0.6f, 0.75f, hurt)); for (int i = 0; i < 5; i++) Set(Shape.Charge1 + i, Num.Smooth(0.2f * i, 0.2f * i + 0.2f, Charge));
    }
    float flinched = -99;
    void Set(Shape s, float w) => Face[(int)s] = Num.Clamp01(w);
    /// <summary>Gills, cowls and quills open with the charge.</summary>
    void OpenUp()
    {
        if (chargeBones == null) { chargeBones = new int[opens.Length]; for (int i = 0; i < opens.Length; i++) chargeBones[i] = Rig.Find(opens[i].bone); } if (Charge <= 0) return;
        for (int i = 0; i < opens.Length; i++) if (chargeBones[i] >= 0) { var o = opens[i]; float k = Rad * Face[(int)Shape.Charge1 + o.step - 1]; Pose.Turn[chargeBones[i]] *= Pose.Euler(o.x * k, o.y * k, 0); }
    }
}
