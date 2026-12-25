namespace Deepmaw.Core.Body;

/// <summary>What runs in whom, for everything that is drawn of it: spray, drops, crumbs, torn pieces, wounds. The ONE place for these colours (the owner's word: only the ape bleeds red, DEEPMAW and the rat green, the robot black like oil).
/// Linear light. Green stays as dark as the red is: brighter it would read as slime or as a light. Drop: what flies; Mist: the fine spray; Dark and Pale: raw flesh in its folds and on top; Fat: sinew and fat.</summary>
public readonly record struct Blood((float R, float G, float B) Drop, (float R, float G, float B) Mist, (float R, float G, float B) Dark, (float R, float G, float B) Pale, (float R, float G, float B) Fat, bool Oil = false)
{
    /// <summary>GORMAUL, and all animals and people.</summary>
    public static readonly Blood Red = new((0.22f, 0.012f, 0.012f), (0.16f, 0.006f, 0.006f), (0.20f, 0.008f, 0.008f), (0.46f, 0.05f, 0.035f), (0.62f, 0.42f, 0.30f));
    /// <summary>DEEPMAW: the green of deep water, a little cold.</summary>
    public static readonly Blood Deep = new((0.016f, 0.155f, 0.040f), (0.012f, 0.115f, 0.030f), (0.008f, 0.085f, 0.024f), (0.045f, 0.265f, 0.075f), (0.36f, 0.46f, 0.27f));
    /// <summary>SKRITCH: a sick green, a little yellow.</summary>
    public static readonly Blood Rat = new((0.050f, 0.155f, 0.010f), (0.038f, 0.115f, 0.008f), (0.026f, 0.085f, 0.006f), (0.115f, 0.270f, 0.028f), (0.46f, 0.47f, 0.24f));
    /// <summary>FERROX: old oil. Sparks come on top.</summary>
    public static readonly Blood Black = new((0.006f, 0.006f, 0.008f), (0.012f, 0.012f, 0.014f), (0.005f, 0.005f, 0.006f), (0.020f, 0.019f, 0.020f), (0.05f, 0.05f, 0.05f), true);
    public static Blood Of(Species s) => s switch { Species.Gormaul => Red, Species.Skritch => Rat, Species.Ferrox => Black, _ => Deep };
}
