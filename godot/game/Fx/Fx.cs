using System;
using System.Collections.Generic;
using Deepmaw.Core;
using Godot;

namespace Deepmaw;

/// <summary>
/// All effects of a match. Everything is asked for in metres and seconds: Boom, Dust, Curtain, Fire, Muzzle, Shot, Trail, Steam, RayAt. Nothing here changes the rules.
/// Draw once a frame, Apply with the events of the steps. The numbers follow the web version (js/envfx.js, js/rayfx.js, js/smoke_draw.js), where they were tuned by eye.
/// </summary>
public partial class Fx : Node3D
{
    /// <summary>How much is drawn: 1 is High. The quality file of the look lane sets it; it may change in play.</summary>
    public float Amount = 1;
    public readonly Puffs Puffs = new(3072); public readonly Sparks Sparks = new(4096); public readonly Chunks Chunks = new(768);
    /// <summary>Height of what a thing would land on; the city may replace it to count roofs and heaps.</summary>
    public Func<float, float, float> Ground = (x, z) => 0;
    /// <summary>Set by the camera's owner: shaking by blasts, strength 0..1 at a place.</summary>
    public Action<Vector3, float> Shake;
    public Vector3 Wind { get => Puffs.Wind; set => Puffs.Wind = value; }
    readonly RandomNumberGenerator rnd = new() { Seed = 1 }; readonly RayView[] rays = new RayView[4];
    struct Lamp { public OmniLight3D L; public float T, Life, Power; } readonly Lamp[] lamps = new Lamp[8];
    struct Blaze { public Vector3 At; public float Size, Left, Next, Smoke, Phase, Creep, Age; public int House, Kin, Own; } readonly List<Blaze> blazes = new(64);
    struct Mark { public int Glow; public Decal D; public float Age, Life, Hot; } readonly Mark[] marks = new Mark[48]; int nextMark; int warm = 3;
    public int Fires => blazes.Count; /// <summary>0 by day, 1 when the street lamps are fully lit (told by the stage).</summary>
    public float Night, Wetness, Snowy; /* rain, and how white the ground lies, 0 to 1 */

    /// <summary>The picture layer of living bodies: burnt ground is not painted on them. Call Body for each new model.</summary>
    public const uint Bodies = 1u << 18;
    public static void Body(Node n) { if (n is VisualInstance3D v and not Light3D) v.Layers = Bodies; foreach (var c in n.GetChildren()) Body(c); }

    /// <summary>Fewer new puffs when they already cover the picture more than Most times.</summary>
    public float Most = 3; /* 1 while little smoke stands in the picture, less before it is full */ float Thin => Math.Clamp(0.55f * Most / MathF.Max(0.1f, Puffs.Layers), 0.3f, 1); float Room => Math.Clamp(Most / MathF.Max(0.1f, Puffs.Layers), 0.25f, 1);
    float U() => rnd.Randf(); float N() => rnd.Randf() * 2 - 1; float R(float a, float b) => a + (b - a) * rnd.Randf(); int Many(float n) => Math.Max(1, (int)(n * Amount * (0.4f + 0.6f * Room) + U()));
    static readonly Color Dark = new(0.045f, 0.04f, 0.037f), Grey = new(0.16f, 0.15f, 0.14f), Tan = new(0.46f, 0.41f, 0.35f), White = new(0.85f, 0.88f, 0.9f), Ember = new(1, 0.42f, 0.1f);

    public override void _Ready()
    {
        HouseView.Heavy = Gust; TreeExited += () => { if (HouseView.Heavy?.Target == this) HouseView.Heavy = null; };
        AddChild(Puffs); ((VisualInstance3D)Puffs).Layers = SmokeLayer; AddChild(Sparks); AddChild(Chunks); AddChild(Rubble); Rubble.Broke = Shatter; MakeDust(); MakeStains(); MakeStates(); MakeArcs(); MakeBites(); MakeSlabs(); MakePits(); MakeSights(); MakeVeil(); for (int i = 0; i < rays.Length; i++) AddChild(rays[i] = new RayView()); for (int i = 0; i < lamps.Length; i++) { lamps[i].L = new OmniLight3D { LightVolumetricFogEnergy = 0, Visible = false, OmniAttenuation = 1.5f }; AddChild(lamps[i].L); }
        AddChild(glare = new OmniLight3D { LightSpecular = 0.25f, LightVolumetricFogEnergy = 0, Visible = false, OmniAttenuation = 0.9f, LightColor = new Color(1, 0.8f, 0.55f) });
        MakePrints(); var scorch = soot = Burn(); Cut(); Rift(); for (int i = 0; i < glows.Length; i++) AddChild(new Decal { TextureAlbedo = i is 5 or 7 ? cut : i == 6 ? rift : scorch, TextureEmission = glows[i], TextureNormal = i == 6 ? riftBumps : null, Visible = false });   /* keep every glow in the decal atlas: a new one there would stop the game */ for (int i = 0; i < marks.Length; i++) { var d = new Decal { CullMask = ~Bodies & 0xfffff, TextureAlbedo = scorch, TextureEmission = glows[0], Visible = false, UpperFade = 0.4f, LowerFade = 0.4f, NormalFade = 0.2f, DistanceFadeEnabled = true, DistanceFadeBegin = 500, DistanceFadeLength = 200 }; AddChild(d); marks[i].D = d; }
    }
    /// <summary>A burnt patch with a ragged edge, and its glowing middle.</summary>
    /// <summary>What glows in burnt ground: 0 plain embers, then one for the ray of each monster.</summary>
    readonly Texture2D[] glows = new Texture2D[8]; /* 5: the cut a ray draws, 6: ground burst by a stomp, in white, 7: the cut in white */ Texture2D soot, cut; static readonly float[] Cool = { 0.35f, 0.3f, 0.55f, 0.14f, 0.3f, 0.22f, 1.25f, 0.8f };
    Texture2D Burn()
    {
        const int S = 256; var a = Image.CreateEmpty(S, S, false, Image.Format.Rgba8); var g = new Image[5]; for (int i = 0; i < 5; i++) g[i] = Image.CreateEmpty(S, S, false, Image.Format.Rgba8); var f = new FastNoiseLite { Seed = 3, Frequency = 0.02f, FractalOctaves = 5 };
        for (int y = 0; y < S; y++) for (int x = 0; x < S; x++)
        {
            float u = (x - 127.5f) / 128, v = (y - 127.5f) / 128, r = MathF.Sqrt(u * u + v * v), n = f.GetNoise2D(x, y), k = Num.Clamp01((0.82f - r + 0.55f * n) * 2.4f) * Num.Clamp01((1 - r) * 6), h = Num.Clamp01((0.42f - r + 0.75f * n) * 3) * Num.Clamp01((1 - r) * 5);
            a.SetPixel(x, y, new Color(0.02f + 0.05f * (1 - k), 0.018f + 0.04f * (1 - k), 0.016f + 0.035f * (1 - k), k * 0.93f)); g[0].SetPixel(x, y, new Color(h, h * h * 0.34f, h * h * h * 0.06f));
            float vein = MathF.Max(0, 1 - 9 * MathF.Abs(f.GetNoise2D(2.3f * x + 400, 2.3f * y))) * Num.Clamp01((0.8f - r) * 4);
            for (int i = 1; i < 5; i++) { var c = Hue((Species)(i - 1)); float q = i switch { 1 => MathF.Max(h, 0.8f * vein), 2 => MathF.Pow(Num.Clamp01((0.34f - r + 0.3f * n) * 5), 1.5f), 3 => MathF.Max(h, vein), _ => MathF.Max(0.35f * h, vein) }; g[i].SetPixel(x, y, i == 3 ? new Color(q, q * q * 0.42f, q * q * q * 0.05f) : new Color(q * Num.Lerp(c.R * c.R, 1, 0.5f * q * q * q), q * Num.Lerp(c.G * c.G, 1, 0.5f * q * q * q), q * Num.Lerp(c.B * c.B, 1, 0.5f * q * q * q))); }
        }
        a.GenerateMipmaps(); for (int i = 0; i < 5; i++) { g[i].GenerateMipmaps(); glows[i] = ImageTexture.CreateFromImage(g[i]); } return ImageTexture.CreateFromImage(a);
    }

    /// <summary>What a ray leaves where it runs: a groove of molten ground with soot on both sides. Its length lies along the picture, and both ends run out.</summary>
    void Cut()
    {
        const int W = 128, L = 256; var a = Image.CreateEmpty(W, L, false, Image.Format.Rgba8); var g = Image.CreateEmpty(W, L, false, Image.Format.Rgba8); var pale = Image.CreateEmpty(W, L, false, Image.Format.Rgba8); var f = new FastNoiseLite { Seed = 21, Frequency = 0.035f, FractalOctaves = 4 };
        for (int y = 0; y < L; y++) for (int x = 0; x < W; x++)
        {
            float u = (x - 63.5f) / 64, v = (y - 127.5f) / 128, n = f.GetNoise2D(x, y), n2 = f.GetNoise2D(2.6f * x + 300, 2.6f * y), ends = Num.Clamp01((1 - MathF.Abs(v)) * 9), r = MathF.Abs(u + 0.10f * f.GetNoise2D(0, 1.3f * y + 700)), dark = Num.Clamp01((0.72f - r + 0.55f * n) * 3) * Num.Clamp01((1 - MathF.Abs(u)) * 7) * ends, hot = Num.Clamp01((0.15f - r + 0.13f * n2) * 10) * ends, crack = MathF.Max(0, 1 - 11 * MathF.Abs(n2)) * Num.Clamp01((0.46f - r) * 4) * ends; hot = MathF.Max(hot * (0.55f + 0.9f * MathF.Max(0, 0.5f + n2)), 0.45f * crack);
            float rim = Num.Clamp01(1 - MathF.Abs(r - 0.21f) * 16) * 0.12f; a.SetPixel(x, y, new Color(0.022f + rim, 0.019f + 0.9f * rim, 0.017f + 0.8f * rim, 0.95f * dark)); hot = Num.Clamp01(hot); g.SetPixel(x, y, new Color(hot, hot * hot * 0.42f, hot * hot * hot * 0.10f)); pale.SetPixel(x, y, new Color(hot, hot, hot));
        }
        pale.GenerateMipmaps(); glows[7] = ImageTexture.CreateFromImage(pale); a.GenerateMipmaps(); g.GenerateMipmaps(); cut = ImageTexture.CreateFromImage(a); glows[5] = ImageTexture.CreateFromImage(g);
    }
    struct Groove { public Vector3 From, End, N; public int Mark; public float Quiet; public bool On; } readonly Groove[] grooves = new Groove[10]; /* four to seven: feet that dash; eight and nine: what a sweep cuts into a wall */
    /// <summary>The ray runs over ground or wall: the groove grows with it, and a new one begins where it turns. One mark for each straight piece, or a sweep would use up all there are.</summary>
    void Carve(int id, Vector3 at, Vector3 n, float w, int look = 5, Color? hue = null, float heat = 9)
    {
        ref var q = ref grooves[id]; float step = at.DistanceTo(q.End); bool fresh = !q.On || q.Quiet > 0.25f || step > 9 * w || q.N.Dot(n) < 0.9f || marks[q.Mark].Glow != look; if (!fresh) { var way = q.End - q.From; float l = way.Length(); if (l > (look == 7 ? 6 : 13) * w) { fresh = true; q.From = q.End; } else if (l > 0.8f * w) { var to = at - q.From; float off = (to - way * (to.Dot(way) / (l * l))).Length(); if (off > 0.4f * w || to.Dot(way) < 0.9f * l * l) { fresh = true; q.From = q.End; } } } else q.From = at;
        q.Quiet = 0; q.N = n; q.End = at; if (fresh) { q.On = true; q.Mark = nextMark++ % marks.Length; } ref var m = ref marks[q.Mark]; var d = m.D; var y = n.Normalized(); var z = at - q.From; z -= y * z.Dot(y); float len = z.Length(); z = len > 0.05f ? z / len : (MathF.Abs(y.Y) > 0.9f ? Vector3.Back : Vector3.Up); m.Age = 0; m.Life = 80; m.Glow = look; m.Hot = heat * (1 - 0.55f * Night); d.TextureAlbedo = cut; d.TextureNormal = null; d.Modulate = hue ?? Colors.White; d.TextureEmission = glows[look]; d.EmissionEnergy = m.Hot; d.Size = new Vector3(3.8f * w, MathF.Max(1.5f, w), len + 2.4f * w); d.Transform = new Transform3D(new Basis(y.Cross(z), y, z), (q.From + at) / 2); d.Visible = true;
    }

    // ---- the parts -------------------------------------------------------------------------------------------------
    void Smoke(Vector3 at, Vector3 v, float s0, float s1, float life, Color c, float a, float lift = 0.5f, float lit = 0, Pic pic = Pic.Billow, float wait = 0, float drag = 0.7f)
    { Puffs.Add(new Puff { X = at.X, Y = at.Y, Z = at.Z, Vx = v.X, Vy = v.Y, Vz = v.Z, Age = -wait, Life = life, S0 = s0, S1 = s1, Turn = pic == Pic.Rough || pic == Pic.Blast ? N() * 0.6f : U() * 6.28f, Spin = N() * 0.16f, R = c.R, G = c.G, B = c.B, A = a, Lift = lift, Drag = drag, Lit = lit, FadeIn = MathF.Min(0.25f, 0.12f * life), FadeOut = 0.25f, Pic = pic, Start = U() * 32, Rate = pic <= Pic.Rough ? 0.75f : R(3, 6) }); }
    /// <summary>Godot weakens a lamp by its distance in METRES to the power of its attenuation: a big one needs far more energy than a small one. This gives power at a seventh of its range, whatever its size.</summary>
    public static float Energy(float power, float range, float fall) => power * MathF.Pow(MathF.Max(0.1f, 0.14f * range), fall);
    /// <summary>1, or little when the player has switched flashing off.</summary>
    static float Calm => Ui.UiSettings.Flashing ? 1 : 0.12f;
    /* dry: it lights the street but not the smoke round it, which it would bleach */ void Light(Vector3 at, float range, Color c, float power, float life, bool dry = false)
    { power *= Calm; int k = 0; float low = 1e9f; for (int i = 0; i < lamps.Length; i++) { float w = lamps[i].T <= 0 ? 0 : lamps[i].Power * lamps[i].T / lamps[i].Life * lamps[i].L.OmniRange; if (w < low) { low = w; k = i; } } if (low > power * range) return; ref var q = ref lamps[k]; q.T = q.Life = life; q.Power = power; q.L.Position = at; q.L.OmniRange = range; q.L.LightColor = c; q.L.LightCullMask = dry ? ~SmokeLayer : uint.MaxValue; }
    const uint SmokeLayer = 1u << 17;
    void Flash(Vector3 at, float s, float life, float heat, Pic pic = Pic.Glow) => Puffs.Add(new Puff { X = at.X, Y = at.Y, Z = at.Z, Life = life, S0 = s * 0.6f, S1 = s, Turn = U() * 6.28f, Heat = heat * Calm, Pic = pic, FadeOut = 0.05f, Soft = s, R = 1, G = 1, B = 1 });
    /// <summary>A burnt patch on what lies under the place; hot ones glow for a while. n is the way out of the surface.</summary>
    public void Scorch(Vector3 at, Vector3 n, float size, float life = 40, float hot = 0, int glow = 0)
    { ref var m = ref marks[nextMark++ % marks.Length]; var d = m.D; m.Age = 0; m.Life = life; d.Size = new Vector3(2 * size, MathF.Max(1.5f, 0.7f * size), 2 * size); var y = n.Normalized(); var x = (MathF.Abs(y.Y) > 0.9f ? new Vector3(MathF.Cos(U() * 6), 0, MathF.Sin(U() * 6)) : Vector3.Up).Cross(y).Normalized(); d.Transform = new Transform3D(new Basis(x, y, x.Cross(y)), at); d.TextureAlbedo = soot; d.TextureNormal = null; d.Modulate = Colors.White; d.EmissionEnergy = hot; d.TextureEmission = glows[glow]; m.Glow = glow; m.Hot = hot; d.Visible = true; }

    // ---- what the game asks for ------------------------------------------------------------------------------------
    float crowd;   // blasts of the last second
    /// <summary>A blast; s is the radius of its ball of fire. A tank shell 1.6, a car 3, a rocket 4, a fuel tank 9.</summary>
    public void Boom(Vector3 at, float s, Color? soil = null)
    {
        float slow = Math.Clamp(MathF.Sqrt(s / 3), 0.7f, 2.6f), g = Ground(at.X, at.Z), high = at.Y - g, fast = 2.6f * MathF.Sqrt(s); var up = Vector3.Up; var dust = soil ?? Tan; bool low = high < 1.8f * s; float lone = Thin / (1 + 0.9f * crowd); crowd = MathF.Min(6, crowd + 1); /* many at once: each has fewer puffs, they hide each other anyway */ int Some(int n) => Math.Max(1, (int)(Many(n) * lone + 0.5f));
        /* 1: the flash, and the light it throws on what stands near; the light stays as long as the fire is bright */
        Flash(at, 4.2f * s, 0.16f * slow, 1.1f); Flash(at, 2.6f * s, 0.09f, 3, Pic.Star); Light(at + up * s, 15 * s, new Color(1, 0.68f, 0.36f), 10, 0.95f * slow, true); Shake?.Invoke(at, Num.Clamp01(s / 12));
        /* 2: the ball of fire: a dome of puffs that rolls out and up, white, yellow, orange, soot */
        Puffs.Add(new Puff { X = at.X, Y = at.Y + 0.25f * s, Z = at.Z, Vy = 0.5f * s / slow, Life = 1.9f * slow, S0 = 1.25f * s, S1 = 1.9f * s, Turn = N() * 0.5f, R = 0.07f, G = 0.062f, B = 0.055f, A = 1, Heat = 1.9f, Lit = 30, Pic = Pic.Blast, FadeOut = 0.55f, Rate = 0.8f, Lift = 0.4f * s, Drag = 0.6f, Soft = 0.5f * s });
        float q0 = U() * 6.28f; for (int i = 0, m = Some(9); i < m; i++)
        {
            float a = q0 + i * 2.4f, e = 0.1f + 1.3f * (i + 0.5f) / m, ce = MathF.Cos(e), se = MathF.Sin(e), v = fast * R(0.5f, 0.95f); var d = new Vector3(MathF.Cos(a) * ce, se, MathF.Sin(a) * ce);
            Puffs.Add(new Puff { X = at.X + d.X * 0.4f * s, Y = at.Y + d.Y * 0.4f * s, Z = at.Z + d.Z * 0.4f * s, Vx = d.X * v, Vy = (se * 0.8f + 0.35f) * v, Vz = d.Z * v, Age = -0.05f * U(), Life = R(1.8f, 2.8f) * slow, S0 = 0.6f * s, S1 = R(0.95f, 1.5f) * s, Turn = N() * 1.4f, Spin = N() * 0.35f, R = 0.075f, G = 0.066f, B = 0.06f, A = 1, Heat = R(1.3f, 2), /* the whole cloud glows from within, not only its cracks */ Lit = 38, Pic = i % 3 == 0 ? Pic.Blast : Pic.Rough, FadeOut = 0.6f, Rate = R(0.85f, 1.05f), Lift = 0.25f * s / slow, Drag = 2.2f, Soft = 0.4f * s });
        }
        /* 3: the smoke that lives on: it leaves the place while the fire dies, many small dark ones, each its own way */
        for (int i = Some(low ? 11 : 6); i > 0; i--) { float t = i * 0.22f * slow; Smoke(at + new Vector3(N(), 0.6f * U(), N()) * 0.55f * s, new Vector3(N() * 0.55f * s, R(0.8f, 1.7f) * s / slow, N() * 0.55f * s), 0.45f * s, R(0.9f, 1.7f) * s, R(2.8f, 5.6f) * slow, Dark * R(0.8f, 1.7f), 0.8f, 0.3f * s / slow, 1.1f, i % 2 == 0 ? Pic.Wisp : Pic.Billow /* single ones left in the sky would be balls */, 0.2f + t); }
        /* 4: sparks, burning pieces on smoking arms, and embers that float down last */
        for (int i = Some(26); i > 0; i--) { var d = new Vector3(N(), 0.2f + U(), N()).Normalized(); Sparks.Add(at + d * 0.5f * s, d * R(4, 15) * MathF.Sqrt(s), R(0.5f, 1.6f) * slow, R(0.02f, 0.05f) * MathF.Sqrt(s), Ember, 9, 9.8f, 0.7f, g + 0.05f, 0.05f); }
        for (int i = Some(14); i > 0; i--) { var d = new Vector3(N(), 0.5f + U(), N()).Normalized(); Sparks.Add(at + d * s, d * R(2, 5) * MathF.Sqrt(s), R(2, 4.2f) * slow, R(0.012f, 0.026f) * MathF.Sqrt(s), Ember, 6, 1.6f, 1.5f, g + 0.05f, 0.03f); }
        for (int i = Some(9); i > 0; i--) { var d = new Vector3(N(), 0.5f + U(), N()).Normalized(); Chunks.Add(at + d * 0.3f * s, d * R(4, 11) * MathF.Sqrt(s), R(0.05f, 0.16f) * s, Grey * R(0.6f, 1.6f), R(4, 8), g, U() < 0.4f ? 1 : 0); if (i % 3 == 0 && lone > 0.4f) Trails(at, d, s, slow); }
        /* 5: the ground: dust that runs out, and the burn that stays */
        if (low) { Ring(new Vector3(at.X, g, at.Z), 1.2f * s, 5.2f * MathF.Sqrt(s) + s, 0.6f * s, dust * 0.8f, Math.Max(5, (int)(14 * lone)), 0.6f, 1.8f * slow); Scorch(new Vector3(at.X, g, at.Z), Vector3.Up, 1.9f * s, 240, 1.6f); }
    }
    /// <summary>A blast is drawn larger the larger the one who makes it or is hit (web: rs in js/destroy.js, there up to 2.4 times): a tank that goes up at the feet of a hero 48 m tall is an event, not a spark. The rules know nothing of it.</summary>
    public static float Grown(float r) => r > 6 ? MathF.Min(7, MathF.Pow(r / 6, 0.7f)) : 1;
    public static float Grown(World w, int a, int b) { float r = 0; if (a >= 0 && a < w.Monsters.Count) r = w.Monsters[a].R; if (b >= 0 && b < w.Monsters.Count) r = MathF.Max(r, w.Monsters[b].R); if (r == 0 && w.Monsters.Count > 0) r = w.Monsters[0].R; return Grown(r); }
    /// <summary>Smoking arms that burning pieces draw behind them.</summary>
    void Trails(Vector3 at, Vector3 d, float s, float slow) { for (int j = 1; j < 6; j++) { float t = 0.07f * j; var v = d * 9 * MathF.Sqrt(s); Smoke(at + v * t - Vector3.Up * 4.9f * t * t, v * 0.12f, 0.16f * s, 0.5f * s * (1.1f - 0.1f * j), R(1.6f, 2.6f) * slow, Dark * 2, 0.8f, 0.2f, 0.8f, Pic.Billow, t); } }
    /// <summary>Dust that rolls outwards over the ground.</summary>
    public void Ring(Vector3 at, float r, float speed, float size, Color c, int n, float a, float life)
    { float q = U() * 6.28f; for (int i = 0, m = Many(n); i < m; i++) { float th = q + i * Num.Tau / m + N() * 0.2f; var d = new Vector3(MathF.Cos(th), 0, MathF.Sin(th)); var p = at + d * r * R(0.6f, 1); p.Y = Ground(p.X, p.Z) + 0.35f * size; if (i % 2 == 0) Veil(p, d * speed * R(0.7f, 1.3f), 0.8f * size, R(1.8f, 2.6f) * size, life * R(0.8f, 1.4f), c, 0.5f * a); Smoke(p, d * speed * R(0.6f, 1.2f) + Vector3.Up * 0.12f * speed, 0.55f * size, R(1.2f, 1.9f) * size, life * R(0.7f, 1.3f), c * R(0.85f, 1.1f), a, 0.05f * size, 0, U() < 0.65f ? Pic.Wisp : Pic.Billow, 0, 1.9f); } }
    /// <summary>A cloud where something broke. way: where it is pushed (may be zero).</summary>
    public void Dust(Vector3 at, float s, Vector3 way, Color? colour = null)
    {
        var c = colour ?? Tan; float slow = Math.Clamp(MathF.Sqrt(s / 2), 0.7f, 2.5f); for (int i = Many(7); i > 0; i--) { var d = new Vector3(N(), N() * 0.6f, N()); Smoke(at + d * 0.7f * s, d * 1.6f * MathF.Sqrt(s) + way * R(0.4f, 1), 0.5f * s, R(1, 1.7f) * s, R(1.6f, 3.2f) * slow, c * R(0.8f, 1.1f), 0.8f, -0.25f * s / slow, 0, i % 3 == 0 ? Pic.Wisp : Pic.Billow, 0, 1.6f); }
        float g = Ground(at.X, at.Z); for (int i = Many(8); i > 0; i--) { var d = new Vector3(N(), N(), N()); Chunks.Add(at + d * 0.5f * s, d * 2.6f * MathF.Sqrt(s) + way * R(0.5f, 1.4f), R(0.05f, 0.2f) * MathF.Sqrt(s), c * R(0.6f, 1.2f), R(5, 9), g, 0, 0, R(0.4f, 1)); }
    }
    /// <summary>Glowing crumbs that fall from a lump of land torn out of the ground (Scale/BitesView.cs); s: its size, everything goes by that, so that it looks the same at 50 km as at 5 m.</summary>
    public void Crumbs(Vector3 at, float s) { for (int i = Many(16); i > 0; i--) { float a = U() * 6.28f; var d = new Vector3(MathF.Cos(a), 0, MathF.Sin(a)); Sparks.Add(at + d * s * R(0.2f, 0.9f) + Vector3.Up * s * R(-0.1f, 0.5f), (d * R(0.05f, 0.4f) + Vector3.Up * R(0.5f, 1.3f)) * s, R(0.9f, 1.9f), s * R(0.010f, 0.026f), Ember, 5, 1.5f * s, 0.2f, 0, 0.04f); } }
    /// <summary>What a falling house pushes out: a wall of dust that rolls down the streets and stands for a while. r: half width of the heap, h: how high the mass stood.</summary>
    public void Curtain(Vector3 at, float r, float h, Vector3 way, Color? colour = null)
    {
        var c = colour ?? Tan; float s = Math.Clamp(0.42f * r + 0.05f * h, 1.5f, 16), sp = 4.5f * MathF.Sqrt(MathF.Max(2, h)) * 0.55f, life = Math.Clamp(3 + 0.35f * s, 3, 9); int m = Many(18 + 1.2f * r);
        for (int i = 0; i < m; i++) { float th = (i + U()) * Num.Tau / m; var d = new Vector3(MathF.Cos(th), 0, MathF.Sin(th)); float w = 1 + 0.9f * d.Dot(way); var p = at + d * r * R(0.5f, 1); p.Y = Ground(p.X, p.Z) + R(0.2f, 0.9f) * s; Smoke(p, d * sp * w * R(0.6f, 1.15f) + Vector3.Up * R(0.2f, 1.1f) * MathF.Sqrt(s), 0.7f * s, R(1.3f, 2.1f) * s, life * R(0.7f, 1.35f), c * R(0.75f, 1.08f), 0.92f, 0.05f * s, 0, i % 4 == 0 ? Pic.Rough : Pic.Billow, 0.25f * U(), 0.75f); }
        for (int i = m / 2; i > 0; i--) Smoke(at + new Vector3(N() * 0.8f * r, R(0.1f, 0.5f) * h, N() * 0.8f * r), new Vector3(N() * 2, R(1, 3.5f) * MathF.Sqrt(s), N() * 2), 0.8f * s, R(1.5f, 2.6f) * s, life * R(1, 1.6f), c * R(0.8f, 1.05f), 0.8f, 0.03f * s, 0, i % 3 == 0 ? Pic.Wisp : Pic.Billow, 0.5f * U(), 0.6f);
        for (int i = Many(1.2f * r + 12); i > 0; i--) { var d = new Vector3(N(), U() * 0.9f, N()); var p = at + new Vector3(d.X * r, 1, d.Z * r); Chunks.Add(p, d * R(2, 1.1f * sp), R(0.12f, 0.6f) * MathF.Sqrt(s) * 0.7f, c * R(0.55f, 1.1f), R(8, 14), Ground(p.X, p.Z), 0, 0, R(0.35f, 1)); } Shake?.Invoke(at, Num.Clamp01(r / 40));
    }
    readonly List<(Vector3 At, float Size, float Left, float Next)> smoulders = new(); readonly Decal[] hearths = new Decal[10];
    /// <summary>What a fire throws on the ground round it (no lamp), and what is left when it is out: a thread of smoke and now and then a spark, for half a minute.</summary>
    void Glows(float dt)
    {
        int k = 0; for (int i = 0; i < blazes.Count && k < hearths.Length; i++) { var b = blazes[i]; float far = b.At.DistanceTo(lens); if (far > 60 + 60 * b.Size) continue; var d = hearths[k++]; float r = 3.4f * b.Size + 1.5f, g = Ground(b.At.X, b.At.Z), high = MathF.Max(0, b.At.Y - g), live = Calm < 1 ? 1 : 1 + 0.12f * MathF.Sin(glowT * 7.3f + b.Phase) + 0.08f * MathF.Sin(glowT * 12.1f + 2 * b.Phase); d.Position = new Vector3(b.At.X, b.At.Y - 0.5f * high, b.At.Z); d.Size = new Vector3(2 * r, MathF.Max(1, 0.8f * r) + high, 2 * r); d.EmissionEnergy = (0.55f - 0.22f * Night) * live * MathF.Min(1, b.Age / 1.5f) * Num.Clamp01(b.Left / 3) / (1 + high / r); d.Visible = true; }
        for (; k < hearths.Length; k++) hearths[k].Visible = false; glowT = (glowT + dt) % 600; for (int i = 0; i < grooves.Length; i++) grooves[i].Quiet += dt; for (int i = 0; i < silent.Length; i++) silent[i] += dt;
        for (int i = smoulders.Count - 1; i >= 0; i--) { var q = smoulders[i]; q.Left -= dt; if (q.Left <= 0) { smoulders.RemoveAt(i); continue; } if ((q.Next -= dt) <= 0) { q.Next = R(0.7f, 1.3f) / MathF.Max(0.3f, Amount * Room); float m = MathF.Sqrt(q.Size); Smoke(q.At + new Vector3(N() * 0.5f * q.Size, 0.2f, N() * 0.5f * q.Size), new Vector3(N() * 0.15f, 0.9f * m, N() * 0.15f), 0.16f * q.Size, R(0.6f, 1.1f) * q.Size, R(3, 5) * m, Grey * R(0.9f, 1.5f), 0.36f * MathF.Min(1, q.Left / 10), 0.25f, 0, Pic.Wisp, 0, 0.4f); if (U() < 0.4f) Sparks.Add(q.At + new Vector3(N(), 0, N()) * 0.5f * q.Size, new Vector3(0.3f * N(), R(0.6f, 1.6f), 0.3f * N()), R(1, 2), 0.012f * m, Ember, 5, -0.5f, 0.8f, -1e9f, 0.03f); } smoulders[i] = q; }
    }
    float glowT;
    /// <summary>A place that burns for some seconds: flames, a column of smoke, embers. size: radius of the seat of the fire.</summary>
    /// <summary>What burns within r of a place goes out (what it burnt on has moved away).</summary>
    public void Quench(Vector3 at, float r) => blazes.RemoveAll(b => b.At.DistanceTo(at) < r);
    /// <summary>own: whose ray lit it (0 nobody, else monster + 1): the flames have that colour at first.</summary>
    public void Fire(Vector3 at, float size, float seconds, int own = 0) { for (int i = 0; i < blazes.Count; i++) if (blazes[i].At.DistanceTo(at) < 0.8f * MathF.Max(size, blazes[i].Size)) { var b = blazes[i]; b.Left = MathF.Max(b.Left, seconds); b.Size = MathF.Max(b.Size, MathF.Min(size, b.Size * 1.15f)); blazes[i] = b; return; } Seat(at, size, seconds, -1, 3, own); }
    void Seat(Vector3 at, float size, float seconds, int house, int kin, int own = 0) { if (blazes.Count >= 64) return; blazes.Add(new Blaze { At = at, Size = size, Left = seconds, Phase = U() * 9, Creep = R(3, 6), House = house, Kin = kin, Own = own }); Column(at, size, seconds); }
    // ---- fire in houses: it creeps from room to room along torn walls and upwards, and goes out where the room is gone
    Breaking town; World w0; static readonly Vector3[] Ways = { Vector3.Up, Vector3.Right, Vector3.Left, Vector3.Back, Vector3.Forward };
    House HouseAt(Vector3 p, float near) { if (town == null) return null; foreach (var h in town.Houses.Values) if (h.Count > 0 && p.X > h.X0 - near && p.X < h.X0 + h.Nx * h.Cx + near && p.Z > h.Z0 - near && p.Z < h.Z0 + h.Nz * h.Cz + near && p.Y > h.Y0 - near && p.Y < h.Y0 + h.Ny * h.Cy + near) return h; return null; }
    static bool Near(House h, Vector3 p, float d) { foreach (var w in Ways) { var q = p + w * d; if (h.Solid(q.X, q.Y, q.Z)) return true; q = p - w * d; if (h.Solid(q.X, q.Y, q.Z)) return true; } return h.Solid(p.X, p.Y, p.Z); }
    void Creep(ref Blaze b, float dt)
    {
        if (town == null || (b.Creep -= dt) > 0) return; b.Creep = R(3, 6.5f); if (b.At.Y - Ground(b.At.X, b.At.Z) < 1.5f && b.House < 0) return; var h = HouseAt(b.At, 3); if (h == null) { if (b.House >= 0 || b.At.Y - Ground(b.At.X, b.At.Z) > 3) b.Left = MathF.Min(b.Left, 1.2f); return; }
        b.House = h.Id; if (!Near(h, b.At, 2.5f)) { b.Left = MathF.Min(b.Left, 1.2f); return; }   // the floor it burnt on has fallen
        if (b.Kin <= 0 || b.Left < 3 || U() > 0.75f * Room) return; var way = Ways[U() < 0.4f ? 0 : 1 + (int)(U() * 3.99f)]; var to = b.At + way * (way.Y > 0 ? h.Cy : R(0.9f, 1.3f) * h.Cx); bool open = false; foreach (var o in Ways) if (o.Y == 0) { var q = to + o * h.Cx; if (h.Solid(to.X, to.Y, to.Z) && !h.Solid(q.X, q.Y, q.Z)) { to += o * 0.45f * h.Cx; open = true; break; } }
        if (!open && !(Near(h, to, 2.5f) && !h.Solid(to.X, to.Y, to.Z))) return; foreach (var x in blazes) if (x.At.DistanceTo(to) < 2.2f) return; Seat(to, Math.Clamp(b.Size * R(0.75f, 1.05f), 0.8f, 3), R(14, 28), h.Id, b.Kin - 1); Crept++;
    }
    // ---- smoke over the town: many fires close together make one column that is seen from afar and smoulders on when they are out
    struct Pillar { public Vector3 At; public float Force, Left, Next; } readonly List<Pillar> pillars = new(12); public bool Columns = true; public int Pillars => pillars.Count; public int Crept { get; private set; }
    void Column(Vector3 at, float size, float seconds)
    {
        for (int i = 0; i < pillars.Count; i++) { var p = pillars[i]; if (new Vector2(p.At.X - at.X, p.At.Z - at.Z).Length() > 45) continue; p.Force = MathF.Min(3.2f, p.Force + 0.25f * size); p.Left = MathF.Max(p.Left, seconds + 45); if (at.Y > p.At.Y) p.At.Y = Num.Lerp(p.At.Y, at.Y, 0.4f); pillars[i] = p; return; }
        if (pillars.Count >= 10) { int k = 0; for (int i = 1; i < pillars.Count; i++) if (pillars[i].Left < pillars[k].Left) k = i; pillars.RemoveAt(k); } pillars.Add(new Pillar { At = at, Force = 0.3f * size, Left = seconds + 45, Next = 2 });
    }
    void Rise(ref Pillar p, Vector3 eye, float dt)
    {
        p.Left -= dt; if ((p.Next -= dt) > 0 || p.Force < 0.7f || !Columns) return; float away = Num.Clamp01((eye.DistanceTo(p.At) - 25) / 90), k = MathF.Sqrt(p.Force) * Num.Clamp01(p.Left / 30); p.Next = Num.Lerp(R(0.5f, 0.7f), R(0.75f, 1.1f), away) /* close by the puffs are small: further apart they would be a row of balls */ / MathF.Max(0.85f, Amount) / MathF.Max(0.6f, Room); if (k < 0.2f) return;   // close by it would fill the picture: thinner and rarer there
        Smoke(p.At + new Vector3(N() * (1 + 2 * away), (0.4f + 0.6f * away) * (5 + 3 * k), N() * (1 + 2 * away)), new Vector3(1.7f + N() * 0.35f, (5.2f + 1.6f * k) * (0.7f + 0.3f * away) + N() * 0.4f, 0.8f + N() * 0.35f), (5 + 1.5f * k) * (0.6f + 0.4f * away), R(14, 20) * k * (0.45f + 0.55f * away), R(20, 26) * (0.6f + 0.4f * away), Dark * R(1.1f, 2.0f), 0.5f + 0.38f * away, 0.05f, p.Left > 45 ? (0.05f + 0.10f * Night) * MathF.Min(1.5f, p.Force) : 0 /* the fires under it still burn */, away < 0.8f && U() < 0.4f ? Pic.Wisp : Pic.Billow, 0, 0.03f);   // one wind for all
    }
    Vector3 lens, gaze;   // where the picture is taken from
    void Burn(ref Blaze b, float dt)
    {
        Creep(ref b, dt); b.Age += dt; b.Left -= dt; { var to = b.At - lens; float d = to.Length(), k = to.Dot(gaze) < 0.25f * d ? 0.35f /* not in the picture: enough for a glance back */ : Math.Clamp(50 * b.Size / MathF.Max(1, d), 0.4f, 1); b.Next -= k * dt; b.Smoke -= k * dt; } float s = b.Size, low = Num.Clamp01(b.Left / 3), slow = Math.Clamp(MathF.Sqrt(s), 0.7f, 2.2f); if (Night > 0.2f && U() < 9 * dt * Night) Sparks.Add(b.At + new Vector3(N() * 0.4f * s, 1.5f * s, N() * 0.4f * s), new Vector3(1.7f + N(), R(3, 7), 0.8f + N()) * slow, R(1.8f, 4), 0.03f * slow, Ember, 6, -0.5f, 0.3f, -1e9f, 0.02f);   // by night the sparks are seen, they go with the wind
        if (b.Next <= 0) { b.Next = 0.2f / MathF.Max(0.2f, Amount * Room); var p = b.At + new Vector3(N(), 0, N()) * 0.55f * s; float h = (U() < 0.3f ? R(1.9f, 2.7f) : R(0.7f, 1.7f)) * s * (0.35f + 0.65f * low); Puffs.Add(new Puff { X = p.X, Y = p.Y + 0.85f * h, Z = p.Z, Vy = 0.25f * h, Life = R(1, 1.7f), S0 = 0.42f * h, S1 = 0.6f * h, Tall = R(1.5f, 2.2f), Turn = 0.12f + N() * 0.30f, A = 0.12f, R = 0.05f, G = 0.045f, B = 0.04f, Heat = 1.15f, Pic = U() < 0.65f ? Pic.Flame : Pic.Lick, FadeIn = 0.25f, FadeOut = 0.5f, Start = U() * 64, Rate = 30 / slow, Soft = 0.3f * h, Own = b.Own == 0 ? 0 : b.Own + 0.98f * Num.Clamp01(1.25f - b.Age / 9) }); if (U() < 0.7f) Sparks.Add(p + Vector3.Up * h, new Vector3(N(), R(1.5f, 4), N()) * slow, R(0.8f, 2.2f), 0.02f * slow, Ember, 5, -0.8f, 0.8f, -1e9f, 0.03f); }
        if (b.Smoke <= 0) { b.Smoke = 0.85f * slow / MathF.Max(0.2f, Amount * Room);   /* about six puffs to a fire; the column over the town is made in Rise */ Smoke(b.At + new Vector3(N() * 0.3f * s, 1.7f * s, N() * 0.3f * s), new Vector3(N() * 0.2f, 1.3f * slow, N() * 0.2f), 0.7f * s, R(2.4f, 3.8f) * s, R(6, 10) * slow, Dark * R(0.7f, 1.3f), 0.85f, 0.55f, 1.6f * low, U() < 0.55f ? Pic.Wisp : Pic.Billow, 0, 0.35f); }
    }
    /// <summary>The white column a shell throws out of the sea: up fast, thin at the top, and down again as spray.</summary>
    public void Plume(Vector3 at, float s)
    {
        at.Y = MathF.Max(at.Y, 0); float up = 6.5f * MathF.Sqrt(s); for (int i = Many(7); i > 0; i--) { float k = U(); Puffs.Add(new Puff { X = at.X + N() * 0.25f * s, Y = 0.2f * s, Z = at.Z + N() * 0.25f * s, Vx = N() * 0.6f, Vy = up * (0.45f + 0.75f * k), Vz = N() * 0.6f, Life = R(1.2f, 1.9f) * MathF.Sqrt(s / 2), S0 = 0.28f * s, S1 = (0.95f - 0.4f * k) * s, Tall = 1.6f, Turn = N() * 0.15f, R = 0.9f, G = 0.94f, B = 0.96f, A = 0.9f, Lift = -7, Drag = 0.6f, FadeIn = 0.03f, FadeOut = 0.35f, Pic = k > 0.5f ? Pic.Wisp : Pic.Billow, Start = U() * 32, Rate = 5, Soft = 0.4f * s }); }
        for (int i = Many(3); i > 0; i--) { var d = new Vector3(N(), 0, N()); Smoke(at + d * 0.5f * s, d * 2 + Vector3.Up, 0.4f * s, R(0.9f, 1.3f) * s, R(1, 1.8f), White, 0.7f, -0.5f, 0, Pic.Billow, 0, 1.4f); }
    }
    /// <summary>One puff of a mountain that burns: thin and pale while it sleeps (heat 0), a dark column with fire at its foot when it breaks out (1). s: radius of its island.</summary>
    public void Crater(Vector3 at, float s, float heat)
    {
        var p = at + new Vector3(N(), 0, N()) * 0.04f * s; Smoke(p, new Vector3(0.05f * s + N() * 0.02f * s, Num.Lerp(0.10f, 0.56f, heat) * s * R(0.8f, 1.2f), 0.03f * s + N() * 0.02f * s), Num.Lerp(0.07f, 0.13f, heat) * s, Num.Lerp(0.26f, 0.80f, heat) * s * R(0.8f, 1.2f), Num.Lerp(7, 9, heat), (Grey * 3.2f).Lerp(Dark * R(1.2f, 2.2f), MathF.Min(1, 1.6f * heat)), Num.Lerp(0.42f, 0.92f, heat), 0, 0.5f * heat, U() < 0.3f ? Pic.Wisp : Pic.Billow, 0, 0.28f); if (heat < 0.25f) return;
        float high = R(0.12f, 0.26f) * s * heat; Puffs.Add(new Puff { X = p.X, Y = p.Y + 0.6f * high, Z = p.Z, Vy = 0.8f * high, Life = R(0.8f, 1.4f), S0 = 0.5f * high, S1 = 0.8f * high, Tall = 2, Turn = N() * 0.12f, A = 0.12f, R = 0.05f, G = 0.045f, B = 0.04f, Heat = 1.3f, Pic = U() < 0.65f ? Pic.Flame : Pic.Lick, FadeIn = 0.2f, FadeOut = 0.5f, Start = U() * 64, Rate = 14, Soft = 0.3f * high });
        for (int i = Many(3); i > 0; i--) Sparks.Add(p, new Vector3(N() * 0.22f, R(0.35f, 0.75f), N() * 0.22f) * s, R(1.4f, 2.6f), 0.006f * s, Ember, 6, 0.32f * s, 0.1f, -1e9f, 0.05f);
    }
    /// <summary>The breath of a giant whale: up fast, a thin fan, gone within three seconds (Plume stands for seventeen at that size, while the whale is long elsewhere).</summary>
    public void Spout(Vector3 at, float s) { for (int i = Many(5); i > 0; i--) { float k = U(); Smoke(at, new Vector3(N() * 0.10f, 0.55f + 0.7f * k, N() * 0.10f) * s, 0.10f * s, (0.30f + 0.22f * k) * s, R(1.6f, 2.8f), White, 0.55f, -0.35f * s, 0, Pic.Wisp, 0.12f * i, 0.8f); } }
    /// <summary>A glowing rock it throws out; where that comes down in the sea a white column stands up.</summary>
    public void Bomb(Vector3 at, float s)
    {
        float a = U() * Num.Tau, out_ = R(0.35f, 0.8f) * s, up = R(0.55f, 0.85f) * s, g = 0.42f * s, t = 2 * up / g; var v = new Vector3(MathF.Cos(a) * out_, up, MathF.Sin(a) * out_); Sparks.Add(at, v, t, 0.020f * s, Ember, 8, g, 0, -1e9f, 0.04f);
        for (int k = 1; k < 5; k++) { float q = 0.16f * k * t; Smoke(at + v * q + Vector3.Down * 0.5f * g * q * q, Vector3.Zero, 0.018f * s, 0.085f * s, R(1.4f, 2.2f), Dark * 1.6f, 0.5f, 0, 0.5f, Pic.Wisp, q, 0.3f); }
        var fall = at + new Vector3(v.X, 0, v.Z) * t; if (Ground(fall.X, fall.Z) < 0) Smoke(new Vector3(fall.X, 0.05f * s, fall.Z), Vector3.Up * 0.05f * s, 0.05f * s, 0.15f * s, 2.2f, White, 0.8f, 0, 0, Pic.Billow, t, 0.6f);
    }
    /// <summary>White steam, for example where the ray meets water (the water itself is Sea/Splashes).</summary>
    public void Steam(Vector3 at, float s) { for (int i = Many(2); i > 0; i--) Smoke(at + new Vector3(N(), 0.2f * U(), N()) * 0.7f * s, new Vector3(N() * s, R(1.5f, 3.4f) * MathF.Sqrt(s), N() * s), 0.6f * s, R(1.6f, 2.8f) * s, R(1.8f, 3.6f), White, 0.6f, 0.8f, 0, U() < 0.5f ? Pic.Wisp : Pic.Billow, 0, 1); }
    /// <summary>Gun flash and the puff that a gun leaves; size is the bore times about 20.</summary>
    public void Muzzle(Vector3 at, Vector3 dir, float s, bool dust = true)
    {
        Puffs.Add(new Puff { X = at.X + dir.X * 0.7f * s, Y = at.Y + dir.Y * 0.7f * s, Z = at.Z + dir.Z * 0.7f * s, Vx = dir.X, Vy = dir.Y, Vz = dir.Z, Life = 0.09f, S0 = 0.55f * s, S1 = 0.75f * s, Tall = 0.7f, Heat = 5, Pic = Pic.Gun, FadeOut = 0.4f, Stretch = 0.5f * s, Soft = 0.2f * s, Drag = 0 }); Flash(at + dir * 0.3f * s, 0.9f * s, 0.07f, 1); Light(at + dir * s, 9 * s, new Color(1, 0.75f, 0.45f), 4, 0.12f);
        for (int i = Many(4); i > 0; i--) { var side = new Vector3(N(), N(), N()); Smoke(at + dir * R(0.3f, 1.4f) * s, dir * R(1, 5) * s + side * s, 0.25f * s, R(0.6f, 1.1f) * s, R(0.9f, 2), Grey * 2.4f, 0.55f, 0.2f, 0.5f, Pic.Wisp, 0, 3); } if (!dust) return; float q0 = U() * 6; for (int i = 0, m = Many(9); i < m; i++) { float th = q0 + i * Num.Tau / m; var o = new Vector3(MathF.Cos(th), 0, MathF.Sin(th)); var p = at + o * R(0.4f, 1.1f) * s; p.Y = Ground(p.X, p.Z) + 0.12f * s; Veil(p, o * R(1.5f, 3.2f) * s + dir * s, 0.4f * s, R(0.8f, 1.3f) * s, R(0.9f, 1.8f), Tan * R(0.9f, 1.1f), 0.34f); }
    }
    /// <summary>A shell or bullet that glows on its way.</summary>
    public void Shot(Vector3 at, Vector3 v, float seconds, float width, Color? c = null) => Sparks.Add(at, v, seconds, width, c ?? new Color(1, 0.6f, 0.25f), 14, 0, 0, -1e9f, 0.022f);
    /// <summary>What a launcher throws out behind when a rocket leaves.</summary>
    public void Backblast(Vector3 at, Vector3 dir, float s) { for (int i = Many(7); i > 0; i--) Smoke(at, (dir * R(2, 7) + new Vector3(N(), R(0, 0.6f), N())) * s, 0.4f * s, R(1.2f, 2) * s, R(1.4f, 3), Grey * 3.4f, 0.75f, 0.3f, 0.8f, U() < 0.5f ? Pic.Wisp : Pic.Billow, 0, 2.2f); }
    static Color Tone((float R, float G, float B) c) => new(c.R, c.G, c.B);
    /// <summary>What lies about and is a piece of a monster: number of the food, and whose flesh it is (told by DebrisView).</summary>
    public readonly Dictionary<int, Species> Meat = new();
    /// <summary>Dark drops and a short mist out of a wound (only with Gore on; the caller asks).</summary>
    /* for pictures: how often flesh has flown, and where last */ public int Sprays { get; private set; } public Vector3 Sprayed { get; private set; }
    public void Spray(Vector3 at, Vector3 way, float r, in Core.Body.Blood b)
    { Sprayed = at; Sprays++;
        var d = way.Normalized(); float s = MathF.Sqrt(r); Smoke(at + d * 0.5f * r, d * 1.6f * s, 0.12f * r, R(0.3f, 0.5f) * r, 0.5f + 0.12f * s, Tone(b.Mist), 0.55f, -2, 0, Pic.Wisp, 0, 2);
        for (int i = 0; i < 2; i++) Smoke(at + d * R(0.3f, 0.7f) * r, (d + new Vector3(N(), U(), N()) * 0.5f) * R(1, 2.6f) * s, 0.08f * r, R(0.22f, 0.36f) * r, 0.45f + 0.10f * s, Tone(b.Mist), 0.75f, -3, 0, Pic.Wisp, 0, 2);
        for (int i = Many(11); i > 0; i--) Chunks.Add(at + d * 0.5f * r, (d + new Vector3(N(), 0.4f + U(), N()) * 0.6f) * R(1.4f, 5) * s, R(0.012f, 0.05f) * r, Tone(b.Drop), R(2, 4), Ground(at.X, at.Z), 0, 0.6f);
    }
    /// <summary>One monster has swallowed another: what still runs out between its jaws is the other's.</summary>
    void Gulped(Monster by, Monster gone) { var ahead = new Vector3(MathF.Sin(by.Yaw), 0, MathF.Cos(by.Yaw)); var at = new Vector3(by.X, by.Y + 1.9f * by.R, by.Z) + ahead * 1.05f * by.R; float r = MathF.Min(by.R, 1.2f * gone.R); var b = Core.Body.Blood.Of(gone.Species); float q = MathF.Sqrt(by.R), g = Ground(at.X, at.Z); var side = new Vector3(ahead.Z, 0, -ahead.X); Sprayed = at; Sprays++;
        for (int i = Many(46); i > 0; i--) { float u = N(); Chunks.Add(at + side * u * 0.35f * by.R + Vector3.Up * N() * 0.08f * by.R, (ahead * R(0.2f, 1) + side * u * 0.7f + Vector3.Up * R(-0.2f, 0.7f)) * R(1, 3) * q, R(0.012f, 0.042f) * r, Tone(b.Drop) * R(0.45f, 0.8f), R(1.6f, 3), g, 0, 0.6f, R(0.6f, 1)); }   /* many small drops along the whole lip */
        for (int i = Many(9); i > 0; i--) { float u = N(); Smoke(at + side * u * 0.4f * by.R, (ahead * R(0.1f, 0.6f) + side * u * 0.3f) * q, 0.07f * r, R(0.2f, 0.36f) * r, R(0.5f, 0.9f), Tone(b.Mist) * 0.5f, R(0.3f, 0.48f), -6, 0, Pic.Wisp, 0.12f * U(), 1.2f); }   /* and a thin veil that sinks */ Splatter(at, ahead, r, 1, Core.Body.Blood.Of(gone.Species)); }
    /// <summary>For pictures: how many bites, and the last.</summary>
    public int Chews { get; private set; } public Vector3 Chewed { get; private set; }
    /// <summary>One bite through something small (KaijuView.Chewed): what flies out of the mouth depends on what is in it and on whose mouth it is. s: radius of the morsel in metres.</summary>
    public void Crumbs(Monster who, Vector3 at, float s, FoodKind kind)
    {
        Chews++; Chewed = at; s = Math.Clamp(s, 0.05f * who.R, 0.45f * who.R); float q = MathF.Sqrt(s), g = Ground(at.X, at.Z); var out1 = new Vector3(MathF.Sin(who.Yaw), 0.1f, MathF.Cos(who.Yaw)); var with = new Vector3(who.Vx, 0, who.Vz) * 0.6f;
        bool metal = kind is FoodKind.Car or FoodKind.Truck or FoodKind.Tank or FoodKind.Lamp or FoodKind.Boat or FoodKind.Police, plant = kind is FoodKind.Tree or FoodKind.Bench, stone = kind is FoodKind.Debris or FoodKind.Rock, robot = who.Species == Species.Ferrox, flesh = !metal && !plant && !stone; var inside = Core.Body.Blood.Red; if (kind == FoodKind.Debris && Meat.TryGetValue(who.Ate.Food, out var whose)) { inside = Core.Body.Blood.Of(whose); stone = false; flesh = !(metal = inside.Oil); }
        Vector3 Way(float wild, float up) => (out1 * R(0.2f, 1) + new Vector3(N(), up * U(), N()) * wild) * R(1.6f, 4.2f) * q + with;
        if (metal || robot && !flesh) for (int i = Many(robot ? 9 : 4); i > 0; i--) Sparks.Add(at, Way(1.1f, 0.9f) * 1.5f, R(0.3f, 0.8f), R(0.010f, 0.022f) * q, Ember, 9, 9.8f, 0.3f, g + 0.02f, 0.035f);
        if (robot && flesh) for (int i = Many(3); i > 0; i--) Sparks.Add(at, Way(0.8f, 0.8f) * 1.4f, R(0.2f, 0.5f), R(0.008f, 0.016f) * q, Ember, 7, 9.8f, 0.3f, g + 0.02f, 0.03f);
        var tint = metal ? new Color(0.33f, 0.34f, 0.36f) : plant ? new Color(0.27f, 0.19f, 0.10f) : stone ? Tan : new Color(0.30f, 0.25f, 0.21f); bool blood = flesh && Ui.UiSettings.Gore; if (blood) tint = Tone(inside.Drop);
        for (int i = Many(robot ? 5 : who.Species == Species.Gormaul ? 8 : 4); i > 0; i--) Chunks.Add(at + new Vector3(N(), N(), N()) * 0.3f * s, Way(0.9f, 0.9f), R(0.05f, 0.16f) * s * (who.Species == Species.Gormaul ? 1.5f : 1), tint * R(0.7f, 1.3f), R(2, 4), g, 0, metal ? 1 : 0, R(0.25f, 0.9f));
        if (plant) for (int i = Many(5); i > 0; i--) Chunks.Add(at, Way(1.3f, 1) * 0.7f, R(0.05f, 0.1f) * s, new Color(0.17f, 0.27f, 0.09f) * R(0.7f, 1.4f), R(2, 4), g, 0, 0, 0.12f);
        if (blood) Smoke(at, out1 * 1.2f * q + with, 0.3f * s, R(0.7f, 1.1f) * s, 0.45f, Tone(inside.Mist), 0.45f, -2, 0, Pic.Wisp, 0, 2);
        else if (inside.Oil && Ui.UiSettings.Gore) Spray(at, out1, 1.5f * s, inside);
        else if (stone || who.Species is Species.Gormaul or Species.Skritch) Smoke(at, out1 * 0.8f * q + with, 0.4f * s, R(0.9f, 1.4f) * s * (who.Species == Species.Gormaul ? 1.5f : 1), 0.9f, Tan, 0.5f, -0.8f, 0, Pic.Wisp, 0, 1.6f);
        if (who.Species == Species.Deepmaw)   // its mouth is always wet
        {
            float w1 = MathF.Sqrt(who.R); for (int i = Many(14); i > 0; i--) Sparks.Add(at, (out1 * R(0.1f, 1) + new Vector3(N(), 1.1f * U(), N()) * 1.1f) * R(1.8f, 4.6f) * w1 * 0.7f + with, R(0.4f, 0.9f), R(0.012f, 0.03f) * w1, new Color(0.75f, 0.88f, 0.92f), 1.5f, 9.8f, 0.3f, g + 0.02f, 0.03f, R(6, 14));
            for (int i = 0; i < 2; i++) Smoke(at, out1 * R(0.8f, 2) * w1 + with + new Vector3(N(), U(), N()) * 0.5f * w1, 0.10f * who.R, R(0.28f, 0.42f) * who.R, 0.55f, new Color(0.72f, 0.82f, 0.85f), 0.42f, -2, 0, Pic.Wisp, 0, 2);
        }
    }
    float grind;
    /// <summary>The grinder of FERROX while something is in it (Mover.Grinding, 0 to 1): a steady stream of sparks from the mouth.</summary>
    void Grind(float dt)
    {
        if ((grind -= dt) > 0) return; grind = 0.03f; foreach (var v in KaijuView.Live) if (v.Visible && v.Mover is { Grinding: > 0.1f } mv)
        { var p = mv.MouthAt; var at = new Vector3(p.X, p.Y, p.Z); float q = MathF.Sqrt(mv.Scale), g = Ground(at.X, at.Z); var way = new Vector3(MathF.Sin(mv.Yaw), 0, MathF.Cos(mv.Yaw)); for (int i = Many(3 * mv.Grinding); i > 0; i--) Sparks.Add(at, (way * R(0.3f, 1.2f) + new Vector3(N(), N() * 0.8f - 0.2f, N()) * 0.8f) * R(2, 5) * q, R(0.25f, 0.7f), R(0.008f, 0.018f) * q, Ember, 9, 9.8f, 0.3f, g + 0.02f, 0.035f); }
    }
    /// <summary>One puff of the tail of a rocket; call it every few metres.</summary>
    public void Trail(Vector3 at, float s) { Smoke(at, new Vector3(N(), N(), N()) * 0.3f * s, 0.35f * s, R(1.1f, 1.7f) * s, R(2.2f, 3.6f), Grey * 3.4f, 0.8f, 0.1f, 0.6f, Pic.Wisp); Flash(at, 0.5f * s, 0.07f, 3); }
    /// <summary>What a foot comes down on.</summary>
    enum Floor : byte { Street, Earth, Sand, Snow, Wet }
    Floor Under(World w, float x, float z) { if (Wetness > 0.35f) return Floor.Wet; if (Snowy > 0.4f) return Floor.Snow; if (w.Town is { } t && t.Paved(x, z) && !t.Meadow(x, z)) return Floor.Street; return w.Island.Inland(x, z) < 34 && w.Island.HeightAt(x, z) < 3 ? Floor.Sand : Floor.Earth; }
    static readonly Color[] Soil = { new(0.44f, 0.42f, 0.39f), new(0.30f, 0.22f, 0.14f), new(0.72f, 0.61f, 0.42f), new(0.90f, 0.93f, 0.97f), new(0.62f, 0.66f, 0.70f) }; static readonly float[] Thick = { 0.75f, 1, 1.35f, 1.5f, 0.5f };
    /// <summary>A foot comes down. What flies up is the ground's: thin grey dust and grit off a street, clods and blades of grass out of a lawn, a curtain of sand, a burst of snow, drops when it rains. How much of it, how far and how long: the foot's.</summary>
    public void Foot(Vector3 at, float r, World w = null)
    {
        if (r < 0.7f) return; var floor = w == null ? Floor.Street : Under(w, at.X, at.Z); int f = (int)floor; var c = Soil[f]; float big = Num.Smooth(1.2f, 9, r), z = 0.3f * r, root = MathF.Sqrt(r), sp = 1.1f * root + 0.3f * r, life = 0.7f + 0.45f * root, q = U() * 6.28f, thick = Thick[f]; int m = Many((3 + 7 * big) * thick);
        for (int i = 0; i < m; i++) { float th = q + i * Num.Tau / m; var d = new Vector3(MathF.Cos(th), 0, MathF.Sin(th)); var p = at + d * 0.25f * r; p.Y = Ground(p.X, p.Z) + 0.16f * r; Veil(p, d * sp * R(0.5f, 1.1f), 0.7f * z, R(1.2f, 1.9f) * z, life * R(0.7f, 1.2f), c * R(0.9f, 1.1f), (0.17f + 0.20f * big) * thick); }
        if (r > 4) for (int i = Many(3 * big * thick); i > 0; i--) { var d = new Vector3(N(), 0, N()); Smoke(at + d * 0.5f * r + Vector3.Up * 0.15f * r, d * sp * 0.5f + Vector3.Up * R(0.15f, 0.4f) * root, 0.2f * r, R(0.4f, 0.75f) * r, life * R(1.4f, 2.4f), c * R(0.85f, 1.05f), 0.22f * thick, 0.05f, 0, Pic.Wisp, 0, 1.5f); }   // a giant's step hangs in the air
        int loose = Many(floor switch { Floor.Street => 1 + 5 * big, Floor.Earth => 4 + 5 * big, Floor.Sand => 2, Floor.Snow => 5 + 3 * big, _ => 0.1f }); for (int i = floor == Floor.Wet ? 0 : loose; i > 0; i--)
        {
            float a = U() * 6.28f; var d = new Vector3(MathF.Cos(a), 0, MathF.Sin(a)); var p = at + d * 0.35f * r; p.Y = Ground(p.X, p.Z) + 0.05f * r; var v = d * sp * R(0.35f, 1) + Vector3.Up * R(0.7f, 1.9f) * root; float s = R(0.02f, 0.06f) * MathF.Pow(r, 0.8f); bool blade = floor == Floor.Earth && U() < 0.45f; Chunks.Add(p, v, blade ? 0.6f * s : s, blade ? new Color(0.10f, 0.19f, 0.045f) * R(0.7f, 1.3f) : c * (floor == Floor.Street ? 0.5f : 0.75f) * R(0.7f, 1.2f), R(2, 4), Ground(p.X, p.Z), 0, 0, blade ? 0.12f : 0.6f, false, blade ? R(2, 5) : 1);
        }
        if (floor is Floor.Wet or Floor.Sand or Floor.Snow) for (int i = Many(floor == Floor.Wet ? 9 + 10 * big : 6 + 5 * big); i > 0; i--) { float a = U() * 6.28f; var d = new Vector3(MathF.Cos(a), 0, MathF.Sin(a)); var p = at + d * 0.35f * r; float g = Ground(p.X, p.Z); p.Y = g + 0.05f * r; Sparks.Add(p, d * sp * R(0.5f, 1.1f) + Vector3.Up * R(0.8f, 2.2f) * root, R(0.4f, 0.9f) * MathF.Sqrt(root), 0.006f * MathF.Pow(r, 0.7f), c, (floor == Floor.Wet ? 1.1f : 0.8f) * (1 - 0.7f * Night), 9.8f, 0.3f, g, 0.035f); }
    }
    /// <summary>What tracks and wheels throw up behind them; k 0..1.</summary>
    public void TrackDust(Vector3 at, float k) => Veil(at, new Vector3(N(), 0, N()) * 0.7f, 0.7f, R(1.5f, 2.3f), R(1.4f, 2.4f), Tan * R(0.9f, 1.1f), 0.32f * k);
    /// <summary>Dust that the wind of a rotor drives outwards over the ground; k 0..1.</summary>
    public void Wash(Vector3 at, float k) { float th = U() * 6.28f; var d = new Vector3(MathF.Cos(th), 0, MathF.Sin(th)); var p = at + d * R(3, 6); p.Y = Ground(p.X, p.Z) + 0.6f; Veil(p, d * R(6, 11), 1.2f, R(2.5f, 4), R(1, 1.8f), Tan * R(0.9f, 1.1f), 0.35f * k); }
    /// <summary>Thin dust, wide and low.</summary>
    void Veil(Vector3 at, Vector3 v, float s0, float s1, float life, Color c, float a) => Puffs.Add(new Puff { X = at.X, Y = at.Y, Z = at.Z, Vx = v.X, Vy = 0.08f * s1, Vz = v.Z, Life = life, S0 = s0, S1 = s1, Tall = 0.55f, Turn = N() * 0.25f, R = c.R, G = c.G, B = c.B, A = a, Drag = 2.2f, FadeIn = 0.08f, FadeOut = 0.12f, Pic = Pic.Wisp, Start = U() * 32, Rate = 5, Soft = 0.8f * s1 });

    /// <summary>The heat ray for this frame. id: who breathes (0..3); n: the way out of the surface it stands on. Called every frame while it burns.</summary>
    readonly float[] silent = { 9, 9, 9, 9 }, shed = new float[4], rayT = new float[4], rayFire = new float[4]; readonly Vector3[] rayLast = new Vector3[4];
    public void RayAt(int id, Vector3 from, Vector3 dir, float len, float r, int level, Species who, RayHit hit, Vector3 n, float dt)
    {
        id &= 3; float w = Radius(r, level); var hue = Hue(who); var drop = Ember.Lerp(hue, who == Species.Deepmaw ? 0.35f : who == Species.Gormaul ? 0.2f : 0.75f); rays[id].Set(from, dir, len, w, level, hue, who); var at = from + dir * len; float sp = 6 * MathF.Sqrt(w), slow = Math.Clamp(MathF.Sqrt(w / 2.2f), 0.6f, 2.4f), g = Ground(at.X, at.Z);
        rays[id].Ground = Ground; rays[id].Night = Night; Sparks.Add(from + dir * 0.25f * w, dir * 0.01f, 0.05f, (who == Species.Skritch ? 0.3f : 0.6f) * w, hue, 4 * MathF.Max(0.3f, Calm), 0, 0, -1e9f, 0); /* the mouth itself */ if ((shed[id] -= dt) <= 0)   // the air it runs through boils off it and rises
        { shed[id] = 0.05f / MathF.Max(0.4f, Amount); float k = R(0.05f, 1) * MathF.Min(len, rays[id].Reach); var p = from + dir * k + Vector3.Up * 0.6f * w; Smoke(p, dir * 2.5f * sp * U() + new Vector3(N() * 0.3f, R(0.5f, 1.2f), N() * 0.3f) * sp * 0.5f, 0.45f * w, R(1, 1.7f) * w, R(0.6f, 1.1f) * slow, White.Lerp(hue, 0.35f) * (1 - 0.75f * Night), 0.17f, 0.5f * sp, 0, Pic.Wisp, 0, 0.8f); if (who == Species.Deepmaw) Sparks.Add(p + new Vector3(N(), N() - 0.6f, N()) * 0.5f * w, dir * R(20, 45) * MathF.Sqrt(w) + new Vector3(N(), N(), N()) * sp * 0.7f, R(0.15f, 0.4f), R(0.02f, 0.05f) * MathF.Sqrt(w), hue, 7, 0, 1.5f, -1e9f, 0.05f); }
        if (who == Species.Gormaul && U() < 0.5f) { float k = U() * len; Sparks.Add(from + dir * k + new Vector3(N(), N(), N()) * 0.5f * w, dir * R(8, 22) + new Vector3(N(), N(), N()) * 3, R(0.6f, 1.4f), R(0.04f, 0.09f) * MathF.Sqrt(w), hue, 8, 14, 0.2f, Ground(from.X + dir.X * k, from.Z + dir.Z * k) + 0.05f, 0.05f); }   // molten lumps fall out of it
        if (who == Species.Skritch && U() < 0.6f) { float k = U() * len; Sparks.Add(from + dir * k, new Vector3(N(), N(), N()).Normalized() * R(5, 14) * MathF.Sqrt(w), R(0.08f, 0.2f), R(0.03f, 0.06f) * MathF.Sqrt(w), hue, 9, 0, 0, -1e9f, 0.07f); }   // sparks leap off it
        if (who == Species.Gormaul) Flash(from + dir * 0.2f * w, 1.5f * w, 0.05f, 0.12f); if (hit == RayHit.None) return; if ((rayT[id] -= dt) > 0) return; rayT[id] = 1 / 18f / MathF.Max(0.35f, Amount * (0.5f + 0.5f * Room)); var out1 = (n - dir * 0.6f).Normalized(); Vector3 a = MathF.Abs(n.Y) > 0.9f ? Vector3.Right : Vector3.Up, sx = a.Cross(n).Normalized(), sy = n.Cross(sx);
        if (hit == RayHit.Sea) { Steam(at, 1.3f * w); if (U() < 0.12f) Water?.Invoke(at.X, at.Z, 0.8f * w, 0.8f); return; }
        if (silent[id] > 0.4f) { Flash(at + n * w, 4.2f * w, 0.14f, 1.8f); for (int i = Many(6); i > 0; i--) { var d = (out1 * 0.6f + sx * N() + sy * N()).Normalized(); var p = at + n * 0.4f * w + d * 0.5f * w; Puffs.Add(new Puff { X = p.X, Y = p.Y, Z = p.Z, Vx = d.X * sp, Vy = d.Y * sp + 0.4f * sp, Vz = d.Z * sp, Life = R(0.9f, 1.5f) * slow, S0 = 0.7f * w, S1 = R(1.4f, 2.2f) * w, Turn = N(), Spin = N() * 0.4f, R = 0.075f, G = 0.066f, B = 0.06f, A = 1, Heat = 2, Lit = 34, Pic = Pic.Rough, FadeOut = 0.55f, Rate = 0.9f, Drag = 2.2f, Lift = 0.3f * w, Soft = 0.4f * w }); } if (hit == RayHit.Ground) Ring(new Vector3(at.X, g, at.Z), 1.2f * w, 1.6f * sp + 2 * w, 0.7f * w, Tan * 0.8f, 14, 0.6f, 1.4f * slow); for (int i = Many(22); i > 0; i--) Sparks.Add(at + n * 0.4f * w, (out1 * R(0.4f, 1.6f) + sx * N() + sy * N()) * sp * R(1, 2.4f), R(0.6f, 1.6f) * slow, R(0.03f, 0.07f) * MathF.Sqrt(w), drop, 11, 9.8f, 0.25f, g + 0.03f, 0.05f); Shake?.Invoke(at, Num.Clamp01(w / 8)); }   // it strikes
        silent[id] = 0;
        Flash(at + n * 0.5f * w, R(3.4f, 4.6f) * w, 0.10f, 0.9f); Sparks.Add(at + n * 0.3f * w, n * 0.01f, 0.08f, 1.1f * w, hue, 3.5f * MathF.Max(0.3f, Calm), 0, 0, -1e9f, 0);
        for (int i = 2; i > 0; i--) { float q = U() * 6.28f; var side = sx * MathF.Cos(q) + sy * MathF.Sin(q); var v = (out1 * R(0.25f, 0.7f) + side * R(0.6f, 1.1f)) * sp * 1.3f; var p = at + n * 0.3f * w + side * 0.5f * w; Puffs.Add(new Puff { X = p.X, Y = p.Y, Z = p.Z, Vx = v.X, Vy = v.Y, Vz = v.Z, Life = R(0.7f, 1.2f) * slow, S0 = 0.6f * w, S1 = R(1.1f, 1.8f) * w, Turn = U() * 6.28f, Spin = N(), R = 0.06f, G = 0.05f, B = 0.045f, A = 0.9f, Heat = 2.2f, Lit = 24, Pic = Pic.Rough, FadeOut = 0.45f, Rate = 0.85f, Drag = 2, Lift = 2.4f, Soft = 0.5f * w, /* what burns there burns as fire does; only the heart has the colour of the ray */ Own = i == 2 && U() < 0.5f ? 1.75f + (int)who : 0 }); }
        for (int i = Many(5); i > 0; i--) { var v = (out1 * R(0.4f, 1.2f) + sx * N() * 0.8f + sy * N() * 0.8f) * sp * R(0.7f, 1.8f); Sparks.Add(at + n * 0.3f * w, v, R(0.7f, 1.8f) * slow, R(0.02f, 0.07f) * MathF.Sqrt(w), drop, 10, 9.8f, 0.25f, g + 0.03f, 0.045f); }
        if (U() < 0.4f) Chunks.Add(at + n * 0.4f * w, (out1 + sx * N() + sy * N()) * sp * 0.7f, R(0.08f, 0.26f) * w, Grey, R(4, 7), g, 1.4f);
        if (U() < 0.6f * Thin) Smoke(at + n * 0.8f * w + (Vector3.Up * 0.5f + sx * N() * 0.6f) * w, n * sp * 0.25f + (sx * N() + sy * N()) * 0.35f * sp + Vector3.Up * R(1, 3.4f) * slow, 0.5f * w, R(1.2f, 2.5f) * w, R(3.5f, 7) * slow, Dark * R(0.8f, 1.8f), 0.85f, 0.6f, 1.2f, U() < 0.55f ? Pic.Wisp : Pic.Billow, 0, 0.5f);   /* many smaller ones: large ones on one spot grow into one brown egg */
        rayFire[id] -= 1 / 18f; if (hit != RayHit.Body) Carve(id, at, n, w); float moved = at.DistanceTo(rayLast[id]); if (moved > 1.7f * w || rayFire[id] <= 0) { rayFire[id] = 1.4f; rayLast[id] = at; if (hit != RayHit.Body) { Scorch(at, n, 3 * w, 80); if (U() < 0.8f) Fire(at + n * 0.15f * w - (hit == RayHit.Wall ? Vector3.Up * 0.3f * w : Vector3.Zero), Math.Clamp(R(0.35f, 0.85f) * w, 0.5f, 6), R(13, 24)); } }
    }

    // ---- every frame ----------------------------------------------------------------------------------------------
    /// <summary>Turns what happened in the rules into effects.</summary>
    readonly int[] felt = new int[64]; Core.Combat.Brawl fight; World fightOf;
    /// <summary>Hard hits between monsters, at the place where they land (fight lane): a burst of dust as wide as the blow was hard, blood or sparks, and dust from under the feet.</summary>
    void Hits(World w)
    {
        if (fightOf != w) { fightOf = w; fight = null; Array.Clear(felt); foreach (var s in w.Systems) if (s is Core.Combat.Brawl q) fight = q; } var b = w.Match?.Brawl as Core.Combat.Brawl ?? w.Fights ?? fight; if (b == null) return; Moving(w, b, World.Dt); Jaws(w, b, World.Dt);
        foreach (var m in w.Monsters)
        {
            if (b[m.Id] is not { } f) continue; if (m.Alive && Ui.UiSettings.Gore) Drip(m, f.Health, World.Dt); if (felt[m.Id & 63] == f.Hurts) continue; felt[m.Id & 63] = f.Hurts; if (!m.Alive || f.HurtForce < 0.05f) continue;
            float r = m.R, k = f.HurtForce, s = MathF.Sin(m.Yaw), c = MathF.Cos(m.Yaw), size = (0.1f + 0.2f * k) * r; var (side, up, ahead) = f.HurtPart switch { Core.Combat.Part.Head => (0f, 1.95f, 0.75f), Core.Combat.Part.ArmL => (0.6f, 1.35f, 0.25f), Core.Combat.Part.ArmR => (-0.6f, 1.35f, 0.25f), Core.Combat.Part.LegL => (0.4f, 0.55f, 0f), Core.Combat.Part.LegR => (-0.4f, 0.55f, 0f), Core.Combat.Part.Tail => (0, 0.7f, -1.3f), _ => (0, 1.25f, 0.2f) };
            var way = new Vector3(f.HurtDx, 0, f.HurtDz); var at = new Vector3(m.X + c * side * r + s * ahead * r, m.Y + up * r, m.Z - s * side * r + c * ahead * r) - way * 0.45f * r; bool metal = m.Species == Species.Ferrox; Struck++;
            bool bitten = b[f.HurtBy]?.Attack is Core.Combat.Attack.Chomp or Core.Combat.Attack.Quick or Core.Combat.Attack.Throw or Core.Combat.Attack.Seize; if (bitten && (uint)f.HurtBy < (uint)w.Monsters.Count && MouthOf(w.Monsters[f.HurtBy]) is { } teeth && teeth.DistanceTo(at) < 1.6f * r) at = teeth; /* it comes off between the teeth, not in the middle of the part */ StruckAt = at; Dust(at, (bitten ? 0.4f : 0.75f) * size, way * 1.6f, (metal ? Grey * 1.4f : Tan * 0.62f)); if (!bitten) Dust(at + new Vector3(0, -0.3f * r, 0), 0.4f * size, new Vector3(-way.Z, 0.4f, way.X), Tan * 0.5f); 
            {   /* the blow itself, for the eye: a star of light, drops, and short lines that burst away from the place, along the blow more than against it. As hard as it was */
                float t = 0.13f + 0.03f * MathF.Sqrt(r); if (!bitten) { Flash(at - way * 0.2f * r, (0.65f + 0.8f * k) * r, 0.11f + 0.05f * k, 1.7f, Pic.Star); Flash(at, 0.3f * r, 0.07f, 2.5f); /* by day the faint glow of a tenth of a second was not seen at all */ } else Torn(at, way, r, k, metal, Core.Body.Blood.Of(m.Species)); /* flesh that tears gives no star of light */
                { var b0 = metal ? Ember : new Color(0.85f, 0.83f, 0.76f); for (int i = Many(18 + 22 * k); i > 0; i--) { var d = (-way * 0.7f + new Vector3(N(), 0.25f + 0.9f * U(), N())).Normalized(); Sparks.Add(at + d * 0.15f * r, d * R(1.6f, 4.2f) * MathF.Sqrt(r) * (0.7f + k), R(0.5f, 1.1f) * MathF.Sqrt(MathF.Max(1, r)) * 0.6f, R(0.018f, 0.045f) * r * 0.6f, b0, metal ? 8 : 1.5f, 9.8f, 0.3f, Ground(at.X, at.Z) + 0.03f, 0.05f); } }   // spit and chips; the blood is Spray's, and dark by the owner's word (core/Body/Blood.cs)
                var tint = f.HurtBy >= 0 && f.HurtBy < w.Monsters.Count ? Hue(w.Monsters[f.HurtBy].Species).Lerp(Colors.White, 0.5f) : new Color(1, 0.9f, 0.7f); if (!bitten) for (int i = Many(5 + 14 * k); i > 0; i--) { var d = (new Vector3(N(), N(), N()).Normalized() + way * 0.7f).Normalized(); Sparks.Add(at + d * 0.25f * r, d * R(0.7f, 1.5f) * (0.6f + k) * r / t, t * R(0.7f, 1.2f), 0.014f * r, tint, 6 * MathF.Max(0.3f, Calm), 0, 2, -1e9f, 0.045f); }
                { float g = Ground(m.X, m.Z); if (m.Y - g < 0.3f * r) for (int i = Many(6 + 5 * k); i > 0; i--) { float a = U() * 6.28f; var d = new Vector3(MathF.Cos(a), 0, MathF.Sin(a)); Veil(new Vector3(m.X, g + 0.12f * r, m.Z) + d * 0.6f * r, d * (0.8f + k) * MathF.Sqrt(r) * 1.3f, 0.3f * r, R(0.7f, 1.2f) * r, R(1, 1.9f), Tan, 0.4f); } } /* it is shaken out from under its feet */
                if (k > 0.25f) for (int i = Many(5 * k + 1); i > 0; i--) Smoke(at + way * 0.2f * r, (way * 0.9f + new Vector3(N(), 0.3f + U(), N())) * 1.7f * MathF.Sqrt(r), 0.18f * r, R(0.45f, 0.8f) * r, R(0.6f, 1.2f) * MathF.Max(1, MathF.Sqrt(r) * 0.5f), Tan * 0.9f, 0.35f, 0, 0, Pic.Wisp, 0, 2);
            }
            if (metal) for (int i = Many(8 + (int)(14 * k)); i > 0; i--) Sparks.Add(at, (new Vector3(N(), 0.4f + U(), N()) - way * 0.8f).Normalized() * R(3, 9) * MathF.Sqrt(r), R(0.3f, 0.8f), 0.02f * MathF.Sqrt(r), Ember, 8); if (Ui.UiSettings.Gore) { var blood = Core.Body.Blood.Of(m.Species); Spray(at, -way + Vector3.Up * 0.5f, (0.35f + 0.65f * k) * r, blood); if (k > 0.5f) Spray(at, way + Vector3.Up * 0.8f, 0.6f * r, blood); if (bitten || k > 0.45f) Splatter(at, way, r, k, blood); }
            if (k > 0.3f && !m.Air && m.Depth <= 0.1f * r) Ring(new Vector3(m.X, m.Y, m.Z), 0.6f * r, (1 + 1.6f * k) * MathF.Sqrt(r), 0.2f * r, Tan, 10, 0.45f * k + 0.15f, 1 + 0.2f * MathF.Sqrt(r));
        }
    }
    /// <summary>For pictures and tests: how many hits were drawn, and where the last one.</summary>
    public int Struck { get; private set; } public Vector3 StruckAt { get; private set; }
    public void Apply(List<SimEvent> events, World w, Core.Combat.Army army = null) { long t0 = System.Diagnostics.Stopwatch.GetTimestamp(); long c0 = Clock(); Heard(events, w, army); Part("all that happened", c0); spent += System.Diagnostics.Stopwatch.GetElapsedTime(t0).TotalMilliseconds; }
    void Heard(List<SimEvent> events, World w, Core.Combat.Army army)
    {
        long c1 = Clock(); Hits(w); Part("hits", c1); town = w.Breaking; if (w0 != w) { w0 = w; Puffs.Water = (x, z) => w.Island.HeightAt(x, z) < -0.3f; }
        foreach (var e in events) { long c = Clock(); One(e, w, army); Part(e.Kind.ToString(), c); }
    }
    void One(in SimEvent e, World w, Core.Combat.Army army)
    {
        {
            var at = new Vector3(e.X, e.Y, e.Z);
            switch (e.Kind)
            {
                case EventKind.Step: if (e.Y > 0.2f) { Foot(at, e.Size, w); Shock(at, e.Size); } Trod(e, w); break;
                case EventKind.Land: if (e.Y > 0.2f && e.Size > 0.8f) Ring(at, 0.6f * e.Size, 1.5f * MathF.Sqrt(e.Size) + 0.6f * e.Size, 0.3f * e.Size, Tan, 12, 0.6f, 1.2f + 0.3f * MathF.Sqrt(e.Size)); break;
                // Break: the city raises the dust of its houses itself (game/City/HouseView.cs)
                case EventKind.Shot:
                {
                    if (army == null || e.Actor < 0 || e.Actor >= army.Units.Length) break; var v = army.Units[e.Actor]; float a = v.Yaw + v.Turret, f = MathF.Cos(v.Gun); var d = new Vector3(MathF.Sin(a) * f, MathF.Sin(v.Gun), MathF.Cos(a) * f); bool rocket = v.Kind != Core.Combat.Unit.Tank;
                    Muzzle(at, d, rocket ? 1.6f : 2.8f, !v.Flies); if (v.Kind == Core.Combat.Unit.Launcher) Backblast(at - d * 5, -d, 2.2f); break;
                }
                case EventKind.Rifle:   // a burst: three rounds on their way, one flash
                {
                    if (e.Target < 0 || e.Target >= w.Monsters.Count) break; var m = w.Monsters[e.Target]; var d = new Vector3(m.X, m.ChestY, m.Z) - at; float l = MathF.Max(1, d.Length() - 0.6f * m.R); d = d.Normalized(); Flash(at + d * 0.1f, 0.34f, 0.06f, 1.6f, U() < 0.5f ? Pic.Star : Pic.Glow); Light(at, 5, new Color(1, 0.75f, 0.45f), 1.2f, 0.08f);
                    for (int i = 0; i < 3; i++) { var way = (d + new Vector3(N(), N(), N()) * 0.012f).Normalized(); Shot(at + way * i * 7, way * 240, MathF.Max(0.02f, (l - 7 * i) / 240), 0.022f); } Sparks.Add(at + d * l, new Vector3(N(), U(), N()) * 3, 0.25f, 0.02f, Ember, 7); break;
                }
                case EventKind.Impact: if (e.Target < 0 && e.Y < 1 && w.Island.HeightAt(e.X, e.Z) < -0.1f) { Water?.Invoke(e.X, e.Z, 0.7f * e.Size, 1.3f); Plume(at, e.Size); } else Boom(at, (e.Target >= 0 ? 0.42f : 0.55f) * e.Size * Grown(w, e.Target, -1)); break;
                case EventKind.Death: if (Ui.UiSettings.Gore && e.Actor >= 0 && e.Actor < w.Monsters.Count && e.Target >= 0 && e.Target < w.Monsters.Count && e.Target != e.Actor) Gulped(w.Monsters[e.Target], w.Monsters[e.Actor]); break;
                case EventKind.Blast: Atomic(at, e.Size, e.Actor, w, e.Target); break;
                case EventKind.Quake: if (Dry(e.X, e.Z) && e.Actor >= 0 && e.Actor < w.Monsters.Count) Stomped(w.Monsters[e.Actor], at, e.Size); if (Dry(e.X, e.Z)) /* on the sea it throws water: Sea/Splashes.cs */ Ring(at, 0.35f * e.Size, 2.4f * MathF.Sqrt(e.Size) + 0.9f * e.Size, 0.24f * e.Size, Tan, 30, 0.5f, 1.4f + 0.3f * MathF.Sqrt(e.Size)); break;
                case EventKind.Down: if (e.Y > 0.2f && e.Size > 0.8f) { Ring(at, 0.9f * e.Size, 1.8f * MathF.Sqrt(e.Size) + 0.7f * e.Size, 0.34f * e.Size, Tan, 16, 0.65f, 1.4f + 0.3f * MathF.Sqrt(e.Size)); } break;   // a whole body strikes the ground
                case EventKind.Up: if (e.Y > 0.2f && e.Size > 0.8f) Ring(at, 0.8f * e.Size, 2.4f * MathF.Sqrt(e.Size) + 1.2f * e.Size, 0.3f * e.Size, Tan, 18, 0.6f, 1.4f + 0.3f * MathF.Sqrt(e.Size)); break;   // it throws the others back
                case EventKind.Fell: { float tall = (e.Size < 1 ? 1.4f /* a bush */ : 3.2f) * e.Size, a = e.Target >= 0 && e.Target < w.Food.FallYaw.Length ? w.Food.FallYaw[e.Target] : 0; if (trees.Count < 64) trees.Add((at + new Vector3(MathF.Sin(a), 0, MathF.Cos(a)) * 0.7f * tall, tall, PlantsView.FallTime(tall, PlantsView.Push(w, e)))); break; }   // the crown reaches the ground later
                case EventKind.Nibble: Nips(e, w); break;
                case EventKind.Clash: Flash(at, 1.3f * e.Size, 0.12f, 2, Pic.Star); for (int i = Many(16); i > 0; i--) { var d = new Vector3(N(), N(), N()).Normalized(); Sparks.Add(at, d * R(4, 11) * MathF.Sqrt(e.Size), R(0.2f, 0.6f), 0.02f * MathF.Sqrt(e.Size), Gold, 9, 9.8f, 0.4f, -1e9f, 0.045f); } break;
                case EventKind.Counter: Flash(at, 1.8f * e.Size, 0.2f, 2.2f, Pic.Star); Wave(at, 1.8f * e.Size, Gold, 8, 0.3f, 26, false); break;   // it struck into an opening: worth seeing
                case EventKind.Dash: Foot(at, 1.6f * e.Size, w); if (e.Actor >= 0 && e.Actor < w.Monsters.Count && Dry(e.X, e.Z)) { for (int i = Many(5); i > 0; i--) Essence(w.Monsters[e.Actor].Species, at + new Vector3(N(), 0.2f, N()) * 0.6f * e.Size, Vector3.Up * MathF.Sqrt(e.Size), 0.4f * e.Size); } break;
                case EventKind.Boom: if (w.Crowd is { Cars: > 0 } c && e.Target >= c.CarFood[0] && e.Target < c.CarFood[0] + c.Cars) { Boom(at, e.Size * Grown(w, e.Actor, -1)); Fire(at, 0.4f * e.Size, 25); } /* a car: the wreck burns on */ else Boom(at, Math.Max(0.4f, e.Size)); break;
            }
        }
    }
    /// <summary>What the heat ray meets at its end.</summary>
    public enum RayHit : byte { None, Ground, Wall, Body, Sea }
    /// <summary>Drawn radius of the ray in metres at levels 1 to 3: the third nearly fills the open mouth (web: beamR and THICK in js/moves.js, as the owner wanted it). What it touches is Tuning.RayWidth.</summary>
    public static float Radius(float r, int level) => 0.25f * r * (level >= 3 ? 2.4f : level == 2 ? 1.6f : 1);
    /// <summary>A hit on the water at (x, z): size in metres, strength. The sea sets it (Splashes.Burst).</summary>
    public Action<float, float, float, float> Water;
    /// <summary>The rays of all monsters, from what the fight says (Fighter.Beam).</summary>
    public void Rays(World w, Core.Combat.Brawl fights, float blend, float dt) { long t0 = System.Diagnostics.Stopwatch.GetTimestamp(); long c0 = Clock(); Shine(w, fights, blend, dt); Part("rays", c0); spent += System.Diagnostics.Stopwatch.GetElapsedTime(t0).TotalMilliseconds; }
    void Shine(World w, Core.Combat.Brawl fights, float blend, float dt)
    {
        if (fights == null) return; int id = 0;
        if (stroke.Left > 0 && stroke.Id >= 0 && stroke.Id < w.Monsters.Count)   // the stroke itself: full for eight tenths of a second, then it runs dry; it comes from the mouth and ends where the cloud stands, on the curved ground
        { stroke.Left -= dt; float k = Num.Clamp01(stroke.Left / 0.35f); var m = w.Monsters[stroke.Id]; var d = stroke.To - new Vector3(m.X, m.Y + 1.6f * m.R, m.Z); var o = Maw(m, blend, m.Yaw, MathF.Atan2(d.Y, new Vector2(d.X, d.Z).Length())); d = stroke.To - o; float l = d.Length(); rays[^1].Reach = 1e30f; if (l > 1) { rays[^1].Set(o, d / l, l, (0.35f + 0.65f * k) * 1.02f * m.R, 3, Hue(m.Species), m.Species); if (stroke.Left > stroke.All - 0.12f) { var p = o + d / l * 0.4f * m.R; Puffs.Add(new Puff { X = p.X, Y = p.Y, Z = p.Z, Life = 0.10f, S0 = 1.1f * m.R, S1 = 1.3f * m.R, Turn = U() * 6.28f, Heat = 2.5f * Calm, Own = (int)m.Species + 1.97f, Pic = Pic.Glow, FadeOut = 0.2f, Soft = 1.5f * m.R, R = 1, G = 1, B = 1 }); } Light(o, 12 * m.R, Hue(m.Species), 6 * k, 0.12f); if (m.IsPlayer && k > 0) Shake?.Invoke(o, 0.25f * k); } }
        foreach (var m in w.Monsters) if (m.Alive && fights[m.Id] is { Charge: >= 0 } b)   // the charge: light gathers in the throat, streaks run into it
        {
            float all = Core.Combat.Tuning.AtomicCharge(m.R), k = Num.Clamp01(b.Charge / all), left = all - b.Charge, quiet = 1 - Num.Smooth(Hush - 0.12f, Hush, left); var o = Maw(m, blend, m.Yaw, b.AimPitch); var hue = Hue(m.Species); var pale = k > 0.8f ? Colors.White : hue; if (m.IsPlayer) { dimTo = 0.10f + 0.34f * k * k + 0.16f * quiet; throat = o; }
            if ((charge -= dt) > 0) continue; charge = 0.03f; if (quiet > 0.5f) { Sparks.Add(o, Vector3.Up * 0.01f, 0.05f, 0.11f * m.R, Colors.White, 14, 0, 0, -1e30f, 0); Light(o, 5 * m.R, Colors.White, 5, 0.06f); continue; }   // the breath is held: nothing moves, one white point is left
            Light(o, (4 + 10 * k) * m.R, hue, 1 + 7 * k * k, 0.12f); Puffs.Add(new Puff { X = o.X, Y = o.Y, Z = o.Z, Life = 0.08f, S0 = (0.4f + 0.8f * k * k) * m.R, S1 = (0.45f + 0.85f * k * k) * m.R, Turn = U() * 6.28f, Heat = (0.12f + 0.55f * k) * Calm, Own = (int)m.Species + 1.97f, Pic = Pic.Glow, FadeOut = 0.4f, Soft = 1.5f * m.R, R = 1, G = 1, B = 1 }); if (m.IsPlayer) Shake?.Invoke(o, 0.04f + 0.13f * k);
            for (int i = Many(2 + 6 * k); i > 0; i--) { var d = new Vector3(N(), N(), N()).Normalized(); float far = (1.3f + 1.6f * U()) * m.R, fast = 0.30f - 0.08f * k; Sparks.Add(o + d * far, -d * far / fast, 0.95f * fast, (0.006f + 0.01f * k) * m.R, pale, 7 + 9 * k, 0, 0, -1e30f, 0.06f); } Sparks.Add(o, Vector3.Up * 0.01f, 0.09f, (0.10f + 0.22f * k * k) * m.R, pale, 3 + 9 * k, 0, 0, -1e30f, 0);
            if (U() < 0.35f + 0.5f * k) { float a = U() * Num.Tau, far = R(3.2f, 4.6f) * m.R, takes = R(0.7f, 1.0f); var side = new Vector3(MathF.Cos(a), 0, MathF.Sin(a)); float x = m.X + side.X * far, z = m.Z + side.Z * far, y = MathF.Max(0, Ground(x, z)); Puffs.Add(new Puff { X = x, Y = y + 0.12f * m.R, Z = z, Vx = -side.X * 2.6f * m.R / takes + side.Z * 0.8f * m.R, Vz = -side.Z * 2.6f * m.R / takes - side.X * 0.8f * m.R, Vy = 0.9f * k * m.R, Life = takes, S0 = 0.12f * m.R, S1 = 0.34f * m.R, Turn = a, Spin = 1, R = 0.72f, G = 0.70f, B = 0.66f, A = 0.10f + 0.22f * k, FadeIn = 0.25f, FadeOut = 0.5f, Pic = Pic.Wisp, Stretch = 0.12f, Soft = 0.2f * m.R, Start = 32 * U(), Rate = 5 }); }   // the air is drawn in, and what lies on the ground with it
        }
         foreach (var m in w.Monsters)
        {
            if (!m.Alive || id >= rays.Length || fights[m.Id] is not { } a || !a.Beam.Lit || a.Beam.Length < 0.1f) continue; ref var q = ref a.Beam; /* the aim too is taken between two steps, or the far end jumps by metres */ float yaw = q.Yaw0 + Num.AngDiff(q.Yaw0, a.AimYaw) * blend, tilt = Num.Lerp(q.Pitch0, a.AimPitch, blend), ct = MathF.Cos(tilt); var o = Maw(m, blend, yaw, tilt); var d = new Vector3(MathF.Sin(yaw) * ct, MathF.Sin(tilt), MathF.Cos(yaw) * ct); rays[id & 3].Reach = Core.Combat.Tuning.RayLength(m.R, q.Level);
            float g = w.Island.HeightAt(q.ToX, q.ToZ); var hit = q.Hit >= 0 ? RayHit.Body : q.Wall ? RayHit.Wall : q.ToY < MathF.Max(0, g) + 0.8f ? (g < -0.1f ? RayHit.Sea : RayHit.Ground) : RayHit.None;
            var n = hit is RayHit.Ground or RayHit.Sea ? Vector3.Up : hit == RayHit.Wall ? (MathF.Abs(d.X) > MathF.Abs(d.Z) ? new Vector3(-MathF.Sign(d.X), 0, 0) : new Vector3(0, 0, -MathF.Sign(d.Z))) : -d;   // the town stands square to the compass
            RayAt(id++, o, d, q.Length, m.R, q.Level, m.Species, hit, n, dt);
        }
    }
    static Vector3 Maw(Monster m, float blend, float yaw, float pitch) { Core.Combat.RayAim.Mouth(m.Species, Num.Lerp(m.PrevX, m.X, blend), Num.Lerp(m.PrevY, m.Y, blend), Num.Lerp(m.PrevZ, m.Z, blend), Num.Lerp(m.PrevR, m.R, blend), m.PrevYaw + Num.AngDiff(m.PrevYaw, m.Yaw) * blend, yaw, pitch, out float x, out float y, out float z); return new Vector3(x, y, z); }
    /// <summary>The colour each monster breathes (web: glowHex in js/species).</summary>
    public static Color Hue(Species s) => s switch { Species.Ferrox => new Color(1, 0.227f, 0.29f), Species.Gormaul => new Color(1, 0.694f, 0.227f), Species.Skritch => new Color(0.714f, 1, 0.227f), _ => new Color(0.22f, 0.941f, 1) };
    readonly Mushroom[] clouds = { new(), new(), new() }; OmniLight3D glare; float glareT = 9, glareSlow = 1, glarePower; (int Id, float Left, float All, Vector3 To) stroke; float charge;
    ColorRect veil; ShaderMaterial veilMat; float dim, dimTo, whiteT = 9, whitePower; Vector3 throat; DirectionalLight3D sunLight;
    /// <summary>Seconds of dead quiet between the end of the charge and the beam (web: NUKE_HUSH).</summary>
    public const float Hush = 0.42f;
    void MakeVeil() { foreach (var c in clouds) AddChild(c); var over = new CanvasLayer { Layer = 0 }; AddChild(over); over.AddChild(veil = new ColorRect { MouseFilter = Control.MouseFilterEnum.Ignore, Material = veilMat = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/fx/veil.gdshader") } }); veil.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect); }
    /// <summary>Whiteout of the web's blast (js/nuke.js flash): full at once within a twentieth, half gone after a quarter of a second, then a long tail; with fewer flashes a third of it, and it rises slowly.</summary>
    float Whiteout() { float q = whiteT / 1.9f; if (q >= 1) return 0; float k = q < 0.04f ? Num.Smooth(-0.02f, 0.03f, q) : q < 0.13f ? Num.Lerp(1, 0.42f, (q - 0.04f) / 0.09f) : q < 0.4f ? Num.Lerp(0.42f, 0.18f, (q - 0.13f) / 0.27f) : 0.18f * MathF.Pow(1 - (q - 0.4f) / 0.6f, 1.6f); return whitePower * (Ui.UiSettings.Flashing ? k : 0.3f * MathF.Min(k, 0.42f) * Num.Smooth(0, 0.35f, whiteT) / 0.42f); }
    void Veils(Camera3D eye, float dt)
    {
        dim = Num.Damp(dim, dimTo, dimTo > dim ? 5 : 9, dt); dimTo = 0; whiteT += dt; float w = Whiteout(); bool on = dim > 0.004f || w > 0.004f || warm > 0; veil.Visible = on; if (!on) return; var size = GetViewport().GetVisibleRect().Size; var at = eye.IsPositionBehind(throat) ? size / 2 : eye.UnprojectPosition(throat);
        veilMat.SetShaderParameter(Names.Of("throat"), at / size); veilMat.SetShaderParameter(Names.Of("wide"), size.X / size.Y); veilMat.SetShaderParameter(Names.Of("dark"), dim); veilMat.SetShaderParameter(Names.Of("white"), w);
    }
    /// <summary>The clouds: lit by the sun of the scene and by what is left of the sky at night.</summary>
    void Clouds(float dt)
    {
        bool any = false; foreach (var c in clouds) any |= c.Alive; if (warm > 0) { foreach (var c in clouds) c.Warm(lens + gaze * 3); return; } if (!any) { foreach (var c in clouds) c.Visible = false; return; }
        if (sunLight == null || !IsInstanceValid(sunLight)) { sunLight = null; foreach (var n in GetTree().Root.FindChildren("*", "DirectionalLight3D", true, false)) if (n is DirectionalLight3D d && d.IsVisibleInTree() && (sunLight == null || d.LightEnergy > sunLight.LightEnergy)) sunLight = d; }
        float air = 1 - Ball.Space; var to = sunLight != null ? sunLight.GlobalBasis.Z : new Vector3(0.4f, 0.8f, 0.3f); var sun = sunLight != null ? sunLight.LightColor * (sunLight.LightEnergy * 0.62f) : Colors.White; var sky = new Color(0.44f, 0.56f, 0.72f) * ((1 - 0.93f * Num.Clamp01(Night)) * Num.Lerp(0.16f, 0.85f, air)); foreach (var c in clouds) c.Draw(dt, Amount < 0.7f ? 20 : Amount < 0.95f ? 32 : 44, to, sun, sky);
    }
    /// <summary>Where the stroke meets the ground in the picture. The rules shoot across a flat map; on the drawn ball the same shot passes over the horizon, so it is brought back to where the throat can still see the ground.</summary>
    Vector3 Lands(Vector3 from, Vector3 foot, World w, ref float r)
    {
        if (Ball.K <= 0) return foot; var o = new Vector2(foot.X - from.X, foot.Z - from.Z); float d = o.Length(), high = MathF.Max(1, from.Y), far = 0.80f * MathF.Acos(1 / (1 + high * Ball.K)) / Ball.K; if (d <= far || d < 1) return foot; r *= 0.85f * MathF.Max(0.6f, (far + 5 * high) / (d + 5 * high)); /* nearer, and as large in the picture as it would have been out there */ o *= far / d; float x = from.X + o.X, z = from.Z + o.Y; return new Vector3(x, MathF.Max(0, w.Island.HeightAt(x, z)), z);
    }
    /// <summary>Seconds since the last Atomic blast.</summary>
    public float SinceBlast => glareT;
    /// <summary>The Atomic Breath strikes: r is the radius of the blast (core: Tuning.AtomicRadius).</summary>
    public void Atomic(Vector3 at, float r, int actor, World w, int struck = -1)
    {
        bool space = Ball.Top != null; var who = actor >= 0 && actor < w.Monsters.Count ? w.Monsters[actor] : null; float g = w.Island.HeightAt(at.X, at.Z); var foot = new Vector3(at.X, MathF.Max(0, g), at.Z); if (struck < 0 && !space && who != null) { bool wall = at.Y > foot.Y + 0.15f * who.R && at.DistanceTo(new Vector3(who.X, who.Y, who.Z)) < 0.98f * 1.6f * Core.Combat.Tuning.RayLength(who.R, 3) && Ball.K <= 0; foot = Lands(Maw(who, 1, who.Yaw, 0), foot, w, ref r); g = w.Island.HeightAt(foot.X, foot.Z); if (!wall) at = foot; /* a beam that met nothing goes to the ground beneath, where the cloud stands */ }
        bool sea = !space && g < -0.1f, great = r > 2500; Mushroom c = clouds[0]; foreach (var q in clouds) if (!q.Alive) { c = q; break; } else if (q.Age > c.Age) c = q; if (space) foot = at; c.Start(foot, r, sea, space, U(), Calm); float slow = c.Slow;
        glareT = 0; glareSlow = slow; glarePower = 14 * Calm; glare.Position = space ? foot : Ball.Of(foot + Vector3.Up * 0.35f * r); glare.OmniRange = 5.5f * r; stroke = (actor, 1.15f, 1.15f, at); Shake?.Invoke(at, 1); if (who is { IsPlayer: true }) Shake?.Invoke(new Vector3(who.X, who.Y, who.Z), 1);
        { float far = lens.DistanceTo(space ? at : Ball.Of(at)); whiteT = 0; whitePower = MathF.Min(1, 0.35f + MathF.Max(0, 1 - far / (9 * r))); if (far > 30 * r) whitePower = 0; } if (space) return;
        for (int i = Many(150); i > 0; i--) { var d = new Vector3(N(), 0.25f + U(), N()).Normalized(); Sparks.Add(Ball.Of(foot) + d * 0.1f * r, d * R(0.25f, 0.95f) * r / slow, R(1.2f, 3.4f) * slow, R(0.0012f, 0.0034f) * r, Ember, 12, 0.30f * r / (slow * slow), 0.5f, great ? -1e30f : foot.Y + 0.1f, 0.05f); }
        // what is thrown out: fingers of earth or spray that rise, bend over and fall back, each with a slower tail. At the size of a continent there are no boulders, only these
        for (int i = Many(15); i > 0; i--) { float a = U() * Num.Tau, up = R(0.45f, 0.95f), v0 = R(0.30f, 0.62f) * r / slow, thick = R(0.012f, 0.028f) * r; for (int k = 0; k < 4; k++) { float v = v0 * (1 - 0.17f * k); var d = new Vector3(MathF.Cos(a), up, MathF.Sin(a)); float grav = 0.42f * r / (slow * slow); var q = foot + d * 0.05f * r; Puffs.Add(new Puff { X = q.X, Y = q.Y, Z = q.Z, Vx = d.X * v, Vy = d.Y * v * 1.15f, Vz = d.Z * v, Lift = -grav, Life = (1.5f + up) * slow * R(0.85f, 1.1f), S0 = thick * (0.5f + 0.2f * k), S1 = thick * (1.2f + 0.5f * k), Turn = U() * 6.28f, Spin = N(), R = sea ? 0.8f : 0.24f, G = sea ? 0.84f : 0.20f, B = sea ? 0.88f : 0.165f, A = 0.62f - 0.10f * k, FadeIn = 0.06f, FadeOut = 0.4f, Pic = k == 0 ? Pic.Rough : Pic.Wisp, Stretch = 0.30f * slow, Soft = thick, Start = 32 * U(), Rate = 5, Heat = sea ? 0 : 0.7f * (1 - 0.25f * k), Drag = 0 }); } }
        if (!great) for (int i = Many(60); i > 0; i--) { var d = new Vector3(N(), 0.3f + U(), N()).Normalized(); Chunks.Add(foot + d * 0.06f * r, d * R(0.22f, 0.5f) * r, R(0.004f, 0.014f) * r, Grey * R(0.6f, 1.6f), R(8, 15), foot.Y, U() < 0.6f ? 1.4f : 0); }
        if (great) { if (sea) Water?.Invoke(foot.X, foot.Z, 0.3f * r, 1.6f); return; }
        if (sea) { Water?.Invoke(foot.X, foot.Z, 0.3f * r, 1.6f); return; }
        Scorch(foot + Vector3.Up, Vector3.Up, 0.55f * r, 90, 9); for (int i = 0; i < 9; i++) { float th = i * Num.Tau / 9 + N() * 0.3f, d = r * R(0.3f, 0.75f); var p = foot + new Vector3(MathF.Cos(th) * d, 0, MathF.Sin(th) * d); p.Y = Ground(p.X, p.Z); if (p.Y > 0.3f) Fire(p, Math.Clamp(R(0.018f, 0.03f) * r, 1.2f, 6), R(25, 45)); }
    }
    readonly List<(Vector3 At, float Tall, float In)> trees = new(64);
    /// <summary>Milliseconds on one core for all effects of a picture, the moments they begin included: smoothed; and since Watch() the longest and the average.</summary>
    public double CpuMs { get; private set; } public double Longest { get; private set; } double spent, sum; int seen; public double Average => sum / Math.Max(1, seen); public void Watch() { Longest = sum = 0; seen = 0; }
    public void Draw(Camera3D eye, float dt)
    {
        long cw = Clock(), t0 = System.Diagnostics.Stopwatch.GetTimestamp(); var e = eye.GlobalPosition; var look = -eye.GlobalBasis.Z; lens = e; gaze = look;
        if (warm > 0) { warm--; var p = e + look * 3; Boom(new Vector3(p.X, Ground(p.X, p.Z), p.Z), 0.002f); if (blazes.Count == 0) Seat(p, 0.001f, 0.1f, -1, 3); /* their code is made now and not at the first blast and the first fire */ Flash(p, 0.001f, 0.1f, 0.01f); Sparks.Add(p, Vector3.Up * 0.01f, 0.1f, 0.0001f, Ember, 0.01f); Chunks.Add(p, Vector3.Zero, 0.0005f, Grey, 0.1f, -1e9f); Rubble.Add(p, Vector3.Zero, 0.0005f, Grey, 0.1f, -1e9f); for (int i = 0; i < 4; i++) rays[i].Set(p, look, 0.002f, 0.0002f, 1, Colors.Black, Species.Deepmaw); }   // everything is drawn once while the game still loads
        for (int i = trees.Count - 1; i >= 0; i--) { var q = trees[i]; q.In -= dt; if (q.In > 0) { trees[i] = q; continue; } trees.RemoveAt(i); Ring(q.At, 0.25f * q.Tall, 1.2f * MathF.Sqrt(q.Tall), 0.16f * q.Tall, Tan, 6, 0.4f, 1.6f); }
        for (int i = blazes.Count - 1; i >= 0; i--) { var b = blazes[i]; Burn(ref b, dt); if (b.Left <= 0) { if (smoulders.Count < 24 && b.Age > 4) smoulders.Add((b.At, b.Size, R(25, 45), 0)); blazes[i] = blazes[^1]; blazes.RemoveAt(blazes.Count - 1); } else blazes[i] = b; } Glows(dt); Arcs(dt); Sights(eye, dt); Part("fires", cw); long c3 = Clock();
        Towers(dt); Part("towers", c3); c3 = Clock(); Grind(dt); Part("grinding", c3); c3 = Clock(); Wet(e, dt); Part("wet", c3); c3 = Clock(); Dwell(dt); Part("states", c3); c3 = Clock(); Fall(dt); Part("falling", c3); c3 = Clock(); Rise(dt); Part("rising", c3); c3 = Clock();
        for (int i = pillars.Count - 1; i >= 0; i--) { var q = pillars[i]; Rise(ref q, e, dt); if (q.Left <= 0) pillars.RemoveAt(i); else pillars[i] = q; }
        for (int i = 0; i < lamps.Length; i++) { ref var q = ref lamps[i]; if (q.T <= 0) { if (q.L.Visible) q.L.Visible = false; continue; } q.T -= dt; float u = Num.Clamp01(q.T / q.Life); q.L.Visible = true; q.L.LightEnergy = Energy(q.Power * u * u, q.L.OmniRange, 1.5f); }
        for (int i = 0; i < marks.Length; i++) { ref var m = ref marks[i]; if (!m.D.Visible) continue; m.Age += dt; if (m.Age > m.Life) { m.D.Visible = false; continue; } m.D.EmissionEnergy = m.Hot * MathF.Exp(-Cool[m.Glow] * m.Age); m.D.AlbedoMix = 1 - Num.Smooth(0.7f, 1, m.Age / m.Life); }
        glareT += dt; { float q = glareT / glareSlow, k = MathF.Exp(-2.4f * q) + 0.16f * MathF.Exp(-0.35f * q); glare.Visible = k * glarePower > 0.05f; glare.LightEnergy = Energy(glarePower * k, glare.OmniRange, 0.9f); glare.LightColor = new Color(1, 0.92f, 0.8f).Lerp(new Color(1, 0.42f, 0.14f), Num.Clamp01(q / 3)); } Clouds(dt); Veils(eye, dt); Part("lights and marks", c3);
        crowd = MathF.Max(0, crowd - 1.4f * dt); foreach (var r in rays) r.Draw(dt); long c2 = Clock(); Puffs.Draw(e, look, dt); Part("puffs", c2); c2 = Clock(); Sparks.Draw(dt); Chunks.Draw(dt); Part("sparks and pieces", c2); c2 = Clock(); Rubble.Draw(dt); Part("rubble", c2); c2 = Clock(); Settle(dt); Part("settle", c2); Stay(dt); Part("whole drawing", cw); spent += System.Diagnostics.Stopwatch.GetElapsedTime(t0).TotalMilliseconds; CpuMs += (spent - CpuMs) * 0.1; Longest = Math.Max(Longest, spent); sum += spent; seen++; spent = 0;
    }
}
