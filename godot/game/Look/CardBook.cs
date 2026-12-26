using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Deepmaw;

/// <summary>What the game holds on the card and beside it. --memory=5: a MEM line every so many real seconds. --cardlist=30: after so many seconds (a comma between several) everything that hangs on the scene, largest first, and what the picture itself takes. tools/port/memory.sh runs it.
/// With a software card the card's memory lies in the program, and beside it the machine code that its driver makes for every drawing program: "driver" in the MEM line, which no real card needs there. Known only with --extra-gpu-memory-tracking.</summary>
public partial class CardBook : Node
{
    readonly ulong began = Time.GetTicksMsec(); double next; readonly Queue<double> lists = new(); double every;
    static bool begun; public static void Begin(Node on) { if (begun) return; if (Main.Arg("memory") != null || Main.Arg("cardlist") != null || Main.Arg("lateprograms") != null) { begun = true; on.AddChild(new CardBook { ProcessMode = ProcessModeEnum.Always }); } }
    public override void _Ready() { every = Main.ArgF("memory", 5); foreach (var s in (Main.Arg("cardlist") ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries)) lists.Enqueue(double.Parse(s, System.Globalization.CultureInfo.InvariantCulture)); }
    public override void _Process(double dt)
    {
        double t = (Time.GetTicksMsec() - began) / 1000.0; if (Main.Arg("lateprograms") != null) Late(t); if (Main.Arg("memory") != null && t >= next) { next = t + every; GD.Print(FormattableString.Invariant($"MEM {t:F0} s, {Quality.Now.Id}: {Line()}")); } if (lists.Count > 0 && t >= lists.Peek()) { lists.Dequeue(); List(t); }
    }
    /* --lateprograms: in any mode, a LATE line for every picture that waited for a program after the loading was over, and their sum when --playfor ends or every 10 s */
    long[] had; int waited; double told; static readonly string[] kinds = { "canvas", "mesh", "surface", "draw" };
    static long[] Programs() => new[] { RenderingServer.RenderingInfo.PipelineCompilationsCanvas, RenderingServer.RenderingInfo.PipelineCompilationsMesh, RenderingServer.RenderingInfo.PipelineCompilationsSurface, RenderingServer.RenderingInfo.PipelineCompilationsDraw }.Select(i => (long)RenderingServer.GetRenderingInfo(i)).ToArray();
    /* what is to be seen for the first time in this picture: it is what the program was built for, or beside it */
    readonly HashSet<string> met = new(); readonly List<string> fresh = new(); List<string> last = new();
    static string Drawn(GeometryInstance3D g) { var l = new List<string>(); void Mat(Material m) { for (; m != null; m = m.NextPass) l.Add(m is ShaderMaterial { Shader: { } h } ? h.ResourcePath.Length > 0 ? h.ResourcePath["res://".Length..] : "made shader" : m.GetType().Name); } Mesh s = g is MeshInstance3D q ? q.Mesh : g is MultiMeshInstance3D p ? p.Multimesh?.Mesh : g is GpuParticles3D { Emitting: true } u ? u.DrawPass1 : g is CpuParticles3D { Emitting: true } o ? o.Mesh : null; if (s == null) { if (g is MeshInstance3D or MultiMeshInstance3D or GpuParticles3D or CpuParticles3D) return null; if (g.MaterialOverride != null) Mat(g.MaterialOverride); return $"{g.GetClass()} {string.Join("+", l)}"; } int n = s.GetSurfaceCount(); if (g.MaterialOverride != null) Mat(g.MaterialOverride); else for (int i = 0; i < n; i++) Mat((g as MeshInstance3D)?.GetSurfaceOverrideMaterial(i) ?? s.SurfaceGetMaterial(i)); Mat(g.MaterialOverlay); return $"{string.Join("+", l.Distinct())} format {(n > 0 && s is ArrayMesh a ? ((long)a.SurfaceGetFormat(0)).ToString("x") + " " + a.SurfaceGetPrimitiveType(0) : s.GetType().Name)} shadow {g.CastShadow}{(g is MultiMeshInstance3D { Multimesh: { } mm } ? $" many {(mm.UseColors ? "colours " : "")}{(mm.UseCustomData ? "numbers" : "")}" : "")}{(g is MeshInstance3D { Skin: not null } ? " skin" : "")}{(g.Transparency > 0 ? " fading" : "")}"; }
    /* a feature of the whole picture asks for programs of its own for all that is drawn: lights with shadows, mirrors, haze */
    string state = ""; string Whole()
    {
        var v = GetViewport(); var c = v.GetCamera3D(); var e = c?.Environment ?? v.World3D?.Environment; var l = new List<string>(); void Lights(Node n) { if (n is Node3D { Visible: false }) return; if (n is Light3D { ShadowEnabled: true } q) l.Add($"{n.GetParent()?.Name}/{q.GetClass()}"); foreach (var k in n.GetChildren()) Lights(k); } Lights(GetTree().Root);
        return e == null ? "no environment" : $"ssr {e.SsrEnabled} ssao {e.SsaoEnabled} haze {e.VolumetricFogEnabled} glow {e.GlowEnabled} fog {e.FogEnabled} mode {e.BackgroundMode} own {c?.Environment != null}, shadows of {string.Join(" ", l.GroupBy(x => x).Select(g => $"{g.Key} x{g.Count()}"))}";
    }
    void Seen(Node n) { if (n is Node3D { Visible: false }) return; if (n is GeometryInstance3D g && !(g is MultiMeshInstance3D { Multimesh: { } none } && (none.VisibleInstanceCount == 0 || none.InstanceCount == 0)) /* an empty herd has been seen by nobody */ && Drawn(g) is { } what) { now_.Add(n.GetInstanceId()); if (looks.TryGetValue(n.GetInstanceId(), out var had_) && had_ != what) came.Add($"CHANGED {n.GetParent()?.Name}/{n.Name}: {had_} > {what}"); looks[n.GetInstanceId()] = what; if (!before_.Contains(n.GetInstanceId())) came.Add($"{n.GetParent()?.Name}/{n.Name} {what.Split(' ')[0]}"); if (met.Add(what)) fresh.Add($"{n.GetParent()?.Name}/{n.Name}: {what}"); } foreach (var c in n.GetChildren()) Seen(c); }
    /* and every single thing that was not to be seen in the picture before, of whatever kind */ readonly Dictionary<ulong, string> looks = new(); HashSet<ulong> now_ = new(), before_ = new(); readonly List<string> came = new(); List<string> cameLast = new();
    void Late(double t)
    {
        fresh.Clear(); came.Clear(); (now_, before_) = (before_, now_); now_.Clear(); Seen(GetTree().Root);
        var now = Programs(); if (Readying.Share < 1) { had = null; return; } if (had == null) { had = now; GD.Print($"LATE counting begins at {t:F0} s: {string.Join(" ", kinds.Zip(now, (k, n) => $"{k} {n}"))}"); return; }
        if (!now.SequenceEqual(had)) { waited++; GD.Print($"LATE at {t:F1} s: {string.Join(" ", kinds.Select((k, i) => (k, d: now[i] - had[i])).Where(x => x.d != 0).Select(x => $"{x.k} +{x.d}"))}; new to the eye now or one picture ago: {(fresh.Count + last.Count == 0 ? "nothing" : string.Join("; ", last.Concat(fresh)))}; came into view one picture ago: {string.Join(", ", cameLast.Take(40))}; now: {string.Join(", ", came.Take(40))}; the whole picture: {state} > {Whole()}"); had = now; } state = Whole(); last = new(fresh); cameLast = new(came); if (t - told > 10) { told = t; GD.Print($"LATE so far {waited} pictures at {t:F0} s"); }
    }
    static double Mb(double b) => b / 1048576;
    public static string Line()
    {
        var d = RenderingServer.GetRenderingDevice(); if (d == null) return Log.Memory(); double M(RenderingDevice.MemoryType m) => Mb(d.GetMemoryUsage(m));
        return FormattableString.Invariant($"card {M(RenderingDevice.MemoryType.Total):F0} (pictures {M(RenderingDevice.MemoryType.Textures):F0}, buffers {M(RenderingDevice.MemoryType.Buffers):F0}), driver {Mb(d.GetDriverTotalMemory()):F0}, whole program {System.Environment.WorkingSet / 1048576}, engine {OS.GetStaticMemoryUsage() / 1048576}, C# {GC.GetTotalMemory(false) / 1048576}, programs {Deepmaw.Look.Compiled()}");
    }
    sealed record Thing(string Kind, string Name, double Bytes, string What);
    void List(double at)
    {
        var d = RenderingServer.GetRenderingDevice(); if (d == null) return; var seen = new HashSet<ulong>(); var all = new List<Thing>(); void Walk(Node n) { Look(n, n.Name, d, seen, all); foreach (var c in n.GetChildren(true)) Walk(c); } Walk(GetTree().Root);
        double sum = all.Sum(x => x.Bytes); GD.Print(FormattableString.Invariant($"CARDLIST {at:F0} s, {Quality.Now.Id}: {all.Count} things in the scene, {Mb(sum):F0} MB; {Line()}"));
        foreach (var g in all.GroupBy(Group).OrderByDescending(g => g.Sum(x => x.Bytes)).Take(16)) GD.Print(FormattableString.Invariant($"  group {Mb(g.Sum(x => x.Bytes)),7:F1} MB  {g.Count(),4}  {g.Key}"));
        /* each costs the engine about 40 MB of main memory on High and Ultra (FSR 2), much less without it, whether it is drawn or not (docs/PORT_SPEED.md) */
        var held = new List<string>(); void Dir(string d2) { foreach (var f in DirAccess.GetFilesAt(d2)) if (f.TrimSuffix(".remap").EndsWith(".gdshader") && ResourceLoader.HasCached($"{d2}/{f.TrimSuffix(".remap")}")) held.Add($"{d2}/{f.TrimSuffix(".remap")}"["res://shaders/".Length..]); foreach (var k in DirAccess.GetDirectoriesAt(d2)) Dir($"{d2}/{k}"); } Dir("res://shaders"); GD.Print($"  shaders held: {held.Count}: {string.Join(" ", held)}");
        foreach (var x in all.OrderByDescending(x => x.Bytes).Take((int)Main.ArgF("top", 20))) GD.Print(FormattableString.Invariant($"  large {Mb(x.Bytes),7:F1} MB  {x.Kind,-8} {x.Name}  {x.What}"));
    }
    static string Group(Thing x) { string s = x.Name; int i = s.IndexOf("res://"); if (i < 0) return x.Kind + " made by the game"; s = s[(i + 6)..]; var p = s.Split('/'); return x.Kind + " " + string.Join('/', p.Take(Math.Min(2, p.Length - 1))); }
    /// <summary>One object of the engine and every resource it holds, once each.</summary>
    static void Look(GodotObject o, string owner, RenderingDevice d, HashSet<ulong> seen, List<Thing> all)
    {
        if (o == null || !seen.Add(o.GetInstanceId())) return; string name = o is Resource { ResourcePath: { Length: > 0 } path } ? path : owner;
        try { if (o is Texture t) Picture(t, name, d, all); else if (o is Mesh m) Shape(m, name, all); else if (o is MultiMesh mm) { int one = 12 + (mm.UseColors ? 4 : 0) + (mm.UseCustomData ? 4 : 0); all.Add(new("herd", name, 4.0 * one * mm.InstanceCount, $"{mm.InstanceCount} places")); } } catch (Exception e) { GD.Print($"  not counted: {name} {e.Message}"); }
        foreach (var p in o.GetPropertyList()) { var type = (Variant.Type)(long)p["type"]; if (type != Variant.Type.Object && type != Variant.Type.Array) continue; string key = (string)p["name"]; if (key is "owner" or "script" or "multiplayer") continue; Into(o.Get(key), $"{name} {key}", d, seen, all); }
        if (o is MeshInstance3D mi && mi.Mesh != null) for (int i = 0; i < mi.GetSurfaceOverrideMaterialCount(); i++) Look(mi.GetSurfaceOverrideMaterial(i), name, d, seen, all);
        if (o is ArrayMesh am) for (int i = 0; i < am.GetSurfaceCount(); i++) Look(am.SurfaceGetMaterial(i), name, d, seen, all);
        if (o is ShaderMaterial { Shader: { } sh } sm) foreach (var q in sh.GetShaderUniformList()) { var u = q.AsGodotDictionary(); var ut = (Variant.Type)(long)u["type"]; if (ut is Variant.Type.Object or Variant.Type.Array) Into(sm.GetShaderParameter((string)u["name"]), $"{name} {u["name"]}", d, seen, all); }
    }
    static void Into(Variant v, string owner, RenderingDevice d, HashSet<ulong> seen, List<Thing> all)
    {
        if (v.VariantType == Variant.Type.Object) { var o = v.AsGodotObject(); if (o is Resource) Look(o, owner, d, seen, all); }
        else if (v.VariantType == Variant.Type.Array) foreach (var q in v.AsGodotArray()) if (q.VariantType == Variant.Type.Object) Into(q, owner, d, seen, all);
    }
    static void Picture(Texture t, string name, RenderingDevice d, List<Thing> all)
    {
        var r = RenderingServer.TextureGetRdTexture(t.GetRid()); if (!r.IsValid || !d.TextureIsValid(r)) return; var f = d.TextureGetFormat(r); string kind = f.Format.ToString(); double texel = Texel(kind), sum = 0; for (int i = 0; i < f.Mipmaps; i++) sum += texel * Math.Max(1, f.Width >> i) * Math.Max(1, f.Height >> i) * Math.Max(1, f.Depth >> i);
        all.Add(new("picture", name, sum * f.ArrayLayers, $"{f.Width} x {f.Height}{(f.Depth > 1 ? $" x {f.Depth}" : "")}{(f.ArrayLayers > 1 ? $", {f.ArrayLayers} layers" : "")}, {f.Mipmaps} sizes, {kind}"));
    }
    static double Texel(string k)
    {
        if (k.StartsWith("Bc")) return k.StartsWith("Bc1") || k.StartsWith("Bc4") ? 0.5 : 1; if (k.StartsWith("Astc4X4") || k.StartsWith("Etc2R8G8B8A8")) return 1; if (k.StartsWith("Etc2")) return 0.5; if (k.StartsWith("E5") || k.StartsWith("B10") || k.StartsWith("A2")) return 4;
        double bits = 0; foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(k.Split("Pack")[0], "[RGBAD](\\d+)")) bits += int.Parse(m.Groups[1].Value); return bits / 8;
    }
    static void Shape(Mesh m, string name, List<Thing> all)
    {
        if (m is not ArrayMesh a) return; double b = 0; long points = 0; for (int i = 0; i < a.GetSurfaceCount(); i++) { uint f = (uint)a.SurfaceGetFormat(i); int n = a.SurfaceGetArrayLen(i), ix = a.SurfaceGetArrayIndexLen(i); points += n; var g = (RenderingServer.ArrayFormat)f; b += (double)n * (RenderingServer.MeshSurfaceGetFormatVertexStride(g, n) + RenderingServer.MeshSurfaceGetFormatNormalTangentStride(g, n) + RenderingServer.MeshSurfaceGetFormatAttributeStride(g, n) + RenderingServer.MeshSurfaceGetFormatSkinStride(g, n)) + ix * (n > 65535 ? 4.0 : 2); }
        int shapes = a.GetBlendShapeCount(); all.Add(new("shape", name, b, $"{points} points{(shapes > 0 ? $", {shapes} faces not counted" : "")}"));
    }
}
