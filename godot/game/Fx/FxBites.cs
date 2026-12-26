using System;
using Deepmaw.Core;
using Deepmaw.Core.Combat;
using Godot;

namespace Deepmaw;

/// <summary>
/// The bite, as the one who bites sees it: from behind, with its own head in the way. So everything flies where that eye can see it: out to both sides of the head and up over it, along the pull.
/// Three moments. The teeth meet (Meet); a piece comes away from something too large for one mouthful (Torn off: Nibble); the head shakes with something in the jaws and throws off drops to the side it swings to (Shakes).
/// What comes loose from a rival at the end of a bite is in Fx.Hits, what is crushed small in the mouth in Fx.Crumbs; the marks that stay on a body are in the hide (KaijuView.Marks).
/// </summary>
public partial class Fx
{
    readonly byte[] gripped = new byte[64]; readonly Vector3[] maws = new Vector3[64], swung = new Vector3[64]; readonly float[] shook = new float[64];
    /// <summary>For pictures and tests: how many times teeth met, how many pieces came away.</summary>
    public int Bitten { get; private set; } public int TornOff { get; private set; }
    static Vector3? MouthOf(Monster m) { foreach (var v in KaijuView.Live) if (v.Of == m && v.Mover is { Scale: > 0 } mv) { var p = mv.MouthAt; return new Vector3(p.X, p.Y, p.Z); } return null; }
    /// <summary>Out of the mouth as it is seen from behind the biter: mostly aside, some up, a little back over its shoulder.</summary>
    Vector3 Aside(Vector3 ahead, float back, float up) { var side = new Vector3(ahead.Z, 0, -ahead.X); float s = U() < 0.5f ? -1 : 1; return (side * s * R(0.45f, 1.2f) - ahead * back * U() + Vector3.Up * up * R(0.2f, 1.1f) + new Vector3(N(), N(), N()) * 0.2f).Normalized(); }
    /// <summary>The contact itself: a short light between the teeth, and hard short lines that leave it at right angles to the look. r: size of the mouth's owner.</summary>
    void Meet(Vector3 at, Vector3 ahead, float r, float k, Color tint)
    {
        Bitten++; Flash(at, (0.35f + 0.6f * k) * r, 0.09f, 0.5f + 0.4f * k); Flash(at, 0.2f * r, 0.06f, 3); float t = 0.12f + 0.025f * MathF.Sqrt(r);
        for (int i = Many(9 + 9 * k); i > 0; i--) { var d = Aside(ahead, 0.1f, 0.9f); Sparks.Add(at + d * 0.5f * r, d * R(0.9f, 1.8f) * r / t * 0.8f, t * R(0.8f, 1.4f), 0.022f * r, tint, 5 * MathF.Max(0.3f, Calm), 0, 2, -1e9f, 0.045f); }
        for (int i = Many(10 + 12 * k); i > 0; i--) { var d = Aside(ahead, 0.6f, 1.2f); Sparks.Add(at + d * 0.4f * r, d * R(2, 5.5f) * MathF.Sqrt(r) + Vector3.Up * 2 * MathF.Sqrt(r), R(0.5f, 1) * MathF.Sqrt(MathF.Max(1, r)) * 0.7f, R(0.012f, 0.028f) * r, new Color(0.75f, 0.84f, 0.86f), 1.4f, 9.8f, 0.35f, Ground(at.X, at.Z) + 0.03f, 0.04f, R(6, 14)); }   // spit
    }
    readonly System.Collections.Generic.List<(SimEvent E, float Wait)> nips = new();
    /// <summary>The rules have taken a mouthful: the head goes down on it, and when the teeth meet the rest follows.</summary>
    void Nips(SimEvent e, World w)
    {
        if ((uint)e.Actor >= (uint)w.Monsters.Count || nips.Count > 12) return; float wait = 0; foreach (var v in KaijuView.Live) if (v.Of == w.Monsters[e.Actor] && v.Mover is { Scale: > 0 } mv) wait = mv.Snap(new System.Numerics.Vector3(e.X, e.Y + 0.6f * MathF.Min(e.Size, 2), e.Z)); nips.Add((e, wait));
    }
    /// <summary>A mouthful out of a car, a bus, a person, a tree: it comes away towards the jaws and past the head.</summary>
    void Piece(SimEvent e, World w)
    {
        if (e.Actor < 0 || e.Actor >= w.Monsters.Count || (uint)e.Target >= (uint)w.Food.Count) return; var m = w.Monsters[e.Actor]; var kind = (FoodKind)w.Food.Kind[e.Target]; float r = m.R; var there = new Vector3(e.X, e.Y, e.Z); if (there.DistanceTo(lens) > 60 + 40 * r) return;
        var ahead = new Vector3(MathF.Sin(m.Yaw), 0, MathF.Cos(m.Yaw)); var mouth = MouthOf(m) ?? Maw(m, 1, m.Yaw, 0); float high = kind == FoodKind.Person ? 1.2f : kind == FoodKind.Tree ? 1.6f * e.Size : 0.9f + 0.12f * e.Size; var at = new Vector3(Num.Lerp(there.X, mouth.X, 0.5f), there.Y + high, Num.Lerp(there.Z, mouth.Z, 0.5f)); { var off = at - there; off.Y = 0; float most = MathF.Max(0.3f, e.Size); if (off.Length() > most) { off *= most / off.Length(); at.X = there.X + off.X; at.Z = there.Z + off.Z; } } TornOff++; Tugs.Add(e.Target, (at - mouth with { Y = at.Y }) is var d0 && d0.LengthSquared() > 0.01f ? -d0.Normalized() : -ahead, MathF.Min(1, 0.85f * r / MathF.Max(0.3f, e.Size)), e.Size, m);
        bool metal = kind is FoodKind.Car or FoodKind.Truck or FoodKind.Tank or FoodKind.Boat or FoodKind.Police or FoodKind.Lamp, flesh = kind is FoodKind.Person or FoodKind.Animal or FoodKind.Fish; float s = Math.Clamp(0.6f * e.Size, 0.3f * r, 0.8f * r), q = MathF.Sqrt(MathF.Max(0.5f, s)), g = Ground(at.X, at.Z); Meet(at, ahead, MathF.Max(0.45f * r, 0.8f * s), 0, metal ? Ember : new Color(1, 0.93f, 0.8f));
        /* thrown as far as the biter is wide and as high as it is tall: nearer in, its own back hides all of it */ Vector3 Pull(float wild) { var d = Aside(ahead, 0.7f, 0.2f); return new Vector3(d.X, 0, d.Z) * wild * R(1.6f, 4.4f) * MathF.Sqrt(r) + Vector3.Up * MathF.Sqrt(19.6f * R(0.5f, 2.3f) * r); } Vector3 Rim(Vector3 v) => at + new Vector3(v.X, 0, v.Z).Normalized() * 0.45f * r + Vector3.Up * R(0, 0.5f) * r;
        if (metal)
        {
            for (int i = Many(30); i > 0; i--) { var v = Pull(1.4f); Sparks.Add(Rim(v), v, R(0.5f, 1.2f), R(0.022f, 0.05f) * q, Ember, 9, 9.8f, 0.35f, g + 0.02f, 0.045f); }
            for (int i = Many(19); i > 0; i--) { var v = Pull(1); Chunks.Add(Rim(v), v, (i < 3 ? R(0.7f, 0.95f) : i < 8 ? R(0.35f, 0.6f) : R(0.12f, 0.28f)) * s, i % 3 == 0 ? new Color(0.62f, 0.63f, 0.64f) : new Color(0.34f, 0.35f, 0.37f) * R(0.6f, 1.6f), R(5, 9), g, 0, 1, R(0.08f, 0.2f), false, R(1, 2.2f)); }   // torn sheet
            for (int i = Many(22); i > 0; i--) { var v = Pull(1.2f) * 0.85f; Sparks.Add(Rim(v), v, R(0.8f, 1.6f), R(0.022f, 0.05f) * q, new Color(0.7f, 0.88f, 0.95f), 2, 9.8f, 0.3f, g + 0.01f, 0.012f, R(9, 22)); }   // glass
            for (int i = 0; i < 3; i++) { var v = Pull(1) * 0.3f; Smoke(Rim(v), v, 0.35f * s, R(0.9f, 1.4f) * s, R(0.8f, 1.2f), Grey * 1.4f, 0.5f, 0.3f, 0, Pic.Wisp, 0, 2); }
        }
        else if (flesh)
        {
            if (Ui.UiSettings.Gore) for (int i = 0; i < 2; i++) { var v = Pull(1); Spray(Rim(v), v, MathF.Max(1.1f, 0.6f * r), Core.Body.Blood.Red); }
            for (int i = Many(8); i > 0; i--) { var v = Pull(0.9f) * 0.8f; Chunks.Add(Rim(v), v, R(0.12f, 0.26f) * MathF.Max(0.7f, s), new Color(0.24f, 0.24f, 0.30f) * R(0.6f, 1.8f), R(2, 4), g, 0, 0, 0.12f); }   // cloth
        }
        else { bool wood = kind is FoodKind.Tree or FoodKind.Bench; for (int i = Many(14); i > 0; i--) { var v = Pull(1); Chunks.Add(Rim(v), v, R(0.07f, 0.2f) * s, (wood ? new Color(0.42f, 0.27f, 0.13f) : new Color(0.40f, 0.37f, 0.33f)) * R(0.6f, 1.2f), R(3, 6), g, 0, 0, wood ? 0.3f : 0.9f, false, wood ? R(2, 6) : 1); } Smoke(at, Pull(0.5f) * 0.3f, 0.3f * s, s, 1, Tan, 0.4f, 0, 0, Pic.Wisp, 0, 2); }
    }
    /// <summary>All of this is made ready while the game loads: the first bite of a match took six thousandths of a second.</summary>
    void MakeBites()
    {
        Tugs.Add(-1, Vector3.Right, 1, 1, null); Tugs.Step(0.01f, MouthOf); var a = new float[16]; Surfaces.Put(a, 0, 0, 1, 0, 0, 0); Tugs.Pull(-1, a); Tugs.Step(9, MouthOf); nips.Add((default, 1)); nips.Clear(); { var t = new Topple(); for (int i = 0; i < 9; i++) t.Glass.Add((9 - i, default, Vector3.Zero)); t.Glass.Sort((x, y) => x.When.CompareTo(y.When)); _ = Basis.Identity.Slerp(new Basis(Vector3.Up, 1), 0.5f); }
        foreach (var f in typeof(Fx).GetMethods(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.DeclaredOnly)) if (!f.ContainsGenericParameters && f.GetMethodBody() != null && (f.Name is "Meet" or "Nips" or "Piece" or "Jaws" or "MouthOf" or "Aside" or "Spray" or "Splatter" or "Torn" or "Leftover" or "Sink" or "KeepPits" or "Show" or "Upheave" or "StandSlabs" or "Slash" or "Erupt" or "Stomped" or "Bursts" or "Crack" or "Essence" or "Quaked" or "Ring" or "Moving" or "Hits" || f.Name.Contains("<Piece>"))) System.Runtime.CompilerServices.RuntimeHelpers.PrepareMethod(f.MethodHandle);
    }
    /// <summary>The end of a bite: it comes away with the head, one way, in strings and rags. way: from the biter to the bitten.</summary>
    void Torn(Vector3 at, Vector3 way, float r, float k, bool metal, in Core.Body.Blood blood)
    {
        float q = MathF.Sqrt(r), g = Ground(at.X, at.Z); var side = new Vector3(way.Z, 0, -way.X) * (U() < 0.5f ? -1 : 1); var pull = (-way * 0.55f + side * 0.6f + Vector3.Up * 0.75f).Normalized();
        for (int i = Many(16 + 16 * k); i > 0; i--)
        {
            float u = U(); var v = (pull * R(0.7f, 1.4f) + new Vector3(N(), N(), N()) * 0.28f) * (2 + 4.5f * u) * q; var p = at + pull * u * 0.5f * r;
            if (metal) { if (i % 3 == 0) Chunks.Add(p, v, R(0.05f, 0.20f) * r, new Color(0.36f, 0.37f, 0.38f) * R(0.5f, 1.5f), R(4, 7), g, 0, 1, R(0.08f, 0.25f), false, R(1, 2.5f)); else Sparks.Add(p, v * 1.4f, R(0.4f, 1), 0.024f * q, Ember, 9, 9.8f, 0.3f, g + 0.02f, 0.05f); }
            else if (Ui.UiSettings.Gore) Chunks.Add(p, v, R(0.02f, i % 5 == 0 ? 0.12f : 0.06f) * r, Tone(blood.Drop) * R(0.5f, 0.9f), R(2, 4), g, 0, 0.5f, R(0.3f, 0.8f), false, R(1, 4)); else Chunks.Add(p, v, R(0.02f, 0.06f) * r, Tan * 0.4f, R(2, 4), g);
        }
        for (int i = 0; i < 3; i++) Smoke(at + pull * 0.2f * i * r, pull * R(1.5f, 3) * q, 0.12f * r, R(0.35f, 0.55f) * r, 0.5f + 0.1f * q, metal ? Grey : Ui.UiSettings.Gore ? Tone(blood.Mist) : Tan * 0.6f, 0.5f, -2, 0, Pic.Wisp, 0, 2);
    }
    /// <summary>It has gone down: what did not falls from the corner of the mouth, a wheel, a shoe, a branch.</summary>
    public void Leftover(Monster who, Vector3 at, float r, FoodKind kind)
    {
        var ahead = new Vector3(MathF.Sin(who.Yaw), 0, MathF.Cos(who.Yaw)); float g = Ground(at.X, at.Z), q = MathF.Sqrt(r); bool car = kind is FoodKind.Car or FoodKind.Truck or FoodKind.Tank or FoodKind.Police;
        if (car) Chunks.Add(at, (Aside(ahead, 0.2f, 0.4f) * 0.8f + Vector3.Up * 0.5f) * q, 0.42f, new Color(0.03f, 0.03f, 0.032f), 9, g, 0, 0, 0.35f); var tint = car ? new Color(0.4f, 0.41f, 0.43f) : kind == FoodKind.Tree ? new Color(0.17f, 0.27f, 0.09f) : new Color(0.24f, 0.24f, 0.30f);
        for (int i = Many(9); i > 0; i--) Chunks.Add(at + new Vector3(N(), 0, N()) * 0.12f * r, (Aside(ahead, 0.3f, 0.3f) * R(0.3f, 1) + Vector3.Up * R(-0.2f, 0.5f)) * q, R(0.02f, 0.055f) * r, tint * R(0.6f, 1.5f), R(3, 6), g, 0, car ? 1 : 0, R(0.15f, 0.8f));
    }
    /// <summary>Every step: whose jaws have just closed on a rival, and who shakes one.</summary>
    void Jaws(World w, Brawl b, float dt)
    {
        for (int i = nips.Count - 1; i >= 0; i--) { var (e, wait) = nips[i]; if (wait > 0) { nips[i] = (e, wait - dt); continue; } nips.RemoveAt(i); Piece(e, w); } Tugs.Step(dt, MouthOf);
        foreach (var m in w.Monsters)
        {
            int id = m.Id & 63; if (b[m.Id] is not { } f) continue; bool holds = m.Alive && f.Phase == Phase.Hold && !f.Torn && f.Attack is Attack.Chomp or Attack.Quick or Attack.Throw or Attack.Seize && f.Victim >= 0; if (!holds) { gripped[id] = 0; continue; } if (MathF.Abs(m.X - lens.X) + MathF.Abs(m.Z - lens.Z) > 60 + 60 * m.R || MouthOf(m) is not { } at) continue;
            var o = w.Monsters[f.Victim]; float r = m.R; var ahead = new Vector3(MathF.Sin(m.Yaw), 0, MathF.Cos(m.Yaw)); var blood = Core.Body.Blood.Of(o.Species); bool metal = o.Species == Species.Ferrox;
            if (gripped[id] == 0)
            {
                gripped[id] = 1; maws[id] = at; swung[id] = default; shook[id] = 0; Meet(at, ahead, r, 1, metal ? Ember : Hue(m.Species).Lerp(Colors.White, 0.6f)); if (Ui.UiSettings.Gore) for (int i = 0; i < 2; i++) Spray(at, Aside(ahead, 0.3f, 0.7f), 0.55f * MathF.Min(r, 1.3f * o.R), blood);
                if (metal) for (int i = Many(20); i > 0; i--) Sparks.Add(at, Aside(ahead, 0.5f, 1) * R(3, 8) * MathF.Sqrt(r), R(0.3f, 0.8f), 0.02f * MathF.Sqrt(r), Ember, 9, 9.8f, 0.3f, Ground(at.X, at.Z), 0.045f); continue;
            }
            var v = (at - maws[id]) / dt; maws[id] = at; var was = swung[id]; swung[id] = was.Lerp(v, 0.4f); shook[id] -= dt; float fast = swung[id].Length(); if (shook[id] > 0 || fast < 0.45f * MathF.Sqrt(r)) continue; shook[id] = 0.05f / MathF.Max(0.4f, Amount);
            var way = swung[id] / fast; float k = Num.Clamp01(fast / (2.5f * MathF.Sqrt(r))), g = Ground(at.X, at.Z);   /* what hangs in the jaws lets go at the end of each swing */
            for (int i = Many(3 + 5 * k); i > 0; i--) { var d = (way * R(0.6f, 1.3f) + Aside(ahead, 0.4f, 0.8f) * 0.7f) * R(1.4f, 3.6f) * MathF.Sqrt(r); if (metal) Sparks.Add(at, d * 1.4f, R(0.3f, 0.7f), 0.016f * MathF.Sqrt(r), Ember, 8, 9.8f, 0.3f, g, 0.04f); else if (Ui.UiSettings.Gore) Chunks.Add(at + d.Normalized() * 0.25f * r, d, R(0.012f, 0.045f) * r, Tone(blood.Drop), R(1.5f, 3), g, 0, 0.6f, R(0.5f, 1)); }
            for (int i = Many(2 + 3 * k); i > 0; i--) { var d = way * R(0.6f, 1.2f) + Aside(ahead, 0.4f, 0.9f) * 0.6f; Sparks.Add(at + d * 0.2f * r, d * R(1.5f, 4) * MathF.Sqrt(r), R(0.4f, 0.8f), R(0.010f, 0.022f) * r, new Color(0.75f, 0.84f, 0.86f), 1.3f, 9.8f, 0.35f, g + 0.03f, 0.04f, R(6, 14)); }
        }
    }
}

/// <summary>What gives way between teeth: a car is lifted at the bitten end, wrung and dropped again. Only drawn; the rules know nothing of it (CrowdView asks).</summary>
public static class Tugs
{
    const float Long = 0.62f; struct Tug { public float T, K, Size, Side; public Vector3 Way; public Monster By; public Vector3? Mouth; } static readonly System.Collections.Generic.Dictionary<int, Tug> now = new(); static readonly System.Collections.Generic.List<int> keys = new(); public static bool Any => now.Count > 0;
    public static void Add(int food, Vector3 way, float k, float size, Monster by) { if (now.Count < 16) now[food] = new Tug { Way = way, K = k, Size = size, By = by, Side = Clear(by) }; }
    static float Clear(Monster by) { foreach (var v in KaijuView.Live) if (v.Of == by && v.Mover is { } mv) return mv.Free; return 1; }
    public static void Step(float dt, Func<Monster, Vector3?> mouth) { if (now.Count == 0) return; keys.Clear(); keys.AddRange(now.Keys); foreach (int k in keys) { var q = now[k]; q.T += dt; if (q.T > Long) { now.Remove(k); continue; } if (q.By != null) q.Mouth = mouth(q.By); now[k] = q; } }
    /// <summary>Moves the first twelve numbers (three rows of a transform) of a thing that is pulled at. A car goes up at the bitten end and round to the side, out from behind the biter; something small hangs from the jaws, beside the head, and is shaken.</summary>
    public static void Pull(int food, float[] a)
    {
        if (!now.TryGetValue(food, out var q)) return; float t = q.T, on = Num.Smooth(0, 0.13f, t) * (1 - Num.Smooth(0.40f, 0.54f, t)), drop = t > 0.54f ? 0.05f * MathF.Sin((t - 0.54f) / (Long - 0.54f) * MathF.PI) : 0, shake = on * MathF.Sin(t * 36);
        var m = new Transform3D(new Basis(new Vector3(a[0], a[4], a[8]), new Vector3(a[1], a[5], a[9]), new Vector3(a[2], a[6], a[10])), new Vector3(a[3], a[7], a[11])); float yaw = q.By?.Yaw ?? 0; var left = new Vector3(MathF.Cos(yaw), 0, -MathF.Sin(yaw)) * q.Side;
        if (q.By != null && q.Mouth is { } mouth && q.Size < 1.25f * q.By.R)   /* it holds it crosswise, above its shoulder, on the side one can see */
        {
            float r = q.By.R, small = 1 - Num.Smooth(0.3f, 0.7f, q.Size / r); var beside = mouth + left * (0.62f + 0.35f * q.Size / r + 0.06f * shake) * r + Vector3.Up * (Num.Lerp(0.15f, 0.55f, small) * r - (small > 0.5f ? 0.8f : 0.3f)); var flat = m.Basis.Column2 with { Y = 0 }; float turn = flat.LengthSquared() > 1e-6f ? flat.SignedAngleTo(left, Vector3.Up) : 0; if (turn > MathF.PI / 2) turn -= MathF.PI; else if (turn < -MathF.PI / 2) turn += MathF.PI;
            var ahead = new Vector3(MathF.Sin(yaw), 0, MathF.Cos(yaw)); m = new Transform3D(new Basis(ahead, (0.22f * q.Side + 0.22f * shake) * on) * new Basis(Vector3.Up, turn * on) * m.Basis, m.Origin.Lerp(beside, on) + Vector3.Up * drop * r);
        }
        else
        { var axis = q.Way.Cross(Vector3.Up).Normalized(); float lift = q.K * (0.62f * on + 0.05f * shake + drop); var far = m.Origin - q.Way * 0.8f * q.Size; var spin = new Basis(axis, lift) * new Basis(Vector3.Up, q.K * (0.55f * on * MathF.Sign(axis.Dot(left) + 1e-4f) + 0.08f * shake)); m = new Transform3D(spin * m.Basis, far + spin * (m.Origin - far) + (q.Way * 0.08f * q.Size + left * 0.75f * q.Size) * q.K * on); }
        a[0] = m.Basis.X.X; a[4] = m.Basis.X.Y; a[8] = m.Basis.X.Z; a[1] = m.Basis.Y.X; a[5] = m.Basis.Y.Y; a[9] = m.Basis.Y.Z; a[2] = m.Basis.Z.X; a[6] = m.Basis.Z.Y; a[10] = m.Basis.Z.Z; a[3] = m.Origin.X; a[7] = m.Origin.Y; a[11] = m.Origin.Z;
    }
}
