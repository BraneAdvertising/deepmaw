using Godot;

namespace Deepmaw;

/// <summary>The light of an hour, in scene units (1 = a white wall in the shade by day). Mixed by the height of the sun, so every hour in between exists too.</summary>
public struct Tone
{
    public float Up; // sine of the sun's height
    public Vector3 Top, Hor, Away, Mid, Sun, Lit, Shade, Ground; public float Power, Ambient, Exposure, Fog, Night, Glow;
    static Vector3 V(float r, float g, float b) => new(r, g, b);
    static readonly Tone[] Keys =
    {
        new() { Up = -0.22f, Top = V(.0030f, .0060f, .018f), Hor = V(.014f, .022f, .046f), Away = V(.011f, .018f, .040f), Sun = V(.60f, .74f, 1f), Lit = V(.060f, .075f, .115f), Shade = V(.012f, .017f, .034f), Ground = V(.006f, .008f, .014f), Power = 0.24f, Ambient = 6.5f, Exposure = 3.6f, Fog = 1.1f, Night = 1, Glow = 1.0f },
        new() { Up = -0.07f, Top = V(.022f, .045f, .13f), Hor = V(.50f, .22f, .12f), Away = V(.065f, .080f, .17f), Mid = V(-.05f, .06f, .10f), Sun = V(.60f, .74f, 1f), Lit = V(.42f, .19f, .16f), Shade = V(.045f, .055f, .11f), Ground = V(.03f, .03f, .045f), Power = 0.03f, Ambient = 1.4f, Exposure = 2.3f, Fog = 1.2f, Night = 0.35f, Glow = 0.9f },
        new() { Up = 0.03f, Top = V(.070f, .125f, .30f), Hor = V(1.7f, .62f, .17f), Away = V(.38f, .31f, .46f), Mid = V(-.12f, .20f, .20f), Sun = V(1f, .40f, .12f), Lit = V(2.3f, .72f, .20f), Shade = V(.17f, .16f, .29f), Ground = V(.16f, .13f, .13f), Power = 2.6f, Ambient = 1.25f, Exposure = 1.25f, Fog = 1.25f, Night = 0, Glow = 0.75f },
        new() { Up = 0.20f, Top = V(.055f, .145f, .40f), Hor = V(.98f, .74f, .46f), Away = V(.46f, .52f, .66f), Mid = V(-.05f, .08f, .10f), Sun = V(1f, .67f, .38f), Lit = V(2.1f, 1.25f, .66f), Shade = V(.26f, .30f, .44f), Ground = V(.26f, .24f, .22f), Power = 2.7f, Ambient = 1.1f, Exposure = 0.95f, Fog = 1.05f, Night = 0, Glow = 0.6f },
        new() { Up = 0.50f, Top = V(.045f, .155f, .46f), Hor = V(.56f, .71f, .89f), Away = V(.50f, .66f, .87f), Sun = V(1f, .89f, .72f), Lit = V(2.1f, 2.0f, 1.85f), Shade = V(.42f, .50f, .63f), Ground = V(.30f, .30f, .29f), Power = 3.2f, Ambient = 0.95f, Exposure = 0.80f, Fog = 1.0f, Night = 0, Glow = 0.5f },
        /* noon: the sun a little whiter than at four, but still warm against the blue shade: nearly white (.95 .88) a blind judge called it grey and milky */ new() { Up = 0.62f, Top = V(.045f, .150f, .44f), Hor = V(.56f, .72f, .92f), Away = V(.50f, .67f, .90f), Sun = V(1f, .92f, .79f), Lit = V(2.1f, 2.06f, 1.98f), Shade = V(.42f, .51f, .66f), Ground = V(.30f, .30f, .30f), Power = 3.1f, Ambient = 0.95f, Exposure = 0.80f, Fog = 1.0f, Night = 0, Glow = 0.5f },
    };
    static Vector3 M(Vector3 a, Vector3 b, float k) => a + (b - a) * k; static float M(float a, float b, float k) => a + (b - a) * k;
    public static Tone At(float up)
    {
        if (up <= Keys[0].Up) return Keys[0]; if (up >= Keys[^1].Up) return Keys[^1]; int i = 0; while (up > Keys[i + 1].Up) i++;
        Tone a = Keys[i], b = Keys[i + 1]; float k = (up - a.Up) / (b.Up - a.Up); return Mix(a, b, k);
    }
    public static Tone Mix(Tone a, Tone b, float k) => new()
    {
        Up = M(a.Up, b.Up, k), Top = M(a.Top, b.Top, k), Hor = M(a.Hor, b.Hor, k), Away = M(a.Away, b.Away, k), Mid = M(a.Mid, b.Mid, k), Sun = M(a.Sun, b.Sun, k), Lit = M(a.Lit, b.Lit, k), Shade = M(a.Shade, b.Shade, k), Ground = M(a.Ground, b.Ground, k),
        Power = M(a.Power, b.Power, k), Ambient = M(a.Ambient, b.Ambient, k), Exposure = M(a.Exposure, b.Exposure, k), Fog = M(a.Fog, b.Fog, k), Night = M(a.Night, b.Night, k), Glow = M(a.Glow, b.Glow, k)
    };
    static float Lum(Vector3 c) => 0.2126f * c.X + 0.7152f * c.Y + 0.0722f * c.Z;
    static Vector3 Grey(Vector3 c, float k, float gain, Vector3 tint) => M(c, Lum(c) * tint, k) * gain;
    /// <summary>The same hour under closed clouds: the sun is gone, the sky is grey and gives the light.</summary>
    public Tone Under(float dark)
    {
        if (dark <= 0) return this; var t = this; var g = new Vector3(.95f, 1f, 1.05f); float d = dark, n = Night;
        t.Top = Grey(Top, .9f * d, 1 - .45f * d * (1 - n), g); t.Hor = Grey(Hor, .85f * d, 1 - .55f * d * (1 - n), g); t.Away = Grey(Away, .85f * d, 1 - .45f * d * (1 - n), g); t.Mid = Mid * (1 - d); t.Sun = Grey(Sun, .7f * d, 1, g);
        t.Lit = Grey(Lit, .85f * d, 1 - .72f * d, g); t.Shade = Grey(Shade, .85f * d, 1 - .35f * d * (1 - n), g); t.Power = Power * (1 - .94f * d); t.Ambient = Ambient * (1 + (.35f + .9f * n) * d); float storm = Mathf.SmoothStep(.75f, 1, d) * (1 - n); t.Exposure = Exposure * (1 + (.70f * d - .62f * storm) * (1 - n)) /* rain by day is grey, not dusk */; t.Shade *= 1 - .35f * storm; t.Top *= 1 - .30f * storm;   /* a storm at noon is a dark day, with lighter seams between the clouds */ return t;
    }
}
