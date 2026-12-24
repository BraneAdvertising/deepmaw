using System;
namespace Deepmaw.Core;

/// <summary>One rung: the sizes it is played at and the length its laws are written in. A hero of radius R obeys them as if it were R / Unit big. Pace: how much faster than in the city it may grow (web: govMul).</summary>
public sealed record Stage(string Name, float From, float To, float Unit, float Pace = 1);

/// <summary>
/// The way from a street to the whole Earth (web: js/scale.js, js/tiers/index.js). The web shrinks everything by 85 at 276 m and swaps the world, because its laws are tuned for radii of 1.4 to 30.
/// Here everything stays in metres and only the laws slide over, as a function of size alone, between one and four times the size at which a stage begins. So there is no moment of change:
/// nothing to cut, to flash or to agree on between two PCs. Sizes and heights are the web's (276 m, 5.91 km, 127 km, 2716 km).
/// </summary>
public static class Ladder
{
    public const float Begin = 1.4f, End = 30, Slide = 4;
    static readonly float[] Paces = { 1, 3.0f, 3.4f, 3.2f, 4.2f, 3.4f };
    public static readonly Stage[] Stages = Make();
    static Stage[] Make()
    {
        var s = new Stage[6]; s[0] = new("City", 0.1f, 120, 1); string[] n = { "", "Isles", "Archipelago", "Continents", "Solar system", "Cosmos" };
        for (int i = 1; i < 6; i++) { float u = s[i - 1].To / Begin; s[i] = new(n[i], s[i - 1].To, End * u, u, Paces[i]); }
        return s;
    }
    /// <summary>The height that is told. Up to the end of the continents it is the true one; then the bodies of space are far smaller here than in truth, and the number runs ahead: 3 billion km where the solar system ends, 1e26 m, the universe, at the end (web: dispH).</summary>
    public static double Height(float r)
    {
        double h = Growth.ModelHeight * (double)r; float a = Stages[4].From, b = Stages[5].From, c = Stages[5].To; if (r <= a) return h; float ha = Growth.ModelHeight * a; const float hb = 3e12f, hc = 1e26f;
        return r <= b ? ha * MathF.Pow(hb / ha, MathF.Log(r / a) / MathF.Log(b / a)) : hb * MathF.Pow(hc / hb, MathF.Min(1.05f, MathF.Log(r / b) / MathF.Log(c / b)));
    }
    /// <summary>The other way round: the radius of who is told to be so tall.</summary>
    public static float RadiusOf(double h)
    {
        float a = Stages[4].From, b = Stages[5].From, c = Stages[5].To; double ha = Growth.ModelHeight * (double)a; const double hb = 3e12, hc = 1e26; if (h <= ha) return (float)(h / Growth.ModelHeight);
        return h <= hb ? a * MathF.Pow(b / a, MathF.Log((float)(h / ha)) / MathF.Log((float)(hb / ha))) : b * MathF.Pow(c / b, MathF.Log((float)(h / hb)) / MathF.Log((float)(hc / hb)));   // our own maths, so that every computer gets the same
    }
    public static int StageOf(float r) { int i = 0; while (i + 1 < Stages.Length && r >= Stages[i + 1].From) i++; return i; }
    /// <summary>0 at the size where the stage begins, 1 once its own laws hold alone.</summary>
    public static float Into(float r) { var s = Stages[StageOf(r)]; return s.Unit == 1 ? 1 : Num.Smooth(0, MathF.Log(Slide), MathF.Log(r / s.From)); }

    /// <summary>A law that gives a plain number (a rate, a factor) for a stage and a radius in that stage's own measure.</summary>
    public static float Rate(Func<int, float, float> law, float r)
    {
        int i = StageOf(r); if (i == 0) return law(0, r); float k = Into(r), now = law(i, r / Stages[i].Unit); return k >= 1 ? now : Num.Lerp(law(i - 1, r / Stages[i - 1].Unit), now, k);
    }
    /// <summary>A law that gives metres (or metres a second) for a radius.</summary>
    public static float Metres(Func<float, float> law, float r)
    {
        int i = StageOf(r); if (i == 0) return law(r); float k = Into(r), u = Stages[i].Unit, v = Stages[i - 1].Unit, now = u * law(r / u); return k >= 1 ? now : Num.Lerp(v * law(r / v), now, k);
    }
}
