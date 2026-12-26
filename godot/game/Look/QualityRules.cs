// The rules behind the graphics levels, without the engine: tested by tools/port/quality_test.
using System;

namespace Deepmaw;

/// <summary>Resolution by the graphics card's own time: keeps a frame inside the budget with as many pixels as possible. Coarse steps, because every change makes the engine set up its picture buffers again.</summary>
public sealed class ResolutionGovernor
{
    public static readonly float[] Steps = { 0.5f, 0.57f, 0.65f, 0.74f, 0.85f, 1f };
    public float Budget = 1000f / 60, Min = 0.5f, Max = 1; public int Step { get; private set; } = Steps.Length - 1; public float Scale => Steps[Step];
    /// <summary>Seconds the card has been too slow with the smallest picture allowed: the level itself is too much.</summary>
    public float Stuck { get; private set; }
    public int Changes { get; private set; }
    float slow, fast, rest, avg = -1; readonly float[] ban = new float[Steps.Length], banFor = new float[Steps.Length]; float now, lastUp = -99;
    public void Range(float min, float max) { Min = min; Max = max; for (int i = Steps.Length - 1; i >= 0; i--) if (Steps[i] <= max + 0.001f) { Step = i; break; } Clear(); Array.Clear(ban); Array.Clear(banFor); }
    void Clear() { slow = fast = Stuck = 0; avg = -1; rest = 0.6f; }
    /// <summary>Once per picture. gpu: time of the card for the last picture, 0 or less when it does not tell; frame: from picture to picture; busy: time of the main thread. True when the scale has changed.</summary>
    public bool Tick(float dt, float gpu, float frame, float busy)
    {
        dt = Math.Clamp(dt, 0, 0.1f); now += dt; if (frame > 250) return false;   // a loading pause or another window
        if (gpu <= 0) gpu = busy > 0.8f * Budget ? 0.7f * Budget : frame;   // unknown: a slow frame is the card's only when the processor was idle
        if (rest > 0) { rest -= dt; return false; }
        avg = avg < 0 ? gpu : avg + (gpu - avg) * Math.Min(1, dt * 5);
        slow = avg > 0.94f * Budget ? slow + dt : 0;
        if (slow > 0.35f)
        {
            if (Step > 0 && Steps[Step - 1] >= Min - 0.001f)
            {
                if (now - lastUp < 20) { banFor[Step] = Math.Min(240, Math.Max(30, banFor[Step] * 2)); ban[Step] = now + banFor[Step]; }   // the step up was a mistake: not again soon
                float want = Steps[Step] * MathF.Sqrt(0.85f * Budget / avg); do Step--; while (Step > 0 && Steps[Step] > want && Steps[Step - 1] >= Min - 0.001f); Changes++; Clear(); return true;
            }
            Stuck += dt; return false;
        }
        Stuck = Math.Max(0, Stuck - 2 * dt);
        int up = Step + 1; if (up >= Steps.Length || Steps[up] > Max + 0.001f || now < ban[up]) { fast = 0; return false; }
        float k = Steps[up] / Steps[Step]; fast = avg * k * k < 0.8f * Budget ? fast + dt : 0; if (fast < 2.5f) return false; Step = up; lastUp = now; Changes++; Clear(); return true;
    }
}

/// <summary>The first start: tries High, then the level above or below, and keeps the highest one that leaves room. Levels 0 Low, 1 Medium, 2 High, 3 Ultra.</summary>
public sealed class QualityPicker
{
    public int Level { get; private set; } = 2; public bool Done { get; private set; }
    /// <summary>A quiet picture at the start is lighter than a fight: this share of the budget is all it may take.</summary>
    public float Share = 0.6f, Budget = 1000f / 60; int best = -1;
    /// <summary>ms: the middle of the card's times at Level. Afterwards Level is the next one to try, or the answer when Done.</summary>
    public void Result(float ms)
    {
        if (Done) return; bool ok = ms > 0 && ms <= Share * Budget * (Level == 3 ? 0.9f : 1);
        if (ok) { best = Level; if (Level == 2 && Most == 3) { Level = 3; return; } Done = true; return; }
        if (best >= 0) { Level = best; Done = true; return; }
        if (Level == 0) { Done = true; return; } Level--;
    }
    /// <summary>The highest level that is tried at all.</summary>
    public int Most { get; private set; } = 3; public void Limit(int most) { Most = most; Level = Math.Min(Level, most); }
    /// <summary>Which level fits into the memory. gb: the computer's memory; shared: the graphics card has none of its own (Macs, most laptops); packed: the card reads packed pictures (BC7). High holds about 1.2 GB on the card in a fight, unpacked pictures are four times as large. In main memory High and Ultra take about 4 GB, Low and Medium about 2 (docs/PORT_SPEED.md): they are for PCs sold with 16 GB, which report a little less.
    /// card: GB of the graphics card's own memory, 0: not known.</summary>
    public static int Fits(double gb, bool shared, bool packed, double card = 0)
    {
        int most = !packed ? gb < 12 ? 0 : 1 : gb <= 0 ? 3 : gb < 6 ? 0 : gb < MainGb ? 1 : 3; if (!shared && card > 0) most = Math.Min(most, card < 1.8 ? 0 : card < CardGb ? 1 : 3); return most;
    }
    public const double MainGb = 14, CardGb = 3.7;
    /// <summary>One honest line for who picks High or Ultra by hand on a PC that is small for it; empty: it fits. Nothing is forbidden.</summary>
    public static string Small(int level, double gb, bool shared, double card) => level < 2 ? "" : gb > 0 && gb < MainGb ? $" This PC has {gb:0} GB of memory; this level is made for 16." : !shared && card > 0 && card < CardGb ? $" This graphics card has {card:0.#} GB; this level is made for 4 or more." : "";
    /// <summary>No graphics card worth the name: nothing to try.</summary>
    public void Weak() { Level = 0; Done = true; }
    public static float Middle(float[] a, int n) { if (n == 0) return 0; var s = a.AsSpan(0, n).ToArray(); Array.Sort(s); return s[n / 2]; }
}
