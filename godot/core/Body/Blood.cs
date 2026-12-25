namespace Deepmaw.Core.Body;

/// <summary>What runs in whom, for everything that is drawn of it: spray, drops, crumbs, torn pieces, wounds. The ONE place for these colours (the owner's word: only the ape bleeds red, DEEPMAW and the rat green, the robot black like oil).
/// Linear light. Green stays as dark as the red is: brighter it would read as slime or as a light. Drop: what flies; Mist: the fine spray; Dark and Pale: raw flesh in its folds and on top; Fat: sinew and fat.</summary>
public readonly record struct Blood((float R, float G, float B) Drop, (float R, float G, float B) Mist, (float R, float G, float B) Dark, (float R, float G, float B) Pale, (float R, float G, float B) Fat, bool Oil = false)
{
    /// <summary>GORMAUL, and all animals and people.</summary>
    public static readonly Blood Red = new((0.22f, 0.012f, 0.012f), (0.16f, 0.006f, 0.006f), (0.20f, 0.008f, 0.008f), (0.46f, 0.05f, 0.035f), (0.62f, 0.42f, 0.30f));
    /// <summary>DEEPMAW: the green of deep water, a little cold.</summary>
    public static readonly Blood Deep = new((0.015f, 0.054f, 0.017f), (0.012f, 0.034f, 0.011f), (0.005f, 0.040f, 0.012f), (0.019f, 0.098f, 0.030f), (0.26f, 0.33f, 0.20f));
    /// <summary>SKRITCH: a sick green, a little yellow.</summary>
    public static readonly Blood Rat = new((0.026f, 0.054f, 0.006f), (0.017f, 0.034f, 0.005f), (0.014f, 0.040f, 0.004f), (0.043f, 0.096f, 0.012f), (0.31f, 0.33f, 0.18f));
    /// <summary>FERROX: old oil. Sparks come on top.</summary>
    public static readonly Blood Black = new((0.006f, 0.006f, 0.008f), (0.012f, 0.012f, 0.014f), (0.005f, 0.005f, 0.006f), (0.020f, 0.019f, 0.020f), (0.05f, 0.05f, 0.05f), true);
    public static Blood Of(Species s) => s switch { Species.Gormaul => Red, Species.Skritch => Rat, Species.Ferrox => Black, _ => Deep };
}
