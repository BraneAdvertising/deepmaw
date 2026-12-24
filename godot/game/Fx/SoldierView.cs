using System;
using System.Collections.Generic;
using Deepmaw.Core;
using Deepmaw.Core.Combat;
using Godot;

namespace Deepmaw;

/// <summary>Draws the soldiers of core/Combat/Soldiers.cs: the police figure of the street with its movements, in camouflage, with helmet, vest, pack and rifle (shaders/fx/soldier.gdshader). Three levels of detail, only what is seen (World/Herd.cs).</summary>
public partial class SoldierView : Node3D
{
    const int Bones = 17, Chest = 2, Head = 4, HandR = 10; readonly float[] now = new float[Army.MostSoldiers], was = new float[Army.MostSoldiers], gone = new float[Army.MostSoldiers]; readonly int[] last = new int[Army.MostSoldiers]; Herd men; float time; readonly Dictionary<int, int> known = new(); /* a place in World.Food is never given twice */
    public override void _Ready()
    {
        var g = PeopleSet.It.All[PeopleSet.Police]; var (lo, hi, mid) = Limits(g.Levels[0]); var levels = new Mesh[g.Levels.Length];
        for (int l = 0; l < levels.Length; l++)
        {
            var mat = Surfaces.Mat("fx/soldier", ("moves", PeopleSet.It.Moves), ("figure", PeopleSet.Police), ("rough", l == 2), ("hand", mid[HandR])); var m = new ArrayMesh(); var body = (ArrayMesh)g.Levels[l]; var how = (Mesh.ArrayFormat)((long)Mesh.ArrayCustomFormat.Rgba8Unorm << (int)Mesh.ArrayFormat.FormatCustom0Shift | (long)Mesh.ArrayCustomFormat.Rgba8Unorm << (int)Mesh.ArrayFormat.FormatCustom1Shift);
            m.Surface(Mesh.PrimitiveType.Triangles, body.SurfaceGetArrays(0), null, null, how); m.Surface(Mesh.PrimitiveType.Triangles, Gear(l, lo, hi, mid), null, null, how); m.SurfaceSetMaterial(0, mat); m.SurfaceSetMaterial(1, mat); m.CustomAabb = new Aabb(new(-1.4f, -0.2f, -1.4f), new(2.8f, 2.8f, 2.8f)); levels[l] = m;
        }
        men = new Herd(this, "Soldiers", new Aabb(new(-3000, -100, -3000), new(6000, 600, 6000)), Army.MostSoldiers, 1.9f, levels, new[] { 230f, 46, 3.5f }, new[] { 16, 60, 96 }, 60); Array.Fill(gone, 1); Array.Fill(last, -1);
    }
    /// <summary>The box and the middle of what each bone carries, in the resting pose: helmet and vest are cut to it.</summary>
    static (Vector3[] lo, Vector3[] hi, Vector3[] mid) Limits(Mesh m)
    {
        var a = m.SurfaceGetArrays(0); var v = a[(int)Mesh.ArrayType.Vertex].AsVector3Array(); byte[] b = a[(int)Mesh.ArrayType.Custom0].AsByteArray(), w = a[(int)Mesh.ArrayType.Custom1].AsByteArray(); var lo = new Vector3[Bones]; var hi = new Vector3[Bones]; var mid = new Vector3[Bones]; var n = new int[Bones]; Array.Fill(lo, Vector3.One * 9); Array.Fill(hi, Vector3.One * -9);
        for (int i = 0; i < v.Length; i++) { int k = b[4 * i]; if (w[4 * i] < 150 || k >= Bones) continue; lo[k] = lo[k].Min(v[i]); hi[k] = hi[k].Max(v[i]); mid[k] += v[i]; n[k]++; } for (int k = 0; k < Bones; k++) mid[k] = n[k] > 0 ? mid[k] / n[k] : Vector3.Zero; return (lo, hi, mid);
    }
    static Godot.Collections.Array Gear(int level, Vector3[] lo, Vector3[] hi, Vector3[] mid)
    {
        var v = new List<Vector3>(); var nn = new List<Vector3>(); var c = new List<Color>(); var b = new List<byte>(); var w = new List<byte>(); var ix = new List<int>();
        void Point(Vector3 p, Vector3 n, int bone, float part) { v.Add(p); nn.Add(n); c.Add(new Color(0.5f, 0.5f, 0.5f, (part + 0.5f) / 16)); b.Add((byte)bone); b.Add(0); b.Add(0); b.Add(0); w.Add(255); w.Add(0); w.Add(0); w.Add(0); }
        void Box(Vector3 m, Vector3 half, int bone, float part, float lean = 0)
        {
            var r = new Basis(Vector3.Right, lean); foreach (var (n, s, t) in new[] { (Vector3.Right, Vector3.Up, Vector3.Back), (Vector3.Left, Vector3.Back, Vector3.Up), (Vector3.Up, Vector3.Back, Vector3.Right), (Vector3.Down, Vector3.Right, Vector3.Back), (Vector3.Back, Vector3.Right, Vector3.Up), (Vector3.Forward, Vector3.Up, Vector3.Right) })
            { int o = v.Count; for (int i = 0; i < 4; i++) Point(m + r * ((n + s * (i is 0 or 3 ? -1 : 1) + t * (i < 2 ? -1 : 1)) * half), r * n, bone, part); ix.AddRange(new[] { o, o + 2, o + 1, o, o + 3, o + 2 }); }
        }
        // the helmet: half an egg over the head, lower at the back, with a rim
        { Vector3 h = (hi[Head] + lo[Head]) / 2, s = (hi[Head] - lo[Head]) / 2; float rx = MathF.Max(0.095f, 0.85f * s.X) + 0.022f, rz = MathF.Max(0.115f, 0.85f * s.Z) + 0.022f, top = hi[Head].Y + 0.022f, ry = 0.62f * (top - lo[Head].Y), y0 = top - ry; int A = level == 0 ? 16 : level == 1 ? 9 : 5, H = level == 0 ? 6 : level == 1 ? 3 : 2, o = v.Count;
            for (int j = 0; j <= H; j++) for (int i = 0; i <= A; i++) { float p = j * MathF.PI / 2 / H, q = i * MathF.Tau / A, back = 0.5f - 0.5f * MathF.Cos(q); var d = new Vector3(MathF.Sin(p) * MathF.Sin(q), MathF.Cos(p), MathF.Sin(p) * MathF.Cos(q)); float drop = j == H ? 0.035f * back : 0, wide = j == H ? 1.06f : 1; Point(new Vector3(h.X + d.X * rx * wide, y0 + d.Y * ry - drop, h.Z + d.Z * rz * wide), d, Head, 8); }
            for (int j = 0; j < H; j++) for (int i = 0; i < A; i++) { int k = o + j * (A + 1) + i; ix.AddRange(new[] { k, k + A + 1, k + 1, k + 1, k + A + 1, k + A + 2 }); } }
        { Vector3 m = (hi[Chest] + lo[Chest]) / 2, s = (hi[Chest] - lo[Chest]) / 2; float x = MathF.Min(0.185f, 0.8f * s.X); Box(new(m.X, m.Y - 0.03f, hi[Chest].Z + 0.012f), new(x, 0.20f, 0.028f), Chest, 9); Box(new(m.X, m.Y + 0.02f, lo[Chest].Z - 0.075f), new(x * 0.9f, 0.215f, 0.085f), Chest, 9);   // vest and pack
            if (level == 0) { for (int i = -1; i <= 1; i++) Box(new(m.X + 0.105f * i, m.Y - 0.12f, hi[Chest].Z + 0.055f), new(0.043f, 0.075f, 0.024f), Chest, 8); Box(new(m.X, m.Y + 0.26f, lo[Chest].Z - 0.075f), new(x * 0.95f, 0.05f, 0.05f), Chest, 8); } }
        // the rifle, muzzle +Z, the hand at the grip
        Box(new(0, 0.045f, 0.06f), new(0.02f, 0.034f, 0.16f), HandR, 7); Box(new(0, 0.055f, 0.40f), new(0.011f, 0.011f, 0.21f), HandR, 7); Box(new(0, 0.03f, -0.20f), new(0.017f, 0.045f, 0.11f), HandR, 7); if (level < 2) { Box(new(0, -0.05f, 0.11f), new(0.012f, 0.075f, 0.024f), HandR, 7, 0.25f); Box(new(0, 0.05f, 0.29f), new(0.024f, 0.026f, 0.10f), HandR, 7); Box(new(0, 0.105f, 0.04f), new(0.013f, 0.02f, 0.055f), HandR, 7); }
        var a = new Godot.Collections.Array(); a.Resize((int)Mesh.ArrayType.Max); a[(int)Mesh.ArrayType.Vertex] = v.ToArray(); a[(int)Mesh.ArrayType.Normal] = nn.ToArray(); a[(int)Mesh.ArrayType.Color] = c.ToArray(); a[(int)Mesh.ArrayType.Custom0] = b.ToArray(); a[(int)Mesh.ArrayType.Custom1] = w.ToArray(); a[(int)Mesh.ArrayType.Index] = ix.ToArray(); return a;
    }
    public void Draw(Army army, Camera3D eye, float blend, float dt, float shadow)
    {
        if (army == null) return; time += dt; men.Begin(eye, Quality.Now.Things, shadow); var a = men.One;
        for (int i = 0; i < army.Soldiers.Length; i++)
        {
            var s = army.Soldiers[i]; if (!s.Live) { last[i] = -1; continue; } if (s.Food >= 0) known[s.Food] = i;
            var d = s.Down >= 0 ? Deed.Fall : s.Speed > 2.6f ? Deed.Run : s.Speed > 0.35f ? Deed.Walk : s.Aim > 0.35f ? Deed.Film : Deed.Idle; if ((int)d != last[i]) { was[i] = now[i]; gone[i] = last[i] < 0 ? 1 : 0; last[i] = (int)d; } gone[i] = MathF.Min(1, gone[i] + dt * 4.5f); float own = i * 0.6180339f % 1;
            float p = d switch { Deed.Fall => MathF.Min(1, s.Down / Crowd.FallTime) * 0.968f, Deed.Run or Deed.Walk => s.Phase, _ => time * 0.2f + own }; now[i] = (int)d + Math.Clamp(p - MathF.Floor(p), 0, 0.9995f); float q = gone[i];
            Surfaces.Put(a, 0, s.Yaw, 1, Num.Lerp(s.PrevX, s.X, blend), Num.Lerp(s.PrevY, s.Y, blend) + 0.02f, Num.Lerp(s.PrevZ, s.Z, blend)); a[12] = now[i]; a[13] = was[i]; a[14] = MathF.Max(0.02f, q * q * (3 - 2 * q)); a[15] = own * 0.98f + MathF.Round((Math.Clamp(s.Pitch, -1.15f, 1.15f) + 1.2f) * 40); men.Put(i, 1);
        }
        foreach (var v in KaijuView.Live) if (v.Mover is { Morsels: > 0 } eater) for (int j = 0; j < eater.Morsels; j++)   // in the jaws, like the people of the street
        { ref readonly var e = ref eater.Prey(j); if (e.Kind != (byte)FoodKind.Person || !known.TryGetValue(e.Food, out int i)) continue; CrowdView.Held(a, e, 1, 0.9f); float own = i * 0.6180339f % 1; a[12] = a[13] = (int)Deed.Fly + (time * 1.9f + own) % 1 * 0.9995f; a[14] = 1; a[15] = own * 0.98f + 48; men.Put(i, 1); }
        men.End();
    }
    public override string ToString() => $"soldiers {men}";
}
