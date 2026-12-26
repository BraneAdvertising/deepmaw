using System;
using Deepmaw.Core;
using Godot;

namespace Deepmaw;

/// <summary>
/// Holes in the road where somebody has stomped: up to eight, only drawn (shaders/fx/pit.gdshader says how). Only on level paved ground outside of houses; on Low only one, the newest of the player's own (Own). After a while rubble fills them.
/// The one who stomps keeps standing on the flat ground of the rules, so the bowl is shallow in its middle and deepest round the foot.
/// </summary>
public partial class Fx
{
    public const int Pits = 8; const float Fills = 17, Filled = 25, Gone = 28; readonly (MeshInstance3D Node, float Age, float Deep, float Seed)[] pits = new (MeshInstance3D, float, float, float)[Pits]; int nextPit, pitWarm = 3; public int PitsNow { get; private set; }
    /// <summary>Monster.Id of the one who plays here.</summary>
    public int Own = -1;
    void MakePits()
    {
        var m = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/fx/pit.gdshader"), RenderPriority = -20 }; m.SetShaderParameter(Names.Of("noise"), new NoiseTexture2D { Width = 256, Height = 256, Seamless = true, Normalize = true, GenerateMipmaps = true, Noise = new FastNoiseLite { Seed = 41, Frequency = 0.03f, FractalOctaves = 4 } });
        var box = new BoxMesh { Size = new Vector3(2, 0.5f, 2) }; for (int i = 0; i < Pits; i++) { AddChild(pits[i].Node = new MeshInstance3D { Mesh = box, MaterialOverride = m, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Visible = false }); pits[i].Age = Gone; }
    }
    /// <summary>r: size of the one who stomps, wide: radius of the hole with its rim. False: here the ground stays whole.</summary>
    bool Sink(Vector3 at, float r, float wide, bool own = false)
    {
        bool one = Amount < 0.7f; if (one && !own || r < 1 || w0?.Town is not { } town1) return false; int off = 0; for (int i = 0; i < 9; i++) { float a = i * Num.Tau / 8, d = i == 8 ? 0 : wide; float x = at.X + MathF.Sin(a) * d, z = at.Z + MathF.Cos(a) * d; if (!Dry(x, z) || MathF.Abs(Ground(x, z) - at.Y) > 0.05f) return false; if ((!town1.Paved(x, z) || town1.Solid(x, at.Y + 1, z)) && (i == 8 || ++off > 3)) return false; /* a wall or a bed may stand at its rim: the hole is drawn only where bare ground is seen, and a street is narrower than the hole of a giant */ }
        if (one) for (int i = 0; i < Pits; i++) if (pits[i].Age < Gone) { pits[i].Age = Gone; pits[i].Node.Visible = false; } /* the mark in the road stays */
        int k = -1; for (int i = 0; i < Pits; i++) if (pits[i].Age < Gone && pits[i].Node.Position.DistanceTo(at) < 0.6f * wide) k = i; /* the same place again: the old hole breaks open anew */ if (k < 0) k = nextPit++ % Pits;
        ref var p = ref pits[k]; p.Age = 0; p.Seed = U() * 9; p.Deep = 0.18f * r / wide; p.Node.Transform = new Transform3D(new Basis(Vector3.Up, U() * Num.Tau).Scaled(Vector3.One * wide), at); p.Node.SetInstanceShaderParameter(Names.Of("fade"), 1f); p.Node.Visible = true; Show(p); return true;
    }
    /// <summary>To measure what they cost.</summary>
    public void ShowPits(bool on) { foreach (var p in pits) p.Node.Visible = on && p.Age < Gone; }
    static void Show(in (MeshInstance3D Node, float Age, float Deep, float Seed) p) { float o = MathF.Min(1, p.Age / 0.14f); p.Node.SetInstanceShaderParameter(Names.Of("pit"), new Vector4(p.Deep, Num.Smooth(Fills, Filled, p.Age), 0.05f + 0.95f * o * (2 - o), p.Seed)); }
    void KeepPits(float dt)
    {
        if (pitWarm > 0) { foreach (var p in pits) { p.Node.Visible = pitWarm > 1; p.Node.Transform = new Transform3D(Basis.FromScale(Vector3.One * 1e-3f), lens + gaze * 3); } pitWarm--; return; } int n = 0;
        for (int i = 0; i < Pits; i++) { ref var p = ref pits[i]; if (p.Age >= Gone) continue; n++; float was = p.Age; p.Age += dt; if (p.Age >= Gone) { p.Node.Visible = false; continue; } if (was < 0.14f || p.Age > Fills && p.Age < Filled + 0.1f) Show(p); if (p.Age > Filled) p.Node.SetInstanceShaderParameter(Names.Of("fade"), 1 - Num.Smooth(Filled, Gone, p.Age)); } PitsNow = n;
    }
}
