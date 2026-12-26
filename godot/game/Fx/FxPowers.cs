using System;
using Deepmaw.Core;
using Godot;
using Mesh = Godot.Mesh;

namespace Deepmaw;

/// <summary>
/// The dash, the stomp and the sweep, for each monster out of its own element: the deep one cold light and mist, the robot flame and sparks, the ape rock and molten ground, the rat lightning. The rules are the same for all of them (core/Combat/Brawl.cs); the ray has its own file.
/// Everything here is made of the puffs, sparks, chunks and marks there are; no lamp and no program of its own.
/// </summary>
public partial class Fx
{
    Texture2D rift; readonly float[] powerT = new float[64]; readonly Vector3[] trod = new Vector3[64]; readonly (MeshInstance3D Node, ShaderMaterial Mat, float Left)[] arcs = new (MeshInstance3D, ShaderMaterial, float)[4]; int arcWarm = 3;
    /// <summary>Ground that has burst from the middle outwards: cracks that glow, in white, coloured by the mark that wears it.</summary>
    void Rift()
    {
        const int S = 256; var a = Image.CreateEmpty(S, S, false, Image.Format.Rgba8); var g = Image.CreateEmpty(S, S, false, Image.Format.Rgba8); var f = new FastNoiseLite { Seed = 31, Frequency = 0.03f, FractalOctaves = 3 }; var lines = new (float A, float Bend, float Far)[13]; var r0 = new Rng(77); for (int i = 0; i < lines.Length; i++) lines[i] = ((i + r0.Range(-0.3f, 0.3f)) / lines.Length * Num.Tau, r0.Range(0.10f, 0.26f), r0.Range(0.62f, 0.98f));
        /* each line runs out to its end without a gap, thinner and thinner, and throws off two branches; plates that broke loose lie between them, each a little lighter or darker */ for (int y = 0; y < S; y++) for (int x = 0; x < S; x++)
        {
            float u = (x - 127.5f) / 128, v = (y - 127.5f) / 128, r = MathF.Sqrt(u * u + v * v), th = MathF.Atan2(v, u), best = 9, n = f.GetNoise2D(x, y), hot = 0; foreach (var l in lines)
            {
                float way = l.A + l.Bend * (1.5f * f.GetNoise2D(95 * r, 700 * l.A) + 0.42f * Jag(r * 11 + 9 * l.A) / MathF.Max(0.12f, r) + 0.20f * Jag(r * 27 + 31 * l.A) / MathF.Max(0.12f, r)); for (int k = 0; k < 3; k++) { float from = k == 0 ? 0 : (0.25f + 0.22f * k) * l.Far, to = k == 0 ? l.Far : MathF.Min(1, l.Far * (0.75f + 0.13f * k)); if (r < from || r > to) continue; float a1 = way + (k == 0 ? 0 : (k == 1 ? 1 : -1) * 0.75f * (r - from) / MathF.Max(0.2f, r)), d = MathF.Abs(Num.AngDiff(a1, th)) * r, wide = (k == 0 ? 0.017f : 0.010f) * MathF.Pow(1 - r / to, 0.7f) + 0.0035f; if (d / wide < best) { best = d / wide; hot = MathF.Pow(1 - 0.92f * r / to, 1.7f) * (k == 0 ? 1 : 0.7f); } }
            }
            float core = Num.Clamp01((0.13f - r + 0.10f * n) * 10), edge = Num.Clamp01((0.95f - r + 0.12f * n) * 4), crack = Num.Clamp01(1.5f - best), broken = Num.Clamp01(1.15f - best / 4.5f) * edge, soot = Num.Clamp01((0.62f - r + 0.5f * n) * 1.8f) * 0.6f, plate = MathF.Floor(3 * (f.GetNoise2D(0.7f * x + 900, 0.7f * y) + 1)) % 2 * 0.05f; a.SetPixel(x, y, new Color(0.03f + plate, 0.028f + plate, 0.026f + plate, Num.Clamp01(MathF.Max(soot, MathF.Max(0.75f * broken, crack))) * 0.95f * edge)); /* the pit under the foot: earth in the dark, with a torn rim; what glows does so only deep in the cracks */ float pit = Num.Clamp01((0.31f - r + 0.16f * n + 0.05f * Jag(th * 4)) * 10), rim = Num.Clamp01(1 - MathF.Abs(0.31f - r + 0.16f * n + 0.05f * Jag(th * 4)) * 26); if (pit > 0) { var q = a.GetPixel(x, y); float e = 0.010f + 0.030f * Num.Clamp01(0.5f + 1.3f * f.GetNoise2D(3 * x + 500, 3 * y)); a.SetPixel(x, y, q.Lerp(new Color(1.25f * e, e, 0.75f * e, 1), pit).Lerp(new Color(0.16f, 0.14f, 0.12f, 1), 0.7f * rim)); }
            float g0 = MathF.Max(crack * crack * hot * (1 - 0.75f * pit), 0.35f * core * core); g.SetPixel(x, y, new Color(g0, g0, g0));
        }
        /* ground breaks in straight pieces with corners, it does not bend */ static float Jag(float t) { float i = MathF.Floor(t), k = t - i; static float H(float q) { float v = MathF.Sin(q * 91.7f + 4.1f) * 43758.5f; return 2 * (v - MathF.Floor(v)) - 1; } return H(i) + (H(i + 1) - H(i)) * k; }
        a.GenerateMipmaps(); g.GenerateMipmaps(); rift = ImageTexture.CreateFromImage(a); glows[6] = ImageTexture.CreateFromImage(g);
    }
    /* molten rock is redder than the light of the ape */ static Color Glowing(Species s) => s == Species.Gormaul ? new Color(1, 0.36f, 0.07f) : Hue(s);
    void Crack(Vector3 at, float size, Color hue, float hot, float life = 50) { at.Y = Ground(at.X, at.Z); Scorch(at, Vector3.Up, size, life, hot * (1 - 0.5f * Night), 6); var d = marks[(nextMark - 1) % marks.Length].D; d.TextureAlbedo = rift; d.Modulate = hue; d.Size = d.Size with { Y = MathF.Max(1.2f, 0.12f * size) }; /* flat: it lies on the ground and not in the trees */ }
    void MakeArcs()
    {
        var st = new SurfaceTool(); st.Begin(Mesh.PrimitiveType.Triangles); const int n = 48; for (int i = 0; i < n; i++) { float a = i * Num.Tau / n, b = (i + 1) * Num.Tau / n; Vector3 P(float w, float r) => new(MathF.Sin(w) * r, 0, MathF.Cos(w) * r); foreach (var v in new[] { P(a, 0.35f), P(b, 1.01f), P(a, 1.01f), P(a, 0.35f), P(b, 0.35f), P(b, 1.01f) }) st.AddVertex(v); } var mesh = st.Commit(); var sh = GD.Load<Shader>("res://shaders/fx/swoosh.gdshader"); var noise = new NoiseTexture2D { Width = 128, Height = 128, Seamless = true, Normalize = true, GenerateMipmaps = true, Noise = new FastNoiseLite { Seed = 9, Frequency = 0.04f, FractalOctaves = 3 } };
        for (int i = 0; i < arcs.Length; i++) { var m = new ShaderMaterial { Shader = sh, RenderPriority = 2 }; m.SetShaderParameter(Names.Of("noise"), noise); AddChild(arcs[i].Node = new MeshInstance3D { Mesh = mesh, MaterialOverride = m, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Visible = false }); arcs[i].Mat = m; }
    }
    /// <summary>The arc of one who sweeps, as it is now; it fades by itself when nobody asks for it any more.</summary>
    void Swing(Monster m, float head, float sign, float u, float far)
    {
        ref var a = ref arcs[m.Id & 3]; a.Left = 1; a.Node.Visible = true; a.Node.Transform = new Transform3D(new Basis(new Vector3(MathF.Cos(m.Yaw), 0, -MathF.Sin(m.Yaw)), m.Species is Species.Ferrox or Species.Gormaul ? 0.22f : 0.10f).Scaled(new Vector3(far, far, far)), new Vector3(m.X, m.Y + (m.Species is Species.Ferrox or Species.Gormaul ? 1.45f : 0.7f) * m.R, m.Z)); var c = a.Mat; c.SetShaderParameter(Names.Of("colour"), Hue(m.Species)); c.SetShaderParameter(Names.Of("head"), head); c.SetShaderParameter(Names.Of("turn"), sign); c.SetShaderParameter(Names.Of("tail"), MathF.Min(3.9f, 7 * u) + 0.05f); c.SetShaderParameter(Names.Of("kind"), (int)m.Species); c.SetShaderParameter(Names.Of("dust"), new Vector3(0.42f, 0.37f, 0.30f) * (1 - 0.82f * Night));
    }
    void Arcs(float dt)
    {
        long c0 = Clock(); Bursts(); Part("bursts", c0); c0 = Clock(); StandSlabs(dt); KeepPits(dt); Part("slabs", c0);
        for (int i = 0; i < arcs.Length; i++) { ref var a = ref arcs[i]; if (arcWarm > 0) { a.Node.Visible = true; a.Node.Transform = new Transform3D(Basis.FromScale(Vector3.One * 1e-4f), lens + gaze * 3); continue; } if (!a.Node.Visible) continue; a.Left -= 3.5f * dt; if (a.Left <= 0) { a.Node.Visible = false; continue; } a.Mat.SetShaderParameter(Names.Of("power"), MathF.Min(1, 1.25f * a.Left)); a.Mat.SetShaderParameter(Names.Of("t"), glowT); } if (arcWarm > 0 && --arcWarm == 0) foreach (var a in arcs) a.Node.Visible = false;
    }
    /// <summary>A little of what a monster is made of, given off at a place. way: where it goes, already with its speed; s: size in metres.</summary>
    void Essence(Species who, Vector3 at, Vector3 way, float s)
    {
        float q = MathF.Sqrt(s), g = Ground(at.X, at.Z); var hue = Hue(who); switch (who)
        {
            case Species.Ferrox: { float h = R(0.6f, 1.1f) * s; Puffs.Add(new Puff { X = at.X, Y = at.Y, Z = at.Z, Vx = way.X * 0.5f, Vy = way.Y * 0.5f + 0.4f * q, Vz = way.Z * 0.5f, Life = R(0.3f, 0.6f), S0 = 0.45f * h, S1 = 0.9f * h, Turn = U() * 6.28f, R = 0.07f, G = 0.06f, B = 0.055f, A = 0.8f, Heat = 2.2f, Lit = 20, Pic = Pic.Rough, FadeOut = 0.35f, Rate = 0.8f, Drag = 2, Lift = 1, Soft = 0.4f * h }); for (int i = Many(3); i > 0; i--) Sparks.Add(at, way * R(0.5f, 1.3f) + new Vector3(N(), U(), N()) * 2.5f * q, R(0.3f, 0.9f), 0.02f * q, Ember, 9, 9.8f, 0.4f, g + 0.02f, 0.045f); break; }
            case Species.Gormaul: for (int i = Many(1.2f); i > 0; i--) Chunks.Add(at + new Vector3(N(), 0, N()) * 0.4f * s, way * R(0.3f, 0.8f) + new Vector3(N(), R(1, 2.2f), N()) * 2 * q, R(0.05f, 0.15f) * s, Dark * R(1, 3), R(3, 6), g, U() < 0.3f ? 0.7f : 0, 0, R(0.6f, 1)); Sparks.Add(at, way * 0.5f + new Vector3(N(), R(1, 2), N()) * 2.2f * q, R(0.6f, 1.3f), R(0.03f, 0.06f) * q, hue, 8, 12, 0.2f, g + 0.03f, 0.04f); if (U() < 0.35f) Smoke(at, way * 0.2f + Vector3.Up * q, 0.4f * s, R(0.8f, 1.3f) * s, R(1.2f, 2.4f), Dark * 1.8f, 0.6f, 0.4f, 0.8f, Pic.Billow, 0, 1); break;
            case Species.Skritch: { if (U() > 0.25f) { Sparks.Add(at, way * 0.4f + new Vector3(N(), U(), N()) * 5 * q, R(0.1f, 0.25f), 0.03f * q, hue, 9, 0, 0, -1e9f, 0.07f); break; } var to = at + new Vector3(N(), 0, N()) * R(0.8f, 2.2f) * s; to.Y = Ground(to.X, to.Z) + 0.03f; Leap(at, to, MathF.Min(3, 0.6f + 0.25f * s), hue); if (U() < 0.4f) Smoke(at, way * 0.2f + new Vector3(0, 0.6f * q, 0), 0.3f * s, R(0.7f, 1.2f) * s, R(0.5f, 1), hue * 0.55f, 0.3f, 0.3f, 0, Pic.Wisp, 0, 1.5f); break; }
            default: Smoke(at, way * 0.35f + new Vector3(N(), 0.5f + U(), N()) * 0.5f * q, 0.35f * s, R(0.9f, 1.5f) * s, R(0.7f, 1.4f), White.Lerp(hue, 0.55f) * (1 - 0.6f * Night), 0.42f, 0.2f, 0, Pic.Wisp, 0, 1.4f); for (int i = Many(2); i > 0; i--) Sparks.Add(at + new Vector3(N(), N(), N()) * 0.4f * s, way * 0.4f + new Vector3(N(), 0.6f + U(), N()) * 1.6f * q, R(0.5f, 1.2f), R(0.02f, 0.045f) * q, hue, 7, 2.5f, 1, g + 0.03f, 0.03f); break;
        }
    }
    /// <summary>While somebody dashes or sweeps: called in every picture (Hits).</summary>
    void Moving(World w, Core.Combat.Brawl b, float dt)
    {
        foreach (var m in w.Monsters)
        {
            if (!m.Alive || b[m.Id] is not { } f || !Dry(m.X, m.Z) && m.Depth > 0.5f * m.R) continue; bool runs = f.DashT > 0, turns = f.Sweeping; if (!runs && !turns) continue; ref float t = ref powerT[m.Id & 63]; if (turns) { float u = Num.Clamp01((f.SweepT - f.SweepWind) / f.SweepTurn), sign = f.SweepLeft ? 1 : -1; Swing(m, m.Yaw + MathF.PI + u * u * (3 - 2 * u) * Num.Tau * sign, sign, u, 1.3f * (m.Species is Species.Deepmaw or Species.Skritch ? 2.4f : 1.8f) * m.R); } if ((t -= dt) > 0) continue; t = 0.034f / MathF.Max(0.4f, Amount * (0.5f + 0.5f * Room)); float r = m.R;
            if (runs)   // behind it, low: the ground is torn up and its element streams after it
            {
                var v = new Vector3(m.Vx + m.KnockX, 0, m.Vz + m.KnockZ); float speed = v.Length(); if (speed < 0.5f * r) continue; var d = v / speed; var side = new Vector3(d.Z, 0, -d.X); var back = new Vector3(m.X, m.Y, m.Z) - d * 0.8f * r; { ref var last = ref trod[m.Id & 63]; last = back; for (int k = -1; k <= 1; k += 2) { var p = back + side * k * 0.42f * r; p.Y = Ground(p.X, p.Z); Carve(4 + (m.Id & 1) * 2 + (k + 1) / 2, p, Vector3.Up, 0.24f * r, 7, Glowing(m.Species), 6); } } float gap = t * speed; for (int k = 0; k < 4; k++) { var p = back - d * gap * k / 4 + side * (k % 2 * 2 - 1) * R(0.1f, 0.6f) * r; Essence(m.Species, p + Vector3.Up * R(0.1f, 1.5f) * r, d * 0.22f * speed, R(0.5f, 0.85f) * r); } for (int k = 0; k < 2; k++) Veil(new Vector3(back.X, Ground(back.X, back.Z) + 0.15f * r, back.Z), side * N() * 1.5f * MathF.Sqrt(r) - d * 0.1f * speed, 0.5f * r, R(1.1f, 1.8f) * r, R(1.2f, 2.2f), Tan, 0.45f);
                for (int i = 0; i < 6; i++) Sparks.Add(back + side * N() * 0.8f * r + Vector3.Up * R(0.2f, 1.9f) * r, d * 0.55f * speed, R(0.16f, 0.32f), 0.018f * r, Hue(m.Species), 7 * MathF.Max(0.3f, Calm), 0, 0, -1e9f, 0.10f);   // the air it cuts
            }
            else   // the tail: where it is in this moment, as the rules reckon it
            {
                float u1 = (f.SweepT - f.SweepWind) / f.SweepTurn, far = (m.Species is Species.Deepmaw or Species.Skritch ? 2.4f : 1.8f) * r; var fist = Fist(m, f); for (int k = 0; k < 6; k++)   // the whole way since the last picture, or the arc would be single puffs
                {
                    float u = u1 - k / 6f * t / f.SweepTurn; if (u is < 0.03f or > 0.98f) continue; float a = m.Yaw + MathF.PI + u * u * (3 - 2 * u) * Num.Tau * (f.SweepLeft ? 1 : -1), fast = 6 * u * (1 - u) * Num.Tau / f.SweepTurn * far; var o = new Vector3(MathF.Sin(a), 0, MathF.Cos(a)); var along = new Vector3(o.Z, 0, -o.X) * (f.SweepLeft ? 1 : -1); Vector3? hand = fist; if (hand is { } h1) { a = MathF.Atan2(h1.X - m.X, h1.Z - m.Z); o = new Vector3(MathF.Sin(a), 0, MathF.Cos(a)); along = new Vector3(o.Z, 0, -o.X) * (f.SweepLeft ? 1 : -1); if (k == 0) for (int i = Many(5); i > 0; i--) Sparks.Add(h1 + new Vector3(N(), N(), N()) * 0.15f * r, along * R(0.2f, 0.6f) * fast + new Vector3(N(), N(), N()) * MathF.Sqrt(r), R(0.25f, 0.55f), 0.016f * r, Glowing(m.Species), 7 * MathF.Max(0.3f, Calm), 5, 1, -1e9f, 0.06f); } /* who strikes with an arm: it all hangs on the fist one sees */ var tip = hand != null && k % 2 == 0 ? hand.Value : new Vector3(m.X, m.Y + (m.Species is Species.Ferrox or Species.Gormaul ? 1.3f : 0.4f) * r, m.Z) + o * far * R(0.8f, 1.05f);
                    if (k % 3 == 0) Essence(m.Species, tip, along * 0.25f * fast + o * 0.6f * r, R(0.4f, 0.65f) * r); if (k == 0) Slash(m, o, along, fast, far, tip.Y); var foot = new Vector3(tip.X, Ground(tip.X, tip.Z) + 0.15f * r, tip.Z); if (k % 2 == 1) Veil(foot, along * 0.32f * fast + o * 1.5f * MathF.Sqrt(r), 0.6f * r, R(1, 1.6f) * r, R(0.7f, 1.4f), Tan, 0.7f); for (int j = 0; j < 2; j++) { var up = foot + Vector3.Up * R(-0.05f, 0.7f) * r - o * U() * 0.45f * far; if (hand is { } h0 && j == 0) up = h0 - along * U() * 0.8f * r + new Vector3(N(), N(), N()) * 0.2f * r; Puffs.Add(new Puff { X = up.X, Y = up.Y, Z = up.Z, Vx = along.X * R(0.35f, 0.7f) * fast + o.X * r, Vy = R(0.1f, 0.9f) * MathF.Sqrt(r), Vz = along.Z * R(0.35f, 0.7f) * fast + o.Z * r, Life = R(0.4f, 0.85f), S0 = 0.55f * r, S1 = R(0.9f, 1.3f) * r, Tall = 0.7f, Stretch = 0.045f * MathF.Sqrt(r) / MathF.Max(1, 0.25f * MathF.Sqrt(r)), Turn = U() * 6.28f, Spin = N() * 0.5f, R = Tan.R, G = Tan.G, B = Tan.B, A = j == 0 && hand != null ? 0.45f : 0.7f, Drag = 3, FadeIn = 0.01f, FadeOut = 0.15f, Pic = (k + j) % 3 == 0 ? Pic.Billow : Pic.Wisp, Start = U() * 32, Rate = R(3, 6), Soft = 0.3f * r }); }   /* torn along with it */
                    for (int i = Many(1.6f); i > 0; i--) Chunks.Add(foot + o * N() * 0.4f * r, along * R(0.25f, 0.7f) * fast + new Vector3(N(), R(0.6f, 2), N()) * 1.6f * MathF.Sqrt(r), R(0.03f, 0.11f) * r, Grey * R(0.6f, 1.6f), R(2, 5), foot.Y - 0.13f * r, 0, 0, R(0.4f, 0.9f));   /* grit and pieces of the road */
                    for (int i = 0; i < 2; i++) { var g = new Vector3(tip.X, Ground(tip.X, tip.Z) + 0.05f * r, tip.Z); Sparks.Add(g, along * R(0.1f, 0.35f) * fast + new Vector3(N(), 0.6f + U(), N()) * MathF.Sqrt(r) * 1.6f, R(0.3f, 0.8f), 0.010f * r, Ember, 8 * MathF.Max(0.3f, Calm), 9.8f, 0.6f, g.Y, 0.045f); }
                }
            }
        }
    }
    /// <summary>Where the striking fist is in the picture: the end of the arm that reaches out farthest. Null for those who strike with the tail.</summary>
    Vector3? Fist(Monster m, Core.Combat.Fighter f)
    {
        if (w0 == null || m.Species is not (Species.Ferrox or Species.Gormaul)) return null; Vector3? best = null; float most = 0; foreach (ref readonly var l in w0.Bodies.Of(m, f)) if (l.Part is Core.Combat.Part.ArmL or Core.Combat.Part.ArmR) foreach (var p in stackalloc[] { l.A, l.B }) { float d = (p.X - m.X) * (p.X - m.X) + (p.Z - m.Z) * (p.Z - m.Z); if (d > most) { most = d; best = new Vector3(p.X, p.Y, p.Z); } } return best;
    }
    /// <summary>What a tail or a fist cuts into the wall it passes: one long groove with crumbs and dust flying on along the blow. What of the house falls is the rules' (Collateral).</summary>
    void Slash(Monster m, Vector3 o, Vector3 along, float fast, float far, float y)
    {
        if (w0?.Town is not { } streets) return; float r = m.R, step = MathF.Max(0.35f, 0.08f * r); for (float d = 0.55f * far; d < 1.1f * far; d += step)
        {
            var p = new Vector3(m.X + o.X * d, y, m.Z + o.Z * d); if (!streets.Solid(p.X, p.Y, p.Z)) continue; var was = p - o * step; for (int n = 0; n < 5; n++) { var mid = (p + was) / 2; if (streets.Solid(mid.X, mid.Y, mid.Z)) p = mid; else was = mid; } bool alongX = streets.Solid(p.X, p.Y, was.Z); var face = alongX ? new Vector3(-MathF.Sign(o.X), 0, 0) : new Vector3(0, 0, -MathF.Sign(o.Z)); if (face == Vector3.Zero) return;
            Carve(8 + (m.Id & 1), p, face, 0.20f * r, 7, Glowing(m.Species), 2.5f); float g = Ground(p.X, p.Z), q = MathF.Sqrt(r); for (int i = Many(5); i > 0; i--) Chunks.Add(p + face * 0.1f * r, along * R(0.2f, 0.5f) * fast + face * R(1, 3) * q + Vector3.Up * R(0, 2.5f) * q, R(0.03f, 0.13f) * r, Tan * R(0.7f, 1.3f), R(4, 8), g, 0, 0, R(0.4f, 0.9f)); for (int i = 0; i < 2; i++) Smoke(p + face * 0.15f * r, along * 0.25f * fast + face * R(0.8f, 2) * q, 0.2f * r, R(0.7f, 1.2f) * r, R(0.9f, 1.7f), Tan, 0.6f, 0, 0, Pic.Billow, 0, 1.8f);
            for (int i = Many(4); i > 0; i--) Sparks.Add(p + face * 0.05f * r, along * R(0.3f, 0.7f) * fast + (face + Vector3.Up * U()) * 2 * q, R(0.3f, 0.7f), 0.012f * r, Ember, 8 * MathF.Max(0.3f, Calm), 9.8f, 0.4f, g, 0.045f); return;
        }
    }
    readonly System.Collections.Generic.List<(Monster M, Vector3 At, float Reach, float Turn, int Left)> bursts = new();
    /// <summary>A stomp is too much for one picture: what comes out of the ground goes on in the two that follow.</summary>
    void Bursts() { for (int i = bursts.Count - 1; i >= 0; i--) { var b = bursts[i]; Erupt(b.M, b.At, b.Reach, b.Turn, 2 - b.Left); if (b.Left > 1) bursts[i] = b with { Left = b.Left - 1 }; else bursts.RemoveAt(i); } }
    /// <summary>The stomp: the ground bursts and what the monster is made of comes out of it, first at its feet and then in a ring that runs outwards. r: how far the rules let it reach.</summary>
    void Stomped(Monster m, Vector3 at, float reach)
    {
        float r = m.R, q = MathF.Sqrt(r); var hue = Hue(m.Species); Crack(at, 0.75f * reach, Glowing(m.Species), 6); Light(at + Vector3.Up * r, 2.2f * reach, hue, 2.4f, 0.4f, true); { int m0 = Many(14); float b0 = U() * 6.28f; for (int i = 0; i < m0; i++) { float b = b0 + i * Num.Tau / m0; var d = new Vector3(MathF.Cos(b), 0, MathF.Sin(b)); Veil(at + d * 0.9f * r + Vector3.Up * 0.12f * r, d * 3.2f * q, 0.6f * r, R(1.3f, 1.8f) * r, R(1.2f, 2), Tan, 0.8f); } } /* one low ring of dust, from the foot on */ Shake?.Invoke(at, Num.Clamp01(r / 20));
        { long c0 = Clock(); float wide = MathF.Max(1.35f * r, 0.42f * reach); bool sinks = Sink(at with { Y = Ground(at.X, at.Z) }, r, wide); Upheave(at, reach, sinks ? 0.72f * wide : 0.75f * r, m.R > 3, sinks); Part("ground", c0); } bursts.Add((m, at, reach, U() * 6.28f, 2));
    }
    static readonly bool parts = Main.Arg("parts") != null; static double made, paused; static double Paused() => GC.GetTotalPauseDuration().TotalMilliseconds; static double Compiled() => System.Runtime.JitInfo.GetCompilationTime(true).TotalMilliseconds; static long Clock() { if (!parts) return 0; made = Compiled(); paused = Paused(); return System.Diagnostics.Stopwatch.GetTimestamp(); }
    /// <summary>--parts=1: tells what of the effects took longer than half a thousandth in one picture, and how much of it went into compiling methods that ran for the first time (since the last Clock()).</summary>
    static void Part(string what, long since) { if (parts && System.Diagnostics.Stopwatch.GetElapsedTime(since).TotalMilliseconds is > 0.5 and var ms) GD.Print($"PART {what} {ms:F2} ms, compiling {Compiled() - made:F2}, clearing memory {Paused() - paused:F2}"); }
    void Erupt(Monster m, Vector3 at, float reach, float a0, int part)
    {
        float r = m.R, q = MathF.Sqrt(r); var hue = Hue(m.Species); int n = Many(12); for (int i = part; i < n; i += 2) { float a = a0 + i * Num.Tau / n; var d = new Vector3(MathF.Cos(a), 0, MathF.Sin(a)); var p = at + d * R(0.35f, 0.9f) * reach; p.Y = Ground(p.X, p.Z) + 0.1f * r; Essence(m.Species, p, d * 1.5f * q + Vector3.Up * R(2, 4) * q, 0.45f * r); if (m.Species == Species.Skritch && i % 2 == 0) { var e = at + d.Rotated(Vector3.Up, 0.3f * N()) * reach; e.Y = Ground(e.X, e.Z) + 0.05f; Leap(at + d * 0.5f * r, e, MathF.Min(4, 1 + 0.3f * r), hue); } }
        for (int i = Many(10); i > 0; i--) { float a = U() * 6.28f; var d = new Vector3(MathF.Cos(a), 0, MathF.Sin(a)); var p = at + d * 0.6f * r; p.Y = Ground(p.X, p.Z) + 0.12f * r; Sparks.Add(p, d * 1.3f * reach / 0.45f * R(0.7f, 1.1f), 0.45f, 0.012f * r, hue, 6 * MathF.Max(0.3f, Calm), 0, 1.6f, -1e9f, 0.06f); }   // the front that runs over the ground
    }
}
