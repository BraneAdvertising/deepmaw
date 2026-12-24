using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Godot;

namespace Deepmaw;

/// <summary>A monster's GLB is 150 to 180 meshes: three stages of detail, whole and broken plates, every tooth on its own. Drawn as it comes that is about 600 draw calls, with all stages on top of each other.
/// This joins them while loading: per stage a mesh "body", a mesh "face" (blend shapes of the face) and a mesh "flex" (other blend shapes; apart, so that the rest needs no memory for them), a surface for each material, and one plain mesh that only throws the shadow. The skeleton and the bone names stay.
/// Use:  var p = KaijuPack.Of(form);  p.Lod(0);  p.Shape("snarl_L", 0.5f);  p.Break("brk_fluke", true);  p.Show("tooth_upper_L3", false).</summary>
public sealed partial class KaijuPack
{
    /// <summary>The body that throws the shadow is coarser than the one that is seen: where a flat triangle of it stood out of the finer hide it laid a dark square on it (the root of DEEPMAW's tail). So it is a little slimmer, in lengths of the body's radius.</summary>
    const float Slim = 0.035f;
    sealed class Joined { public ArrayMesh Mesh; public Skin Skin; public int Stage; public string Name; public bool Shadow; public readonly List<(string part, int surface, int from, byte[] on)> Parts = new(); }
    static readonly Dictionary<string, List<Joined>> made = new(); static readonly HashSet<string> taken = new(); static readonly Regex Name = new(@"^(.*?)_LOD(\d)", RegexOptions.Compiled);
    public readonly List<MeshInstance3D> Pictures = new(), Shadows = new(); readonly List<(Joined j, MeshInstance3D n)> all = new(); readonly HashSet<string> off = new(); int stage = -1; bool gone; static int alive; List<string> parts;
    /// <summary>Names of all parts, without _LOD0 (brk_..._broken: what shows after the plate is broken).</summary>
    public IReadOnlyList<string> Parts => parts ??= all.SelectMany(a => a.j.Parts.Select(p => p.part)).Distinct().ToList();

    // One skinned mesh per detail level already. Joining these would discard
    // the vertex colours and UV2 that hold the charge and dorsal markings.
    public static KaijuPack Layered(Node3D form)
    {
        var pack = new KaijuPack();
        foreach (var mesh in form.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>())
        {
            var match = Name.Match(mesh.Name);
            if (!match.Success) continue;
            pack.Pictures.Add(mesh);
            pack.all.Add((new Joined { Stage = match.Groups[2].Value[0] - '0' }, mesh));
        }
        if (pack.Pictures.Count == 0) throw new InvalidOperationException($"No detail levels in {form.SceneFilePath}");
        pack.Lod(0);
        return pack;
    }

    /// <summary>key: one name for each file; monsters of one kind share the work of joining.</summary>
    public static KaijuPack Of(Node3D form, string key = null)
    {
        key ??= form.SceneFilePath; if (form.HasMeta("joined")) return Stored(form, key); var old = form.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>().Where(m => Name.IsMatch(m.Name)).ToList(); if (old.Count == 0) return null; bool first = false; if (key == "" || !made.TryGetValue(key, out var l)) { l = Join(old); first = true; if (key != "") made[key] = l; }
        var p = new KaijuPack(); alive++; form.TreeExited += () => { if (!p.gone) { p.gone = true; if (--alive == 0) { made.Clear(); taken.Clear(); } } };   /* meshes held by a static field would hang the program at its end */ var home = old[0].GetParent(); var bones = old[0].Skeleton; foreach (var shared in l)
        {
            var j = shared; if (!shared.Shadow && !first) { j = new Joined { Mesh = (ArrayMesh)shared.Mesh.Duplicate(), Skin = shared.Skin, Stage = shared.Stage, Name = shared.Name }; j.Parts.AddRange(shared.Parts); foreach (var (_, surface, from, by) in j.Parts) RenderingServer.MeshSurfaceUpdateIndexRegion(j.Mesh.GetRid(), surface, from, by); }   // its own index buffers: a plate breaks on one monster only
            var n = new MeshInstance3D { Name = $"{j.Name}{j.Stage}", Mesh = j.Mesh, Skin = j.Skin, CastShadow = j.Shadow ? GeometryInstance3D.ShadowCastingSetting.ShadowsOnly : GeometryInstance3D.ShadowCastingSetting.Off, Visible = false }; home.AddChild(n); n.Skeleton = bones; p.all.Add((j, n)); (j.Shadow ? p.Shadows : p.Pictures).Add(n);
        }
        foreach (var o in old) { o.GetParent().RemoveChild(o); o.Free(); }
        foreach (var part in p.Parts) if (part.EndsWith("_broken")) p.Show(part, false); p.Lod(0); return p;
    }

    /// <summary>Joins a form for the last time: what comes back can be saved as a scene (game/Kaiju/KaijuBake.cs, run by tools/port/game.sh), and Of() takes it as it is. Joining costs 100 to 200 ms for each form, 2 s for a match of four.</summary>
    public static void Store(Node3D form)
    {
        var old = form.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>().Where(m => Name.IsMatch(m.Name)).ToList(); var home = old[0].GetParent(); var bones = old[0].Skeleton; var l = Join(old); foreach (var o in old) { o.GetParent().RemoveChild(o); o.Free(); }
        foreach (var j in l)
        {
            var parts = new Godot.Collections.Array(); foreach (var (part, surface, from, on) in j.Parts) parts.Add(new Godot.Collections.Array { part, surface, from, on }); var n = new MeshInstance3D { Name = $"{j.Name}{j.Stage}", Mesh = j.Mesh, Skin = j.Skin, Visible = false }; home.AddChild(n); n.Owner = form; n.Skeleton = bones; n.SetMeta("part", new Godot.Collections.Array { j.Name, j.Stage, j.Shadow, parts });
        }
        form.SetMeta("joined", true);
    }
    /// <summary>A stored form: the meshes are there; monsters of one kind share all but what breaks.</summary>
    static KaijuPack Stored(Node3D form, string key)
    {
        var p = new KaijuPack(); bool first = taken.Add(key); alive++; form.TreeExited += () => { if (!p.gone) { p.gone = true; if (--alive == 0) { made.Clear(); taken.Clear(); } } };
        foreach (var n in form.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>()) if (n.HasMeta("part"))
            {
                var a = n.GetMeta("part").AsGodotArray(); var j = new Joined { Mesh = (ArrayMesh)n.Mesh, Skin = n.Skin, Name = a[0].AsString(), Stage = a[1].AsInt32(), Shadow = a[2].AsBool() }; foreach (var q in a[3].AsGodotArray()) { var o = q.AsGodotArray(); j.Parts.Add((o[0].AsString(), o[1].AsInt32(), o[2].AsInt32(), o[3].AsByteArray())); }
                if (!j.Shadow && !first) { n.Mesh = j.Mesh = (ArrayMesh)j.Mesh.Duplicate(); foreach (var (_, surface, from, by) in j.Parts) RenderingServer.MeshSurfaceUpdateIndexRegion(j.Mesh.GetRid(), surface, from, by); }
                n.CastShadow = j.Shadow ? GeometryInstance3D.ShadowCastingSetting.ShadowsOnly : GeometryInstance3D.ShadowCastingSetting.Off; p.all.Add((j, n)); (j.Shadow ? p.Shadows : p.Pictures).Add(n);
            }
        foreach (var part in p.Parts) if (part.EndsWith("_broken")) p.Show(part, false); p.Lod(0); return p;
    }

    static List<Joined> Join(List<MeshInstance3D> old)
    {
        var done = new List<Joined>(); var head = new HashSet<string>(); foreach (var m in old) if (m.Mesh is ArrayMesh a && a.GetBlendShapeCount() > 8) for (int i = 0; i < a.GetBlendShapeCount(); i++) head.Add(a.GetBlendShapeName(i));
        bool Face(MeshInstance3D m) { var a = (ArrayMesh)m.Mesh; int n = a.GetBlendShapeCount(); if (n == 0) return false; for (int i = 0; i < n; i++) if (!head.Contains(a.GetBlendShapeName(i))) return false; return true; }
        var stages = old.Select(m => Name.Match(m.Name).Groups[2].Value[0] - '0').Distinct().OrderBy(x => x).ToList(); foreach (int s in stages)
        {
            var here = old.Where(m => Name.Match(m.Name).Groups[2].Value[0] - '0' == s).ToList(); var face = here.Where(Face).ToList(); var flex = here.Except(face).Where(m => ((ArrayMesh)m.Mesh).GetBlendShapeCount() > 0).ToList(); foreach (var (name, l) in new[] { ("face", face), ("flex", flex), ("body", here.Except(face).Except(flex).ToList()) }) if (l.Count > 0) done.Add(One(l, s, name));
        }
        int rough = stages.Contains(1) ? 1 : stages[0]; done.Add(One(old.Where(m => Name.Match(m.Name).Groups[2].Value[0] - '0' == rough && !Name.Match(m.Name).Groups[1].Value.EndsWith("_broken")).ToList(), rough, "shadow")); return done;
    }
    static Joined One(List<MeshInstance3D> src, int stage, string name)
    {
        bool shadow = name == "shadow"; var j = new Joined { Stage = stage, Name = name, Shadow = shadow, Skin = src[0].Skin }; var mesh = j.Mesh = new ArrayMesh { BlendShapeMode = ((ArrayMesh)src[0].Mesh).BlendShapeMode }; bool full = mesh.BlendShapeMode == Mesh.BlendShapeMode.Normalized; var shapes = new List<string>(); if (!shadow) foreach (var m in src) { var a = (ArrayMesh)m.Mesh; for (int i = 0; i < a.GetBlendShapeCount(); i++) { string n = a.GetBlendShapeName(i); if (!shapes.Contains(n)) shapes.Add(n); } }
        foreach (string n in shapes) mesh.AddBlendShape(n); var mats = new List<Material>(); foreach (var m in src) for (int q = 0; q < m.Mesh.GetSurfaceCount(); q++) { var mat = shadow ? null : m.GetActiveMaterial(q); if (!mats.Contains(mat)) mats.Add(mat); }
        foreach (var mat in mats)
        {
            var v = new List<Vector3>(); var nn = new List<Vector3>(); var t = new List<float>(); var uv = new List<Vector2>(); var bo = new List<int>(); var we = new List<float>(); var ix = new List<int>(); var sv = shapes.Select(_ => new List<Vector3>()).ToArray(); var sn = shapes.Select(_ => new List<Vector3>()).ToArray(); var st = shapes.Select(_ => new List<float>()).ToArray(); int surface = mesh.GetSurfaceCount(); var spans = new List<(string, int, int)>();
            foreach (var m in src)
            {
                var a = (ArrayMesh)m.Mesh; if (m.Skin != j.Skin && !Same(m.Skin, j.Skin)) throw new InvalidOperationException($"{m.Name}: another skin"); if (!m.Transform.IsEqualApprox(Transform3D.Identity)) throw new InvalidOperationException($"{m.Name}: moved node"); for (int q = 0; q < a.GetSurfaceCount(); q++)
                {
                    if ((shadow ? null : m.GetActiveMaterial(q)) != mat) continue; var r = a.SurfaceGetArrays(q); int b0 = v.Count, i0 = ix.Count; var p = (Vector3[])r[(int)Mesh.ArrayType.Vertex]; int n = p.Length; var pn = (Vector3[])r[(int)Mesh.ArrayType.Normal]; if (shadow && pn != null) for (int i = 0; i < n; i++) v.Add(p[i] - pn[i] * Slim); else v.AddRange(p); var pt = (float[])r[(int)Mesh.ArrayType.Tangent]; if (!shadow) { nn.AddRange(pn); t.AddRange(pt); uv.AddRange((Vector2[])r[(int)Mesh.ArrayType.TexUV]); }
                    var pb = (int[])r[(int)Mesh.ArrayType.Bones]; if (pb.Length != 4 * n) throw new InvalidOperationException($"{m.Name}: not four bones"); bo.AddRange(pb); we.AddRange((float[])r[(int)Mesh.ArrayType.Weights]); foreach (int i in (int[])r[(int)Mesh.ArrayType.Index]) ix.Add(b0 + i); spans.Add((Name.Match(m.Name).Groups[1].Value, i0, ix.Count - i0)); if (shapes.Count == 0) continue;
                    var have = a.GetBlendShapeCount() > 0 ? a.SurfaceGetBlendShapeArrays(q) : null; for (int s = 0; s < shapes.Count; s++)
                    {
                        int k = -1; for (int i = 0; i < a.GetBlendShapeCount(); i++) if (a.GetBlendShapeName(i) == shapes[s]) k = i; if (k >= 0) { sv[s].AddRange((Vector3[])have[k][(int)Mesh.ArrayType.Vertex]); sn[s].AddRange((Vector3[])have[k][(int)Mesh.ArrayType.Normal]); st[s].AddRange((float[])have[k][(int)Mesh.ArrayType.Tangent]); } else if (full) { sv[s].AddRange(p); sn[s].AddRange(pn); st[s].AddRange(pt); } else { sv[s].AddRange(new Vector3[n]); sn[s].AddRange(new Vector3[n]); st[s].AddRange(new float[4 * n]); }
                    }
                }
            }
            Godot.Collections.Array Arr() { var x = new Godot.Collections.Array(); x.Resize((int)Mesh.ArrayType.Max); return x; } var arr = Arr(); arr[(int)Mesh.ArrayType.Vertex] = v.ToArray(); if (!shadow) { arr[(int)Mesh.ArrayType.Normal] = nn.ToArray(); arr[(int)Mesh.ArrayType.Tangent] = t.ToArray(); arr[(int)Mesh.ArrayType.TexUV] = uv.ToArray(); }
            arr[(int)Mesh.ArrayType.Bones] = bo.ToArray(); arr[(int)Mesh.ArrayType.Weights] = we.ToArray(); arr[(int)Mesh.ArrayType.Index] = ix.ToArray(); Godot.Collections.Array<Godot.Collections.Array> bl = null; if (shapes.Count > 0) { bl = new(); for (int s = 0; s < shapes.Count; s++) { var x = new Godot.Collections.Array(); x.Resize(3); x[0] = sv[s].ToArray(); x[1] = sn[s].ToArray(); x[2] = st[s].ToArray(); bl.Add(x); } }
            mesh.Surface(Mesh.PrimitiveType.Triangles, arr, bl); mesh.SurfaceSetMaterial(surface, mat); bool wide = v.Count >= 65536; foreach (var (part, from, count) in spans) { var by = new byte[count * (wide ? 4 : 2)]; for (int i = 0; i < count; i++) if (wide) BitConverter.TryWriteBytes(by.AsSpan(i * 4), ix[from + i]); else BitConverter.TryWriteBytes(by.AsSpan(i * 2), (ushort)ix[from + i]); j.Parts.Add((part, surface, from * (wide ? 4 : 2), by)); }
        }
        return j;
    }
    static bool Same(Skin a, Skin b) { if (a == null || b == null || a.GetBindCount() != b.GetBindCount()) return false; for (int i = 0; i < a.GetBindCount(); i++) if (a.GetBindBone(i) != b.GetBindBone(i) || a.GetBindName(i) != b.GetBindName(i) || !a.GetBindPose(i).IsEqualApprox(b.GetBindPose(i))) return false; return true; }

    /// <summary>0 fine to 2 rough. The shadow is always the same mesh.</summary>
    public void Lod(int s) { if (s == stage) return; stage = s; int best = all.Where(a => !a.j.Shadow).Select(a => a.j.Stage).OrderBy(x => Math.Abs(x - s)).First(); foreach (var (j, n) in all) n.Visible = j.Shadow || j.Stage == best; }
    /// <summary>One part on or off, in play: a write into the index buffer, no new mesh. Names as in Parts.</summary>
    public void Show(string part, bool on)
    {
        if (on ? !off.Remove(part) : !off.Add(part)) return;
        foreach (var (j, n) in all) if (!j.Shadow) foreach (var (p, surface, from, by) in j.Parts) if (p == part) RenderingServer.MeshSurfaceUpdateIndexRegion(j.Mesh.GetRid(), surface, from, on ? by : new byte[by.Length]);
    }
    public bool Shown(string part) => !off.Contains(part);
    /// <summary>A plate broken or whole again: brk_fluke against brk_fluke_broken.</summary>
    public void Break(string plate, bool broken) { Show(plate, !broken); Show(plate + "_broken", broken); }
    /// <summary>Weight of a blend shape, on whatever mesh has it.</summary>
    public void Shape(string name, float w) { foreach (var n in Pictures) { int i = n.FindBlendShapeByName(name); if (i >= 0) n.SetBlendShapeValue(i, w); } }
}
