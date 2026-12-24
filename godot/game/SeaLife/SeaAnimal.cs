using System.Collections.Generic;
using Godot;

namespace Deepmaw.SeaModels;

/// <summary>One animal or plant out of assets/sea_life: takes the level of detail by distance and keeps its swimming clip going. Nose -Z, metres. Made by tools/port/sea_life.</summary>
public partial class SeaAnimal : Node3D
{
    /// <summary>Level 0, 1, 2 end at these distances, in lengths of the animal. Beyond the last it is not drawn.</summary>
    public static readonly float[] Ends = { 7, 24, 110 };
    static readonly Dictionary<string, PackedScene> scenes = new();
    public string Kind = ""; public float Length { get; private set; } = 1; public AnimationPlayer Player { get; private set; }
    /// <summary>How fast it beats: 1 is an easy swim, 2 to 3 a sprint.</summary>
    public float Effort { set { if (Player != null) Player.SpeedScale = value; } }

    public SeaAnimal() { }
    public SeaAnimal(string kind) { Kind = kind; }
    public static PackedScene Scene(string kind) => scenes.TryGetValue(kind, out var s) ? s : scenes[kind] = GD.Load<PackedScene>($"res://assets/sea_life/{kind}.glb");

    /// <summary>The three meshes of a kind, finest first.</summary>
    public static MeshInstance3D[] Levels(Node root)
    {
        var l = new MeshInstance3D[3];
        foreach (var n in root.FindChildren("*_LOD?", "MeshInstance3D", true, false)) l[((string)n.Name)[^1] - '0'] = (MeshInstance3D)n;
        return l;
    }

    public override void _Ready()
    {
        if (Kind == "") return;
        var g = Scene(Kind).Instantiate<Node3D>(); AddChild(g); var l = Levels(g); var b = l[0].GetAabb().Size; Length = Mathf.Max(b.X, Mathf.Max(b.Y, b.Z));
        for (int i = 0; i < 3; i++) if (l[i] != null) { l[i].VisibilityRangeBegin = i == 0 ? 0 : Ends[i - 1] * Length; l[i].VisibilityRangeEnd = Ends[i] * Length; l[i].ExtraCullMargin = Length * .2f; Dress(Kind, l[i]); }
        foreach (var n in g.FindChildren("*", "AnimationPlayer", true, false)) Player = (AnimationPlayer)n;
        if (Player == null) return;
        foreach (var a in Player.GetAnimationList()) if (a.EndsWith("swim")) { Player.GetAnimation(a).LoopMode = Animation.LoopModeEnum.Linear; Player.Play(a); Player.Seek(GD.Randf() * Player.CurrentAnimationLength, true); }
    }

    /// <summary>Plants and jellies get a shader of their own; the pictures stay those of the model.</summary>
    static void Dress(string kind, MeshInstance3D m)
    {
        string s = kind.StartsWith("kelp") || kind is "sea_grass" or "anemone" ? "sway" : kind == "sea_fan" ? "fan" : kind.EndsWith("jelly") ? "jelly" : null; if (s == null) return;
        for (int i = 0; i < m.Mesh.GetSurfaceCount(); i++) { var t = Shaded(m, s, i); if (s is "sway" or "fan") { t.SetShaderParameter("height", m.GetAabb().Size.Y); if (kind is "sea_fan" or "anemone") { t.SetShaderParameter("current", new Vector2(.05f, .02f)); t.SetShaderParameter("through", kind == "sea_fan" ? new Color(.7f, .3f, .4f) : new Color(.6f, .5f, .3f)); } } m.SetSurfaceOverrideMaterial(i, t); }
    }

    static readonly Dictionary<Material, ShaderMaterial> made = new();
    /// <summary>The model's own pictures in one of the shaders of shaders/sea_life.</summary>
    public static ShaderMaterial Shaded(MeshInstance3D m, string shader, int surface = 0)
    {
        var b = (BaseMaterial3D)m.Mesh.SurfaceGetMaterial(surface); if (made.TryGetValue(b, out var t)) return t;
        t = new ShaderMaterial { Shader = GD.Load<Shader>($"res://shaders/sea_life/{shader}.gdshader") }; t.SetShaderParameter("albedo_tex", b.AlbedoTexture); t.SetShaderParameter("normal_tex", b.NormalTexture); if (shader == "jelly") { t.SetShaderParameter("glow_strength", b.EmissionEnabled ? b.EmissionEnergyMultiplier : 0); t.SetShaderParameter("glow", b.EmissionEnabled ? new Color(.9f, .95f, 1) : new Color(0, 0, 0)); } if (shader == "swim") t.SetShaderParameter("roughness", b.Roughness); return made[b] = t;
    }
}
