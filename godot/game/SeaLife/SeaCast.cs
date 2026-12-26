using System;
using System.Collections.Generic;
using Deepmaw.Core;
using Deepmaw.Core.Combat;
using Godot;

namespace Deepmaw.SeaModels;

/// <summary>The bodies for what core/Sea/SeaLife and core/Combat/Hunters say lives in the sea: real models instead of meshes made from code. Big animals are skinned nodes out of a pool, one for each animal that stands in the picture;
/// shoals are one MultiMesh for each kind of fish and level of detail. Each frame: Begin, then Put and Fish, then End. (SeaLifeView decides who is seen; this only draws.)</summary>
public partial class SeaCast : Node3D
{
    static readonly string[] Turtles = { "sea_turtle", "hawksbill" }, Rays = { "manta", "manta", "eagle_ray" }, Sharks = { "reef_shark", "hammerhead", "tiger_shark", "reef_shark", "bull_shark", "great_white" }, Whales = { "humpback", "fin_whale", "blue_whale", "sperm_whale", "orca" }, Squids = { "giant_squid" };
    /// <summary>Which model animal number i of a kind of SeaLife gets.</summary>
    public static string Of(SeaLife.Kind k, int i) { var l = k switch { SeaLife.Kind.Turtle => Turtles, SeaLife.Kind.Manta => Rays, SeaLife.Kind.Shark => Sharks, SeaLife.Kind.Whale => Whales, _ => Squids }; return l[i % l.Length]; }
    public static string Of(Beast b) => b switch { Beast.BullShark => "bull_shark", Beast.TigerShark => "tiger_shark", Beast.GreatWhite => "great_white", Beast.Megatooth => "megalodon", Beast.OldBull => "sperm_whale", Beast.ColossalSquid => "giant_squid", _ => "nightgape" };

    // ---- shoals: which fish, how big beside the fish of the rules, over the reef or in open water
    static readonly (string Kind, float Size, bool Reef)[] Sorts = { ("sardine", 0.62f, false), ("mackerel", 1, false), ("yellowtail", 1.7f, false), ("trevally", 1.35f, false), ("barracuda", 1.9f, false), ("blue_tang", 0.62f, true), ("snapper", 0.95f, true), ("butterflyfish", 0.5f, true), ("parrotfish", 1.2f, true), ("goatfish", 0.85f, true), ("angelfish", 0.8f, true) };
    static readonly int[] Cap = { 40, 160, 700 }; const int Open = 5;
    readonly MultiMeshInstance3D[] node = new MultiMeshInstance3D[Sorts.Length * 3]; readonly float[][] data = new float[Sorts.Length * 3][]; readonly int[] n = new int[Sorts.Length * 3], tris = new int[Sorts.Length * 3]; readonly float[] body = new float[Sorts.Length];
    static string[][] Big => new[] { Turtles, Rays, Sharks, Whales, Squids, new[] { "megalodon", "nightgape" } };
    /// <summary>All that a match loads at its start (Ui/Ahead.cs).</summary>
    public static IEnumerable<string> Kinds { get { foreach (var s in Sorts) yield return s.Kind; foreach (var l in Big) foreach (var k in l) yield return k; } }
    /// <summary>The kind of fish of shoal i, in water of this depth.</summary>
    public static int Sort(int i, float depth) => depth > 13 ? i % Open : Open + i % (Sorts.Length - Open);

    sealed class Body { public SeaAnimal It; public string Kind; public int Seen; public bool Biting, Cut; public float Far; }
    readonly Dictionary<int, Body> on = new(); readonly Dictionary<string, Stack<Body>> spare = new(); readonly List<int> gone = new(); int frame; Vector3 eye;
    public int Triangles { get; private set; } public int Animals => on.Count;

    public override void _Ready()
    {
        School(0); foreach (string kind in new[] { "reef_shark", "orca" /* the skin of the giants */ }) { var b = Make(kind); b.It.Position = new Vector3(0, -390, 0); foreach (var m in SeaAnimal.Levels(b.It)) if (m != null) { m.VisibilityRangeEnd = 0; m.VisibilityRangeBegin = 0; m.ExtraCullMargin = 16000; } warm.Add(b); }   // one of each way of drawing, for the shaders; the rest is loaded when it comes near
    }
    /// <summary>The three crowds of one kind of fish.</summary>
    void School(int k)
    {
        var g = SeaAnimal.Scene(Sorts[k].Kind).Instantiate<Node3D>(); var l = SeaAnimal.Levels(g); body[k] = l[0].Mesh.GetAabb().Size.Z;
        for (int v = 0; v < 3; v++)
        {
            int q = k * 3 + v; var m = SeaAnimal.Shaded(l[v], "swim"); m.SetShaderParameter("body", body[k]); tris[q] = ((ArrayMesh)l[v].Mesh).SurfaceGetArrayIndexLen(0) / 3; data[q] = new float[Cap[v] * 16];
            AddChild(node[q] = new MultiMeshInstance3D { Multimesh = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseCustomData = true, Mesh = l[v].Mesh, InstanceCount = Cap[v], VisibleInstanceCount = 1 }, MaterialOverride = m, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = Herd.Wide });
            node[q].Multimesh.SetInstanceTransform(0, new Transform3D(Basis.Identity, new Vector3(0, -390, 0)));          // drawn once out of sight while the game loads: no shader is made later
        }
        g.QueueFree();
    }
    /// <summary>All shoals at once, while a chapter loads that dives among them.</summary>
    public void All() { for (int k = 0; k < Sorts.Length; k++) if (node[k * 3] == null) School(k); }
    /// <summary>Where the light of the nightgape hangs in this picture; null: none is there.</summary>
    public Vector3? Lure; public float LureSize = 1;
    void Late(int sort) => SwimLog.Do(Sorts[sort].Kind, () => { School(sort); return 0; }); Body Fresh(string kind) => SwimLog.Do(kind, () => Make(kind));   // apart, or every fish of every picture would leave garbage
    readonly List<Body> warm = new();
    Body Make(string kind) { var b = new Body { Kind = kind, It = new SeaAnimal(kind) }; AddChild(b.It); foreach (var m in SeaAnimal.Levels(b.It)) if (m != null) m.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off; return b; }
    static void Rest(Body b, bool rest) { b.It.Visible = !rest; if (b.It.Player is { } p) p.ProcessMode = rest ? ProcessModeEnum.Disabled : ProcessModeEnum.Inherit; }

    public void Begin(Vector3 lens) { eye = lens; frame++; Lure = null; Array.Clear(n); if (warm.Count > 0) { foreach (var b in warm) { b.It.Ranges(); Rest(b, true); if (!spare.TryGetValue(b.Kind, out var s)) spare[b.Kind] = s = new(); s.Push(b); } warm.Clear(); } }

    /// <summary>A big animal. id: a number of its own as long as it lives; len: metres; yaw 0 looks along +Z; haste 0 calm .. 1; jaws: 0 shut .. 1 wide open.</summary>
    public void Put(int id, string kind, Vector3 p, float yaw, float pitch, float len, float haste, float jaws)
    {
        if (on.TryGetValue(id, out var b) && b.Kind != kind) { Rest(b, true); spare[b.Kind].Push(b); on.Remove(id); b = null; }
        if (b == null) { if (!SeaAnimal.Ready(kind)) return; if (!spare.TryGetValue(kind, out var s)) spare[kind] = s = new(); b = s.Count > 0 ? s.Pop() : Fresh(kind); on[id] = b; Rest(b, false); }
        if (kind == "nightgape") { var way = new Vector3(MathF.Sin(yaw), 0, MathF.Cos(yaw)); Lure = p + way * 0.45f * len + Vector3.Up * 0.155f * len; LureSize = 0.085f * len; Lure += (eye - Lure.Value).Normalized() * 0.055f * len; /* before the bulb, not behind it */ }
        b.Seen = frame; b.Far = p.DistanceTo(eye) / len; float k = len / b.It.Length, cp = MathF.Cos(pitch); var to = new Vector3(MathF.Sin(yaw) * cp, MathF.Sin(pitch), MathF.Cos(yaw) * cp); var side = new Vector3(-MathF.Cos(yaw), 0, MathF.Sin(yaw)); b.It.Transform = new Transform3D(new Basis(side, side.Cross(to), -to).Scaled(Vector3.One * k), p); b.It.Grown(k); bool cut = kind == "giant_squid" && id >= 100000; if (cut != b.Cut) { b.Cut = cut; foreach (var m in SeaAnimal.Levels(b.It)) m?.SetInstanceShaderParameter(Names.Of("cut"), cut ? 1f : 0f); }
        if (b.It.Player == null) return; bool bite = jaws > 0.35f && b.It.Can("bite"); if (bite && !b.Biting) b.It.Do("bite"); b.Biting = bite; b.It.Effort = (0.85f + 1.5f * haste) / MathF.Sqrt(MathF.Max(0.2f, k));
    }
    /// <summary>One fish of a shoal. beat: phase of its tail in radians.</summary>
    public void Fish(int sort, Vector3 p, float yaw, float pitch, float len, float look, float haste, float beat)
    {
        if (node[sort * 3] == null) { if (!SeaAnimal.Ready(Sorts[sort].Kind)) return; Late(sort); }
        len *= Sorts[sort].Size; float q = p.DistanceTo(eye) / len; int v = q < 7 ? 0 : q < 26 ? 1 : 2, o = sort * 3 + v; while (n[o] >= Cap[v]) { if (++v > 2) return; o++; }
        int a = n[o]++ * 16; var f = data[o]; float e = len / body[sort], s = MathF.Sin(yaw), c = MathF.Cos(yaw), sp = MathF.Sin(pitch), cp = MathF.Cos(pitch);
        f[a] = -c * e; f[a + 1] = -s * sp * e; f[a + 2] = -s * cp * e; f[a + 3] = p.X; f[a + 4] = 0; f[a + 5] = cp * e; f[a + 6] = -sp * e; f[a + 7] = p.Y; f[a + 8] = s * e; f[a + 9] = -c * sp * e; f[a + 10] = -c * cp * e; f[a + 11] = p.Z; f[a + 12] = beat / Num.Tau % 1; f[a + 13] = 0; f[a + 14] = 0.9f + 0.7f * haste; f[a + 15] = 0.3f + 0.4f * look;
    }
    public void End()
    {
        gone.Clear(); foreach (var (id, b) in on) if (b.Seen != frame) gone.Add(id); foreach (int id in gone) { var b = on[id]; on.Remove(id); Rest(b, true); b.Biting = false; spare[b.Kind].Push(b); }
        Triangles = 0; for (int q = 0; q < node.Length; q++) { if (node[q] == null) continue; node[q].Visible = n[q] > 0; node[q].Multimesh.VisibleInstanceCount = n[q]; Triangles += n[q] * tris[q]; if (n[q] > 0) RenderingServer.MultimeshSetBuffer(node[q].Multimesh.GetRid(), data[q]); }
        foreach (var (_, b) in on) Triangles += b.It.TrianglesAt(b.Far);
    }
    public override string ToString() { var s = ""; foreach (var (_, b) in on) s += " " + b.Kind; return $"{on.Count} big animals ({s.Trim()}), {Triangles} triangles, {SeaAnimal.Loaded} models in memory"; }
}
