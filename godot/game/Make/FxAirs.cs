using System;
using Deepmaw.Core;
using Godot;
using Making;

namespace Deepmaw;

/// <summary>What one sees of an adjective (core/Things/Aura.cs): round the thing that has it, and on the monster that has caught it. One look for each quality, out of the smoke, sparks and rings that are there.</summary>
public partial class Fx
{
    static readonly Color Bile = new(0.30f, 0.62f, 0.05f), Slime = new(0.36f, 1, 0.06f), Frost = new(0.72f, 0.90f, 1), Rose = new(1, 0.35f, 0.55f), Spell = new(0.72f, 0.40f, 1), Brown = new(0.34f, 0.30f, 0.10f), Ghosts = new(0.62f, 0.85f, 0.95f);
    /// <summary>mid, half: a box round it; r: how large it is, in metres; call it in every picture.</summary>
    public void Airs(Airy all, Vector3 mid, Vector3 half, float dt, float much = 1)
    {
        if (all == 0 || mid.DistanceSquaredTo(lens) > 90 * 90) return; float s = Math.Clamp(half.Length(), 0.25f, 5), q = MathF.Sqrt(s), g = Ground(mid.X, mid.Z); var c = Vector3.Zero; bool P(float often) => U() < often * much * dt * (0.4f + 0.6f * Room); Vector3 At(float y0 = -1, float y1 = 1) { float a = U() * 6.28f; return mid + new Vector3(MathF.Cos(a) * half.X * 1.05f, R(y0, y1) * half.Y, MathF.Sin(a) * half.Z * 1.05f); } Vector3 Out(Vector3 p) { var o = p - mid; o.Y = 0; return o.LengthSquared() < 1e-5f ? Vector3.Right : o.Normalized(); }
        void Mist(Color k, float a, float often, float rise, float big = 1, Pic pic = Pic.Wisp) { if (P(often)) { var p = At(-0.9f, 0.6f); Smoke(p, Out(p) * 0.25f * q + Vector3.Up * rise * q, 0.35f * s * big, R(0.7f, 1.15f) * s * big, R(1.4f, 2.6f), k, a, 0.05f, 0, pic, 0, 0.7f); } }
        void Drip(Color k, float often, float glow) { if (P(often)) { var p = At(-0.6f, 0.7f); Sparks.Add(p, new Vector3(N() * 0.2f, -0.1f, N() * 0.2f), R(0.6f, 1.2f), R(0.018f, 0.034f) * q, k, 0.45f * glow, 9.8f, 0.1f, g + 0.01f, 0.03f); } }
        void Motes(Color k, float often, float up, float glow, float glint = 0, float w = 0.014f) { if (P(often)) { var p = At(); Sparks.Add(p + Out(p) * 0.15f * s, new Vector3(N() * 0.4f, up * R(0.6f, 1.4f), N() * 0.4f) * q, R(0.7f, 1.6f), w * q, k, glow * MathF.Max(0.35f, Calm), -0.1f, 0.8f, -1e9f, 0.03f, glint); } }
        void Rings(Color k, float often, float far, float heat) { if (P(often)) Puffs.Add(new Puff { X = mid.X, Y = mid.Y, Z = mid.Z, Life = 0.8f, S0 = 0.35f * s, S1 = 0.4f * far * s, Heat = 0.45f * heat, Pic = Pic.Ring, FadeOut = 0.3f, Soft = 0.5f * s, R = k.R, G = k.G, B = k.B }); }
        foreach (var a in Aura.Each(all)) switch (a)
        {
            case Airy.Venom: Mist(Bile, 0.34f, 9, 0.18f); Drip(Slime, 16, 1.6f); Motes(Slime, 4, 0.5f, 2.2f, 0, 0.022f); break;
            case Airy.Cold: Mist(Frost, 0.26f, 7, -0.12f); Motes(Frost, 14, -0.35f, 2, 7); break;
            case Airy.Heat: Mist(White * 0.8f, 0.14f, 5, 0.9f); Motes(Ember, 10, 1.3f, 6); break;
            case Airy.Spark: if (P(2.5f)) { var p = At(); Leap(p, p + new Vector3(N(), N(), N()) * 0.6f * s, 0.8f); } break;
            case Airy.Glue: Drip(new Color(0.75f, 0.52f, 0.12f), 7, 0.5f); break;
            case Airy.Oil: Drip(new Color(0.55f, 0.65f, 0.75f), 7, 0.9f); break;
            case Airy.Magnet: if (P(26)) { var p = At(); var o = (p - mid).Normalized(); Sparks.Add(mid + o * 2.2f * s, -o * 1.9f * s, 0.7f, 0.018f * q, U() < 0.5f ? new Color(1, 0.25f, 0.2f) : new Color(0.3f, 0.5f, 1), 3, 0, 0, -1e9f, 0.07f); } Rings(new Color(0.5f, 0.6f, 1), 1, 1.8f, 0.10f); break;
            case Airy.Blast: Motes(Ember, 26, 1.8f, 9); if (P(1.6f)) Flash(mid + Vector3.Up * half.Y, 0.8f * s, 0.16f, 1.1f, Pic.Star); break;
            case Airy.Ghost: Mist(Ghosts, 0.22f, 8, 0.25f, 1.2f); Motes(Ghosts, 4, 0.5f, 2.4f); break;
            case Airy.Anger: if (P(5)) { var p = mid + Vector3.Up * half.Y; Smoke(p, new Vector3(N(), 1.4f, N()) * 0.7f * q, 0.16f * s, 0.45f * s, 0.7f, new Color(0.75f, 0.16f, 0.08f), 0.4f, 0.4f, 0, Pic.Billow, 0, 1); } break;
            case Airy.Fear: if (P(12)) { var p = mid + new Vector3(N() * half.X, half.Y, N() * half.Z); Sparks.Add(p, new Vector3(N() * 1.6f, 1.6f, N() * 1.6f) * q, 0.6f, 0.02f * q, new Color(0.6f, 0.85f, 1), 1.8f, 9.8f, 0.1f, g + 0.01f, 0.03f); } break;
            case Airy.Weight: if (P(1.2f)) Ring(new Vector3(mid.X, g, mid.Z), 0.7f * s, 1.4f * q, 0.25f * s, Tan, 7, 0.35f, 0.8f); break;
            case Airy.Float: Motes(Pale, 9, 1.1f, 2.4f); break;
            case Airy.Bounce: Rings(new Color(1, 0.8f, 0.3f), 1.6f, 1.7f, 0.12f); break;
            case Airy.Dust: Mist(Tan * 0.8f, 0.28f, 5, 0.06f, 0.9f, Pic.Billow); break;
            case Airy.Riches: Motes(Gold, 12, 0.3f, 7, 6, 0.018f); break;
            case Airy.Noise: Rings(Pale, 2.4f, 2.4f, 0.16f); break;
            case Airy.Hush: Mist(new Color(0.25f, 0.27f, 0.36f), 0.3f, 6, -0.05f, 1.1f); break;
            case Airy.Sleep: if (P(2.2f)) Puffs.Add(new Puff { X = mid.X, Y = mid.Y + half.Y, Z = mid.Z, Vx = 0.25f * q, Vy = 0.55f * q, Life = 2, S0 = 0.12f * s, S1 = 0.4f * s, Heat = 0.5f, Pic = Pic.Ring, FadeOut = 0.4f, Soft = s, R = 0.6f, G = 0.75f, B = 1 }); break;
            case Airy.Love: Motes(Rose, 9, 0.8f, 3.2f, 0, 0.026f); break;
            case Airy.Tears: Drip(new Color(0.45f, 0.68f, 1), 16, 1.4f); if (P(3)) Smoke(mid + Vector3.Up * (half.Y + 0.35f * s), new Vector3(N(), 0, N()) * 0.1f, 0.5f * s, 0.7f * s, 1.6f, new Color(0.35f, 0.38f, 0.45f), 0.35f, 0, 0, Pic.Billow, 0, 1); break;
            case Airy.Magic: { float t = Time.GetTicksMsec() * 0.001f; if (P(26)) { float w = 2.6f * t + (U() < 0.5f ? 0 : MathF.PI); var p = mid + new Vector3(MathF.Cos(w) * (half.X + 0.25f * s), MathF.Sin(1.7f * t) * half.Y, MathF.Sin(w) * (half.Z + 0.25f * s)); Sparks.Add(p, new Vector3(N(), N(), N()) * 0.25f, 1, 0.02f * q, Spell, 6 * MathF.Max(0.35f, Calm), 0.3f, 0.6f, -1e9f, 0.02f, 4); } break; }
            case Airy.Stink: Mist(Brown, 0.30f, 6, 0.35f); if (P(10)) { var p = At(-0.2f, 1.2f); Sparks.Add(p, new Vector3(N(), N(), N()) * 1.6f, 0.5f, 0.011f * q, new Color(0.02f, 0.02f, 0.02f), 0.3f, 0, 0.5f, -1e9f, 0.01f); } break;
            case Airy.Haste: if (P(14)) { var p = At(); Sparks.Add(p, new Vector3(N() * 0.2f, 0, -5) * q, 0.3f, 0.010f * q, Pale, 2.6f, 0, 0.4f, -1e9f, 0.16f); } break;
            case Airy.Drag: Mist(new Color(0.42f, 0.36f, 0.55f), 0.25f, 5, -0.10f, 1.1f); break;
            case Airy.Might: Rings(new Color(1, 0.6f, 0.2f), 1.1f, 1.6f, 0.14f); Motes(Gold, 4, 1.4f, 4); break;
            case Airy.Frail: if (P(3)) Chunks.Add(At(), new Vector3(N(), 0.3f, N()) * 0.5f, R(0.02f, 0.05f) * s, Tan, 2, g); break;
            case Airy.Wet: Drip(new Color(0.65f, 0.82f, 0.95f), 24, 1.5f); break;
            case Airy.Dread: Mist(Dread * 0.5f, 0.32f, 7, 0.10f, 1.1f); break;
            case Airy.Luck: Motes(Leafy, 12, 0.7f, 5, 5, 0.018f); break;
            case Airy.Laugh: Motes(Color.FromHsv(U(), 0.75f, 1).SrgbToLinear(), 14, 1.2f, 3, 0, 0.024f); break;
            case Airy.Hunger: Drip(new Color(0.85f, 0.9f, 0.95f), 6, 1); Motes(new Color(1, 0.6f, 0.3f), 5, 0.8f, 2.4f); break;
        }
    }
    static readonly Airy[] Caught = { Airy.Venom, Airy.Cold, Airy.Sleep, Airy.Drag, Airy.Weight, Airy.Magic, Airy.Tears, Airy.Fear, Airy.Frail, Airy.Wet, Airy.Dust, Airy.Magnet }; readonly System.Collections.Generic.Dictionary<KaijuView, (Airy Of, StandardMaterial3D Coat)> dyed = new();
    /// <summary>The monster that has caught it: a cloud and drops of the same round it, and over its skin the green of a poison or the blue of a frost.</summary>
    public void Caught_(Core.Modes.Maker maker, float dt)
    {
        foreach (var v in KaijuView.Live)
        {
            if (v.Of == null) continue; Airy now = 0, dye = 0; foreach (var a in Caught) if (maker.Caught_(v.Of.Id, a)) { now |= a; if (dye == 0 && a is Airy.Venom or Airy.Cold or Airy.Magic) dye = a; } var m = v.Of; float h = 0.5f * Core.Growth.ModelHeight * m.R; if (now != 0) Airs(now, new Vector3(m.X, m.Y + h, m.Z), new Vector3(0.7f * m.R, h, 0.7f * m.R), dt, 1.5f);
            dyed.TryGetValue(v, out var had); if (had.Of == dye) continue; if (had.Coat != null) Over(v, had.Coat, null); if (dye == 0) { dyed.Remove(v); continue; } var c = dye == Airy.Venom ? new Color(0.20f, 0.62f, 0.02f, 0.42f) : dye == Airy.Cold ? new Color(0.55f, 0.80f, 1, 0.42f) : new Color(0.5f, 0.2f, 0.9f, 0.3f); var coat = new StandardMaterial3D { AlbedoColor = c, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, Roughness = 0.35f, RenderPriority = 1 }; Over(v, null, coat); dyed[v] = (dye, coat);
        }
    }
    static void Over(Node n, Material was, Material to) { if (n is GeometryInstance3D g && g.MaterialOverlay == was) g.MaterialOverlay = to; foreach (var k in n.GetChildren()) Over(k, was, to); }
}
