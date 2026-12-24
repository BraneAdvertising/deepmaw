using System;
using System.Collections.Generic;
using Deepmaw.Core;
using Godot;

namespace Deepmaw;

/// <summary>Draws the reefs: one MultiMesh for each kind in each square of 24 m, faded out where the water hides it anyway.</summary>
public partial class ReefView : Node3D
{
    readonly Reef reef; readonly float half; const float Square = 24;
    public ReefView() { }
    public ReefView(Reef r, Island isle) { reef = r; half = isle.Half; }
    static readonly int[] Style = { 0, 0, 1, 2, 3, 4, 5, 6 };
    static readonly uint[][] Tints = {   // colours of living coral: mostly brown, olive and cream, a few loud ones
        new uint[] { 0xffffff, 0xffffff, 0xffffff, 0xffffff, 0xffffff, 0xffffff }, new uint[] { 0xffffff, 0xffffff, 0xffffff, 0xffffff, 0xffffff, 0xffffff }, new uint[] { 0xa07a4c, 0x7a7f46, 0xb8955f, 0x6f6888, 0x5a7a88, 0xa86a72 },
        new uint[] { 0x8a6f48, 0x68733f, 0x7d5f68, 0x967c4e, 0x55736a, 0x74603f }, new uint[] { 0xa89048, 0x7f9048, 0x9a7448, 0xb8a468, 0x6f8a6a, 0xa87868 }, new uint[] { 0x8f3f78, 0xb04a3a, 0xb88a3a, 0x7a4a98, 0x9a3a58, 0xb0703a },
        new uint[] { 0xc0683a, 0xc09a3a, 0x7a4a8a, 0xa84a58, 0x4a78a0, 0xb88858 }, new uint[] { 0x8aa870, 0xa87a8a, 0x8a80a8, 0xb0a070, 0x70a098, 0x90a058 } };
    static readonly float[] Range = { 140, 22, 48, 75, 60, 40, 40, 24 };   // metres; the haze hides the small ones sooner
    public override void _Ready()
    {
        var shader = GD.Load<Shader>("res://shaders/sea/coral.gdshader"); var col = GD.Load<Texture2D>("res://assets/sea/coral_ground_02_diff.jpg"); var nor = GD.Load<Texture2D>("res://assets/sea/coral_ground_02_nor.jpg");
        var mesh = new ArrayMesh[Reef.Kinds]; for (int k = 0; k < Reef.Kinds; k++)
        {
            var m = new ShaderMaterial { Shader = shader }; m.SetShaderParameter("style", Style[k]); m.SetShaderParameter("rock_col", col); m.SetShaderParameter("rock_nor", nor); var t = new Vector3[6]; for (int i = 0; i < 6; i++) { var c = new Color((Tints[k][i] << 8) | 0xff).SrgbToLinear(); t[i] = new Vector3(c.R, c.G, c.B); } m.SetShaderParameter("tint", t);
            mesh[k] = CoralMesh.Of((Reef.Kind)k); mesh[k].SurfaceSetMaterial(0, m);
        }
        var sets = new Dictionary<(int, int, int), List<Reef.Piece>>(); foreach (var p in reef.Pieces) { var key = ((int)p.Kind, (int)MathF.Floor(p.X / Square), (int)MathF.Floor(p.Z / Square)); if (!sets.TryGetValue(key, out var l)) sets[key] = l = new(); l.Add(p); }
        foreach (var ((k, i, j), l) in sets)
        {
            var at = new Vector3((i + 0.5f) * Square, -6, (j + 0.5f) * Square); var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseCustomData = true, Mesh = mesh[k], InstanceCount = l.Count };
            for (int q = 0; q < l.Count; q++) { var p = l[q]; mm.SetInstanceTransform(q, new Transform3D(new Basis(Vector3.Up, p.Yaw).Scaled(new Vector3(p.Size, p.Size * p.Tall, p.Size)), new Vector3(p.X, p.Y, p.Z) - at)); mm.SetInstanceCustomData(q, new Color(p.Tint, p.Tint * 7.31f % 1, 0)); }
            AddChild(new MultiMeshInstance3D { Multimesh = mm, Position = at, VisibilityRangeEnd = Range[k] + Square * 0.7f, VisibilityRangeEndMargin = 8, CastShadow = k is 0 or 3 or 4 ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off });
        }
        if (Main.Arg("shot") != null) { var s = ""; for (int k = 0; k < Reef.Kinds; k++) s += $" {(Reef.Kind)k} {mesh[k].SurfaceGetArrayIndexLen(0) / 3}"; GD.Print($"READY reef: {reef.Heads} heads, {reef.Pieces.Count} pieces, {sets.Count} sets; triangles each:{s}"); }
    }
}
