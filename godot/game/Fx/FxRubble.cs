using System;
using Deepmaw.Core;
using Godot;

namespace Deepmaw;

/// <summary>What a falling house leaves behind, only drawn: heavy pieces that turn slowly, break again where they strike and lie there for a minute and more; pale dust that settles on street, cars and walls round the heap.
/// The heap itself and what can be eaten of it belong to the rules (core/City/Breaking.cs, Heap).</summary>
public partial class Fx
{
    /// <summary>The pieces that stay. A list of their own, so that the many small ones never push them out.</summary>
    public readonly Chunks Rubble = new(420);
    static readonly Color[] Stones = { new(0.42f, 0.38f, 0.34f), new(0.50f, 0.47f, 0.43f), new(0.36f, 0.24f, 0.19f), new(0.28f, 0.28f, 0.29f) };
    void Heavy(Vector3 at, Vector3 v, float size) { if (Rubble.Count < 330) Rubble.Add(at, v, size, Stones[(int)(U() * 3.99f)] * R(0.75f, 1.1f), R(70, 110), Ground(at.X, at.Z), 0, 0, R(0.28f, 0.7f), true, R(1, 1.7f)); }
    void Shatter(Vector3 at, Vector3 v, float size, Color c)
    {
        float hard = Math.Clamp(-v.Y, 5, 22), g = Ground(at.X, at.Z); if (g < 0.02f) return;   // in the sea nothing lies on top
        for (int i = 2 + (int)(U() * 3); i > 0; i--) Rubble.Add(at + new Vector3(N(), 0.3f, N()) * 0.4f * size, new Vector3(v.X * 0.4f + N() * 0.32f * hard, R(0.12f, 0.38f) * hard, v.Z * 0.4f + N() * 0.32f * hard), R(0.22f, 0.5f) * size, c * R(0.8f, 1.15f), R(55, 95), g, 0, 0, R(0.4f, 1));
        for (int i = Many(4); i > 0; i--) Chunks.Add(at, new Vector3(N() * 0.5f * hard, R(0.2f, 0.6f) * hard, N() * 0.5f * hard), R(0.06f, 0.16f) * size, c, R(6, 10), g, 0, 0, 0.7f);
        Smoke(at, new Vector3(N(), 1.5f, N()), 0.7f * size, R(1.6f, 2.4f) * size, R(1.2f, 2.2f), Tan * R(0.8f, 1.05f), 0.55f, -0.2f, 0, Pic.Wisp /* a ball of its own for every slab looked like popcorn */, 0, 1.5f); if (size > 1.6f) Tremor?.Invoke(at, 0.08f);
    }

    // ---- dust on the ground ------------------------------------------------------------------------------------------
    struct Layer { public Decal D; public float Age, Life, Wait; } readonly Layer[] dusts = new Layer[10]; int nextDust;
    void MakeDust()
    {
        const int Px = 256; var a = Image.CreateEmpty(Px, Px, false, Image.Format.Rgba8); var f = new FastNoiseLite { Seed = 12, Frequency = 0.018f, FractalOctaves = 5 };
        for (int y = 0; y < Px; y++) for (int x = 0; x < Px; x++) { float u = (x - 127.5f) / 128, v = (y - 127.5f) / 128, r = MathF.Sqrt(u * u + v * v), n = f.GetNoise2D(x, y), k = Num.Clamp01((1 - r) * 1.7f + 0.6f * n) * Num.Clamp01((1 - r) * 5), l = 0.92f + 0.16f * f.GetNoise2D(3 * x + 700, 3 * y); a.SetPixel(x, y, new Color(0.60f * l, 0.545f * l, 0.48f * l, 0.78f * k)); }
        a.GenerateMipmaps(); var t = ImageTexture.CreateFromImage(a); for (int i = 0; i < dusts.Length; i++) { var d = new Decal { CullMask = ~Bodies & 0xfffff, TextureAlbedo = t, Visible = false, UpperFade = 0.6f, LowerFade = 0.2f, NormalFade = 0.35f /* thick on what lies flat, thin on walls */, AlbedoMix = 0, DistanceFadeEnabled = true, DistanceFadeBegin = 500, DistanceFadeLength = 200 }; AddChild(d); dusts[i].D = d; }
    }
    /// <summary>Within some seconds everything within r is pale; rain and wind take it away after a few minutes.</summary>
    void Dusty(Vector3 at, float r, float wait) { ref var q = ref dusts[nextDust++ % dusts.Length]; q.Age = 0; q.Wait = wait; q.Life = 180; q.D.Position = at + Vector3.Up * 3; q.D.Size = new Vector3(2 * r, 12, 2 * r); q.D.Rotation = new Vector3(0, U() * 6.28f, 0); q.D.AlbedoMix = 0; q.D.Visible = true; }
    void Settle(float dt) { for (int i = 0; i < dusts.Length; i++) { ref var q = ref dusts[i]; if (!q.D.Visible) continue; q.Age += dt; if (q.Age > q.Life) { q.D.Visible = false; continue; } q.D.AlbedoMix = (0.9f - 0.72f * MathF.Min(1, Wetness)) /* rain washes it off */ * Num.Smooth(q.Wait, q.Wait + 7, q.Age) * (1 - Num.Smooth(0.7f, 1, q.Age / q.Life)); } }

    /// <summary>Torn pipes and wires: some of the heap burns, and the stump of the house at the break, if it still stands.</summary>
    void Kindle(Fall f, Vector3 a, Vector3 b)
    {
        int n = 1 + (int)(U() * 2.4f); for (int i = 0; i < n; i++) { var along = (b - a).LengthSquared() > 1 ? (b - a).Normalized() : new Vector3(f.DirX, 0, f.DirZ); var p = a.Lerp(b, R(0.1f, 0.9f)) + new Vector3(-along.Z, 0, along.X) * (U() < 0.5f ? 1 : -1) * R(0.55f, 0.7f) * f.Wide; /* at the foot of the heap: inside it nobody sees them */ p.Y = Ground(p.X, p.Z) + 0.6f; if (p.Y > 0.8f) Fire(p, Math.Clamp(0.09f * f.Wide, 0.9f, 2.6f) * R(0.8f, 1.2f), R(35, 70)); }
        if (HouseAt(new Vector3(f.HingeX, f.HingeY - 1.5f, f.HingeZ), 2) is { } h && f.HingeY > f.Ground + 5) for (int i = 0; i < 2; i++) Seat(new Vector3(f.HingeX + N() * 0.3f * f.Wide, f.HingeY + 0.3f, f.HingeZ + N() * 0.3f * f.Wide), Math.Clamp(0.08f * f.Wide, 0.9f, 2.4f), R(30, 55), h.Id, 3);
    }
}
