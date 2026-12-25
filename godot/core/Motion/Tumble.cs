using System;
using System.Collections.Generic;
using System.Numerics;
using Making;

namespace Deepmaw.Core;

/// <summary>
/// Pieces of a broken thing that fly, fall, turn over on the ground and come to rest on a flat side: enough for the eye, where nobody has to be hit by them and no engine is at hand. A game that wants them as bodies takes Broken alone.
/// They do not meet one another, only the ground. World numbers; the piece turns about its own middle.
/// </summary>
public sealed class Tumble
{
    public struct Body { public Vector3 At, V, W, Half; public Quaternion Q; public float Bounce, Drag, Floor, Struck; public bool Lies; public Gives Gives; }
    public readonly Body[] Bodies; public float Age; /// <summary>All of them lie still.</summary>
    public bool Rests { get; private set; }

    /// <param name="place">from the numbers of the thing to the world</param> <param name="at">where the blow met it, in the world</param> <param name="force">0 to 1: how far they fly</param>
    public Tumble(Broken b, Matrix4x4 place, Vector3 at, float force, Func<float, float, float> ground, uint seed = 1)
    {
        var dice = new Dice(seed + 5); Matrix4x4.Decompose(place, out var scale, out var turn, out _); float s = scale.X, all = 0, low = 1e9f; Vector3 lo = new(1e9f), hi = -lo; foreach (var p in b.Pieces) { all += p.Weight; low = MathF.Min(low, p.Middle.Y - p.Half.Y); lo = Vector3.Min(lo, Of(p.Middle - p.Half)); hi = Vector3.Max(hi, Of(p.Middle + p.Half)); }
        float size = MathF.Max(0.1f, (hi - lo).Length() * s), fast = 1.7f * MathF.Pow(size, 0.3f) * (0.35f + 0.9f * force); Bodies = new Body[b.Pieces.Count]; for (int i = 0; i < Bodies.Length; i++)
        {
            var p = b.Pieces[i]; var mid = Vector3.Transform(Of(p.Middle), place); var way = mid - at; float d = way.Length() / size; way = way.LengthSquared() > 1e-8f ? Vector3.Normalize(way) : Vector3.UnitY; float share = p.Weight / MathF.Max(0.001f, all), go = fast / (1 + 3 * d * d) * (1 - 0.92f * MathF.Pow(share, 0.4f)); bool foot = !p.Shard && share > 0.3f && p.Middle.Y - p.Half.Y < low + 0.05f * (hi.Y - lo.Y); var g = Broken.Of(p.Stuff); if (foot) go *= 0.25f; if (p.Shard) go *= 1.3f;
            Bodies[i] = new Body { At = mid, Half = Of(p.Half) * s, Q = turn, Gives = g, Floor = ground(mid.X, mid.Z), Bounce = g switch { Gives.Tears or Gives.Squashes => 0.05f, Gives.Dents => 0.3f, Gives.Splinters => 0.25f, _ => 0.16f }, Drag = g == Gives.Tears ? 2.2f : 0.15f,
                V = way * go + new Vector3(dice.Range(-0.3f, 0.3f), foot ? 0 : dice.Range(0.25f, 0.8f), dice.Range(-0.3f, 0.3f)) * go, W = foot ? Vector3.Zero : new Vector3(dice.Range(-1, 1), dice.Range(-1, 1), dice.Range(-1, 1)) * (4 * go / MathF.Max(0.15f, Of(p.Half).Length() * s + 0.1f)) };
            Bodies[i].W = Limit(Bodies[i].W, 14);
        }
    }
    static Vector3 Of(V v) => new(v.X, v.Y, v.Z); static Vector3 Limit(Vector3 v, float most) { float l = v.Length(); return l > most ? v * (most / l) : v; }
    /// <summary>How far a turned box reaches down from its middle.</summary>
    static float Reach(in Vector3 h, in Matrix4x4 m) => MathF.Abs(m.M12) * h.X + MathF.Abs(m.M22) * h.Y + MathF.Abs(m.M32) * h.Z;
    /// <summary>One picture further. Struck says how hard a piece met the ground in it (metres a second), 0: not.</summary>
    public void Step(float dt)
    {
        Age += dt; if (Rests) { for (int i = 0; i < Bodies.Length; i++) Bodies[i].Struck = 0; return; } dt = MathF.Min(dt, 0.05f); int parts = dt > 0.02f ? 2 : 1; dt /= parts; bool still = true; for (int i = 0; i < Bodies.Length; i++)
        {
            ref var b = ref Bodies[i]; b.Struck = 0; if (b.Lies) continue; for (int n = 0; n < parts; n++)
            {
                b.V.Y -= 9.8f * dt; b.V *= MathF.Exp(-b.Drag * dt); b.At += b.V * dt; float w = b.W.Length(); if (w > 1e-4f) b.Q = Quaternion.Normalize(Quaternion.CreateFromAxisAngle(b.W / w, w * dt) * b.Q); var m = Matrix4x4.CreateFromQuaternion(b.Q); float reach = Reach(b.Half, m), deep = b.Floor + reach - b.At.Y; if (deep < 0) continue; b.At.Y += deep;
                if (b.V.Y < 0) { float hit = -b.V.Y; if (hit > 0.6f) b.Struck = MathF.Max(b.Struck, hit); b.V.Y = hit > 0.6f ? hit * b.Bounce : 0; float rub = MathF.Exp(-(hit > 0.6f ? 0.35f : 7 * dt)); b.V.X *= rub; b.V.Z *= rub; /* it rolls the way it goes */ if (hit > 0.6f) b.W = Limit(Vector3.Lerp(b.W, new Vector3(b.V.Z, 0, -b.V.X) / MathF.Max(0.04f, reach), 0.5f), 14); }
                /* and tips over to the flat side that is nearest: the lower it then lies, the sooner */ Vector3 best = default; float most = -1; for (int k = 0; k < 3; k++) { var a = k == 0 ? new Vector3(m.M11, m.M12, m.M13) : k == 1 ? new Vector3(m.M21, m.M22, m.M23) : new Vector3(m.M31, m.M32, m.M33); float h = k == 0 ? b.Half.X : k == 1 ? b.Half.Y : b.Half.Z, v = MathF.Abs(a.Y) - (h > 1.7f * MathF.Min(b.Half.X, MathF.Min(b.Half.Y, b.Half.Z)) && h >= MathF.Max(b.Half.X, MathF.Max(b.Half.Y, b.Half.Z)) ? 1 : 0) /* nothing stays standing on its end */ + 0.55f * (1 - h / MathF.Max(1e-4f, b.Half.Length())); if (v > most) { most = v; best = a.Y < 0 ? -a : a; } }
                var over = Vector3.Cross(best, Vector3.UnitY); float off = MathF.Atan2(over.Length(), best.Y); if (off > 1e-4f) b.W += Vector3.Normalize(over) * (MathF.Min(1, 4 * off) * 60 * dt / (1 + 2 * reach)); b.W *= MathF.Exp(-7 * dt);
                if (off < 0.03f && b.V.LengthSquared() < 0.02f && b.W.LengthSquared() < 0.3f) { if (off > 1e-4f) b.Q = Quaternion.Normalize(Quaternion.CreateFromAxisAngle(Vector3.Normalize(over), off) * b.Q); b.At.Y = b.Floor + Reach(b.Half, Matrix4x4.CreateFromQuaternion(b.Q)); b.V = b.W = Vector3.Zero; b.Lies = true; break; }
            }
            if (!b.Lies) still = false;
        }
        Rests = still;
    }
}
