using System;
using Godot;

namespace Deepmaw;

/// <summary>Dust of breaking houses: a fixed number of puffs in one draw call; the card moves them, the oldest give way to new ones.</summary>
public partial class DustView : MultiMeshInstance3D
{
    const int Most = 1400; int next; readonly ShaderMaterial look; readonly Deepmaw.Core.Rng rng = new(5);
    public DustView() { look = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/city/dust.gdshader") }; Multimesh = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, UseCustomData = true, Mesh = new QuadMesh { Size = new Vector2(2, 2), Material = look }, InstanceCount = Most }; for (int i = 0; i < Most; i++) Multimesh.SetInstanceCustomData(i, new Color(0, 0, 0, -1000)); CastShadow = ShadowCastingSetting.Off; CustomAabb = new Aabb(new Vector3(-4000, -100, -4000), new Vector3(8000, 1500, 8000)); }
    public void Clear() { for (int i = 0; i < Most; i++) Multimesh.SetInstanceCustomData(i, new Color(0, 0, 0, -1000)); }
    public void Time(float t) => look.SetShaderParameter(Names.Of("match_time"), t);
    /// <summary>n puffs round a point. wide: how far apart they start (m); out: thrown sideways (m/s); up: thrown up; size: how big they grow.</summary>
    public void Puff(float x, float y, float z, int n, float wide, float outward, float up, float size, float life, float now, float late = 0)
    {
        for (int i = 0; i < n; i++) { float a = rng.Range(0, 6.283f), r = MathF.Sqrt(rng.Next()), c = MathF.Cos(a), s = MathF.Sin(a), k = rng.Range(0.5f, 1.3f); int q = next = (next + 1) % Most;
            Multimesh.SetInstanceTransform(q, new Transform3D(Basis.Identity, new Vector3(x + c * r * wide, y + rng.Range(0, 0.4f) * size, z + s * r * wide))); Multimesh.SetInstanceCustomData(q, new Color(c * outward * k, up * rng.Range(0.3f, 1.2f), s * outward * k, now + rng.Range(0, late))); float z1 = size * rng.Range(0.7f, 1.3f); Multimesh.SetInstanceColor(q, new Color(z1 * 0.3f, z1, life * rng.Range(0.7f, 1.3f), rng.Next())); }
    }
}
