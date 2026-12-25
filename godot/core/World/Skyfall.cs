using System;

namespace Deepmaw.Core;

/// <summary>What the air holds at one moment, 0..1 each. White: how far snow lies.</summary>
public struct Air { public float Rain, Dark, Fog, Wind, Storm, Snow, White; }

/// <summary>The weather of a match at any second. It depends on the kind, the seed and the clock of the match alone: host and guest see the same without a word between them, and whoever joins late sees what lies already. (web: wxAt in js/weather.js)</summary>
public static class Skyfall
{
    public const float Stay = 90, Turn = 34, Spell = 300;   /* seconds a kind stays, takes to come, and one fall of snow with the thaw after it */
    static readonly Air clear = new() { Wind = .12f }, cloud = new() { Dark = .5f, Wind = .22f }, rain = new() { Rain = .6f, Dark = .75f, Fog = .15f, Wind = .35f }, storm = new() { Rain = 1, Dark = 1, Fog = .15f, Wind = .85f, Storm = 1 }, mist = new() { Dark = .28f, Fog = 1, Wind = .1f };
    /* the way a front passes: never from blue sky into a storm */
    static readonly Air[] round = { clear, cloud, rain, storm, rain, mist, clear, cloud, mist };
    public static bool Moves(Weather k) => k is Weather.Snow or Weather.Changing;
    static Air Lerp(in Air a, in Air b, float k) => new() { Rain = Num.Lerp(a.Rain, b.Rain, k), Dark = Num.Lerp(a.Dark, b.Dark, k), Fog = Num.Lerp(a.Fog, b.Fog, k), Wind = Num.Lerp(a.Wind, b.Wind, k), Storm = Num.Lerp(a.Storm, b.Storm, k) };
    public static Air At(Weather kind, uint seed, float t)
    {
        t = MathF.Max(0, t); switch (kind)
        {
            case Weather.Rain: return rain; case Weather.Storm: return storm; case Weather.Mist: return mist;
            case Weather.Changing: { int i = (int)(t / Stay), from = (int)(seed % (uint)round.Length); float k = i == 0 ? 1 : MathF.Floor(Num.Smooth(0, Turn, t - i * Stay) * 48) / 48; /* in steps too small to see: every new value makes the sky light everything anew */ return Lerp(round[(from + Math.Max(0, i - 1)) % round.Length], round[(from + i) % round.Length], k); }
            case Weather.Snow:
            {
                float s = t % Spell, on = s < 170 ? t < Spell ? 1 : Num.Smooth(0, 25, s) : 1 - Num.Smooth(170, 200, s), lies = MathF.Max(Num.Smooth(0, 120, s), t < Spell ? 0 : .12f) * (1 - .88f * Num.Smooth(205, 295, s)); on = MathF.Round(on * 48) / 48;
                return new Air { Snow = .8f * on, Dark = Num.Lerp(.22f, .5f, on), Fog = .16f * on, Wind = .12f + .18f * on, White = lies };
            }
            default: return clear;
        }
    }
    /// <summary>How high the sea goes in it.</summary>
    public static float Gale(Weather kind, uint seed, float t) { var a = At(kind, seed, t); return kind == Weather.Snow ? .08f : a.Storm > 0 ? Num.Lerp(.3f, 1, a.Storm) : a.Rain / .6f * .3f; }
}
