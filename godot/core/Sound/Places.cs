using System;

namespace Deepmaw.Core.Sound;

/// <summary>Who a sound belongs to: it decides which places it may take.</summary>
public enum Kin : byte { Body, Breaking, Siren, Town, Always }

/// <summary>The places for sounds that play at the same time (web: js/audio.js VOICE BUDGET, js/crush.js BACK). When all are taken the weakest gives way.
/// What breaks may hold five at most under a storm, sirens have two and the town three that nobody can take.</summary>
public sealed class Places
{
    public const int All = 64, /* of one name at once: the oldest makes room for the fifth, once its loud part is over */ MostSame = 4, ForSirens = 2, ForTown = 3, ForBreaking = 5, MostBreaking = 12;
    public struct Place { public bool Taken; public Kin Kin; public float Score, From, Until; public int Name; }
    public readonly Place[] At = new Place[All];
    public int Stolen, Refused, StolenFromTown;
    public int Count(Kin k, float now) { int n = 0; for (int i = 0; i < All; i++) if (At[i].Taken && At[i].Until > now && At[i].Kin == k) n++; return n; }
    public int Busy(float now) { int n = 0; for (int i = 0; i < All; i++) if (At[i].Taken && At[i].Until > now) n++; return n; }
    /// <summary>Asks for a place. score: how much the sound matters times how loud it is here. Returns the place, or -1; robbed: somebody was thrown out for it (fade that one).</summary>
    public int Ask(Kin kin, float score, float now, float seconds, out bool robbed, int name = -1)
    {
        robbed = false; int free = -1, open = 0, weak = -1; float ws = float.MaxValue; int same = 0, alike = 0, oldest = -1;
        for (int i = 0; i < All; i++)
        {
            ref var p = ref At[i]; if (p.Taken && p.Until <= now) p.Taken = false;
            if (!p.Taken) { if (free < 0) free = i; open++; continue; }
            if (p.Kin == kin) same++; if (name >= 0 && p.Name == name) { alike++; if (oldest < 0 || p.From < At[oldest].From) oldest = i; }
            if (p.Kin is Kin.Siren or Kin.Town or Kin.Always) continue;
            float s = p.Score * (1 - 0.9f * Num.Clamp01(1.6f * (now - p.From) / MathF.Max(0.1f, p.Until - p.From))) * (now - p.From < 0.4f * (p.Until - p.From) ? 2 : 1) /* its tail is hardly heard any more: sounds of giants last for seconds, and it was their loud beginnings that were cut off */; if (s < ws) { ws = s; weak = i; }
        }
        if (kin == Kin.Breaking && same >= MostBreaking) { Refused++; return -1; }
        if (kin == Kin.Siren && same >= ForSirens || kin == Kin.Town && same >= ForTown) { Refused++; return -1; }
        if (alike >= MostSame && now - At[oldest].From > 0.45f * (At[oldest].Until - At[oldest].From)) { robbed = true; Stolen++; At[oldest] = new Place { Taken = true, Kin = kin, Score = score, From = now, Until = now + seconds, Name = name }; return oldest; }
        // the reserved places that nobody uses just now stay free
        int kept = kin is Kin.Siren or Kin.Town or Kin.Always ? 0 : Math.Max(0, ForSirens - Count(Kin.Siren, now)) + Math.Max(0, ForTown - Count(Kin.Town, now));
        int at = open > kept ? free : -1;
        if (at < 0) { if (weak < 0 || kin != Kin.Always && kin != Kin.Siren && kin != Kin.Town && ws >= score) { Refused++; return -1; } at = weak; robbed = true; Stolen++; }
        At[at] = new Place { Taken = true, Kin = kin, Score = score, From = now, Until = now + seconds, Name = name }; return at;
    }
    public void Leave(int i) { if (i >= 0) At[i].Taken = false; }
}
