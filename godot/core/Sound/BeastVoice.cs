using System;

namespace Deepmaw.Core.Sound;

/// <summary>A player who is a monster speaks like one, live: sample in, sample out, no recordings, no garbage. Pitch and formants go down together with the size (about R 1 nearly natural, smaller higher, larger lower), each species has a throat of its own, and a band of the plain voice stays in it, so that the words are understood.
/// The pitch is moved in the time domain: a reading head runs slower or faster than the voice comes in and jumps over (or repeats) one period of it where both ends fit best. It is never more than 17 ms behind, on average about 9.</summary>
public sealed class BeastVoice
{
    const int Hz = Speaking.Hz, Ring = 4096, Bands = 13, Fade = 96, Far = 400, Near = 24, Room = 3 * Hz / 2 + 8;
    /// <summary>How the pitch follows the size: smooth, no steps, never beyond an octave.</summary>
    public static float Pitch(Species s, float r) => MathF.Exp(-0.69f * MathF.Tanh(0.25f * MathF.Log(Math.Clamp(r, 1e-3f, 1e9f)))) * (s switch { Species.Deepmaw => 0.90f, Species.Gormaul => 0.93f, Species.Skritch => 1.16f, _ => 0.97f });
    /// <summary>0 a body like a person, 1 a giant of a hundred metres.</summary>
    public static float Giant(float r) => Num.Clamp01(MathF.Log(MathF.Max(1, r)) / MathF.Log(100));
    /// <summary>Seconds until the town answers: later the larger the body and the farther away it stands.</summary>
    public static float Answer(float r, float metres) => Math.Clamp(0.16f + 0.42f * Giant(r) + metres / 900f, 0.16f, 1.05f);

    public Species Kind; public float R = 1, Metres; /* how loud it is round the listener, 0 to 1: then the words come before the character */ public float Din; float din; float ln, first = 1; int turn, tail;
    readonly float[] ring = new float[Ring], town = new float[Room]; int w, tw; double head = 200, was; int fading; float p = 1, giant, clean;
    /* vocoder of the robot */ readonly Sieve[] hear = new Sieve[Bands], say = new Sieve[Bands]; readonly float[] env = new float[Bands]; float saw; readonly float[] comb = new float[256]; int cw;
    Sieve keepLow, keepHigh, weight, weight2, thin, body, mouth, air, hush; float gurgle, gurgleTo, wob, growl, growlHz = 34, follow, echoA, echoB; uint dice = 0x1234567;
    public BeastVoice() { for (int i = 0; i < Bands; i++) { float f = 170 * MathF.Pow(1.30f, i); hear[i].Set(f, 0.30f); say[i].Set(f, 0.30f); } keepLow.Set(3900); keepHigh.Set(900); hush.Set(1100); }
    float Noise() { dice ^= dice << 13; dice ^= dice >> 17; dice ^= dice << 5; return dice * 4.6566e-10f - 1; }
    /// <summary>Is there still an answer of the town on its way?</summary>
    public bool Rings => tail > 0; /* seconds the voice is late just now */ public float Behind => (float)head / Hz;

    float At(double behind) { double q = w - 1 - behind; int i = (int)Math.Floor(q); float t = (float)(q - i); float a = ring[i & (Ring - 1)], b = ring[(i + 1) & (Ring - 1)]; return a + (b - a) * t; }
    /// <summary>The place in the last 17 ms that looks most like the one where the head stands.</summary>
    double Fits(int from, int to)
    {
        int h = w - 1 - (int)head, best = from; float most = -9; for (int d = from; d <= to; d += 3) { int g = w - 1 - d; float ab = 0, bb = 1e-6f; for (int k = 0; k < 160; k += 3) { float a = ring[(h - k) & (Ring - 1)], b = ring[(g - k) & (Ring - 1)]; ab += a * b; bb += b * b; } float c = ab / MathF.Sqrt(bb); if (c > most) { most = c; best = d; } } return best + (head - Math.Floor(head));
    }
    float Shift(float x)
    {
        ring[w++ & (Ring - 1)] = x; head += 1 - p; float y = At(Math.Max(0, head)); if (fading > 0) { was += 1 - p; float t = (float)fading-- / Fade; y = y * (1 - t) + At(Math.Clamp(was, 0, Ring - 300)) * t; return y; }
        if (p < 1 && head > Far) { was = head; head = Fits(Near, Far - 110); fading = Fade; } else if (p > 1 && head < Near + Fade * (p - 1)) { was = head; head = Fits((int)head + 100, Far); fading = Fade; } return y;
    }
    void Turn()
    {
        float to = MathF.Log(Math.Clamp(R, 1e-3f, 1e9f)); ln = first > 0 ? to : ln + (to - ln) * 0.004f; first = 0; float r = MathF.Exp(ln); p = Pitch(Kind, r); giant = Giant(r); clean = Kind switch { Species.Ferrox => 0.62f, Species.Skritch => 0.85f, Species.Gormaul => 0.80f, _ => 0.70f } + 0.35f * giant; din += (Din - din) * 0.003f; clean *= 1 + (Kind == Species.Gormaul ? 2.4f : 1.3f) * din;
        weight.Set(210 - 90 * giant); weight2.Set(38, 1.2f); thin.Set(Kind == Species.Skritch ? 480 * p : 45); body.Set((Kind == Species.Gormaul ? 230 : 330) * p, 0.5f); air.Set(2400);
        wob += 48f / Hz; if ((gurgle += (gurgleTo - gurgle) * 0.045f) is var g && MathF.Abs(g - gurgleTo) < 0.05f) gurgleTo = 0.5f + 0.5f * Noise(); mouth.Set((280 + 900 * gurgle) * MathF.Sqrt(p), 0.22f); growlHz += (30 + 16 * Noise() * 0.5f + 10 * (1 - giant) - growlHz) * 0.05f;
        float s = Answer(r, Metres) * Hz; echoA = echoA == 0 ? s : echoA + Math.Clamp(s - echoA, -2, 2); echoB = echoA * 1.43f;
    }
    float Town(float behind) { float q = tw - behind; while (q < 0) q += Room; int i = (int)q; float t = q - i; float a = town[i % Room], b = town[(i + 1) % Room]; return a + (b - a) * t; }
    public float Step(float x)
    {
        if (turn++ % 48 == 0) Turn(); float y = Shift(x), plain = keepHigh.High(keepLow.Low(At(190))); follow += (MathF.Abs(x) - follow) * (MathF.Abs(x) > follow ? 0.02f : 0.0012f); float v;
        switch (Kind)
        {
            case Species.Ferrox:   /* a vocoder: the bands of the voice open those of a buzz; then a pipe of steel */
                saw += 92 * p * (1 + 0.004f * MathF.Sin(wob * 31)) / Hz; if (saw > 1) saw -= 1; float carrier = 2 * saw - 1 + 0.6f * (saw < 0.5f ? 1 : -1) + 0.35f * Noise(); v = 0;
                for (int i = 0; i < Bands; i++) { hear[i].Low(y); float b = MathF.Abs(hear[i].Mid); env[i] += (b - env[i]) * (b > env[i] ? 0.02f : 0.004f); say[i].Low(carrier * env[i]); v += say[i].Mid * 4.2f; }
                float c = comb[(cw - 74) & 255], c2 = comb[(cw - 113) & 255]; v += 0.42f * c - 0.24f * c2; comb[cw++ & 255] = v; v = 0.75f * v + 0.25f * y; break;
            case Species.Gormaul:   /* the cords beat unevenly, the chest sings along */
                growl += growlHz / Hz; if (growl > 1) growl -= 1; float beat = 1 - 0.62f * MathF.Pow(MathF.Abs(MathF.Sin(MathF.PI * growl)), 3) + 0.10f * Noise(); body.Low(y); v = MathF.Tanh((y * 1.5f + body.Mid * 0.8f) * beat * 2.0f) * 0.40f; break;
            case Species.Skritch:   /* little throat: no chest, much scratch */
                growl += 86 / (float)Hz; if (growl > 1) growl -= 1; float edge = 0.62f + 0.38f * (growl < 0.5f ? 1 : -0.6f); v = thin.High(MathF.Tanh(y * 3.4f) * 0.58f * edge) + air.High(Noise() * follow * 0.5f) * edge; break;
            default:   /* the deep one: a mouth full of water, bubbles open and close it */
                mouth.Low(y); float flow = At(Math.Max(30, 150 + 90 * MathF.Sin(wob * 21) * (0.4f + 0.6f * gurgle))); v = 0.72f * y + mouth.Mid * 0.55f + 0.28f * flow * (0.3f + gurgle); v *= 0.80f + 0.28f * gurgle; break;
        }
        /* weight below, more of it the larger: what is under 200 Hz, driven so that small loudspeakers have something of it too */ float low = weight2.High(weight.Low(v)); v += MathF.Tanh(low * (1.5f + 3 * giant)) * 0.55f * giant; v = v * (1 - 0.18f * giant) * (1 - (Kind == Species.Gormaul ? 0.62f : 0.5f) * din) + plain * clean;
        /* the town answers a giant, dull and late */ float back = 0, big = Num.Smooth(0.25f, 0.85f, giant); town[tw] = v; if (++tw >= Room) tw = 0; if (MathF.Abs(v) > 2e-3f) tail = Room; else if (tail > 0) tail--; if (big > 0) back = hush.Low(0.42f * Town(echoA) + 0.26f * Town(echoB)) * big;
        v = v * 0.86f + back; return MathF.Abs(v) < 0.6f ? v : MathF.CopySign(0.6f + 0.38f * MathF.Tanh((MathF.Abs(v) - 0.6f) / 0.38f), v);
    }
}
