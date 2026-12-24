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

    static readonly HashSet<string> asked = new(); static readonly bool still = Main.Arg("shot") != null;   // pictures for a check wait for everything
    /// <summary>Is this model there? Asked for the first time it is fetched from the disk on another thread, so nothing is in memory that was never near.</summary>
    public static bool Ready(string kind)
    {
        if (scenes.ContainsKey(kind)) return true; if (still) { Scene(kind); return true; } string path = $"res://assets/sea_life/{kind}.glb"; if (asked.Add(kind)) { ResourceLoader.LoadThreadedRequest(path); return false; }
        if (Held.LoadStatus(path) != ResourceLoader.ThreadLoadStatus.Loaded) return false; scenes[kind] = (PackedScene)ResourceLoader.LoadThreadedGet(path); return true;
    }
    /// <summary>Models come from the disk when they are near. With the first of each kind of material and mesh the engine builds drawing programs, for the features of the picture that are in use at that moment: 23 in the first seconds of the match, 3 to 5 s with a software card. So one of each kind is loaded at the end of the warm-up (Stage.Warm), when all features have been in use; loaded earlier they would only order a few.
    /// A model with another kind of material (vertex colours, see-through, two-sided) belongs in this list; tools/port/programs.sh tells.</summary>
    static readonly string[] samples = { "coral_brain_reef", "sea_fan", "moray", "bat_star", "sponge_tube" };
    public static void First() { foreach (var k in samples) Ready(k); foreach (var k in samples) if (!scenes.ContainsKey(k)) scenes[k] = (PackedScene)ResourceLoader.LoadThreadedGet($"res://assets/sea_life/{k}.glb"); }
    public static int Loaded => scenes.Count;
    /// <summary>The three meshes of a kind, finest first.</summary>
    public static MeshInstance3D[] Levels(Node root)
    {
        var l = new MeshInstance3D[3];
        foreach (var n in root.FindChildren("*_LOD?", "MeshInstance3D", true, false)) l[((string)n.Name)[^1] - '0'] = (MeshInstance3D)n;
        return l;
    }

    MeshInstance3D[] level; readonly int[] tris = new int[3]; string swim = "";
    public override void _Ready()
    {
        if (Kind == "") return;
        var g = Scene(Kind).Instantiate<Node3D>(); AddChild(g); level = Levels(g); var b = level[0].GetAabb().Size; Length = Mathf.Max(b.X, Mathf.Max(b.Y, b.Z));
        for (int i = 0; i < 3; i++) if (level[i] != null) { Dress(Kind, level[i]); if (level[i].Mesh is ArrayMesh a) for (int k = 0; k < a.GetSurfaceCount(); k++) tris[i] += a.SurfaceGetArrayIndexLen(k) / 3; }
        Ranges(); foreach (var n in g.FindChildren("*", "AnimationPlayer", true, false)) Player = (AnimationPlayer)n;
        if (Player == null) return;
        foreach (var a in Player.GetAnimationList()) if (a.EndsWith("swim")) { swim = a; Player.GetAnimation(a).LoopMode = Animation.LoopModeEnum.Linear; Player.Play(a); Player.Seek(GD.Randf() * Player.CurrentAnimationLength, true); }
    }
    /// <summary>Which level is drawn from where to where.</summary>
    float grown = 1;
    /// <summary>How many times larger than in life it is shown: the limits between its three forms are in metres and must grow with it, or a giant is drawn in its roughest form from close by.</summary>
    public void Grown(float k) { if (k > 0.95f * grown && k < 1.05f * grown) return; grown = k; Ranges(); }
    public void Ranges() { float Length = this.Length * grown; for (int i = 0; i < 3; i++) if (level[i] != null) { level[i].VisibilityRangeBegin = i == 0 ? 0 : Ends[i - 1] * Length; level[i].VisibilityRangeEnd = Ends[i] * Length; level[i].ExtraCullMargin = Length * .2f; } }
    /// <summary>What it costs from this far away (in lengths).</summary>
    public int TrianglesAt(float lengths) => lengths < Ends[0] ? tris[0] : lengths < Ends[1] ? tris[1] : lengths < Ends[2] ? tris[2] : 0;
    public bool Can(string clip) => Player != null && Player.HasAnimation(swim[..^4] + clip);
    /// <summary>Plays a clip once (bite), then it swims on.</summary>
    public void Do(string clip) { if (!Can(clip)) return; Player.Play(swim[..^4] + clip, .12); Player.Queue(swim); }

    /// <summary>Plants and jellies get a shader of their own; the pictures stay those of the model.</summary>
    static void Dress(string kind, MeshInstance3D m)
    {
        string s = kind.StartsWith("kelp") || kind is "sea_grass" or "anemone" ? "sway" : kind == "sea_fan" ? "fan" : kind.EndsWith("jelly") ? "jelly" : kind is "sperm_whale" or "humpback" or "fin_whale" or "blue_whale" or "orca" or "megalodon" or "giant_squid" or "nightgape" ? "hide" : null; if (s == null) return;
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
