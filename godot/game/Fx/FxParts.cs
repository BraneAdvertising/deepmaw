using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading.Tasks;
using Deepmaw.Core;
using Godot;
using Making;
using Mesh = Godot.Mesh;
using N3 = System.Numerics;

namespace Deepmaw;

/// <summary>What a noise is about; the stuff says how it sounds.</summary>
public enum Noise : byte { /* a thing gives way */ Breaks, /* a piece meets the ground */ Falls, /* a thing begins to build itself: the sound rises for 0.4 s and ends when it stands */ Made }

/// <summary>
/// A thing breaks (Break), and a thing builds itself (Build): both for any Thing, from its parts and what they are of. What the pieces look like is core/Make/Broken.cs, how they fall core/Motion/Tumble.cs, in which order parts come core/Make/Grow.cs; here is only the drawing: one mesh each time, its parts moved by Moved.cs.
/// And the light round a fire: warm ground and warm sides, no lamp. A game that wants the pieces as bodies takes Broken itself and calls Splinters for what flies.
/// </summary>
public partial class Fx
{
    /// <summary>What to make heard: what, of which stuff, where, how large (metres), how hard (0 to 1).</summary>
    public event Action<Noise, Stuff, Vector3, float, float> Noised;
    /// <summary>So many things lie in pieces at once; the oldest goes for a new one.</summary>
    public const int MostBroken = 10; const int MostBuilt = 12; const float Stays = 12;
    sealed class Wreck { public Node3D From; public Making.Thing Thing; public Transform3D Place; public Vector3 At; public float Force; public Broken Broken; public Tumble Tumble; public Shown.Raw Raw; public MeshInstance3D Node; public Moved.One Parts; public float Loud; public bool Still, Chips; }
    sealed class Rising { public MeshInstance3D Node; public Grow Grow; public Moved.One Parts; public float T; public Decal Light; public bool Landed; }
    readonly ConcurrentQueue<Wreck> broken = new(); readonly List<Wreck> wrecks = new(); readonly List<Rising> rising = new(); readonly Decal[] shines = new Decal[12];
    /// <summary>For pictures and tests.</summary>
    public int WrecksNow => wrecks.Count; public int RisingNow => rising.Count;

    void MakeParts() { Moved.Stock(Shown.Skin, MostBroken + 4); }

    // ---- breaking ---------------------------------------------------------------------------------------------------
    /// <summary>A thing breaks at a place (in the world) with a force from 0 to 1: glass bursts, wood splinters, metal is dented, stone crumbles, soft things are pressed flat. The node is hidden one or two pictures later, when its pieces are there; they lie for some seconds and sink away. newtons: how hard the blow is, if the game knows it.</summary>
    public void Break(Node3D node, Making.Thing t, Vector3 at, float force = 1, float newtons = 0)
    {
        var place = node.GlobalTransform; uint seed = rnd.Randi(); if (newtons <= 0) newtons = force * (110 * 9.8f * t.Weight + 5000); var own = To(place.AffineInverse() * at); var b = place.Basis; var m = new N3.Matrix4x4(b.X.X, b.X.Y, b.X.Z, 0, b.Y.X, b.Y.Y, b.Y.Z, 0, b.Z.X, b.Z.Y, b.Z.Z, 0, place.Origin.X, place.Origin.Y, place.Origin.Z, 1); float under = Ground(place.Origin.X, place.Origin.Z);
        Task.Run(() => { var q = new Broken(t, own, newtons, seed); broken.Enqueue(new Wreck { From = node, Thing = t, Place = place, At = at, Force = Num.Clamp01(force), Broken = q, Raw = q.Pieces.Count == 0 ? null : Shown.Plain(q.Whole(), 0.1f), Tumble = new Tumble(q, m, new N3.Vector3(at.X, at.Y, at.Z), Num.Clamp01(force), (_, _) => under, seed) }); });
    }
    /// <summary>What flies when a thing is broken: chips, shards, sparks and dust of each part near the blow, by what it is made of. The pieces themselves are Break, or the game's.</summary>
    public void Splinters(Making.Thing t, Transform3D place, Vector3 at, float force = 1, Broken how = null)
    {
        long c0 = Clock(); Tell(t, place, at, force, how); Part("noise", c0); var own = place.AffineInverse() * at; float size = MathF.Max(0.2f, t.Size.Length) * place.Basis.Scale.X, wide = 0.45f * MathF.Max(0.2f, t.Size.Length), sum = 0; var share = new float[t.Parts.Count]; for (int i = 0; i < share.Length; i++) { var p = t.Parts[i]; var c = p.Pose.Place(p.Middle); float d = new Vector3(c.X, c.Y, c.Z).DistanceTo(own) / wide; share[i] = MathF.Pow(p.Half.Length, 1.2f) / (1 + d * d); if (how != null) share[i] *= Num.Clamp01(1.4f * how.Felt[i] - 0.2f) * (Broken.Of(p.Stuff) == Gives.Bursts ? 3 : 1); sum += share[i]; }
        float all = Math.Clamp(26 + 26 * size, 26, 130) * (0.35f + 0.65f * Num.Clamp01(force)), fast = 1.9f * MathF.Pow(size, 0.25f) * (0.5f + force), unit = 0.028f * MathF.Pow(size, 0.55f); if (sum < 1e-6f) return; int clouds = Many(7);
        for (int i = 0; i < share.Length; i++)
        {
            var p = t.Parts[i]; float want = all * share[i] / sum * Amount; V Any() => p.Pose.Place(p.Middle + new V(N() * p.Half.X, N() * p.Half.Y, N() * p.Half.Z)); for (int n = (int)(want + U()); n > 0; n--) { var w = place * Of(Any()); var out_ = (w - at) * (1.3f / size) + new Vector3(N(), 0.5f + 0.7f * U(), N()); Shard(p, w, out_ * fast * R(0.4f, 1.3f), unit, Ground(w.X, w.Z)); }
            var g = Broken.Of(p.Stuff); if (g is Gives.Crumbles or Gives.Splinters) { float dust = clouds * share[i] / sum * (g == Gives.Crumbles ? 1.6f : 0.5f); var tone = Color.Color8((byte)(p.Colour >> 16), (byte)(p.Colour >> 8), (byte)p.Colour).SrgbToLinear().Lerp(Tan, 0.5f); for (int n = (int)(dust + U()); n > 0; n--) { var w = place * Of(Any()); Smoke(w, ((w - at) * 0.8f + new Vector3(N(), 0.5f * U(), N()) * 0.4f * size), 0.10f * size, R(0.24f, 0.44f) * size, R(0.8f, 1.8f), tone * R(0.9f, 1.15f), g == Gives.Crumbles ? 0.6f : 0.35f, -0.08f, 0, U() < 0.5f ? Pic.Billow : Pic.Wisp, 0, 1.9f); } }
        }
    }
    void Shard(Part p, Vector3 at, Vector3 v, float s, float g)
    {
        var c = Color.Color8((byte)(p.Colour >> 16), (byte)(p.Colour >> 8), (byte)p.Colour).SrgbToLinear(); if (p.Stuff.Name == "light") { Sparks.Add(at, v, R(0.3f, 0.9f), 0.2f * s, new Color(1, 0.9f, 0.6f), 7 * MathF.Max(Calm, 0.3f), 9.8f, 0.4f, g + 0.01f, 0.03f); return; } if (p.Stuff.Name == "water") { Sparks.Add(at, v, R(0.4f, 1), 0.3f * s, new Color(0.6f, 0.75f, 0.85f), 0.9f, 9.8f, 0.2f, g + 0.01f, 0.03f); return; }
        switch (Broken.Of(p.Stuff))
        {
            case Gives.Splinters: { var raw = new Color(0.42f, 0.27f, 0.13f); /* fresh wood under the paint */ Chunks.Add(at, v, s * R(0.3f, 0.8f), U() < 0.65f ? raw * R(0.7f, 1.2f) : c, R(5, 9), g, 0, 0, R(0.3f, 0.8f), false, R(3.5f, 9)); break; }
            case Gives.Bursts: { bool clear = p.Stuff.Rough < 0.1f && p.Stuff.Name != "wax"; if (clear && U() < 0.5f) Sparks.Add(at, v * 1.2f, R(0.8f, 1.8f), 0.35f * s, new Color(0.75f, 0.9f, 1), 2.2f, 9.8f, 0.3f, g + 0.01f, 0.012f, R(9, 22)); else Chunks.Add(at, v, s * R(0.4f, 1.3f), clear ? new Color(0.32f, 0.42f, 0.44f) : c * R(0.85f, 1.1f), R(6, 11), g, 0, clear ? 1 : 0, clear ? 0.08f : 0.2f, false, R(1, 2)); break; }
            case Gives.Dents: if (p.Stuff.Name != "plastic" && U() < 0.6f) Sparks.Add(at, v * 1.6f, R(0.25f, 0.8f), 0.12f * s + 0.003f, Ember, 9 * MathF.Max(Calm, 0.3f), 9.8f, 0.4f, g + 0.01f, 0.05f); else Chunks.Add(at, 0.8f * v, s * R(0.3f, 0.7f), c, R(6, 11), g, 0, p.Stuff.Name == "plastic" ? 0 : 1, 0.12f, false, R(1, 2.6f)); break;
            case Gives.Tears: Chunks.Add(at, v * 0.55f + Vector3.Up * 1.2f, s * R(0.6f, 1.5f), c * R(0.8f, 1.15f), R(5, 9), g, 0, 0, 0.05f, false, R(0.8f, 1.8f)); break;
            case Gives.Squashes: Chunks.Add(at, v * 0.6f, s * R(0.4f, 1.1f), c * R(0.85f, 1.1f), R(6, 11), g, 0, 0, R(0.35f, 0.7f)); break;
            default: Chunks.Add(at, v * 0.85f, s * R(0.5f, 1.6f), c * R(0.8f, 1.1f), R(6, 11), g, 0, 0, R(0.5f, 1)); break;
        }
    }
    int looks;
    void Fall(float dt)
    {
        looks++; Wreck fresh = null; long c0 = Clock(); Crush(dt); Part("trodden", c0);
        if (broken.TryDequeue(out var w))   // one in every picture
        {
            c0 = Clock();
            if (wrecks.Count >= MostBroken) Away(0); bool there = GodotObject.IsInstanceValid(w.From) && w.From.IsInsideTree(); Ailing ill = null; if (there) { foreach (var q in ailing) if (q.Node == w.From) ill = q; w.From.Visible = false; }
            if (w.Raw != null) { AddChild(w.Node = new MeshInstance3D { Mesh = Shown.Build(w.Raw, Shown.Skin), GlobalTransform = w.Place, Layers = 1 }); float far = 60 / MathF.Max(0.001f, w.Place.Basis.Scale.X); w.Parts = new Moved.One(w.Node, Math.Min(Moved.Most, w.Broken.Pieces.Count), new Aabb(Vector3.One * -far, Vector3.One * 2 * far)); w.Raw = null; wrecks.Add(w); if (ill != null) { var u = w.Tumble; float turn = w.Place.Basis.Scale.X; Inherit(ill, w.Node, w.Parts, w.Broken, (k, own) => { ref var b = ref u.Bodies[k]; return new Vector3(b.At.X, b.At.Y, b.At.Z) + new Basis(new Quaternion(b.Q.X, b.Q.Y, b.Q.Z, b.Q.W)) * ((own - Of(w.Broken.Pieces[k].Middle)) * turn); }); } } if (there) Clear(w.From);
            if (w.Node == null) Splinters(w.Thing, w.Place, w.At, w.Force, w.Broken); else { w.Chips = true; fresh = w; } Part("broken thing", c0);
        }
        for (int i = 0; i < wrecks.Count; i++) if (wrecks[i] is { Chips: true } c && c != fresh) { c.Chips = false; Splinters(c.Thing, c.Place, c.At, c.Force, c.Broken); break; }   /* one picture later, so that no picture has both */
        for (int i = wrecks.Count - 1; i >= 0; i--)
        {
            var q = wrecks[i]; var u = q.Tumble; u.Step(dt); if (u.Age > Stays) { q.Node.Position += Vector3.Down * (dt * 0.5f * MathF.Max(0.1f, q.Thing.Size.Y)); if (u.Age > Stays + 2) Away(i); continue; } if (q.Still) continue; q.Loud -= dt;
            var back = q.Place.AffineInverse(); var turn = q.Place.Basis.Scale.X; for (int k = 0; k < u.Bodies.Length && k < Moved.Most; k++)
            {
                ref var b = ref u.Bodies[k]; if (!b.Lies && (k & 3) == (looks & 3)) b.Floor = Ground(b.At.X, b.At.Z); var p = q.Broken.Pieces[k]; var basis = new Basis(new Quaternion(b.Q.X, b.Q.Y, b.Q.Z, b.Q.W)).Scaled(Vector3.One * turn); var to = new Transform3D(basis, new Vector3(b.At.X, b.At.Y, b.At.Z)) * new Transform3D(Basis.Identity, -Of(p.Middle)); Moved.Put(q.Parts.Rows, k, back * to);
                if (b.Struck > 0.8f) { var at = new Vector3(b.At.X, b.Floor + 0.02f, b.At.Z); float wide = b.Half.Length(); if (b.Struck > 1.6f && wide > 0.1f && U() < 0.6f) Smoke(at, new Vector3(N(), 0.3f, N()) * wide, 0.3f * wide, R(0.8f, 1.3f) * wide, R(0.6f, 1.2f), Tan, 0.3f, 0, 0, Pic.Wisp, 0, 2); if (b.Gives == Gives.Dents && b.Struck > 2) for (int n = Many(2); n > 0; n--) Sparks.Add(at, new Vector3(N(), U(), N()) * 1.6f, R(0.15f, 0.4f), 0.004f, Ember, 6 * MathF.Max(Calm, 0.3f), 9.8f, 0.4f, b.Floor + 0.01f, 0.04f); if (q.Loud <= 0) { q.Loud = 0.05f; Noised?.Invoke(Noise.Falls, p.Stuff, at, 2 * wide, Num.Clamp01(b.Struck / 6)); } }
            }
            q.Parts.Show(); q.Still = u.Rests;
        }
    }
    /// <summary>The noises of the blow: the loudest of each way of giving in, no more than three.</summary>
    void Tell(Making.Thing t, Transform3D place, Vector3 at, float force, Broken how)
    {
        if (Noised == null) return; float size = place.Basis.Scale.X, wide = 0.35f * MathF.Max(0.1f, t.Size.Length * size); Span<float> most = stackalloc float[6]; Span<int> who = stackalloc int[6]; for (int i = 0; i < t.Parts.Count; i++) { var p = t.Parts[i]; int g = (int)Broken.Of(p.Stuff); float d = how == null ? (place * Of(p.Pose.Place(p.Middle))).DistanceTo(at) / wide : 0, v = (how != null ? MathF.Min(1, how.Felt[i]) : 1 / (1 + d * d)) * p.Half.Length; if (v > most[g]) { most[g] = v; who[g] = i; } }
        for (int n = 0; n < 3; n++) { int b = -1; for (int g = 0; g < 6; g++) if (most[g] > 0 && (b < 0 || most[g] > most[b])) b = g; if (b < 0) break; var p = t.Parts[who[b]]; Noised(Noise.Breaks, p.Stuff, place * Of(p.Pose.Place(p.Middle)), 2 * p.Half.Length * size, Num.Clamp01(force)); most[b] = 0; }
    }
    readonly List<(Making.Thing Thing, Transform3D Place, Vector3 At, float Force, float Till, float Counts)> crushed = new();
    /// <summary>A small thing of the street was hit or trodden down: chips, dust and noise. Where a giant takes a hundred at once only the ones that fill the most of the picture get theirs, one in every picture.</summary>
    public void Crushed(Making.Thing t, Transform3D place, Vector3 at, float force) { float far = at.DistanceTo(lens), counts = t.Size.Length / MathF.Max(1, far) * ((at - lens).Dot(gaze) > 0 ? 1 : 0.1f); if (counts < 0.012f) return; crushed.Add((t, place, at, force, 0.12f, counts)); if (crushed.Count > 8) { int least = 0; for (int i = 1; i < crushed.Count; i++) if (crushed[i].Counts < crushed[least].Counts) least = i; crushed.RemoveAt(least); } }
    void Crush(float dt) { int best = -1; for (int i = crushed.Count - 1; i >= 0; i--) { var q = crushed[i]; q.Till -= dt; if (q.Till < 0) { crushed.RemoveAt(i); if (best > i) best--; else if (best == i) best = -1; continue; } crushed[i] = q; if (best < 0 || q.Counts > crushed[best].Counts) best = i; } if (best < 0) return; var o = crushed[best]; crushed.RemoveAt(best); Splinters(o.Thing, o.Place, o.At, o.Force); }
    void Away(int i) { var w = wrecks[i]; wrecks.RemoveAt(i); w.Parts.End(); w.Node.QueueFree(); }
    /// <summary>No pieces any more, at once.</summary>
    public void Sweep() { for (int i = wrecks.Count - 1; i >= 0; i--) Away(i); }

    // ---- making -----------------------------------------------------------------------------------------------------
    /// <summary>A thing builds itself before one's eyes in 0.4 s: its parts swirl up out of the ground and shoot into their places, in the order in which it holds together; then the whole settles. Call it in the picture in which the node is added. Its mesh must know its parts (CUSTOM2.r), as those of Shown do.</summary>
    public void Build(MeshInstance3D node, Making.Thing t, float seconds = 0.4f)
    {
        if (rising.Count >= MostBuilt) Ready(0); float far = t.Size.Length; var low = Of(t.Low); var r = new Rising { Node = node, Grow = new Grow(t, seconds), Parts = new Moved.One(node, Math.Min(Moved.Most, t.Parts.Count), new Aabb(low - Vector3.One * 0.5f * far, Of(t.Size) + Vector3.One * far)) }; foreach (var d in shines) if (!d.Visible) { r.Light = d; d.Visible = true; d.EmissionEnergy = 0; break; } rising.Add(r); Pose(r); if (Noised != null) { Part most = t.Parts[0]; foreach (var p in t.Parts) if (p.Weight > most.Weight) most = p; Noised(Noise.Made, most.Stuff, node.GlobalTransform * Of(t.Balance), t.Size.Length * node.GlobalBasis.Scale.X, 0.5f); }
    }
    void Pose(Rising r)
    {
        var g = r.Grow; int n = Math.Min(Moved.Most, g.Thing.Parts.Count); float low = g.Thing.Low.Y, high = g.Settles(r.T), wide = 1 / MathF.Sqrt(high); var whole = new Transform3D(Basis.FromScale(new Vector3(wide, high, wide)), new Vector3(0, low * (1 - high), 0));
        for (int i = 0; i < n; i++) { var (s, turn, h, v) = g.Now(i, r.T); var b = new Basis(Vector3.Up, turn).Scaled(Vector3.One * s); var o = new Transform3D(b, Of(h) - b * Of(h) + Of(v)); Moved.Put(r.Parts.Rows, i, high == 1 ? o : whole * o); } r.Parts.Show();
    }
    void Ready(int i) { var r = rising[i]; rising.RemoveAt(i); r.Parts.End(); if (r.Light != null) r.Light.Visible = false; }
    void Rise(float dt)
    {
        for (int i = rising.Count - 1; i >= 0; i--)
        {
            var r = rising[i]; if (!GodotObject.IsInstanceValid(r.Node) || !r.Node.IsInsideTree()) { Ready(i); continue; } float before = r.T; r.T += dt; var t = r.Grow.Thing; var place = r.Node.GlobalTransform; float size = t.Size.Length * place.Basis.Scale.X, q = MathF.Sqrt(size), chance = MathF.Min(1, 14f / t.Parts.Count);
            var foot = place * new Vector3((t.Low.X + t.High.X) / 2, t.Low.Y, (t.Low.Z + t.High.Z) / 2); float ring = (0.5f * MathF.Max(t.Size.X, t.Size.Z) + 0.16f * t.Size.Length) * place.Basis.Scale.X, u = Num.Clamp01(r.T / r.Grow.Lasts), bright = Calm < 1 ? 0.5f : 1;
            if (r.Light is { } l) { l.Position = foot; l.Size = new Vector3(3.6f * ring, MathF.Max(0.5f, ring), 3.6f * ring); l.EmissionEnergy = (0.9f - 0.45f * Night) * bright * Num.Smooth(0, 0.35f, u) * (1 - Num.Smooth(r.Grow.Lasts, r.Grow.Whole, r.T)); }
            if (u < 1) for (int n = Many(5 + 3 * MathF.Min(3, q)); n > 0; n--) { float a = U() * 6.28f, d = ring * (1.1f - 0.6f * u) * R(0.8f, 1.15f), fast = (1.5f + 3 * u) * q; Sparks.Add(foot + new Vector3(MathF.Sin(a) * d, R(0, 0.25f + 0.75f * u) * t.Size.Y * place.Basis.Scale.X, MathF.Cos(a) * d), new Vector3(MathF.Cos(a) * fast, R(0.5f, 1.6f) * fast, -MathF.Sin(a) * fast), R(0.12f, 0.3f), 0.004f * q, new Color(1, 0.74f, 0.36f), 6 * MathF.Max(Calm, 0.3f), -1, 1, -1e9f, 0.05f); }   // they go round with the parts
            if (r.T > 0 && before <= 0) for (int n = Many(7); n > 0; n--) { float a = U() * 6.28f; var d = new Vector3(MathF.Cos(a), 0, MathF.Sin(a)); Smoke(foot + d * ring, d * 0.3f * q + Vector3.Up * 0.5f * q, 0.05f * size, R(0.12f, 0.2f) * size, R(0.4f, 0.8f), Tan * 1.1f, 0.35f, -0.1f, 0, Pic.Wisp, 0, 2); }   // the ground opens
            for (int k = 0; k < t.Parts.Count; k++) { float s = r.Grow.Starts[k] + r.Grow.Flies[k]; if (s < before || s >= r.T || U() > chance) continue; var p = t.Parts[k]; var at = place * Of(p.Parent >= 0 ? p.Joint.At : p.Pose.Place(p.Middle)); for (int n = Many(3); n > 0; n--) Sparks.Add(at, new Vector3(N(), 0.3f + U(), N()) * 0.9f * q, R(0.15f, 0.4f), 0.004f * q, new Color(1, 0.8f, 0.45f), 5 * MathF.Max(Calm, 0.3f), 3, 1.5f, -1e9f, 0.03f); }
            if (!r.Landed && r.T >= r.Grow.Lasts) { r.Landed = true; for (int n = Many(6); n > 0; n--) { float a = U() * 6.28f; var d = new Vector3(MathF.Cos(a), 0, MathF.Sin(a)); Smoke(foot + d * 0.6f * ring, d * 1.1f * q + Vector3.Up * 0.1f, 0.05f * size, R(0.12f, 0.2f) * size, R(0.5f, 0.9f), Tan * 1.2f, 0.28f, 0, 0, Pic.Wisp, 0, 2); } }
            if (r.T < r.Grow.Whole) Pose(r); else Ready(i);
        }
    }

    // ---- the light round a fire -------------------------------------------------------------------------------------
    void MakeShine()
    {
        const int S = 64; var img = Image.CreateEmpty(S, S, false, Image.Format.Rgba8); for (int y = 0; y < S; y++) for (int x = 0; x < S; x++) { float u = (x + 0.5f) / S * 2 - 1, w = (y + 0.5f) / S * 2 - 1, r2 = u * u + w * w, k = Num.Clamp01(1 - r2) * (1 / (1 + 7 * r2)); k *= Num.Clamp01(1 - r2); img.SetPixel(x, y, new Color(k, 0.58f * k, 0.26f * k, 1)); }
        img.GenerateMipmaps(); var tex = ImageTexture.CreateFromImage(img); for (int i = 0; i < shines.Length; i++) AddChild(shines[i] = Glow()); for (int i = 0; i < hearths.Length; i++) AddChild(hearths[i] = Glow()); Decal Glow() => new() { TextureEmission = tex, AlbedoMix = 0, CullMask = ~Bodies & 0xfffff, Visible = false, UpperFade = 0.3f, LowerFade = 0.3f, NormalFade = 0.25f };
    }
    /// <summary>How bright its fire is and where its heart is, now and then; the warm patch on the ground and the warm sides follow slowly, so that nothing flashes.</summary>
    void Warm(Ailing b, int i, Transform3D place, float scale, float size, float dt)
    {
        if (b.Aim[0] <= 0 && b.Blaze < 0.01f) { if (b.Blaze > 0) { b.Blaze = 0; b.Coat.SetShaderParameter(Names.Of("blaze"), Vector4.Zero); Dark_(b); } return; }
        float want = 0; var mid = Vector3.Zero; var home = b.Moves ? place.AffineInverse() : default; if (b.Aim[0] > 0) { float t = b.Age[0]; for (int k = i & 1; k < b.Spots.Length; k += 2) { float f = Burning(b.Spots[k], t) * b.Spots[k].Flame; if (f <= 0) continue; want += f; mid += (b.Live != null && b.Moves ? home * b.Live(k) : b.Spots[k].At) * f; } if (want > 0) { mid /= want; b.Heart = b.Blaze < 0.02f ? mid : b.Heart.Lerp(mid, 1 - MathF.Exp(-2 * dt)); } want = Num.Clamp01(5 * want / b.Spots.Length) * b.Much[0]; }
        b.Blaze = Num.Damp(b.Blaze, want, 2.5f, dt); float time = b.Age[0] + i * 1.7f, live = 1 + (Calm < 1 ? 0 : 0.10f * MathF.Sin(time * 7.1f) + 0.07f * MathF.Sin(time * 11.7f)); b.Coat.SetShaderParameter(Names.Of("blaze"), new Vector4(b.Heart.X, b.Heart.Y + 0.12f * b.Size, b.Heart.Z, 0.55f * b.Blaze * live));
        if (b.Shine == null) foreach (var d in shines) if (!d.Visible) { b.Shine = d; d.Visible = true; break; } if (b.Shine is not { } s) return; var at = place * b.Heart; float g = Ground(at.X, at.Z), high = MathF.Max(0, at.Y - g), r = 0.95f * size + 0.4f * scale; s.Position = new Vector3(at.X, g, at.Z); s.Size = new Vector3(2 * r, MathF.Max(0.5f, 0.5f * r), 2 * r); s.EmissionEnergy = (0.36f - 0.12f * Night) * b.Blaze * live / (1 + high / r);
    }
    void Dark_(Ailing b) { if (b.Shine != null) { b.Shine.Visible = false; b.Shine = null; } }
}
