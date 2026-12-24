using System;

namespace Deepmaw.Core;

/// <summary>
/// Eating in quick succession multiplies the score, x1 to x10, until the eating stops (web: js/combo.js). What counts is a meal's share of the eater's own mass, so the same chain needs
/// the same hunting at 2 m and at 60 m. Score only: growth does not change. Give one to a player's monster.
/// </summary>
public sealed class Frenzy
{
    const float Bite = 0.04f, BiteUp = 1.3f, Leak = 2, Window = 3, Shrink = 0.06f; const int PerMeal = 2, RivalBites = 4;
    static readonly int[] Steps = { 3, 7, 12, 18, 26, 35, 46, 60, 76 };
    public const int Most = 10;
    /// <summary>The scale of the score, the same in every mode: a five-minute match ends near 10,000 (measured with the modes' test player). Bigger: how much more a bigger meal is worth.</summary>
    public const float Points = 8, Bigger = 0.4f, RivalPoints = 500;
    float part;
    public int Chain { get; private set; } public int Mult { get; private set; } = 1; public int BestMult { get; private set; } = 1; public double Score { get; private set; }
    /// <summary>Seconds left to the next bite, and of how many.</summary>
    public float Left { get; private set; } public float Full { get; private set; } = 1;
    /// <summary>0 to 1 on the way to the next multiplier.</summary>
    public float Next { get { if (Mult >= Most) return 1; int lo = Mult > 1 ? Steps[Mult - 2] : 0; return Num.Clamp01((Chain - lo) / (float)(Steps[Mult - 1] - lo)); } }

    /// <summary>share: what the meal adds, in parts of the eater's mass (this drives the chain); mass: how big it was (this drives the score, so that the same meal is worth the same in every match).</summary>
    public void Ate(float share, float mass)
    {
        if (!(share > 0)) return; float r = MathF.Min(share, 4); Score += Points * MathF.Pow(mass, Bigger) * Mult; part += r; float b = Bite * MathF.Pow(BiteUp, Mult - 1); int n = 0;
        while (part >= b && n < PerMeal) { part -= b; n++; } if (part > b) part = b * 0.5f; if (n > 0) Add(n);   // one huge meal is still one mouthful
    }
    public void Swallowed() { Score += RivalPoints * Mult; Add(RivalBites); }
    void Add(int n) { Chain += n; int m = 1; for (int i = 0; i < Steps.Length; i++) if (Chain >= Steps[i]) m = i + 2; Mult = m; BestMult = Math.Max(BestMult, m); Left = Full = Window * (1 - Shrink * (m - 1)); }
    public void Step(float dt) { part *= MathF.Exp(-dt / Leak); if (Chain > 0 && (Left -= dt) <= 0) { Chain = 0; Mult = 1; Left = 0; part = 0; } }
}
