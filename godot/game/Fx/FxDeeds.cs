using System;
using Deepmaw.Core;
using Godot;
using Making;

namespace Deepmaw;

/// <summary>What one sees when a thing does what words told it to (core/Things/Deeds.cs): one look for each verb, in the element and the colours of its object. Never for a word or a phrase: "breathes fire", "breathes ice" and "breathes bubbles" are one line here.</summary>
public partial class Fx
{
    enum Kind : byte { Air, Fire, Cold, Current, Wet, Stuff }
    static Kind KindOf(Making.Thing t, bool fire, bool current, string name) => fire ? Kind.Fire : current ? Kind.Current : t == null ? Kind.Air : Heaviest(t).Stuff.Name switch { "ice" or "snow" => Kind.Cold, "water" => Kind.Wet, _ => Kind.Stuff };
    static Part Heaviest(Making.Thing t) { var b = t.Parts[0]; foreach (var p in t.Parts) if (p.Weight > b.Weight) b = p; return b; }
    /// <summary>A little of an element at a place, on its way.</summary>
    void Breath(Kind k, Vector3 at, Vector3 v, float s, Color c, float wait = 0)
    {
        float q = MathF.Sqrt(s), g = Ground(at.X, at.Z); switch (k)
        {
            case Kind.Fire: Puffs.Add(new Puff { X = at.X, Y = at.Y, Z = at.Z, Vx = v.X, Vy = v.Y, Vz = v.Z, Age = -wait, Life = R(0.35f, 0.6f), S0 = 0.12f * s, S1 = R(0.45f, 0.8f) * s, Turn = U() * 6.28f, Spin = N(), R = 0.10f, G = 0.08f, B = 0.06f, A = 0.25f, Heat = R(1.2f, 2), Lit = 10, Pic = U() < 0.65f ? Pic.Lick : Pic.Rough, FadeIn = 0.03f, FadeOut = 0.35f, Start = U() * 64, Rate = 30, Drag = 1.6f, Lift = 1.6f, Soft = 0.3f * s }); if (U() < 0.7f) Sparks.Add(at, v * R(0.8f, 1.4f) + new Vector3(N(), N(), N()) * q, R(0.4f, 1), 0.012f * q, Ember, 8, 2, 0.8f, g + 0.01f, 0.03f); break;
            case Kind.Cold: Smoke(at, v, 0.10f * s, R(0.4f, 0.75f) * s, R(0.6f, 1.1f), new Color(0.72f, 0.88f, 1), 0.28f, -0.5f, 0, Pic.Wisp, wait, 1.6f); Sparks.Add(at, v * R(0.7f, 1.2f) + new Vector3(N(), N(), N()) * 0.7f * q, R(0.5f, 1.2f), 0.012f * q, new Color(0.75f, 0.92f, 1), 2.4f, 3, 0.8f, g + 0.01f, 0.012f, R(5, 14)); break;
            case Kind.Current: { var to = at + v * R(0.12f, 0.3f) + new Vector3(N(), N(), N()) * 0.35f * s; Leap(at, to, 0.6f); break; }
            case Kind.Wet: for (int i = Many(2); i > 0; i--) Sparks.Add(at, v * R(0.7f, 1.2f) + new Vector3(N(), U(), N()) * 0.8f * q, R(0.5f, 1), R(0.012f, 0.025f) * q, new Color(0.65f, 0.80f, 0.92f), 1.6f, 9.8f, 0.2f, g + 0.01f, 0.035f); if (U() < 0.4f) Smoke(at, v * 0.8f, 0.12f * s, R(0.35f, 0.6f) * s, R(0.4f, 0.8f), White, 0.3f, -1, 0, Pic.Wisp, 0, 1.5f); break;
            case Kind.Stuff: Chunks.Add(at, v * R(0.7f, 1.2f) + new Vector3(N(), U(), N()) * 1.1f * q, R(0.04f, 0.10f) * s, c * R(0.8f, 1.2f), R(2, 4), g, 0, 0, R(0.5f, 1)); break;
            default: Smoke(at, v, 0.12f * s, R(0.4f, 0.7f) * s, R(0.3f, 0.6f), White, 0.07f, 0, 0, Pic.Wisp, wait, 1.2f); Sparks.Add(at + new Vector3(N(), N(), N()) * 0.3f * s, v * 1.4f, R(0.15f, 0.35f), 0.005f * q, White, 0.9f, 0, 0.5f, -1e9f, 0.12f); break;
        }
    }
    /// <summary>A ring of light that runs outwards, standing or lying.</summary>
    void Wave(Vector3 at, float r, Color c, float power, float life, int n, bool flat = true) { float q = U() * 6.28f; for (int i = Many(n); i > 0; i--) { float a = q + i * Num.Tau / n; var d = flat ? new Vector3(MathF.Cos(a), 0, MathF.Sin(a)) : new Vector3(MathF.Cos(a), MathF.Sin(a), 0); Sparks.Add(at + d * 0.15f * r, d * r / life, life, 0.02f * MathF.Sqrt(r), c, power * MathF.Max(0.3f, Calm), 0, 0.4f, -1e9f, 0.05f); } }
    static readonly Color Gold = new(1, 0.78f, 0.35f), Leafy = new(0.45f, 1, 0.5f), Pale = new(0.85f, 0.92f, 1), Dread = new(0.42f, 0.16f, 0.62f);
    /// <summary>by: who does it (what: the object of its words, or null), size: about how large the doer is, in metres.</summary>
    public void Deed(in Done o, Making.Thing what, bool fire, bool current, float size)
    {
        var at = Of(o.At); var by = Of(o.By.Centre); var way = Of(o.Way); way = way.LengthSquared() < 1e-6f ? Vector3.Up : way.Normalized(); float s = Math.Clamp(size, 0.3f, 6), q = MathF.Sqrt(s), g = Ground(by.X, by.Z), much = Math.Clamp(o.Deed.Much <= 0 ? 1 : o.Deed.Much, 0.3f, 2); var k = KindOf(what, fire, current, o.Deed.Object); var paint = Pale; if (what != null) { uint u = Heaviest(what).Colour; paint = Color.Color8((byte)(u >> 16), (byte)(u >> 8), (byte)u).SrgbToLinear(); } var side = way.Cross(Vector3.Up); side = side.LengthSquared() < 1e-4f ? Vector3.Right : side.Normalized(); var top = side.Cross(way);
        switch (o.Deed.Verb)
        {
            case Verb.Blow: for (int n = Many((k == Kind.Current ? 3 : 13) * much), i = n; i > 0; i--) { float a = U() * 6.28f, e = 0.22f * U(); var d = (way + (side * MathF.Cos(a) + top * MathF.Sin(a)) * e).Normalized(); Breath(k, by + way * 0.45f * s, d * R(5, 8) * q, (0.7f + 0.6f * U()) * s, paint, 0.25f * i / n); } if (k == Kind.Fire) Light(by + way * 1.5f * s, 7 * s, new Color(1, 0.6f, 0.25f), 3, 0.3f); break;   // a quarter of a second of it, then the next
            case Verb.Shine: Puffs.Add(new Puff { X = by.X, Y = by.Y, Z = by.Z, Life = 1.1f, S0 = 1.1f * s, S1 = 1.4f * s, Heat = 0.45f * much * Calm, Pic = Pic.Glow, FadeIn = 0.25f, FadeOut = 0.4f, Soft = s, R = 1, G = 1, B = 1 }); for (int i = Many(12); i > 0; i--) { var d = new Vector3(N(), N(), N()).Normalized(); Sparks.Add(by + d * R(0.5f, 0.9f) * s, d * R(0.5f, 1.2f) * q, R(0.5f, 1), 0.02f * q, Gold, 6 * MathF.Max(0.3f, Calm), 0, 1, -1e9f, 0.09f); } break;
            case Verb.Sound: for (int i = 0; i < 3; i++) Puffs.Add(new Puff { X = by.X, Y = by.Y, Z = by.Z, Age = -0.16f * i, Life = 0.6f, S0 = 0.3f * s, S1 = (1.9f - 0.3f * i) * s * much, Heat = 0.35f, Pic = Pic.Ring, FadeOut = 0.25f, Soft = 0.5f * s, R = 1, G = 1, B = 1 }); break;
            case Verb.Pour or Verb.Drop or Verb.Give: for (int i = Many(10); i > 0; i--) Breath(k == Kind.Air ? Kind.Wet : k, at + new Vector3(N(), 0, N()) * 0.3f * s, new Vector3(N() * 1.2f, R(1, 2.6f), N() * 1.2f) * q, 0.7f * s, paint); break;
            case Verb.Heal or Verb.Feed: { var c = o.Deed.Verb == Verb.Heal ? Leafy : Gold; for (int i = Many(16); i > 0; i--) { float a = U() * 6.28f, r = R(0.4f, 1.1f) * s; Sparks.Add(at + new Vector3(MathF.Cos(a) * r, R(-0.5f, 0.6f) * s, MathF.Sin(a) * r), new Vector3(-MathF.Sin(a), R(1, 2), MathF.Cos(a)) * 0.8f * q, R(0.7f, 1.5f), 0.018f * q, c, 5, -0.4f, 0.5f, -1e9f, 0.03f); } break; }
            case Verb.Vanish: for (int i = Many(9); i > 0; i--) Smoke(by + new Vector3(N(), N(), N()) * 0.4f * s, new Vector3(N(), 0.4f + U(), N()) * 0.8f * q, 0.3f * s, R(0.7f, 1.2f) * s, R(0.8f, 1.6f), White * 0.9f, 0.6f, 0.2f, 0, Pic.Billow, 0, 1.6f); for (int i = Many(24); i > 0; i--) { var d = new Vector3(N(), N(), N()).Normalized(); Sparks.Add(by + d * 0.5f * s, d * R(1, 3) * q, R(0.5f, 1.2f), 0.014f * q, Pale, 6, 0.6f, 1.5f, -1e9f, 0.02f, R(3, 9)); } Flash(by, 2 * s, 0.18f, 1.4f); break;
            case Verb.Copy: Wave(by, 1.5f * s, Leafy, 5, 0.5f, 18, false); Wave(at + way * 2 * s, 1.5f * s, Leafy, 5, 0.5f, 18, false); break;
            case Verb.Burst or Verb.Break or Verb.Split: Flash(by, 2.2f * s, 0.14f, 1.6f, Pic.Star); for (int i = Many(k == Kind.Current ? 8 : 30); i > 0; i--) { var d = new Vector3(N(), 0.3f + 0.8f * U(), N()).Normalized(); Breath(k, by + d * 0.3f * s, d * R(2.5f, 7) * q, R(0.5f, 1) * s, k == Kind.Stuff ? paint : Pale); } if (by.Y - g < 2 * s) Ring(new Vector3(by.X, g, by.Z), 0.5f * s, 2.5f * q, 0.3f * s, Tan, 9, 0.4f, 1); break;
            case Verb.Hit: Flash(at, 1.4f * s, 0.10f, 1.2f, Pic.Star); Dust(at, 0.3f * s, way * 1.5f * q); Wave(at, 1.1f * s, Gold, 6, 0.22f, 10, false); break;
            case Verb.Push or Verb.Pull or Verb.Throw or Verb.Carry: { float sign = o.Deed.Verb == Verb.Pull ? -1 : 1; for (int i = Many(9); i > 0; i--) Breath(Kind.Air, (sign > 0 ? by : at) + (side * N() + top * N()) * 0.5f * s, way * sign * R(4, 8) * q, 0.7f * s, Pale); break; }
            case Verb.Scare: Wave(new Vector3(by.X, g + 0.2f, by.Z), 4 * s * much, Dread, 5, 0.7f, 34); for (int i = Many(7); i > 0; i--) { float a = U() * 6.28f; var d = new Vector3(MathF.Cos(a), 0, MathF.Sin(a)); Smoke(by + d * 0.5f * s, d * 2.2f * q + Vector3.Up * 0.4f, 0.4f * s, R(0.9f, 1.4f) * s, R(0.7f, 1.2f), Dread * 0.12f, 0.5f, 0, 0, Pic.Wisp, 0, 1.5f); } break;
            case Verb.Lure: for (int i = Many(12); i > 0; i--) { var d = new Vector3(N(), 0.5f * N(), N()).Normalized(); float far = R(2, 4) * s; Sparks.Add(by + d * far, -d * far / 1.1f, 1.05f, 0.016f * q, Gold, 5, 0, 0, -1e9f, 0.04f); } break;   // motes that are drawn to it
            case Verb.Touch or Verb.Hold: for (int i = Many(6); i > 0; i--) Breath(k == Kind.Air ? Kind.Stuff : k, at + new Vector3(N(), N(), N()) * 0.3f * s, new Vector3(N(), 0.6f + U(), N()) * 1.4f * q, 0.6f * s, paint); break;
            case Verb.Clean: for (int i = Many(12); i > 0; i--) Sparks.Add(at + new Vector3(N(), N(), N()) * 0.6f * s, new Vector3(N() * 0.4f, R(0.3f, 0.9f), N() * 0.4f), R(0.8f, 1.8f), R(0.02f, 0.05f) * s, new Color(0.8f, 0.9f, 1), 1.2f, -0.3f, 1, -1e9f, 0, R(1, 3)); break;
            case Verb.Move: Wave(new Vector3(by.X, g + 0.05f, by.Z), 1.3f * s, Gold, 3, 0.45f, 12); break;   // on the beat
        }
    }
}
