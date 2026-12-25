namespace Deepmaw.Core;

/// <summary>How a thing goes down: not at all, in bites with the bite key, in bites at a touch, or in one piece.</summary>
public enum Goes : byte { No, Key, Bites, Whole }

/// <summary>The one rule of who can eat what. Monster.Eat asks it, and so does every hint that tells the player what he can eat: they cannot disagree.</summary>
public static class Mouth
{
    /// <summary>fit: Food.Fit. soft: people, and what lies (Food.Soft). gnawed: a car, for a computer's monster.</summary>
    public static Goes Of(FoodKind k, float fit, bool soft, bool gnawed, float r)
    {
        float most = Growth.EatMax * r; if (fit <= most && (r >= Monster.Swallows || k != FoodKind.Person)) return Goes.Whole;
        return fit > Food.Bites * most ? Goes.No : soft || gnawed ? Goes.Bites : Goes.Key;
    }
    /// <summary>What a player's monster of this size does with a standing thing it touches.</summary>
    public static bool Touch(FoodKind k, float size, float r) => Of(k, Food.Fit(k, size), k is FoodKind.Person or FoodKind.Tree /* it goes over as the body runs into it, and what lies is soft */, false, r) >= Goes.Bites;

    /// <summary>What the hints name, the largest of each kind that stands in the town (EdibleChecks measures them there). From is not written down but asked of the rule.</summary>
    public sealed record Meal(string Name, FoodKind Kind, float Size) { public readonly float From = Least(Kind, Size); }
    public static readonly Meal[] Menu = { new("tiny shells", FoodKind.Animal, 0.05f), new("shells", FoodKind.Animal, 0.2f), new("crabs", FoodKind.Animal, 0.36f), new("people", FoodKind.Person, 0.5f), new("trees", FoodKind.Tree, 2.85f), new("cars", FoodKind.Car, 1.75f), new("buses", FoodKind.Truck, 3.2f) };
    /// <summary>The smallest islets there are; from then on it is told in metres.</summary>
    public const float Islet = 17.4f; public static readonly float IslesFrom = Least(Isles.IsletKind, Islet);
    static float Least(FoodKind k, float size) { float a = 1e-3f, b = 1e3f; for (int i = 0; i < 40; i++) { float m = System.MathF.Sqrt(a * b); if (Touch(k, size, m)) b = m; else a = m; } return b; }
    /// <summary>The largest thing of the list that goes down at a touch; null: nothing of it does.</summary>
    public static Meal Best(float r) { Meal best = null; foreach (var q in Menu) if (r >= q.From && (best == null || q.From >= best.From)) best = q; return best; }
    /// <summary>How wide the widest island is that goes down whole: the size of a thing is its radius.</summary>
    public static float Widest(float r) => 2 * Growth.EatMax * r;
}
