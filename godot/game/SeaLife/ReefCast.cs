using System;
using Deepmaw.Core;
using Godot;

namespace Deepmaw.SeaModels;

/// <summary>Real corals, sponges, clams, starfish and crabs on the heads of core/Sea/Reef, close to the lens, over the simple shapes of ReefView; and the animals that live there alone, with pods of dolphins off the coast.
/// All of it follows from the number of the head and the clock; it is only a picture and goes with the head when that is eaten.</summary>
public partial class ReefCast : Node3D
{
    /// <param name="Size">metres across, least and most</param><param name="Place">0 on top, 1 on the flank and top, 2 on the sand beside it</param><param name="Share">how common</param>
    readonly record struct Thing(string Kind, float Small, float Big, int Place, float Share, float Sway = 0);
    static readonly Thing[] Things =
    {
        new("coral_staghorn", 0.8f, 1.8f, 0, 1.3f), new("coral_elkhorn_reef", 0.9f, 2.2f, 0, 1.2f), new("coral_brain_reef", 0.6f, 1.5f, 1, 1), new("coral_star", 0.5f, 1.3f, 1, 1), new("mushroom_coral", 0.25f, 0.5f, 1, 0.7f), new("sponge_barrel", 0.7f, 1.5f, 2, 0.7f), new("sponge_tube", 0.5f, 1.1f, 1, 0.9f),
        new("sea_fan", 0.8f, 1.7f, 1, 1.1f, 0.07f), new("anemone", 0.35f, 0.7f, 0, 0.8f, 0.05f), new("giant_clam", 0.4f, 0.9f, 2, 0.45f), new("bat_star", 0.18f, 0.34f, 2, 0.7f), new("snow_crab", 0.3f, 0.6f, 2, 0.3f), new("spiny_lobster", 0.35f, 0.6f, 2, 0.35f),
    };
    static readonly int[] Cap = { 8, 50, 220 }; const float Far = 42; readonly World w; readonly float all;
    readonly MultiMeshInstance3D[] node = new MultiMeshInstance3D[Things.Length * 3]; readonly float[][] data = new float[Things.Length * 3][]; readonly int[] n = new int[Things.Length * 3], tris = new int[Things.Length * 3]; readonly float[] wide = new float[Things.Length], foot = new float[Things.Length]; Vector3 at = new(1e9f, 0, 0), look; int warm;
    public int Triangles { get; private set; }
    public ReefCast() { }
    public ReefCast(World world) { w = world; foreach (var t in Things) all += t.Share; }
    public override void _Ready() { if (w?.Reef != null) Build(0); }
    /// <summary>All kinds at once, while a chapter loads that dives among them (story, chapter 7): built when they came near, the first dive waited for twelve programs.</summary>
    public void All() { if (w?.Reef != null) for (int k = 0; k < Things.Length; k++) if (node[k * 3] == null) Build(k); }
    void Late(int k) => SwimLog.Do(Things[k].Kind, () => { Build(k); return 0; });
    void Build(int k)
    {
        var g = SeaAnimal.Scene(Things[k].Kind).Instantiate<Node3D>(); var l = SeaAnimal.Levels(g); var box = l[0].Mesh.GetAabb(); wide[k] = MathF.Max(box.Size.X, MathF.Max(box.Size.Y, box.Size.Z)); foot[k] = box.Position.Y;
        for (int v = 0; v < 3; v++)
        {
            var b = (BaseMaterial3D)l[v].Mesh.SurfaceGetMaterial(0); var m = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/sea_life/still.gdshader") }; m.SetShaderParameter("albedo_tex", b.AlbedoTexture); m.SetShaderParameter("normal_tex", b.NormalTexture); m.SetShaderParameter("sway", Things[k].Sway); m.SetShaderParameter("cut", Things[k].Kind == "sea_fan"); if (Things[k].Kind == "coral_elkhorn_reef") m.SetShaderParameter("tint", new Vector3(2.3f, 1.55f, 0.85f)); m.SetShaderParameter("tall", box.Size.Y);
            int q = k * 3 + v; tris[q] = ((ArrayMesh)l[v].Mesh).SurfaceGetArrayIndexLen(0) / 3; data[q] = new float[Cap[v] * 16]; AddChild(node[q] = new MultiMeshInstance3D { Multimesh = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseCustomData = true, Mesh = l[v].Mesh, InstanceCount = Cap[v], VisibleInstanceCount = 1 }, MaterialOverride = m, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = new Aabb(-1000, -400, -1000, 2000, 500, 2000) });
            node[q].Multimesh.SetInstanceTransform(0, new Transform3D(Basis.Identity, new Vector3(0, -390, 0)));
        }
        g.QueueFree();
    }
    /// <summary>Once a frame; it fills its lists anew only when the lens has moved or turned.</summary>
    public void Follow(Camera3D cam, float level)
    {
        if (w?.Reef == null || warm++ < 2) return; var eye = cam.GlobalPosition; var to = -cam.GlobalBasis.Z; bool near = eye.Y < level + 25 && w.Isles is not { HomeThere: false }; if (near && eye.DistanceTo(at) < 0.8f && to.Dot(look) > 0.99f && warm % 40 != 0) return; at = eye; look = to; Array.Clear(n);
        float reach = eye.Y < level ? Far : 26; if (near) for (int id = 0; id < w.Reef.Rocks.Count; id++)
            {
                var o = w.Reef.Rocks[id]; float dx = o.X - eye.X, dz = o.Z - eye.Z, dy = o.Y - eye.Y, d2 = dx * dx + dz * dz + dy * dy; if (d2 > (reach + 4) * (reach + 4)) continue; if (d2 > 64 && dx * to.X + dy * to.Y + dz * to.Z < 0.35f * MathF.Sqrt(d2) - 3) continue; if (w.Reef.First >= 0 && !w.Food.Alive[w.Reef.First + id]) continue;
                var r = new Rng((uint)id * 2917 + 13); int many = 2 + (int)(1.6f * o.Size); float c = MathF.Cos(o.Yaw), s = MathF.Sin(o.Yaw); for (int i = 0; i < many; i++)
                {
                    float q = r.Next() * all; int k = 0; while (k < Things.Length - 1 && (q -= Things[k].Share) > 0) k++; var t = Things[k]; float a = r.Range(0, Num.Tau), size = MathF.Min(Num.Lerp(t.Small, t.Big, MathF.Pow(r.Next(), 1.5f)), 0.9f * o.Size), yaw = r.Range(0, Num.Tau), shade = r.Next(), d = t.Place == 0 ? 0.62f * MathF.Sqrt(r.Next()) : t.Place == 1 ? r.Range(0.35f, 0.88f) : r.Range(1.08f, 1.5f), hx = MathF.Cos(a) * d, hz = MathF.Sin(a) * d;
                    float x = o.X + (hx * c + hz * s) * o.Size, z = o.Z + (hz * c - hx * s) * o.Size, y = t.Place == 2 ? w.Island.HeightAt(x, z) : o.Y + Reef.HeadY(hx, hz) * o.Tall * o.Size; float far = eye.DistanceTo(new Vector3(x, y, z)); if (far > reach) continue; if (node[k * 3] == null) { if (!SeaAnimal.Ready(t.Kind)) continue; Late(k); }
                    int v = far < 4 * size ? 0 : far < 11 * size + 3 ? 1 : 2, m = k * 3 + v; while (v < 3 && n[m] >= Cap[v]) { v++; m++; } if (v > 2) continue; float e = size / wide[k] * Num.Smooth(reach, 0.8f * reach, far), si = MathF.Sin(yaw) * e, co = MathF.Cos(yaw) * e; int f = n[m]++ * 16; var g = data[m]; g[f] = co; g[f + 1] = 0; g[f + 2] = si; g[f + 3] = x; g[f + 4] = 0; g[f + 5] = e; g[f + 6] = 0; g[f + 7] = y - foot[k] * e - 0.05f * size; g[f + 8] = -si; g[f + 9] = 0; g[f + 10] = co; g[f + 11] = z; g[f + 12] = shade;
                }
            }
        Triangles = 0; for (int q = 0; q < node.Length; q++) { if (node[q] == null) continue; node[q].Visible = n[q] > 0; node[q].Multimesh.VisibleInstanceCount = n[q]; Triangles += n[q] * tris[q]; if (n[q] > 0) RenderingServer.MultimeshSetBuffer(node[q].Multimesh.GetRid(), data[q]); }
    }

    // ---- alone or in a pod
    static readonly (string Kind, int Every, float Long, float Way, float High)[] Loner = { ("octopus", 43, 1.1f, 0.35f, 0.35f), ("moray", 37, 1.6f, 0.25f, 0.15f), ("lionfish", 23, 0.42f, 0.3f, 0.5f), ("puffer", 29, 0.4f, 0.4f, 0.8f), ("stingray", 31, 1.3f, 0.9f, 0.25f) };
    /// <summary>Between SeaCast.Begin and End: whoever of them is near the lens. They give way to every monster.</summary>
    public static void Loners(SeaCast cast, World w, Vector3 eye, Vector3 to, float time, bool under)
    {
        if (w.Reef == null || w.Isles is { HomeThere: false }) return; if (under) for (int k = 0; k < Loner.Length; k++) for (int id = 5 + k; id < w.Reef.Rocks.Count; id += Loner[k].Every)
                {
                    var o = w.Reef.Rocks[id]; var l = Loner[k]; float dx = o.X - eye.X, dz = o.Z - eye.Z; if (dx * dx + dz * dz > 50 * 50 || w.Reef.First >= 0 && !w.Food.Alive[w.Reef.First + id]) continue; float ring = o.Size * (l.Kind == "stingray" ? 2.6f : 1.15f) + 0.5f * l.Long, a = id + time * l.Way / ring * ((id & 1) == 0 ? 1 : -1); var p = Spot(a); var q = Spot(a + ((id & 1) == 0 ? 0.05f : -0.05f)); Away(w, ref p); var d = q - Spot(a); cast.Put(200000 + id * 8 + k, l.Kind, p, MathF.Atan2(d.X, d.Z), 0, l.Long, 0, 0);
                    Vector3 Spot(float b) { float r = ring * (1 + 0.12f * MathF.Sin(3 * b + id)), x = o.X + MathF.Cos(b) * r, z = o.Z + MathF.Sin(b) * r; return new Vector3(x, w.Island.HeightAt(x, z) + l.High * l.Long + 0.25f * (k is 2 or 3 ? 1 + MathF.Sin(0.5f * time + id) : 0), z); }
                }
        for (int pod = 0; pod < 5; pod++)
        {   // they come up for air one after the other, in low leaps when they are in a hurry
            float th = pod * 1.2566f + 0.4f + time * 0.0105f * (pod % 2 * 2 - 1), dist = w.Island.CoastAt(th) + 190; float mx = MathF.Cos(th) * dist - eye.X, mz = MathF.Sin(th) * dist - eye.Z; if (mx * mx + mz * mz > 330 * 330) continue; int way = pod % 2 * 2 - 1;
            for (int i = 0; i < 5; i++) { Vector3 Spot(float t) { float a = pod * 1.2566f + 0.4f + (t * 0.0105f - 0.004f * i) * way, r = w.Island.CoastAt(a) + 190 + 30 * MathF.Sin(a * 9 + pod) + 3.5f * ((i * 2) % 5 - 2), y = -1.9f + 2.5f * MathF.Sin(t * 1.15f - 1.4f * i + pod) * (0.75f + 0.25f * MathF.Sin(0.13f * t + pod)); return new Vector3(MathF.Cos(a) * r, y, MathF.Sin(a) * r); } var p = Spot(time); var d = Spot(time + 0.1f) - p; Away(w, ref p); if (!under && p.Y < -3 || (p - eye).Dot(to) < -5) continue; cast.Put(300000 + pod * 8 + i, "dolphin", p, MathF.Atan2(d.X, d.Z), MathF.Atan2(d.Y, MathF.Sqrt(d.X * d.X + d.Z * d.Z)), 2.6f + 0.2f * i, 0.25f, 0); }
        }
    }
    static void Away(World w, ref Vector3 p) { foreach (var m in w.Monsters) { if (!m.Alive) continue; float dx = p.X - m.X, dz = p.Z - m.Z, d = MathF.Sqrt(dx * dx + dz * dz) + 0.01f, fear = 2.6f * m.R + 3; if (d >= fear) continue; p.X += dx / d * (fear - d); p.Z += dz / d * (fear - d); p.Y = MathF.Max(MathF.Min(p.Y, -1), w.Island.HeightAt(p.X, p.Z) + 0.4f); } }
}
