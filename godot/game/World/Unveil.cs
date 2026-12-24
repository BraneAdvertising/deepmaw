using System.Collections.Generic;
using System.Diagnostics;
using System.Threading.Tasks;
using Godot;

namespace Deepmaw;

/// <summary>The engine builds the drawing programs of everything that has come into the picture before it shows the next picture: after a whole world came at once, one picture took most of the loading, with a dead screen. Here the things of the world come a few in each picture,
/// so that the screen lives and what the player reads is a true count of what is there and what is still to come.</summary>
public static class Unveil
{
    public static int Done { get; private set; } public static int All { get; private set; } static readonly Stopwatch since = new(); public static double Seconds => since.Elapsed.TotalSeconds;
    /// <summary>One of the places the loading tour looks at (Stage.Warm).</summary>
    public static void Begin() { Done = All = 0; since.Restart(); } public static void Stops(int n) => All += n; public static void Stop() => Done++;
    /// <summary>--late=each: one view in each picture, and in the end how many programs each view brought.</summary>
    static string Of(Node root, Node n) { string s = n.GetType().Name; for (var p = n.GetParent(); p != null && p != root; p = p.GetParent()) if (p.GetType().Namespace?.StartsWith("Godot") != true) s = p.GetType().Name; return s; }
    static readonly StringName lifted = "lifted"; static void Back(GeometryInstance3D g) { var up = g.GetInstanceShaderParameter(lifted); RenderingServer.InstanceSetBase(g.GetInstance(), g.GetBase()); if (g is MeshInstance3D m && m.Mesh != null) for (int i = 0; i < m.GetSurfaceOverrideMaterialCount(); i++) if (m.GetSurfaceOverrideMaterial(i) is { } q) m.SetSurfaceOverrideMaterial(i, q); if (up.VariantType != Variant.Type.Nil) g.SetInstanceShaderParameter(lifted, up); }
    /// <summary>To be called in the picture in which the world was made, before it is drawn. Ends when everything is there.</summary>
    public static async Task Show(Node root)
    {
        if (Main.Arg("atonce") != null) return;   // to compare
        /* not Visible: the engine builds the programs of hidden things as well. The instance stays without its mesh until its turn comes */
        Done = 0; since.Restart(); var hidden = new List<GeometryInstance3D>(); void Walk(Node n) { if (n is MeshInstance3D { Mesh: not null } or MultiMeshInstance3D { Multimesh: not null }) { var g = (GeometryInstance3D)n; RenderingServer.InstanceSetBase(g.GetInstance(), default); hidden.Add(g); } foreach (var c in n.GetChildren(true)) Walk(c); } Walk(root); All = hidden.Count; var tree = root.GetTree(); int k = 0, few = 32, was = (int)Look.Compiled(); bool each = Main.Arg("late") == "each"; var by = new Dictionary<string, int>(); var t = Stopwatch.StartNew(); await root.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
        try { while (k < hidden.Count)
        {
            if (each) { few = 1; string at = GodotObject.IsInstanceValid(hidden[k]) ? Of(root, hidden[k]) : ""; while (k + few < hidden.Count && GodotObject.IsInstanceValid(hidden[k + few]) && Of(root, hidden[k + few]) == at) few++; int now = (int)Look.Compiled(); if (k > 0 && now > was && GodotObject.IsInstanceValid(hidden[k - 1])) { string who = Of(root, hidden[k - 1]); by[who] = by.GetValueOrDefault(who) + now - was; } was = now; }
            t.Restart(); for (int i = 0; i < few && k < hidden.Count; i++, k++) if (GodotObject.IsInstanceValid(hidden[k])) Back(hidden[k]); Done = k; await root.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            few = t.ElapsedMilliseconds < 150 ? System.Math.Min(256, few * 2) : t.ElapsedMilliseconds > 600 && !each ? System.Math.Max(24, few / 2) : few;   // quick when the programs are there already, smaller steps when they cost, but never below 24: on a slow card every picture is slow, and one thing in each took Story 264 s
        } }
        finally { for (; k < hidden.Count; k++) if (GodotObject.IsInstanceValid(hidden[k])) Back(hidden[k]); }   // cut short: nothing may stay without its mesh
        foreach (var (who, n) in by) GD.Print($"PROGRAMS {n} {who}");
        if (Main.Arg("late") != null || Main.Arg("tour") != null) GD.Print($"UNVEIL {hidden.Count} things in {since.ElapsedMilliseconds} ms, {Look.Compiled()} programs");
    }
}
