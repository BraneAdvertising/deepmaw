using System;
using System.Numerics;

namespace Deepmaw.Core.Body;

/// <summary>What is loose on a body (web: the 'flesh' and the extras of js/weight.js): belly, throat, thighs and flanks lag behind the bones and swing on after a step, a stop, a landing or a blow, slower the larger the body; quills and gill fans shiver, and FERROX's plates rattle where the others wobble.</summary>
public sealed partial class Mover
{
    public const int Softs = 6; struct Soft { public int Bone; public Vector3 At, X, V, Late; public float Rate, Amount, Breath, Side, Reach; }
    readonly Soft[] softs = new Soft[Softs];
    /// <summary>For the skin's shader, in the frame of the model: the middle of each soft place and one over its reach; how far it is off; how far a moment ago (the wave runs outward).</summary>
    public readonly Vector4[] SoftAt = new Vector4[Softs], SoftBy = new Vector4[Softs], SoftLate = new Vector4[Softs];
    /// <summary>How far the furthest of them is off, in radii; nothing to draw below a thousandth.</summary>
    public float Wobble { get; private set; }
    Spring fan, rattle; int[] loose; int[] looseKind; float hipWas, hipV; bool softsMade;

    void MakeSofts()
    {
        softsMade = true; var at = Rig.At; float y0 = at[Rig.Hips].Y, body = Math.Clamp(y0, 0.6f, 1.2f); var s1 = at[Rig.Spine1]; var s2 = at[Rig.Spine2]; var ch = at[Rig.Chest]; var nk = at[Rig.Neck1]; var th = at[Rig.Limbs[0].Upper]; var kn = at[Rig.Limbs[0].Lower];
        void Put(int i, int bone, Vector3 p, float reach, float rate, float amount, float breath) => softs[i] = new Soft { Bone = bone, At = p - at[bone], Reach = reach, Rate = rate, Amount = amount, Breath = breath, Side = MathF.Abs(p.X) < 0.01f ? 0 : MathF.Sign(p.X) };
        Put(0, Rig.Spine1, new(0, s1.Y - 0.3f * body, s1.Z + 0.02f), 0.6f, 15, 1, 1); Put(1, Rig.Neck1, new(0, 0.5f * (ch.Y + nk.Y) - 0.3f, 0.45f * ch.Z + 0.55f * nk.Z), 0.45f, 18, 0.85f, 0.7f);
        for (int k = 0; k < 2; k++) { float s = k == 0 ? 1 : -1; Put(2 + k, Rig.Limbs[k].Upper, new(s * MathF.Abs(0.4f * th.X + 0.6f * kn.X), 0.55f * th.Y + 0.45f * kn.Y, 0.6f * th.Z + 0.4f * kn.Z), 0.42f, 20, 0.8f, 0); Put(4 + k, Rig.Spine2, new(s * 0.38f, 0.5f * (s1.Y + s2.Y) - 0.02f, 0.5f * (s1.Z + s2.Z)), 0.44f, 19, 0.6f, 0.8f); }
        int n = 0; for (int i = 0; i < Rig.Names.Length; i++) if (KindOf(Rig.Names[i]) > 0) n++; loose = new int[n]; looseKind = new int[n]; n = 0; for (int i = 0; i < Rig.Names.Length; i++) if (KindOf(Rig.Names[i]) is > 0 and var q) { loose[n] = i; looseKind[n++] = q; }
    }
    static int KindOf(string b) => b.StartsWith("x_chg_quill") ? 1 : b.StartsWith("x_chg_gill") ? 2 : b.StartsWith("x_chg_hackle") ? 1 : b.StartsWith("x_chg_cowl") || b.StartsWith("x_chg_stack") || b.StartsWith("x_chg_baffle") || b.StartsWith("x_chg_shutter") ? 3 : b.StartsWith("x_feed_") ? 4 : 0;
    /// <summary>af, al: how much the speed has changed along the body and to its left, radii a second. down: the shock of a landing.</summary>
    void Loose(Monster m, float af, float al, float down, float r, float dt)
    {
        if (!softsMade) MakeSofts(); float heavy = m.Heavy, hit = 0; if (wince > 0.95f) hit = 1; float hv = (Pose.Hips.Y - hipWas) / dt, dh = fresh ? 0 : Math.Clamp(hv - hipV, -3, 3); hipWas = Pose.Hips.Y; hipV = fresh ? 0 : hv; if (fresh) for (int i = 0; i < Softs; i++) softs[i].X = softs[i].V = softs[i].Late = default;
        float step = 0; for (int i = 0; i < 4; i++) if ((Landed & 1 << i) != 0) step = MathF.Max(step, walk); fan.V += (0.5f * af + 0.9f * step * (0.4f + 0.6f * heavy) + 1.6f * down + 3 * hit) * soft; rattle.V += (1.4f * step + 2.2f * down + 5 * hit) * soft; float buzz = roarUp > 0.05f ? roarUp : 0;
        fan.Step(0, 26 * soft, 0.2f, dt); rattle.Step(0, 62 * MathF.Max(0.3f, soft), 0.09f, dt);
        float f = 0.16f * MathF.Tanh((fan.X + 0.05f * buzz * MathF.Sin(time * 50 * soft)) / 0.16f), p = 0.05f * MathF.Tanh((rattle.X + 0.012f * buzz * MathF.Sin(time * 71)) / 0.05f);
        for (int i = 0; i < loose.Length; i++)
        {
            float ph = i * 1.7f, side = Rig.At[loose[i]].X >= 0 ? 1 : -1; Pose.Turn[loose[i]] *= looseKind[i] switch { 1 => Pose.Euler(0.3f * f, 0, 0.8f * f * MathF.Sin(ph * 2.1f)), 2 => Pose.Euler(0.5f * f, 0.55f * gills * side, 0), 3 => Pose.Euler(-0.16f * vents, 0.6f * p * MathF.Sin(ph + 1) * side, p * MathF.Sin(ph + 1)), _ => Pose.Euler(0.35f * Math.Clamp(danglerX.X, -0.4f, 0.4f), 0, 0.35f * Math.Clamp(danglerZ.X, -0.4f, 0.4f)) };
        }
        Wobble = 0; if (C.Machine) return; int steps = Math.Clamp((int)MathF.Ceiling(dt * 120 - 1e-4f), 1, 12); float h = dt / steps, slowed = MathF.Max(0.3f, soft), wave = buzz * 9 * MathF.Sin(time * 58 * (0.4f + 0.6f * soft)) * soft; const float lim = 0.075f, z = 0.2f;
        for (int i = 0; i < Softs; i++)
        {
            ref var s = ref softs[i]; s.V += new Vector3(-0.55f * al, -0.55f * down - 0.6f * dh, -0.5f * af - 1.6f * hit * soft) * s.Amount; for (int k = 0; k < 4; k++) if ((Landed & 1 << k) != 0 && (s.Side == 0 || s.Side > 0 == Rig.Limbs[k].Left)) s.V.Y -= (Rig.Limbs[k].Fore ? 0.35f : 0.6f) * walk * (0.5f + 0.5f * heavy);
            float o = s.Rate * slowed, a = 1 / (1 + 2 * z * o * h); for (int k = 0; k < steps; k++) { s.V = (s.V - h * o * o * s.X + new Vector3(0, wave * (i < 2 ? 4 : 1.6f) * h, 0)) * a; s.X += h * s.V; } float len = s.X.Length(); if (len > 1.5f * lim) { s.X *= 1.5f * lim / len; s.V *= 0.7f; len = 1.5f * lim; }
            s.Late = Vector3.Lerp(s.X, s.Late, MathF.Exp(-dt * 0.55f * o)); float held = len > 1e-5f ? lim * MathF.Tanh(len / lim) / len : 1, breathes = 0.012f * s.Breath * (0.5f + 0.5f * MathF.Sin(breath)) * (0.6f + 0.8f * effort + 1.4f * still); Wobble = MathF.Max(Wobble, MathF.Max(len, breathes));
            var c = Pose.P[s.Bone] + Vector3.Transform(s.At, Pose.Q[s.Bone]); SoftAt[i] = new(c, 1 / s.Reach); SoftBy[i] = new(s.X * held, breathes); SoftLate[i] = new(s.Late * held, breathes);
        }
    }
}
