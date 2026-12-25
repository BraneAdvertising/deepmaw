using System;
using System.Collections.Generic;

namespace Deepmaw.Core;

/// <summary>The houses of the towns on the far islands (core/Scale/Isles.cs), at the end of Town.Buildings and with the same rules as those of the first town: walls, rooms, rubble.
/// A block of such a town is one mouthful for whoever is big enough for all of it, and a group of houses for everybody smaller. Once a room of a block is broken, only its rooms can be eaten.
/// The list follows from the seed alone, so numbers and places are the same on every computer.</summary>
public sealed partial class Town
{
    /// <summary>One block of a far town: its houses are Buildings[First .. First + Count - 1]. Food: the block as one mouthful, -1 where the sea is only a view.</summary>
    public struct FarBlock { public float X, Z, Half; public int First, Count, Food, Isle; public FarState State; public float Since; }
    public enum FarState : byte { Whole, Broken, Swallowed }
    readonly record struct FarIsle(float X, float Z, float R, int First, int Count);
    public FarBlock[] FarBlocks = Array.Empty<FarBlock>(); FarIsle[] farIsles = Array.Empty<FarIsle>(); float farFrom = float.MaxValue; readonly List<int> farOpen = new(); Food farFood;
    int here = -1;
    /// <summary>Houses with a smaller number stand on the first island.</summary>
    public int Here => here < 0 ? Buildings.Count : here;

    /// <summary>Called once by Isles, when its islands have their shapes and blocks.</summary>
    internal void FarTowns(Isles isles, Food food, uint seed)
    {
        if (here >= 0) return; here = Buildings.Count; farFood = food; var blocks = new List<FarBlock>(); var lands = new List<FarIsle>();
        for (int i = 0; i < isles.All.Count; i++)
        {
            var o = isles.All[i]; if (o.Blocks.Count == 0) continue; int from = blocks.Count; float reach = 0;
            for (int k = 0; k < o.Blocks.Count; k++) { var b = o.Blocks[k]; int first = Buildings.Count; Fill(isles, b, new Rng(seed ^ (uint)(i * 7919 + k * 104729 + 77))); float h = MathF.Max(b.W, b.D) / 2 + 1; blocks.Add(new FarBlock { X = b.X, Z = b.Z, Half = h, First = first, Count = Buildings.Count - first, Food = b.Food, Isle = i }); reach = MathF.Max(reach, Dist(b.X - o.X, b.Z - o.Z) + 1.5f * h); }
            if (o.Plan is { } plan) for (int k = 0; k < plan.N; k++) for (int c = 0; c < plan.N; c++) if (plan.At(c, k) == FarPlan.Square)
            {   // a monument in the middle of a square
                float x = o.X + c * FarPlan.Pitch - o.R0, z = o.Z + k * FarPlan.Pitch - o.R0; var m = Kind.Of(Kind.Shape("monument")); blocks.Add(new FarBlock { X = x, Z = z, Half = m.W / 2 + 1, First = Buildings.Count, Count = 1, Food = isles.Open ? food.Add(Isles.BlockKind, x, isles.HeightAt(x, z), z, 0, 20, 0.05f) : -1, Isle = i });
                Buildings.Add(new Building { X = x, Z = z, Y = isles.HeightAt(x, z) - 0.4f, W = m.W, D = m.D, H = m.H, Shape = Kind.Shape("monument"), Skin = m.Skins[0], Seed = 0.4f });
            }
            if (o.Plan is { Port: true } p)
            {   // the harbour is a block of its own
                var g = new Rng(seed ^ (uint)(i * 6151 + 5)); int first = Buildings.Count; float hx = o.X + p.YardX, hz = o.Z + p.YardZ, far = 0; foreach (var (name, x, z, turn, y) in p.Harbour)
                {
                    int shape = Kind.Shape(name, turn); var k = Kind.Of(shape); float wx = o.X + x, wz = o.Z + z, at = y; if (float.IsNaN(at)) { at = 1e9f; for (int c = 0; c < 4; c++) at = MathF.Min(at, isles.HeightAt(wx + ((c & 1) == 0 ? -k.W : k.W) / 2, wz + ((c & 2) == 0 ? -k.D : k.D) / 2)); if (at < 0.4f) continue; }
                    Buildings.Add(new Building { X = wx, Z = wz, Y = at, W = k.W, D = k.D, H = k.H, Shape = shape, Skin = k.Skins[g.Int(k.Skins.Length)], Seed = Math.Clamp(g.Next(), 0.001f, 0.999f) }); far = MathF.Max(far, MathF.Max(MathF.Abs(wx - hx) + k.W / 2, MathF.Abs(wz - hz) + k.D / 2));
                }
                blocks.Add(new FarBlock { X = hx, Z = hz, Half = far + 1, First = first, Count = Buildings.Count - first, Food = isles.Open ? food.Add(Isles.BlockKind, hx, MathF.Max(1, isles.HeightAt(hx, hz)), hz, 0, 24, 0.3f) : -1, Isle = i }); reach = MathF.Max(reach, Dist(hx - o.X, hz - o.Z) + 1.5f * far);
            }
            lands.Add(new(o.X, o.Z, reach, from, blocks.Count - from)); farFrom = MathF.Min(farFrom, Dist(o.X, o.Z) - reach);
        }
        FarBlocks = blocks.ToArray(); farIsles = lands.ToArray();
    }
    static float Dist(float x, float z) => MathF.Sqrt(x * x + z * z);

    /// <summary>Low blocks: two rows back to back. Middling: a high house at one corner, lower ones beside it. High: a tower with low houses at its foot.</summary>
    void Fill(Isles isles, in Block b, Rng g)
    {
        float x0 = b.X - b.W / 2, z0 = b.Z - b.D / 2, T = b.Tall; var q = b;
        if (T < 36) for (int side = 0; side < 2; side++) { float x = 0; while (x < b.W - 4) { float w = g.Range(12, 21); if (b.W - x - w < 9) w = b.W - x; float d = b.D / 2 * g.Range(0.72f, 0.98f), h = T * g.Range(0.5f, 1); Put(x, side == 0 ? 0 : b.D - d, w, d, h, side == 1); x += w; } }
        else if (T < 85) { float w = b.W * g.Range(0.46f, 0.56f), d = b.D * g.Range(0.46f, 0.54f); int c = g.Int(4); for (int k = 0; k < 4; k++) { bool r = (k & 1) != 0, f = (k & 2) != 0; Put(r ? w : 0, f ? d : 0, (r ? b.W - w : w) - 0.4f, (f ? b.D - d : d) - 0.4f, k == c ? T : MathF.Max(9, T * g.Range(0.3f, 0.66f)), f); } }
        else { float s = Math.Clamp(T * 0.19f, 20, 28), low = g.Range(0.42f, 0.5f) * (b.W - s); Put(low, (b.D - s) / 2, s, s, T, true); if (low > 6) Put(0, 0, low - 0.6f, b.D * g.Range(0.6f, 0.95f), g.Range(12, 34), false); float x1 = low + s + 0.6f; if (b.W - x1 > 6) Put(x1, b.D * 0.2f, b.W - x1, b.D * 0.78f, g.Range(12, 34), true); }
        void Put(float x, float z, float w, float d, float h, bool front)
        {
            int floors = Math.Max(2, (int)(h / 3.5f)); h = floors * 3.5f + 0.7f; float cx = x0 + x + w / 2, cz = z0 + z + d / 2, y = 1e9f; for (int c = 0; c < 4; c++) y = MathF.Min(y, isles.HeightAt(cx + ((c & 1) == 0 ? -w : w) / 2, cz + ((c & 2) == 0 ? -d : d) / 2)); y = MathF.Max(y, q.Y - 6) - 0.3f;
            int shape = h > 60 ? (g.Chance(0.5f) ? 1 : 4) : h > 26 ? (g.Chance(0.7f) ? 0 : 1) : h < 14 ? 3 : 0, skin = shape == 3 ? 10 + g.Int(6) : h > 34 ? g.Int(10) : g.Chance(0.3f) ? g.Int(3) : 10 + g.Int(6);
            var n = new Building { X = cx, Z = cz, Y = y, W = w, D = d, H = h, Shape = shape, Skin = skin, Seed = Math.Clamp(g.Next(), 0.001f, 0.999f) }; int pick = -1; float sum = 0;
            if (T < 60 && g.Chance(0.55f)) for (int k = 0; k < Kind.All.Length; k++) { var o = Kind.All[k]; if (o.Alone || w / o.W is < 0.86f or > 1.16f || d / o.D is < 0.86f or > 1.16f || h / o.H is < 0.7f or > 1.4f) continue; sum += 1; if (g.Next() * sum < 1) pick = k; }
            if (pick >= 0) { var o = Kind.All[pick]; n.H = o.H; n.Shape = Kind.First + 4 * pick + (front ? 0 : 2); n.Skin = o.Skins[g.Int(o.Skins.Length)]; } Buildings.Add(n);
        }
    }

    /// <summary>Those of the far houses that may touch this circle.</summary>
    int NearFar(float x, float z, float r, Span<int> found, int n)
    {
        if (n == found.Length || Dist(x, z) + r < farFrom) return n; foreach (var o in farIsles)
        {
            float reach = o.R + r; if (MathF.Abs(x - o.X) > reach || MathF.Abs(z - o.Z) > reach) continue;
            for (int k = o.First, e = o.First + o.Count; k < e; k++)
            {
                ref var b = ref FarBlocks[k]; if (b.State == FarState.Swallowed || MathF.Abs(x - b.X) > b.Half + r || MathF.Abs(z - b.Z) > b.Half + r) continue;
                for (int i = b.First; i < b.First + b.Count; i++) { var h = Buildings[i]; if (h.Down > 0 || MathF.Abs(x - h.X) > h.W / 2 + r || MathF.Abs(z - h.Z) > h.D / 2 + r) continue; found[n++] = i; if (n == found.Length) return n; }
            }
        }
        return n;
    }
    /// <summary>Is this house part of a block that a mouth of this size takes as a whole?</summary>
    /// <summary>Its block fits into the jaws, whole or not: what still stands of a broken one stops nobody of that size. It did, and beside a whole block nobody bites (IHouses.Whole): so a giant stood between the two for good.</summary>
    public bool Passes(int house, float mostFood) { if (house < Here) return false; ref var b = ref FarBlocks[BlockOf(house)]; return b.Food >= 0 && farFood.Size[b.Food] <= 0.97f * mostFood; }
    public bool Mouthful(int house, float mostFood) { if (house < Here) return false; ref var b = ref FarBlocks[BlockOf(house)]; return b.State == FarState.Whole && b.Food >= 0 && (!farFood.Alive[b.Food] /* eaten in this very step, its houses go in the next */ || farFood.Size[b.Food] <= 0.97f * mostFood); }
    /// <summary>Does a block stand here that this monster swallows whole? Then its jaws do not tear at the houses there.</summary>
    bool IHouses.Whole(Monster m, float x, float z, float r)
    {
        if (Dist(x, z) + r < farFrom) return false; foreach (var o in farIsles) { if (MathF.Abs(x - o.X) > o.R + r || MathF.Abs(z - o.Z) > o.R + r) continue; for (int k = o.First, e = o.First + o.Count; k < e; k++) { ref var b = ref FarBlocks[k]; if (MathF.Abs(x - b.X) <= b.Half + r && MathF.Abs(z - b.Z) <= b.Half + r && b.Count > 0 && Mouthful(b.First, m.MaxFood)) return true; } } return false;
    }
    int BlockOf(int house) { int lo = 0, hi = FarBlocks.Length - 1; while (lo < hi) { int m = (lo + hi + 1) / 2; if (FarBlocks[m].First <= house) lo = m; else hi = m - 1; } return lo; }

    /// <summary>Every step, from Isles: a broken block is no mouthful any more; a swallowed one takes its houses along. Follows: an online guest, whose food is the host's word; that word may come before the blow that broke the house.</summary>
    internal void FarStep(float now, bool follows)
    {
        for (int i = farOpen.Count - 1; i >= 0; i--)
        {
            int id = farOpen[i]; farOpen.RemoveAt(i); if (!Opened.ContainsKey(id)) continue; ref var b = ref FarBlocks[BlockOf(id)]; if (b.State == FarState.Broken) continue;
            if (b.State == FarState.Swallowed) for (int k = b.First; k < b.First + b.Count; k++) if (!Opened.ContainsKey(k)) Fell(k, 0); b.State = FarState.Broken; if (!follows && b.Food >= 0) farFood.Remove(b.Food);
        }
        for (int k = 0; k < FarBlocks.Length; k++)
        {
            ref var b = ref FarBlocks[k]; if (b.State != FarState.Whole || b.Food < 0) continue; if (farFood.Alive[b.Food]) { b.Since = 0; continue; }
            if (b.Since == 0) b.Since = MathF.Max(now, 0.001f); if (follows && now - b.Since < 3) continue; b.State = FarState.Swallowed; for (int i = b.First; i < b.First + b.Count; i++) Fell(i, MathF.Max(0.001f, now));
        }
    }
    void Fell(int i, float when) { var h = Buildings[i]; h.Down = when; Buildings[i] = h; }
    /// <summary>The first island is swallowed: its houses are nobody's food and in nobody's way any more. Those on other islands stay.</summary>
    internal void HomeSunk(float now) { World?.Breaking?.Mounds.Sink(-1); for (int i = 0; i < Here; i++) if (Buildings[i].Down <= 0) Fell(i, MathF.Max(0.001f, now)); }
    /// <summary>The island is swallowed: nothing of its town stands any more, ruins included.</summary>
    internal void FarSunk(int isle, float now)
    {
        World?.Breaking?.Mounds.Sink(isle);
        for (int k = 0; k < FarBlocks.Length; k++) { ref var b = ref FarBlocks[k]; if (b.Isle != isle) continue; if (b.Food >= 0) farFood.Remove(b.Food); b.State = FarState.Swallowed; for (int i = b.First; i < b.First + b.Count; i++) { if (Opened.TryGetValue(i, out var h)) for (int c = 0; c < h.Cells.Length; c++) h.Take(c); Fell(i, MathF.Max(0.001f, now)); } }
    }
}
