using System;

namespace Deepmaw.Core.Sound;

/// <summary>People who talk to each other online: how a voice fades on its way and how bad the radio is. No engine in here. WHO hears whom is the host's business (docs/VOICE.md, online lane); its numbers stand here as well, so that both sides count alike.</summary>
public static class Speaking
{
    /// <summary>Samples a second of everything in here.</summary>
    public const int Hz = 24000;
    /// <summary>Metres after which nothing of a plain voice is left. people: two on foot; otherwise the larger of two bodies counts (R in metres).</summary>
    public static float Reach(bool people, float r1 = 0, float r2 = 0) => people ? 30 : MathF.Max(40, 60 * MathF.Max(r1, r2));
    /// <summary>Two people of one team: from here on the walkie-talkie. was: it is on now; they have to come closer again than where it began, so it does not flip to and fro.</summary>
    public static bool Radio(float metres, bool was) => metres > (was ? 22 : 28);
    /// <summary>The voice in the air, 0..1. way: how much of its reach lies between, 0 beside it to 1. Even up to a tenth, 4.5 dB less with each doubling, 9 dB down at half of the way and from three quarters on it fades out.</summary>
    public static float Gain(float way) { float u = 9.5f * MathF.Max(0, way); return MathF.Pow(1 + u * u * u * u, -0.1875f) * (1 - Num.Smooth(0.74f, 1, way)); }
    public static float Dull(float way) { float u = 9.5f * MathF.Max(0, way); return u <= 1.5f ? 11000 : MathF.Max(1500, 11000 * MathF.Pow(1.5f / u, 1.05f)); }
    /// <summary>How bad the reception is, 0..1: it begins clean where the plain voice ends and is at its worst 25 times as far away.</summary>
    public static float Poor(float metres, float reach) => Num.Clamp01(MathF.Log(MathF.Max(1, metres / (0.73f * MathF.Max(1e-4f, reach)))) / MathF.Log(25));
}

/// <summary>A filter of the second order that may be turned while it runs.</summary>
struct Sieve
{
    float a, b, g, k, d; public void Set(float hz, float damp = 1.414f) { g = MathF.Tan(MathF.PI * MathF.Min(hz, 0.45f * Speaking.Hz) / Speaking.Hz); k = damp; d = 1 / (1 + g * (g + k)); }
    float band; /* what passes in the middle, after Low */ public readonly float Mid => band * k; public float Low(float x) { float h = (x - (g + k) * a - b) * d; float v = g * h + a; a = v + g * h; band = v; float l = g * v + b; b = l + g * v; return l; }
    public float High(float x) { float l = Low(x); return x - k * band - l; }
}

/// <summary>One person who speaks: takes the samples as the line delivers them (any rate, any block, late or with holes) and gives back two sounds, the voice in the world and the walkie-talkie. All voices come out equally loud. The ring-in, the clicks, the hiss and the crackle are worked out here, no recordings.</summary>
public sealed class SpeechLine
{
    const int Hz = Speaking.Hz, Size = 4 * Hz, Soon = Hz * 30 / 1000, Bit = Hz / 100; const float Silence = 0.3f, Target = 0.12f /* -18 dBFS */;
    /// <summary>What the scene says each picture; the line glides to it.</summary>
    public float Loud = 1, Cut = 11000, Poor; public bool Radio; /* a monster speaks like one; null: plain */ public BeastVoice Beast; /* how loud the listener wants this one, 0 to 2 */ public float Volume = 1;
    /// <summary>Somebody is speaking right now, and may be heard (plain: 0..1, radio: 1).</summary>
    public bool Talking { get; private set; } /* tests */ public string State => FormattableString.Invariant($"loud {loud:F2} want {Loud:F2} cut {cut:F0} gain {gain:F2} waits {Waits:F3}"); public float Heard => !Talking ? 0 : onAir ? 1 : loud; public bool OnAir => onAir;
    /// <summary>For tests: seconds of speech that wait, transmissions so far, ring-ins.</summary>
    public float Waits => (float)(wrote - read) / Hz; public int Calls, Rings;
    readonly float[] ring = new float[Size]; readonly bool[] still = new bool[Size / Bit]; long wrote; double read; bool ended, begun, onAir; float quiet, sinceCall = 99, stretch = 1; double phase; float x0, x1, x2, x3;
    /* one loudness */ float level = Target, gain = 1, sum; int count, known;
    float loud, cut = 11000, poor; Sieve dull, hp1, hp2, hp3, lp1, lp2; float squeeze, fadeAt, fade = 1, fadeTo = 1, spark, pops; int turn; long piece;
    /* what the set itself says before and after: samples left */ int call, open, close, held; uint dice = 0x9E3779B9;
    public SpeechLine() { dull.Set(11000); hp1.Set(330); hp2.Set(330, 0.8f); hp3.Set(280); lp1.Set(3300, 0.8f); lp2.Set(3300); }
    float Noise() { dice ^= dice << 13; dice ^= dice >> 17; dice ^= dice << 5; return dice * 4.6566e-10f - 1; }

    public void Hear(ReadOnlySpan<float> pcm, int hz)
    {
        if (pcm.Length == 0 || hz < 4000) return; quiet = 0; ended = false; if (!Talking) Begin(); double step = (double)hz / Hz;
        foreach (float s in pcm)
        {
            float v = float.IsFinite(s) ? Math.Clamp(s, -1, 1) : 0; x0 = x1; x1 = x2; x2 = x3; x3 = v;
            for (; phase < 1; phase += step) { float t = (float)phase, c0 = x1, c1 = 0.5f * (x2 - x0), c2 = x0 - 2.5f * x1 + 2 * x2 - 0.5f * x3, c3 = 0.5f * (x3 - x0) + 1.5f * (x1 - x2); Put(((c3 * t + c2) * t + c1) * t + c0); } phase -= 1;
        }
    }
    /// <summary>They let go of the key.</summary>
    public void Ends() { if (Talking) ended = true; }
    void Begin() { Talking = true; begun = false; phase = 0; x0 = x1 = x2 = x3 = 0; wrote = (wrote + Bit - 1) / Bit * Bit; read = wrote; count = 0; sum = 0; onAir = Radio; loud = Loud; cut = Cut; close = 0; if (onAir) Call(); }
    void Call() { Calls++; bool ringIn = sinceCall > 12; call = ringIn ? Hz * 42 / 100 : 0; if (ringIn) Rings++; open = Hz * 7 / 100; sinceCall = 0; poor = Poor; squeeze = 0; }
    void Put(float v)
    {
        sum += v * v; v *= gain; v = MathF.Abs(v) < 0.6f ? v : MathF.CopySign(0.6f + 0.39f * MathF.Tanh((MathF.Abs(v) - 0.6f) / 0.39f), v); ring[wrote % Size] = v; wrote++; if (wrote - (long)read > Size - Hz) read = wrote - Hz;   /* three seconds behind: what is older is lost */
        if (++count < Bit) return; float rms = MathF.Sqrt(sum / Bit); count = 0; sum = 0; still[(wrote - 1) / Bit % still.Length] = rms * gain < 0.012f;
        if (rms > 0.0025f && rms > 0.12f * level) { float a = ++known < 25 ? 0.12f : rms > level ? 0.03f : 0.008f; level += (rms - level) * a; gain += (Math.Clamp(Target / level, 0.2f, 14) - gain) * 0.1f; }
    }
    /// <summary>The next samples of both sounds. Returns false when there is nothing to hear and nothing to come.</summary>
    public bool Read(Span<float> plain, Span<float> radio)
    {
        int n = plain.Length; sinceCall += (float)n / Hz; if (onAir && Talking) sinceCall = 0; if (Talking) quiet += (float)n / Hz;
        if (Talking && Radio != onAir) { onAir = Radio; if (onAir) { Call(); } else { close = Close; loud = 0; } }   /* they walked out of hearing in the middle of a word, or back into it */
        if (Talking && !begun) { if (wrote - read >= Soon || ended || quiet > 0.1f) begun = true; }
        if (!Talking && close <= 0 && loud <= 0 && Beast is not { Rings: true }) { plain.Clear(); radio.Clear(); return false; }
        for (int i = 0; i < n; i++)
        {
            if (turn++ % 48 == 0) Turn(); float v = 0; bool speaks = false;
            if (Talking && begun)
            {
                if (!onAir || call + open <= 0)
                {
                    long at = (long)read; if (at < wrote - 1)
                    {
                        float t = (float)(read - at); v = ring[at % Size] * (1 - t) + ring[(at + 1) % Size] * t; read += stretch; speaks = true;
                        /* the ring-in made the voice late: what waits is made up for in the pauses, and a little by speaking faster */
                        float waits = (float)(wrote - read); stretch = waits > 0.16f * Hz ? 1.035f + 0.03f * Num.Smooth(0.25f, 0.6f, waits / Hz) : 1; long b = (long)read / Bit; if (b != piece) { piece = b; if (!still[b % still.Length]) held = 0; else if (++held > (waits > 0.35f * Hz ? 2 : 6) && waits > 0.09f * Hz) read = (b + 1) * Bit; }
                    }
                    else if (ended || quiet > Silence) { Talking = false; begun = false; if (onAir) close = Close; }
                }
            }
            /* the voice in the world */
            if (Beast != null && !onAir) v = Beast.Step(v); float to = (Talking || Beast is { Rings: true }) && !onAir ? Loud * Volume : 0; loud += (to - loud) * (to > loud ? 0.0004f : 0.0007f); if (to == 0 && loud < 1e-4f) loud = 0; plain[i] = loud > 0 ? dull.Low(v) * loud * (onAir ? 0 : 1) : 0;
            radio[i] = onAir && Talking || close > 0 ? Set(speaks && onAir ? v : 0) * Volume : 0;
        }
        return true;
    }
    const int Close = Hz * 17 / 100;
    /// <summary>A few hundred times a second: filters and the reception glide.</summary>
    void Turn()
    {
        cut *= MathF.Pow(Math.Clamp(Cut, 200, 11000) / cut, 0.012f); dull.Set(cut); poor += (Poor - poor) * 0.01f; float top = 3400 - 800 * poor; lp1.Set(top, 0.8f); lp2.Set(top);
        fadeAt -= 48f / Hz; if (fadeAt <= 0) { fadeAt = 0.12f + 0.5f * MathF.Abs(Noise()); fadeTo = 1 - 0.45f * poor * poor * MathF.Abs(Noise()); } fade += (fadeTo - fade) * 0.03f; pops = (0.6f + 20 * poor * poor) / Hz;
    }
    /// <summary>One sample out of a small walkie-talkie: the ring-in, the click of the key, the voice pressed into a narrow band, hiss and crackle, and the rush after the key is let go.</summary>
    float Set(float v)
    {
        float tone = 0, rush = 0;
        if (call > 0) { int at = Hz * 42 / 100 - call--; float s = at / (float)Hz, u = s % 0.21f; if (u < 0.15f) { float hz = (int)(u / 0.0375f) % 2 == 0 ? 1180 : 1490, e = MathF.Min(1, MathF.Min(u, 0.15f - u) / 0.006f); float p = hz * s % 1; tone = 0.20f * e * (MathF.Sin(2 * MathF.PI * p) + 0.3f * MathF.Sin(6 * MathF.PI * p)); } }
        else if (open > 0) { int at = Hz * 7 / 100 - open--; rush = 0.17f * MathF.Exp(-at / (0.018f * Hz)) + 0.03f; if (at < 30) tone = at < 12 ? 0.20f : -0.12f; }
        else if (close > 0 && !(Talking && onAir)) { int at = Close - close--; float s = at / (float)Close; rush = s < 0.75f ? 0.11f * MathF.Min(1, at / 60f) : 0; if (at is >= 3060 and < 3100) tone = at < 3074 ? 0.24f : -0.14f; }
        v = hp1.High(v); float a = MathF.Abs(v); squeeze += (a - squeeze) * (a > squeeze ? 0.02f : 0.0004f); float pressed = squeeze > 0.03f ? MathF.Pow(squeeze / 0.03f, -0.5f) : 1; v = MathF.Tanh(v * pressed * 6.4f) * 0.52f * fade;   /* what is quiet comes up, what is loud is cut off softly */
        if ((Noise() * 0.5f + 0.5f) < pops) spark = (0.10f + 0.4f * poor) * Noise(); float hiss = Noise() * (0.007f + 0.022f * poor * poor + 0.02f * poor * (1 - fade)); spark *= 0.90f;
        return lp2.Low(lp1.Low(hp3.High(hp2.High(v + tone + hiss + spark * (0.5f + 0.5f * Noise()) + rush * Noise()))));
    }
}
