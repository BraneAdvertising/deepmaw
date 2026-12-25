using System;
using System.Collections.Generic;
using Deepmaw.Core;
using Godot;

namespace Deepmaw;

/// <summary>
/// Draws what lies about and can be eaten (FoodKind.Debris): torn flesh, plates of the robot, broken concrete. The rules only lay a thing down; which sort it is follows from what happened there in the same moment.
/// Flesh flies out of the wound and lands where the rules have put it. Remains of vehicles are drawn by ArmyView.
/// </summary>
public partial class DebrisView : Node3D
{
    enum Sort : byte { Stone, Flesh, Plate, Hidden }
    struct Bit { public int Food, Of; public Sort Sort; public Color Tint; public float Born, Fly, Seed; public Vector3 From; }
    const int Room = 1024; readonly World w; readonly Fx fx; readonly List<Bit> bits = new(Room); int seen; float time; MultiMesh stone, flesh; readonly float[] a = new float[Room * 20], b = new float[Room * 20];
    /// <summary>Metres from the eye at which pieces are left out.</summary>
    public float Reach = 500;
    /// <summary>True while a scene draws its debris this way; the others keep the plain shapes of FoodView. Set it before the stage is built.</summary>
    public static bool On; static DebrisView now; public override void _EnterTree() => now = this; /* the old stage may leave after the new one has come */ public override void _ExitTree() { if (now == this) { On = false; now = null; } }
    public DebrisView() { }
    public DebrisView(World world, Fx effects) { w = world; fx = effects; }
    public override void _Ready()
    {
        var noise = new NoiseTexture2D { Width = 256, Height = 256, Seamless = true, Normalize = true, GenerateMipmaps = true, Noise = new FastNoiseLite { Seed = 21, Frequency = 0.03f, FractalOctaves = 5 } };
        var meat = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/fx/flesh.gdshader") }; meat.SetShaderParameter(Names.Of("noise"), noise); { Vector3[] dark = new Vector3[4], pale = new Vector3[4], fat = new Vector3[4]; for (int i = 0; i < 4; i++) { var k = Core.Body.Blood.Of((Species)i); dark[i] = new(k.Dark.R, k.Dark.G, k.Dark.B); pale[i] = new(k.Pale.R, k.Pale.G, k.Pale.B); fat[i] = new(k.Fat.R, k.Fat.G, k.Fat.B); } meat.SetShaderParameter(Names.Of("dark"), dark); meat.SetShaderParameter(Names.Of("pale"), pale); meat.SetShaderParameter(Names.Of("fat"), fat); } stone = Many(Chunks.Shape(new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/fx/chunk.gdshader") })); flesh = Many(Lump(meat));
        seen = w.Food.Count; for (int i = 0; i < seen; i++) if ((FoodKind)w.Food.Kind[i] == FoodKind.Debris) Put(i, Sort.Stone, null);
    }
    MultiMesh Many(Mesh m) { var q = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, UseCustomData = true, Mesh = m, InstanceCount = Room, VisibleInstanceCount = 0, CustomAabb = new Aabb(new Vector3(-3000, -100, -3000), new Vector3(6000, 1500, 6000)) /* as in Herd.cs */ }; AddChild(new MultiMeshInstance3D { Multimesh = q, CustomAabb = Herd.Wide }); return q; }
    /// <summary>A torn lump: a ball pulled long, dented by noise, ragged on the side where it was torn.</summary>
    static ArrayMesh Lump(Material m)
    {
        const int A = 18, H = 11; var f = new FastNoiseLite { Seed = 4, Frequency = 0.9f, FractalOctaves = 3 }; var st = new SurfaceTool(); st.Begin(Mesh.PrimitiveType.Triangles); st.SetSmoothGroup(0);
        for (int j = 0; j <= H; j++) for (int i = 0; i <= A; i++)
        {
            float p = j * MathF.PI / H, q = i % A * Num.Tau / A; var d = new Vector3(MathF.Sin(p) * MathF.Cos(q), MathF.Cos(p), MathF.Sin(p) * MathF.Sin(q)); float n = f.GetNoise3Dv(d * 1.3f), rag = Num.Clamp01(-d.Y * 1.6f + 0.3f); var v = d * (0.78f + 0.42f * n + rag * 0.30f * f.GetNoise3Dv(d * 4.5f + Vector3.One * 9));
            st.SetUV(new Vector2(i / (float)A, j / (float)H)); st.AddVertex(new Vector3(v.X * 1.25f, v.Y * 0.72f, v.Z * 0.95f));
        }
        for (int j = 0; j < H; j++) for (int i = 0; i < A; i++) { int k = j * (A + 1) + i; foreach (int t in new[] { k, k + A + 1, k + 1, k + 1, k + A + 1, k + A + 2 }) st.AddIndex(t); }
        st.GenerateNormals(); st.SetMaterial(m); return st.Commit();
    }
    void Put(int i, Sort s, Monster of)
    {
        if (bits.Count >= Room) { int k = bits.FindIndex(q => q.Sort == Sort.Stone); bits.RemoveAt(Math.Max(0, k)); }
        var q1 = new Bit { Food = i, Sort = s, Born = time, Seed = i * 0.6180339f % 1 * 64, Tint = of == null ? new Color(0.40f, 0.37f, 0.33f) * (0.75f + 0.5f * (i * 0.7548776f % 1)) : of.Species switch { Species.Gormaul => new Color(0.09f, 0.08f, 0.075f), Species.Skritch => new Color(0.16f, 0.12f, 0.09f), Species.Ferrox => new Color(0.25f, 0.27f, 0.30f), _ => new Color(0.06f, 0.15f, 0.18f) } };
        if (of != null) { q1.From = new Vector3(of.X, of.ChestY, of.Z); q1.Fly = 0.55f * MathF.Sqrt(MathF.Max(0.3f, of.R) / 2); q1.Of = (int)of.Species; fx.Meat[i] = of.Species; if (Ui.UiSettings.Gore) fx.Spray(q1.From, new Vector3(w.Food.X[i], q1.From.Y, w.Food.Z[i]) - q1.From, of.R, Core.Body.Blood.Of(of.Species)); if (Ui.UiSettings.Gore && s == Sort.Flesh) fx.Lies(new Vector3(w.Food.X[i], 0, w.Food.Z[i]), 0.9f * w.Food.Size[i], q1.Fly, Core.Body.Blood.Of(of.Species)); } else fx.Meat.Remove(i);
        bits.Add(q1);
    }
    /// <summary>Call with the events of the same step, before they are cleared.</summary>
    public void Apply(List<SimEvent> events)
    {
        var f = w.Food; for (; seen < f.Count; seen++)
        {
            if ((FoodKind)f.Kind[seen] != FoodKind.Debris) continue; float x = f.X[seen], z = f.Z[seen]; Monster of = null; bool hidden = false;
            foreach (var e in events)
            {
                if (e.Kind == EventKind.Wreck && MathF.Abs(e.X - x) + MathF.Abs(e.Z - z) < 0.5f) hidden = true;
                if (e.Kind is not (EventKind.Tear or EventKind.Hurt or EventKind.Down or EventKind.Death)) continue;
                foreach (int id in stackalloc[] { e.Actor, e.Target }) if (id >= 0 && id < w.Monsters.Count) { var m = w.Monsters[id]; float d = MathF.Sqrt((m.X - x) * (m.X - x) + (m.Z - z) * (m.Z - z)); if (d > 1.5f * m.R && d < 2.95f * m.R && (of == null || e.Actor == id)) of = m; }
            }
            Put(seen, hidden ? Sort.Hidden : of == null ? Sort.Stone : of.Species == Species.Ferrox ? Sort.Plate : Sort.Flesh, of);
        }
    }
    public void Draw(Camera3D eye, float dt)
    {
        time += dt; int na = 0, nb = 0; var f = w.Food; var e = eye.GlobalPosition; bool gore = Ui.UiSettings.Gore;
        for (int i = bits.Count - 1; i >= 0; i--)
        {
            var q = bits[i]; if (!f.Alive[q.Food]) { bits[i] = bits[^1]; bits.RemoveAt(bits.Count - 1); continue; } if (q.Sort == Sort.Hidden) continue;
            float s = f.Size[q.Food], g = MathF.Max(fx.Ground(f.X[q.Food], f.Z[q.Food]), f.Y[q.Food]); var p = new Vector3(f.X[q.Food], g + 0.32f * s, f.Z[q.Food]); if (p.DistanceSquaredTo(e) > Reach * Reach) continue; float turn = 0, u = q.Fly > 0 ? (time - q.Born) / q.Fly : 1;
            if (u < 1) { float high = 0.35f * (q.From.Y - g) + 2.5f * s; p = q.From.Lerp(p, u) + Vector3.Up * 4 * u * (1 - u) * high; turn = (1 - u) * 9; }
            var r = new Basis(Vector3.Up, f.Yaw[q.Food] + q.Seed) * new Basis(Vector3.Right, turn + 0.5f * MathF.Sin(q.Seed * 3)); bool lump = q.Sort != Sort.Stone; var m = r * Basis.FromScale(lump ? new Vector3(s, s, s) : new Vector3(1.5f + 0.5f * MathF.Sin(q.Seed), 0.8f, 1.3f) * s);
            if (lump) Write(b, nb++, m, p, q.Tint, q.Seed, gore ? 1 : 0, q.Sort == Sort.Plate ? 1 : 0, q.Of); else Write(a, na++, m, p, q.Tint, 0, q.Seed % 64, 0, 0);
        }
        if (na > 0) RenderingServer.MultimeshSetBuffer(stone.GetRid(), a); stone.VisibleInstanceCount = na; if (nb > 0) RenderingServer.MultimeshSetBuffer(flesh.GetRid(), b); flesh.VisibleInstanceCount = nb;
    }
    static void Write(float[] t, int i, in Basis m, Vector3 p, Color c, float x, float y, float z, float of)
    { int o = i * 20; t[o] = m.X.X; t[o + 1] = m.Y.X; t[o + 2] = m.Z.X; t[o + 3] = p.X; t[o + 4] = m.X.Y; t[o + 5] = m.Y.Y; t[o + 6] = m.Z.Y; t[o + 7] = p.Y; t[o + 8] = m.X.Z; t[o + 9] = m.Y.Z; t[o + 10] = m.Z.Z; t[o + 11] = p.Z; t[o + 12] = c.R; t[o + 13] = c.G; t[o + 14] = c.B; t[o + 15] = 1; t[o + 16] = x; t[o + 17] = y; t[o + 18] = z; t[o + 19] = of; }
}
