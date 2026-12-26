using System;
using Deepmaw.Core;
using Godot;

namespace Deepmaw;

/// <summary>
/// Plates of the ground that stand up out of a stomp: the middle is driven in, so round it the road breaks and tips outwards like petals, steep near the foot, flatter at the rim. They stay for a while and go down again.
/// Only drawn (the rules, the traffic and online guests know nothing of them); one call for all, never more than Slabs at once, the oldest give way.
/// </summary>
public partial class Fx
{
    public const int Slabs = 160; struct Petal { public Vector3 Hinge, Out; public float Wide, Long, Thick, Tip, Spin, Age, Life, Seed, Road; public bool On; } readonly Petal[] slabs = new Petal[Slabs]; int nextSlab, slabWarm = 3; MultiMeshInstance3D plates; readonly float[] slabBuf = new float[Slabs * 16];
    /// <summary>For pictures and tests: how many stand now.</summary>
    public int SlabsNow { get; private set; }
    void MakeSlabs()
    {
        var m = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/fx/slab.gdshader") }; m.SetShaderParameter(Names.Of("noise"), new NoiseTexture2D { Width = 128, Height = 128, Seamless = true, Normalize = true, GenerateMipmaps = true, Noise = new FastNoiseLite { Seed = 23, Frequency = 0.045f, FractalOctaves = 4 } });
        AddChild(plates = new MultiMeshInstance3D { Multimesh = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseCustomData = true, Mesh = new BoxMesh { Size = new Vector3(2, 2, 2) }, InstanceCount = Slabs, VisibleInstanceCount = 1 }, MaterialOverride = m, CustomAabb = new Aabb(-50000, -400, -50000, 100000, 800, 100000) }); plates.Multimesh.SetInstanceTransform(0, new Transform3D(Basis.FromScale(Vector3.One * 1e-3f), new Vector3(0, -390, 0)));
    }
    /// <summary>reach: how far the rules let the stomp go. foot: nothing stands up nearer than this, the monster is there.</summary>
    void Upheave(Vector3 at, float reach, float foot, bool heavy, bool sunk)
    {
        if (reach < 2 || w0 is not { } w) return; int n = Many(heavy ? 38 : 22); float turn = U() * Num.Tau;
        for (int i = 0; i < n; i++)
        {
            bool inner = i < n * 0.45f; int k = inner ? i : i - (int)MathF.Ceiling(n * 0.45f), of = Math.Max(1, inner ? (int)MathF.Ceiling(n * 0.45f) : n - (int)MathF.Ceiling(n * 0.45f)); float a = turn + (inner ? 0 : 0.4f) + (k + R(-0.28f, 0.28f)) / of * Num.Tau, far = inner ? MathF.Max(foot, R(0.24f, 0.38f) * reach) : MathF.Max(1.4f * foot, R(0.42f, 0.80f) * reach), size = (inner ? R(0.030f, 0.062f) : R(0.018f, 0.050f)) * reach * (U() < 0.15f ? 1.35f : 1);
            if (!inner) { /* in the middle of a plate of the mark, so that the cracks run round it (Rift) */ var at1 = Plates[k < 12 ? Middle + k : Inner + (k - 12) % 9]; if (0.75f * at1.Length() * reach < 1.3f * foot) at1 = Plates[Middle + 12 + k % 15]; var to = new Basis(Vector3.Up, riftTurn) * new Vector3(at1.X, 0, at1.Y); a = MathF.Atan2(to.X, to.Z); far = 0.75f * to.Length() * reach - size; }
            var out1 = new Vector3(MathF.Sin(a), 0, MathF.Cos(a)); bool leans = sunk && inner; var hinge = at + out1 * (leans ? far : far + size); if (!Dry(hinge.X, hinge.Z) || !Dry(at.X + out1.X * far, at.Z + out1.Z * far)) continue; hinge.Y = Ground(hinge.X, hinge.Z); if (w.Town is { } town1 && town1.Solid(hinge.X, hinge.Y + 1, hinge.Z)) continue;
            ref var q = ref slabs[nextSlab++ % Slabs]; q = new Petal { On = true, Hinge = hinge, Out = leans ? -out1 : out1 /* on the rim of the hole: the outer edge comes up, it leans in */, Wide = size * R(0.8f, 1.9f), Long = size, Thick = Math.Clamp(0.20f * size, 0.08f, 0.9f), Tip = leans ? R(0.18f, 0.55f) : inner ? R(0.35f, 0.95f) : R(0.12f, 0.5f), Spin = N() * 0.6f, Age = -0.20f * far / reach - 0.04f * U() /* it runs outwards, and not all is done in one picture */, Life = R(20, 28), Seed = U() * 60, Road = w.Town?.Paved(hinge.X, hinge.Z) == true ? 1 : 0 };
        }
    }
    void StandSlabs(float dt)
    {
        if (slabWarm > 0) { if (--slabWarm == 0) plates.Multimesh.VisibleInstanceCount = 0; return; } int o = 0;
        for (int i = 0; i < Slabs; i++)
        {
            ref var q = ref slabs[i]; if (!q.On) continue; float was = q.Age; q.Age += dt; if (q.Age > q.Life) { q.On = false; continue; } if (q.Age <= 0) continue; float t = q.Age;
            if (was <= 0) { var from = q.Hinge - q.Out * q.Long * 1.6f; for (int k = Many(3); k > 0; k--) Chunks.Add(from + new Vector3(N(), 0.2f, N()) * 0.4f * q.Long, (Vector3.Up * R(1.2f, 2.6f) - q.Out * R(-0.4f, 0.7f) + new Vector3(N(), 0, N()) * 0.5f) * 2.2f * MathF.Sqrt(q.Long), R(0.06f, 0.2f) * q.Long, Grey * R(0.6f, 1.5f), R(3, 6), from.Y, 0, 0, R(0.4f, 0.9f)); Smoke(from, Vector3.Up * 1.5f * MathF.Sqrt(q.Long), 0.5f * q.Long, R(1, 1.6f) * q.Long, R(0.7f, 1.3f), Tan, 0.6f, 0, 0, Pic.Wisp, 0, 1.6f); }
            float up = MathF.Min(1, t / 0.13f); up = up * (2 - up) + (t > 0.13f ? 0.16f * MathF.Exp(-9 * (t - 0.13f)) * MathF.Sin(26 * (t - 0.13f)) : 0); /* thrown up, a little too far, and it settles */ float down = Num.Smooth(q.Life - 3.5f, q.Life, q.Age), tip = q.Tip * up * (1 - 0.8f * down);
            var side = Vector3.Up.Cross(q.Out).Normalized(); var turn = new Basis(side, tip) * new Basis(Vector3.Up, MathF.Atan2(q.Out.X, q.Out.Z) + q.Spin * up); var mid = q.Hinge + new Basis(side, tip) * (-q.Out * q.Long) + Vector3.Up * (0.35f * q.Thick * up - 1.6f * q.Thick * (1 - up) - (2.2f * q.Thick + 0.2f * q.Long) * down); var x = turn.X * q.Wide; var y = turn.Y * q.Thick; var z = turn.Z * q.Long; int b = o++ * 16;
            slabBuf[b] = x.X; slabBuf[b + 1] = y.X; slabBuf[b + 2] = z.X; slabBuf[b + 3] = mid.X; slabBuf[b + 4] = x.Y; slabBuf[b + 5] = y.Y; slabBuf[b + 6] = z.Y; slabBuf[b + 7] = mid.Y; slabBuf[b + 8] = x.Z; slabBuf[b + 9] = y.Z; slabBuf[b + 10] = z.Z; slabBuf[b + 11] = mid.Z; slabBuf[b + 12] = q.Seed; slabBuf[b + 13] = q.Road; slabBuf[b + 14] = 1 - 0.5f * Num.Clamp01(t / 12); slabBuf[b + 15] = 0;
        }
        if (o > 0 || SlabsNow > 0) plates.Multimesh.VisibleInstanceCount = o; SlabsNow = o; if (o > 0) RenderingServer.MultimeshSetBuffer(plates.Multimesh.GetRid(), slabBuf);
    }
}
